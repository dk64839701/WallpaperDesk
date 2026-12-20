using System.Runtime.InteropServices;
using static WallpaperDesk.WidgetNative;

namespace WallpaperDesk;

internal sealed record WidgetDisplay(string Id, string Name, Rect Bounds, Rect WorkArea, bool IsPrimary)
{
    public string Label => IsPrimary ? $"{Name} (주 모니터)" : Name;
}

internal static class WidgetDisplays
{
    private const uint GetDeviceInterfaceName = 1;
    private const uint MonitorActive = 1;

    internal static WidgetDisplay[] Connected()
    {
        var displays = new List<WidgetDisplay>();
        EnumDisplayMonitors(0, 0, (handle, _, _, _) =>
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (!GetMonitorInfo(handle, ref info) || info.Work.Width <= 0 || info.Work.Height <= 0)
                return true;

            var id = info.Device;
            var name = info.Device.Replace(@"\\.\", "", StringComparison.Ordinal);
            for (uint index = 0; ; index++)
            {
                var device = new DisplayDevice { Size = Marshal.SizeOf<DisplayDevice>() };
                if (!EnumDisplayDevices(info.Device, index, ref device, GetDeviceInterfaceName))
                    break;
                if ((device.State & MonitorActive) == 0 || string.IsNullOrWhiteSpace(device.Id))
                    continue;
                id = device.Id;
                if (!string.IsNullOrWhiteSpace(device.Name))
                    name = $"{device.Name} · {name}";
                break;
            }

            displays.Add(new WidgetDisplay(id.ToUpperInvariant(), name, info.Bounds, info.Work, (info.Flags & 1) != 0));
            return true;
        }, 0);

        return displays.OrderByDescending(display => display.IsPrimary)
            .ThenBy(display => display.Bounds.Left).ThenBy(display => display.Bounds.Top)
            .ThenBy(display => display.Id, StringComparer.Ordinal).ToArray();
    }

    internal static WidgetDisplay Nearest(IReadOnlyList<WidgetDisplay> displays, WidgetPoint point) =>
        displays.MinBy(display =>
        {
            var bounds = display.Bounds;
            double x = point.X - Math.Clamp(point.X, bounds.Left, bounds.Right - 1);
            double y = point.Y - Math.Clamp(point.Y, bounds.Top, bounds.Bottom - 1);
            return x * x + y * y;
        })!;

    internal static WidgetPoint Clamp(Rect work, WidgetPoint target, int width, int height) => new(
        Math.Clamp(target.X, work.Left, Math.Max(work.Left, work.Right - width)),
        Math.Clamp(target.Y, work.Top, Math.Max(work.Top, work.Bottom - height)));
}

internal readonly record struct WidgetLocation(double X, double Y)
{
    internal bool IsValid => X is >= 0 and <= 1 && Y is >= 0 and <= 1;

    internal static WidgetLocation FromScreen(Rect area, WidgetPoint point) => new(
        Math.Clamp((point.X - (double)area.Left) / area.Width, 0, 1),
        Math.Clamp((point.Y - (double)area.Top) / area.Height, 0, 1));

    internal WidgetPoint ToScreen(Rect area) => new(
        area.Left + (int)Math.Round(area.Width * X), area.Top + (int)Math.Round(area.Height * Y));
}
