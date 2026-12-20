using System.IO;
using System.Security;
using Microsoft.Win32;

namespace WallpaperDesk;

internal sealed class LoginStartup(string registryPath = LoginStartup.RunKey)
{
    internal const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
#if WALLPAPERDESK_INSTALLER_QA
    internal const string EntryName = "WallpaperDesk.QA";
#else
    internal const string EntryName = "WallpaperDesk";
#endif
    internal const string StartupArgument = "--startup";

    internal static bool TryApplyInstallerOption(string[] args, out int exitCode)
    {
        exitCode = 0;
        if (args is not ["--setup-login-enable" or "--setup-login-disable"])
            return false;
        try
        {
            new LoginStartup().WriteCommand(args[0] == "--setup-login-enable" ? CurrentCommand() : null);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException)
        {
            exitCode = 1;
        }
        return true;
    }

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
            process = Path.Combine(AppContext.BaseDirectory, typeof(LoginStartup).Assembly.GetName().Name + ".exe");
            if (!File.Exists(process))
                throw new IOException("WallpaperDesk.exe");
        }
        return BuildCommand(process);
    }

    internal static string BuildCommand(string executable) => $"\"{executable}\" {StartupArgument}";
}
