using System.Globalization;

namespace WallpaperDesk;

internal sealed class WidgetCalendar
{
    internal static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("ko-KR");

    // A null selection follows the current month as the local date changes.
    public DateOnly? SelectedMonth { get; private set; }

    public DateOnly DisplayedMonth(DateOnly today) => SelectedMonth ?? FirstOfMonth(today);

    public void Navigate(int delta, DateOnly today)
    {
        var month = DisplayedMonth(today);
        if (delta == 0)
            SelectedMonth = null;
        else if (!(delta < 0 && month.Year == 1 && month.Month == 1)
            && !(delta > 0 && month.Year == 9999 && month.Month == 12))
            SelectedMonth = month.AddMonths(delta);
    }

    public static int?[] Days(DateOnly month, DayOfWeek firstDay)
    {
        var days = new int?[42];
        int start = ((int)FirstOfMonth(month).DayOfWeek - (int)firstDay + 7) % 7;
        for (int day = 1; day <= DateTime.DaysInMonth(month.Year, month.Month); day++)
            days[start + day - 1] = day;
        return days;
    }

    public static string FormatDate(DateTime time, WidgetDateFormat format) => time.ToString(format switch
    {
        WidgetDateFormat.Iso => "yyyy-MM-dd dddd",
        WidgetDateFormat.Short => "M/d (ddd)",
        WidgetDateFormat.IsoWeekday => "yyyy-MM-dd (ddd)",
        _ => "yyyy년 M월 d일 dddd"
    }, Culture);

    public static string FormatClock(DateTime time, bool use24Hour, bool seconds)
    {
        var pattern = use24Hour ? "HH:mm" : "tt h:mm";
        return time.ToString(seconds ? pattern + ":ss" : pattern, Culture);
    }

    private static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);
}
