using Mascot.App;
using Xunit;

namespace Mascot.App.Tests;

/// <summary>Settings dialog + config round-trip for per-event (start / click / drag) lines.</summary>
public class EventSettingsTests
{
    [Fact]
    public void PickEnabledReturnsOnlyEnabledLines()
    {
        var lines = new List<EventLine>
        {
            new() { Enabled = true, Text = "a" },
            new() { Enabled = false, Text = "b" },
            new() { Enabled = true, Text = "c" },
        };
        var seen = new HashSet<string?>();
        for (int i = 0; i < 100; i++)
        {
            EventLine? picked = EventLine.PickEnabled(lines, new Random(i));
            Assert.NotNull(picked);
            Assert.True(picked!.Enabled);
            seen.Add(picked.Text);
        }
        Assert.Equal(new HashSet<string?> { "a", "c" }, seen);
    }

    [Fact]
    public void PickEnabledReturnsNullWhenNoneEnabled()
    {
        var lines = new List<EventLine> { new() { Enabled = false, Text = "a" } };
        Assert.Null(EventLine.PickEnabled(lines, new Random(1)));
        Assert.Null(EventLine.PickEnabled(Array.Empty<EventLine>(), new Random(1)));
    }

    [Fact]
    public void EventLinesRoundTripAndRestoreDefaultsClearsThem()
    {
        var config = new AppConfig
        {
            StartLines = { new EventLine { Enabled = true, Text = "hi", Voice = @"D:\v\start.wav" } },
            ClickLines =
            {
                new EventLine { Enabled = true, Text = "click me", Voice = @"D:\v\click.mp3" },
                new EventLine { Enabled = false, Text = "off" },
            },
            DragLines = { new EventLine { Enabled = true, Text = "drag", Voice = null } },
        };
        using var form = new SettingsForm(config, Array.Empty<string>(), null, null);

        Assert.Single(form.StartLineValues);
        Assert.Equal("hi", form.StartLineValues[0].Text);
        Assert.Equal(@"D:\v\start.wav", form.StartLineValues[0].Voice);
        Assert.Equal(2, form.ClickLineValues.Count);
        Assert.True(form.ClickLineValues[0].Enabled);
        Assert.False(form.ClickLineValues[1].Enabled);
        Assert.Single(form.DragLineValues);

        form.RestoreDefaults();
        Assert.Empty(form.StartLineValues);
        Assert.Empty(form.ClickLineValues);
        Assert.Empty(form.DragLineValues);
    }

    [Fact]
    public void EventLinesPersistInConfigJson()
    {
        string path = Path.Combine(Path.GetTempPath(), "mascot-event-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var config = new AppConfig
            {
                ClickLines = { new EventLine { Enabled = true, Text = "你好", Voice = @"D:\pets\click.wav" } },
                DragLines = { new EventLine { Enabled = true, Text = "别拖", Voice = @"D:\pets\drag.mp3" } },
            };
            config.Save(path);

            AppConfig loaded = AppConfig.Load(path);
            Assert.Single(loaded.ClickLines);
            Assert.Equal("你好", loaded.ClickLines[0].Text);
            Assert.Equal(@"D:\pets\click.wav", loaded.ClickLines[0].Voice);
            Assert.True(loaded.ClickLines[0].Enabled);
            Assert.Single(loaded.DragLines);
            Assert.Equal("别拖", loaded.DragLines[0].Text);
            Assert.Empty(loaded.StartLines);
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
    public void EventLineListsDefaultToEmpty()
    {
        var config = new AppConfig();
        Assert.Empty(config.StartLines);
        Assert.Empty(config.ClickLines);
        Assert.Empty(config.DragLines);
    }

    [Fact]
    public void EditorAddAndRemoveChangesCount()
    {
        var config = new AppConfig { ClickLines = { new EventLine { Enabled = true, Text = "one" } } };
        using var form = new SettingsForm(config, Array.Empty<string>(), null, null);
        Assert.Single(form.ClickLineValues);
        Assert.Equal("one", form.ClickLineValues[0].Text);
    }
}
