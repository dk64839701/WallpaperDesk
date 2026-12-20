using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WallpaperDesk;

internal static partial class Program
{
    private static void CheckBrandAndSettingsProfiles(string directory)
    {
        var icon = new IconBitmapDecoder(new Uri("pack://application:,,,/WallpaperDesk;component/Assets/WallpaperDesk.ico"),
            BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        Require(icon.Frames.Any(frame => frame.PixelWidth == 16 && frame.PixelHeight == 16)
                && icon.Frames.Any(frame => frame.PixelWidth == 32 && frame.PixelHeight == 32),
            "Windows can decode both small brand icon frames");
        using var license = new StreamReader(typeof(MainWindow).Assembly.GetManifestResourceStream("WallpaperDesk.License.txt")!);
        Require(license.ReadToEnd().Contains("Copyright © 2026 D. Kim", StringComparison.Ordinal), "app embeds its complete MIT terms");
        var first = new SettingsStore(Path.Combine(directory, "first"));
        var second = new SettingsStore(Path.Combine(directory, "second"));
        first.Save(new AppSettings { IntervalValue = 13, RunAtLogin = true, Language = AppLanguage.English });
        second.Save(new AppSettings { IntervalValue = 7, Theme = AppTheme.Dark });
        Require(first.Load().Settings is { IntervalValue: 13, RunAtLogin: true, Language: AppLanguage.English }
            && second.Load().Settings is { IntervalValue: 7, RunAtLogin: false, Theme: AppTheme.Dark },
            "settings written to separate profile locations remain independent");
        Console.WriteLine("PASS: small WD icon frames, embedded MIT license, and independent settings locations.");
    }

    private static int CheckBackgroundDesktopLayout()
    {
        var displays = WidgetDisplays.Connected();
        if (WidgetNative.GetShellWindow() == 0 || displays.Length == 0)
            return 2;

        var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"WallpaperDesk.Layout-{Guid.NewGuid():N}")).FullName;
        try
        {
            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var store = new SettingsStore(directory);
            var widgets = new WidgetSettings { ShowDate = true, ShowClock = true, ShowCalendar = true };
            foreach (var display in displays)
                widgets = widgets.WithLocation(WidgetPanel.DateClock, display.Id, new WidgetLocation(0.1, 0.15))
                    .WithLocation(WidgetPanel.Calendar, display.Id, new WidgetLocation(0.45, 0.35));
            store.Save(new AppSettings { Widgets = widgets });

            for (int pass = 0; pass < 2; pass++)
            {
                var window = new MainWindow(directory);
                try
                {
                    new WindowInteropHelper(window).EnsureHandle();
                    window.StartWidgets();
                    WaitFor(() => application.Windows.OfType<WidgetWindow>().Count() == displays.Length * 2, TimeSpan.FromSeconds(2));
                    var overlays = application.Windows.OfType<WidgetWindow>().ToArray();
                    Require(overlays.Length == displays.Length * 2, "two actual desktop widget HWNDs per active monitor");
                    foreach (var overlay in overlays)
                    {
                        var bounds = overlay.Bounds;
                        var work = overlay.Display.WorkArea;
                        var saved = widgets.Location(overlay.Panel, overlay.Display.Id)!.Value.ToScreen(work);
                        var expected = WidgetDisplays.Clamp(work, saved, bounds.Width, bounds.Height);
                        Require(overlay.IsVisible && IsOnItsMonitor(overlay) && bounds.Left == expected.X && bounds.Top == expected.Y,
                            "each native desktop window reopens at the saved position on its own monitor");
                    }
                }
                finally
                {
                    window.Close();
                }
            }
            Console.WriteLine($"PASS: both widget windows and saved positions restored twice on {displays.Length} actual monitors.");
            return 0;
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static int CheckPackageHost(string executable)
    {
        var fullPath = Path.GetFullPath(executable);
        var folder = Path.GetDirectoryName(fullPath)!;
        bool singleFile = !File.Exists(Path.Combine(folder, "coreclr.dll"));
        var lab = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"WallpaperDesk.HostTrace-{Guid.NewGuid():N}")).FullName;
        var cache = Path.Combine(lab, "cache");
        var trace = Path.Combine(lab, "host.log");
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
            start.Environment["DOTNET_BUNDLE_EXTRACT_BASE_DIR"] = cache;
            var cold = Launch();
            var hostTrace = File.ReadAllText(trace);
            if (singleFile)
            {
                var files = Directory.EnumerateFiles(cache, "*", SearchOption.AllDirectories).Order().ToArray();
                // .NET 10's single-file host can carry CoreCLR internally, with only WPF native DLLs extracted.
                Require(hostTrace.Contains("Detected Single-File app bundle", StringComparison.Ordinal)
                    && hostTrace.Contains("Executing as a self-contained app", StringComparison.Ordinal)
                    && hostTrace.Contains("Using internal fxr", StringComparison.Ordinal)
                    && hostTrace.Contains("Using internal hostpolicy", StringComparison.Ordinal)
                    && files.Any(file => Path.GetFileName(file).Equals("wpfgfx_cor3.dll", StringComparison.OrdinalIgnoreCase)),
                    "the host loaded its bundled .NET runtime and extracted its WPF native components");
                var warm = Launch();
                Require(files.SequenceEqual(Directory.EnumerateFiles(cache, "*", SearchOption.AllDirectories).Order()),
                    "the warm launch reuses the extracted bundle");
                long bytes = files.Sum(file => new FileInfo(file).Length);
                Console.WriteLine(FormattableString.Invariant(
                    $"PASS: portable duplicate launch, cold {cold.TotalMilliseconds:F0} ms, warm {warm.TotalMilliseconds:F0} ms, {files.Length} extracted files, {bytes} bytes."));
            }
            else
            {
                Require(hostTrace.Contains(Path.Combine(folder, "hostfxr.dll"), StringComparison.OrdinalIgnoreCase)
                    && hostTrace.Contains(Path.Combine(folder, "coreclr.dll"), StringComparison.OrdinalIgnoreCase),
                    "the host loaded .NET from the installed folder");
                Console.WriteLine(FormattableString.Invariant(
                    $"PASS: installed duplicate launch in {cold.TotalMilliseconds:F0} ms using its own .NET runtime."));
            }
            return 0;

            TimeSpan Launch()
            {
                var watch = Stopwatch.StartNew();
                using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not launch the Windows application.");
                if (!process.WaitForExit(20_000))
                {
                    process.CloseMainWindow();
                    if (!process.WaitForExit(1_000))
                        process.Kill();
                    throw new InvalidOperationException("A duplicate packaged launch did not exit.");
                }
                Require(process.ExitCode == 0, "the packaged GUI EXE started and exited cleanly");
                return watch.Elapsed;
            }
        }
        finally
        {
            Directory.Delete(lab, recursive: true);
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
