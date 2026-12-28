using System.Text.Json.Serialization;

namespace WallpaperDesk;

internal enum AlarmRepeat { Once, Daily, Weekdays, SelectedDays }
internal enum AlarmTone { Chime, Beep, Pulse }

internal sealed record ClockAlarm
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; init; } = "";
    public TimeOnly Time { get; init; }
    public DateOnly Date { get; init; }
    public bool Enabled { get; init; } = true;
    public AlarmRepeat Repeat { get; init; }
    public int Days { get; init; }
    public AlarmTone Tone { get; init; }
    public int Volume { get; init; } = 70;
    public DateOnly? LastFired { get; init; }
    public DateTimeOffset? SnoozeUntil { get; init; }

    [JsonIgnore]
    internal bool IsValid => Id != Guid.Empty && Name is { Length: <= 80 } && Enum.IsDefined(Repeat)
        && Enum.IsDefined(Tone) && Volume is >= 0 and <= 100 && Days is >= 0 and <= 127
        && (Repeat != AlarmRepeat.SelectedDays || Days != 0) && (Repeat != AlarmRepeat.Once || Date != default);

    internal ClockAlarm? TakeDue(DateTimeOffset now)
    {
        if (SnoozeUntil is { } snoozed && now >= snoozed)
            return this with { SnoozeUntil = null };
        var local = now.DateTime;
        var today = DateOnly.FromDateTime(local);
        if (!Enabled || LastFired == today || Time.Hour != local.Hour || Time.Minute != local.Minute)
            return null;
        bool occurs = Repeat switch
        {
            AlarmRepeat.Once => Date == today,
            AlarmRepeat.Daily => true,
            AlarmRepeat.Weekdays => local.DayOfWeek is >= DayOfWeek.Monday and <= DayOfWeek.Friday,
            AlarmRepeat.SelectedDays => (Days & (1 << (int)local.DayOfWeek)) != 0,
            _ => false
        };
        return occurs ? this with { LastFired = today, Enabled = Repeat != AlarmRepeat.Once, SnoozeUntil = null } : null;
    }
}
