using System.Runtime.InteropServices;

namespace Mascot.Platform.Windows.Win32;

/// <summary>NOTIFYICONDATAW (Vista+ / 976 bytes) with explicit fixed-size fields.</summary>
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
public struct NativeTrayIconData
{
    public uint CbSize;
    public IntPtr HWnd;
    public uint UId;
    public uint UFlags;
    public uint UCallbackMessage;
    public IntPtr HIcon;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 128)]
    public char[] SzTip;
    public uint DwState;
    public uint DwStateMask;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 256)]
    public char[] SzInfo;
    public uint UTimeoutOrVersion;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
    public char[] SzInfoTitle;
    public uint DwInfoFlags;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
    public byte[] GuidItem;
    public IntPtr HBalloonIcon;

    public static NativeTrayIconData Create(IntPtr hwnd, uint id, uint flags, uint callback, IntPtr icon, string tip)
    {
        var data = new NativeTrayIconData
        {
            CbSize = (uint)Marshal.SizeOf<NativeTrayIconData>(),
            HWnd = hwnd,
            UId = id,
            UFlags = flags,
            UCallbackMessage = callback,
            HIcon = icon,
            SzTip = new char[128],
            SzInfo = new char[256],
            SzInfoTitle = new char[64],
            GuidItem = new byte[16],
        };
        tip.CopyTo(0, data.SzTip, 0, Math.Min(tip.Length, 127));
        return data;
    }
}
