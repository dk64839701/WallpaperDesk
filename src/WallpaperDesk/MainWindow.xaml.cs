using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace WallpaperDesk;

public partial class MainWindow : Window
{
    private static readonly string DataDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WallpaperDesk");

    private readonly SettingsStore store;
    private readonly DesktopWallpaper desktop;
    private readonly Action<DesktopWallpaper.PreparedPhoto, WallpaperPosition> applyWallpaper;
    private readonly DispatcherTimer timer = new();
    private AppSettings settings = new();
    private PhotoHistory history = new(null);
    private DateTimeOffset deadline;
    private bool updatingControls = true;
    private bool busy;
    private bool closing;

    public MainWindow() : this(DataDirectory, loginStartup: new LoginStartup())
    {
    }

    internal MainWindow(string dataDirectory,
        Action<DesktopWallpaper.PreparedPhoto, WallpaperPosition>? applyWallpaper = null, LoginStartup? loginStartup = null)
    {
        store = new SettingsStore(dataDirectory);
        desktop = new DesktopWallpaper(Path.Combine(dataDirectory, "image-cache"));
        this.applyWallpaper = applyWallpaper ?? desktop.Apply;
        this.loginStartup = loginStartup ?? new LoginStartup();
        widgets = new DesktopWidgets(WidgetPositionCommitted, ChooseCalendarMonth, ManageAlarms);
        InitializeComponent();
        var loaded = store.Load();
        settings = loaded.Settings with { Widgets = loaded.Settings.Widgets.EnsureFrame() };
        UpdateWidgetAlarmIndicator();
        history = new PhotoHistory(settings.LastPhoto);
        ApplyLanguage();
        UpdateControls();
        InitializeWidgetControls();
        UpdateGeneralControls();
        timer.Tick += TimerTick;
        if (loaded.Recovered)
            Status.Text = Ui["Recovered"];
        if (loginStartup is not null)
            SyncLoginRegistration();
        ResetTimer();
        RefreshAlarmTimer();
    }

    protected override void OnClosed(EventArgs e)
    {
        closing = true;
        timer.Stop();
        updateTimer.Stop();
        windowLifetime.Cancel();
        windowLifetime.Dispose();
        widgets.Dispose();
        DisposeAlarms();
        base.OnClosed(e);
    }

    private void UpdateControls()
    {
        updatingControls = true;
        IntervalValue.Text = settings.IntervalValue.ToString(CultureInfo.InvariantCulture);
        IntervalUnitBox.SelectedIndex = (int)settings.IntervalUnit;
        OrderBox.SelectedIndex = (int)settings.Order;
        PositionBox.SelectedIndex = (int)settings.Position;
        Subfolders.IsChecked = settings.IncludeSubfolders;
        Folders.ItemsSource = settings.PhotoFolders;
        UpdateHome();
        updatingControls = false;
    }

    private void UpdateHome()
    {
        CurrentPhoto.Text = history.Current is { } path ? Ui.Format("RecentPhoto", path) : Ui["NoRecentPhoto"];
        PreviousButton.IsEnabled = CanGoBack;
        NextButton.IsEnabled = CanGoNext;
        LocationButton.IsEnabled = history.Current is not null;
        PauseButton.Content = Ui[settings.Paused ? "Resume" : "Pause"];
    }

    private bool Save(AppSettings updated)
    {
        if (updated == settings)
            return true;
        try
        {
            store.Save(updated);
            settings = updated;
            Status.Text = "";
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Status.Text = Ui.Format("SaveSettingsError", error.Message);
            return false;
        }
    }

    private void ResetTimer()
    {
        deadline = DateTimeOffset.UtcNow + settings.Interval;
        ArmTimer();
    }

    private void ArmTimer()
    {
        timer.Stop();
        if (closing || busy || settings.Paused || settings.PhotoFolders.Length == 0)
            return;
        var remaining = deadline - DateTimeOffset.UtcNow;
        timer.Interval = TimeSpan.FromMilliseconds(Math.Clamp(remaining.TotalMilliseconds, 1, TimeSpan.FromDays(1).TotalMilliseconds));
        timer.Start();
    }

    private async void TimerTick(object? sender, EventArgs e)
    {
        if (DateTimeOffset.UtcNow >= deadline)
            await ChangePhotoAsync(previous: false);
        else
            ArmTimer();
    }

    internal async Task ChangePhotoAsync(bool previous)
    {
        if (busy || closing)
            return;
        var snapshot = settings;
        busy = true;
        timer.Stop();
        UpdateHome();
        try
        {
            var (paths, unavailable) = await Task.Run(() => PhotoCatalog.Scan(snapshot));
            if (closing)
                return;
            var known = new HashSet<string>(paths, StringComparer.OrdinalIgnoreCase);
            var candidates = history.Entries(previous ? -1 : 1)
                .Where(entry => known.Contains(entry.Path)
                    && !StringComparer.OrdinalIgnoreCase.Equals(entry.Path, history.Current));
            if (!previous)
                candidates = candidates.Concat(PhotoCatalog.Candidates(paths, history.Current, snapshot.Order)
                    .Select(path => (Path: path, Index: -1))).DistinctBy(entry => entry.Path, StringComparer.OrdinalIgnoreCase);

            string? lastError = null;
            foreach (var (path, index) in candidates)
            {
                DesktopWallpaper.PreparedPhoto photo;
                try
                {
                    photo = await Task.Run(() => desktop.Prepare(path));
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException
                    or NotSupportedException or FileFormatException or COMException or InvalidOperationException or ArgumentException)
                {
                    lastError = Ui.Format("PhotoReadError", Path.GetFileName(path), error.Message);
                    continue;
                }

                if (closing || !ReferenceEquals(snapshot.PhotoFolders, settings.PhotoFolders)
                    || snapshot.IncludeSubfolders != settings.IncludeSubfolders)
                {
                    DesktopWallpaper.Discard(photo);
                    return;
                }

                try
                {
                    applyWallpaper(photo, settings.Position);
                }
                catch (Exception error) when (error is COMException or UnauthorizedAccessException or InvalidCastException)
                {
                    DesktopWallpaper.Discard(photo);
                    Status.Text = Ui.Format("WallpaperError", error.Message);
                    return;
                }

                if (index < 0)
                    history.Add(path);
                else
                    history.MoveTo(index);
                desktop.CleanStaleConversions(photo);
                if (Save(settings with { LastPhoto = path }))
                    Status.Text = unavailable > 0 ? Ui.Format("SkippedFolders", unavailable) : "";
                return;
            }

            Status.Text = lastError ?? (previous ? Ui["NoPrevious"]
                : unavailable > 0 ? Ui.Format("UnavailableFolders", unavailable)
                : Ui[paths.Length == 0 ? "EmptyFolders" : "NoOtherPhoto"]);
        }
        finally
        {
            busy = false;
            if (!closing)
                UpdateHome();
            ResetTimer();
        }
    }

    private async void PreviousClick(object sender, RoutedEventArgs e) => await ChangePhotoAsync(previous: true);
    private async void NextClick(object sender, RoutedEventArgs e) => await ChangePhotoAsync(previous: false);

    private void PauseClick(object sender, RoutedEventArgs e) => TogglePause();

    internal void TogglePause()
    {
        if (Save(settings with { Paused = !settings.Paused }))
        {
            UpdateHome();
            ResetTimer();
        }
    }

    private void LocationClick(object sender, RoutedEventArgs e)
    {
        if (history.Current is not { } path || !File.Exists(path))
        {
            Status.Text = Ui["MovedPhoto"];
            return;
        }
        try
        {
            var start = new ProcessStartInfo("explorer.exe");
            start.ArgumentList.Add($"/select,{path}");
            using var explorer = Process.Start(start);
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            Status.Text = Ui.Format("OpenLocationError", error.Message);
        }
    }

    private void IntervalChanged(object sender, RoutedEventArgs e)
    {
        if (updatingControls || IntervalUnitBox.SelectedIndex < 0)
            return;
        if (!int.TryParse(IntervalValue.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            || value is < 1 or > AppSettings.MaxInterval)
        {
            Status.Text = Ui.Format("InvalidInterval", AppSettings.MaxInterval);
            return;
        }
        if (Save(settings with { IntervalValue = value, IntervalUnit = (IntervalUnit)IntervalUnitBox.SelectedIndex }))
            ResetTimer();
    }

    private void OrderChanged(object sender, RoutedEventArgs e)
    {
        if (!updatingControls && !Save(settings with { Order = (PhotoOrder)OrderBox.SelectedIndex }))
            UpdateControls();
    }

    private void PositionChanged(object sender, RoutedEventArgs e)
    {
        if (updatingControls)
            return;
        if (!Save(settings with { Position = (WallpaperPosition)PositionBox.SelectedIndex }))
        {
            UpdateControls();
            return;
        }
        if (history.Current is null)
            return;
        try
        {
            DesktopWallpaper.SetPosition(settings.Position);
        }
        catch (Exception error) when (error is COMException or UnauthorizedAccessException or InvalidCastException)
        {
            Status.Text = Ui.Format("PositionError", error.Message);
        }
    }

    private void SubfoldersChanged(object sender, RoutedEventArgs e)
    {
        if (!updatingControls && !Save(settings with { IncludeSubfolders = Subfolders.IsChecked == true }))
            UpdateControls();
    }

    private void AddFolderClick(object sender, RoutedEventArgs e) => PickFolders(replace: false);
    private void ReplaceFolderClick(object sender, RoutedEventArgs e) => PickFolders(replace: true);

    private void PickFolders(bool replace)
    {
        int index = Folders.SelectedIndex;
        if (replace && index < 0)
        {
            Status.Text = Ui["ChooseReplace"];
            return;
        }
        var dialog = new OpenFolderDialog { Multiselect = !replace, Title = Ui["PickFolder"] };
        if (dialog.ShowDialog(this) != true)
            return;
        var folders = settings.PhotoFolders.ToList();
        if (replace)
            folders[index] = dialog.FolderName;
        else
            folders.AddRange(dialog.FolderNames);
        SetFolders(folders.Distinct(StringComparer.OrdinalIgnoreCase).ToArray());
    }

    private void RemoveFolderClick(object sender, RoutedEventArgs e)
    {
        int index = Folders.SelectedIndex;
        if (index < 0)
        {
            Status.Text = Ui["ChooseRemove"];
            return;
        }
        SetFolders(settings.PhotoFolders.Where((_, folderIndex) => folderIndex != index).ToArray());
    }

    private void SetFolders(string[] folders)
    {
        if (Save(settings with { PhotoFolders = folders }))
        {
            Folders.ItemsSource = settings.PhotoFolders;
            UpdateHome();
            ResetTimer();
        }
    }
}
