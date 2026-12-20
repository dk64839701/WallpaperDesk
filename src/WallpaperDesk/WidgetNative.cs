using System.Runtime.InteropServices;

namespace WallpaperDesk;

internal static partial class WidgetNative
{
    internal const int ExtendedStyle = -20;
    internal const int ToolWindow = 0x80;
    internal const int AppWindow = 0x40000;
    internal const int NoActivate = 0x08000000;
    internal const int Transparent = 0x20;
    internal const int Topmost = 0x08;
    internal const uint NoSize = 0x1;
    internal const uint NoMove = 0x2;
    internal const uint NoZOrder = 0x4;
    internal const uint NoActivation = 0x10;
    internal const uint NoOwnerZOrder = 0x200;
    internal const uint PreviousWindow = 3;
    internal const uint NearestMonitor = 2;
    internal const uint ForegroundEvent = 3;
    internal const uint SkipOwnProcess = 2;
    internal const int ShowWithoutActivation = 4;

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        internal int Left, Top, Right, Bottom;
        internal readonly int Width => Right - Left;
        internal readonly int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct ScreenPoint
    {
        internal int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MonitorInfo
    {
        internal int Size;
        internal Rect Bounds, Work;
        internal uint Flags;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    internal delegate void WinEvent(nint hook, uint eventType, nint window, int objectId, int childId, uint thread, uint time);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongW")]
    internal static partial int GetWindowLong(nint window, int index);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongW")]
    internal static partial int SetWindowLong(nint window, int index, int value);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetWindowRect(nint window, out Rect rect);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetCursorPos(out ScreenPoint point);

    [LibraryImport("user32.dll")]
    internal static partial nint MonitorFromRect(in Rect rect, uint flags);

    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [LibraryImport("user32.dll")]
    internal static partial nint GetWindow(nint window, uint relation);

    [LibraryImport("user32.dll")]
    internal static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    internal static partial nint GetShellWindow();

    [LibraryImport("user32.dll", EntryPoint = "FindWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial nint FindWindowEx(nint parent, nint after, string className, string? title);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool IsIconic(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool IsWindowVisible(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool ShowWindow(nint window, int command);

    [DllImport("user32.dll")]
    internal static extern nint SetWinEventHook(uint min, uint max, nint dll, WinEvent callback, uint process, uint thread, uint flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool UnhookWinEvent(nint hook);
}
