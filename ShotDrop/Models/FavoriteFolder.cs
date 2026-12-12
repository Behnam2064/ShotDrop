using System.ComponentModel;

namespace ShotDrop.Models;

public sealed class FavoriteFolder : INotifyPropertyChanged
{
    private bool _isDragOver;

    public bool IsDefault { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public bool IsDragOver
    {
        get => _isDragOver;
        set
        {
            _isDragOver = value;
            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(IsDragOver)));
        }
    }

    public override string ToString()
    {
        return Name + $" ({Path})";
    }

    public event PropertyChangedEventHandler?
        PropertyChanged;
}