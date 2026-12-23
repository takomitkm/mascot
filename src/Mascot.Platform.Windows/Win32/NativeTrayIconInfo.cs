using System.Runtime.InteropServices;

namespace Mascot.Platform.Windows.Win32;

/// <summary>ICONINFO for CreateIconIndirect.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct NativeTrayIconInfo
{
    public bool FIcon;
    public int XHotspot;
    public int YHotspot;
    public IntPtr HbmMask;
    public IntPtr HbmColor;
}
