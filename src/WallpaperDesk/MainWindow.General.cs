using System.ComponentModel;
using System.IO;
using System.Security;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace WallpaperDesk;

public partial class MainWindow
{
    private readonly LoginStartup loginStartup;
    private bool updatingGeneral = true;
    private bool keepInTray;
    internal UiText Ui { get; private set; } = new(AppLanguage.Korean);
    internal AppTheme SelectedTheme => settings.Theme;
    internal bool StartsInTray => settings.StartInTray;
    internal bool RotationPaused => settings.Paused;
    internal bool WidgetsHidden => settings.WidgetsHidden;
    internal bool HasEnabledWidgets => settings.Widgets.ShowDate || settings.Widgets.ShowClock || settings.Widgets.ShowCalendar;
    internal bool CanGoNext => !busy && settings.PhotoFolders.Length > 0;
    internal bool CanGoBack => !busy && history.Entries(-1).Any();
    internal event Action<AppTheme>? ThemeChanged;

    internal void EnableBackgroundMode() => keepInTray = true;
    internal void AllowClose() => keepInTray = false;
    internal void ReportTrayUnavailable(Exception error) => Status.Text = Ui.Format("TrayUnavailable", error.Message);

    internal void OpenSettings()
    {
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }

    internal void CloseForExit()
    {
        AllowClose();
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (!keepInTray || e.Cancel)
            return;
        e.Cancel = true;
        Hide();
    }

    internal void ToggleWidgets()
    {
        if (HasEnabledWidgets && Save(settings with { WidgetsHidden = !settings.WidgetsHidden }))
            ApplyWidgetVisibility();
    }

    private void ApplyLanguage()
    {
        Ui = new UiText(settings.Language);
        Ui.LoadResources(Resources);
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(Ui.Culture.IetfLanguageTag);
        widgets.SetLanguage(Ui);
        VersionLabel.Text = Ui.Format("Version", ReleaseUpdates.CurrentVersion);
        RenderUpdateStatus();
        ManualLinks.ItemsSource = UserManual.ForLanguage(Ui.Language);
    }

    private void UpdateGeneralControls()
    {
        updatingGeneral = true;
        LoginStartupBox.IsChecked = settings.RunAtLogin;
        StartInTrayBox.IsChecked = settings.StartInTray;
        CheckUpdatesBox.IsChecked = settings.CheckForUpdates;
        LanguageBox.SelectedIndex = (int)settings.Language;
        ThemeBox.SelectedIndex = (int)settings.Theme;
        updatingGeneral = false;
    }

    private void LoadAboutIcon(object sender, RoutedEventArgs e)
    {
        if (AboutIcon.Source is not null)
            return;
        var decoder = BitmapDecoder.Create(new Uri("pack://application:,,,/WallpaperDesk;component/Assets/WallpaperDesk.ico"),
            BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        AboutIcon.Source = decoder.Frames.MinBy(frame => Math.Abs(frame.PixelWidth - 64));
    }

    private void ShowLicenses(object sender, RoutedEventArgs e)
    {
        var tabs = new TabControl();
        AddLicense(Ui["License"], "WallpaperDesk.License.txt");
        AddLicense(".NET", "WallpaperDesk.DotNetLicense.txt");
        AddLicense(Ui["ThirdPartyNotices"], "WallpaperDesk.DotNetNotices.txt");
        var layout = new DockPanel { Margin = new Thickness(16) };
        var close = new Button { Content = Ui["Close"], IsCancel = true, HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0), Padding = new Thickness(16, 5, 16, 5) };
        DockPanel.SetDock(close, Dock.Bottom);
        layout.Children.Add(close);
        layout.Children.Add(tabs);
        new Window
        {
            Owner = this, Title = Ui["License"], WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = 720, Height = 490, MinWidth = 400, MinHeight = 300, Icon = Icon, Content = layout,
            ShowInTaskbar = false
        }.ShowDialog();

        void AddLicense(string title, string resource)
        {
            using var stream = typeof(MainWindow).Assembly.GetManifestResourceStream(resource);
            if (stream is null)
                return;
            using var reader = new StreamReader(stream);
            tabs.Items.Add(new TabItem { Header = title, Content = new TextBox
            {
                Text = reader.ReadToEnd(), IsReadOnly = true, TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(8)
            } });
        }
    }

    private void GeneralOptionsChanged(object sender, RoutedEventArgs e)
    {
        if (updatingGeneral)
            return;
        var previous = settings;
        if (!Save(settings with
            {
                StartInTray = StartInTrayBox.IsChecked == true,
                CheckForUpdates = CheckUpdatesBox.IsChecked == true,
                Language = (AppLanguage)LanguageBox.SelectedIndex,
                Theme = (AppTheme)ThemeBox.SelectedIndex
            }))
        {
            UpdateGeneralControls();
            return;
        }
        if (settings.Language != previous.Language)
        {
            ApplyLanguage();
            UpdateHome();
            UpdateWidgetControls();
            UpdateMonitorChoices();
            UpdateMonthLabel();
        }
        if (settings.Theme != previous.Theme)
            ThemeChanged?.Invoke(settings.Theme);
        if (settings.CheckForUpdates != previous.CheckForUpdates)
            ScheduleUpdateCheck();
    }

    private void LoginStartupChanged(object sender, RoutedEventArgs e)
    {
        if (updatingGeneral)
            return;
        bool enabled = LoginStartupBox.IsChecked == true;
        try
        {
            var oldCommand = loginStartup.ReadCommand();
            loginStartup.WriteCommand(enabled ? LoginStartup.CurrentCommand() : null);
            if (Save(settings with { RunAtLogin = enabled }))
                return;
            try
            {
                loginStartup.WriteCommand(oldCommand);
            }
            catch (Exception failure) when (IsStartupError(failure))
            {
                Status.Text = Ui.Format("StartupRestoreError", failure.Message);
            }
        }
        catch (Exception failure) when (IsStartupError(failure))
        {
            Status.Text = Ui.Format("StartupError", failure.Message);
        }
        UpdateGeneralControls();
    }

    private void SyncLoginRegistration()
    {
        try
        {
            bool registered = !string.IsNullOrWhiteSpace(loginStartup.ReadCommand());
            if (registered != settings.RunAtLogin)
            {
                Save(settings with { RunAtLogin = registered });
                UpdateGeneralControls();
            }
        }
        catch (Exception error) when (IsStartupError(error))
        {
            Status.Text = Ui.Format("StartupError", error.Message);
        }
    }

    private static bool IsStartupError(Exception error) =>
        error is IOException or UnauthorizedAccessException or SecurityException;
}
