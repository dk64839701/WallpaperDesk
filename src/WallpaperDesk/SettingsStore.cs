using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace WallpaperDesk;

internal enum IntervalUnit { Seconds, Minutes, Hours }
internal enum PhotoOrder { Random, Sequential }
internal enum WallpaperPosition { Center, Tile, Stretch, Fit, Fill, Span }
internal enum AppLanguage { Korean, English, Azerbaijani, Turkish }
internal enum AppTheme { System, Light, Dark }

internal sealed record AppSettings
{
    public string[] PhotoFolders { get; init; } = [];
    public bool IncludeSubfolders { get; init; }
    public int IntervalValue { get; init; } = 5;
    public IntervalUnit IntervalUnit { get; init; } = IntervalUnit.Minutes;
    public PhotoOrder Order { get; init; } = PhotoOrder.Random;
    public WallpaperPosition Position { get; init; } = WallpaperPosition.Fill;
    public bool Paused { get; init; }
    public string? LastPhoto { get; init; }
    public WidgetSettings Widgets { get; init; } = new();
    public ClockAlarm[] Alarms { get; init; } = [];
    public bool RunAtLogin { get; init; }
    public bool StartInTray { get; init; }
    public bool CheckForUpdates { get; init; }
    public bool WidgetsHidden { get; init; }
    public AppLanguage Language { get; init; }
    public AppTheme Theme { get; init; }

    [JsonIgnore]
    public TimeSpan Interval => IntervalUnit switch
    {
        IntervalUnit.Seconds => TimeSpan.FromSeconds(IntervalValue),
        IntervalUnit.Hours => TimeSpan.FromHours(IntervalValue),
        _ => TimeSpan.FromMinutes(IntervalValue)
    };

    internal const int MaxInterval = 999;
}

internal sealed class SettingsStore(string directory)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    private readonly string path = Path.Combine(directory, "settings.json");
    private string BackupPath => path + ".bak";

    public (AppSettings Settings, bool Recovered) Load()
    {
        try
        {
            return (Read(path), false);
        }
        catch (Exception error) when (MissingOrInvalid(error))
        {
            try
            {
                return (Read(BackupPath), true);
            }
            catch (Exception backupError) when (MissingOrInvalid(backupError))
            {
                return (new AppSettings(), error is JsonException || backupError is JsonException);
            }
        }
    }

    private static bool MissingOrInvalid(Exception error) =>
        error is FileNotFoundException or DirectoryNotFoundException or JsonException;

    private static AppSettings Read(string file)
    {
        using var stream = File.OpenRead(file);
        var settings = JsonSerializer.Deserialize<AppSettings>(stream, JsonOptions);
        if (settings?.PhotoFolders is null ||
            settings.PhotoFolders.Any(path => string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path)) ||
            settings.IntervalValue is < 1 or > AppSettings.MaxInterval ||
            settings.Widgets is not { IsValid: true } ||
            !Enum.IsDefined(settings.Language) || !Enum.IsDefined(settings.Theme))
        {
            throw new JsonException("Invalid WallpaperDesk settings.");
        }
        var alarms = settings.Alarms?.Where(alarm => alarm is { IsValid: true })
            .DistinctBy(alarm => alarm.Id).ToArray() ?? [];
        return settings with { Alarms = alarms };
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(directory, $"settings-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, settings, JsonOptions);
                stream.Flush(flushToDisk: true);
            }

            // Replacing only after a durable write keeps the last complete document readable.
            if (File.Exists(path))
                File.Replace(temporaryPath, path, BackupPath, ignoreMetadataErrors: true);
            else
                File.Move(temporaryPath, path);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }
}
