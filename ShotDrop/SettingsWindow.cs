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
        Width = 850; Height = 740; MinWidth = 680; MinHeight = 650;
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
        var matchBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(220, 252, 231));
        var cellStyle = new Style(typeof(DataGridCell));
        var matchTrigger = new DataTrigger { Binding = new Binding(nameof(FileDragRule.IsTestMatch)), Value = true };
        matchTrigger.Setters.Add(new Setter(Control.BackgroundProperty, matchBrush));
        matchTrigger.Setters.Add(new Setter(Control.ForegroundProperty, System.Windows.Media.Brushes.DarkGreen));
        matchTrigger.Setters.Add(new Setter(FrameworkElement.ToolTipProperty, "This enabled rule matches the test filename."));
        cellStyle.Triggers.Add(matchTrigger);
        grid.CellStyle = cellStyle;
        grid.Columns.Add(new DataGridCheckBoxColumn { Header = "Enabled", Binding = new Binding("IsEnabled") { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged } });
        foreach (var column in new[] { ("Name", "Name"), ("Extensions", "Extensions"), ("Filename Regex", "Pattern") })
            grid.Columns.Add(new DataGridTextColumn { Header = column.Item1, Binding = new Binding(column.Item2) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged }, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
        var tester = new GroupBox { Header = "Test rules", Margin = new Thickness(0,12,0,4) };
        var testPanel = new StackPanel { Margin = new Thickness(10) };
        tester.Content = testPanel;
        footer.Children.Insert(0, tester);
        testPanel.Children.Add(new TextBlock { Text = "Enter a filename, including its extension. No existing file is required. Matching enabled rules are highlighted in green." });
        var filename = new TextBox { Margin = new Thickness(0,6,0,6) };
        testPanel.Children.Add(filename);
        var result = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,8,0,0) };
        testPanel.Children.Add(new ScrollViewer { Content = result, MaxHeight = 100, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        void UpdateTest()
        {
            foreach (var rule in rules) rule.IsTestMatch = false;
            var name = filename.Text.Trim();
            if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0 || name is "." or "..")
            { result.Text = "Enter a valid filename, without a folder path."; return; }
            var matching = new List<string>();
            var problems = new List<string>();
            foreach (var rule in rules.Where(r => r.IsEnabled))
            {
                var label = string.IsNullOrWhiteSpace(rule.Name) ? "(Unnamed rule)" : rule.Name;
                try
                {
                    if (!string.IsNullOrWhiteSpace(rule.Pattern))
                        FileDragFilter.CreateRegex(rule.Pattern).IsMatch(name);
                    if (FileDragFilter.MatchesRule(name, rule))
                    {
                        rule.IsTestMatch = true;
                        matching.Add(label);
                    }
                }
                catch (ArgumentException) { problems.Add($"Invalid regex: {label}"); }
                catch (System.Text.RegularExpressions.RegexMatchTimeoutException) { problems.Add($"Regex timed out: {label}"); }
            }
            var allowed = files.IsChecked == true && matching.Count > 0;
            result.Text = (allowed ? "Can drag: Yes" : "Can drag: No")
                + (files.IsChecked == true ? "" : " (file dragging is disabled)")
                + "\nMatching enabled rules: " + (matching.Count == 0 ? "None" : string.Join(", ", matching))
                + (problems.Count == 0 ? "" : "\n" + string.Join("\n", problems))
                + "\nBased on current edits. Actual dragging also requires an existing copied file.";
        }
        var testTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        void ScheduleTest()
        {
            testTimer.Stop();
            foreach (var rule in rules) rule.IsTestMatch = false;
            result.Text = "Updating…";
            testTimer.Start();
        }
        testTimer.Tick += (_, _) => { testTimer.Stop(); UpdateTest(); };
        System.ComponentModel.PropertyChangedEventHandler ruleChanged = (_, args) => {
            if (args.PropertyName != nameof(FileDragRule.IsTestMatch)) ScheduleTest();
        };
        var watched = new HashSet<FileDragRule>();
        void WatchRules()
        {
            foreach (var removed in watched.Where(r => !rules.Contains(r)).ToArray())
            { removed.PropertyChanged -= ruleChanged; watched.Remove(removed); }
            foreach (var rule in rules)
                if (watched.Add(rule)) rule.PropertyChanged += ruleChanged;
        }
        WatchRules();
        rules.CollectionChanged += (_, _) => { WatchRules(); ScheduleTest(); };
        filename.TextChanged += (_, _) => ScheduleTest();
        files.Checked += (_, _) => ScheduleTest();
        files.Unchecked += (_, _) => ScheduleTest();
        Closed += (_, _) => {
            testTimer.Stop();
            foreach (var rule in watched) rule.PropertyChanged -= ruleChanged;
        };
        UpdateTest();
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
