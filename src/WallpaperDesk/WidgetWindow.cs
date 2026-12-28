using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using ShapePath = System.Windows.Shapes.Path;
using Rect = WallpaperDesk.WidgetNative.Rect;
using static WallpaperDesk.WidgetNative;

namespace WallpaperDesk;

internal sealed class WidgetWindow : Window
{
    private readonly Border frame = new() { CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 10, 14, 10) };
    private readonly Viewbox viewport = new() { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly };
    private readonly TextBlock clockReadout = new() { Name = "ClockReadout", TextAlignment = TextAlignment.Center };
    private readonly TextBlock dateReadout = new() { Name = "DateReadout", TextAlignment = TextAlignment.Center };
    private readonly TextBlock monthTitle = new() { HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeights.SemiBold };
    private readonly TextBlock[] weekdays = new TextBlock[7];
    private readonly (Border Border, TextBlock Text)[] days = new (Border, TextBlock)[42];
    private readonly Grid calendarGrid = new();
    private readonly StackPanel calendarActions = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Grid calendarHeader = new();
    private readonly StackPanel monthAndYear = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Button previousMonth = HeaderButton("‹");
    private readonly Button nextMonth = HeaderButton("›");
    private readonly Button selectYear = HeaderButton("");
    private readonly Button selectMonth = HeaderButton("");
    private readonly Button currentMonth = HeaderButton("");
    private readonly Button alarmButton = HeaderButton("");
    private readonly ShapePath bell = new()
    {
        Data = Geometry.Parse("M12,22 A2,2 0 0 0 14,20 H10 A2,2 0 0 0 12,22 Z M20,18 H4 V17 L6,15 V10 A6,6 0 0 1 11,4 V2 H13 V4 A6,6 0 0 1 18,10 V15 L20,17 Z"),
        Width = 15, Height = 17, Stretch = Stretch.Uniform
    };
    private static readonly Brush ActiveAlarmBrush = Brush(Color.FromRgb(255, 181, 71));
    private readonly TextBlock grip = new() { Text = "⠿", Cursor = Cursors.SizeAll, HorizontalAlignment = HorizontalAlignment.Center,
        FontSize = 16 };
    private UiText ui = new(AppLanguage.Korean);
    private bool locked = true;
    private bool alarmActive;
    private (ScreenPoint Cursor, WidgetPoint Origin)? drag;
    private (DateOnly Today, DateOnly Month, DayOfWeek Start)? renderedCalendar;
    private SolidColorBrush highlight = Brushes.Transparent;

    internal WidgetPanel Panel { get; }
    internal WidgetDisplay Display { get; set; }
    internal nint Handle { get; private set; }
    internal bool IsDragging => drag.HasValue;
    internal event Action<WidgetPanel, string, WidgetLocation>? PositionCommitted;
    internal event Action? DisplayDpiChanged;

    internal WidgetWindow(WidgetPanel panel, WidgetDisplay display, Action<int> navigate,
        Action<WidgetWindow, MonthPickerPart>? chooseMonth = null, Action<WidgetWindow>? manageAlarms = null)
    {
        Panel = panel;
        Display = display;
        ShowActivated = false;
        ShowInTaskbar = false;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        SizeToContent = SizeToContent.WidthAndHeight;
        UseLayoutRounding = true;
        Opacity = 0;

        var body = new DockPanel();
        DockPanel.SetDock(grip, Dock.Top);
        body.Children.Add(grip);
        body.Children.Add(panel == WidgetPanel.Calendar ? BuildCalendar(navigate, chooseMonth)
            : BuildClock(manageAlarms));
        frame.Child = body;
        viewport.Child = frame;
        Content = viewport;
        SetLanguage(ui);

        frame.PreviewMouseLeftButtonDown += BeginDrag;
        frame.PreviewMouseMove += MoveDrag;
        frame.PreviewMouseLeftButtonUp += EndDrag;
        frame.LostMouseCapture += EndDrag;
    }

    private StackPanel BuildClock(Action<WidgetWindow>? manageAlarms)
    {
        if (manageAlarms is null)
            return new StackPanel { Children = { clockReadout, dateReadout } };
        alarmButton.Content = bell;
        alarmButton.VerticalAlignment = VerticalAlignment.Center;
        alarmButton.Click += (_, _) =>
        {
            if (!locked)
                manageAlarms(this);
        };
        DockPanel.SetDock(alarmButton, Dock.Right);
        var clock = new DockPanel { Children = { alarmButton, clockReadout } };
        return new StackPanel { Children = { clock, dateReadout } };
    }

    private StackPanel BuildCalendar(Action<int> navigate, Action<WidgetWindow, MonthPickerPart>? chooseMonth)
    {
        var panel = new StackPanel();
        panel.Children.Add(monthTitle);
        panel.Children.Add(calendarHeader);
        panel.Children.Add(calendarActions);
        calendarHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        calendarHeader.ColumnDefinitions.Add(new ColumnDefinition());
        calendarHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(monthAndYear, 1);
        Grid.SetColumn(nextMonth, 2);
        calendarHeader.Children.Add(previousMonth);
        calendarHeader.Children.Add(monthAndYear);
        calendarHeader.Children.Add(nextMonth);
        calendarActions.Children.Add(currentMonth);
        previousMonth.Click += (_, _) => navigate(-1);
        nextMonth.Click += (_, _) => navigate(1);
        currentMonth.Click += (_, _) => navigate(0);
        selectYear.IsEnabled = selectMonth.IsEnabled = chooseMonth is not null;
        selectYear.Click += (_, _) => chooseMonth?.Invoke(this, MonthPickerPart.Year);
        selectMonth.Click += (_, _) => chooseMonth?.Invoke(this, MonthPickerPart.Month);

        for (int column = 0; column < 7; column++)
        {
            calendarGrid.ColumnDefinitions.Add(new ColumnDefinition());
            var text = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, FontWeight = FontWeights.SemiBold };
            weekdays[column] = text;
            Grid.SetColumn(text, column);
            calendarGrid.Children.Add(text);
        }
        for (int row = 0; row < 7; row++)
            calendarGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (int index = 0; index < days.Length; index++)
        {
            var label = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var cell = new Border { Child = label, CornerRadius = new CornerRadius(6), Margin = new Thickness(1),
                BorderThickness = new Thickness(1), Padding = new Thickness(1, 2, 1, 2) };
            Grid.SetRow(cell, 1 + index / 7);
            Grid.SetColumn(cell, index % 7);
            calendarGrid.Children.Add(cell);
            days[index] = (cell, label);
        }
        panel.Children.Add(calendarGrid);
        return panel;
    }

    private static Button HeaderButton(string content) => new()
    {
        Content = content, Focusable = false, FontSize = 13, Padding = new Thickness(6, 1, 6, 1),
        Margin = new Thickness(2, 3, 2, 5)
    };

    private void LabelButton(Button button, string label)
    {
        button.ToolTip = ui[label];
        AutomationProperties.SetName(button, ui[label]);
    }

    internal void SetLanguage(UiText text)
    {
        ui = text;
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(ui.Culture.IetfLanguageTag);
        Title = "WallpaperDesk · " + ui[Panel == WidgetPanel.DateClock ? "DateClock" : "Calendar"];
        grip.ToolTip = ui["DragWidget"];
        if (Panel == WidgetPanel.Calendar)
        {
            LabelButton(previousMonth, "PreviousMonth");
            LabelButton(nextMonth, "NextMonth");
            LabelButton(selectYear, "ChooseYear");
            LabelButton(selectMonth, "SelectCalendarMonth");
            LabelButton(currentMonth, "ThisMonth");
            currentMonth.Content = ui["ThisMonth"];
            monthAndYear.Children.Clear();
            bool yearFirst = ui.Language == AppLanguage.Korean;
            monthAndYear.Children.Add(yearFirst ? selectYear : selectMonth);
            monthAndYear.Children.Add(yearFirst ? selectMonth : selectYear);
        }
        else
            UpdateAlarmIcon();
        renderedCalendar = null;
    }

    internal void SetAlarmActive(bool active)
    {
        alarmActive = active;
        UpdateAlarmIcon();
    }

    private void UpdateAlarmIcon()
    {
        bell.Fill = alarmActive ? ActiveAlarmBrush : clockReadout.Foreground;
        LabelButton(alarmButton, alarmActive ? "ManageActiveAlarms" : "ManageAlarms");
    }

    internal void ApplyAppearance(WidgetSettings options)
    {
        var appearance = options.Frame(Panel);
        locked = appearance.Locked;
        WidgetStyle.TryColor(appearance.Background, out var background);
        background.A = (byte)Math.Round(255 * appearance.BackgroundOpacity / 100.0);
        frame.Background = Brush(background);
        frame.LayoutTransform = new ScaleTransform(appearance.Scale / 100.0, appearance.Scale / 100.0);
        if (Panel == WidgetPanel.Calendar)
        {
            FontFamily = new FontFamily(options.Calendar.Font);
            FontSize = options.Calendar.FontSize;
            WidgetStyle.TryColor(options.Calendar.Foreground, out var text);
            Foreground = Brush(text);
            selectYear.Foreground = selectMonth.Foreground = Foreground;
            highlight = Brush(Color.FromArgb(55, text.R, text.G, text.B));
            calendarGrid.MinWidth = Math.Max(224, FontSize * 13);
            grip.Foreground = Foreground;
        }
        else
        {
            ApplyTextStyle(clockReadout, options.Clock);
            ApplyTextStyle(dateReadout, options.Date);
            clockReadout.Visibility = options.ShowClock ? Visibility.Visible : Visibility.Collapsed;
            alarmButton.Visibility = clockReadout.Visibility;
            alarmButton.IsHitTestVisible = !locked;
            dateReadout.Visibility = options.ShowDate ? Visibility.Visible : Visibility.Collapsed;
            dateReadout.Margin = options.ShowClock ? new Thickness(0, 2, 0, 0) : new Thickness(0);
            grip.Foreground = options.ShowClock ? clockReadout.Foreground : dateReadout.Foreground;
            UpdateAlarmIcon();
        }
        grip.Visibility = calendarHeader.Visibility = calendarActions.Visibility = locked ? Visibility.Collapsed : Visibility.Visible;
        monthTitle.Visibility = locked ? Visibility.Visible : Visibility.Collapsed;
        renderedCalendar = null;
        SetInteractionStyle();
    }

    private static void ApplyTextStyle(TextBlock text, WidgetStyle style)
    {
        text.FontFamily = new FontFamily(style.Font);
        text.FontSize = style.FontSize;
        WidgetStyle.TryColor(style.Foreground, out var color);
        text.Foreground = Brush(color);
    }

    private static SolidColorBrush Brush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    internal void Render(WidgetSettings settings, DateTime now, DateOnly month)
    {
        if (Panel == WidgetPanel.DateClock)
        {
            if (settings.ShowClock)
                SetText(clockReadout, WidgetCalendar.FormatClock(now, settings.Use24Hour, settings.ShowSeconds, ui));
            if (settings.ShowDate)
                SetText(dateReadout, WidgetCalendar.FormatDate(now, settings.DateFormat, ui));
            return;
        }

        var today = DateOnly.FromDateTime(now);
        var state = (today, month, settings.FirstDayOfWeek);
        if (renderedCalendar == state)
            return;
        renderedCalendar = state;
        monthTitle.Text = WidgetCalendar.FormatMonth(month, ui);
        selectYear.Content = month.ToString(ui.Language == AppLanguage.Korean ? "yyyy년" : "yyyy", ui.Culture);
        selectMonth.Content = month.ToString("MMMM", ui.Culture);
        var names = ui.Culture.DateTimeFormat.AbbreviatedDayNames;
        for (int index = 0; index < weekdays.Length; index++)
            weekdays[index].Text = names[((int)settings.FirstDayOfWeek + index) % 7];

        var values = WidgetCalendar.Days(month, settings.FirstDayOfWeek);
        for (int index = 0; index < days.Length; index++)
        {
            var (cell, label) = days[index];
            var day = values[index];
            var current = day == today.Day && today.Year == month.Year && today.Month == month.Month;
            label.Text = day?.ToString(ui.Culture) ?? "";
            label.FontWeight = current ? FontWeights.Bold : FontWeights.Normal;
            cell.Background = current ? highlight : Brushes.Transparent;
            cell.BorderBrush = current ? Foreground : Brushes.Transparent;
            AutomationProperties.SetName(cell, current ? ui.Format("TodayCell", day!.Value) : "");
        }
    }

    private static void SetText(TextBlock block, string text)
    {
        if (block.Text != text)
            block.Text = text;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        Handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(Handle)?.AddHook(HandleMessage);
        SetInteractionStyle();
    }

    private void SetInteractionStyle()
    {
        if (Handle == 0)
            return;
        var flags = (GetWindowLong(Handle, ExtendedStyle) & ~AppWindow) | NoActivate | ToolWindow;
        SetWindowLong(Handle, ExtendedStyle, locked ? flags | Transparent : flags & ~Transparent);
    }

    private nint HandleMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == 0x0021) // WM_MOUSEACTIVATE
        {
            handled = true;
            return 3; // MA_NOACTIVATE, allow mouse messages.
        }
        if (message == 0x02E0) // WM_DPICHANGED
            DisplayDpiChanged?.Invoke();
        return 0;
    }

    internal Rect Bounds =>
        GetWindowRect(Handle, out var bounds) ? bounds : default;

    internal double PixelsPerDip => GetDpiForWindow(Handle) is var dpi and > 0 ? dpi / 96.0 : 1;

    internal void FitToDisplay()
    {
        var work = Display.WorkArea;
        var current = Bounds;
        // Move the HWND to its own monitor before measuring, so WPF uses that monitor's DPI.
        if (!Display.Bounds.Contains(current.Left, current.Top))
            Move(new WidgetPoint(work.Left, work.Top));
        var dpi = PixelsPerDip;
        viewport.MaxWidth = work.Width / dpi;
        viewport.MaxHeight = work.Height / dpi;
        UpdateLayout();
    }

    internal void Place(WidgetPoint target)
    {
        var bounds = Bounds;
        var point = WidgetDisplays.Clamp(Display.WorkArea, target, bounds.Width, bounds.Height);
        if (point.X != bounds.Left || point.Y != bounds.Top)
            Move(point);
    }

    private void Move(WidgetPoint point) =>
        SetWindowPos(Handle, 0, point.X, point.Y, 0, 0, NoSize | NoZOrder | NoActivation | NoOwnerZOrder);

    private void BeginDrag(object sender, MouseButtonEventArgs e)
    {
        if (locked || calendarHeader.IsMouseOver || calendarActions.IsMouseOver || alarmButton.IsMouseOver
            || !GetCursorPos(out var cursor) || !frame.CaptureMouse())
            return;
        var bounds = Bounds;
        drag = (cursor, new WidgetPoint(bounds.Left, bounds.Top));
        e.Handled = true;
    }

    private void MoveDrag(object sender, MouseEventArgs e)
    {
        if (drag is not { } start || !GetCursorPos(out var cursor))
            return;
        Place(new WidgetPoint(start.Origin.X + cursor.X - start.Cursor.X, start.Origin.Y + cursor.Y - start.Cursor.Y));
    }

    private void EndDrag(object sender, MouseEventArgs e)
    {
        if (drag is not { } start)
            return;
        drag = null;
        if (frame.IsMouseCaptured)
            frame.ReleaseMouseCapture();
        var bounds = Bounds;
        var position = new WidgetPoint(bounds.Left, bounds.Top);
        if (position != start.Origin)
            PositionCommitted?.Invoke(Panel, Display.Id, WidgetLocation.FromScreen(Display.WorkArea, position));
    }
}
