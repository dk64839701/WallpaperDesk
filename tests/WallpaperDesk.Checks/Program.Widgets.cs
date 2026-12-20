using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using WallpaperDesk;

internal static partial class Program
{
    private static readonly WidgetPoint DatePosition = new(-420, 80);
    private static readonly WidgetPoint ClockPosition = new(430, 260);
    private static readonly WidgetPoint CalendarPosition = new(680, 420);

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

        var now = new DateTime(2024, 2, 29, 23, 7, 9);
        Require(WidgetCalendar.FormatDate(now, WidgetDateFormat.Iso) == "2024-02-29 목요일",
            "date includes the localized weekday");
        Require(WidgetCalendar.FormatClock(now, true, false) == "23:07"
            && WidgetCalendar.FormatClock(now, false, true) == "오후 11:07:09", "clock formats and seconds");

        var sample = new WidgetWindow(WidgetKind.Calendar, _ => { });
        try
        {
            sample.ApplyStyle(new WidgetStyle { FontSize = 18, Scale = 120, Foreground = "#F0E0C0", BackgroundOpacity = 50 });
            sample.Render(new WidgetSettings { FirstDayOfWeek = DayOfWeek.Monday }, now, leapMonth);
            var frame = (Border)sample.Content;
            var todayCell = Descendants<Border>(frame).Single(cell => AutomationProperties.GetName(cell) == "오늘 29일");
            Require(((SolidColorBrush)todayCell.BorderBrush).Color == Color.FromRgb(240, 224, 192)
                && ((SolidColorBrush)frame.Background).Color.A == 128
                && ((ScaleTransform)frame.LayoutTransform).ScaleX == 1.2
                && sample.FontSize == 18, "calendar renders today's highlight, appearance and scale");
            sample.Render(new WidgetSettings(), now, new DateOnly(2024, 1, 1));
            Require(Descendants<Border>(frame).All(cell => !AutomationProperties.GetName(cell).StartsWith("오늘")),
                "different month has no today highlight");
        }
        finally
        {
            sample.Close();
        }
        Console.WriteLine("PASS: date and clock formats, calendar leap month, navigation and today highlight.");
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
            && existing.Settings.Widgets == new WidgetSettings() && File.ReadAllText(legacy) == original,
            "a Phase 1 settings file loads with widget defaults without being rewritten");
        store.Save(existing.Settings with
        {
            Widgets = existing.Settings.Widgets with
            {
                Date = new WidgetStyle { Position = DatePosition, Font = "Tahoma" },
                Clock = new WidgetStyle { Position = ClockPosition, Font = "Consolas" },
                Calendar = new WidgetStyle { Position = CalendarPosition, Font = "Verdana" }
            }
        });

        var window = new MainWindow(directory);
        try
        {
            Control<CheckBox>(window, "DateVisible").IsChecked = true;
            Control<CheckBox>(window, "ClockVisible").IsChecked = true;
            Control<CheckBox>(window, "ClockVisible").IsChecked = false;
            Control<CheckBox>(window, "CalendarVisible").IsChecked = true;
            Control<CheckBox>(window, "Clock24Hour").IsChecked = false;
            Control<CheckBox>(window, "ClockSeconds").IsChecked = true;
            Control<ComboBox>(window, "DateFormatBox").SelectedIndex = (int)WidgetDateFormat.Iso;
            Control<ComboBox>(window, "CalendarFirstDay").SelectedIndex = (int)DayOfWeek.Monday;
            EditAppearance(window, WidgetKind.Date, 21, 125, "#DDFFCC", "#201030", 37, false);
            EditAppearance(window, WidgetKind.Clock, 49, 80, "#AAEEDD", "#182020", 0, true);
            EditAppearance(window, WidgetKind.Calendar, 18, 145, "#FEDCBA", "#123456", 100, false);
        }
        finally
        {
            window.Close();
        }
        Require(RunChild("--widgets-restored", directory) == 0, "widget configuration and controls survive process restart");
        Console.WriteLine("PASS: Phase 1 settings migration and separate-process widget settings restore.");
    }

    private static void EditAppearance(MainWindow window, WidgetKind kind, int size, int scale,
        string foreground, string background, int opacity, bool locked)
    {
        Control<ComboBox>(window, "WidgetTarget").SelectedIndex = (int)kind;
        Control<TextBox>(window, "WidgetFontSize").Text = size.ToString(CultureInfo.InvariantCulture);
        Control<TextBox>(window, "WidgetScale").Text = scale.ToString(CultureInfo.InvariantCulture);
        Control<TextBox>(window, "WidgetForeground").Text = foreground;
        Control<TextBox>(window, "WidgetBackground").Text = background;
        Control<TextBox>(window, "WidgetOpacity").Text = opacity.ToString(CultureInfo.InvariantCulture);
        Control<CheckBox>(window, "WidgetLocked").IsChecked = locked;
    }

    private static void VerifyRestoredWidgets(string directory)
    {
        var loaded = new SettingsStore(directory).Load();
        Require(!loaded.Recovered && loaded.Settings.Order == PhotoOrder.Sequential
            && loaded.Settings.Interval == TimeSpan.FromSeconds(12) && loaded.Settings.Paused,
            "widget edits preserve the existing wallpaper settings");
        var options = loaded.Settings.Widgets;
        Require(options.ShowDate && !options.ShowClock && options.ShowCalendar && !options.Use24Hour && options.ShowSeconds
            && options.DateFormat == WidgetDateFormat.Iso && options.FirstDayOfWeek == DayOfWeek.Monday,
            "restore visibility and formatting options");
        Require(options.Date == Expected(DatePosition, "Tahoma", 21, 125, "#DDFFCC", "#201030", 37, false)
            && options.Clock == Expected(ClockPosition, "Consolas", 49, 80, "#AAEEDD", "#182020", 0, true)
            && options.Calendar == Expected(CalendarPosition, "Verdana", 18, 145, "#FEDCBA", "#123456", 100, false),
            "restore each widget's position, scale, font, colors, opacity and lock");
        var window = new MainWindow(directory);
        try
        {
            Require(Control<CheckBox>(window, "DateVisible").IsChecked == true
                && Control<CheckBox>(window, "ClockVisible").IsChecked == false
                && Control<CheckBox>(window, "CalendarVisible").IsChecked == true, "settings window restores visibility");
            Control<ComboBox>(window, "WidgetTarget").SelectedIndex = (int)WidgetKind.Calendar;
            Require(Control<TextBox>(window, "WidgetScale").Text == "145"
                && Control<ComboBox>(window, "WidgetFont").SelectedItem as string == "Verdana"
                && Control<TextBlock>(window, "WidgetPositionHint").Text.Contains("(680, 420)")
                && Control<CheckBox>(window, "WidgetLocked").IsChecked == false, "settings window restores calendar appearance");
        }
        finally
        {
            window.Close();
        }
    }

    private static WidgetStyle Expected(WidgetPoint point, string font, int size, int scale,
        string foreground, string background, int opacity, bool locked) => new()
    {
        Position = point, Font = font, FontSize = size, Scale = scale, Foreground = foreground,
        Background = background, BackgroundOpacity = opacity, Locked = locked
    };

    private static T Control<T>(MainWindow window, string name) where T : DependencyObject => (T)window.FindName(name);
}
