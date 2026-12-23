using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

namespace WallpaperDesk;

public partial class MainWindow
{
    private readonly DispatcherTimer updateTimer = new(DispatcherPriority.Background);
    private readonly CancellationTokenSource updateLifetime = new();
    private Func<CancellationToken, Task<Version?>> checkRelease = ReleaseUpdates.CheckAsync;
    private bool updateChecksStarted;
    private bool checkingUpdate;
    private Version? availableUpdate;
    private Version? lastNotifiedUpdate;
    private string? updateStatusKey;
    internal event Action<Version>? UpdateAvailable;

    internal void StartUpdateChecks(Func<CancellationToken, Task<Version?>>? checker = null)
    {
        checkRelease = checker ?? ReleaseUpdates.CheckAsync;
        updateChecksStarted = true;
        updateTimer.Tick += UpdateTimerTick;
        ScheduleUpdateCheck();
    }

    private void ScheduleUpdateCheck()
    {
        updateTimer.Stop();
        if (!updateChecksStarted || !settings.CheckForUpdates)
            return;
        updateTimer.Interval = TimeSpan.FromSeconds(30);
        updateTimer.Start();
    }

    private async void UpdateTimerTick(object? sender, EventArgs e)
    {
        updateTimer.Interval = TimeSpan.FromDays(1);
        await CheckForUpdateAsync(manual: false);
    }

    private async void CheckUpdateNow(object sender, RoutedEventArgs e) => await CheckForUpdateAsync(manual: true);

    internal async Task CheckForUpdateAsync(bool manual)
    {
        if (closing || checkingUpdate || (!manual && !settings.CheckForUpdates))
            return;
        checkingUpdate = true;
        if (manual)
            updateStatusKey = "CheckingUpdate";
        RenderUpdateStatus();
        try
        {
            var latest = await checkRelease(updateLifetime.Token);
            if (closing || (!manual && !settings.CheckForUpdates))
                return;
            availableUpdate = latest;
            updateStatusKey = latest is not null ? "UpdateAvailable" : manual ? "NoUpdate" : null;
            if (latest is not null && (manual || latest != lastNotifiedUpdate))
            {
                lastNotifiedUpdate = latest;
                UpdateAvailable?.Invoke(latest);
            }
        }
        catch (Exception error) when (error is HttpRequestException or IOException or InvalidDataException
            or JsonException or OperationCanceledException)
        {
            if (!closing && manual)
                updateStatusKey = "UpdateCheckFailed";
        }
        finally
        {
            checkingUpdate = false;
            if (!closing)
                RenderUpdateStatus();
        }
    }

    private void RenderUpdateStatus()
    {
        CheckUpdateButton.IsEnabled = !checkingUpdate;
        UpdateStatus.Text = updateStatusKey switch
        {
            "UpdateAvailable" => Ui.Format("UpdateAvailable", availableUpdate!),
            { } key => Ui[key],
            _ => ""
        };
        OpenUpdateButton.Visibility = availableUpdate is not null ? Visibility.Visible : Visibility.Collapsed;
    }

    internal void OpenUpdatePage()
    {
        try
        {
            using var browser = Process.Start(new ProcessStartInfo(ReleaseUpdates.DownloadPage) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            OpenSettings();
            Status.Text = Ui["OpenUpdatePageFailed"];
        }
    }

    private void OpenUpdatePageClick(object sender, RoutedEventArgs e) => OpenUpdatePage();
}
