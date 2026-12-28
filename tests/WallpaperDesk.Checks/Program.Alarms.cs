using WallpaperDesk;

internal static partial class Program
{
    private static void CheckAlarmSchedules(string directory)
    {
        var monday = new DateTimeOffset(2026, 12, 28, 8, 30, 42, TimeSpan.FromHours(4));
        var sunday = monday.AddDays(-1);
        var time = new TimeOnly(8, 30);
        var date = DateOnly.FromDateTime(monday.DateTime);
        var once = new ClockAlarm { Name = "One time", Time = time, Date = date };
        var daily = once with { Repeat = AlarmRepeat.Daily };
        var weekdays = once with { Repeat = AlarmRepeat.Weekdays };
        var selected = once with { Repeat = AlarmRepeat.SelectedDays, Days = 1 << (int)DayOfWeek.Sunday };
        Require(once.TakeDue(sunday) is null && once.TakeDue(monday) is { Enabled: false, LastFired: not null },
            "one-time alarms only run on their selected date");
        Require(daily.TakeDue(monday) is { Enabled: true } fired && fired.TakeDue(monday.AddSeconds(5)) is null
            && fired.TakeDue(monday.AddDays(1)) is not null && daily.TakeDue(monday.AddMinutes(-1)) is null,
            "daily alarms fire once per local date during their selected minute");
        Require(weekdays.TakeDue(monday) is not null && weekdays.TakeDue(sunday) is null
            && selected.TakeDue(monday) is null && selected.TakeDue(sunday) is not null
            && (daily with { Enabled = false }).TakeDue(monday) is null, "weekday, selected-day and disabled behavior");
        var snoozed = once with { Enabled = false, LastFired = date, SnoozeUntil = monday.AddMinutes(5) };
        Require(snoozed.TakeDue(monday) is null && snoozed.TakeDue(monday.AddMinutes(5)) is { SnoozeUntil: null, Enabled: false },
            "a snoozed one-time alarm can fire after it has been disabled");
        var store = new SettingsStore(directory);
        var saved = snoozed with { Tone = AlarmTone.Pulse, Volume = 32 };
        store.Save(new AppSettings { Alarms = [saved, selected with { Id = Guid.NewGuid() }], IntervalValue = 13 });
        Require(RunChild("--alarms-restored", directory) == 0, "restore alarms and a pending snooze after process restart");
        Console.WriteLine("PASS: alarm recurrence, deduplication, snooze and settings restoration.");
    }

    private static void VerifyAlarmsRestored(string directory)
    {
        var loaded = new SettingsStore(directory).Load();
        var result = loaded.Settings;
        Require(!loaded.Recovered && result.Alarms.Length == 2 && result.IntervalValue == 13
            && result.Alarms[0] is { Name: "One time", Repeat: AlarmRepeat.Once, Enabled: false,
                Tone: AlarmTone.Pulse, Volume: 32, LastFired: not null, SnoozeUntil: not null }
            && result.Alarms[1] is { Repeat: AlarmRepeat.SelectedDays, Days: 1 },
            "restore alarm schedules, tone, volume and pending snooze without changing wallpaper preferences");
    }
}
