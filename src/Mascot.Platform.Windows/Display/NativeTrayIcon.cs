using Mascot.Platform.Windows.Win32;

namespace Mascot.Platform.Windows.Display;

/// <summary>
/// Native taskbar notification icon registered via Shell_NotifyIconW.
/// Avoids WinForms NotifyIcon's dependency on visual styles / activation context.
/// </summary>
public sealed class NativeTrayIcon : IDisposable
{
    private const uint NimAdd = 0x00000000;
    private const uint NimDelete = 0x00000002;
    private const uint NifMessage = 0x00000001;
    private const uint NifIcon = 0x00000002;
    private const uint NifTip = 0x00000004;
    public const uint WmTrayCallback = 0x0800 + 1;

    private readonly IntPtr _windowHandle;
    private readonly IntPtr _icon;
    private bool _added;
    private bool _disposed;

    public NativeTrayIcon(IntPtr windowHandle, string tip)
    {
        _windowHandle = windowHandle;
        _icon = NativeMethods.LoadIconW(IntPtr.Zero, new IntPtr(32512));
        // Try progressively simpler registrations; some Windows configurations
        // reject NIF_MESSAGE on a WS_EX_TOOLWINDOW host with ERROR_ACCESS_DENIED.
        var attempts = new[]
        {
            NifMessage | NifIcon | NifTip,
            NifIcon | NifTip,
            NifTip,
        };
        foreach (uint flags in attempts)
        {
            var data = NativeTrayIconData.Create(_windowHandle, 1, flags, WmTrayCallback, _icon, tip);
            _added = NativeMethods.Shell_NotifyIconW(NimAdd, ref data);
            if (_added)
            {
                return;
            }
        }
    }

    public bool IsRegistered => _added;

    /// <summary>Raised on left-click or right-click of the tray icon.</summary>
    public event Action<string>? Activated;

    /// <summary>Handle WM_APP+1 messages from the shell; returns true when handled.</summary>
    public bool HandleMessage(uint msg, IntPtr lParam)
    {
        if (msg != WmTrayCallback)
        {
            return false;
        }

        int code = unchecked((int)(long)lParam);
        switch (code)
        {
            case 0x0204: // WM_RBUTTONUP
            case 0x0205: // WM_RBUTTONDOWN
            case 0x0201: // WM_LBUTTONDOWN
                Activated?.Invoke(code == 0x0201 ? "left" : "right");
                return true;
            default:
                return false;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_added)
        {
            var data = NativeTrayIconData.Create(_windowHandle, 1, 0, WmTrayCallback, IntPtr.Zero, string.Empty);
            NativeMethods.Shell_NotifyIconW(NimDelete, ref data);
            _added = false;
        }

    }
}
