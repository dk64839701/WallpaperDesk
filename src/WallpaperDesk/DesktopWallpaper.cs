using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

namespace WallpaperDesk;

internal sealed class DesktopWallpaper(string cacheDirectory)
{
    private static readonly Guid DesktopWallpaperClass = new("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD");

    internal sealed record PreparedPhoto(string Path, bool Converted);

    public PreparedPhoto Prepare(string path)
    {
        using var stream = File.OpenRead(path);
        var bitmap = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        if (!Path.GetExtension(path).Equals(".webp", StringComparison.OrdinalIgnoreCase))
            return new PreparedPhoto(path, false);

        Directory.CreateDirectory(cacheDirectory);
        var converted = Path.Combine(cacheDirectory, $"webp-{Guid.NewGuid():N}.png");
        try
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(bitmap.Frames[0]);
            using var output = File.Create(converted);
            encoder.Save(output);
            return new PreparedPhoto(converted, true);
        }
        catch
        {
            TryDelete(converted);
            throw;
        }
    }

    public void Apply(PreparedPhoto photo, WallpaperPosition position)
    {
        // A null monitor ID applies the same source file to all displays.
        WithDesktop(desktop =>
        {
            desktop.SetPosition(position);
            desktop.SetWallpaper(null, photo.Path);
        });
    }

    public static void SetPosition(WallpaperPosition position) =>
        WithDesktop(desktop => desktop.SetPosition(position));

    private static void WithDesktop(Action<IDesktopWallpaper> action)
    {
        var type = Type.GetTypeFromCLSID(DesktopWallpaperClass, throwOnError: true)!;
        var desktop = (IDesktopWallpaper)Activator.CreateInstance(type)!;
        try
        {
            action(desktop);
        }
        finally
        {
            Marshal.ReleaseComObject(desktop);
        }
    }

    public void CleanStaleConversions(PreparedPhoto current)
    {
        try
        {
            foreach (var path in Directory.EnumerateFiles(cacheDirectory, "webp-*.png"))
            {
                if (!current.Converted || !StringComparer.OrdinalIgnoreCase.Equals(path, current.Path))
                    TryDelete(path);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
        }
    }

    public static void Discard(PreparedPhoto photo)
    {
        if (photo.Converted)
            TryDelete(photo.Path);
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
    }

    [ComImport]
    [Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitor,
            [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);

        void GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? monitor,
            [MarshalAs(UnmanagedType.LPWStr)] out string wallpaper);

        void GetMonitorDevicePathAt(uint index, [MarshalAs(UnmanagedType.LPWStr)] out string monitor);
        void GetMonitorDevicePathCount(out uint count);
        void GetMonitorRect([MarshalAs(UnmanagedType.LPWStr)] string monitor, out NativeRect rect);
        void SetBackgroundColor(uint color);
        void GetBackgroundColor(out uint color);
        void SetPosition(WallpaperPosition position);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left, Top, Right, Bottom;
    }
}
