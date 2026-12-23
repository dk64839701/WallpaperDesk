using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace WallpaperDesk;

internal static class ReleaseUpdates
{
    internal const string DownloadPage = "https://github.com/dk64839701/WallpaperDesk/releases/latest";
    private const string LatestReleaseApi = "https://api.github.com/repos/dk64839701/WallpaperDesk/releases/latest";
    internal static Version CurrentVersion { get; } = Version.Parse(typeof(ReleaseUpdates).Assembly.GetName().Version!.ToString(3));
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(10),
        MaxResponseContentBufferSize = 1024 * 1024
    };

    internal static Task<Version?> CheckAsync(CancellationToken cancellationToken) =>
        CheckAsync(Client, CurrentVersion, cancellationToken);

    internal static async Task<Version?> CheckAsync(HttpClient client, Version current, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseApi);
        request.Headers.UserAgent.ParseAdd("WallpaperDesk");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        using var release = JsonDocument.Parse(content);
        var root = release.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Expected a GitHub release object.");
        if ((root.TryGetProperty("draft", out var draft) && draft.ValueKind == JsonValueKind.True)
            || (root.TryGetProperty("prerelease", out var prerelease) && prerelease.ValueKind == JsonValueKind.True))
            return null;
        if (!root.TryGetProperty("tag_name", out var tag) || tag.ValueKind != JsonValueKind.String
            || !Version.TryParse(tag.GetString()?.TrimStart('v', 'V'), out var latest)
            || latest.Build < 0 || latest.Revision >= 0)
            throw new InvalidDataException("Expected a three-part release version.");
        return latest > current ? latest : null;
    }
}
