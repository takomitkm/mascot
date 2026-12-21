using System.Drawing;
using System.Drawing.Imaging;
using Mascot.Core;
using Mascot.PackFormat.Manifest;

namespace Mascot.PackFormat;

/// <summary>Decodes PNG frames (single image or spritesheet) into RGB + alpha planes.</summary>
/// <remarks>
/// Uses GDI+ only at pack-load time (not per animation frame), so there is no
/// per-frame GDI handle pressure. Rendering uses a reusable DIB in the platform layer.
/// </remarks>
public static class PngFrameDecoder
{
    public static IReadOnlyList<MascotFrame> Decode(string path, int frameWidth, int frameHeight, SheetJson? sheet)
    {
        using var source = new Bitmap(path);

        int expectedWidth;
        int expectedHeight;
        if (sheet is null)
        {
            expectedWidth = frameWidth;
            expectedHeight = frameHeight;
        }
        else
        {
            if (sheet.Columns <= 0 || sheet.Rows <= 0 || sheet.Take <= 0)
            {
                throw new PackValidationException($"Invalid sheet for {path}.");
            }

            expectedWidth = sheet.Columns * frameWidth;
            expectedHeight = sheet.Rows * frameHeight;
        }

        if (source.Width != expectedWidth || source.Height != expectedHeight)
        {
            throw new PackValidationException($"PNG size must be {expectedWidth}x{expectedHeight}: {path}");
        }

        var region = new Rectangle(0, 0, source.Width, source.Height);
        BitmapData data = source.LockBits(region, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            int fullWidth = data.Width;
            var buffer = new byte[fullWidth * data.Height * 4];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, buffer, 0, buffer.Length);

            if (sheet is null)
            {
                return new[] { ToFrame(buffer, fullWidth, 0, 0, frameWidth, frameHeight) };
            }

            int take = Math.Min(sheet.Take, sheet.Columns * sheet.Rows);
            var frames = new List<MascotFrame>(take);
            for (int i = 0; i < take; i++)
            {
                int column = i % sheet.Columns;
                int row = i / sheet.Columns;
                frames.Add(ToFrame(buffer, fullWidth, column * frameWidth, row * frameHeight, frameWidth, frameHeight));
            }

            return frames;
        }
        finally
        {
            source.UnlockBits(data);
        }
    }

    private static MascotFrame ToFrame(byte[] pixels, int fullWidth, int x, int y, int width, int height)
    {
        var rgb = new byte[width * height * 3];
        var alpha = new byte[width * height];
        int dst = 0;
        int aIndex = 0;
        for (int row = 0; row < height; row++)
        {
            int src = ((y + row) * fullWidth + x) * 4;
            for (int col = 0; col < width; col++)
            {
                // GDI+ 32bpp ARGB is BGRA in memory.
                byte a = pixels[src + 3];
                alpha[aIndex++] = a;
                rgb[dst++] = pixels[src + 2]; // R
                rgb[dst++] = pixels[src + 1]; // G
                rgb[dst++] = pixels[src];     // B
                src += 4;
            }
        }

        return new MascotFrame(width, height, rgb, alpha);
    }
}
