using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.Core.Analysis;

/// <summary>A row-major RGB image.</summary>
public sealed class PixelImage
{
    public PixelImage(int width, int height, Rgb[] pixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        if (pixels.Length != width * height) throw new ArgumentException("Pixel count does not match size.", nameof(pixels));
        Width = width;
        Height = height;
        Pixels = pixels;
    }

    public int Width { get; }
    public int Height { get; }
    public Rgb[] Pixels { get; }

    public Rgb this[int x, int y] => Pixels[y * Width + x];

    public PixelImage Crop(RectI r)
    {
        var x0 = Math.Clamp(r.X, 0, Width);
        var y0 = Math.Clamp(r.Y, 0, Height);
        var x1 = Math.Clamp(r.Right, x0, Width);
        var y1 = Math.Clamp(r.Bottom, y0, Height);
        int w = x1 - x0, h = y1 - y0;
        var px = new Rgb[w * h];
        for (int y = 0; y < h; y++)
            Array.Copy(Pixels, (y0 + y) * Width + x0, px, y * w, w);
        return new PixelImage(w, h, px);
    }
}
