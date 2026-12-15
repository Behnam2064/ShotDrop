using ShotDrop.Models;
using ShotDrop.Services;
using System.Windows;
using System.Windows.Controls;
namespace ShotDrop;

public sealed class SettingsWindow : Window
{
    public SettingsWindow(AppSettings settings)
    {
        Title = "ShotDrop Settings";
        Width = 460; Height = 260; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock { Text = "Clipboard drag and drop", FontSize = 20, Margin = new Thickness(0,0,0,20) });
        var files = new CheckBox { Content = "Enable dragging copied files (all file types)", IsChecked = settings.EnableFileDrag, Margin = new Thickness(0,0,0,16) };
        var text = new CheckBox { Content = "Enable dragging copied text as plain text", IsChecked = settings.EnableTextDrag, Margin = new Thickness(0,0,0,20) };
        panel.Children.Add(files); panel.Children.Add(text);
        var save = new Button { Content = "Save", Height = 32, IsDefault = true };
        save.Click += (_, _) => {
            settings.EnableFileDrag = files.IsChecked == true;
            settings.EnableTextDrag = text.IsChecked == true;
            SettingsService.Save(settings);
            DialogResult = true;
        };
        panel.Children.Add(save); Content = panel;
    }
}
