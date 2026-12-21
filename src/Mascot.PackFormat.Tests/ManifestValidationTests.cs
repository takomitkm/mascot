using System.Text;
using Mascot.PackFormat;
using Xunit;

namespace Mascot.PackFormat.Tests;

public class ManifestValidationTests
{
    [Theory]
    [InlineData("99")]
    [InlineData("-1")]
    [InlineData("6")]
    [InlineData("Idle99")]
    public void NumericOrUnknownAnimationKindRejectedAsValidationError(string kind)
    {
        string root = Path.Combine(Path.GetTempPath(), "mascot-bad-kind-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            string manifest = $$"""
            {
              "schemaVersion": 1,
              "id": "bad-kind",
              "title": "Bad Kind",
              "frameSize": { "width": 16, "height": 16 },
              "animations": [
                { "kind": "{{kind}}", "frameRate": 8, "frames": [ { "file": "sprites/idle_00.png" } ] }
              ],
              "audio": [],
              "phrases": [],
              "voiceMap": []
            }
            """;
            File.WriteAllText(Path.Combine(root, "manifest.json"), manifest, Encoding.UTF8);

            // Enum.TryParse would accept "99"/"-1"/"6" as undefined AnimationKind values,
            // making Load index past the animation slot array with IndexOutOfRangeException.
            // The loader must reject them as a normal validation error instead.
            var ex = Assert.Throws<PackValidationException>(() => new DirectoryPackSource(root).Load());
            Assert.Contains(kind, ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
