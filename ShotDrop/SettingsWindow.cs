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
        Width = 1000; Height = 820; MinWidth = 780; MinHeight = 720;
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI");
        FontSize = 13;
        Background = Brush("#F4F7FB");
        Foreground = Brush("#172B4D");
        Resources = (ResourceDictionary)System.Windows.Markup.XamlReader.Parse(SettingsStyles);
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        FileDragFilter.EnsureRules(settings);
        // Edit copies so cancelling never changes live settings.
        var rules = new ObservableCollection<FileDragRule>(settings.FileDragRules!.Select(r =>
            new FileDragRule { Name = r.Name, Extensions = r.Extensions, Pattern = r.Pattern, IsEnabled = r.IsEnabled }));
        var folders = new ObservableCollection<FavoriteFolder>(settings.FavoriteFolders.Select(f =>
            new FavoriteFolder { Name = f.Name, Path = f.Path, IsDefault = f.IsDefault }));
        var tabs = new TabControl { Margin = new Thickness(24,0,24,0), Background = System.Windows.Media.Brushes.Transparent, BorderThickness = new Thickness(0) };
        var general = new StackPanel { Margin = new Thickness(22) };
        general.Children.Add(Heading("General", "Choose how ShotDrop starts on your computer."));
        var startup = new CheckBox { Content = "Start with Windows", IsChecked = StartupService.IsEnabled(), Margin = new Thickness(0,0,0,20) };
        general.Children.Add(startup);
        general.Children.Add(new TextBlock { Text = "Popup position", FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0,8,0,8) });
        general.Children.Add(new TextBlock { Text = "Choose where the floating clipboard window appears on the primary screen.", TextWrapping = TextWrapping.Wrap, Foreground = Brush("#64748B"), Margin = new Thickness(0,0,0,12) });
        var positions = new[] {
            (PopupPosition.TopLeft, "Top left"), (PopupPosition.TopCenter, "Top center"), (PopupPosition.TopRight, "Top right"),
            (PopupPosition.CenterLeft, "Center left"), (PopupPosition.Center, "Center"), (PopupPosition.CenterRight, "Center right"),
            (PopupPosition.BottomLeft, "Bottom left"), (PopupPosition.BottomCenter, "Bottom center"), (PopupPosition.BottomRight, "Bottom right")
        };
        var position = new ComboBox { Width = 260, HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(10,8,10,8), Margin = new Thickness(0,0,0,16) };
        foreach (var choice in positions)
            position.Items.Add(new ComboBoxItem { Content = choice.Item2, Tag = choice.Item1 });
        position.SelectedItem = position.Items.Cast<ComboBoxItem>().FirstOrDefault(item => (PopupPosition)item.Tag == settings.PopupPosition) ?? position.Items[2];
        general.Children.Add(position);
        var hideAfterDrag = new CheckBox { Content = "Hide popup after a successful drag", IsChecked = settings.HidePopupAfterDrag, Margin = new Thickness(0,8,0,12) };
        general.Children.Add(hideAfterDrag);
        general.Children.Add(new TextBlock { Text = "Auto-hide pauses while the pointer is over the popup or a drag is in progress.", TextWrapping = TextWrapping.Wrap, Foreground = Brush("#64748B"), Margin = new Thickness(0,0,0,12) });
        general.Children.Add(new TextBlock { Text = "Your preferences are applied when you save changes.", Foreground = Brush("#64748B"), Margin = new Thickness(0,8,0,0) });
        tabs.Items.Add(new TabItem { Header = "General", Content = new ScrollViewer { Content = general, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        var folderPanel = new StackPanel { Margin = new Thickness(22) };
        folderPanel.Children.Add(Heading("Favorite folders", "Keep your save destinations close at hand."));
        folderPanel.Children.Add(new TextBlock { Text = "Favorite folders", FontSize = 18, Margin = new Thickness(0,0,0,10) });
        var folderList = new ListBox { ItemsSource = folders, Height = 300, Padding = new Thickness(8) };
        folderPanel.Children.Add(folderList);
        var defaultLabel = new TextBlock { Margin = new Thickness(0,10,0,10) };
        void UpdateDefaultLabel() => defaultLabel.Text = "Default folder: " + (folders.FirstOrDefault(f => f.IsDefault)?.Name ?? "None");
        UpdateDefaultLabel();
        folderPanel.Children.Add(defaultLabel);
        var folderButtons = new StackPanel { Orientation = Orientation.Horizontal };
        folderPanel.Children.Add(folderButtons);
        void FolderButton(string label, RoutedEventHandler action)
        {
            var button = new Button { Content = label, Padding = new Thickness(12,6,12,6), Margin = new Thickness(0,0,8,0) };
            button.Click += action; folderButtons.Children.Add(button);
        }
        FolderButton("Add folder", (_, _) => {
            using var dialog = new System.Windows.Forms.FolderBrowserDialog();
            if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
            if (folders.Any(f => string.Equals(f.Path, dialog.SelectedPath, StringComparison.OrdinalIgnoreCase))) return;
            var name = System.IO.Path.GetFileName(dialog.SelectedPath);
            var folder = new FavoriteFolder { Name = string.IsNullOrEmpty(name) ? dialog.SelectedPath : name,
                Path = dialog.SelectedPath, IsDefault = folders.Count == 0 };
            folders.Add(folder); folderList.SelectedItem = folder; UpdateDefaultLabel();
        });
        FolderButton("Remove selected", (_, _) => {
            if (folderList.SelectedItem is not FavoriteFolder folder) return;
            folders.Remove(folder);
            if (folder.IsDefault && folders.Count > 0) folders[0].IsDefault = true;
            UpdateDefaultLabel();
        });
        FolderButton("Set as default", (_, _) => {
            if (folderList.SelectedItem is not FavoriteFolder folder) return;
            foreach (var item in folders) item.IsDefault = ReferenceEquals(item, folder);
            UpdateDefaultLabel();
        });
        tabs.Items.Add(new TabItem { Header = "Folders", Content = new ScrollViewer { Content = folderPanel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
        var panel = new DockPanel { Margin = new Thickness(24) };
        var header = new StackPanel();
        DockPanel.SetDock(header, Dock.Top); panel.Children.Add(header);
        header.Children.Add(Heading("Clipboard & rules", "Control what you can drag from your clipboard."));
        var files = new CheckBox { Content = "Enable dragging copied files", IsChecked = settings.EnableFileDrag, Margin = new Thickness(0,0,0,12) };
        var text = new CheckBox { Content = "Enable dragging copied text", IsChecked = settings.EnableTextDrag, Margin = new Thickness(0,0,0,16) };
        header.Children.Add(files); header.Children.Add(text);
        header.Children.Add(new TextBlock { Text = "A file must match any enabled rule. Within a rule, both filters must match.\nEmpty filters match all. No enabled rules means no files. Matching ignores case.\nExtensions: .pdf, .zip   |   Filename regex (includes extension): ^report.*\\.pdf$", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,12) });
        var footer = new StackPanel(); DockPanel.SetDock(footer, Dock.Bottom); panel.Children.Add(footer);
        var error = new TextBlock { Foreground = System.Windows.Media.Brushes.Firebrick, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,8,0,8) };
        footer.Children.Add(error);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        footer.Children.Add(buttons);
        var grid = new DataGrid { RowHeight = 38, ColumnHeaderHeight = 40, GridLinesVisibility = DataGridGridLinesVisibility.Horizontal, HeadersVisibility = DataGridHeadersVisibility.Column, BorderBrush = Brush("#DCE4EF"), HorizontalGridLinesBrush = Brush("#E8EEF5"), AlternatingRowBackground = Brush("#F8FAFD"), ItemsSource = rules, AutoGenerateColumns = false, CanUserAddRows = false, CanUserDeleteRows = false, SelectionMode = DataGridSelectionMode.Single };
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
        var tester = new GroupBox { Header = "Live rule preview", Margin = new Thickness(0,12,0,4) };
        var testPanel = new StackPanel { Margin = new Thickness(10) };
        tester.Content = testPanel;
        footer.Children.Insert(0, tester);
        testPanel.Children.Add(new TextBlock { Text = "Enter a filename, including its extension. No existing file is required. Matching enabled rules are highlighted in green.", TextWrapping = TextWrapping.Wrap, Foreground = Brush("#64748B") });
        var filename = new TextBox { Margin = new Thickness(0,10,0,6), ToolTip = "For example: report-2026.pdf", Padding = new Thickness(10,8,10,8) };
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
            result.Foreground = allowed ? Brush("#166534") : Brush("#475569");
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
            try
            {
                if (startup.IsChecked == true) StartupService.Enable(); else StartupService.Disable();
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or System.IO.IOException)
            { MessageBox.Show(this, "Could not update Windows startup: " + ex.Message, "ShotDrop Settings"); return; }
            settings.StartWithWindows = startup.IsChecked == true;
            settings.HidePopupAfterDrag = hideAfterDrag.IsChecked == true;
            settings.PopupPosition = (PopupPosition)((ComboBoxItem)position.SelectedItem).Tag;
            settings.FavoriteFolders = folders.ToList();
            settings.FileDragRules = rules.ToList();
            settings.EnableFileDrag = files.IsChecked == true;
            settings.EnableTextDrag = text.IsChecked == true;
            SettingsService.Save(settings);
            DialogResult = true;
        });
        AddButton("Cancel", (_, _) => { DialogResult = false; });
        panel.Children.Add(grid);
        // Keep Save and Cancel visible for both settings tabs.
        footer.Children.Remove(buttons);
                var ruleActions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0,0,0,12) };
        for (var i = 0; i < 2; i++)
        {
            var action = (Button)buttons.Children[0];
            buttons.Children.RemoveAt(0); ruleActions.Children.Add(action);
        }
        header.Children.Add(ruleActions);
        var saveButton = (Button)buttons.Children[0];
        saveButton.Content = "Save changes";
        saveButton.Background = Brush("#2563EB"); saveButton.Foreground = System.Windows.Media.Brushes.White;
        saveButton.BorderBrush = Brush("#2563EB");
        var layout = new DockPanel();
        var title = Heading("Settings", "Make ShotDrop work your way.");
        title.Margin = new Thickness(28,24,28,20);
        DockPanel.SetDock(title, Dock.Top); layout.Children.Add(title);
        buttons.Margin = new Thickness(24,16,24,20);
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        DockPanel.SetDock(buttons, Dock.Bottom); layout.Children.Add(buttons);
        tabs.Items.Add(new TabItem { Header = "Clipboard & rules", Content = panel });
        layout.Children.Add(tabs); Content = layout;
    }
    private static System.Windows.Media.Brush Brush(string value) =>
        (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(value)!;

    private static StackPanel Heading(string title, string description)
    {
        var panel = new StackPanel { Margin = new Thickness(0,0,0,18) };
        panel.Children.Add(new TextBlock { Text = title, FontSize = 24, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = description, Foreground = Brush("#64748B"), Margin = new Thickness(0,6,0,0), TextWrapping = TextWrapping.Wrap });
        return panel;
    }

    private const string SettingsStyles = """
        <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
          <Style TargetType="Button">
            <Setter Property="Background" Value="White"/>
            <Setter Property="BorderBrush" Value="#CBD5E1"/>
            <Setter Property="Foreground" Value="#243B53"/>
            <Setter Property="MinHeight" Value="36"/>
            <Setter Property="Cursor" Value="Hand"/>
            <Setter Property="Template">
              <Setter.Value><ControlTemplate TargetType="Button">
                <Border x:Name="Surface" CornerRadius="6" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1" Padding="{TemplateBinding Padding}">
                  <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
                </Border>
                <ControlTemplate.Triggers>
                  <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Surface" Property="Opacity" Value="0.8"/></Trigger>
                  <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Surface" Property="BorderBrush" Value="#2563EB"/></Trigger>
                  <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Surface" Property="Opacity" Value="0.45"/></Trigger>
                </ControlTemplate.Triggers>
              </ControlTemplate></Setter.Value>
            </Setter>
          </Style>
          <Style TargetType="TabItem">
            <Setter Property="Padding" Value="20,12"/><Setter Property="FontWeight" Value="SemiBold"/>
          </Style>
          <Style TargetType="TextBox"><Setter Property="Padding" Value="6,4"/><Setter Property="BorderBrush" Value="#CBD5E1"/><Setter Property="VerticalContentAlignment" Value="Center"/></Style>
          <Style TargetType="GroupBox"><Setter Property="Padding" Value="12"/><Setter Property="BorderBrush" Value="#DCE4EF"/><Setter Property="Background" Value="White"/></Style>
          <Style TargetType="DataGridColumnHeader"><Setter Property="Background" Value="#EDF2F8"/><Setter Property="Foreground" Value="#475569"/><Setter Property="Padding" Value="10,8"/><Setter Property="FontWeight" Value="SemiBold"/></Style>
        </ResourceDictionary>
        """;

}
