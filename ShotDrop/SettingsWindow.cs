using ShotDrop.Models;
using ShotDrop.Services;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
namespace ShotDrop;

public sealed class SettingsWindow : Window
{
    public SettingsWindow(AppSettings settings)
    {
        Title = "ShotDrop Settings";
        Width = 850; Height = 560; MinWidth = 680; MinHeight = 440;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        FileDragFilter.EnsureRules(settings);
        // Edit copies so cancelling never changes live settings.
        var rules = new ObservableCollection<FileDragRule>(settings.FileDragRules!.Select(r =>
            new FileDragRule { Name = r.Name, Extensions = r.Extensions, Pattern = r.Pattern, IsEnabled = r.IsEnabled }));
        var panel = new DockPanel { Margin = new Thickness(24) };
        var header = new StackPanel();
        DockPanel.SetDock(header, Dock.Top); panel.Children.Add(header);
        header.Children.Add(new TextBlock { Text = "Clipboard drag and drop", FontSize = 20, Margin = new Thickness(0,0,0,16) });
        var files = new CheckBox { Content = "Enable dragging copied files", IsChecked = settings.EnableFileDrag, Margin = new Thickness(0,0,0,12) };
        var text = new CheckBox { Content = "Enable dragging copied text", IsChecked = settings.EnableTextDrag, Margin = new Thickness(0,0,0,16) };
        header.Children.Add(files); header.Children.Add(text);
        header.Children.Add(new TextBlock { Text = "A file must match any enabled rule. Within a rule, both filters must match.\nEmpty filters match all. No enabled rules means no files. Matching ignores case.\nExtensions: .pdf, .zip   |   Filename regex (includes extension): ^report.*\\.pdf$", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,12) });
        var footer = new StackPanel(); DockPanel.SetDock(footer, Dock.Bottom); panel.Children.Add(footer);
        var error = new TextBlock { Foreground = System.Windows.Media.Brushes.Firebrick, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,8,0,8) };
        footer.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        footer.Children.Add(buttons);
        var grid = new DataGrid { ItemsSource = rules, AutoGenerateColumns = false, CanUserAddRows = false, CanUserDeleteRows = false, SelectionMode = DataGridSelectionMode.Single };
        grid.Columns.Add(new DataGridCheckBoxColumn { Header = "Enabled", Binding = new Binding("IsEnabled") });
        foreach (var column in new[] { ("Name", "Name"), ("Extensions", "Extensions"), ("Filename Regex", "Pattern") })
            grid.Columns.Add(new DataGridTextColumn { Header = column.Item1, Binding = new Binding(column.Item2), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        void AddButton(string label, RoutedEventHandler action)
        {
            var button = new Button { Content = label, Padding = new Thickness(16,6,16,6), Margin = new Thickness(0,0,8,0) };
            button.Click += action; buttons.Children.Add(button);
        }
        AddButton("Add rule", (_, _) => { var rule = new FileDragRule(); rules.Add(rule); grid.SelectedItem = rule; grid.ScrollIntoView(rule); });
        AddButton("Delete selected", (_, _) => { if (grid.SelectedItem is FileDragRule rule) rules.Remove(rule); });
        AddButton("Save", (_, _) => {
            if (!grid.CommitEdit(DataGridEditingUnit.Cell, true) || !grid.CommitEdit(DataGridEditingUnit.Row, true)) return;
            foreach (var rule in rules)
            {
                if (string.IsNullOrWhiteSpace(rule.Name)) { error.Text = "Each rule needs a name."; return; }
                if (!string.IsNullOrWhiteSpace(rule.Pattern))
                {
                    try { FileDragFilter.CreateRegex(rule.Pattern); }
                    catch (ArgumentException) { error.Text = $"Invalid regex in '{rule.Name}'."; return; }
                }
                var parsed = FileDragFilter.ParseExtensions(rule.Extensions ?? "");
                if (parsed.Any(x => x.Length < 2 || x.Skip(1).Any(c => !char.IsLetterOrDigit(c) && c != '_' && c != '-')))
                { error.Text = $"Invalid extensions in '{rule.Name}'. Use .pdf, .zip, .png."; return; }
                rule.Extensions = string.Join(", ", parsed);
                rule.Name = rule.Name.Trim();
            }
            settings.FileDragRules = rules.ToList();
            settings.EnableFileDrag = files.IsChecked == true;
            settings.EnableTextDrag = text.IsChecked == true;
            SettingsService.Save(settings);
            DialogResult = true;
        });
        AddButton("Cancel", (_, _) => { DialogResult = false; });
        panel.Children.Add(grid); Content = panel;
    }
}
