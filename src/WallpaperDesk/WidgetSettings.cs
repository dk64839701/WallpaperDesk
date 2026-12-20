using System.Globalization;
using System.Windows.Media;

namespace WallpaperDesk;

internal enum WidgetKind { Date, Clock, Calendar }
internal enum WidgetDateFormat { Full, Iso, Short }

internal readonly record struct WidgetPoint(int X, int Y)
{
    internal bool IsValid => X is >= -100_000 and <= 100_000 && Y is >= -100_000 and <= 100_000;
}

internal sealed record WidgetStyle
{
    public WidgetPoint? Position { get; init; }
    public int Scale { get; init; } = 100;
    public string Font { get; init; } = "Segoe UI";
    public int FontSize { get; init; } = 22;
    public string Foreground { get; init; } = "#FFFFFF";
    public string Background { get; init; } = "#171A22";
    public int BackgroundOpacity { get; init; } = 82;
    public bool Locked { get; init; } = true;

    internal bool IsValid => Position is not { IsValid: false } && Scale is >= 75 and <= 175
        && !string.IsNullOrWhiteSpace(Font) && Font.Length <= 128 && FontSize is >= 10 and <= 64
        && TryColor(Foreground, out _) && TryColor(Background, out _) && BackgroundOpacity is >= 0 and <= 100;

    internal static bool TryColor(string? text, out Color color)
    {
        color = default;
        if (text is not { Length: 7 } || text[0] != '#'
            || !uint.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
            return false;
        color = Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
        return true;
    }
}

internal sealed record WidgetSettings
{
    public bool ShowDate { get; init; }
    public bool ShowClock { get; init; }
    public bool ShowCalendar { get; init; }
    public bool Use24Hour { get; init; } = true;
    public bool ShowSeconds { get; init; }
    public WidgetDateFormat DateFormat { get; init; }
    public DayOfWeek FirstDayOfWeek { get; init; } = DayOfWeek.Sunday;
    public WidgetStyle Date { get; init; } = new();
    public WidgetStyle Clock { get; init; } = new() { FontSize = 42 };
    public WidgetStyle Calendar { get; init; } = new() { FontSize = 16 };

    internal bool IsValid => Date is { IsValid: true } && Clock is { IsValid: true } && Calendar is { IsValid: true }
        && Enum.IsDefined(FirstDayOfWeek) && Enum.IsDefined(DateFormat);

    internal bool IsVisible(WidgetKind kind) => kind switch
    {
        WidgetKind.Date => ShowDate,
        WidgetKind.Clock => ShowClock,
        _ => ShowCalendar
    };

    internal WidgetStyle Style(WidgetKind kind) => kind switch
    {
        WidgetKind.Date => Date,
        WidgetKind.Clock => Clock,
        _ => Calendar
    };

    internal WidgetSettings WithStyle(WidgetKind kind, WidgetStyle style) => kind switch
    {
        WidgetKind.Date => this with { Date = style },
        WidgetKind.Clock => this with { Clock = style },
        _ => this with { Calendar = style }
    };
}
