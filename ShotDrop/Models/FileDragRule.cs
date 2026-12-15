namespace ShotDrop.Models;

public sealed class FileDragRule
{
    public string Name { get; set; } = "New rule";
    public string Extensions { get; set; } = "";
    public string Pattern { get; set; } = "";
    public bool IsEnabled { get; set; } = true;
}
