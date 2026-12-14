using ShotDrop.Models;
using ShotDrop.Models;
using ShotDrop.Services;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Runtime;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace ShotDrop.Tray;

public partial class TrayPopup : Window
{
    public BitmapSource? CurrentImage { get; set; }

    private readonly DispatcherTimer _hideTimer;

    private BitmapSource? _currentImage;

    public IEnumerable<FavoriteFolder>? FavoriteFolders
    {
        get => FoldersList.ItemsSource as IEnumerable<FavoriteFolder>;

        set => FoldersList.ItemsSource = value;
    }

    public IEnumerable<RecentFile>? RecentFiles
    {
        get => RecentFilesList.ItemsSource
            as IEnumerable<RecentFile>;

        set => RecentFilesList.ItemsSource = value;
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

        _hideTimer = new DispatcherTimer();

        _hideTimer.Interval =
            TimeSpan.FromSeconds(10);

        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();

            Hide();
        };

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

    private void RefreshRecentFiles()
    {
        var settings =
            SettingsService.Load();

        RecentFilesList.ItemsSource = null;

        RecentFilesList.ItemsSource =
            settings.RecentFiles;
    }

    public void RestartAutoHide()
    {
        _hideTimer.Stop();
        _hideTimer.Start();
    }



    public void UpdateImage(BitmapSource image)
    {
        _currentImage = image;

        CurrentImage = image;

        PreviewImage.Source = image;
    }

    private void RecentFilesList_MouseDoubleClick(
    object sender,
    MouseButtonEventArgs e)
    {
        if (RecentFilesList.SelectedItem
            is not RecentFile file)
        {
            return;
        }

        if (!File.Exists(file.FullPath))
        {

            return;
        }

        Process.Start(
            new ProcessStartInfo
            {
                FileName = file.FullPath,
                UseShellExecute = true
            });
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

        var effect = DragDrop.DoDragDrop(
            this,
            data,
            DragDropEffects.Copy);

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

        RefreshRecentFiles();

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

        _currentImage =
            item.Image;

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

            PreviewImage.Source = null;

            return;
        }

        var next = Screenshots[0];

        _currentImage =
            next.Image;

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