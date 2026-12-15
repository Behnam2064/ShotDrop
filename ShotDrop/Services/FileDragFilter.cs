using System.IO;
using System.Text.RegularExpressions;
using ShotDrop.Models;
namespace ShotDrop.Services;

public static class FileDragFilter
{
    public static string[] ParseExtensions(string value) => value
        .Split(new[] { ',', ';', ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)
        .Select(x => "." + x.Trim().TrimStart('*', '.')).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public static Regex CreateRegex(string pattern) => new(pattern,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    public static bool Matches(string path, AppSettings settings)
    {
        if (!File.Exists(path)) return false;
        var extensions = ParseExtensions(settings.AllowedFileExtensions ?? "");
        if (extensions.Length > 0 && !extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            return false;
        if (string.IsNullOrWhiteSpace(settings.FileNamePattern)) return true;
        try { return CreateRegex(settings.FileNamePattern).IsMatch(Path.GetFileName(path)); }
        catch (ArgumentException) { return false; }
        catch (RegexMatchTimeoutException) { return false; }
    }
}
