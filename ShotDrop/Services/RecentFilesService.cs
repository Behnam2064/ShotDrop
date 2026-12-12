using ShotDrop.Models;

namespace ShotDrop.Services;

public static class RecentFilesService
{
    public static void AddFile(
        AppSettings settings,
        RecentFile file)
    {
        settings.RecentFiles.Insert(0, file);

        while (settings.RecentFiles.Count > 20)
        {
            settings.RecentFiles.RemoveAt(
                settings.RecentFiles.Count - 1);
        }

        SettingsService.Save(settings);
    }
}