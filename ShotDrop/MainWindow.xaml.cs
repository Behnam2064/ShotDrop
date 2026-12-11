using Microsoft.Win32;
using ShotDrop.Services;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Input;

namespace ShotDrop;

public partial class MainWindow : Window
{
    private ClipboardMonitor? _clipboardMonitor;
    private BitmapSource? _currentImage;

    private string? _tempImageFile;

    public MainWindow()
    {
        InitializeComponent();

        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        _clipboardMonitor = new ClipboardMonitor(this);
        _clipboardMonitor.ClipboardChanged += ClipboardMonitor_ClipboardChanged;

        ReadClipboardImage();
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _clipboardMonitor?.Dispose();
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

        PreviewImage.Source = image;

        StatusText.Text =
            $"Screenshot detected {DateTime.Now:HH:mm:ss}";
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
}