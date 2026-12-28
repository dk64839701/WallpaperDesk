using System.Windows.Threading;
using static WallpaperDesk.WidgetNative;

namespace WallpaperDesk;

internal sealed class DesktopWidgets : IDisposable
{
    private readonly Dictionary<(string Display, WidgetPanel Panel), WidgetWindow> windows = [];
    private readonly WidgetCalendar calendar = new();
    private readonly DispatcherTimer clock = new(DispatcherPriority.Background);
    private readonly DispatcherTimer shellSettle = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(140) };
    private readonly DispatcherTimer displaySettle = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(180) };
    private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
    private readonly Action<WidgetPanel, string, WidgetLocation> savePosition;
    private readonly Action<WidgetWindow, MonthPickerPart>? chooseMonth;
    private readonly Action<WidgetWindow>? manageAlarms;
    private bool alarmActive;
    private readonly WinEvent foregroundChanged;
    private WidgetSettings settings = new();
    private UiText ui = new(AppLanguage.Korean);
    private DateOnly? renderedMonth;
    private nint foregroundHook;
    private bool layoutQueued;
    private bool disposed;

    internal IReadOnlyList<WidgetDisplay> Displays { get; private set; } = [];
    internal event Action? DisplaysChanged;

    internal DesktopWidgets(Action<WidgetPanel, string, WidgetLocation> savePosition,
        Action<WidgetWindow, MonthPickerPart>? chooseMonth = null, Action<WidgetWindow>? manageAlarms = null)
    {
        this.savePosition = savePosition;
        this.chooseMonth = chooseMonth;
        this.manageAlarms = manageAlarms;
        foregroundChanged = ForegroundChanged;
        clock.Tick += (_, _) => RefreshClock();
        shellSettle.Tick += (_, _) =>
        {
            shellSettle.Stop();
            PlaceAtDesktop();
        };
        displaySettle.Tick += (_, _) => RefreshDisplays();
    }

    internal void QueueTopology()
    {
        if (disposed)
            return;
        displaySettle.Stop();
        displaySettle.Start();
    }

    internal void RefreshDisplays()
    {
        displaySettle.Stop();
        var connected = WidgetDisplays.Connected();
        if (!Displays.SequenceEqual(connected))
        {
            Displays = connected;
            DisplaysChanged?.Invoke();
        }
        Apply(settings);
    }

    internal void Apply(WidgetSettings updated)
    {
        var previous = settings;
        settings = updated;
        var activeDisplays = Displays.Select(display => display.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var (key, window) in windows.ToArray())
        {
            if (activeDisplays.Contains(key.Display) && updated.IsVisible(key.Panel))
                continue;
            windows.Remove(key);
            Close(window);
        }
        foreach (var display in Displays)
        {
            foreach (var panel in Enum.GetValues<WidgetPanel>())
            {
                if (!updated.IsVisible(panel))
                    continue;
                var key = (display.Id, panel);
                if (windows.TryGetValue(key, out var window))
                {
                    window.Display = display;
                    if (AppearanceChanged(previous, updated, panel))
                        window.ApplyAppearance(updated);
                    continue;
                }
                window = new WidgetWindow(panel, display, Navigate, chooseMonth, manageAlarms);
                window.SetLanguage(ui);
                window.ApplyAppearance(updated);
                window.SetAlarmActive(alarmActive);
                window.PositionCommitted += savePosition;
                window.DisplayDpiChanged += QueueLayout;
                window.SizeChanged += (_, _) => QueueLayout();
                var now = DateTime.Now;
                window.Render(updated, now, calendar.DisplayedMonth(DateOnly.FromDateTime(now)));
                windows.Add(key, window);
                window.Show();
            }
        }

        if (windows.Count == 0)
        {
            clock.Stop();
            ReleaseShellHook();
            return;
        }

        if (foregroundHook == 0)
            foregroundHook = SetWinEventHook(ForegroundEvent, ForegroundEvent, 0,
                foregroundChanged, 0, 0, SkipOwnProcess);
        RefreshClock();
        Reflow();
    }

    private static bool AppearanceChanged(WidgetSettings previous, WidgetSettings updated, WidgetPanel panel) =>
        panel == WidgetPanel.Calendar ? previous.Calendar != updated.Calendar
            : previous.Date != updated.Date || previous.Clock != updated.Clock || previous.ShowClock != updated.ShowClock
                || previous.ShowDate != updated.ShowDate || previous.Frame(panel) != updated.Frame(panel);

    internal DateOnly DisplayedMonth => calendar.DisplayedMonth(DateOnly.FromDateTime(DateTime.Now));

    internal void SetAlarmActive(bool active)
    {
        alarmActive = active;
        foreach (var widget in windows.Values.Where(widget => widget.Panel == WidgetPanel.DateClock))
            widget.SetAlarmActive(active);
    }

    internal string MonthLabel => WidgetCalendar.FormatMonth(DisplayedMonth, ui);

    internal event Action? MonthChanged;

    internal void SetLanguage(UiText text)
    {
        ui = text;
        foreach (var window in windows.Values)
            window.SetLanguage(ui);
        Render(DateTime.Now);
        QueueLayout();
    }

    internal void Navigate(int delta)
    {
        calendar.Navigate(delta, DateOnly.FromDateTime(DateTime.Now));
        Render(DateTime.Now);
    }

    internal void SelectMonth(DateOnly month)
    {
        calendar.SelectMonth(month);
        Render(DateTime.Now);
    }

    private void RefreshClock()
    {
        clock.Stop();
        var now = DateTime.Now;
        if (windows.Count == 0)
            return;
        Render(now);
        if (settings.ShowClock)
        {
            long unit = settings.ShowSeconds ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute;
            clock.Interval = TimeSpan.FromTicks(unit - now.Ticks % unit);
        }
        else
        {
            // Use the offset at tomorrow's midnight, which can differ after a daylight-saving transition.
            var midnight = DateTime.SpecifyKind(now.Date.AddDays(1), DateTimeKind.Unspecified);
            var nextDate = new DateTimeOffset(midnight, TimeZoneInfo.Local.GetUtcOffset(midnight));
            clock.Interval = TimeSpan.FromSeconds(Math.Clamp((nextDate - new DateTimeOffset(now)).TotalSeconds, 1, 3600));
        }
        clock.Start();
    }

    private void Render(DateTime time)
    {
        var month = calendar.DisplayedMonth(DateOnly.FromDateTime(time));
        foreach (var window in windows.Values)
            window.Render(settings, time, month);
        if (renderedMonth != month)
        {
            renderedMonth = month;
            MonthChanged?.Invoke();
        }
    }

    private void ForegroundChanged(nint hook, uint eventType, nint window, int objectId, int childId, uint thread, uint time)
    {
        if (disposed || windows.Count == 0)
            return;
        dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            PlaceAtDesktop();
            if (windows.Count == 0)
                return;
            shellSettle.Stop();
            shellSettle.Start();
        });
    }

    private void QueueLayout()
    {
        if (layoutQueued || disposed)
            return;
        layoutQueued = true;
        dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            layoutQueued = false;
            if (!disposed)
                Reflow();
        });
    }

    private void Reflow()
    {
        foreach (var display in Displays)
        {
            int dateClockHeight = 0;
            foreach (var panel in Enum.GetValues<WidgetPanel>())
            {
                if (!windows.TryGetValue((display.Id, panel), out var window))
                    continue;
                if (!window.IsDragging)
                    window.FitToDisplay();
                var bounds = window.Bounds;
                int margin = (int)Math.Round(24 * window.PixelsPerDip);
                var work = display.WorkArea;
                int y = work.Top + margin;
                if (panel == WidgetPanel.Calendar && dateClockHeight > 0)
                    y += dateClockHeight + (int)Math.Round(10 * window.PixelsPerDip);
                if (!window.IsDragging)
                    window.Place(settings.Location(panel, display.Id)?.ToScreen(work)
                        ?? new WidgetPoint(work.Right - bounds.Width - margin, y));
                if (panel == WidgetPanel.DateClock)
                    dateClockHeight = bounds.Height;
            }
        }
        PlaceAtDesktop();
        foreach (var window in windows.Values)
        {
            if (window.Opacity == 0)
                window.Opacity = 1;
        }
    }

    private void PlaceAtDesktop()
    {
        if (windows.Count == 0)
            return;
        var shell = GetShellWindow();
        var desktop = FindIconHost(shell);
        var foreground = GetForegroundWindow();
        bool desktopActive = foreground != 0 && (foreground == shell || foreground == desktop);
        foreach (var window in windows.Values)
        {
            nint handle = window.Handle;
            if (handle == 0)
                continue;
            if (desktopActive && (IsIconic(handle) || !IsWindowVisible(handle)))
                ShowWindow(handle, ShowWithoutActivation);

            // Keep the overlays immediately above Explorer's desktop surface in the top-level Z order.
            // Explorer may reorder that surface during Show Desktop.
            if (desktop == 0)
            {
                SetWindowPos(handle, 1, 0, 0, 0, 0, NoMove | NoSize | NoActivation | NoOwnerZOrder);
                continue;
            }
            var after = GetWindow(desktop, PreviousWindow);
            // Other WallpaperDesk overlays in this band already sit in the correct position.
            while (after != 0 && windows.Values.Any(other => other.Handle == after))
            {
                if (after == handle)
                    break;
                after = GetWindow(after, PreviousWindow);
            }
            if (after == handle)
                continue;
            if (after != 0 && (GetWindowLong(after, ExtendedStyle) & Topmost) != 0)
                after = -2; // HWND_NOTOPMOST
            SetWindowPos(handle, after, 0, 0, 0, 0, NoMove | NoSize | NoActivation | NoOwnerZOrder);
        }
    }

    private static nint FindIconHost(nint shell)
    {
        if (shell != 0 && FindWindowEx(shell, 0, "SHELLDLL_DefView", null) != 0)
            return shell;
        for (nint worker = 0; (worker = FindWindowEx(0, worker, "WorkerW", null)) != 0;)
        {
            if (FindWindowEx(worker, 0, "SHELLDLL_DefView", null) != 0)
                return worker;
        }
        return shell;
    }

    private void ReleaseShellHook()
    {
        shellSettle.Stop();
        if (foregroundHook == 0)
            return;
        UnhookWinEvent(foregroundHook);
        foregroundHook = 0;
    }

    public void Dispose()
    {
        disposed = true;
        clock.Stop();
        displaySettle.Stop();
        ReleaseShellHook();
        foreach (var window in windows.Values)
            Close(window);
        windows.Clear();
    }

    private void Close(WidgetWindow window)
    {
        window.PositionCommitted -= savePosition;
        window.DisplayDpiChanged -= QueueLayout;
        window.Close();
    }
}
