using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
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
        var displays = WidgetDisplays.Connected();
        Require(displays.Length > 0, "Windows reported at least one active monitor");
        var primary = displays[0];
        var options = new WidgetSettings
        {
            ShowDate = true, ShowClock = true, ShowCalendar = true, DateFormat = WidgetDateFormat.IsoWeekday,
            DateClockFrame = new WidgetFrame(100, "#171A22", 82, false),
            Calendar = new WidgetStyle { FontSize = 16, Locked = false }
        };
        foreach (var display in displays)
        {
            options = options.WithLocation(WidgetPanel.DateClock, display.Id, new WidgetLocation(0.08, 0.12))
                .WithLocation(WidgetPanel.Calendar, display.Id, new WidgetLocation(0.54, 0.20));
        }
        var photo = Path.Combine(directory, "sample.png");
        Directory.CreateDirectory(directory);
        using (var file = File.Create(photo))
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgr24, null,
                new byte[] { 24, 42, 64 }, 3)));
            encoder.Save(file);
        }
        store.Save(new AppSettings { Paused = true, PhotoFolders = [directory], Widgets = options });
        var application = new Application
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown,
#pragma warning disable WPF0001 // The app also uses WPF's Fluent theme.
            ThemeMode = ThemeMode.Dark
#pragma warning restore WPF0001
        };
        bool wallpaperApplied = false;
        var cover = new MainWindow(directory, (prepared, _) => wallpaperApplied = prepared.Path == photo)
        {
            Title = "WallpaperDesk Phase 2 검수", WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 0, Top = 0, WindowState = WindowState.Maximized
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

            WaitFor(() => application.Windows.OfType<WidgetWindow>().Count() == 2 * displays.Length, TimeSpan.FromSeconds(3));
            var windows = application.Windows.OfType<WidgetWindow>().ToArray();
            Require(windows.Length == 2 * displays.Length && displays.All(display =>
                windows.Count(window => window.Display.Id == display.Id) == 2), "two real widget HWNDs on every detected monitor");
            var primaryWindows = windows.Where(window => window.Display.Id == primary.Id).ToArray();
            WaitFor(() => primaryWindows.All(window => HitAtCenter(window) == coverHandle), TimeSpan.FromSeconds(3));
            Require(primaryWindows.All(window => HitAtCenter(window) == coverHandle) && GetForegroundWindow() == coverHandle,
                "the regular application covers the primary monitor widgets");
            Require(windows.All(IsOnItsMonitor), "all widget windows fit their own work areas");
            CheckDarkReadability(cover);

            SendWinD();
            showDesktopSent = true;
            WaitFor(() => GetForegroundWindow() != coverHandle && windows.All(window => HitAtCenter(window) == window.Handle),
                TimeSpan.FromSeconds(4));
            ReportDesktopState("after first Win+D", coverHandle, windows);
            Require(GetForegroundWindow() != coverHandle && windows.All(window => HitAtCenter(window) == window.Handle),
                "Win+D reveals each widget on the real desktop");

            foreach (var widget in windows)
            {
                var unaffected = windows.Where(window => window != widget).ToDictionary(window => window, window => window.Bounds);
                var target = DragWidget(widget);
                var saved = store.Load().Settings.Widgets;
                Require(saved.Location(widget.Panel, widget.Display.Id)?.ToScreen(widget.Display.WorkArea) == target,
                    "drag saves the resulting position under the correct monitor and widget");
                Require(unaffected.All(entry => entry.Key.Bounds.Equals(entry.Value)),
                    "a drag leaves the calendar or combined widget and the other monitors in place");
            }
            Control<ComboBox>(cover, "WidgetTarget").SelectedIndex = (int)WidgetKind.Clock;
            Control<CheckBox>(cover, "WidgetLocked").IsChecked = true;
            Control<ComboBox>(cover, "WidgetTarget").SelectedIndex = (int)WidgetKind.Calendar;
            Control<CheckBox>(cover, "WidgetLocked").IsChecked = true;
            CheckLockedWidgetClicks(cover, primaryWindows);

            // Let Explorer settle its Show Desktop transition before sending a second chord.
            WaitFor(() => false, TimeSpan.FromMilliseconds(450));
            SendWinD();
            showDesktopSent = false;
            WaitFor(() => !IsIconic(coverHandle) && primaryWindows.All(window => HitAtCenter(window) == coverHandle),
                TimeSpan.FromSeconds(4));
            ReportDesktopState("after second Win+D", coverHandle, windows);
            Require(!IsIconic(coverHandle) && primaryWindows.All(window => HitAtCenter(window) == coverHandle),
                "second Win+D restores the application above the primary widgets");
            var beforeHide = windows.ToDictionary(window => (window.Display.Id, window.Panel), window => window.Bounds);
            Control<CheckBox>(cover, "DateVisible").IsChecked = false;
            Control<CheckBox>(cover, "ClockVisible").IsChecked = false;
            Require(application.Windows.OfType<WidgetWindow>().All(window => window.Panel == WidgetPanel.Calendar),
                "only the independent calendar stays visible");
            Control<CheckBox>(cover, "DateVisible").IsChecked = true;
            Control<CheckBox>(cover, "ClockVisible").IsChecked = true;
            WaitFor(() => application.Windows.OfType<WidgetWindow>().Count() == beforeHide.Count
                && application.Windows.OfType<WidgetWindow>().All(window => window.Bounds.Equals(beforeHide[(window.Display.Id, window.Panel)])),
                TimeSpan.FromSeconds(2));
            Require(application.Windows.OfType<WidgetWindow>().Count() == beforeHide.Count
                && application.Windows.OfType<WidgetWindow>().All(window => window.Bounds.Equals(beforeHide[(window.Display.Id, window.Panel)])),
                "hiding both readouts and showing them again restores their positions");
            var afterDragging = store.Load().Settings.Widgets;
            cover.Dispatcher.BeginInvoke(() => Control<Button>(cover, "NextButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)));
            WaitFor(() => wallpaperApplied, TimeSpan.FromSeconds(3));
            Require(wallpaperApplied && store.Load().Settings.LastPhoto == photo
                && store.Load().Settings.Widgets.Positions.SequenceEqual(afterDragging.Positions),
                "changing wallpaper records its source without changing any widget location");
            VerifySelectiveReset(cover, store, displays);
            Console.WriteLine($"PASS: actual Win+D, drag and hide/show position restore, locked widget clicks and dark theme on {displays.Length} detected monitor(s).");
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

    private static bool IsOnItsMonitor(WidgetWindow window)
    {
        var work = window.Display.WorkArea;
        var bounds = window.Bounds;
        return bounds.Left >= work.Left && bounds.Top >= work.Top && bounds.Right <= work.Right && bounds.Bottom <= work.Bottom;
    }

    private static void CheckDarkReadability(MainWindow cover)
    {
        var tabs = Descendants<TabItem>(cover).ToArray();
        var background = ((SolidColorBrush)cover.Background).Color;
        Require(background.R < 80 && background.G < 80 && background.B < 80, "Fluent dark background is active");
        foreach (var tab in tabs)
        {
            tab.IsSelected = true;
            cover.UpdateLayout();
            var visibleText = Descendants<TextBlock>(tab)
                .Where(block => block.IsVisible && !string.IsNullOrWhiteSpace(block.Text)).ToArray();
            Require(visibleText.Length > 0 && visibleText.All(block => block.Foreground is SolidColorBrush brush && brush.Color.R > 170),
                $"dark-theme titles and hints use a light foreground on {tab.Header}");
        }
        Require(tabs.Length == 7 && tabs.All(tab => tab.Foreground is SolidColorBrush brush && brush.Color.R > 170),
            "left navigation uses the same readable dark foreground");
    }

    private static void VerifySelectiveReset(MainWindow window, SettingsStore store, WidgetDisplay[] displays)
    {
        var prior = store.Load().Settings.Widgets;
        var display = displays[^1];
        Control<TabItem>(window, "DateClockTab").IsSelected = true;
        Control<ComboBox>(window, "WidgetTarget").SelectedIndex = (int)WidgetKind.Calendar;
        Control<ComboBox>(window, "WidgetMonitor").SelectedValue = display.Id;
        Control<Button>(window, "ResetWidgetPosition").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var after = store.Load().Settings.Widgets;
        Require(after.Location(WidgetPanel.Calendar, display.Id) is null
            && after.Positions.SequenceEqual(prior.WithLocation(WidgetPanel.Calendar, display.Id, null).Positions),
            "resetting a selected monitor restores only its selected widget to default");
    }

    private static void CheckLockedWidgetClicks(MainWindow cover, WidgetWindow[] widgets)
    {
        var calendar = widgets.Single(widget => widget.Panel == WidgetPanel.Calendar);
        var clock = widgets.Single(widget => widget.Panel == WidgetPanel.DateClock);
        var monthLabel = Control<TextBlock>(cover, "CalendarMonthLabel");
        var current = DateOnly.FromDateTime(DateTime.Now);
        var initial = new DateOnly(current.Year, current.Month, 1);
        Click(calendar, "PreviousMonth");
        var previous = WidgetCalendar.FormatMonth(initial.AddMonths(-1), cover.Ui);
        WaitFor(() => monthLabel.Text == previous, TimeSpan.FromSeconds(2));
        Require(monthLabel.Text == previous, "a real left-arrow click changes the locked calendar");
        Click(calendar, "NextMonth");
        WaitFor(() => monthLabel.Text == WidgetCalendar.FormatMonth(initial, cover.Ui), TimeSpan.FromSeconds(2));
        Require(monthLabel.Text == WidgetCalendar.FormatMonth(initial, cover.Ui), "a real right-arrow click changes the locked calendar");
        OpenDialog(calendar, "ChooseYear", "ChooseYear");
        OpenDialog(calendar, "SelectCalendarMonth", "SelectCalendarMonth");
        OpenDialog(clock, "ManageAlarms", "ManageAlarms");
        var before = calendar.Bounds;
        var center = Center(calendar);
        Require(GetCursorPos(out var original) && SetCursorPos(center.X, center.Y), "position the real cursor on the locked calendar");
        try
        {
            SendInputs([new NativeInput { MouseFlags = 2 }]);
            WaitFor(() => false, TimeSpan.FromMilliseconds(120));
            Require(SetCursorPos(center.X + 40, center.Y + 20), "attempt a real drag on the locked calendar");
            WaitFor(() => false, TimeSpan.FromMilliseconds(150));
            Require(!calendar.IsDragging && calendar.Bounds.Equals(before), "the locked widget rejects a real drag");
        }
        finally
        {
            SendInputs([new NativeInput { MouseFlags = 4 }]);
            SetCursorPos(original.X, original.Y);
        }

        void OpenDialog(WidgetWindow widget, string buttonKey, string titleKey)
        {
            Click(widget, buttonKey);
            Window? Dialog() => Application.Current.Windows.OfType<Window>()
                .FirstOrDefault(window => window.Owner == widget && window.Title == cover.Ui[titleKey]);
            // Process and close the modal window from within its dispatcher loop.
            bool observed = false;
            var timer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
            timer.Tick += (_, _) =>
            {
                if (Dialog() is not { } dialog)
                    return;
                observed = true;
                dialog.Close();
            };
            timer.Start();
            try { WaitFor(() => observed, TimeSpan.FromSeconds(2)); }
            finally { timer.Stop(); }
            Require(observed, $"a real locked-widget click opens {titleKey}");
        }

        void Click(WidgetWindow widget, string key)
        {
            var button = Descendants<Button>(widget).Single(item => Equals(item.ToolTip, cover.Ui[key]));
            var screen = button.PointToScreen(new Point(button.ActualWidth / 2, button.ActualHeight / 2));
            var point = new ScreenPoint { X = (int)screen.X, Y = (int)screen.Y };
            WaitFor(() => WindowFromPoint(point) == widget.Handle, TimeSpan.FromSeconds(2));
            Require(WindowFromPoint(point) == widget.Handle && SetCursorPos(point.X, point.Y), $"{key} is a real widget click target");
            SendInputs([new NativeInput { MouseFlags = 2 }, new NativeInput { MouseFlags = 4 }]);
        }
    }

    private static WidgetPoint DragWidget(WidgetWindow widget)
    {
        Require(GetCursorPos(out var original), "read cursor position before dragging");
        var before = widget.Bounds;
        var start = Center(widget);
        var end = new WidgetPoint(before.Left + 44, before.Top + 18);
        Require(SetCursorPos(start.X, start.Y), "move cursor onto the sample widget");
        try
        {
            SendInputs([new NativeInput { MouseFlags = 2 }]);
            WaitFor(() => widget.IsDragging, TimeSpan.FromSeconds(1));
            Require(widget.IsDragging, "unlocked widget accepts a drag");
            for (int step = 1; step <= 4; step++)
            {
                Require(SetCursorPos(start.X + 11 * step, start.Y + 18 * step / 4), "move cursor during desktop drag");
                WaitFor(() => widget.Bounds.Left == before.Left + 11 * step, TimeSpan.FromMilliseconds(300));
            }
            WaitFor(() => widget.Bounds.Left == end.X && widget.Bounds.Top == end.Y, TimeSpan.FromSeconds(2));
            Require(widget.Bounds.Left == end.X && widget.Bounds.Top == end.Y, "desktop drag moves the widget");
        }
        finally
        {
            SendInputs([new NativeInput { MouseFlags = 4 }]);
            WaitFor(() => !widget.IsDragging, TimeSpan.FromSeconds(1));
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
            var bounds = window.Bounds;
            Console.WriteLine($"  {window.Panel} on {window.Display.Name} ({window.PixelsPerDip:P0}): "
                + $"bounds=({bounds.Left},{bounds.Top},{bounds.Width},{bounds.Height}), "
                + $"visible={IsWindowVisible(window.Handle)}, minimized={IsIconic(window.Handle)}, "
                + $"widget hit={hit == window.Handle}, cover hit={hit == cover}, hit class={ClassName(hit)}");
        }
    }

    private static string ClassName(nint handle)
    {
        var name = new StringBuilder(256);
        return GetClassName(handle, name, name.Capacity) > 0 ? name.ToString() : "-";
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

    [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int GetClassName(nint window, StringBuilder name, int capacity);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetCursorPos(int x, int y);
}
