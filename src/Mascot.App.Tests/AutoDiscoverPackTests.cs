using System.Text;
using Mascot.App;
using Xunit;

namespace Mascot.App.Tests;

/// <summary>Regression for double-click startup: discover a single pack under packs/.</summary>
public class AutoDiscoverPackTests
{
    [Fact]
    public void SinglePackUnderPacksIsDiscoveredWithoutConfig()
    {
        string root = Path.Combine(Path.GetTempPath(), "mascot-autopack-" + Guid.NewGuid().ToString("N"));
        string pack = Path.Combine(root, "packs", "kon-yui");
        Directory.CreateDirectory(pack);
        try
        {
            File.WriteAllText(Path.Combine(pack, "manifest.json"), "{}", Encoding.UTF8);
            string? resolved = Mascot.App.PackPathResolver.Resolve(Array.Empty<string>(), new AppConfig(), root);
            Assert.Equal(Path.GetFullPath(pack), resolved);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void MultiplePacksAreNotGuessed()
    {
        string root = Path.Combine(Path.GetTempPath(), "mascot-multipack-" + Guid.NewGuid().ToString("N"));
        string packA = Path.Combine(root, "packs", "a");
        string packB = Path.Combine(root, "packs", "b");
        Directory.CreateDirectory(packA);
        Directory.CreateDirectory(packB);
        try
        {
            File.WriteAllText(Path.Combine(packA, "manifest.json"), "{}", Encoding.UTF8);
            File.WriteAllText(Path.Combine(packB, "manifest.json"), "{}", Encoding.UTF8);
            Assert.Null(Mascot.App.PackPathResolver.Resolve(Array.Empty<string>(), new AppConfig(), root));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
