namespace ShotDrop.Models;

public sealed class FavoriteFolder
{
    public string Name { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public override string ToString()
    {
        return Name + $" ({Path})";
    }
}