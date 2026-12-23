using Mascot.App;
using Mascot.Core;
using Xunit;

namespace Mascot.App.Tests;

/// <summary>
/// SettingsForm requirements: large dialog, numeric FPS inputs (no sliders),
/// vertical-only overflow, and a Restore Defaults button.
/// </summary>
public class SettingsFormTests
{
    [Fact]
    public void RestoreDefaultsResetsHotkeyClickThroughAndFps()
    {
        var config = new AppConfig
        {
            HotkeyEnabled = true,
            ClickThrough = true,
            FrameRates = { ["IDLE"] = 30, ["WALK"] = 45 },
        };
        var anims = new[]
        {
            new MascotAnimation(AnimationKind.Idle, 8, Array.Empty<MascotFrame>()),
            new MascotAnimation(AnimationKind.Walk, 10, Array.Empty<MascotFrame>()),
        };

        using var form = new SettingsForm(config, Array.Empty<string>(), null, anims);
        Assert.True(form.ContainsRestoreDefaultsButton());
        Assert.False(form.ContainsTrackBar());
        Assert.True(form.VerticalScrollOnly());

        form.RestoreDefaults();
        Assert.False(form.HotkeyEnabled);
        Assert.False(form.ClickThroughEnabled);
        Assert.Equal(8, form.GetFrameRate(AnimationKind.Idle));
        Assert.Equal(10, form.GetFrameRate(AnimationKind.Walk));
    }
}
