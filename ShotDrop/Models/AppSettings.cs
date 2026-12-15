namespace ShotDrop.Models;

public sealed class AppSettings
{
    public List<FavoriteFolder> FavoriteFolders { get; set; } = [];

    public List<RecentFile> RecentFiles { get; set; } = [];

    public List<FileDragRule>? FileDragRules { get; set; }

    public bool EnableFileDrag { get; set; }

    public string AllowedFileExtensions { get; set; } = "";

    public string FileNamePattern { get; set; } = "";

    public bool EnableTextDrag { get; set; }

    public bool HidePopupAfterDrag { get; set; } = true;

    public PopupPosition PopupPosition { get; set; } = PopupPosition.TopRight;

    public bool StartWithWindows { get; set; }
}

