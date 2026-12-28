using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace WallpaperDesk;

internal sealed class AlarmEditorWindow : Window
{
    internal ClockAlarm Alarm { get; private set; }

    internal AlarmEditorWindow(Window owner, ClockAlarm alarm, UiText ui, Func<AlarmTone, int, bool> preview)
    {
        Alarm = alarm;
        Owner = owner;
        Title = ui["EditAlarm"];
        Language = owner.Language;
        Width = 465;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        var name = new TextBox { Name = "AlarmNameBox", Text = alarm.Name, MaxLength = 80 };
        var hour = Number(24, alarm.Time.Hour, "AlarmHour");
        var minute = Number(60, alarm.Time.Minute, "AlarmMinute");
        var time = new StackPanel { Orientation = Orientation.Horizontal, Children =
            { hour, new TextBlock { Text = ":", Margin = new Thickness(5, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center }, minute } };
        var enabled = new CheckBox { Content = ui["AlarmEnabled"], IsChecked = alarm.Enabled, Margin = new Thickness(0, 10, 0, 0) };
        var repeat = new ComboBox { Name = "AlarmRepeatBox", ItemsSource = new[] { ui["AlarmOnce"], ui["AlarmDaily"], ui["AlarmWeekdays"], ui["AlarmDays"] },
            SelectedIndex = (int)alarm.Repeat };
        var date = new DatePicker { SelectedDate = alarm.Date.ToDateTime(TimeOnly.MinValue) };
        var dateGroup = new StackPanel { Children = { Label("Date", date), date } };
        var days = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        var dayBoxes = new CheckBox[7];
        int firstDay = (int)ui.Culture.DateTimeFormat.FirstDayOfWeek;
        for (int index = 0; index < dayBoxes.Length; index++)
        {
            int day = (firstDay + index) % 7;
            var box = new CheckBox { Content = ui.Culture.DateTimeFormat.DayNames[day],
                IsChecked = (alarm.Days & (1 << day)) != 0, Margin = new Thickness(0, 0, 12, 5) };
            dayBoxes[day] = box;
            days.Children.Add(box);
        }
        var tone = new ComboBox { ItemsSource = new[] { ui["AlarmChime"], ui["AlarmBeep"], ui["AlarmPulse"] },
            SelectedIndex = (int)alarm.Tone };
        var volume = new Slider { Minimum = 0, Maximum = 100, Value = alarm.Volume,
            SmallChange = 1, LargeChange = 10, TickFrequency = 1, IsSnapToTickEnabled = true, Width = 180 };
        var percent = new TextBlock { Margin = new Thickness(8, 0, 8, 0), MinWidth = 44, VerticalAlignment = VerticalAlignment.Center };
        var listen = new Button { Content = ui["AlarmPreview"], Padding = new Thickness(10, 4, 10, 4) };
        var sound = new WrapPanel { Children = { volume, percent, listen } };
        var message = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        var save = new Button { Content = ui["AlarmSave"], IsDefault = true, Padding = new Thickness(12, 5, 12, 5) };
        var cancel = new Button { Content = ui["Cancel"], IsCancel = true, Padding = new Thickness(12, 5, 12, 5),
            Margin = new Thickness(8, 0, 0, 0) };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0), Children = { save, cancel } };
        Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content =
            new StackPanel { Margin = new Thickness(16), Children =
            {
                Label("AlarmName", name), name, Label("AlarmTime", hour), time, enabled,
                Label("AlarmRepeat", repeat), repeat, dateGroup, days, Label("AlarmSound", tone), tone,
                Label("AlarmVolume", volume), sound, message, buttons
            } } };
        MaxHeight = SystemParameters.WorkArea.Height;
        repeat.SelectionChanged += (_, _) => RenderRepeat();
        volume.ValueChanged += (_, _) => RenderVolume();
        date.DateValidationError += (_, e) => { e.ThrowException = false; message.Text = ui["AlarmInvalidDate"]; };
        listen.Click += (_, _) =>
            message.Text = preview((AlarmTone)tone.SelectedIndex, (int)volume.Value) ? "" : ui["AlarmAudioUnavailable"];
        save.Click += (_, _) =>
        {
            var pattern = (AlarmRepeat)repeat.SelectedIndex;
            var at = new TimeOnly(hour.SelectedIndex, minute.SelectedIndex);
            var day = DateOnly.FromDateTime(date.SelectedDate ?? DateTime.Today);
            var mask = 0;
            for (int i = 0; i < dayBoxes.Length; i++)
                if (dayBoxes[i].IsChecked == true)
                    mask |= 1 << i;
            if (pattern == AlarmRepeat.SelectedDays && mask == 0)
            {
                message.Text = ui["AlarmPickDays"];
                return;
            }
            if (pattern == AlarmRepeat.Once && enabled.IsChecked == true
                && (date.SelectedDate is null || day.ToDateTime(at) <= DateTime.Now))
            {
                message.Text = ui["AlarmInvalidDate"];
                return;
            }
            Alarm = alarm with { Name = name.Text.Trim(), Time = at, Date = day, Enabled = enabled.IsChecked == true,
                Repeat = pattern, Days = mask, Tone = (AlarmTone)tone.SelectedIndex, Volume = (int)volume.Value };
            DialogResult = true;
        };
        RenderRepeat();
        RenderVolume();
        Loaded += (_, _) => name.Focus();

        Label Label(string key, Control target) => new() { Content = ui[key], Target = target };
        ComboBox Number(int max, int selected, string key)
        {
            var box = new ComboBox { Width = 76, ItemsSource = Enumerable.Range(0, max)
                .Select(value => value.ToString("00", CultureInfo.InvariantCulture)), SelectedIndex = selected };
            AutomationProperties.SetName(box, ui[key]);
            return box;
        }
        void RenderRepeat()
        {
            dateGroup.Visibility = repeat.SelectedIndex == (int)AlarmRepeat.Once ? Visibility.Visible : Visibility.Collapsed;
            days.Visibility = repeat.SelectedIndex == (int)AlarmRepeat.SelectedDays ? Visibility.Visible : Visibility.Collapsed;
        }
        void RenderVolume() => percent.Text = (volume.Value / 100).ToString("P0", ui.Culture);
    }
}
