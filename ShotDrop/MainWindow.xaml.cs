using Microsoft.Win32;
using ShotDrop.Models;
using ShotDrop.Services;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Hardcodet.Wpf.TaskbarNotification;
using ShotDrop.Tray;
using System.Drawing;

namespace ShotDrop;

public partial class MainWindow : Window
{
    private ClipboardMonitor? _clipboardMonitor;
    private BitmapSource? _currentImage;

    private readonly ObservableCollection<ScreenshotItem>
    _screenshots = [];

    private readonly ObservableCollection<FavoriteFolder>
    _folders = [];

    private string? _tempImageFile;

    private TaskbarIcon? _trayIcon;

    private readonly TrayPopup _popup =
        new();

    public MainWindow()
    {
        InitializeComponent();

        FoldersList.ItemsSource = _folders;
        HistoryList.ItemsSource = _screenshots;

        LoadDefaultFolders();

        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
    }

    private void InitializeTray()
    {
        var menu = new ContextMenu();

        var exitItem = new MenuItem
        {
            Header = "Exit"
        };

        exitItem.Click += (_, _) =>
        {
            Application.Current.Shutdown();
        };

        menu.Items.Add(exitItem);

        _trayIcon = new TaskbarIcon
        {
            ContextMenu = menu,

            Icon =
                SystemIcons.Application,

            ToolTipText =
                "ShotDrop"
        };

        _trayIcon.TrayLeftMouseUp +=
            TrayIcon_TrayLeftMouseUp;
    }

    private void TrayIcon_TrayLeftMouseUp(
    object sender,
    RoutedEventArgs e)
    {
        if (_popup.IsVisible)
        {
            _popup.Hide();
            return;
        }

        ShowPopup();
    }

    private void LoadDefaultFolders()
    {
        _folders.Add(new FavoriteFolder
        {
            Name = "Desktop",
            Path = Environment.GetFolderPath(
                Environment.SpecialFolder.Desktop)
        });

        _folders.Add(new FavoriteFolder
        {
            Name = "Documents",
            Path = Environment.GetFolderPath(
                Environment.SpecialFolder.MyDocuments)
        });

        _folders.Add(new FavoriteFolder
        {
            Name = "Downloads",
            Path = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.UserProfile),
                "Downloads")
        });
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        TempFileService.Cleanup();

        _clipboardMonitor = new ClipboardMonitor(this);
        _clipboardMonitor.ClipboardChanged += ClipboardMonitor_ClipboardChanged;


        InitializeTray();

        Hide();

        ReadClipboardImage();
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _clipboardMonitor?.Dispose();

        _trayIcon?.Dispose();
    }

    private void ClipboardMonitor_ClipboardChanged(
        object? sender,
        EventArgs e)
    {
        Dispatcher.Invoke(ReadClipboardImage);
    }

    private void ReadClipboardImage()
    {
        if (!Clipboard.ContainsImage())
            return;

        var image = Clipboard.GetImage();
        
        if (image == null)
            return;

        _currentImage = image;

        AppDataService.SaveLatest(image);

        PreviewImage.Source = image;

        // popup
        _popup.UpdateImage(image);

        if (!_popup.IsVisible)
        {
            ShowPopup();
        }
        // popup


        _screenshots.Insert(0,
            new ScreenshotItem
            {
                Image = image
            });

        while (_screenshots.Count > 10)
        {
            _screenshots.RemoveAt(
                _screenshots.Count - 1);
        }

        HistoryList.SelectedIndex = 0;
    }

    private void SaveButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_currentImage == null)
            return;

        var dialog = new SaveFileDialog
        {
            Filter = "PNG Image (*.png)|*.png",
            FileName = $"ShotDrop_{DateTime.Now:yyyyMMdd_HHmmss}.png"
        };

        if (dialog.ShowDialog() != true)
            return;

        var encoder = new PngBitmapEncoder();

        encoder.Frames.Add(
            BitmapFrame.Create(_currentImage));

        using var stream =
            File.Create(dialog.FileName);

        encoder.Save(stream);
    }

    private void HistoryList_SelectionChanged(
    object sender,
    SelectionChangedEventArgs e)
    {
        if (HistoryList.SelectedItem is not ScreenshotItem item)
            return;

        _currentImage = item.Image;

        PreviewImage.Source = item.Image;
    }

    private void PreviewImage_MouseMove(
    object sender,
    MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
            return;

        if (_currentImage == null)
            return;

        _tempImageFile = CreateTempImageFile();

        var data = new DataObject(
            DataFormats.FileDrop,
            new[] { _tempImageFile });

        DragDrop.DoDragDrop(
            PreviewImage,
            data,
            DragDropEffects.Copy);

        _popup.Hide();
    }

    private string CreateTempImageFile()
    {
        if (_currentImage == null)
            throw new InvalidOperationException();

        var fileName =
            $"ShotDrop_{DateTime.Now:yyyyMMdd_HHmmss}.png";

        var filePath =
            Path.Combine(
                Path.GetTempPath(),
                fileName);

        var encoder = new PngBitmapEncoder();

        encoder.Frames.Add(
            BitmapFrame.Create(_currentImage));

        using var stream =
            File.Create(filePath);

        encoder.Save(stream);

        return filePath;
    }

    private void SaveToFolder_Click(
        object sender,
        RoutedEventArgs e)
    {
        if (_currentImage == null)
            return;

        if (FoldersList.SelectedItem is not FavoriteFolder folder)
            return;

        var fileName =
            $"ShotDrop_{DateTime.Now:yyyyMMdd_HHmmss}.png";

        var filePath =
            Path.Combine(folder.Path, fileName);

        var encoder = new PngBitmapEncoder();

        encoder.Frames.Add(
            BitmapFrame.Create(_currentImage));

        using var stream = File.Create(filePath);

        encoder.Save(stream);

        StatusText.Text = fileName;
    }


    private void ShowPopup()
    {
        _popup.Left =
            SystemParameters.WorkArea.Width
            - _popup.Width
            - 20;

        _popup.Top =
            SystemParameters.WorkArea.Height
            - _popup.Height
            - 20;

        if (!_popup.IsVisible)
        {
            _popup.Show();
            _popup.Topmost = true;
            _popup.Activate();
        }

        _popup.RestartAutoHide();
    }
}