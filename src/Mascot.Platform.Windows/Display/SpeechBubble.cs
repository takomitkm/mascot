using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using Mascot.Core;

namespace Mascot.Platform.Windows.Display;

/// <summary>
/// Comic-style speech bubble shown above the pet: a rounded box with a small tail,
/// rendered with GDI+ into a second layered window. Click-through, never activated,
/// and positioned by the caller (it can follow the pet while visible).
/// </summary>
public sealed class SpeechBubble : IDisposable
{
    private const int Padding = 12;
    private const int MaxTextWidth = 240;
    private const int TailWidth = 14;
    private const int TailHeight = 10;
    private const int CornerRadius = 10;
    private const int Gap = 6;

    private LayeredWindow? _window;
    private int _width;
    private int _height;
    private bool _disposed;

    public bool IsVisible => _window is not null;

    /// <summary>Shows the bubble above the pet, replacing any bubble already visible.</summary>
    public void Show(string text, int petX, int petY, int petWidth, int petHeight)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        MascotFrame frame = RenderFrame(text, out int width, out int height);
        Hide();
        _width = width;
        _height = height;
        (int x, int y) = Place(petX, petY, petWidth, petHeight);
        _window = new LayeredWindow(width, height, x, y);
        _window.ToggleClickThrough();
        _window.Present(frame);
    }

    /// <summary>Moves the visible bubble to stay above the pet.</summary>
    public void FollowPet(int petX, int petY, int petWidth, int petHeight)
    {
        if (_window is null)
        {
            return;
        }

        (int x, int y) = Place(petX, petY, petWidth, petHeight);
        _window.SetLocation(x, y);
    }

    public void Hide()
    {
        _window?.Dispose();
        _window = null;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Hide();
    }

    private (int X, int Y) Place(int petX, int petY, int petWidth, int petHeight)
    {
        int x = petX + ((petWidth - _width) / 2);
        int y = petY - _height - Gap;
        if (y < 0)
        {
            y = petY + petHeight + Gap;
        }

        return (x, y);
    }

    /// <summary>Renders text into an RGBA frame (rounded box + tail). Public for tests.</summary>
    public static MascotFrame RenderFrame(string text, out int width, out int height)
    {
        using Font font = CreateFont();
        using var measureBitmap = new Bitmap(1, 1);
        using (Graphics measure = Graphics.FromImage(measureBitmap))
        {
            SizeF size = measure.MeasureString(text, font, MaxTextWidth);
            int textWidth = Math.Max(1, (int)Math.Ceiling(size.Width));
            int textHeight = Math.Max(1, (int)Math.Ceiling(size.Height));
            width = textWidth + (Padding * 2);
            height = textHeight + (Padding * 2) + TailHeight;
        }

        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.Clear(Color.Transparent);

            var body = new RectangleF(1, 1, width - 2, height - TailHeight - 2);
            using GraphicsPath path = RoundRect(body, CornerRadius);
            using var fill = new SolidBrush(Color.White);
            using var border = new Pen(Color.FromArgb(60, 60, 60), 1.5f);
            g.FillPath(fill, path);
            g.DrawPath(border, path);

            PointF[] tail =
            {
                new(width / 2f - (TailWidth / 2f), height - TailHeight),
                new(width / 2f + (TailWidth / 2f), height - TailHeight),
                new(width / 2f, height - 1),
            };
            g.FillPolygon(fill, tail);
            g.DrawLine(border, tail[0], tail[2]);
            g.DrawLine(border, tail[1], tail[2]);

            using var ink = new SolidBrush(Color.FromArgb(30, 30, 30));
            using var format = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near };
            g.DrawString(text, font, ink, new RectangleF(Padding, Padding, width - (Padding * 2), height - TailHeight - (Padding * 2)), format);
        }

        return ToFrame(bitmap);
    }

    private static Font CreateFont()
    {
        foreach (string name in new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI" })
        {
            try
            {
                return new Font(name, 16f, FontStyle.Regular, GraphicsUnit.Pixel);
            }
            catch (ArgumentException)
            {
                // Font family not installed; try the next candidate.
            }
        }

        return new Font(FontFamily.GenericSansSerif, 16f, FontStyle.Regular, GraphicsUnit.Pixel);
    }

    private static GraphicsPath RoundRect(RectangleF rect, float radius)
    {
        float d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static MascotFrame ToFrame(Bitmap bitmap)
    {
        int width = bitmap.Width;
        int height = bitmap.Height;
        var rgb = new byte[width * height * 3];
        var alpha = new byte[width * height];
        Rectangle rect = new(0, 0, width, height);
        BitmapData data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            int stride = data.Stride;
            byte[] row = new byte[Math.Abs(stride)];
            for (int y = 0; y < height; y++)
            {
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0 + (y * stride), row, 0, row.Length);
                for (int x = 0; x < width; x++)
                {
                    int i = x * 4;
                    int p = (y * width) + x;
                    alpha[p] = row[i + 3];
                    rgb[p * 3] = row[i + 2];
                    rgb[(p * 3) + 1] = row[i + 1];
                    rgb[(p * 3) + 2] = row[i];
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        return new MascotFrame(width, height, rgb, alpha);
    }
}
