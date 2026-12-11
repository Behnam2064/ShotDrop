using System.IO;
using System.Windows.Media.Imaging;

namespace ShotDrop.Services;

public static class AppDataService
{
    private static readonly string AppFolder =
        Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "ShotDrop");

    public static string LatestImagePath =>
        Path.Combine(
            AppFolder,
            "latest.png");

    public static void SaveLatest(
        BitmapSource image)
    {
        Directory.CreateDirectory(AppFolder);

        var encoder = new PngBitmapEncoder();

        encoder.Frames.Add(
            BitmapFrame.Create(image));

        using var stream =
            File.Create(LatestImagePath);

        encoder.Save(stream);
    }
}