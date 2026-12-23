using Mascot.Core;
using Mascot.Platform.Windows.Display;
using Xunit;

namespace Mascot.Platform.Windows.Tests;

public class SpeechBubbleTests
{
    [Fact]
    public void RenderFrameProducesOpaqueBubblePixels()
    {
        MascotFrame frame = SpeechBubble.RenderFrame("你好，世界", out int width, out int height);

        Assert.True(width > 20);
        Assert.True(height > 20);
        Assert.Equal(width, frame.Width);
        Assert.Equal(height, frame.Height);
        Assert.Contains(frame.Alpha, a => a > 0);
        // Bubble body should be mostly opaque white.
        Assert.Contains(frame.Alpha, a => a == 255);
    }

    [Fact]
    public void ShowAndHideTogglesVisibility()
    {
        using var bubble = new SpeechBubble();
        bubble.Show("早上好", 200, 300, 96, 96);
        Assert.True(bubble.IsVisible);
        bubble.Hide();
        Assert.False(bubble.IsVisible);
    }
}
