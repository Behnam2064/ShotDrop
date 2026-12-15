using System.ComponentModel;
using System.Runtime.CompilerServices;
namespace ShotDrop.Models;

public sealed class FileDragRule : INotifyPropertyChanged
{
    private string _name = "New rule";
    private string _extensions = "";
    private string _pattern = "";
    private bool _isEnabled = true;
    public string Name { get => _name; set => Set(ref _name, value); }
    public string Extensions { get => _extensions; set => Set(ref _extensions, value); }
    public string Pattern { get => _pattern; set => Set(ref _pattern, value); }
    public bool IsEnabled { get => _isEnabled; set => Set(ref _isEnabled, value); }
    private bool _isTestMatch;
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsTestMatch { get => _isTestMatch; set => Set(ref _isTestMatch, value); }
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
