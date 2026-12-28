using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WallpaperDesk;

internal static partial class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--desktop-wind"])
            return CheckDesktopWinD();
        if (args is ["--desktop-layout"])
            return CheckBackgroundDesktopLayout();
        if (args is ["--system-shell"])
            return CheckSystemShell();
        if (args is ["--preview-host", var previewExecutable])
            return CheckPreviewHost(previewExecutable);
        if (args is ["--package-host", var packageExecutable])
            return CheckPackageHost(packageExecutable);
        if (args is ["--measure-idle", "tray" or "widgets"])
            return MeasureIdle(args[1] == "widgets");
        if (args is ["--system-restored", var systemDirectory])
        {
            VerifySystemRestored(systemDirectory);
            return 0;
        }
        if (args is ["--language-restored", var languageDirectory])
        {
            VerifyLanguageRestored(languageDirectory);
            return 0;
        }
        if (args is ["--instance-activate" or "--instance-quiet" or "--instance-new", var instanceScope])
        {
            using var lease = SingleInstance.Acquire(instanceScope, args[0] == "--instance-activate", () => { });
            return (lease is not null) == (args[0] == "--instance-new") ? 0 : 1;
        }
        if (args is ["--widgets-restored", var widgetDirectory])
        {
            VerifyRestoredWidgets(widgetDirectory);
            return 0;
        }
        if (args is ["--alarms-restored", var alarmDirectory])
        {
            VerifyAlarmsRestored(alarmDirectory);
            return 0;
        }
        if (args is ["--restored", var directory])
        {
            var (settings, recovered) = new SettingsStore(directory).Load();
            return !recovered && settings.Interval == TimeSpan.FromMinutes(5)
                && settings.Order == PhotoOrder.Random && settings.Paused
                && settings.IncludeSubfolders && settings.Position == WallpaperPosition.Tile
                && settings.PhotoFolders.SequenceEqual([Path.Combine(directory, "photos")]) ? 0 : 1;
        }

        var root = Path.Combine(Path.GetTempPath(), $"WallpaperDesk.Checks-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            CheckSettings(Path.Combine(root, "storage"));
            CheckCatalog(Path.Combine(root, "catalog"));
            CheckImages(Path.Combine(root, "images"));
            CheckWindow(Path.Combine(root, "window"), Path.Combine(root, "images"));
            CheckWidgetCalendar();
            CheckAlarmSchedules(Path.Combine(root, "alarms"));
            CheckMonitorGeometry();
            CheckWidgetSettings(Path.Combine(root, "widgets"));
            CheckSystemSettings(Path.Combine(root, "system"));
            CheckLanguages(Path.Combine(root, "languages"));
            CheckManualDownload(Path.Combine(root, "manuals"));
            CheckReleaseUpdates(Path.Combine(root, "updates"));
            CheckSingleInstance();
            CheckBrandAndSettingsProfiles(Path.Combine(root, "profiles"));
            Console.WriteLine("PASS: Phase 1, Phase 2 and Phase 3 checks complete.");
            return 0;
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void CheckSettings(string directory)
    {
        var store = new SettingsStore(directory);
        Require(store.Load().Settings.Interval == TimeSpan.FromMinutes(5), "default is five minutes");
        Require(!Directory.Exists(directory), "loading defaults does not create a settings file");
        var expected = new AppSettings
        {
            Order = PhotoOrder.Random,
            Paused = true,
            PhotoFolders = [Path.Combine(directory, "photos")],
            IncludeSubfolders = true,
            Position = WallpaperPosition.Tile
        };
        store.Save(expected with { IntervalValue = 12, IntervalUnit = IntervalUnit.Seconds, Order = PhotoOrder.Sequential });
        store.Save(expected);

        Require(RunChild("--restored", directory) == 0, "five-minute random settings survive a new process");

        File.WriteAllText(Path.Combine(directory, "settings-interrupted.tmp"), "{");
        Require(store.Load().Settings.Interval == TimeSpan.FromMinutes(5), "an incomplete write does not replace saved settings");
        File.WriteAllText(Path.Combine(directory, "settings.json"), "{");
        var backup = store.Load();
        Require(backup.Recovered && backup.Settings.Interval == TimeSpan.FromSeconds(12)
            && backup.Settings.Order == PhotoOrder.Sequential, "invalid primary recovers the previous version");
        File.WriteAllText(Path.Combine(directory, "settings.json.bak"), "null");
        var fallback = store.Load();
        Require(fallback.Recovered && fallback.Settings.Interval == TimeSpan.FromMinutes(5)
            && fallback.Settings.PhotoFolders.Length == 0, "two invalid files fall back to defaults");
        Console.WriteLine("PASS: settings persistence, interrupted write, backup recovery.");
    }

    private static int RunChild(string command, string directory)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true };
        if (Path.GetFileNameWithoutExtension(start.FileName).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "WallpaperDesk.Checks.dll"));
        start.ArgumentList.Add(command);
        start.ArgumentList.Add(directory);
        using var process = Process.Start(start)!;
        if (!process.WaitForExit(10_000))
        {
            process.Kill();
            process.WaitForExit();
            throw new InvalidOperationException("Timed out during settings restart check.");
        }
        return process.ExitCode;
    }

    private static void CheckCatalog(string directory)
    {
        var nested = Directory.CreateDirectory(Path.Combine(directory, "nested")).FullName;
        var first = Path.Combine(directory, "01.JPG");
        var second = Path.Combine(directory, "02.jpeg");
        var third = Path.Combine(nested, "03.webp");
        foreach (var path in new[] { first, second, third, Path.Combine(directory, "readme.txt") })
            File.WriteAllText(path, "");

        var settings = new AppSettings { PhotoFolders = [directory, directory, Path.Combine(directory, "missing")] };
        var simple = PhotoCatalog.Scan(settings);
        Require(simple.Paths.SequenceEqual([first, second]) && simple.Unavailable == 1,
            "deduplicate folders, filter extensions, report missing folder");
        var recursive = PhotoCatalog.Scan(settings with { IncludeSubfolders = true });
        Require(recursive.Paths.Length == 3 && recursive.Paths.Contains(third), "scan nested folders");
        Require(PhotoCatalog.Candidates(simple.Paths, second, PhotoOrder.Sequential).SequenceEqual([first]),
            "sequential rotation wraps around");
        Require(PhotoCatalog.Candidates(simple.Paths, first, PhotoOrder.Random).SequenceEqual([second]),
            "random rotation excludes the current photo");
        Require(!PhotoCatalog.Candidates([first], first, PhotoOrder.Sequential).Any(), "avoid repeating one photo");

        var history = new PhotoHistory(null);
        history.Add(first);
        history.Add(second);
        history.MoveTo(history.Entries(-1).First().Index);
        Require(history.Current == first && history.Entries(1).First().Path == second, "navigate backward and forward");
        history.Add(third);
        Require(history.Current == third && !history.Entries(1).Any(), "replace forward history after new selection");
        Directory.CreateDirectory(Path.Combine(directory, "empty"));
        var empty = PhotoCatalog.Scan(settings with { PhotoFolders = [Path.Combine(directory, "empty")] });
        Require(empty.Paths.Length == 0 && empty.Unavailable == 0, "empty folder is handled");
        Console.WriteLine("PASS: photo catalog, ordering, missing and empty folders, history.");
    }

    private static void CheckImages(string directory)
    {
        Directory.CreateDirectory(directory);
        var desktop = new DesktopWallpaper(Path.Combine(directory, "cache"));
        var tiny = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgr24, null, new byte[] { 50, 80, 100 }, 3);
        (string Extension, BitmapEncoder Encoder)[] formats =
            [("jpg", new JpegBitmapEncoder()), ("jpeg", new JpegBitmapEncoder()),
             ("png", new PngBitmapEncoder()), ("bmp", new BmpBitmapEncoder())];
        foreach (var (extension, encoder) in formats)
        {
            var path = Path.Combine(directory, $"photo.{extension}");
            encoder.Frames.Add(BitmapFrame.Create(tiny));
            using (var stream = File.Create(path))
                encoder.Save(stream);
            Require(desktop.Prepare(path) == new DesktopWallpaper.PreparedPhoto(path, false),
                $"{extension} uses the original file");
        }

        var invalid = Path.Combine(directory, "invalid.png");
        File.WriteAllText(invalid, "broken");
        try
        {
            desktop.Prepare(invalid);
            throw new InvalidOperationException("Invalid images must be rejected.");
        }
        catch (Exception error) when (error is NotSupportedException or FileFormatException)
        {
        }
        Console.WriteLine("PASS: JPG, JPEG, PNG and BMP preparation and invalid image handling.");

        var webp = Path.Combine(directory, "pixel.webp");
        File.WriteAllBytes(webp, Convert.FromBase64String("UklGRhoAAABXRUJQVlA4TA0AAAAvAAAAEAcQERGIiP4HAA=="));
        DesktopWallpaper.PreparedPhoto converted;
        try
        {
            converted = desktop.Prepare(webp);
        }
        catch (NotSupportedException error)
        {
            Console.WriteLine($"SKIP: WebP decoding unavailable on this Windows session. {error.Message}");
            return;
        }
        Require(converted.Converted && new FileInfo(converted.Path).Length > 0, "WebP converts to PNG");
        DesktopWallpaper.Discard(converted);
        Require(!File.Exists(converted.Path) && File.Exists(webp), "discard the WebP conversion and preserve its source");
        Console.WriteLine("PASS: WebP conversion and cleanup.");
    }

    private static void CheckWindow(string directory, string photos)
    {
        var store = new SettingsStore(directory);
        store.Save(new AppSettings
        {
            PhotoFolders = [photos],
            IntervalValue = 1,
            IntervalUnit = IntervalUnit.Seconds,
            Order = PhotoOrder.Sequential
        });
        var applied = new List<string>();
        var window = new MainWindow(directory, (photo, _) => applied.Add(photo.Path));
        try
        {
            WaitFor(() => applied.Count >= 1, TimeSpan.FromSeconds(5));
            Require(applied.Count == 1 && store.Load().Settings.LastPhoto is not null,
                "the WPF timer applies a photo and records its path");
            Click("PauseButton");
            WaitFor(() => false, TimeSpan.FromMilliseconds(1_250));
            Require(applied.Count == 1 && store.Load().Settings.Paused, "pause stops the WPF timer and persists");
            Click("NextButton");
            WaitFor(() => applied.Count >= 2, TimeSpan.FromSeconds(5));
            Require(applied.Count == 2 && applied[0] != applied[1], "next works while paused");
            Click("PreviousButton");
            WaitFor(() => applied.Count >= 3, TimeSpan.FromSeconds(5));
            Require(applied.Count == 3 && applied[0] == applied[2], "previous selects the prior photo");
            Click("PauseButton");
            WaitFor(() => applied.Count >= 4, TimeSpan.FromSeconds(5));
            Require(applied.Count == 4 && !store.Load().Settings.Paused, "resume restarts the WPF timer");
            Console.WriteLine("PASS: WPF timer, pause, next, previous and resume with a recording wallpaper adapter.");
        }
        finally
        {
            window.Close();
        }

        void Click(string name) => window.Dispatcher.BeginInvoke(() =>
            ((Button)window.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
    }

    private static void WaitFor(Func<bool> ready, TimeSpan timeout)
    {
        var frame = new DispatcherFrame();
        var deadline = Stopwatch.StartNew();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
        timer.Tick += (_, _) =>
        {
            if (ready() || deadline.Elapsed >= timeout)
                frame.Continue = false;
        };
        timer.Start();
        try { Dispatcher.PushFrame(frame); }
        finally { timer.Stop(); }
    }

    private static void Require(bool condition, string detail)
    {
        if (!condition)
            throw new InvalidOperationException(detail);
    }
}
