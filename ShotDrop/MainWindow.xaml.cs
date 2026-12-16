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
    private readonly ContextMenu _contextMenu;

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
        _popup.SizeChanged += (_, _) => PositionPopup();
        LoadFolders();

        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;

        _contextMenu = new ContextMenu();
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

        var exitItem = new MenuItem
        {
            Header = "Exit"
        };

        var openItem = new MenuItem
        {
            Header = "Open"
        };

        var enableTextDrag = new MenuItem
        {
            Header = "Enable draging copied text",
            IsCheckable = true,
            IsChecked = _settings.EnableTextDrag
        };

        enableTextDrag.Click += (_, _) =>
        {
            _settings.EnableTextDrag = !_settings.EnableTextDrag;
            enableTextDrag.IsChecked = _settings.EnableTextDrag;
            SettingsService.Save(_settings);
            SettingsChanged();
        };

        openItem.Click += (_, _) =>
        {
            ShowMainWindow();
        };

        var settingsItem = new MenuItem { Header = "Settings" };
        settingsItem.Click += Settings_Click;

        _contextMenu.Items.Add(openItem);
        _contextMenu.Items.Add(new Separator());
        _contextMenu.Items.Add(enableTextDrag);
        _contextMenu.Items.Add(new Separator());
        _contextMenu.Items.Add(settingsItem);

        exitItem.Click += (_, _) =>
        {
            Application.Current.Shutdown();
        };

        _contextMenu.Items.Add(exitItem);

        _trayIcon = new TaskbarIcon
        {
            ContextMenu = _contextMenu,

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

    private void LoadFolders(bool initializeDefaults = true)
    {
        _folders.Clear();

        foreach (var folder in _settings.FavoriteFolders)
        {
            _folders.Add(folder);
        }

        if (initializeDefaults && _folders.Count == 0)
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

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsWindow(_settings) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            SettingsChanged();
            foreach (var menu1 in _contextMenu.Items)
            {
                var menu = menu1 as MenuItem;
                if(menu?.Header != null && !IsNullOrEmpty(menu.Header.ToString()) && menu.Header.ToString().ToLower().Contains("draging copied text"))
                {
                    menu.IsChecked = _settings.EnableTextDrag;
                }
            }
        }
    }

    private void SettingsChanged()
    {
        LoadFolders(false);
        _popup.RefreshFolders();
        _popup.ClearClipboardContent();
        PositionPopup();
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


    private void PositionPopup()
    {
        var area = SystemParameters.WorkArea;
        var width = Math.Min(320, area.Width);
        _popup.MaxHeight = area.Height;
        _popup.Width = width;
        var height = Math.Min(_popup.ActualHeight, area.Height);
        var horizontal = _settings.PopupPosition switch
        {
            PopupPosition.TopLeft or PopupPosition.CenterLeft or PopupPosition.BottomLeft => 0,
            PopupPosition.TopCenter or PopupPosition.Center or PopupPosition.BottomCenter => 1,
            _ => 2
        };
        var vertical = _settings.PopupPosition switch
        {
            PopupPosition.CenterLeft or PopupPosition.Center or PopupPosition.CenterRight => 1,
            PopupPosition.BottomLeft or PopupPosition.BottomCenter or PopupPosition.BottomRight => 2,
            _ => 0
        };
        var x = horizontal == 0 ? area.Left + 20 : horizontal == 1 ? area.Left + (area.Width - width) / 2 : area.Right - width - 20;
        var y = vertical == 0 ? area.Top + 20 : vertical == 1 ? area.Top + (area.Height - height) / 2 : area.Bottom - height - 20;
        _popup.Left = Math.Clamp(x, area.Left, area.Right - width);
        _popup.Top = Math.Clamp(y, area.Top, area.Bottom - height);
    }

    private void ShowPopup()
    {
        PositionPopup();

        if (!_popup.IsVisible)
        {
            _popup.Show();
            _popup.Topmost = true;
            _popup.Activate();
            _popup.Focus();
        }

        _popup.UpdateLayout();
        PositionPopup();
        _popup.RestartAutoHide();
    }
}