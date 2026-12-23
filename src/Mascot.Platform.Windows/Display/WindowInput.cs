using System.Runtime.InteropServices;
using Mascot.Platform.Windows.Win32;

namespace Mascot.Platform.Windows.Display;

/// <summary>
/// Subclasses the layered window to implement drag, right-click menu, optional
/// click-through hotkey, per-pixel click-through, and file-drop notification.
/// </summary>
public sealed class WindowInput : IDisposable
{
    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private static readonly WndProcDelegate WndProcInstance = WndProc;
    private static readonly Dictionary<IntPtr, WindowInput> Owners = new();
    private static readonly object OwnersLock = new();
    private static IntPtr _originalWndProc;

    private readonly LayeredWindow _window;
    private readonly NativeTrayIcon? _trayIcon;
    private bool _hotkeyRegistered;
    private bool _dragging;
    private bool _moved;
    private Point _dragStart;
    private Point _windowStart;
    private bool _disposed;

    public WindowInput(LayeredWindow window, bool hotkeyEnabled = false, bool enableTrayIcon = true)
    {
        _window = window;
        lock (OwnersLock)
        {
            Owners[window.Handle] = this;
            _originalWndProc = NativeMethods.SetWindowLongPtr(
                window.Handle,
                NativeMethods.GwlWndProc,
                Marshal.GetFunctionPointerForDelegate(WndProcInstance));
        }

        if (enableTrayIcon)
        {
            _trayIcon = new NativeTrayIcon(window.Handle, "Mascot");
            _trayIcon.Activated += _ => ShowMenu();
        }

        SetHotkeyEnabled(hotkeyEnabled);
    }

    /// <summary>Raised when a pack folder is dropped onto the pet.</summary>
    public event Action<string>? PackDropped;

    /// <summary>Raised when the pet's right-click menu requests Settings.</summary>
    public event Action? SettingsRequested;

    /// <summary>Raised when the user requests exit.</summary>
    public event Action? ExitRequested;

    /// <summary>Raised when the pet is clicked without dragging.</summary>
    public event Action? Clicked;

    /// <summary>Raised on the second click of a double-click (within <see cref="DoubleClickMs"/>).</summary>
    public event Action? DoubleClicked;

    /// <summary>Raised once when a left-button drag first crosses the movement threshold.</summary>
    public event Action? DragStarted;

    private const int DoubleClickMs = 320;
    private long _lastClickAt;

    public bool IsTrayRegistered => _trayIcon?.IsRegistered == true;

    public void SetHotkeyEnabled(bool enabled)
    {
        if (_disposed)
        {
            return;
        }

        if (enabled && !_hotkeyRegistered)
        {
            _hotkeyRegistered = NativeMethods.RegisterHotKey(_window.Handle, 1, NativeMethods.ModAlt, NativeMethods.VkF9);
        }
        else if (!enabled && _hotkeyRegistered)
        {
            NativeMethods.UnregisterHotKey(_window.Handle, 1);
            _hotkeyRegistered = false;
        }
    }

    private static IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        WindowInput? owner;
        lock (OwnersLock)
        {
            Owners.TryGetValue(hWnd, out owner);
        }

        if (owner is not null && owner.HandleMessage(hWnd, msg, wParam, lParam, out IntPtr handled))
        {
            return handled;
        }

        return NativeMethods.CallWindowProc(_originalWndProc, hWnd, msg, wParam, lParam);
    }

    private bool HandleMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, out IntPtr handled)
    {
        handled = IntPtr.Zero;
        switch (msg)
        {
            case NativeMethods.WmNcHitTest:
                // lParam is screen coordinates; subtract the live window origin for frame pixels.
                Point origin = GetWindowOrigin();
                int screenX = LowWord(lParam);
                int screenY = HighWord(lParam);
                if (!_window.IsOpaqueAt(screenX - origin.X, screenY - origin.Y))
                {
                    handled = new IntPtr(NativeMethods.HtTransparent);
                    return true;
                }

                handled = new IntPtr(NativeMethods.HtClient);
                return true;

            case NativeMethods.WmLButtonDown:
                if (NativeMethods.GetCursorPos(out Point down))
                {
                    _dragging = true;
                    _moved = false;
                    _dragStart = down;
                    _windowStart = GetWindowOrigin();
                    NativeMethods.SetCapture(hWnd);
                }

                handled = IntPtr.Zero;
                return true;

            case NativeMethods.WmMouseMove:
                if (_dragging && NativeMethods.GetCursorPos(out Point current))
                {
                    int dx = current.X - _dragStart.X;
                    int dy = current.Y - _dragStart.Y;
                    if (!_moved && (Math.Abs(dx) > 3 || Math.Abs(dy) > 3))
                    {
                        _moved = true;
                        DragStarted?.Invoke();
                    }

                    if (_moved)
                    {
                        _window.SetLocation(_windowStart.X + dx, _windowStart.Y + dy);
                    }
                }

                return false;

            case NativeMethods.WmLButtonUp:
                if (_dragging)
                {
                    _dragging = false;
                    NativeMethods.ReleaseCapture();
                    if (!_moved)
                    {
                        long now = Environment.TickCount64;
                        if (now - _lastClickAt <= DoubleClickMs)
                        {
                            _lastClickAt = 0;
                            DoubleClicked?.Invoke();
                        }
                        else
                        {
                            _lastClickAt = now;
                            Clicked?.Invoke();
                        }
                    }
                }

                handled = IntPtr.Zero;
                return true;

            case NativeMethods.WmMove:
                _window.Origin = GetWindowOrigin();
                return false;

            case NativeMethods.WmRButtonUp:
                ShowMenu();
                handled = IntPtr.Zero;
                return true;

            case NativeMethods.WmHotKey:
                if (_hotkeyRegistered)
                {
                    _window.ToggleClickThrough();
                }

                handled = IntPtr.Zero;
                return true;

            case NativeMethods.WmDropFiles:
                HandleDrop(lParam);
                handled = IntPtr.Zero;
                return true;

            case NativeTrayIcon.WmTrayCallback:
                _trayIcon?.HandleMessage(msg, lParam);
                handled = IntPtr.Zero;
                return true;

            case NativeMethods.WmNcDestroy:
                if (_hotkeyRegistered)
                {
                    NativeMethods.UnregisterHotKey(hWnd, 1);
                    _hotkeyRegistered = false;
                }

                lock (OwnersLock)
                {
                    Owners.Remove(hWnd);
                }

                return false;

            default:
                return false;
        }
    }

    /// <summary>Pet right-click menu: only Settings and Exit.</summary>
    private void ShowMenu()
    {
        IntPtr menu = NativeMethods.CreatePopupMenu();
        if (menu == IntPtr.Zero)
        {
            return;
        }

        NativeMethods.AppendMenuW(menu, 0, new IntPtr(1), "Settings…");
        NativeMethods.AppendMenuW(menu, 0, new IntPtr(2), "Exit");

        if (!NativeMethods.GetCursorPos(out Point cursor))
        {
            NativeMethods.DestroyMenu(menu);
            return;
        }

        NativeMethods.SetForegroundWindow(_window.Handle);
        switch (NativeMethods.TrackPopupMenuEx(
                    menu,
                    NativeMethods.TpmRightButton | NativeMethods.TpmReturnCmd,
                    cursor.X,
                    cursor.Y,
                    _window.Handle,
                    IntPtr.Zero).ToInt64())
        {
            case 1:
                SettingsRequested?.Invoke();
                break;
            case 2:
                ExitRequested?.Invoke();
                break;
        }

        NativeMethods.DestroyMenu(menu);
    }

    private void HandleDrop(IntPtr hDrop)
    {
        char[] buffer = new char[260];
        uint count = NativeMethods.DragQueryFileW(hDrop, 0, buffer, (uint)buffer.Length);
        if (count > 0)
        {
            string path = new(buffer, 0, (int)count);
            if (Directory.Exists(path) && File.Exists(Path.Combine(path, "manifest.json")))
            {
                PackDropped?.Invoke(path);
            }
        }

        NativeMethods.DragFinish(hDrop);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _trayIcon?.Dispose();
        if (_hotkeyRegistered)
        {
            NativeMethods.UnregisterHotKey(_window.Handle, 1);
            _hotkeyRegistered = false;
        }

        lock (OwnersLock)
        {
            Owners.Remove(_window.Handle);
        }
    }

    private Point GetWindowOrigin()
    {
        if (NativeMethods.GetWindowRect(_window.Handle, out Rectangle rect))
        {
            return new Point(rect.Left, rect.Top);
        }

        return _window.Origin;
    }

    private static int LowWord(IntPtr value) => unchecked((short)(long)value);

    private static int HighWord(IntPtr value) => unchecked((short)((long)value >> 16));
}
