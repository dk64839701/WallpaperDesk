using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using WallpaperDesk;

internal static partial class Program
{
    private static int CheckPackageHost(string executable)
    {
        var fullPath = Path.GetFullPath(executable);
        var folder = Path.GetDirectoryName(fullPath)!;
        Require(File.Exists(Path.Combine(folder, "coreclr.dll")) && File.Exists(Path.Combine(folder, "hostfxr.dll")),
            "the package includes .NET runtime binaries");

        var trace = Path.Combine(Path.GetTempPath(), $"WallpaperDesk.HostTrace-{Guid.NewGuid():N}.txt");
        using var guard = SingleInstance.Acquire(SingleInstance.CurrentUserScope, false, () => { });
        try
        {
            // A real running instance, or our temporary guard, makes this a harmless duplicate login launch.
            var start = new ProcessStartInfo(fullPath) { UseShellExecute = false };
            start.ArgumentList.Add(LoginStartup.StartupArgument);
            foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("DOTNET_ROOT", StringComparison.OrdinalIgnoreCase)).ToArray())
                start.Environment.Remove(key);
            start.Environment["DOTNET_HOST_TRACE"] = "1";
            start.Environment["DOTNET_HOST_TRACEFILE"] = trace;
            using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not launch the Windows application.");
            if (!process.WaitForExit(10_000))
            {
                process.CloseMainWindow();
                if (!process.WaitForExit(1_000))
                    process.Kill();
                throw new InvalidOperationException("A duplicate packaged launch did not exit.");
            }
            Require(process.ExitCode == 0, "the packaged GUI exe started and exited cleanly");
            var hostTrace = File.ReadAllText(trace);
            Require(hostTrace.Contains(Path.Combine(folder, "hostfxr.dll"), StringComparison.OrdinalIgnoreCase)
                && hostTrace.Contains(Path.Combine(folder, "coreclr.dll"), StringComparison.OrdinalIgnoreCase),
                "the host loaded .NET from the package");
            Console.WriteLine("PASS: packaged executable uses its bundled .NET runtime and exits as a duplicate.");
            return 0;
        }
        finally
        {
            File.Delete(trace);
        }
    }

    private static int MeasureIdle(bool showWidgets)
    {
        if (WidgetNative.GetShellWindow() == 0)
        {
            Console.WriteLine("SKIP: no interactive Windows desktop.");
            return 2;
        }
        var directory = Path.Combine(Path.GetTempPath(), $"WallpaperDesk.Measure-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        try
        {
            new SettingsStore(directory).Save(new AppSettings
            {
                StartInTray = true,
                Widgets = new WidgetSettings { ShowDate = showWidgets, ShowClock = showWidgets, ShowCalendar = showWidgets }
            });
            var app = new App(() => new MainWindow(directory, (_, _) => { }),
                SingleInstance.CurrentUserScope + ".Measure." + Guid.NewGuid().ToString("N"));
            app.InitializeComponent();
            app.Startup += (_, _) => app.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(5));
                using var process = Process.GetCurrentProcess();
                var start = process.TotalProcessorTime;
                var watch = Stopwatch.StartNew();
                var samples = new List<long>();
                for (int index = 0; index < 6; index++)
                {
                    await Task.Delay(TimeSpan.FromSeconds(5));
                    process.Refresh();
                    samples.Add(process.WorkingSet64);
                }
                var elapsed = watch.Elapsed;
                var cpu = (process.TotalProcessorTime - start).TotalSeconds * 100 / elapsed.TotalSeconds / Environment.ProcessorCount;
                var monitorCount = app.Windows.OfType<WidgetWindow>().Select(window => window.Display.Id).Distinct().Count();
                Console.WriteLine(FormattableString.Invariant(
                    $"{(showWidgets ? "widgets" : "tray")}: {elapsed.TotalSeconds:F1}s, {Environment.ProcessorCount} logical CPUs, {monitorCount} widget display(s), mean CPU {cpu:F3}%, mean working set {samples.Average() / 1048576:F1} MiB, max {samples.Max() / 1048576.0:F1} MiB, private {process.PrivateMemorySize64 / 1048576.0:F1} MiB"));
                ((MainWindow)app.MainWindow).CloseForExit();
            }));
            return app.Run();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
