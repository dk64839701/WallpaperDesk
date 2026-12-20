using System.ComponentModel;
using System.IO;
using System.Security;
using System.Windows;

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
        var version = typeof(MainWindow).Assembly.GetName().Version!.ToString(3);
        VersionLabel.Text = Ui.Format("Version", version);
    }

    private void UpdateGeneralControls()
    {
        updatingGeneral = true;
        LoginStartupBox.IsChecked = settings.RunAtLogin;
        StartInTrayBox.IsChecked = settings.StartInTray;
        LanguageBox.SelectedIndex = (int)settings.Language;
        ThemeBox.SelectedIndex = (int)settings.Theme;
        updatingGeneral = false;
    }

    private void GeneralOptionsChanged(object sender, RoutedEventArgs e)
    {
        if (updatingGeneral)
            return;
        var previous = settings;
        if (!Save(settings with
            {
                StartInTray = StartInTrayBox.IsChecked == true,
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
