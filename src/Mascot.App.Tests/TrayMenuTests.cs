using System.Windows.Forms;
using Mascot.App;
using Xunit;

namespace Mascot.App.Tests;

/// <summary>
/// Tray context menu and pet right-click menu both expose Settings and Exit only.
/// </summary>
public class TrayMenuTests
{
    private static readonly string[] ExpectedLabels = { "Settings…", "Exit" };

    [Fact]
    public void TrayMenuContainsOnlySettingsAndExit()
    {
        using ContextMenuStrip menu = PetApplicationContext.BuildTrayMenu(
            () => { }, () => { });

        var labels = menu.Items.Cast<ToolStripItem>().Select(i => i.Text).ToArray();
        Assert.Equal(ExpectedLabels, labels);
    }

    [Fact]
    public void SettingsMenuItemInvokesCallback()
    {
        bool opened = false;
        using ContextMenuStrip menu = PetApplicationContext.BuildTrayMenu(
            () => opened = true, () => { });
        ToolStripItem item = menu.Items.Cast<ToolStripItem>()
            .Single(i => i.Text == "Settings…");
        Assert.NotNull(item);
        item.PerformClick();
        Assert.True(opened);
    }

    [Fact]
    public void ExitMenuItemInvokesCallback()
    {
        bool exited = false;
        using ContextMenuStrip menu = PetApplicationContext.BuildTrayMenu(
            () => { }, () => exited = true);
        ToolStripItem item = menu.Items.Cast<ToolStripItem>()
            .Single(i => i.Text == "Exit");
        Assert.NotNull(item);
        item.PerformClick();
        Assert.True(exited);
    }

    [Fact]
    public void MenuLabelsMatchTrayAndPetMenus()
    {
        // The pet right-click menu (WindowInput.ShowMenu) and the tray menu
        // (BuildTrayMenu) must expose the same two labels so users always have
        // Settings… and Exit reachable.
        Assert.Equal(new[] { "Settings…", "Exit" }, PetApplicationContext.MenuLabels);
    }
}
