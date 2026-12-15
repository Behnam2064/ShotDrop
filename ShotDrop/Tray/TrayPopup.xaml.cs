using ShotDrop.Models;
using ShotDrop.Services;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace ShotDrop.Tray;

public partial class TrayPopup : Window
{
    private bool _isDragging;
    private string[]? _clipboardFiles;
    private string? _clipboardText;

    public void ClearClipboardContent()
    {
        _clipboardFiles = null;
        _clipboardText = null;
        ClipboardPreview.Visibility = Visibility.Collapsed;
        PreviewImage.Visibility = _currentImage == null ? Visibility.Collapsed : Visibility.Visible;
        EmptyPreview.Visibility = _currentImage == null ? Visibility.Visible : Visibility.Collapsed;
        FoldersSection.Visibility = Visibility.Visible;
    }

    public void UpdateClipboardContent(string[]? files, string? text)
    {
        _clipboardFiles = files;
        _clipboardText = text;
        _currentImage = null;
        CurrentImage = null;
        PreviewImage.Source = null;
        PreviewImage.Visibility = Visibility.Collapsed;
        EmptyPreview.Visibility = Visibility.Collapsed;
        FoldersSection.Visibility = Visibility.Collapsed;
        ClipboardPreview.Text = files != null
            ? "Drag files\n" + string.Join("\n", files.Select(Path.GetFileName))
            : "Drag as text\n" + (text?.Length > 600 ? text[..600] + "…" : text);
        ClipboardPreview.Visibility = Visibility.Visible;
    }

    private void ClipboardPreview_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) return;
        var data = new DataObject();
        if (_clipboardFiles != null && Settings?.EnableFileDrag == true)
        {
            var files = _clipboardFiles.Where(path => Settings != null && FileDragFilter.Matches(path, Settings)).ToArray();
            if (files.Length == 0) return;
            data.SetData(DataFormats.FileDrop, files);
        }
        else if (_clipboardText != null && Settings?.EnableTextDrag == true)
        {
            // Editors accept text; Explorer and desktop accept the UTF-8 file fallback.
            data.SetData(DataFormats.UnicodeText, _clipboardText, true);
            data.SetData(DataFormats.Text, _clipboardText, true);
            data.SetData(DataFormats.StringFormat, _clipboardText, true);
            var directory = Path.Combine(Path.GetTempPath(), "ShotDrop", "TextDrags", Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(directory);
                var path = Path.Combine(directory, CreateTextFileName(_clipboardText));
                File.WriteAllText(path, _clipboardText, new System.Text.UTF8Encoding(true));
                data.SetData(DataFormats.FileDrop, new[] { path });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Text dragging remains available if a temporary file cannot be created.
                Debug.WriteLine(ex);
            }
        }
        else return;
        RunDrag(ClipboardPreview, data);
    }

    private static string CreateTextFileName(string text)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(text.Select(c => invalid.Contains(c) || char.IsControl(c) ? ' ' : c).ToArray());
        var words = cleaned.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Take(6);
        var name = string.Join(" ", words);
        if (name.Length > 80)
        {
            name = name[..80];
            if (char.IsHighSurrogate(name[^1])) name = name[..^1];
        }
        name = name.Trim().TrimEnd('.', ' ');
        if (string.IsNullOrWhiteSpace(name)) name = "Text";
        var stem = name.Split('.')[0].TrimEnd();
        var reserved = new[] { "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$" };
        if (reserved.Contains(stem, StringComparer.OrdinalIgnoreCase)
            || System.Text.RegularExpressions.Regex.IsMatch(stem, @"^(COM|LPT)[1-9¹²³]$", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            name = "_" + name;
        return name + ".txt";
    }

    public BitmapSource? CurrentImage { get; set; }

    private readonly DispatcherTimer _hideTimer;

    private BitmapSource? _currentImage;

    public IEnumerable<FavoriteFolder>? FavoriteFolders
    {
        get => FoldersList.ItemsSource as IEnumerable<FavoriteFolder>;

        set => FoldersList.ItemsSource = value;
    }

    public AppSettings? Settings { get; set; }

    private readonly DispatcherTimer _toastTimer =
    new();

    public ObservableCollection<ScreenshotItem>
    Screenshots
    { get; set; }
        = [];

    public TrayPopup()
    {
        
        InitializeComponent();
        PreviewImage.Visibility = Visibility.Collapsed;

        _hideTimer = new DispatcherTimer();

        _hideTimer.Interval =
            TimeSpan.FromSeconds(10);

        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();

            if (IsMouseOver || _isDragging || Mouse.LeftButton == MouseButtonState.Pressed)
            {
                RestartAutoHide();
                return;
            }
            Hide();
        };
        MouseEnter += (_, _) => _hideTimer.Stop();
        MouseLeave += (_, _) => RestartAutoHide();
        PreviewMouseDown += (_, _) => RestartAutoHide();
        PreviewMouseWheel += (_, _) => RestartAutoHide();
        PreviewKeyDown += (_, _) => RestartAutoHide();
        IsVisibleChanged += (_, _) => { if (IsVisible) RestartAutoHide(); else _hideTimer.Stop(); };

        PreviewKeyDown += TrayPopup_PreviewKeyDown;

        //Deactivated += (_, _) => Hide();

        _toastTimer.Interval =
    TimeSpan.FromSeconds(2);

        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();

            ToastText.Visibility =
                Visibility.Collapsed;
        };


    }

    private void ShowToast(string message)
    {
        ToastText.Text =
            message;

        ToastText.Visibility =
            Visibility.Visible;

        _toastTimer.Stop();
        _toastTimer.Start();
    }

    public void RefreshFolders()
    {
        FoldersList.Items.Refresh();
    }

    private void TrayPopup_PreviewKeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (Keyboard.Modifiers ==
            ModifierKeys.Control &&
            e.Key == Key.S)
        {
            SaveToDefaultFolder();

            e.Handled = true;
        }

        if (e.Key == Key.Escape)
        {
            Hide();
        }
    }

    public void RestartAutoHide()
    {
        _hideTimer.Stop();
        if (IsVisible && !IsMouseOver && !_isDragging) _hideTimer.Start();
    }

    private DragDropEffects RunDrag(DependencyObject source, DataObject data)
    {
        if (_isDragging) return DragDropEffects.None;
        _isDragging = true;
        _hideTimer.Stop();
        var effect = DragDropEffects.None;
        try
        {
            effect = DragDrop.DoDragDrop(source, data, DragDropEffects.Copy);
            return effect;
        }
        finally
        {
            _isDragging = false;
            if (effect != DragDropEffects.None && (Settings?.HidePopupAfterDrag ?? true)) Hide();
            else RestartAutoHide();
        }
    }



    public void UpdateImage(BitmapSource image)
    {
        _currentImage = image;
        CurrentImage = image;
        ClearClipboardContent();

        PreviewImage.Source = image;
    }

    private string GetNewName()
    {
        var fileName =
            $"ShotDrop_{DateTime.Now:yyyyMMdd_HHmmss}.png";
        return fileName;
    }

    private void PreviewImage_MouseMove(object sender,MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
            return;

        if (CurrentImage == null)
            return;

        var file =
            Path.Combine(
                Path.GetTempPath(),
                GetNewName());
         
         var encoder = new PngBitmapEncoder();

         encoder.Frames.Add(
             BitmapFrame.Create(CurrentImage));

        using (var stream = File.Create(file))
         {
             encoder.Save(stream);
        }

        var data = new DataObject(
            DataFormats.FileDrop,
            new[] { file });

        var effect = RunDrag(this, data);

        if (effect != DragDropEffects.None)
        {
            RemoveCurrentScreenshot();
        }
    }

    private void FoldersList_DragOver(
        object sender,
        DragEventArgs e)
    {
        e.Effects = DragDropEffects.Copy;

        e.Handled = true;
    }

    private void FoldersList_Drop(
    object sender,
    DragEventArgs e)
    {
        if (_currentImage == null)
            return;

        if (FoldersList.SelectedItem
            is not FavoriteFolder folder)
        {
            return;
        }

        SaveToFolder(folder);

        Hide();
    }

    private void Folder_DragEnter(
    object sender,
    DragEventArgs e)
    {
        if (sender is Border border)
        {
            border.BorderBrush =
                System.Windows.Media.Brushes.DodgerBlue;

            border.BorderThickness =
                new Thickness(2);
        }
    }

    private void Folder_DragLeave(
    object sender,
    DragEventArgs e)
    {
        if (sender is Border border)
        {
            border.BorderBrush =
                System.Windows.Media.Brushes.LightGray;

            border.BorderThickness =
                new Thickness(1);
        }
    }

    private void Folder_Drop(
    object sender,
    DragEventArgs e)
    {
        if (_currentImage == null)
            return;

        if (sender is not Border border)
            return;

        if (border.DataContext
            is not FavoriteFolder folder)
        {
            return;
        }

        SaveToFolder(folder);

        Hide();
    }

    private void Folder_MouseLeftButtonDown(
        object sender,
        MouseButtonEventArgs e)
    {
        if (e.ClickCount != 2)
            return;

        if (_currentImage == null)
            return;

        if (sender is not Border border)
            return;

        if (border.DataContext
            is not FavoriteFolder folder)
        {
            return;
        }

        SaveToFolder(folder);

        Hide();
    }

    private void SaveToFolder(
    FavoriteFolder folder)
    {
        if (_currentImage == null)
            return;

        var fileName =
            GetNewName();

        var filePath =
            Path.Combine(
                folder.Path,
                fileName);

        var encoder =
            new PngBitmapEncoder();

        encoder.Frames.Add(
            BitmapFrame.Create(_currentImage));

        using var stream =
            File.Create(filePath);

        encoder.Save(stream);

        RecentFilesService.AddFile(
            Settings,
            new RecentFile
            {
                FileName = fileName,
                FullPath = filePath,
                CreatedAt = DateTime.Now
            });



        RemoveCurrentScreenshot();

        ShowToast($"Saved to {folder.Name}");


    }

    private FavoriteFolder? GetDefaultFolder()
    {
        return FavoriteFolders?
            .FirstOrDefault(x => x.IsDefault);
    }

    private void SaveToDefaultFolder()
    {
        var folder = GetDefaultFolder();

        if (folder == null)
            return;

        SaveToFolder(folder);

        Hide();
    }

    private void Folder_MouseLeftButtonUp(
        object sender,
        MouseButtonEventArgs e)
    {
        if (_currentImage == null)
            return;

        if (sender is not Border border)
            return;

        if (border.DataContext
            is not FavoriteFolder folder)
        {
            return;
        }

        SaveToFolder(folder);

        ShowToast(
            $"Saved to {folder.Name}");
    }

    public void BindData()
    {
        QueueList.ItemsSource =
            Screenshots;
    }

    private void QueueList_SelectionChanged(
    object sender,
    SelectionChangedEventArgs e)
    {
        if (QueueList.SelectedItem
            is not ScreenshotItem item)
        {
            return;
        }

        CurrentImage = item.Image;
        _currentImage = item.Image;
        ClearClipboardContent();

        PreviewImage.Source =
            item.Image;
    }

    private void RemoveCurrentScreenshot()
    {
        if (_currentImage == null)
            return;

        var item =
            Screenshots.FirstOrDefault(
                x => ReferenceEquals(
                    x.Image,
                    _currentImage));

        if (item == null)
            return;

        Screenshots.Remove(item);

        ShowNextScreenshot();
    }

    public void ShowNextScreenshot()
    {
        if (Screenshots.Count == 0)
        {
            _currentImage = null;
            CurrentImage = null;
            PreviewImage.Source = null;
            ClearClipboardContent();

            return;
        }

        var next = Screenshots[0];
        CurrentImage = next.Image;

        _currentImage = next.Image;
        ClearClipboardContent();

        PreviewImage.Source =
            next.Image;

        QueueList.SelectedItem =
            next;
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
    }
}
