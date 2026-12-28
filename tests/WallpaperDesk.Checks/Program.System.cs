using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using WallpaperDesk;

internal static partial class Program
{
    private static void CheckLanguages(string directory)
    {
        var window = new MainWindow(directory);
        try
        {
            var languages = Control<ComboBox>(window, "LanguageBox");
            var examples = new (AppLanguage Language, string Name, string Culture, string Home, string Monday, string Month)[]
            {
                (AppLanguage.Korean, "한국어", "ko-KR", "홈", "월요일", "2026년 10월"),
                (AppLanguage.English, "English", "en-US", "Home", "Monday", "October 2026"),
                (AppLanguage.Azerbaijani, "Azərbaycan dili", "az-Latn-AZ", "Ana səhifə", "bazar ertəsi", "oktyabr 2026"),
                (AppLanguage.Turkish, "Türkçe", "tr-TR", "Ana sayfa", "Pazartesi", "Ekim 2026")
            };
            languages.SelectedIndex = (int)AppLanguage.Turkish;
            foreach (var example in examples)
            {
                languages.SelectedIndex = (int)example.Language;
                var ui = window.Ui;
                Require(ui.Language == example.Language && ui.Culture.Name == example.Culture
                    && (string)((ComboBoxItem)languages.SelectedItem).Content == example.Name
                    && (string)window.FindResource("Ui.Home") == example.Home
                    && (string)Control<ComboBox>(window, "CalendarFirstDay").Items[1] == example.Monday,
                    $"live UI language transition to {example.Culture}");
                var manuals = Control<ItemsControl>(window, "ManualLinks").Items.Cast<UserManual>().ToArray();
                Require(manuals.Length == 4 && manuals[0].Language == example.Language
                    && manuals[0].DisplayName == example.Name && manuals.Select(manual => manual.Language).Distinct().Count() == 4,
                    $"About prioritizes the selected language and retains all PDFs in {example.Culture}");
                var moment = new DateTime(2026, 10, 5, 18, 28, 5);
                Require(WidgetCalendar.FormatMonth(DateOnly.FromDateTime(moment), ui) == example.Month
                    && WidgetCalendar.FormatDate(moment, WidgetDateFormat.Full, ui).Contains(example.Monday)
                    && WidgetCalendar.FormatClock(moment, true, true, ui) == "18:28:05",
                    $"calendar, date and clock in {example.Culture}");
                if (example.Language is AppLanguage.Azerbaijani or AppLanguage.Turkish)
                    Require(WidgetCalendar.FormatDate(moment, WidgetDateFormat.IsoWeekday, ui)
                        == $"2026-10-05 ({ui.Culture.DateTimeFormat.AbbreviatedDayNames[1]})",
                        "ISO weekday option uses the new language");

                var profile = Path.Combine(directory, example.Language.ToString());
                var saved = new SettingsStore(directory).Load().Settings;
                Require(saved.Language == example.Language, "language selection saves immediately");
                new SettingsStore(profile).Save(saved);
                Require(RunChild("--language-restored", profile) == 0, $"restore {example.Culture} after process restart");
            }
        }
        finally
        {
            window.Close();
        }
        Console.WriteLine("PASS: four live UI languages, Unicode labels, widgets and language restoration.");
    }

    private static void CheckManualDownload(string directory)
    {
        Directory.CreateDirectory(directory);
        var manual = UserManual.ForLanguage(AppLanguage.Turkish).First();
        var destination = Path.Combine(directory, manual.FileName);
        string[] manualCodes = ["KO", "EN", "AZ", "TR"];
        foreach (var (item, code) in UserManual.ForLanguage(AppLanguage.Korean).Zip(manualCodes))
        {
            var file = $"WallpaperDesk_Manual_{code}_Illustrated.pdf";
            Require(item.FileName == file
                && item.ViewUrl == $"https://github.com/dk64839701/WallpaperDesk/blob/main/docs/manuals/{file}"
                && item.DownloadUrl == $"https://raw.githubusercontent.com/dk64839701/WallpaperDesk/main/docs/manuals/{file}",
                $"the {code} PDF paths are independent of the application version");
        }
        using (var client = new HttpClient(new ManualResponse("%PDF-1.7")))
            manual.SaveAsync(client, destination, CancellationToken.None).GetAwaiter().GetResult();
        Require(File.ReadAllText(destination) == "%PDF-1.7", "the selected PDF is saved to the requested location");

        using var invalidClient = new HttpClient(new ManualResponse("<html>Not a PDF</html>"));
        bool rejected = false;
        try
        {
            manual.SaveAsync(invalidClient, destination, CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (InvalidDataException)
        {
            rejected = true;
        }
        Require(rejected && File.ReadAllText(destination) == "%PDF-1.7"
            && Directory.GetFiles(directory).Length == 1, "an invalid download preserves the existing PDF");
        Console.WriteLine("PASS: selected manual URLs, PDF download and existing file protection.");
    }

    private sealed class ManualResponse(string contents) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Require(request.Method == HttpMethod.Get
                && request.RequestUri?.AbsoluteUri == "https://raw.githubusercontent.com/dk64839701/WallpaperDesk/main/docs/manuals/WallpaperDesk_Manual_TR_Illustrated.pdf",
                "download the selected manual from the repository");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(contents) });
        }
    }

    private static void VerifyLanguageRestored(string directory)
    {
        var expected = Enum.Parse<AppLanguage>(Path.GetFileName(directory));
        var window = new MainWindow(directory);
        try
        {
            Require(window.Ui.Language == expected && Control<ComboBox>(window, "LanguageBox").SelectedIndex == (int)expected,
                "fresh window restores the saved language");
        }
        finally
        {
            window.Close();
        }
    }

    private static void CheckSystemSettings(string directory)
    {
        var store = new SettingsStore(directory);
        var widgetOptions = new WidgetSettings { ShowClock = true, ShowCalendar = true }
            .WithLocation(WidgetPanel.Calendar, "MONITOR", new WidgetLocation(0.25, 0.5));
        store.Save(new AppSettings { Widgets = widgetOptions, RunAtLogin = true, IntervalValue = 13 });
        var window = new MainWindow(directory);
        try
        {
            Control<ComboBox>(window, "LanguageBox").SelectedIndex = (int)AppLanguage.English;
            Control<ComboBox>(window, "ThemeBox").SelectedIndex = (int)AppTheme.Dark;
            Control<CheckBox>(window, "StartInTrayBox").IsChecked = true;
            window.ToggleWidgets();
            Require((string)window.FindResource("Ui.Home") == "Home"
                && (string)Control<ComboBox>(window, "CalendarFirstDay").Items[1] == "Monday",
                "changing language updates window resources and calendar options");
        }
        finally
        {
            window.Close();
        }
        Require(RunChild("--system-restored", directory) == 0, "Phase 3 settings and existing widget positions survive process restart");
        Require(LoginStartup.BuildCommand(@"C:\My Apps\WallpaperDesk.exe") == "\"C:\\My Apps\\WallpaperDesk.exe\" --startup",
            "quote absolute startup paths and target the Windows GUI executable");
        Console.WriteLine("PASS: Phase 3 preferences persist without replacing wallpaper or widget settings.");
    }

    private static void VerifySystemRestored(string directory)
    {
        var saved = new SettingsStore(directory).Load().Settings;
        Require(saved.RunAtLogin && saved.StartInTray && saved.WidgetsHidden && saved.Language == AppLanguage.English
            && saved.Theme == AppTheme.Dark && saved.IntervalValue == 13 && saved.Widgets.ShowClock && saved.Widgets.ShowCalendar
            && saved.Widgets.Location(WidgetPanel.Calendar, "MONITOR") == new WidgetLocation(0.25, 0.5),
            "restore startup, tray, localization and theme without losing earlier preferences");
        var window = new MainWindow(directory);
        try
        {
            Require(window.StartsInTray && window.SelectedTheme == AppTheme.Dark && window.Ui.Language == AppLanguage.English
                && Control<CheckBox>(window, "LoginStartupBox").IsChecked == true,
                "startup reads general preferences");
            var moment = new DateTime(2026, 12, 20, 18, 28, 5);
            Require(WidgetCalendar.FormatDate(moment, WidgetDateFormat.Full, window.Ui) == "Sunday, December 20, 2026"
                && WidgetCalendar.FormatDate(moment, WidgetDateFormat.IsoWeekday, window.Ui) == "2026-12-20 (일)"
                && WidgetCalendar.FormatClock(moment, false, true, window.Ui) == "6:28:05 PM",
                "English localization preserves the explicit Korean ISO weekday format");
        }
        finally
        {
            window.Close();
        }
    }

    private static void CheckSingleInstance()
    {
        var scope = SingleInstance.CurrentUserScope + ".Checks." + Guid.NewGuid().ToString("N");
        using var activation = new ManualResetEventSlim();
        using (var primary = SingleInstance.Acquire(scope, false, activation.Set))
        {
            Require(primary is not null, "first process owns the session mutex");
            Require(RunChild("--instance-activate", scope) == 0
                && activation.Wait(TimeSpan.FromSeconds(3)), "duplicate launch activates the existing instance");
            activation.Reset();
            Require(RunChild("--instance-quiet", scope) == 0
                && !activation.Wait(TimeSpan.FromMilliseconds(250)), "duplicate login launch leaves the settings window hidden");
        }
        Require(RunChild("--instance-new", scope) == 0, "a new launch succeeds after exit");
        Console.WriteLine("PASS: duplicate processes are rejected, activation is delivered, and exit releases the instance.");
    }

    private static int CheckSystemShell()
    {
        if (WidgetNative.GetShellWindow() == 0)
        {
            Console.WriteLine("SKIP: no Explorer desktop in this Windows session.");
            return 2;
        }
        var directory = Path.Combine(Path.GetTempPath(), $"WallpaperDesk.ShellCheck-{Guid.NewGuid():N}");
        var registryPath = @"Software\WallpaperDesk.Checks." + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(directory);
        try
        {
            return CheckSystemShell(directory, registryPath);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKeyTree(registryPath, throwOnMissingSubKey: false);
            Directory.Delete(directory, recursive: true);
        }
    }

    private static int CheckSystemShell(string directory, string registryPath)
    {
        var photos = Directory.CreateDirectory(Path.Combine(directory, "photos")).FullName;
        CheckImages(photos);
        var store = new SettingsStore(directory);
        var alarmTime = DateTime.Now.AddSeconds(2);
        store.Save(new AppSettings
        {
            PhotoFolders = [photos], IntervalValue = 1, IntervalUnit = IntervalUnit.Seconds, StartInTray = true,
            Order = PhotoOrder.Sequential,
            Alarms = [new ClockAlarm { Name = "Tray check", Date = DateOnly.FromDateTime(alarmTime),
                Time = TimeOnly.FromDateTime(alarmTime), Volume = 0 }]
        });
        var registration = new LoginStartup(registryPath);
        var applied = new List<string>();
        var instanceScope = SingleInstance.CurrentUserScope + ".ShellCheck." + Guid.NewGuid().ToString("N");
        var application = new App(() => new MainWindow(directory, (prepared, _) => applied.Add(prepared.Path), registration),
            instanceScope);
        application.InitializeComponent();
        Exception? failure = null;
        application.Startup += (_, _) => application.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            var window = application.MainWindow as MainWindow;
            try
            {
                Require(window is not null, "App created its own settings window");
                ExerciseShell(window!, store, applied, registration, instanceScope);
            }
            catch (Exception error)
            {
                failure = error;
            }
            finally
            {
                if (window is not null)
                    window.CloseForExit();
                else
                    application.Shutdown(1);
            }
        });
        int result = application.Run();
        if (failure is not null)
            throw new InvalidOperationException("Windows shell check failed.", failure);
        Require(result == 0, "full exit terminates the application dispatcher");
        Require(RunChild("--instance-new", instanceScope) == 0, "full exit releases the application's instance guard");
        Console.WriteLine("PASS: real Explorer session tray startup, close/reopen, background rotation, themes, isolated HKCU registration, and application exit.");
        return 0;
    }

    private static void ExerciseShell(MainWindow window, SettingsStore store, List<string> applied, LoginStartup registration,
        string instanceScope)
    {
        Require(window.StartsInTray && !window.IsVisible && new WindowInteropHelper(window).Handle != 0,
            "the tray starts with a hidden settings window");
        CheckTrayAlarm(window, store);
        WaitFor(() => applied.Count > 0, TimeSpan.FromSeconds(5));
        Require(applied.Count > 0 && store.Load().Settings.LastPhoto is not null, "wallpaper timer runs when launched hidden");
        Require(RunChild("--instance-activate", instanceScope) == 0, "duplicate launch is rejected");
        WaitFor(() => window.IsVisible, TimeSpan.FromSeconds(3));
        Require(window.IsVisible, "duplicate launch reopens the existing settings window");
        CheckAboutWindow(window);
        CheckLocalizedLayout(window);
        Control<CheckBox>(window, "DateVisible").IsChecked = true;
        Require(Application.Current.Windows.OfType<WidgetWindow>().Any(), "setting shows desktop widgets");
        CheckLiveWidgetBackground(window);
        CheckWidgetMonthPicker(window);
        CheckWidgetAlarm(window, store);
        window.ToggleWidgets();
        Require(!Application.Current.Windows.OfType<WidgetWindow>().Any() && store.Load().Settings.Widgets.ShowDate,
            "global hide preserves individual widget preferences");
        window.ToggleWidgets();
        Require(Application.Current.Windows.OfType<WidgetWindow>().Any(), "global show restores enabled widgets");
        Control<ComboBox>(window, "ThemeBox").SelectedIndex = (int)AppTheme.Dark;
        Require(window.Background is SolidColorBrush { Color.R: < 80 }, "explicit dark theme updates the visible window");
        Control<ComboBox>(window, "ThemeBox").SelectedIndex = (int)AppTheme.Light;
        Require(window.Background is SolidColorBrush { Color.R: > 170 }, "explicit light theme updates the visible window");
        Control<ComboBox>(window, "ThemeBox").SelectedIndex = (int)AppTheme.System;
        Control<CheckBox>(window, "LoginStartupBox").IsChecked = true;
        Require(registration.ReadCommand()?.EndsWith(" " + LoginStartup.StartupArgument, StringComparison.Ordinal) == true
            && store.Load().Settings.RunAtLogin, "enable writes our command and preference to the isolated registration");
        Control<CheckBox>(window, "LoginStartupBox").IsChecked = false;
        Require(registration.ReadCommand() is null && !store.Load().Settings.RunAtLogin,
            "disable removes only our registration and saves its preference");
        window.Close();
        var count = applied.Count;
        Require(!window.IsVisible, "closing Settings returns to the tray");
        WaitFor(() => applied.Count > count, TimeSpan.FromSeconds(5));
        Require(applied.Count > count, "background rotation continues after Settings closes");
        window.OpenSettings();
        Require(window.IsVisible, "can reopen the same settings window");
    }

    private static void CheckTrayAlarm(MainWindow window, SettingsStore store)
    {
        var alertTitle = window.Ui["AlarmAlert"];
        Window? Alert() => Application.Current.Windows.OfType<Window>().FirstOrDefault(candidate => candidate.Title == alertTitle);
        WaitFor(() => Alert() is not null, TimeSpan.FromSeconds(6));
        Require(Alert() is not null && !window.IsVisible, "a real timer shows an alarm with settings hidden in the tray");
        Descendants<Button>(Alert()!).Single(button => Equals(button.Content, window.Ui["AlarmSnooze"]))
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        var alarm = store.Load().Settings.Alarms.Single();
        Require(Alert() is null && !alarm.Enabled && alarm.SnoozeUntil is not null,
            "snooze closes the alert and persists a pending one-time reminder");
        window.CheckAlarms(alarm.SnoozeUntil!.Value.ToLocalTime());
        Require(Alert() is not null, "the pending snooze opens another alert");
        Descendants<Button>(Alert()!).Single(button => Equals(button.Content, window.Ui["AlarmStop"]))
            .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(Alert() is null && store.Load().Settings.Alarms.Single().SnoozeUntil is null,
            "stop closes the alert and consumes the snooze");
        Console.WriteLine("PASS: real tray alarm timer, alert, snooze and stop.");
    }

    private static void CheckWidgetMonthPicker(MainWindow window)
    {
        Control<ComboBox>(window, "WidgetTarget").SelectedIndex = (int)WidgetKind.Calendar;
        Control<CheckBox>(window, "WidgetLocked").IsChecked = false;
        var widget = Application.Current.Windows.OfType<WidgetWindow>().First(item => item.Panel == WidgetPanel.Calendar);
        var label = Control<TextBlock>(window, "CalendarMonthLabel");
        int month = DateTime.Now.Month;
        Pick("ChooseYear", picker => Descendants<TextBox>(picker).Single().Text = "2046");
        Require(label.Text == WidgetCalendar.FormatMonth(new DateOnly(2046, month, 1), window.Ui),
            "choosing a year preserves the displayed month");
        Pick("SelectCalendarMonth", picker => Descendants<ComboBox>(picker).Single().SelectedIndex = 5);
        Require(label.Text == WidgetCalendar.FormatMonth(new DateOnly(2046, 6, 1), window.Ui),
            "choosing a month preserves the displayed year");
        Click("PreviousMonth");
        Require(label.Text == WidgetCalendar.FormatMonth(new DateOnly(2046, 5, 1), window.Ui), "left arrow moves back one month");
        Click("NextMonth");
        Require(label.Text == WidgetCalendar.FormatMonth(new DateOnly(2046, 6, 1), window.Ui), "right arrow moves forward one month");
        Click("ThisMonth");
        Require(label.Text == WidgetCalendar.FormatMonth(DateOnly.FromDateTime(DateTime.Now), window.Ui), "return to this month");
        Console.WriteLine("PASS: separate year and month pickers and header arrows on a real desktop calendar.");

        void Pick(string key, Action<MonthPickerWindow> input)
        {
            window.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                var picker = Application.Current.Windows.OfType<MonthPickerWindow>().Single();
                input(picker);
                Descendants<Button>(picker).Single(button => button.IsDefault).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            });
            Click(key);
        }
        void Click(string key)
        {
            var button = Descendants<Button>(widget).Single(item => Equals(item.ToolTip, window.Ui[key]));
            Require(button.IsVisible, $"the calendar shows {key} when unlocked");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
    }

    private static void CheckWidgetAlarm(MainWindow window, SettingsStore store)
    {
        Control<CheckBox>(window, "ClockVisible").IsChecked = true;
        Control<ComboBox>(window, "WidgetTarget").SelectedIndex = (int)WidgetKind.Clock;
        var widget = Application.Current.Windows.OfType<WidgetWindow>().First(item => item.Panel == WidgetPanel.DateClock);
        var shortcut = Descendants<Button>(widget).Single(button => Equals(button.ToolTip, window.Ui["ManageAlarms"]));
        var icon = (System.Windows.Shapes.Path)shortcut.Content;
        var inactive = ((SolidColorBrush)icon.Fill).Color;
        Require(shortcut.IsVisible && !shortcut.IsHitTestVisible, "the alarm icon is visible while the clock is locked");
        Control<CheckBox>(window, "WidgetLocked").IsChecked = false;
        Require(shortcut.IsHitTestVisible, "unlocking the clock enables its alarm shortcut");
        window.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            var manager = Application.Current.Windows.OfType<Window>().Single(dialog => dialog.Owner == widget);
            try
            {
                Edit("AddAlarm", "Morning");
                var list = Descendants<ListBox>(manager).Single();
                Require(list.Items.Count == 2 && store.Load().Settings.Alarms.Any(alarm => alarm.Name == "Morning"),
                    "add a second alarm to the existing list");
                Require(Equals(shortcut.ToolTip, window.Ui["ManageActiveAlarms"])
                    && ((SolidColorBrush)icon.Fill).Color != inactive, "an active alarm changes the bell color immediately");
                list.SelectedIndex = 1;
                Edit("EditAlarm", "Weekday reminder");
                Require(store.Load().Settings.Alarms[1] is { Name: "Weekday reminder", Repeat: AlarmRepeat.Weekdays, Volume: 35 },
                    "edit an alarm name, repeat and volume");
                manager.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
                {
                    var dialog = Application.Current.Windows.OfType<Window>().Single(item => item.Owner == manager);
                    Click(dialog, "DeleteAlarm");
                });
                Click(manager, "DeleteAlarm");
                Require(store.Load().Settings.Alarms.Length == 1, "remove only the selected alarm");
                Require(Equals(shortcut.ToolTip, window.Ui["ManageAlarms"])
                    && ((SolidColorBrush)icon.Fill).Color == inactive, "removing the last active alarm restores the bell color");
            }
            finally
            {
                manager.Close();
            }

            void Edit(string action, string name)
            {
                manager.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
                {
                    var editor = Application.Current.Windows.OfType<AlarmEditorWindow>().Single();
                    Descendants<TextBox>(editor).Single(box => box.Name == "AlarmNameBox").Text = name;
                    Descendants<ComboBox>(editor).Single(box => box.Name == "AlarmRepeatBox").SelectedIndex = (int)AlarmRepeat.Weekdays;
                    Descendants<Slider>(editor).Single().Value = 35;
                    Click(editor, "AlarmSave");
                });
                Click(manager, action);
            }
            void Click(Window dialog, string key) => Descendants<Button>(dialog)
                .Single(button => Equals(button.Content, window.Ui[key])).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        });
        shortcut.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Console.WriteLine("PASS: clock alarm shortcut opens the manager and its indicator updates live.");
    }

    private static void CheckLiveWidgetBackground(MainWindow window)
    {
        Control<TabItem>(window, "DateClockTab").IsSelected = true;
        Control<CheckBox>(window, "CalendarVisible").IsChecked = true;
        var target = Control<ComboBox>(window, "WidgetTarget");
        var swatch = Control<ToggleButton>(window, "WidgetBackgroundPicker");
        var popup = Control<Popup>(window, "WidgetColorPopup");
        var opacity = Control<Slider>(window, "WidgetOpacity");
        target.SelectedIndex = (int)WidgetKind.Date;
        swatch.BringIntoView();
        window.UpdateLayout();
        swatch.IsChecked = true;
        WaitFor(() => popup.IsOpen && popup.Child.IsVisible, TimeSpan.FromSeconds(2));
        Require(popup.IsOpen && popup.Child.IsVisible, "the color picker opens from its swatch");
        SetBackgroundRgb(window, 12, 34, 56);
        swatch.IsChecked = false;
        opacity.Value = 0;
        target.SelectedIndex = (int)WidgetKind.Calendar;
        SetBackgroundRgb(window, 80, 100, 120);
        opacity.Value = 60;

        var overlays = Application.Current.Windows.OfType<WidgetWindow>().ToArray();
        Require(overlays.Any(w => w.Panel == WidgetPanel.DateClock) && overlays.Any(w => w.Panel == WidgetPanel.Calendar),
            "both widget windows are present during live preview");
        foreach (var widget in overlays)
        {
            var frame = (Border)((Viewbox)widget.Content).Child;
            var expected = widget.Panel == WidgetPanel.Calendar ? Color.FromArgb(153, 80, 100, 120) : Color.FromArgb(0, 12, 34, 56);
            Require(((SolidColorBrush)frame.Background).Color == expected && frame.Opacity == 1,
                "visible widgets update their own background immediately");
        }
        Console.WriteLine("PASS: live color picker and independent opacity changes on desktop widget windows.");
    }

    private static void CheckLocalizedLayout(MainWindow window)
    {
        var languages = Control<ComboBox>(window, "LanguageBox");
        var tabs = Descendants<TabControl>(window).First();
        var originalTab = tabs.SelectedIndex;
        var originalWidth = window.Width;
        var originalHeight = window.Height;
        window.Width = window.MinWidth;
        window.Height = window.MinHeight;
        try
        {
            foreach (var language in new[] { AppLanguage.Azerbaijani, AppLanguage.Turkish })
            {
                languages.SelectedIndex = (int)language;
                for (int index = 0; index < tabs.Items.Count; index++)
                {
                    tabs.SelectedIndex = index;
                    window.UpdateLayout();
                    foreach (var text in Descendants<TextBlock>(tabs).Where(text =>
                        text.IsVisible && text.ActualWidth > 0 && text.TextWrapping == TextWrapping.NoWrap
                        && !string.IsNullOrWhiteSpace(text.Text)))
                    {
                        var formatted = new System.Windows.Media.FormattedText(text.Text, window.Ui.Culture,
                            text.FlowDirection, new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch),
                            text.FontSize, Brushes.Black, VisualTreeHelper.GetDpi(text).PixelsPerDip);
                        Require(formatted.Width <= text.ActualWidth + 2, $"localized text fits in {language}: {text.Text}");
                    }
                }
            }
        }
        finally
        {
            languages.SelectedIndex = (int)AppLanguage.Korean;
            tabs.SelectedIndex = originalTab;
            window.Width = originalWidth;
            window.Height = originalHeight;
        }
        Console.WriteLine("PASS: rendered Azerbaijani and Turkish text fits at the minimum settings window size.");
    }

    private static void CheckAboutWindow(MainWindow window)
    {
        var tab = Control<TabItem>(window, "AboutTab");
        tab.IsSelected = true;
        window.UpdateLayout();
        WaitFor(() => Control<Image>(window, "AboutIcon").Source is not null, TimeSpan.FromSeconds(2));
        Require(Control<Image>(window, "AboutIcon").Source?.Width == 64, "About displays the original WD 64px frame");
        Require(Descendants<TextBlock>(tab).Any(text => text.Text == "개발자: D. Kim"), "Korean About displays the developer");
        var language = Control<ComboBox>(window, "LanguageBox");
        language.SelectedIndex = (int)AppLanguage.English;
        Require(Descendants<TextBlock>(tab).Any(text => text.Text == "Developer: D. Kim"), "English About displays the developer");
        window.UpdateLayout();
        var manualActions = VisualButtons(Control<ItemsControl>(window, "ManualLinks"))
            .Select(button => button.Content).ToArray();
        Require(manualActions.Count(label => Equals(label, "View PDF")) == 4
            && manualActions.Count(label => Equals(label, "Download PDF")) == 4,
            "the visible About page provides both actions for all four manuals");
        bool fullLicense = false;
        window.Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            var dialog = Application.Current.Windows.OfType<Window>().Single(other => other.Owner == window);
            fullLicense = Descendants<TextBox>(dialog).Any(text => text.Text.Contains("THE SOFTWARE IS PROVIDED", StringComparison.Ordinal));
            dialog.Close();
        });
        Control<Button>(window, "LicenseButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Require(fullLicense, "the About button opens the full MIT License");
        language.SelectedIndex = (int)AppLanguage.Korean;

        static IEnumerable<Button> VisualButtons(DependencyObject parent)
        {
            if (parent is Button button)
                yield return button;
            for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
                foreach (var child in VisualButtons(VisualTreeHelper.GetChild(parent, index)))
                    yield return child;
        }
    }

    private static int CheckPreviewHost(string executable)
    {
        using var primary = SingleInstance.Acquire(SingleInstance.CurrentUserScope, false, () => { });
        if (primary is null)
        {
            Console.WriteLine("SKIP: a real WallpaperDesk instance already owns the production mutex.");
            return 2;
        }
        var start = new ProcessStartInfo(Path.GetFullPath(executable)) { UseShellExecute = false };
        start.ArgumentList.Add(LoginStartup.StartupArgument);
        foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("DOTNET_ROOT", StringComparison.OrdinalIgnoreCase)).ToArray())
            start.Environment.Remove(key);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the preview executable.");
        if (!process.WaitForExit(10_000))
        {
            process.CloseMainWindow();
            process.WaitForExit(1_000);
            if (!process.HasExited)
                process.Kill();
            throw new InvalidOperationException("The preview duplicate did not exit.");
        }
        Require(process.ExitCode == 0, "preview apphost found the local runtime and exited quietly as a duplicate login launch");
        Console.WriteLine("PASS: preview GUI EXE launches without DOTNET_ROOT and honors the production single-instance guard.");
        return 0;
    }
}
