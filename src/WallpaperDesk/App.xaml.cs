using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;

namespace WallpaperDesk;

public partial class App : Application
{
    private readonly Func<MainWindow> createWindow;
    private readonly string instanceScope;
    private SingleInstance? instance;
    private TrayController? tray;
    private Mutex? setupGuard;

    static App()
    {
        // The apphost manifest sets this for EXE launches. Set it before WPF creates windows for DLL launches too.
        WidgetNative.SetProcessDpiAwarenessContext(-4); // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2
    }

    public App() : this(() => new MainWindow(), SingleInstance.CurrentUserScope)
    {
    }

    internal App(Func<MainWindow> createWindow, string instanceScope)
    {
        this.createWindow = createWindow;
        this.instanceScope = instanceScope;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (LoginStartup.TryApplyInstallerOption(e.Args, out int setupResult))
        {
            Shutdown(setupResult);
            return;
        }
        try
        {
            instance = SingleInstance.Acquire(instanceScope,
                activateExisting: !e.Args.Contains(LoginStartup.StartupArgument, StringComparer.OrdinalIgnoreCase),
                () => Dispatcher.BeginInvoke(() => (MainWindow as MainWindow)?.OpenSettings()));
            if (instance is null)
            {
                Shutdown();
                return;
            }
            setupGuard = new Mutex(false, @"Local\WallpaperDesk.Setup.Use");

            var window = createWindow();
            MainWindow = window;
            ApplyTheme(this, window.SelectedTheme);
            window.ThemeChanged += theme => ApplyTheme(this, theme);
            window.Closed += (_, _) => Shutdown();
            try
            {
                tray = new TrayController(window, window.CloseForExit);
                window.EnableBackgroundMode();
            }
            catch (Win32Exception error)
            {
                window.ReportTrayUnavailable(error);
            }

            if (tray is not null && window.StartsInTray)
            {
                // A hidden settings HWND still receives display and power notifications.
                new WindowInteropHelper(window).EnsureHandle();
                window.StartWidgets();
            }
            else
                window.Show();
            window.StartUpdateChecks();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            var ui = (MainWindow as MainWindow)?.Ui ?? new UiText(
                System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
                {
                    "en" => AppLanguage.English,
                    "az" => AppLanguage.Azerbaijani,
                    "tr" => AppLanguage.Turkish,
                    _ => AppLanguage.Korean
                });
            MessageBox.Show(ui.Format("ReadSettingsError", error.Message), "WallpaperDesk",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        (MainWindow as MainWindow)?.AllowClose();
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        tray?.Dispose();
        setupGuard?.Dispose();
        instance?.Dispose();
        base.OnExit(e);
    }

#pragma warning disable WPF0001 // WPF's built-in Fluent application theme.
    internal static void ApplyTheme(Application application, AppTheme theme) => application.ThemeMode = theme switch
    {
        AppTheme.Light => ThemeMode.Light,
        AppTheme.Dark => ThemeMode.Dark,
        _ => ThemeMode.System
    };
#pragma warning restore WPF0001
}
