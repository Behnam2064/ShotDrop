using ShotDrop.Models;
using ShotDrop.Models;
using System.IO;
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

        //Deactivated += (_, _) => Hide();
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

    private void PreviewImage_MouseMove(
        object sender,
        MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
            return;

        if (CurrentImage == null)
            return;

        var file =
            Path.Combine(
                Path.GetTempPath(),
                $"ShotDrop_{Guid.NewGuid():N}.png");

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

        DragDrop.DoDragDrop(
            this,
            data,
            DragDropEffects.Copy);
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

        var fileName =
            $"ShotDrop_{DateTime.Now:yyyyMMdd_HHmmss}.png";

        var filePath =
            Path.Combine(
                folder.Path,
                fileName);

        var encoder = new PngBitmapEncoder();

        encoder.Frames.Add(
            BitmapFrame.Create(_currentImage));

        using var stream =
            File.Create(filePath);

        encoder.Save(stream);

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
            $"ShotDrop_{DateTime.Now:yyyyMMdd_HHmmss}.png";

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
    }
}