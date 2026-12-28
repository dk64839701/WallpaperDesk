using System.Globalization;

namespace WallpaperDesk;

internal sealed class WidgetCalendar
{
    private static readonly UiText DefaultText = new(AppLanguage.Korean);
    internal static CultureInfo Culture => DefaultText.Culture;

    // A null selection follows the current month as the local date changes.
    public DateOnly? SelectedMonth { get; private set; }

    public DateOnly DisplayedMonth(DateOnly today) => SelectedMonth ?? FirstOfMonth(today);

    public void SelectMonth(DateOnly month) => SelectedMonth = FirstOfMonth(month);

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

    public static string FormatDate(DateTime time, WidgetDateFormat format, UiText? text = null)
    {
        text ??= DefaultText;
        if (text.Language is AppLanguage.Azerbaijani or AppLanguage.Turkish)
        {
            return time.ToString(format switch
            {
                WidgetDateFormat.Iso => "yyyy-MM-dd dddd",
                WidgetDateFormat.IsoWeekday => "yyyy-MM-dd (ddd)",
                WidgetDateFormat.Short => "dd/MM (ddd)",
                _ => "d MMMM yyyy dddd"
            }, text.Culture);
        }
        if (format == WidgetDateFormat.IsoWeekday)
            return time.ToString("yyyy-MM-dd (ddd)", Culture);
        return time.ToString(format switch
        {
            WidgetDateFormat.Iso => "yyyy-MM-dd dddd",
            WidgetDateFormat.Short => "M/d (ddd)",
            _ => text.Language == AppLanguage.English ? "dddd, MMMM d, yyyy" : "yyyy년 M월 d일 dddd"
        }, text.Culture);
    }

    public static string FormatClock(DateTime time, bool use24Hour, bool seconds, UiText? text = null)
    {
        text ??= DefaultText;
        var pattern = (use24Hour ? "HH:mm" : "h:mm") + (seconds ? ":ss" : "");
        if (!use24Hour)
            pattern = text.Language == AppLanguage.Korean ? "tt " + pattern : pattern + " tt";
        return time.ToString(pattern, text.Culture);
    }

    public static string FormatMonth(DateOnly month, UiText text) =>
        month.ToString(text.Language == AppLanguage.Korean ? "yyyy년 M월" : "MMMM yyyy", text.Culture);

    private static DateOnly FirstOfMonth(DateOnly date) => new(date.Year, date.Month, 1);
}
