using System.Windows.Forms;
using Mascot.App;
using Xunit;

namespace Mascot.App.Tests;

/// <summary>
/// Tray menu holds the click-through toggle; Alt+F9 global hotkey was removed.
/// </summary>
public class TrayMenuTests
{
    [Fact]
    public void TrayMenuContainsClickThroughToggleAndNoHotkeyHint()
    {
        using ContextMenuStrip menu = PetApplicationContext.BuildTrayMenu(
            () => { }, () => { }, () => { }, () => { });

        var labels = menu.Items.Cast<ToolStripItem>().Select(i => i.Text).ToArray();
        Assert.Contains("Toggle click-through", labels);
        Assert.DoesNotContain(labels, static t => t.Contains("Alt+F9", StringComparison.Ordinal));
        Assert.Contains("Choose pack…", labels);
        Assert.Contains("Reload pack", labels);
        Assert.Contains("Exit", labels);
    }

    [Fact]
    public void ClickThroughMenuItemInvokesCallback()
    {
        bool toggled = false;
        using ContextMenuStrip menu = PetApplicationContext.BuildTrayMenu(
            () => { }, () => { }, () => toggled = true, () => { });
        ToolStripItem item = menu.Items.Cast<ToolStripItem>()
            .Single(i => i.Text == "Toggle click-through");
        Assert.NotNull(item);
        item.PerformClick();
        Assert.True(toggled);
    }
}
