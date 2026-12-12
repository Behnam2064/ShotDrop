namespace ShotDrop.Models;

public sealed class RecentFile
{
    public string FileName { get; set; } = "";

    public string FullPath { get; set; } = "";

    public DateTime CreatedAt { get; set; }

    public override string ToString()
    {
        return FileName;
    }
}