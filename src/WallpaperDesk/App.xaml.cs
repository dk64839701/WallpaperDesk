using System.IO;
using System.Windows;

namespace WallpaperDesk;

public partial class App : Application
{
    static App()
    {
        // The apphost manifest sets this for EXE launches. Set it before WPF creates windows for DLL launches too.
        WidgetNative.SetProcessDpiAwarenessContext(-4); // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            MainWindow = new MainWindow();
            MainWindow.Show();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"설정 파일을 열 수 없습니다.\n{error.Message}", "WallpaperDesk",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
