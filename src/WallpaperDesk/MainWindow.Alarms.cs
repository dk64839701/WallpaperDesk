using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WallpaperDesk;

public partial class MainWindow
{
    private static readonly TimeSpan AlarmSnooze = TimeSpan.FromMinutes(5);
    private readonly DispatcherTimer alarmTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly AlarmAudio alarmAudio = new();
    private readonly Queue<Guid> alarmQueue = new();
    private Window? alarmAlert;
    private Guid? ringingAlarm;
    private event Action? AlarmListChanged;

    private void RefreshAlarmTimer()
    {
        bool needsTimer = settings.Alarms.Any(alarm => alarm.Enabled || alarm.SnoozeUntil is not null);
        if (needsTimer && !alarmTimer.IsEnabled)
        {
            alarmTimer.Tick += AlarmTick;
            alarmTimer.Start();
        }
        else if (!needsTimer && alarmTimer.IsEnabled)
        {
            alarmTimer.Stop();
            alarmTimer.Tick -= AlarmTick;
        }
    }

    private void AlarmTick(object? sender, EventArgs e) => CheckAlarms(DateTimeOffset.Now);

    internal void CheckAlarms(DateTimeOffset now)
    {
        if (closing)
            return;
        var alarms = settings.Alarms.ToArray();
        var due = new List<Guid>();
        for (int index = 0; index < alarms.Length; index++)
        {
            if (alarms[index].TakeDue(now) is not { } triggered)
                continue;
            alarms[index] = triggered;
            due.Add(triggered.Id);
        }
        if (due.Count == 0 || !SaveAlarms(alarms))
            return;
        foreach (var id in due)
        {
            if (ringingAlarm != id && !alarmQueue.Contains(id))
                alarmQueue.Enqueue(id);
        }
        ShowNextAlarm();
    }

    private bool SaveAlarms(ClockAlarm[] alarms)
    {
        if (!Save(settings with { Alarms = alarms }))
            return false;
        UpdateWidgetAlarmIndicator();
        RefreshAlarmTimer();
        AlarmListChanged?.Invoke();
        return true;
    }

    private void ShowNextAlarm()
    {
        if (closing || alarmAlert is not null)
            return;
        while (alarmQueue.TryDequeue(out var id))
        {
            if (settings.Alarms.FirstOrDefault(alarm => alarm.Id == id) is not { } alarm)
                continue;
            ShowAlarm(alarm);
            return;
        }
    }

    private void ShowAlarm(ClockAlarm alarm)
    {
        ringingAlarm = alarm.Id;
        var title = new TextBlock { Text = AlarmName(alarm), FontSize = 22, FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap };
        var time = new TextBlock { Text = WidgetCalendar.FormatClock(DateTime.Now, settings.Widgets.Use24Hour, false, Ui),
            Margin = new Thickness(0, 6, 0, 12) };
        var note = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var stop = AlarmButton("AlarmStop");
        var snooze = AlarmButton("AlarmSnooze");
        var buttons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0), Children = { stop, snooze } };
        var alert = new Window { Title = Ui["AlarmAlert"], Width = 390, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Topmost = true, Icon = Icon, Language = Language,
            Content = new StackPanel { Margin = new Thickness(18), Children = { title, time, note, buttons } } };
        alarmAlert = alert;
        stop.Click += (_, _) => alert.Close();
        snooze.Click += (_, _) =>
        {
            var alarms = settings.Alarms.Select(item => item.Id == alarm.Id
                ? item with { SnoozeUntil = DateTimeOffset.UtcNow + AlarmSnooze } : item).ToArray();
            if (SaveAlarms(alarms))
                alert.Close();
            else
                note.Text = Ui.Format("SaveSettingsError", "");
        };
        alert.Closed += (_, _) =>
        {
            alarmAudio.Dispose();
            alarmAlert = null;
            ringingAlarm = null;
            if (!closing)
                Dispatcher.BeginInvoke(ShowNextAlarm);
        };
        alert.Show();
        if (!alarmAudio.Play(alarm.Tone, alarm.Volume, loop: true))
            note.Text = Ui["AlarmAudioUnavailable"];
    }

    private void UpdateWidgetAlarmIndicator() =>
        widgets.SetAlarmActive(settings.Alarms.Any(alarm => alarm.Enabled || alarm.SnoozeUntil is not null));

    private void ManageAlarmsClick(object sender, RoutedEventArgs e) => ManageAlarms(this);

    private void ManageAlarms(Window owner)
    {
        var list = new ListBox { MinHeight = 155, MaxHeight = 300 };
        var add = AlarmButton("AddAlarm");
        var edit = AlarmButton("EditAlarm");
        var remove = AlarmButton("DeleteAlarm");
        var close = AlarmButton("Close");
        close.IsCancel = true;
        var message = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var manager = new Window { Owner = owner, Title = Ui["ManageAlarms"], Width = 500, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false, Language = Language,
            Content = new StackPanel { Margin = new Thickness(16), Children =
            {
                list, new WrapPanel { Margin = new Thickness(0, 10, 0, 0), Children = { add, edit, remove, close } }, message
            } } };
        add.Click += (_, _) =>
        {
            var next = DateTime.Now.AddMinutes(1);
            Edit(new ClockAlarm { Time = TimeOnly.FromDateTime(next), Date = DateOnly.FromDateTime(next) }, adding: true);
        };
        edit.Click += (_, _) =>
        {
            if (list.SelectedItem is AlarmRow row)
                Edit(row.Alarm, adding: false);
        };
        remove.Click += (_, _) =>
        {
            if (list.SelectedItem is not AlarmRow row || !ConfirmAlarmDeletion(manager, row.Alarm))
                return;
            if (TrySave(settings.Alarms.Where(alarm => alarm.Id != row.Alarm.Id).ToArray()))
                CancelAlert(row.Alarm.Id);
        };
        list.SelectionChanged += (_, _) => edit.IsEnabled = remove.IsEnabled = list.SelectedItem is AlarmRow;
        list.DisplayMemberPath = nameof(AlarmRow.Label);
        AlarmListChanged += Refresh;
        try
        {
            Refresh();
            manager.ShowDialog();
        }
        finally
        {
            AlarmListChanged -= Refresh;
        }

        void Refresh()
        {
            var selected = (list.SelectedItem as AlarmRow)?.Alarm.Id;
            var rows = settings.Alarms.Select(alarm =>
            {
                var repeat = alarm.Repeat switch
                {
                    AlarmRepeat.Once => alarm.Date.ToString("d", Ui.Culture),
                    AlarmRepeat.Daily => Ui["AlarmDaily"],
                    AlarmRepeat.Weekdays => Ui["AlarmWeekdays"],
                    _ => string.Join(", ", Enumerable.Range(0, 7).Where(day => (alarm.Days & (1 << day)) != 0)
                        .Select(day => Ui.Culture.DateTimeFormat.AbbreviatedDayNames[day]))
                };
                var state = alarm.SnoozeUntil is not null ? "AlarmSnoozed" : alarm.Enabled ? "AlarmEnabled" : "AlarmDisabled";
                return new AlarmRow(alarm,
                    $"{alarm.Time.ToString("HH:mm", Ui.Culture)}  ·  {AlarmName(alarm)}  ·  {repeat}  ·  {Ui[state]}");
            }).ToArray();
            list.ItemsSource = rows;
            list.SelectedItem = rows.FirstOrDefault(row => row.Alarm.Id == selected) ?? rows.FirstOrDefault();
            edit.IsEnabled = remove.IsEnabled = list.SelectedItem is AlarmRow;
        }
        bool TrySave(ClockAlarm[] alarms)
        {
            bool saved = SaveAlarms(alarms);
            message.Text = saved ? "" : Ui.Format("SaveSettingsError", "");
            return saved;
        }
        void Edit(ClockAlarm original, bool adding)
        {
            var editor = new AlarmEditorWindow(manager, original, Ui,
                (tone, volume) => alarmAlert is null && alarmAudio.Play(tone, volume, loop: false));
            try
            {
                if (editor.ShowDialog() != true)
                    return;
                var updated = editor.Alarm;
                if (adding)
                {
                    TrySave([.. settings.Alarms, updated]);
                    return;
                }
                var current = settings.Alarms.First(alarm => alarm.Id == original.Id);
                bool sameSchedule = current.Time == updated.Time && current.Date == updated.Date
                    && current.Repeat == updated.Repeat && current.Days == updated.Days;
                updated = updated with { SnoozeUntil = null, LastFired = sameSchedule ? current.LastFired : null };
                if (TrySave(settings.Alarms.Select(alarm => alarm.Id == updated.Id ? updated : alarm).ToArray()))
                    CancelAlert(updated.Id);
            }
            finally
            {
                if (alarmAlert is null)
                    alarmAudio.Dispose();
            }
        }
    }

    private string AlarmName(ClockAlarm alarm) => string.IsNullOrEmpty(alarm.Name) ? Ui["AlarmAlert"] : alarm.Name;

    private bool ConfirmAlarmDeletion(Window owner, ClockAlarm alarm)
    {
        var remove = AlarmButton("DeleteAlarm");
        var cancel = AlarmButton("Cancel");
        cancel.IsCancel = true;
        cancel.IsDefault = true;
        var confirmation = new Window { Owner = owner, Title = Ui["DeleteAlarm"], Width = 360,
            SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner, Language = owner.Language,
            Content = new StackPanel { Margin = new Thickness(16), Children =
            {
                new TextBlock { Text = Ui.Format("AlarmDeleteConfirm", AlarmName(alarm)), TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 12) },
                new WrapPanel { Children = { remove, cancel } }
            } } };
        remove.Click += (_, _) => confirmation.DialogResult = true;
        return confirmation.ShowDialog() == true;
    }

    private Button AlarmButton(string key) => new() { Content = Ui[key], Padding = new Thickness(10, 5, 10, 5),
        Margin = new Thickness(0, 0, 8, 0) };

    private void CancelAlert(Guid id)
    {
        int queued = alarmQueue.Count;
        for (int index = 0; index < queued; index++)
        {
            var candidate = alarmQueue.Dequeue();
            if (candidate != id)
                alarmQueue.Enqueue(candidate);
        }
        if (ringingAlarm == id)
            alarmAlert?.Close();
    }

    private void DisposeAlarms()
    {
        alarmTimer.Stop();
        alarmTimer.Tick -= AlarmTick;
        alarmAlert?.Close();
        alarmAudio.Dispose();
    }

    private sealed record AlarmRow(ClockAlarm Alarm, string Label);
}
