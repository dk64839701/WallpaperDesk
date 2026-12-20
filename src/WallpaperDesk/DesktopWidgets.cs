using System.Runtime.InteropServices;
using System.Windows.Threading;
using static WallpaperDesk.WidgetNative;

namespace WallpaperDesk;

internal sealed class DesktopWidgets : IDisposable
{
    private readonly Dictionary<WidgetKind, WidgetWindow> windows = [];
    private readonly WidgetCalendar calendar = new();
    private readonly DispatcherTimer clock = new(DispatcherPriority.Background);
    private readonly DispatcherTimer shellSettle = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(140) };
    private readonly Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
    private readonly Action<WidgetKind, WidgetPoint> savePosition;
    private readonly WinEvent foregroundChanged;
    private WidgetSettings settings = new();
    private DateOnly? renderedMonth;
    private nint foregroundHook;
    private bool layoutQueued;
    private bool disposed;

    internal DesktopWidgets(Action<WidgetKind, WidgetPoint> savePosition)
    {
        this.savePosition = savePosition;
        foregroundChanged = ForegroundChanged;
        clock.Tick += (_, _) => RefreshClock();
        shellSettle.Tick += (_, _) =>
        {
            shellSettle.Stop();
            PlaceAtDesktop();
        };
    }

    internal void Apply(WidgetSettings updated)
    {
        var previous = settings;
        settings = updated;
        foreach (var kind in Enum.GetValues<WidgetKind>())
        {
            if (windows.TryGetValue(kind, out var existing))
            {
                if (!updated.IsVisible(kind))
                {
                    windows.Remove(kind);
                    existing.Close();
                }
                else if (previous.Style(kind) != updated.Style(kind))
                    existing.ApplyStyle(updated.Style(kind));
                continue;
            }

            if (!updated.IsVisible(kind))
                continue;
            var window = new WidgetWindow(kind, Navigate);
            window.ApplyStyle(updated.Style(kind));
            window.PositionCommitted += savePosition;
            window.DisplaysChanged += QueueLayout;
            window.SizeChanged += (_, _) => QueueLayout();
            windows.Add(kind, window);
            window.Show();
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

    internal string MonthLabel => calendar.DisplayedMonth(DateOnly.FromDateTime(DateTime.Now))
        .ToString("yyyy년 M월", WidgetCalendar.Culture);

    internal event Action? MonthChanged;

    internal void Navigate(int delta)
    {
        calendar.Navigate(delta, DateOnly.FromDateTime(DateTime.Now));
        Render(DateTime.Now);
    }

    private void RefreshClock()
    {
        clock.Stop();
        var now = DateTime.Now;
        if (windows.Count == 0)
            return;
        Render(now);
        long unit = settings.ShowClock && settings.ShowSeconds ? TimeSpan.TicksPerSecond : TimeSpan.TicksPerMinute;
        clock.Interval = TimeSpan.FromTicks(unit - now.Ticks % unit);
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
        var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        var origin = new Rect();
        var hasWorkArea = GetMonitorInfo(MonitorFromRect(in origin, NearestMonitor), ref monitor);
        int y = hasWorkArea ? monitor.Work.Top + 24 : 24;
        foreach (var kind in Enum.GetValues<WidgetKind>())
        {
            if (!windows.TryGetValue(kind, out var window) || window.IsDragging)
                continue;
            window.UpdateLayout();
            var saved = settings.Style(kind).Position;
            var bounds = window.Bounds;
            int x = hasWorkArea ? monitor.Work.Right - bounds.Width - 24 : 24;
            window.Place(saved ?? new WidgetPoint(x, y));
            if (saved is null)
                y += bounds.Height + 10;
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
        ReleaseShellHook();
        foreach (var window in windows.Values)
            window.Close();
        windows.Clear();
    }
}
