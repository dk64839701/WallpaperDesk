using System.IO;

namespace WallpaperDesk;

internal static class PhotoCatalog
{
    private static readonly HashSet<string> Extensions =
        new([".jpg", ".jpeg", ".png", ".bmp", ".webp"], StringComparer.OrdinalIgnoreCase);

    public static (string[] Paths, int Unavailable) Scan(AppSettings settings)
    {
        var photos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = settings.IncludeSubfolders,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
            MaxRecursionDepth = 128
        };
        int unavailable = 0;
        foreach (var folder in settings.PhotoFolders)
        {
            try
            {
                if (!Directory.Exists(folder))
                {
                    unavailable++;
                    continue;
                }
                foreach (var path in Directory.EnumerateFiles(folder, "*", options))
                {
                    if (Extensions.Contains(Path.GetExtension(path)))
                        photos.Add(path);
                }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
            {
                unavailable++;
            }
        }
        return (photos.Order(StringComparer.OrdinalIgnoreCase).ToArray(), unavailable);
    }

    public static IEnumerable<string> Candidates(string[] photos, string? current, PhotoOrder order)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        if (order == PhotoOrder.Random)
        {
            var shuffled = photos.Where(path => !comparer.Equals(path, current)).ToArray();
            Random.Shared.Shuffle(shuffled.AsSpan());
            return shuffled;
        }

        var index = current is null ? -1 : Array.BinarySearch(photos, current, comparer);
        var start = index < 0 ? ~index : index + 1;
        return photos.Skip(start).Concat(photos.Take(start)).Where(path => !comparer.Equals(path, current));
    }
}

internal sealed class PhotoHistory(string? initialPhoto)
{
    private const int Capacity = 100;
    private readonly List<string> paths = initialPhoto is null ? [] : [initialPhoto];
    private int cursor = initialPhoto is null ? -1 : 0;

    public string? Current => cursor < 0 ? null : paths[cursor];

    public IEnumerable<(string Path, int Index)> Entries(int direction)
    {
        for (int index = cursor + direction; index >= 0 && index < paths.Count; index += direction)
            yield return (paths[index], index);
    }

    public void MoveTo(int index) => cursor = index;

    public void Add(string path)
    {
        if (cursor + 1 < paths.Count)
            paths.RemoveRange(cursor + 1, paths.Count - cursor - 1);
        paths.Add(path);
        if (paths.Count > Capacity)
            paths.RemoveAt(0);
        cursor = paths.Count - 1;
    }
}
