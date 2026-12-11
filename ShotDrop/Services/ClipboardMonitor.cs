using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace ShotDrop.Services;

public sealed class ClipboardMonitor : IDisposable
{
    private const int WM_CLIPBOARDUPDATE = 0x031D;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AddClipboardFormatListener(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);

    private readonly HwndSource _source;

    public event EventHandler? ClipboardChanged;

    public ClipboardMonitor(Window window)
    {
        var helper = new WindowInteropHelper(window);

        _source = HwndSource.FromHwnd(helper.Handle)
                  ?? throw new InvalidOperationException();

        _source.AddHook(WndProc);

        AddClipboardFormatListener(helper.Handle);
    }

    private IntPtr WndProc(
        IntPtr hwnd,
        int msg,
        IntPtr wParam,
        IntPtr lParam,
        ref bool handled)
    {
        if (msg == WM_CLIPBOARDUPDATE)
        {
            ClipboardChanged?.Invoke(this, EventArgs.Empty);
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        RemoveClipboardFormatListener(_source.Handle);
        _source.RemoveHook(WndProc);
    }
}