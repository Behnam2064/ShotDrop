using System.Windows.Media.Imaging;

namespace ShotDrop.Models;

public sealed class ScreenshotItem
{
    public Guid Id { get; } = Guid.NewGuid();

    public DateTime CreatedAt { get; } = DateTime.Now;

    public BitmapSource Image { get; set; } = null!;

    public string DisplayName =>
        CreatedAt.ToString("HH:mm:ss");
}