using System.Drawing;
using System.Drawing.Imaging;
using System.Text;

namespace Mascot.PackFormat.Tests;

/// <summary>Shared fixtures for pack-level audit tests. No external tools or network.</summary>
internal static class PackFixture
{
    /// <summary>A valid manifest whose only animation references a tiny PNG.</summary>
    public const string Baseline = """
        {
          "schemaVersion": 1,
          "id": "audit-pet",
          "title": "Audit Pet",
          "frameSize": { "width": 16, "height": 16 },
          "animations": [
            { "kind": "IDLE", "frameRate": 8, "frames": [ { "file": "sprites/idle_00.png" } ] }
          ],
          "audio": [],
          "phrases": [],
          "voiceMap": []
        }
        """;

    public static string Root(string tag)
    {
        string root = Path.Combine(Path.GetTempPath(), "mascot-audit-" + tag + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    public static void WriteManifest(string root, string json) =>
        File.WriteAllText(Path.Combine(root, "manifest.json"), json, Encoding.UTF8);

    /// <summary>Writes a solid-color 16x16 PNG. Color lets tests assert channel order.</summary>
    public static void WriteTinyPng(string root, string rel, Color color)
    {
        string full = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        using var bitmap = new Bitmap(16, 16, PixelFormat.Format32bppArgb);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bitmap.SetPixel(x, y, color);
            }
        }

        bitmap.Save(full, ImageFormat.Png);
    }

    public static void WriteSheet(string root, string rel, int columns, int rows)
    {
        string full = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        using var bitmap = new Bitmap(16 * columns, 16 * rows, PixelFormat.Format32bppArgb);
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                // Distinct color per cell so a slice test can tell cells apart.
                int cell = (y / 16) * columns + (x / 16);
                bitmap.SetPixel(x, y, Color.FromArgb(255, cell * 10, 100, 200));
            }
        }

        bitmap.Save(full, ImageFormat.Png);
    }
}
