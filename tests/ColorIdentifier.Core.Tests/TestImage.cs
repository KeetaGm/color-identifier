using ColorIdentifier.Core.Analysis;
using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.Core.Tests;

/// <summary>Builds synthetic chart-like images for analysis tests.</summary>
public sealed class TestImage
{
    private readonly int _w, _h;
    private readonly Rgb[] _px;

    private TestImage(int w, int h, Rgb bg)
    {
        _w = w; _h = h;
        _px = Enumerable.Repeat(bg, w * h).ToArray();
    }

    public static TestImage Blank(int w, int h, Rgb bg) => new(w, h, bg);

    public TestImage FillRect(int x, int y, int w, int h, Rgb c)
    {
        for (int yy = y; yy < y + h; yy++)
            for (int xx = x; xx < x + w; xx++)
                Set(xx, yy, c);
        return this;
    }

    /// <summary>Draws a line; thickness is applied across the minor axis.</summary>
    public TestImage Line(int x0, int y0, int x1, int y1, int thickness, Rgb c)
    {
        int dx = x1 - x0, dy = y1 - y0;
        int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
        bool alongX = Math.Abs(dx) >= Math.Abs(dy);
        int half = (thickness - 1) / 2;
        for (int i = 0; i <= steps; i++)
        {
            int x = x0 + (steps == 0 ? 0 : (int)Math.Round((double)dx * i / steps));
            int y = y0 + (steps == 0 ? 0 : (int)Math.Round((double)dy * i / steps));
            for (int t = 0; t < thickness; t++)
            {
                if (alongX) Set(x, y - half + t, c);
                else Set(x - half + t, y, c);
            }
        }
        return this;
    }

    /// <summary>
    /// Fake text: <paramref name="chars"/> glyphs of 7×10 px (× scale) made of 1 px (× scale) strokes,
    /// separated by 2 px (× scale).
    /// </summary>
    public TestImage Text(int x, int y, int chars, Rgb c, double scale)
    {
        int gw = (int)Math.Round(7 * scale), gh = (int)Math.Round(10 * scale);
        int st = Math.Max(1, (int)Math.Round(scale)), gap = Math.Max(2, (int)Math.Round(2 * scale));
        for (int i = 0; i < chars; i++)
        {
            int gx = x + i * (gw + gap);
            switch (i % 4)
            {
                case 0: // T
                    FillRect(gx, y, gw, st, c);
                    FillRect(gx + gw / 2, y, st, gh, c);
                    break;
                case 1: // L
                    FillRect(gx, y, st, gh, c);
                    FillRect(gx, y + gh - st, gw, st, c);
                    break;
                case 2: // O (box outline)
                    FillRect(gx, y, gw, st, c);
                    FillRect(gx, y + gh - st, gw, st, c);
                    FillRect(gx, y, st, gh, c);
                    FillRect(gx + gw - st, y, st, gh, c);
                    break;
                default: // diagonal stroke with a foot
                    Line(gx, y + gh - 1, gx + gw - 1, y, st, c);
                    FillRect(gx, y + gh - st, gw / 2, st, c);
                    break;
            }
        }
        return this;
    }

    public PixelImage Build() => new(_w, _h, (Rgb[])_px.Clone());

    private void Set(int x, int y, Rgb c)
    {
        if (x >= 0 && y >= 0 && x < _w && y < _h) _px[y * _w + x] = c;
    }
}
