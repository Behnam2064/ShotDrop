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
        Width = 540; Height = 510; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock { Text = "Clipboard drag and drop", FontSize = 20, Margin = new Thickness(0,0,0,20) });
        var files = new CheckBox { Content = "Enable dragging copied files", IsChecked = settings.EnableFileDrag, Margin = new Thickness(0,0,0,16) };
        var text = new CheckBox { Content = "Enable dragging copied text as plain text", IsChecked = settings.EnableTextDrag, Margin = new Thickness(0,0,0,20) };
        panel.Children.Add(files); panel.Children.Add(text);
        panel.Children.Add(new TextBlock { Text = "Allowed extensions (empty = all): .pdf, .zip, .png" });
        var extensions = new TextBox { Text = settings.AllowedFileExtensions, Margin = new Thickness(0,6,0,16) };
        panel.Children.Add(extensions);
        panel.Children.Add(new TextBlock { Text = @"File name regex (empty = all): ^report.*\.pdf$" });
        var pattern = new TextBox { Text = settings.FileNamePattern, Margin = new Thickness(0,6,0,12) };
        panel.Children.Add(pattern);
        panel.Children.Add(new TextBlock { Text = "Both filters must match. Matching ignores case. Regex includes the extension.", TextWrapping = TextWrapping.Wrap });
        var error = new TextBlock { Foreground = System.Windows.Media.Brushes.Firebrick, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,8,0,8) };
        panel.Children.Add(error);
        var save = new Button { Content = "Save", Height = 32, IsDefault = true };
        save.Click += (_, _) => {
            if (!string.IsNullOrWhiteSpace(pattern.Text))
            {
                try { FileDragFilter.CreateRegex(pattern.Text); }
                catch (ArgumentException) { error.Text = "Invalid regular expression. Please correct it before saving."; return; }
            }
            var parsed = FileDragFilter.ParseExtensions(extensions.Text);
            if (parsed.Any(x => x.Length < 2 || x.Skip(1).Any(c => !char.IsLetterOrDigit(c) && c != '_' && c != '-')))
            { error.Text = "Enter extensions such as .pdf, .zip or .png, separated by commas."; return; }
            settings.AllowedFileExtensions = string.Join(", ", parsed);
            settings.FileNamePattern = pattern.Text;
            settings.EnableFileDrag = files.IsChecked == true;
            settings.EnableTextDrag = text.IsChecked == true;
            SettingsService.Save(settings);
            DialogResult = true;
        };
        panel.Children.Add(save); Content = panel;
    }
}
