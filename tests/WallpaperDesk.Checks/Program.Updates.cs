using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using WallpaperDesk;

internal static partial class Program
{
    private static void CheckReleaseUpdates(string directory)
    {
        var current = new Version(1, 0, 9);
        var next = new Version(1, 0, 10);
        Require(Check("""{"tag_name":"v1.0.10","html_url":"https://example.invalid"}""") == next,
            "compare release versions numerically without trusting the response URL");
        Require(Check("""{"tag_name":"v1.0.9"}""") is null
            && Check("""{"tag_name":"v1.0.8"}""") is null
            && Check("""{"tag_name":"v1.0.10-beta","prerelease":true}""") is null
            && Check("""{"tag_name":"v1.0.10","draft":true}""") is null,
            "ignore current and older versions, prereleases and drafts");
        Fails<JsonException>("{broken");
        Fails<InvalidDataException>("""{"tag_name":"not-a-version"}""");
        Fails<HttpRequestException>("{}", HttpStatusCode.TooManyRequests);

        var store = new SettingsStore(directory);
        store.Save(new AppSettings { IntervalValue = 13 });
        var window = new MainWindow(directory);
        try
        {
            int requests = 0;
            var notifications = new List<Version>();
            var result = Task.FromResult<Version?>(next);
            window.UpdateAvailable += notifications.Add;
            window.StartUpdateChecks(_ =>
            {
                requests++;
                return result;
            });
            var checkbox = Control<CheckBox>(window, "CheckUpdatesBox");
            RunCheck(manual: false);
            Require(requests == 0 && checkbox.IsChecked == false, "automatic updates are opt-in");

            checkbox.IsChecked = true;
            Require(store.Load().Settings is { CheckForUpdates: true, IntervalValue: 13 },
                "save automatic checking without changing wallpaper settings");
            RunCheck(manual: false);
            RunCheck(manual: false);
            Require(requests == 2 && notifications.SequenceEqual([next]), "notify once for repeated automatic checks");
            foreach (var language in Enum.GetValues<AppLanguage>())
            {
                Control<ComboBox>(window, "LanguageBox").SelectedIndex = (int)language;
                Require(Control<TextBlock>(window, "UpdateStatus").Text == window.Ui.Format("UpdateAvailable", next)
                    && Control<Button>(window, "OpenUpdateButton").Visibility == Visibility.Visible,
                    $"update result stays localized in {language}");
                result = Task.FromException<Version?>(new HttpRequestException("Offline"));
                RunCheck(manual: true);
                Require(Control<TextBlock>(window, "UpdateStatus").Text == window.Ui["UpdateCheckFailed"],
                    $"manual network failure is localized in {language}");
                result = Task.FromResult<Version?>(next);
                RunCheck(manual: false);
            }

            Control<Button>(window, "CheckUpdateButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Require(notifications.SequenceEqual([next, next]), "an explicit check can show the notification again");
            result = Task.FromResult<Version?>(null);
            RunCheck(manual: true);
            Require(Control<TextBlock>(window, "UpdateStatus").Text == window.Ui["NoUpdate"]
                && Control<Button>(window, "OpenUpdateButton").Visibility == Visibility.Collapsed,
                "up-to-date releases do not offer a download");

            var pending = new TaskCompletionSource<Version?>();
            result = pending.Task;
            var inFlight = window.CheckForUpdateAsync(manual: false);
            int inFlightRequests = requests;
            RunCheck(manual: true);
            checkbox.IsChecked = false;
            pending.SetResult(new Version(1, 1, 0));
            WaitFor(() => inFlight.IsCompleted, TimeSpan.FromSeconds(2));
            inFlight.GetAwaiter().GetResult();
            Require(requests == inFlightRequests && notifications.Count == 2
                && !store.Load().Settings.CheckForUpdates,
                "suppress overlapping requests and disable pending automatic notifications");
        }
        finally
        {
            window.Close();
        }
        Console.WriteLine("PASS: GitHub release checks, four languages, failure handling, opt-in persistence and notification deduplication.");

        void RunCheck(bool manual) => window.CheckForUpdateAsync(manual).GetAwaiter().GetResult();

        Version? Check(string json, HttpStatusCode status = HttpStatusCode.OK)
        {
            using var client = new HttpClient(new ReleaseResponse(json, status));
            return ReleaseUpdates.CheckAsync(client, current, CancellationToken.None).GetAwaiter().GetResult();
        }

        void Fails<T>(string json, HttpStatusCode status = HttpStatusCode.OK) where T : Exception
        {
            try { Check(json, status); }
            catch (T) { return; }
            throw new InvalidOperationException($"Expected {typeof(T).Name} for the test release response.");
        }
    }

    private sealed class ReleaseResponse(string json, HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Require(request.Method == HttpMethod.Get
                && request.RequestUri?.AbsoluteUri == "https://api.github.com/repos/dk64839701/WallpaperDesk/releases/latest"
                && request.Headers.UserAgent.ToString() == "WallpaperDesk",
                "use the public GitHub release metadata endpoint");
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(json) });
        }
    }
}
