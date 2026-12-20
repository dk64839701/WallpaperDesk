using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace WallpaperDesk;

public partial class MainWindow
{
    private readonly DesktopWidgets widgets;
    private bool updatingWidgets = true;
    private bool widgetsStarted;
    private string[]? systemFonts;

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        if (!widgetsStarted)
        {
            widgetsStarted = true;
            widgets.Apply(settings.Widgets);
        }
    }

    private void InitializeWidgetControls()
    {
        WidgetTarget.SelectedIndex = (int)WidgetKind.Date;
        widgets.MonthChanged += UpdateMonthLabel;
        UpdateWidgetControls();
        UpdateMonthLabel();
    }

    private void UpdateMonthLabel() => CalendarMonthLabel.Text = widgets.MonthLabel;

    private WidgetKind WidgetTargetKind => (WidgetKind)WidgetTarget.SelectedIndex;

    private void UpdateWidgetControls()
    {
        updatingWidgets = true;
        var options = settings.Widgets;
        DateVisible.IsChecked = options.ShowDate;
        ClockVisible.IsChecked = options.ShowClock;
        CalendarVisible.IsChecked = options.ShowCalendar;
        Clock24Hour.IsChecked = options.Use24Hour;
        ClockSeconds.IsChecked = options.ShowSeconds;
        DateFormatBox.SelectedIndex = (int)options.DateFormat;
        CalendarFirstDay.SelectedIndex = (int)options.FirstDayOfWeek;
        UpdateAppearance();
        updatingWidgets = false;
    }

    private void UpdateAppearance()
    {
        var style = settings.Widgets.Style(WidgetTargetKind);
        WidgetLocked.IsChecked = style.Locked;
        LoadFontChoices(style.Font);
        WidgetFontSize.Text = style.FontSize.ToString(CultureInfo.InvariantCulture);
        WidgetScale.Text = style.Scale.ToString(CultureInfo.InvariantCulture);
        WidgetForeground.Text = style.Foreground;
        WidgetBackground.Text = style.Background;
        WidgetOpacity.Text = style.BackgroundOpacity.ToString(CultureInfo.InvariantCulture);
        UpdatePositionHint();
    }

    private void UpdatePositionHint()
    {
        var style = settings.Widgets.Style(WidgetTargetKind);
        var position = style.Position is { } point ? $"저장된 위치 ({point.X}, {point.Y})" : "기본 위치";
        WidgetPositionHint.Text = style.Locked
            ? $"{position} · 잠금을 해제하면 바탕화면에서 끌어 옮길 수 있습니다."
            : $"{position} · 바탕화면에서 위젯을 끌어 옮기세요.";
    }

    private void LoadFontChoices(string font)
    {
        WidgetFont.ItemsSource = systemFonts?.Contains(font, StringComparer.OrdinalIgnoreCase) == true
            ? systemFonts : systemFonts is null ? [font] : new[] { font }.Concat(systemFonts).ToArray();
        WidgetFont.SelectedItem = WidgetFont.Items.Cast<string>().First(name => name.Equals(font, StringComparison.OrdinalIgnoreCase));
    }

    private void WidgetFontsOpened(object? sender, EventArgs e)
    {
        if (systemFonts is not null)
            return;
        systemFonts = Fonts.SystemFontFamilies.Select(font => font.Source).Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase).ToArray();
        updatingWidgets = true;
        LoadFontChoices(settings.Widgets.Style(WidgetTargetKind).Font);
        updatingWidgets = false;
    }

    private void WidgetTargetChanged(object sender, RoutedEventArgs e)
    {
        if (updatingWidgets || WidgetTarget.SelectedIndex < 0)
            return;
        updatingWidgets = true;
        UpdateAppearance();
        Status.Text = "";
        updatingWidgets = false;
    }

    private void WidgetOptionsChanged(object sender, RoutedEventArgs e)
    {
        if (updatingWidgets)
            return;
        SaveWidgets(settings.Widgets with
        {
            ShowDate = DateVisible.IsChecked == true,
            ShowClock = ClockVisible.IsChecked == true,
            ShowCalendar = CalendarVisible.IsChecked == true,
            Use24Hour = Clock24Hour.IsChecked == true,
            ShowSeconds = ClockSeconds.IsChecked == true,
            DateFormat = (WidgetDateFormat)DateFormatBox.SelectedIndex,
            FirstDayOfWeek = (DayOfWeek)CalendarFirstDay.SelectedIndex
        });
    }

    private void WidgetStyleChanged(object sender, RoutedEventArgs e)
    {
        if (updatingWidgets)
            return;
        var style = settings.Widgets.Style(WidgetTargetKind);
        if (sender == WidgetLocked)
            style = style with { Locked = WidgetLocked.IsChecked == true };
        else if (sender == WidgetFont && WidgetFont.SelectedItem is string font)
            style = style with { Font = font };
        else if (sender == WidgetFontSize && TryNumber(WidgetFontSize.Text, 10, 64, out var size))
            style = style with { FontSize = size };
        else if (sender == WidgetScale && TryNumber(WidgetScale.Text, 75, 175, out var scale))
            style = style with { Scale = scale };
        else if (sender == WidgetOpacity && TryNumber(WidgetOpacity.Text, 0, 100, out var opacity))
            style = style with { BackgroundOpacity = opacity };
        else if (sender == WidgetForeground && WidgetStyle.TryColor(WidgetForeground.Text, out _))
            style = style with { Foreground = WidgetForeground.Text.ToUpperInvariant() };
        else if (sender == WidgetBackground && WidgetStyle.TryColor(WidgetBackground.Text, out _))
            style = style with { Background = WidgetBackground.Text.ToUpperInvariant() };
        else
        {
            Status.Text = "입력값을 확인하세요. 숫자는 표시된 범위, 색상은 #RRGGBB 형식입니다.";
            return;
        }

        SaveWidgets(settings.Widgets.WithStyle(WidgetTargetKind, style));
        UpdatePositionHint();
    }

    private static bool TryNumber(string text, int min, int max, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= min && value <= max;

    private void SaveWidgets(WidgetSettings options)
    {
        if (!Save(settings with { Widgets = options }))
            UpdateWidgetControls();
        if (widgetsStarted)
            widgets.Apply(settings.Widgets);
    }

    private void WidgetPositionCommitted(WidgetKind kind, WidgetPoint point)
    {
        SaveWidgets(settings.Widgets.WithStyle(kind, settings.Widgets.Style(kind) with { Position = point }));
        if (kind == WidgetTargetKind)
            UpdatePositionHint();
    }

    private void ResetWidgetPositionClick(object sender, RoutedEventArgs e)
    {
        var style = settings.Widgets.Style(WidgetTargetKind);
        SaveWidgets(settings.Widgets.WithStyle(WidgetTargetKind, style with { Position = null }));
        UpdatePositionHint();
    }

    private void PreviousMonthClick(object sender, RoutedEventArgs e) => widgets.Navigate(-1);
    private void CurrentMonthClick(object sender, RoutedEventArgs e) => widgets.Navigate(0);
    private void NextMonthClick(object sender, RoutedEventArgs e) => widgets.Navigate(1);

    private void CalendarAppearanceClick(object sender, RoutedEventArgs e)
    {
        DateClockTab.IsSelected = true;
        WidgetTarget.SelectedIndex = (int)WidgetKind.Calendar;
        WidgetTarget.Focus();
    }
}
