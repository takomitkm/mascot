using System.Text;
using Mascot.App;
using Xunit;

namespace Mascot.App.Tests;

/// <summary>Settings persistence round-trip in config.json.</summary>
public class SettingsPersistenceTests
{
    [Fact]
    public void SaveAndLoadRoundTripIncludesNewSettings()
    {
        string path = Path.Combine(Path.GetTempPath(), "mascot-settings-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var config = new AppConfig
            {
                PackPath = @"D:\pets\yui",
                HotkeyEnabled = true,
                ClickThrough = true,
                FrameRates = { ["IDLE"] = 12, ["WALK"] = 20 },
            };
            config.Save(path);

            AppConfig loaded = AppConfig.Load(path);
            Assert.Equal(@"D:\pets\yui", loaded.PackPath);
            Assert.True(loaded.HotkeyEnabled);
            Assert.True(loaded.ClickThrough);
            Assert.Equal(12, loaded.FrameRates["IDLE"]);
            Assert.Equal(20, loaded.FrameRates["WALK"]);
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
    public void DefaultsHaveHotkeyDisabled()
    {
        var config = new AppConfig();
        Assert.False(config.HotkeyEnabled);
        Assert.False(config.ClickThrough);
        Assert.Empty(config.FrameRates);
    }
}
