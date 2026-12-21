using System.Text;
using Mascot.App;
using Xunit;

namespace Mascot.App.Tests;

public class AppConfigTests
{
    [Fact]
    public void MissingFileReturnsDefaults()
    {
        AppConfig config = AppConfig.Load(Path.Combine(Path.GetTempPath(), "mascot-no-config-" + Guid.NewGuid().ToString("N")));
        Assert.Null(config.PackPath);
        Assert.Equal(1.0, config.Scale);
        Assert.True(config.AlwaysOnTop);
    }

    [Fact]
    public void MalformedJsonReturnsDefaults()
    {
        string path = Path.Combine(Path.GetTempPath(), "mascot-bad-config-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            File.WriteAllText(path, "{ this is not json", Encoding.UTF8);
            AppConfig config = AppConfig.Load(path);
            Assert.Null(config.PackPath);
            Assert.Equal(1.0, config.Scale);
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
    public void ValidJsonLoadsValues()
    {
        string path = Path.Combine(Path.GetTempPath(), "mascot-config-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            File.WriteAllText(path, """{"packPath":"D:\\pets\\yui","scale":2.0,"alwaysOnTop":false}""", Encoding.UTF8);
            AppConfig config = AppConfig.Load(path);
            Assert.Equal(@"D:\pets\yui", config.PackPath);
            Assert.Equal(2.0, config.Scale);
            Assert.False(config.AlwaysOnTop);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}

public class PackPathResolverTests
{
    [Fact]
    public void IsValidPackRequiresDirectoryAndManifest()
    {
        string root = Path.Combine(Path.GetTempPath(), "mascot-resolve-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Assert.False(Mascot.App.PackPathResolver.IsValidPack(root));
            File.WriteAllText(Path.Combine(root, "manifest.json"), "{}", Encoding.UTF8);
            Assert.True(Mascot.App.PackPathResolver.IsValidPack(root));
            Assert.False(Mascot.App.PackPathResolver.IsValidPack(Path.Combine(root, "nope")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void PascalCaseKeysAreAlsoAccepted()
    {
        string path = Path.Combine(Path.GetTempPath(), "mascot-config-pascal-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            File.WriteAllText(path, """{"PackPath":"D:\\pets\\mio","Scale":1.5,"AlwaysOnTop":false}""", Encoding.UTF8);
            AppConfig config = AppConfig.Load(path);
            Assert.Equal(@"D:\pets\mio", config.PackPath);
            Assert.Equal(1.5, config.Scale);
            Assert.False(config.AlwaysOnTop);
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
    public void ResolveCliPositionalArgumentWins()
    {
        string root = Path.Combine(Path.GetTempPath(), "mascot-resolve-cli-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "manifest.json"), "{}", Encoding.UTF8);
        try
        {
            string? resolved = Mascot.App.PackPathResolver.Resolve(new[] { root }, new AppConfig());
            Assert.Equal(Path.GetFullPath(root), resolved);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ResolveCliPackEqualsAndFlagForms()
    {
        string root = Path.Combine(Path.GetTempPath(), "mascot-resolve-eq-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "manifest.json"), "{}", Encoding.UTF8);
        try
        {
            Assert.Equal(Path.GetFullPath(root), Mascot.App.PackPathResolver.Resolve(new[] { "--pack", root }, new AppConfig()));
            Assert.Equal(Path.GetFullPath(root), Mascot.App.PackPathResolver.Resolve(new[] { $"--pack={root}" }, new AppConfig()));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
