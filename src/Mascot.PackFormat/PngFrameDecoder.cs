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
    /// <summary>
    /// A sheet cell whose average alpha (alpha sum / (w*h*255)) is below this value is
    /// treated as blank/junk and dropped. K-ON packs ship compact-layout sheets whose
    /// unused cells are fully transparent (0) or hold only residual pixels (measured
    /// max density 0.004); the densest legitimate frame never falls below 0.30. 0.05 sits
    /// 13x above the junk ceiling and 6x below the real floor, so it never drops a
    /// legitimate frame nor keeps a blank one.
    /// </summary>
    private const double MinFrameDensity = 0.05;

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

            return DropBlankFrames(frames, frameWidth, frameHeight);
        }
        finally
        {
            source.UnlockBits(data);
        }
    }

    /// <summary>
    /// Removes sheet cells that are visually blank or hold only residual junk pixels,
    /// so animations never present a transparent or sliver frame. A frame is kept when
    /// its average alpha density (sum of alpha / (width*height*255)) reaches
    /// <see cref="MinFrameDensity"/>. A fully-blank sheet still returns its densest frame
    /// (or the first frame) so the caller always receives a non-empty animation.
    /// </summary>
    private static IReadOnlyList<MascotFrame> DropBlankFrames(
        List<MascotFrame> frames, int width, int height)
    {
        double area = (double)width * height * 255;
        List<MascotFrame> kept = new(frames.Count);
        MascotFrame densest = frames[0];
        double densestDensity = -1;
        foreach (MascotFrame frame in frames)
        {
            long alphaSum = 0;
            foreach (byte a in frame.Alpha)
            {
                alphaSum += a;
            }

            double density = alphaSum / area;
            if (density > densestDensity)
            {
                densestDensity = density;
                densest = frame;
            }

            if (density >= MinFrameDensity)
            {
                kept.Add(frame);
            }
        }

        // A sheet that is entirely junk/blank would otherwise produce an empty animation,
        // which the runtime treats as a single stuck frame. Keep one frame as a fallback.
        return kept.Count == 0 ? new[] { densest } : kept;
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
