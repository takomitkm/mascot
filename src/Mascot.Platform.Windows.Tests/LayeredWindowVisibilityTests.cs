using System.Runtime.InteropServices;
using Mascot.Platform.Windows.Display;
using Xunit;

namespace Mascot.Platform.Windows.Tests;

/// <summary>
/// Regression for the invisible-window bug: CreateWindowExW must pass WS_VISIBLE
/// (or call ShowWindow), otherwise the layered window exists but is never shown.
/// </summary>
public class LayeredWindowVisibilityTests
{
    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [Fact]
    public void NewLayeredWindowIsVisible()
    {
        using var window = new LayeredWindow(16, 16, 200, 200);
        Assert.True(IsWindowVisible(window.Handle), "Layered window must be visible after construction.");
    }

    /// <summary>
    /// Regression for the top-left flash: ToggleClickThrough refreshed the extended style
    /// with SetWindowPos(0, 0, ...) without SWP_NOMOVE, which teleported the window to the
    /// screen origin (the speech bubble appeared at (0,0) before following the pet).
    /// </summary>
    [Fact]
    public void ToggleClickThroughKeepsWindowLocation()
    {
        using var window = new LayeredWindow(16, 16, 200, 300);
        Assert.True(GetWindowRect(window.Handle, out RECT before));
        window.ToggleClickThrough();
        Assert.True(GetWindowRect(window.Handle, out RECT after));
        Assert.Equal(before.Left, after.Left);
        Assert.Equal(before.Top, after.Top);
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
