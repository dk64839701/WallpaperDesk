using System.IO;
using Microsoft.Win32;

namespace WallpaperDesk;

internal sealed class LoginStartup(string registryPath = LoginStartup.RunKey)
{
    internal const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string EntryName = "WallpaperDesk";
    internal const string StartupArgument = "--startup";

    internal string? ReadCommand()
    {
        using var key = Registry.CurrentUser.OpenSubKey(registryPath);
        return key?.GetValue(EntryName, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
    }

    internal void WriteCommand(string? command)
    {
        if (command is null)
        {
            using var existing = Registry.CurrentUser.OpenSubKey(registryPath, writable: true);
            existing?.DeleteValue(EntryName, throwOnMissingValue: false);
            return;
        }
        if (command.Length > 260)
            throw new PathTooLongException("The Windows Run command is longer than 260 characters.");
        using var key = Registry.CurrentUser.CreateSubKey(registryPath);
        key.SetValue(EntryName, command, RegistryValueKind.String);
    }

    internal static string CurrentCommand()
    {
        var process = Environment.ProcessPath ?? throw new IOException("Executable path unavailable.");
        if (Path.GetFileName(process).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
        {
            process = Path.ChangeExtension(typeof(LoginStartup).Assembly.Location, ".exe");
            if (!File.Exists(process))
                throw new IOException("WallpaperDesk.exe");
        }
        return BuildCommand(process);
    }

    internal static string BuildCommand(string executable) => $"\"{executable}\" {StartupArgument}";
}
