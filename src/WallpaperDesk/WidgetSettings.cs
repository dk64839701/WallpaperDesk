using System.Globalization;
using System.Windows.Media;

namespace WallpaperDesk;

internal enum WidgetKind { Date, Clock, Calendar }
internal enum WidgetPanel { DateClock, Calendar }
internal enum WidgetDateFormat { Full, Iso, Short, IsoWeekday }

internal readonly record struct WidgetPoint(int X, int Y)
{
    internal bool IsValid => X is >= -100_000 and <= 100_000 && Y is >= -100_000 and <= 100_000;
}

internal sealed record WidgetStyle
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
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

internal sealed record WidgetFrame(int Scale, string Background, int BackgroundOpacity, bool Locked)
{
    internal bool IsValid => Scale is >= 75 and <= 175 && WidgetStyle.TryColor(Background, out _)
        && BackgroundOpacity is >= 0 and <= 100;

    internal static WidgetFrame From(WidgetStyle style) => new(style.Scale, style.Background, style.BackgroundOpacity, style.Locked);
}

internal sealed record MonitorWidgetPositions(WidgetLocation? DateClock = null, WidgetLocation? Calendar = null)
{
    internal bool IsValid => DateClock is not { IsValid: false } && Calendar is not { IsValid: false };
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
    public WidgetFrame? DateClockFrame { get; init; }
    public Dictionary<string, MonitorWidgetPositions> Positions { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    internal bool IsValid => Date is { IsValid: true } && Clock is { IsValid: true } && Calendar is { IsValid: true }
        && Enum.IsDefined(FirstDayOfWeek) && Enum.IsDefined(DateFormat)
        && DateClockFrame is not { IsValid: false } && Positions is not null
        && Positions.All(entry => !string.IsNullOrWhiteSpace(entry.Key) && entry.Value is { IsValid: true });

    internal bool IsVisible(WidgetPanel panel) => panel == WidgetPanel.DateClock ? ShowDate || ShowClock : ShowCalendar;

    internal static WidgetPanel PanelFor(WidgetKind kind) => kind == WidgetKind.Calendar ? WidgetPanel.Calendar : WidgetPanel.DateClock;

    private bool PreferClock => ShowClock || !ShowDate;

    internal WidgetSettings EnsureFrame() => DateClockFrame is null
        ? this with { DateClockFrame = WidgetFrame.From(PreferClock ? Clock : Date) } : this;

    internal WidgetFrame Frame(WidgetPanel panel) => panel == WidgetPanel.Calendar ? WidgetFrame.From(Calendar)
        : DateClockFrame ?? WidgetFrame.From(PreferClock ? Clock : Date);

    internal WidgetSettings WithFrame(WidgetPanel panel, WidgetFrame frame) => panel == WidgetPanel.DateClock
        ? this with { DateClockFrame = frame }
        : this with { Calendar = Calendar with { Scale = frame.Scale, Background = frame.Background,
            BackgroundOpacity = frame.BackgroundOpacity, Locked = frame.Locked } };

    internal WidgetLocation? Location(WidgetPanel panel, string displayId) =>
        Positions.TryGetValue(displayId, out var positions)
            ? panel == WidgetPanel.DateClock ? positions.DateClock : positions.Calendar
            : null;

    internal WidgetSettings WithLocation(WidgetPanel panel, string displayId, WidgetLocation? location)
    {
        if (Location(panel, displayId) == location)
            return this;
        var positions = new Dictionary<string, MonitorWidgetPositions>(Positions, StringComparer.OrdinalIgnoreCase);
        var entry = positions.GetValueOrDefault(displayId) ?? new MonitorWidgetPositions();
        entry = panel == WidgetPanel.DateClock ? entry with { DateClock = location } : entry with { Calendar = location };
        if (entry.DateClock is null && entry.Calendar is null)
            positions.Remove(displayId);
        else
            positions[displayId] = entry;
        return this with { Positions = positions };
    }

    internal WidgetSettings MigratePositions(IReadOnlyList<WidgetDisplay> displays)
    {
        if (displays.Count == 0 || (Date.Position is null && Clock.Position is null && Calendar.Position is null))
            return this;
        var updated = EnsureFrame();
        var dateClock = PreferClock ? Clock.Position ?? Date.Position : Date.Position ?? Clock.Position;
        if (dateClock is { } combinedPoint)
            Transfer(WidgetPanel.DateClock, combinedPoint);
        if (Calendar.Position is { } calendarPoint)
            Transfer(WidgetPanel.Calendar, calendarPoint);
        return updated with { Date = Date with { Position = null }, Clock = Clock with { Position = null },
            Calendar = Calendar with { Position = null } };

        void Transfer(WidgetPanel panel, WidgetPoint point)
        {
            var display = WidgetDisplays.Nearest(displays, point);
            if (updated.Location(panel, display.Id) is null)
                updated = updated.WithLocation(panel, display.Id, WidgetLocation.FromScreen(display.WorkArea, point));
        }
    }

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
