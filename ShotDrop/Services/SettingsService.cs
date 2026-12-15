using ShotDrop.Models;
using System.IO;
using System.Text.Json;

namespace ShotDrop.Services;

public static class SettingsService
{
    private static readonly string AppFolder =
        Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "ShotDrop");

    private static readonly string SettingsFile =
        Path.Combine(
            AppFolder,
            "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsFile))
                return new AppSettings();

            var json =
                File.ReadAllText(SettingsFile);

            var settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            FileDragFilter.EnsureRules(settings);
            return settings;
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(AppFolder);

        var json =
            JsonSerializer.Serialize(
                settings,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });

        File.WriteAllText(
            SettingsFile,
            json);
    }
}