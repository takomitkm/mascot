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
}
