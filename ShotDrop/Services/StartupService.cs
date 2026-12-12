using Microsoft.Win32;

namespace ShotDrop.Services;

public static class StartupService
{
    private const string AppName = "ShotDrop";

    public static void Enable()
    {
        using var key =
            Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run",
                true);

        key?.SetValue(
            AppName,
            Environment.ProcessPath);
    }

    public static void Disable()
    {
        using var key =
            Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run",
                true);

        key?.DeleteValue(
            AppName,
            false);
    }

    public static bool IsEnabled()
    {
        using var key =
            Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run");

        return key?.GetValue(AppName) != null;
    }
}