using Hardcodet.Wpf.TaskbarNotification;
using Microsoft.Win32;
using ShotDrop.Models;
using ShotDrop.Services;
using ShotDrop.Tray;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using static System.String;
//using System.Windows.Forms;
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
    private readonly AppSettings _settings;

    public MainWindow()
    {
        InitializeComponent();
        FoldersList.ItemsSource = _folders;
        HistoryList.ItemsSource = _screenshots;
        _popup.FavoriteFolders = _folders;
        _popup.Screenshots = _screenshots;
        _popup.BindData();

        _settings = SettingsService.Load();
        _popup.Settings = _settings;
        LoadFolders();

        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
    }

    private void SetDefaultFolder_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (FoldersList.SelectedItem
            is not FavoriteFolder selected)
        {
            return;
        }

        foreach (var folder in _folders)
        {
            folder.IsDefault = false;
        }

        selected.IsDefault = true;

        FoldersList.Items.Refresh();

        PersistFolders();

    }

    private void ShowMainWindow()
    {
        Show();

        WindowState = WindowState.Normal;

        Activate();

        BringIntoView();
    }

    private void InitializeTray()
    {
        var menu = new ContextMenu();

        var exitItem = new MenuItem
        {
            Header = "Exit"
        };

        var openItem = new MenuItem
        {
            Header = "Open"
        };

        openItem.Click += (_, _) =>
        {
            ShowMainWindow();
        };

        menu.Items.Add(openItem);
        var settingsItem = new MenuItem { Header = "Settings" };
        settingsItem.Click += Settings_Click;
        menu.Items.Add(settingsItem);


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


        _trayIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(GetMyBinDirectory());

        _trayIcon.TrayMouseDoubleClick += (_, _) =>
        {
            ShowMainWindow();
        };

        _trayIcon.TrayLeftMouseUp +=
            TrayIcon_TrayLeftMouseUp;
    }
    public static string GetMyBinDirectory()
    {
        return Assembly.GetExecutingAssembly().Location;
    }

    protected override void OnClosing(
    CancelEventArgs e)
    {
        e.Cancel = true;

        Hide();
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

    private void LoadFolders()
    {
        _folders.Clear();

        foreach (var folder in _settings.FavoriteFolders)
        {
            _folders.Add(folder);
        }

        if (_folders.Count == 0)
        {
            _folders.Add(new FavoriteFolder
            {
                IsDefault = true,
                Name = "Desktop",
                Path = Environment.GetFolderPath(
                    Environment.SpecialFolder.Desktop)
            });

            _folders.Add(new FavoriteFolder
            {
                Name = "Downloads",
                Path = Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.UserProfile),
                    "Downloads")
            });

            PersistFolders();
        }
    }

    private void PersistFolders()
    {
        _settings.FavoriteFolders =
            _folders.ToList();

        SettingsService.Save(_settings);

        _popup.RefreshFolders();
    }
    private void AddFolder_Click(
    object sender,
    RoutedEventArgs e)
    {
        using var dialog =
            new System.Windows.Forms.FolderBrowserDialog();

        if (dialog.ShowDialog() !=
            System.Windows.Forms.DialogResult.OK)
        {
            return;
        }

        var folder =
            new FavoriteFolder
            {
                Name = Path.GetFileName(
                    dialog.SelectedPath),

                Path = dialog.SelectedPath
            };

        if (IsNullOrEmpty(folder.Name))
        {
            folder.Name = $"({folder.Path})";
        }

        _folders.Add(folder);

        PersistFolders();
    }

    private void RemoveFolder_Click(
    object sender,
    RoutedEventArgs e)
    {
        if (FoldersList.SelectedItem
            is not FavoriteFolder folder)
        {
            return;
        }

        _folders.Remove(folder);

        PersistFolders();
    }

    private void StartupCheckBox_Checked(
    object sender,
    RoutedEventArgs e)
    {
        StartupService.Enable();
    }

    private void StartupCheckBox_Unchecked(
    object sender,
    RoutedEventArgs e)
    {
        StartupService.Disable();
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        StartupCheckBox.IsChecked = StartupService.IsEnabled();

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

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_settings) { Owner = this };
        dialog.ShowDialog();
        _popup.ClearClipboardContent();
    }

    private void ReadClipboardImage()
    {
        try { ReadClipboardContent(); }
        catch (System.Runtime.InteropServices.COMException) { }
    }

    private void ReadClipboardContent()
    {
        if (_settings.EnableFileDrag && Clipboard.ContainsFileDropList())
        {
            var files = Clipboard.GetFileDropList().Cast<string>().Where(path => FileDragFilter.Matches(path, _settings)).ToArray();
            if (files.Length > 0) { _popup.UpdateClipboardContent(files, null); ShowPopup(); }
            return;
        }
        if (!Clipboard.ContainsImage() && _settings.EnableTextDrag && Clipboard.ContainsText())
        {
            var text = Clipboard.GetText();
            if (text.Length > 0) { _popup.UpdateClipboardContent(null, text); ShowPopup(); }
            return;
        }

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

        _popup.ShowNextScreenshot();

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
        //System tray
        _popup.Left =
            SystemParameters.WorkArea.Width
            - _popup.Width
            - 20;
        _popup.Top = 20;
        /*_popup.Top =
            SystemParameters.WorkArea.Height
            - _popup.Height
            - 20;*/


        if (!_popup.IsVisible)
        {
            _popup.Show();
            _popup.Topmost = true;
            _popup.Activate();
            _popup.Focus();
        }

        _popup.RestartAutoHide();
    }
}