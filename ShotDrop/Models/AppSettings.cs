namespace ShotDrop.Models;

public sealed class AppSettings
{
    public List<FavoriteFolder> FavoriteFolders { get; set; } = [];

    public List<RecentFile> RecentFiles { get; set; } = [];

    public bool StartWithWindows { get; set; }
}

