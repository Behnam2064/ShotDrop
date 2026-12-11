using Microsoft.Win32;
using ShotDrop.Services;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ShotDrop;

public partial class MainWindow : Window
{
    private ClipboardMonitor? _clipboardMonitor;
    private BitmapSource? _currentImage;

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
}