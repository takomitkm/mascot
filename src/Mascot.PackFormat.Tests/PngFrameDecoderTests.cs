using System.Drawing;
using Mascot.Core;
using Mascot.PackFormat;
using Mascot.PackFormat.Manifest;
using Xunit;

namespace Mascot.PackFormat.Tests;

/// <summary>PNG decode correctness: color channel order, alpha plane, sheet slicing order.</summary>
public class PngFrameDecoderTests
{
    [Fact]
    public void SingleFramePreservesRgbAndAlpha()
    {
        string root = PackFixture.Root("png-single");
        try
        {
            string path = Path.Combine(root, "frame.png");
            using (var bitmap = new Bitmap(16, 16, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 16; x++)
                    {
                        bitmap.SetPixel(x, y, Color.FromArgb(128, 10, 20, 30));
                    }
                }

                bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }

            IReadOnlyList<MascotFrame> frames = PngFrameDecoder.Decode(path, 16, 16, sheet: null);
            MascotFrame frame = Assert.Single(frames);
            Assert.Equal(16, frame.Width);
            Assert.Equal(128, frame.Alpha[0]);
            Assert.Equal(10, frame.Rgb[0]);
            Assert.Equal(20, frame.Rgb[1]);
            Assert.Equal(30, frame.Rgb[2]);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void SheetSlicesCellsInRowMajorOrder()
    {
        string root = PackFixture.Root("png-sheet");
        try
        {
            string path = Path.Combine(root, "sheet.png");
            PackFixture.WriteSheet(root, "sheet.png", 2, 2);

            var sheet = new SheetJson { Columns = 2, Rows = 2, Take = 4 };
            IReadOnlyList<MascotFrame> frames = PngFrameDecoder.Decode(path, 16, 16, sheet);
            Assert.Equal(4, frames.Count);

            // Cell R channel = cellIndex*10 (see WriteSheet); row-major order.
            Assert.Equal(0, frames[0].Rgb[0]);
            Assert.Equal(10, frames[1].Rgb[0]);
            Assert.Equal(20, frames[2].Rgb[0]);
            Assert.Equal(30, frames[3].Rgb[0]);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void SheetTakeLargerThanCellCountClamps()
    {
        string root = PackFixture.Root("png-sheet-clamp");
        try
        {
            PackFixture.WriteSheet(root, "sheet.png", 2, 2);
            var sheet = new SheetJson { Columns = 2, Rows = 2, Take = 99 };
            IReadOnlyList<MascotFrame> frames = PngFrameDecoder.Decode(Path.Combine(root, "sheet.png"), 16, 16, sheet);
            Assert.Equal(4, frames.Count);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void SheetDropsBlankAndResidualCells()
    {
        string root = PackFixture.Root("png-sheet-blank");
        try
        {
            // 2x2 cells: [opaque, transparent, residual sliver, semi-transparent].
            WriteMixedSheet(root, "sheet.png", 2, 2);

            var sheet = new SheetJson { Columns = 2, Rows = 2, Take = 4 };
            IReadOnlyList<MascotFrame> frames = PngFrameDecoder.Decode(Path.Combine(root, "sheet.png"), 16, 16, sheet);

            // Only the opaque cell (index 0) and the semi-transparent cell (index 3) survive.
            Assert.Equal(2, frames.Count);
            Assert.Equal(0, frames[0].Rgb[0]);     // cell 0: R = 0 (see WriteMixedSheet)
            Assert.Equal(30, frames[1].Rgb[0]);    // cell 3: R = 30
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void SheetDropsCellsAndPreservesAlphaOfKept()
    {
        string root = PackFixture.Root("png-sheet-alpha");
        try
        {
            WriteMixedSheet(root, "sheet.png", 2, 2);
            var sheet = new SheetJson { Columns = 2, Rows = 2, Take = 4 };
            IReadOnlyList<MascotFrame> frames = PngFrameDecoder.Decode(Path.Combine(root, "sheet.png"), 16, 16, sheet);

            // Cell 0 opaque -> alpha 255 everywhere; cell 3 semi-transparent -> alpha 128.
            MascotFrame opaque = frames[0];
            MascotFrame semi = frames[1];
            Assert.All(opaque.Alpha, a => Assert.Equal(255, a));
            Assert.All(semi.Alpha, a => Assert.Equal(128, a));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void SheetAllBlankStillReturnsOneFrame()
    {
        string root = PackFixture.Root("png-sheet-allblank");
        try
        {
            // All cells fully transparent -> must not produce an empty animation.
            WriteAllTransparentSheet(root, "sheet.png", 2, 2);
            var sheet = new SheetJson { Columns = 2, Rows = 2, Take = 4 };
            IReadOnlyList<MascotFrame> frames = PngFrameDecoder.Decode(Path.Combine(root, "sheet.png"), 16, 16, sheet);
            Assert.Single(frames);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>2x2 sheet: cell0 opaque red, cell1 fully transparent, cell2 residual 2px sliver, cell3 semi-transparent (alpha 128).</summary>
    private static void WriteMixedSheet(string root, string rel, int columns, int rows)
    {
        string full = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        using var bitmap = new Bitmap(16 * columns, 16 * rows, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                int cell = (y / 16) * columns + (x / 16);
                int cy = y % 16;
                Color color = cell switch
                {
                    0 => Color.FromArgb(255, 0, 100, 200),                       // opaque, R = 0
                    1 => Color.FromArgb(0, 0, 0, 0),                             // fully transparent
                    2 => cy >= 14 ? Color.FromArgb(40, 200, 100, 100) : Color.FromArgb(0, 0, 0, 0), // residual sliver, density ~0.02 < 0.05
                    3 => Color.FromArgb(128, 30, 100, 200),                      // semi-transparent, R = 30
                    _ => Color.FromArgb(0, 0, 0, 0),
                };
                bitmap.SetPixel(x, y, color);
            }
        }

        bitmap.Save(full, System.Drawing.Imaging.ImageFormat.Png);
    }

    private static void WriteAllTransparentSheet(string root, string rel, int columns, int rows)
    {
        string full = Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        using var bitmap = new Bitmap(16 * columns, 16 * rows, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        // Default pixel is ARGB(0,0,0,0) -> fully transparent.
        bitmap.Save(full, System.Drawing.Imaging.ImageFormat.Png);
    }
}
