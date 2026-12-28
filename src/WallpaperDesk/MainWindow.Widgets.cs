using System.Globalization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Media;

namespace WallpaperDesk;

public partial class MainWindow
{
    private readonly DesktopWidgets widgets;
    private bool updatingWidgets = true;
    private bool updatingBackgroundPicker;
    private bool widgetsStarted;
    private string[]? systemFonts;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(WidgetTopologyMessage);
    }

    private nint WidgetTopologyMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        // Refresh the desktop and the clock after display changes, time changes, or resume.
        if (widgetsStarted && (message is 0x007E or 0x02E0 or 0x001E
            || message == 0x0219 && wParam == 7
            || message == 0x001A && wParam == 47
            || message == 0x0218 && (wParam == 7 || wParam == 18)))
            widgets.QueueTopology();
        return 0;
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        StartWidgets();
    }

    internal void StartWidgets()
    {
        if (!widgetsStarted)
        {
            widgetsStarted = true;
            widgets.RefreshDisplays();
            ApplyWidgetVisibility();
        }
    }

    private void InitializeWidgetControls()
    {
        WidgetTarget.SelectedIndex = (int)WidgetKind.Date;
        widgets.MonthChanged += UpdateMonthLabel;
        widgets.DisplaysChanged += UpdateMonitorChoices;
        UpdateWidgetControls();
        UpdateMonthLabel();
    }

    private void UpdateMonthLabel() => CalendarMonthLabel.Text = widgets.MonthLabel;

    private WidgetKind WidgetTargetKind => (WidgetKind)WidgetTarget.SelectedIndex;
    private WidgetPanel WidgetTargetPanel => WidgetSettings.PanelFor(WidgetTargetKind);

    private void UpdateWidgetControls()
    {
        updatingWidgets = true;
        var options = settings.Widgets;
        DateVisible.IsChecked = options.ShowDate;
        ClockVisible.IsChecked = options.ShowClock;
        CalendarVisible.IsChecked = options.ShowCalendar;
        Clock24Hour.IsChecked = options.Use24Hour;
        ClockSeconds.IsChecked = options.ShowSeconds;
        var example = new DateTime(2026, 12, 20);
        DateFormatBox.ItemsSource = Enum.GetValues<WidgetDateFormat>()
            .Select(format => WidgetCalendar.FormatDate(example, format, Ui)).ToArray();
        CalendarFirstDay.ItemsSource = Ui.Culture.DateTimeFormat.DayNames;
        DateFormatBox.SelectedIndex = (int)options.DateFormat;
        CalendarFirstDay.SelectedIndex = (int)options.FirstDayOfWeek;
        UpdateAppearance();
        updatingWidgets = false;
    }

    private void UpdateAppearance()
    {
        var style = settings.Widgets.Style(WidgetTargetKind);
        var frame = settings.Widgets.Frame(WidgetTargetPanel);
        WidgetLocked.IsChecked = frame.Locked;
        LoadFontChoices(style.Font);
        WidgetFontSize.Text = style.FontSize.ToString(CultureInfo.InvariantCulture);
        WidgetScale.Text = frame.Scale.ToString(CultureInfo.InvariantCulture);
        WidgetForeground.Text = style.Foreground;
        WidgetBackground.Text = frame.Background;
        UpdateBackgroundPicker(frame.Background);
        WidgetOpacity.Value = frame.BackgroundOpacity;
        UpdateOpacityLabel(frame.BackgroundOpacity);
        UpdatePositionHint();
    }

    private void UpdateBackgroundPicker(string background)
    {
        if (!WidgetStyle.TryColor(background, out var color))
            return;
        updatingBackgroundPicker = true;
        WidgetBackgroundSwatch.Background = new SolidColorBrush(color);
        WidgetRed.Value = color.R;
        WidgetGreen.Value = color.G;
        WidgetBlue.Value = color.B;
        updatingBackgroundPicker = false;
    }

    private void UpdateOpacityLabel(int opacity) => WidgetOpacityValue.Text = (opacity / 100.0).ToString("P0", Ui.Culture);

    private void WidgetColorPickerOpened(object? sender, EventArgs e) => WidgetRed.Focus();

    private void WidgetColorPickerKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;
        WidgetBackgroundPicker.IsChecked = false;
        WidgetBackgroundPicker.Focus();
        e.Handled = true;
    }

    private void WidgetRgbChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (updatingWidgets || updatingBackgroundPicker)
            return;
        WidgetBackground.Text = $"#{(int)WidgetRed.Value:X2}{(int)WidgetGreen.Value:X2}{(int)WidgetBlue.Value:X2}";
    }

    private void UpdatePositionHint()
    {
        var panel = WidgetTargetPanel;
        var frame = settings.Widgets.Frame(panel);
        var display = WidgetMonitor.SelectedValue as string;
        var position = Ui[display is not null && settings.Widgets.Location(panel, display) is not null ? "SavedPosition" : "DefaultPosition"];
        var target = Ui[panel == WidgetPanel.DateClock ? "GroupMoves" : "CalendarMoves"];
        var action = Ui[frame.Locked ? "UnlockToMove" : "DragToMove"];
        WidgetPositionHint.Text = $"{position} · {target} {action}";
        ResetWidgetPosition.IsEnabled = display is not null;
    }

    private void UpdateMonitorChoices()
    {
        var selected = WidgetMonitor.SelectedValue as string;
        WidgetMonitor.ItemsSource = widgets.Displays.Select(display => new
        {
            display.Id,
            Label = display.IsPrimary ? Ui.Format("PrimaryDisplay", display.Name) : display.Name
        }).ToArray();
        if (widgets.Displays.Any(display => display.Id == selected))
            WidgetMonitor.SelectedValue = selected;
        else
            WidgetMonitor.SelectedIndex = widgets.Displays.Count > 0 ? 0 : -1;

        var migrated = settings.Widgets.MigratePositions(widgets.Displays);
        if (migrated != settings.Widgets)
            SaveWidgets(migrated);
        UpdatePositionHint();
    }

    private void WidgetMonitorChanged(object sender, RoutedEventArgs e)
    {
        if (!updatingWidgets)
            UpdatePositionHint();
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
        var frame = settings.Widgets.Frame(WidgetTargetPanel);
        if (sender == WidgetLocked)
            frame = frame with { Locked = WidgetLocked.IsChecked == true };
        else if (sender == WidgetFont && WidgetFont.SelectedItem is string font)
            style = style with { Font = font };
        else if (sender == WidgetFontSize && TryNumber(WidgetFontSize.Text, 10, 64, out var size))
            style = style with { FontSize = size };
        else if (sender == WidgetScale && TryNumber(WidgetScale.Text, 75, 175, out var scale))
            frame = frame with { Scale = scale };
        else if (sender == WidgetOpacity)
            frame = frame with { BackgroundOpacity = (int)WidgetOpacity.Value };
        else if (sender == WidgetForeground && WidgetStyle.TryColor(WidgetForeground.Text, out _))
            style = style with { Foreground = WidgetForeground.Text.ToUpperInvariant() };
        else if (sender == WidgetBackground && WidgetStyle.TryColor(WidgetBackground.Text, out _))
            frame = frame with { Background = WidgetBackground.Text.ToUpperInvariant() };
        else
        {
            Status.Text = Ui["InvalidWidgetValue"];
            return;
        }

        SaveWidgets(settings.Widgets.WithStyle(WidgetTargetKind, style).WithFrame(WidgetTargetPanel, frame));
        if (sender == WidgetOpacity)
            UpdateOpacityLabel(settings.Widgets.Frame(WidgetTargetPanel).BackgroundOpacity);
        else if (sender == WidgetBackground)
            UpdateBackgroundPicker(settings.Widgets.Frame(WidgetTargetPanel).Background);
        UpdatePositionHint();
    }

    private static bool TryNumber(string text, int min, int max, out int value) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= min && value <= max;

    private void SaveWidgets(WidgetSettings options)
    {
        if (!Save(settings with { Widgets = options }))
            UpdateWidgetControls();
        ApplyWidgetVisibility();
    }

    private void ApplyWidgetVisibility()
    {
        if (!widgetsStarted)
            return;
        var options = settings.Widgets;
        widgets.Apply(settings.WidgetsHidden
            ? options with { ShowClock = false, ShowDate = false, ShowCalendar = false }
            : options);
    }

    private void WidgetPositionCommitted(WidgetPanel panel, string display, WidgetLocation location)
    {
        SaveWidgets(settings.Widgets.WithLocation(panel, display, location));
        if (panel == WidgetTargetPanel)
            UpdatePositionHint();
    }

    private void ResetWidgetPositionClick(object sender, RoutedEventArgs e)
    {
        if (WidgetMonitor.SelectedValue is string display)
            SaveWidgets(settings.Widgets.WithLocation(WidgetTargetPanel, display, null));
        UpdatePositionHint();
    }

    private void PreviousMonthClick(object sender, RoutedEventArgs e) => widgets.Navigate(-1);
    private void CurrentMonthClick(object sender, RoutedEventArgs e) => widgets.Navigate(0);
    private void NextMonthClick(object sender, RoutedEventArgs e) => widgets.Navigate(1);

    private void ChooseMonthClick(object sender, RoutedEventArgs e) => ChooseCalendarMonth(this, MonthPickerPart.Both);

    private void ChooseCalendarMonth(Window owner, MonthPickerPart part)
    {
        var picker = new MonthPickerWindow(owner, widgets.DisplayedMonth, Ui, part);
        if (picker.ShowDialog() == true)
            widgets.SelectMonth(picker.Month);
    }

    private void CalendarAppearanceClick(object sender, RoutedEventArgs e)
    {
        DateClockTab.IsSelected = true;
        WidgetTarget.SelectedIndex = (int)WidgetKind.Calendar;
        WidgetTarget.Focus();
    }
}
