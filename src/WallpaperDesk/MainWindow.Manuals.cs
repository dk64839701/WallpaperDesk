using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace WallpaperDesk;

public partial class MainWindow
{
    private void ViewManualClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: UserManual manual })
            return;
        try
        {
            using var browser = Process.Start(new ProcessStartInfo(manual.ViewUrl) { UseShellExecute = true });
            ManualStatus.Text = "";
        }
        catch (Win32Exception)
        {
            ShowManualStatus("ManualViewFailed");
        }
    }

    private async void DownloadManualClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: UserManual manual } || !ManualLinks.IsEnabled)
            return;
        var dialog = new SaveFileDialog
        {
            Title = Ui["ManualDownload"],
            Filter = Ui["ManualPdfFilter"] + "|*.pdf",
            FileName = manual.FileName,
            DefaultExt = ".pdf"
        };
        if (dialog.ShowDialog(this) != true)
            return;

        ManualLinks.IsEnabled = false;
        ShowManualStatus("ManualDownloading");
        try
        {
            await manual.SaveAsync(dialog.FileName, windowLifetime.Token);
            if (!closing)
                ShowManualStatus("ManualSaved");
        }
        catch (Exception error) when (error is HttpRequestException or IOException or InvalidDataException
            or UnauthorizedAccessException or OperationCanceledException)
        {
            if (!closing)
                ShowManualStatus("ManualDownloadFailed");
        }
        finally
        {
            if (!closing)
                ManualLinks.IsEnabled = true;
        }
    }

    private void ShowManualStatus(string key) => ManualStatus.SetResourceReference(TextBlock.TextProperty, "Ui." + key);
}
