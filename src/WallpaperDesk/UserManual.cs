using System.IO;
using System.Net.Http;

namespace WallpaperDesk;

internal sealed record UserManual(AppLanguage Language, string DisplayName, string Code)
{
    private const string Repository = "dk64839701/WallpaperDesk";
    private const string Directory = "docs/manuals";
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(30),
        MaxResponseContentBufferSize = 16 * 1024 * 1024
    };
    private static readonly UserManual[] Manuals =
    [
        new(AppLanguage.Korean, "한국어", "KO"),
        new(AppLanguage.English, "English", "EN"),
        new(AppLanguage.Azerbaijani, "Azərbaycan dili", "AZ"),
        new(AppLanguage.Turkish, "Türkçe", "TR")
    ];

    internal string FileName => $"WallpaperDesk_v1.1.0_Manual_{Code}_Illustrated.pdf";
    internal string ViewUrl => $"https://github.com/{Repository}/blob/main/{Directory}/{FileName}";
    internal string DownloadUrl => $"https://raw.githubusercontent.com/{Repository}/main/{Directory}/{FileName}";

    internal static IEnumerable<UserManual> ForLanguage(AppLanguage language) =>
        Manuals.OrderByDescending(manual => manual.Language == language);

    internal Task SaveAsync(string destination, CancellationToken cancellationToken) =>
        SaveAsync(Client, destination, cancellationToken);

    internal async Task SaveAsync(HttpClient client, string destination, CancellationToken cancellationToken)
    {
        var contents = await client.GetByteArrayAsync(DownloadUrl, cancellationToken).ConfigureAwait(false);
        if (!contents.AsSpan().StartsWith("%PDF-"u8))
            throw new InvalidDataException("The manual response is not a PDF.");
        var temporary = Path.Combine(Path.GetDirectoryName(destination)!, $"{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllBytesAsync(temporary, contents, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }
}
