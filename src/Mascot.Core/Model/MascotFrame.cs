namespace Mascot.Core;

/// <summary>
/// One RGB frame with a separate 8-bit alpha plane, matching the framework's MFrame:
/// Rgb is width*height RGB triplets, row-major top-down; Alpha is width*height values.
/// </summary>
public sealed class MascotFrame
{
    public MascotFrame(int width, int height, byte[] rgb, byte[] alpha)
    {
        if (width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Frame dimensions must be positive.");
        }

        if (rgb is null || rgb.Length != width * height * 3)
        {
            throw new ArgumentException("RGB plane must be width*height*3 bytes.", nameof(rgb));
        }

        if (alpha is null || alpha.Length != width * height)
        {
            throw new ArgumentException("Alpha plane must be width*height bytes.", nameof(alpha));
        }

        Width = width;
        Height = height;
        Rgb = rgb;
        Alpha = alpha;
    }

    public int Width { get; }

    public int Height { get; }

    public byte[] Rgb { get; }

    public byte[] Alpha { get; }
}
