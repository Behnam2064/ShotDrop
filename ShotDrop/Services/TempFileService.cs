using System.IO;

namespace ShotDrop.Services;

public static class TempFileService
{
    public static void Cleanup()
    {
        var tempFolder = Path.GetTempPath();

        var files = Directory.GetFiles(
            tempFolder,
            "ShotDrop_*.png");

        foreach (var file in files)
        {
            try
            {
                File.Delete(file);
            }
            catch
            {
            }
        }
    }
}