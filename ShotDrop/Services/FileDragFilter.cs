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

    public static void EnsureRules(AppSettings settings)
    {
        settings.FileDragRules ??= new List<FileDragRule>
        {
            new() { Name = "Default", Extensions = settings.AllowedFileExtensions,
                Pattern = settings.FileNamePattern }
        };
    }

    public static bool Matches(string path, AppSettings settings)
    {
        if (!File.Exists(path)) return false;
        EnsureRules(settings);
        return settings.FileDragRules!.Any(rule => rule.IsEnabled && MatchesRule(path, rule));
    }

    private static bool MatchesRule(string path, FileDragRule rule)
    {
        var extensions = ParseExtensions(rule.Extensions ?? "");
        if (extensions.Length > 0 && !extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            return false;
        if (string.IsNullOrWhiteSpace(rule.Pattern)) return true;
        try { return CreateRegex(rule.Pattern).IsMatch(Path.GetFileName(path)); }
        catch (ArgumentException) { return false; }
        catch (RegexMatchTimeoutException) { return false; }
    }
}
