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

    public MainWindow() : this(DataDirectory)
    {
    }

    internal MainWindow(string dataDirectory,
        Action<DesktopWallpaper.PreparedPhoto, WallpaperPosition>? applyWallpaper = null)
    {
        store = new SettingsStore(dataDirectory);
        desktop = new DesktopWallpaper(Path.Combine(dataDirectory, "image-cache"));
        this.applyWallpaper = applyWallpaper ?? desktop.Apply;
        widgets = new DesktopWidgets(WidgetPositionCommitted);
        InitializeComponent();
        var loaded = store.Load();
        settings = loaded.Settings with { Widgets = loaded.Settings.Widgets.EnsureFrame() };
        history = new PhotoHistory(settings.LastPhoto);
        UpdateControls();
        InitializeWidgetControls();
        timer.Tick += TimerTick;
        if (loaded.Recovered)
            Status.Text = "설정 파일을 읽을 수 없어 백업 또는 기본 설정을 불러왔습니다.";
        ResetTimer();
    }

    protected override void OnClosed(EventArgs e)
    {
        closing = true;
        timer.Stop();
        widgets.Dispose();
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
        CurrentPhoto.Text = history.Current is { } path ? $"최근 적용한 사진  ·  {path}" : "아직 적용한 사진이 없습니다.";
        PreviousButton.IsEnabled = !busy && history.Entries(-1).Any();
        NextButton.IsEnabled = !busy && settings.PhotoFolders.Length > 0;
        LocationButton.IsEnabled = history.Current is not null;
        PauseButton.Content = settings.Paused ? "자동 변경 재개" : "일시 중지";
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
            Status.Text = $"설정을 저장할 수 없습니다. {error.Message}";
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

    private async Task ChangePhotoAsync(bool previous)
    {
        if (busy)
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
                    lastError = $"사진을 읽을 수 없습니다. {Path.GetFileName(path)} · {error.Message}";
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
                    Status.Text = $"Windows에서 배경화면을 적용하지 못했습니다. {error.Message}";
                    return;
                }

                if (index < 0)
                    history.Add(path);
                else
                    history.MoveTo(index);
                desktop.CleanStaleConversions(photo);
                if (Save(settings with { LastPhoto = path }))
                    Status.Text = unavailable > 0 ? $"사용할 수 없는 사진 폴더 {unavailable}개를 건너뛰었습니다." : "";
                return;
            }

            Status.Text = lastError ?? (previous ? "사용 가능한 이전 사진이 없습니다."
                : unavailable > 0 ? $"사용할 수 없는 사진 폴더가 {unavailable}개 있습니다."
                : paths.Length == 0 ? "선택한 폴더에 지원하는 사진이 없습니다." : "표시할 다른 사진이 없습니다.");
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

    private void PauseClick(object sender, RoutedEventArgs e)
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
            Status.Text = "최근 사진이 이동되었거나 삭제되었습니다.";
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
            Status.Text = $"파일 위치를 열 수 없습니다. {error.Message}";
        }
    }

    private void IntervalChanged(object sender, RoutedEventArgs e)
    {
        if (updatingControls || IntervalUnitBox.SelectedIndex < 0)
            return;
        if (!int.TryParse(IntervalValue.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            || value is < 1 or > AppSettings.MaxInterval)
        {
            Status.Text = $"변경 간격에 1~{AppSettings.MaxInterval} 사이의 정수를 입력하세요.";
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
            Status.Text = $"Windows에서 표시 방식을 적용하지 못했습니다. {error.Message}";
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
            Status.Text = "변경할 폴더를 선택하세요.";
            return;
        }
        var dialog = new OpenFolderDialog { Multiselect = !replace, Title = "사진 폴더 선택" };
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
            Status.Text = "제거할 폴더를 선택하세요.";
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
