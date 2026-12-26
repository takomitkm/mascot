using System.Runtime.InteropServices;
using Mascot.Core;
using Mascot.Platform.Windows.Win32;

namespace Mascot.Platform.Windows.Display;

/// <summary>
/// Owns one reusable 32-bpp DIB and presents frames through UpdateLayeredWindow.
/// RGB values are premultiplied as required by AC_SRC_ALPHA.
/// </summary>
public sealed partial class LayeredWindow : IDisposable
{
    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private static readonly WndProcDelegate StaticWndProc = WndProc;
    private static readonly IntPtr WindowClassAtom = RegisterWindowClass();

    static LayeredWindow()
    {
        // Explicit static constructor prevents beforefieldinit: guarantees the window
        // class is registered before the first instance is constructed.
        _ = WindowClassAtom;
    }

    private readonly IntPtr _hdc;
    private readonly int _width;
    private readonly int _height;
    private readonly int _stride;
    private readonly IntPtr _hBitmap;
    private readonly IntPtr _bits;
    private readonly IntPtr _oldBitmap;
    private byte[]? _alphaCache;
    private bool _disposed;

    public LayeredWindow(int width, int height, int x, int y)
    {
        _width = width;
        _height = height;
        _stride = ((width * 4 + 3) / 4) * 4;

        IntPtr instance = NativeMethods.GetModuleHandleW(null);
        Handle = NativeMethods.CreateWindowExW(
            NativeMethods.WsExLayered | NativeMethods.WsExToolWindow |
            NativeMethods.WsExTopmost | NativeMethods.WsExNoActivate,
            "MascotLayeredWindow",
            "Mascot",
            NativeMethods.WsPopup | NativeMethods.WsVisible,
            x,
            y,
            width,
            height,
            IntPtr.Zero,
            IntPtr.Zero,
            instance,
            IntPtr.Zero);

        if (Handle == IntPtr.Zero)
        {
            throw new InvalidOperationException(
                $"CreateWindowExW failed. Win32Error={System.Runtime.InteropServices.Marshal.GetLastWin32Error()}");
        }

        Origin = new Point(x, y);

        _hdc = NativeMethods.CreateCompatibleDC(IntPtr.Zero);
        if (_hdc == IntPtr.Zero)
        {
            NativeMethods.DestroyWindow(Handle);
            throw new InvalidOperationException("CreateCompatibleDC failed.");
        }

        var info = new BitmapInfo
        {
            Header = new BitmapInfoHeader
            {
                BiSize = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
                BiWidth = width,
                BiHeight = -height, // top-down DIB
                BiPlanes = 1,
                BiBitCount = 32,
                BiCompression = 0,
            },
        };

        _hBitmap = NativeMethods.CreateDIBSection(_hdc, ref info, 0, out _bits, IntPtr.Zero, 0);
        if (_hBitmap == IntPtr.Zero)
        {
            NativeMethods.DeleteDC(_hdc);
            NativeMethods.DestroyWindow(Handle);
            throw new InvalidOperationException("CreateDIBSection failed.");
        }

        _oldBitmap = NativeMethods.SelectObject(_hdc, _hBitmap);
        NativeMethods.DragAcceptFiles(Handle, true);
    }

    public IntPtr Handle { get; }

    /// <summary>Window origin on the virtual screen, used to map screen coords into frame coords.</summary>
    public Point Origin { get; set; }

    public void SetLocation(int x, int y)
    {
        Origin = new Point(x, y);
        NativeMethods.SetWindowPos(
            Handle,
            IntPtr.Zero,
            x,
            y,
            0,
            0,
            NativeMethods.SwpNosize | NativeMethods.SwpNozorder | NativeMethods.SwpNoactivate | NativeMethods.SwpShowWindow);
    }

    public void ToggleClickThrough()
    {
        IntPtr exStyle = NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GwlExStyle);
        long style = exStyle.ToInt64();
        style ^= NativeMethods.WsExTransparent;
        NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GwlExStyle, new IntPtr(style));
        // SWP_NOMOVE is required: SetWindowPos applies its x/y arguments unless told
        // otherwise, and passing 0,0 without the flag teleports the window to the
        // top-left of the screen (this caused the speech bubble to flash at 0,0
        // before the next tick moved it back above the pet).
        NativeMethods.SetWindowPos(
            Handle,
            IntPtr.Zero,
            0,
            0,
            0,
            0,
            NativeMethods.SwpNosize | NativeMethods.SwpNomove | NativeMethods.SwpNozorder |
            NativeMethods.SwpNoactivate | NativeMethods.SwpFrameChanged);
    }

    public unsafe void Present(MascotFrame frame)
    {
        if (frame.Width != _width || frame.Height != _height)
        {
            throw new ArgumentException("Frame size does not match the layered window.", nameof(frame));
        }

        byte* dst = (byte*)_bits;
        byte[] rgb = frame.Rgb;
        byte[] alpha = frame.Alpha;
        int src = 0;
        for (int y = 0; y < _height; y++)
        {
            byte* row = dst + (y * _stride);
            for (int x = 0; x < _width; x++)
            {
                byte a = alpha[(y * _width) + x];
                row[x * 4] = (byte)(rgb[src + 2] * a / 255); // B, premultiplied
                row[x * 4 + 1] = (byte)(rgb[src + 1] * a / 255); // G
                row[x * 4 + 2] = (byte)(rgb[src] * a / 255); // R
                row[x * 4 + 3] = a;
                src += 3;
            }
        }

        _alphaCache = alpha;

        var blend = new BlendFunction
        {
            BlendOp = NativeMethods.AcSrcOver,
            BlendFlags = 0,
            SourceConstantAlpha = 255,
            AlphaFormat = NativeMethods.AcSrcAlpha,
        };

        Point srcPoint = new(0, 0);
        Size size = new(_width, _height);
        unsafe
        {
            if (!NativeMethods.UpdateLayeredWindow(
                    Handle, IntPtr.Zero, null, &size, _hdc, &srcPoint, 0, &blend, NativeMethods.UlwAlpha))
            {
                throw new InvalidOperationException("UpdateLayeredWindow failed.");
            }
        }
    }

    public bool IsOpaqueAt(int x, int y)
    {
        byte[]? alpha = _alphaCache;
        if (alpha is null || x < 0 || y < 0 || x >= _width || y >= _height)
        {
            return false;
        }

        return alpha[(y * _width) + x] != 0;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        NativeMethods.DragAcceptFiles(Handle, false);
        if (_oldBitmap != IntPtr.Zero)
        {
            NativeMethods.SelectObject(_hdc, _oldBitmap);
        }

        NativeMethods.DeleteObject(_hBitmap);
        NativeMethods.DeleteDC(_hdc);
        NativeMethods.DestroyWindow(Handle);
    }

    private static IntPtr RegisterWindowClass()
    {
        var wc = new WndClassW
        {
            LpfnWndProc = Marshal.GetFunctionPointerForDelegate(StaticWndProc),
            HInstance = NativeMethods.GetModuleHandleW(null),
            LpszClassName = "MascotLayeredWindow",
        };

        ushort atom = RegisterClassW(ref wc);
        if (atom == 0)
        {
            throw new InvalidOperationException("RegisterClassW failed.");
        }

        return new IntPtr(atom);
    }

    private static IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        return DefWindowProcW(hWnd, msg, wParam, lParam);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WndClassW
    {
        public uint Style;
        public IntPtr LpfnWndProc;
        public int CbClsExtra;
        public int CbWndExtra;
        public IntPtr HInstance;
        public IntPtr HIcon;
        public IntPtr HCursor;
        public IntPtr HbrBackground;
        public string? LpszMenuName;
        public string LpszClassName;
    }

    [DllImport("user32.dll", EntryPoint = "RegisterClassW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern ushort RegisterClassW(ref WndClassW lpWndClass);

    [DllImport("user32.dll", EntryPoint = "DefWindowProcW")]
    private static extern IntPtr DefWindowProcW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
}
