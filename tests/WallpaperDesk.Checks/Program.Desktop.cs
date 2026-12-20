using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using WallpaperDesk;
using static WallpaperDesk.WidgetNative;

internal static partial class Program
{
    // Opt-in only. This sends the real Win+D shortcut twice in the current Explorer session.
    private static int CheckDesktopWinD()
    {
        if (GetShellWindow() == 0)
        {
            Console.WriteLine("SKIP: no Explorer desktop in this session.");
            return 2;
        }

        var directory = Path.Combine(Path.GetTempPath(), $"WallpaperDesk.DesktopCheck-{Guid.NewGuid():N}");
        try
        {
            return CheckDesktopWinD(new SettingsStore(directory), directory);
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private static int CheckDesktopWinD(SettingsStore store, string directory)
    {
        var options = new WidgetSettings { ShowDate = true, ShowClock = true, ShowCalendar = true };
        store.Save(new AppSettings
        {
            Paused = true,
            Widgets = options with
            {
                Date = options.Date with { Position = new WidgetPoint(100, 90), Locked = false },
                Clock = options.Clock with { Position = new WidgetPoint(100, 175), Locked = false },
                Calendar = options.Calendar with { Position = new WidgetPoint(350, 125), Locked = false }
            }
        });
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var cover = new MainWindow(directory)
        {
            Title = "WallpaperDesk Phase 2 검수", WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 0, Top = 0, Width = 760, Height = 600
        };
        bool showDesktopSent = false;
        nint coverHandle = 0;
        try
        {
            cover.Show();
            cover.Activate();
            coverHandle = new WindowInteropHelper(cover).Handle;
            WaitFor(() => GetForegroundWindow() == coverHandle, TimeSpan.FromSeconds(2));
            if (GetForegroundWindow() != coverHandle)
            {
                Console.WriteLine("SKIP: Windows did not activate the temporary verification window.");
                return 2;
            }

            WaitFor(() => application.Windows.OfType<WidgetWindow>().Count() == 3, TimeSpan.FromSeconds(3));
            var windows = application.Windows.OfType<WidgetWindow>().ToArray();
            Require(windows.Length == 3, "three real widget HWNDs");
            WaitFor(() => windows.All(window => HitAtCenter(window) == coverHandle), TimeSpan.FromSeconds(3));
            Require(windows.All(window => HitAtCenter(window) == coverHandle) && GetForegroundWindow() == coverHandle,
                "the regular foreground window covers all widgets");

            SendWinD();
            showDesktopSent = true;
            WaitFor(() => GetForegroundWindow() != coverHandle && windows.All(window => HitAtCenter(window) == window.Handle),
                TimeSpan.FromSeconds(4));
            ReportDesktopState("after first Win+D", coverHandle, windows);
            Require(GetForegroundWindow() != coverHandle && windows.All(window => HitAtCenter(window) == window.Handle),
                "Win+D reveals each widget on the real desktop");

            var date = windows.Single(window => window.Kind == WidgetKind.Date);
            var target = DragDate(date);
            Require(store.Load().Settings.Widgets.Date.Position == target, "desktop drag saves the resulting window position");
            Control<ComboBox>(cover, "WidgetTarget").SelectedIndex = (int)WidgetKind.Clock;
            Control<CheckBox>(cover, "WidgetLocked").IsChecked = true;
            var clock = windows.Single(window => window.Kind == WidgetKind.Clock);
            Require((GetWindowLong(clock.Handle, ExtendedStyle) & Transparent) != 0 && HitAtCenter(clock) != clock.Handle,
                "the locked clock is excluded from desktop hit-testing");

            // Let Explorer settle its Show Desktop transition before sending a second chord.
            WaitFor(() => false, TimeSpan.FromMilliseconds(450));
            SendWinD();
            showDesktopSent = false;
            WaitFor(() => !IsIconic(coverHandle) && windows.All(window => HitAtCenter(window) == coverHandle),
                TimeSpan.FromSeconds(4));
            ReportDesktopState("after second Win+D", coverHandle, windows);
            Require(!IsIconic(coverHandle) && windows.All(window => HitAtCenter(window) == coverHandle),
                "second Win+D restores the application above the widgets");
            Console.WriteLine("PASS: actual Win+D reveals all widgets, drag saves a position, lock passes clicks, and second Win+D restores the application.");
            return 0;
        }
        finally
        {
            if (showDesktopSent && GetForegroundWindow() != coverHandle)
            {
                SendWinD();
                WaitFor(() => !IsIconic(coverHandle), TimeSpan.FromSeconds(1));
            }
            cover.Close();
        }
    }

    private static WidgetPoint DragDate(WidgetWindow date)
    {
        Require(GetCursorPos(out var original), "read cursor position before dragging");
        var before = date.Bounds;
        var start = Center(date);
        var end = new WidgetPoint(before.Left + 44, before.Top + 18);
        Require(SetCursorPos(start.X, start.Y), "move cursor onto the sample date widget");
        try
        {
            SendInputs([new NativeInput { MouseFlags = 2 }]);
            WaitFor(() => date.IsDragging, TimeSpan.FromSeconds(1));
            Require(date.IsDragging, "unlocked date accepts a drag");
            Require(SetCursorPos(start.X + 44, start.Y + 18), "move cursor during desktop drag");
            WaitFor(() => date.Bounds.Left == end.X && date.Bounds.Top == end.Y, TimeSpan.FromSeconds(1));
            Require(date.Bounds.Left == end.X && date.Bounds.Top == end.Y, "desktop drag moves the date widget");
        }
        finally
        {
            SendInputs([new NativeInput { MouseFlags = 4 }]);
            WaitFor(() => !date.IsDragging, TimeSpan.FromSeconds(1));
            SetCursorPos(original.X, original.Y);
        }
        return end;
    }

    private static void ReportDesktopState(string step, nint cover, WidgetWindow[] windows)
    {
        var foreground = GetForegroundWindow();
        Console.WriteLine($"{step}: cover foreground={foreground == cover}, cover minimized={IsIconic(cover)}, cover visible={IsWindowVisible(cover)}");
        foreach (var window in windows)
        {
            var hit = HitAtCenter(window);
            Console.WriteLine($"  {window.Kind}: visible={IsWindowVisible(window.Handle)}, widget hit={hit == window.Handle}, cover hit={hit == cover}");
        }
    }

    private static nint HitAtCenter(WidgetWindow window) => WindowFromPoint(Center(window));

    private static ScreenPoint Center(WidgetWindow window)
    {
        var rect = window.Bounds;
        return new ScreenPoint { X = (rect.Left + rect.Right) / 2, Y = (rect.Top + rect.Bottom) / 2 };
    }

    private static void SendWinD() => SendInputs([Key(0x5B, 1), Key(0x44, 0), Key(0x44, 2), Key(0x5B, 3)]);

    private static NativeInput Key(ushort code, uint flags) => new() { Type = 1, VirtualKey = code, Flags = flags };

    private static void SendInputs(NativeInput[] inputs) =>
        Require(SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<NativeInput>()) == inputs.Length, "Windows accepted all input events");

    // INPUT uses the size of the largest member of its native union on Windows x64.
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    private struct NativeInput
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public ushort VirtualKey;
        [FieldOffset(12)] public uint Flags;
        [FieldOffset(20)] public uint MouseFlags;
    }

    [DllImport("user32.dll")]
    private static extern uint SendInput(uint count, [In] NativeInput[] inputs, int size);

    [DllImport("user32.dll")]
    private static extern nint WindowFromPoint(ScreenPoint point);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetCursorPos(int x, int y);
}
