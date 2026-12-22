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
}
