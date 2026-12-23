using Mascot.App;
using Xunit;

namespace Mascot.App.Tests;

/// <summary>Settings dialog + config round-trip for per-event text and voice overrides.</summary>
public class EventSettingsTests
{
    [Fact]
    public void EventOverridesRoundTripAndRestoreDefaultsClearsThem()
    {
        var config = new AppConfig
        {
            ClickText = "click me",
            ClickVoice = @"D:\voices\click.wav",
            DragText = "don't drag me",
            DragVoice = @"D:\voices\drag.mp3",
        };
        using var form = new SettingsForm(config, Array.Empty<string>(), null, null);

        Assert.Equal("click me", form.ClickTextValue);
        Assert.Equal(@"D:\voices\click.wav", form.ClickVoiceValue);
        Assert.Equal("don't drag me", form.DragTextValue);
        Assert.Equal(@"D:\voices\drag.mp3", form.DragVoiceValue);

        form.RestoreDefaults();
        Assert.Equal(string.Empty, form.ClickTextValue);
        Assert.Equal(string.Empty, form.ClickVoiceValue);
        Assert.Equal(string.Empty, form.DragTextValue);
        Assert.Equal(string.Empty, form.DragVoiceValue);
    }

    [Fact]
    public void EventOverridesPersistInConfigJson()
    {
        string path = Path.Combine(Path.GetTempPath(), "mascot-event-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var config = new AppConfig
            {
                ClickText = "你好",
                ClickVoice = @"D:\pets\click.wav",
                DragText = "别拖",
                DragVoice = @"D:\pets\drag.mp3",
            };
            config.Save(path);

            AppConfig loaded = AppConfig.Load(path);
            Assert.Equal("你好", loaded.ClickText);
            Assert.Equal(@"D:\pets\click.wav", loaded.ClickVoice);
            Assert.Equal("别拖", loaded.DragText);
            Assert.Equal(@"D:\pets\drag.mp3", loaded.DragVoice);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void EventOverridesDefaultToNull()
    {
        var config = new AppConfig();
        Assert.Null(config.ClickText);
        Assert.Null(config.ClickVoice);
        Assert.Null(config.DragText);
        Assert.Null(config.DragVoice);
    }
}
