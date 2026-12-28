using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using WallpaperDesk;
using MonitorRect = WallpaperDesk.WidgetNative.Rect;

internal static partial class Program
{
    private static readonly WidgetPoint DatePosition = new(-420, 80);
    private static readonly WidgetPoint ClockPosition = new(430, 260);
    private static readonly WidgetPoint CalendarPosition = new(680, 420);
    private static readonly WidgetDisplay Primary = new("PRIMARY", "Primary",
        new MonitorRect { Right = 1920, Bottom = 1080 }, new MonitorRect { Right = 1920, Bottom = 1040 }, true);
    private static readonly WidgetDisplay Secondary = new("SECONDARY", "Secondary",
        new MonitorRect { Left = -1280, Top = -200, Right = 0, Bottom = 824 },
        new MonitorRect { Left = -1280, Top = -200, Right = 0, Bottom = 784 }, false);

    private static void CheckWidgetCalendar()
    {
        var leapMonth = new DateOnly(2024, 2, 1);
        var actual = WidgetCalendar.Days(leapMonth, DayOfWeek.Monday);
        Require(actual.Length == 42 && actual[3] == 1 && actual[31] == 29
            && actual.Count(day => day.HasValue) == 29, "February 2024 layout includes leap day");
        var sunday = WidgetCalendar.Days(leapMonth, DayOfWeek.Sunday);
        Require(sunday[4] == 1 && sunday[32] == 29, "first weekday offsets the entire month");
        var calendar = new WidgetCalendar();
        var today = new DateOnly(2024, 1, 12);
        calendar.Navigate(-1, today);
        Require(calendar.DisplayedMonth(today) == new DateOnly(2023, 12, 1), "previous month across year boundary");
        calendar.Navigate(1, today);
        calendar.Navigate(1, today);
        Require(calendar.DisplayedMonth(today) == leapMonth, "next month");
        calendar.Navigate(0, today);
        Require(calendar.DisplayedMonth(today) == new DateOnly(2024, 1, 1)
            && calendar.DisplayedMonth(new DateOnly(2024, 2, 1)) == leapMonth, "today follows future month rollover");
        calendar.SelectMonth(new DateOnly(2040, 10, 25));
        Require(calendar.DisplayedMonth(today) == new DateOnly(2040, 10, 1), "direct year and month navigation");
        calendar.Navigate(1, today);
        Require(calendar.DisplayedMonth(today) == new DateOnly(2040, 11, 1), "next month follows the selected month");
        calendar.Navigate(0, today);
        Require(calendar.DisplayedMonth(today) == new DateOnly(2024, 1, 1), "return to the current month after a jump");

        var now = new DateTime(2024, 2, 29, 23, 7, 9);
        Require(WidgetCalendar.FormatDate(now, WidgetDateFormat.Iso) == "2024-02-29 목요일",
            "date includes the localized weekday");
        string[] weekdays = ["일", "월", "화", "수", "목", "금", "토"];
        var weekStart = new DateTime(2026, 12, 20);
        for (int index = 0; index < weekdays.Length; index++)
        {
            var date = weekStart.AddDays(index);
            Require(WidgetCalendar.FormatDate(date, WidgetDateFormat.IsoWeekday) == $"2026-12-{date.Day} ({weekdays[index]})",
                $"ISO date with one-letter Korean weekday for {date.DayOfWeek}");
        }
        Require(WidgetCalendar.FormatDate(now, WidgetDateFormat.Full) == "2024년 2월 29일 목요일"
            && WidgetCalendar.FormatDate(now, WidgetDateFormat.Short) == $"2{WidgetCalendar.Culture.DateTimeFormat.DateSeparator}29 (목)",
            "retain existing date formats and their localized separator");
        Require(WidgetCalendar.FormatClock(now, true, false) == "23:07"
            && WidgetCalendar.FormatClock(now, false, true) == "오후 11:07:09", "clock formats and seconds");

        var sample = new WidgetWindow(WidgetPanel.Calendar, Primary, _ => { });
        try
        {
            sample.ApplyAppearance(new WidgetSettings
            {
                Calendar = new WidgetStyle { FontSize = 18, Scale = 120, Foreground = "#F0E0C0", BackgroundOpacity = 50 }
            });
            sample.Render(new WidgetSettings { FirstDayOfWeek = DayOfWeek.Monday }, now, leapMonth);
            var frame = (Border)((Viewbox)sample.Content).Child;
            var todayCell = Descendants<Border>(frame).Single(cell => AutomationProperties.GetName(cell) == "오늘 29일");
            Require(((SolidColorBrush)todayCell.BorderBrush).Color == Color.FromRgb(240, 224, 192)
                && ((SolidColorBrush)frame.Background).Color.A == 128
                && ((ScaleTransform)frame.LayoutTransform).ScaleX == 1.2
                && sample.FontSize == 18, "calendar renders today's highlight, appearance and scale");
            sample.ApplyAppearance(new WidgetSettings
            {
                Calendar = new WidgetStyle { Foreground = "#F0E0C0", BackgroundOpacity = 0 }
            });
            Require(((SolidColorBrush)frame.Background).Color.A == 0
                && ((SolidColorBrush)sample.Foreground).Color.A == 255
                && frame.Opacity == 1, "a transparent calendar background keeps the calendar text opaque");
            sample.Render(new WidgetSettings(), now, new DateOnly(2024, 1, 1));
            Require(Descendants<Border>(frame).All(cell => !AutomationProperties.GetName(cell).StartsWith("오늘")),
                "different month has no today highlight");
        }
        finally
        {
            sample.Close();
        }

        var combined = new WidgetWindow(WidgetPanel.DateClock, Secondary, _ => { });
        try
        {
            var options = new WidgetSettings
            {
                ShowDate = true, ShowClock = true, Use24Hour = false, DateFormat = WidgetDateFormat.IsoWeekday,
                Date = new WidgetStyle { Font = "Tahoma", FontSize = 21, Foreground = "#DDEEFF" },
                Clock = new WidgetStyle { Font = "Consolas", FontSize = 49, Foreground = "#FFBB22" },
                DateClockFrame = new WidgetFrame(100, "#182020", 0, true)
            };
            combined.ApplyAppearance(options);
            combined.Render(options, now, leapMonth);
            var labels = Descendants<TextBlock>((Viewbox)combined.Content).Where(label => label.Name.Length > 0).ToArray();
            Require(labels.Length == 2 && labels[0].Text == "오후 11:07" && labels[1].Text == "2024-02-29 (목)",
                "one widget renders the clock above the date");
            Require(labels[0].FontFamily.Source == "Consolas" && labels[0].FontSize == 49
                && ((SolidColorBrush)labels[0].Foreground).Color == Color.FromRgb(255, 187, 34)
                && labels[1].FontFamily.Source == "Tahoma" && labels[1].FontSize == 21
                && ((SolidColorBrush)labels[1].Foreground).Color == Color.FromRgb(221, 238, 255),
                "independent fonts, sizes, and colors");
            var frame = (Border)((Viewbox)combined.Content).Child;
            Require(((SolidColorBrush)frame.Background).Color.A == 0 && frame.Opacity == 1,
                "the date and clock background can be transparent without fading either readout");
            combined.ApplyAppearance(options with { ShowClock = false });
            Require(labels[0].Visibility == Visibility.Collapsed && labels[1].Visibility == Visibility.Visible,
                "the combined widget can hide only the clock");
        }
        finally
        {
            combined.Close();
        }
        Console.WriteLine("PASS: combined widget, all date formats, calendar leap month, navigation and today highlight.");
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject element) where T : DependencyObject
    {
        foreach (var child in LogicalTreeHelper.GetChildren(element).OfType<DependencyObject>())
        {
            if (child is T match)
                yield return match;
            foreach (var descendant in Descendants<T>(child))
                yield return descendant;
        }
    }

    private static void CheckWidgetSettings(string directory)
    {
        Directory.CreateDirectory(directory);
        var store = new SettingsStore(directory);
        var legacy = Path.Combine(directory, "settings.json");
        const string original = """{"IntervalValue":12,"IntervalUnit":"Seconds","Order":"Sequential","Paused":true}""";
        File.WriteAllText(legacy, original);
        var existing = store.Load();
        Require(!existing.Recovered && existing.Settings.Interval == TimeSpan.FromSeconds(12)
            && existing.Settings.Widgets.Positions.Count == 0 && !existing.Settings.Widgets.ShowClock
            && File.ReadAllText(legacy) == original,
            "a Phase 1 settings file loads with widget defaults without being rewritten");
        store.Save(existing.Settings with
        {
            Widgets = existing.Settings.Widgets with
            {
                ShowClock = true,
                Date = new WidgetStyle { Position = DatePosition, Font = "Tahoma" },
                Clock = new WidgetStyle { Position = ClockPosition, Font = "Consolas", Scale = 90, Locked = false },
                Calendar = new WidgetStyle { Position = CalendarPosition, Font = "Verdana" }
            }
        });
        var phase2 = store.Load().Settings.Widgets;
        var moved = phase2.MigratePositions([Primary, Secondary]);
        Require(moved.Date.Position is null && moved.Clock.Position is null && moved.Calendar.Position is null
            && moved.Location(WidgetPanel.DateClock, Primary.Id)?.ToScreen(Primary.WorkArea) == ClockPosition
            && moved.Location(WidgetPanel.Calendar, Primary.Id)?.ToScreen(Primary.WorkArea) == CalendarPosition
            && moved.Frame(WidgetPanel.DateClock).Scale == 90 && !moved.Frame(WidgetPanel.DateClock).Locked
            && moved.Date.Font == "Tahoma" && moved.Clock.Font == "Consolas" && moved.Calendar.Font == "Verdana",
            "migrate existing positions and frame appearance, choosing the visible clock when merging");
        var dateOnly = (phase2 with { ShowClock = false, ShowDate = true }).MigratePositions([Primary, Secondary]);
        Require(dateOnly.Location(WidgetPanel.DateClock, Secondary.Id)?.ToScreen(Secondary.WorkArea) == DatePosition,
            "migrate a date-only widget to its original monitor");
        Require(ReferenceEquals(moved.MigratePositions([Primary, Secondary]), moved), "migration is applied once");
        moved = moved.WithLocation(WidgetPanel.DateClock, Secondary.Id, new WidgetLocation(0.4, 0.3))
            .WithLocation(WidgetPanel.Calendar, Secondary.Id, new WidgetLocation(0.2, 0.8));
        store.Save(existing.Settings with { Widgets = moved });

        var window = new MainWindow(directory);
        try
        {
            Control<CheckBox>(window, "DateVisible").IsChecked = true;
            Control<CheckBox>(window, "ClockVisible").IsChecked = true;
            Control<CheckBox>(window, "ClockVisible").IsChecked = false;
            Control<CheckBox>(window, "CalendarVisible").IsChecked = true;
            Control<CheckBox>(window, "Clock24Hour").IsChecked = false;
            Control<CheckBox>(window, "ClockSeconds").IsChecked = true;
            Control<ComboBox>(window, "DateFormatBox").SelectedIndex = (int)WidgetDateFormat.IsoWeekday;
            Control<ComboBox>(window, "CalendarFirstDay").SelectedIndex = (int)DayOfWeek.Monday;
            EditAppearance(window, WidgetKind.Date, 21, 125, "#DDFFCC", "#201030", 37, false);
            EditAppearance(window, WidgetKind.Clock, 49, 80, "#AAEEDD", "#000000", 0, true);
            SetBackgroundRgb(window, 0x18, 0x20, 0x20);
            EditAppearance(window, WidgetKind.Calendar, 18, 145, "#FEDCBA", "#000000", 100, false);
            SetBackgroundRgb(window, 0x12, 0x34, 0x56);
            Control<ComboBox>(window, "WidgetTarget").SelectedIndex = (int)WidgetKind.Date;
            Require(Control<TextBox>(window, "WidgetBackground").Text == "#182020"
                && Control<Slider>(window, "WidgetOpacity").Value == 0
                && Control<Slider>(window, "WidgetRed").Value == 0x18, "date and clock share a frame distinct from the calendar");
        }
        finally
        {
            window.Close();
        }
        Require(RunChild("--widgets-restored", directory) == 0, "widget configuration and controls survive process restart");
        Console.WriteLine("PASS: legacy settings migration and separate-process restoration of monitor positions, formatting and appearance.");
    }

    private static void EditAppearance(MainWindow window, WidgetKind kind, int size, int scale,
        string foreground, string background, int opacity, bool locked)
    {
        Control<ComboBox>(window, "WidgetTarget").SelectedIndex = (int)kind;
        Control<TextBox>(window, "WidgetFontSize").Text = size.ToString(CultureInfo.InvariantCulture);
        Control<TextBox>(window, "WidgetScale").Text = scale.ToString(CultureInfo.InvariantCulture);
        Control<TextBox>(window, "WidgetForeground").Text = foreground;
        Control<TextBox>(window, "WidgetBackground").Text = background;
        Control<Slider>(window, "WidgetOpacity").Value = opacity;
        Control<CheckBox>(window, "WidgetLocked").IsChecked = locked;
    }

    private static void SetBackgroundRgb(MainWindow window, int red, int green, int blue)
    {
        Control<Slider>(window, "WidgetRed").Value = red;
        Control<Slider>(window, "WidgetGreen").Value = green;
        Control<Slider>(window, "WidgetBlue").Value = blue;
    }

    private static void VerifyRestoredWidgets(string directory)
    {
        var loaded = new SettingsStore(directory).Load();
        Require(!loaded.Recovered && loaded.Settings.Order == PhotoOrder.Sequential
            && loaded.Settings.Interval == TimeSpan.FromSeconds(12) && loaded.Settings.Paused,
            "widget edits preserve the existing wallpaper settings");
        var options = loaded.Settings.Widgets;
        Require(options.ShowDate && !options.ShowClock && options.ShowCalendar && !options.Use24Hour && options.ShowSeconds
            && options.DateFormat == WidgetDateFormat.IsoWeekday && options.FirstDayOfWeek == DayOfWeek.Monday,
            "restore visibility and formatting options");
        Require(options.Date is { Font: "Tahoma", FontSize: 21, Foreground: "#DDFFCC" }
            && options.Clock is { Font: "Consolas", FontSize: 49, Foreground: "#AAEEDD" }
            && options.Calendar is { Font: "Verdana", FontSize: 18, Foreground: "#FEDCBA" }
            && options.Frame(WidgetPanel.DateClock) == new WidgetFrame(80, "#182020", 0, true)
            && options.Frame(WidgetPanel.Calendar) == new WidgetFrame(145, "#123456", 100, false),
            "restore each readout style and both panels' shared frames and locks");
        Require(options.Location(WidgetPanel.DateClock, Primary.Id)?.ToScreen(Primary.WorkArea) == ClockPosition
            && options.Location(WidgetPanel.Calendar, Primary.Id)?.ToScreen(Primary.WorkArea) == CalendarPosition
            && options.Location(WidgetPanel.DateClock, Secondary.Id) == new WidgetLocation(0.4, 0.3)
            && options.Location(WidgetPanel.Calendar, Secondary.Id) == new WidgetLocation(0.2, 0.8),
            "restore independent monitor locations for both panels");
        var window = new MainWindow(directory);
        try
        {
            Require(Control<CheckBox>(window, "DateVisible").IsChecked == true
                && Control<CheckBox>(window, "ClockVisible").IsChecked == false
                && Control<CheckBox>(window, "CalendarVisible").IsChecked == true, "settings window restores visibility");
            Control<ComboBox>(window, "WidgetTarget").SelectedIndex = (int)WidgetKind.Calendar;
            Require(Control<TextBox>(window, "WidgetScale").Text == "145"
                && Control<ComboBox>(window, "WidgetFont").SelectedItem as string == "Verdana"
                && Control<CheckBox>(window, "WidgetLocked").IsChecked == false
                && Control<TextBox>(window, "WidgetBackground").Text == "#123456"
                && Control<Slider>(window, "WidgetOpacity").Value == 100
                && Control<Slider>(window, "WidgetBlue").Value == 0x56, "settings window restores calendar appearance");
            Require(Control<ComboBox>(window, "DateFormatBox").SelectedItem is "2026-12-20 (일)",
                "date format dropdown displays and restores the new example");
        }
        finally
        {
            window.Close();
        }
    }

    private static void CheckMonitorGeometry()
    {
        var area = Secondary.WorkArea;
        var samePosition = new WidgetLocation(0.5, 0.25);
        Require(samePosition.ToScreen(area) == new WidgetPoint(-640, 46)
            && samePosition.ToScreen(Primary.WorkArea) == new WidgetPoint(960, 260), "same relative placement on different monitors");
        Require(WidgetLocation.FromScreen(area, samePosition.ToScreen(area)) == samePosition, "relative placement round trips");
        Require(WidgetDisplays.Clamp(area, new WidgetPoint(-80, -500), 300, 200) == new WidgetPoint(-300, -200),
            "clamp even when a monitor is left of and above the primary");
        var smaller = new MonitorRect { Left = -640, Top = -200, Right = 0, Bottom = 240 };
        Require(WidgetDisplays.Clamp(smaller, samePosition.ToScreen(smaller), 520, 300) == new WidgetPoint(-520, -90),
            "keep the widget in bounds after resolution or rendered size changes");
        var settings = new WidgetSettings().WithLocation(WidgetPanel.DateClock, Secondary.Id, samePosition)
            .WithLocation(WidgetPanel.Calendar, Secondary.Id, new WidgetLocation(0.8, 0.6));
        var reset = settings.WithLocation(WidgetPanel.DateClock, Secondary.Id, null);
        Require(reset.Location(WidgetPanel.DateClock, Secondary.Id) is null
            && reset.Location(WidgetPanel.Calendar, Secondary.Id) == new WidgetLocation(0.8, 0.6),
            "reset one panel without changing another panel's position");
        Require(ReferenceEquals(settings.MigratePositions([Primary]), settings)
            && settings.Location(WidgetPanel.DateClock, Secondary.Id) == samePosition, "disconnected monitor positions are retained");
        Console.WriteLine("PASS: relative multi-monitor geometry, off-screen clamping, disconnect retention and selective reset.");
    }

    private static T Control<T>(MainWindow window, string name) where T : DependencyObject => (T)window.FindName(name);
}
