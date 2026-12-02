namespace ColorIdentifier.Core.Analysis;

/// <summary>Chamfer 3-4 distance from each pixel of a shape to the nearest pixel outside it.</summary>
internal static class Chamfer
{
    /// <summary>Units per pixel step: divide a value by this to get pixels.</summary>
    public const int Unit = 3;

    /// <returns>Row-major field over <paramref name="bounds"/>; 0 outside the shape (outside the bounds counts as outside).</returns>
    public static int[] Distance(RectI bounds, IReadOnlyList<PointI> pixels)
    {
        int w = bounds.Width, h = bounds.Height;
        var d = new int[w * h];
        foreach (var p in pixels) d[(p.Y - bounds.Y) * w + (p.X - bounds.X)] = int.MaxValue / 2;
        int At(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? 0 : d[y * w + x];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (d[y * w + x] > 0)
                    d[y * w + x] = Math.Min(d[y * w + x], Math.Min(
                        Math.Min(At(x - 1, y) + 3, At(x, y - 1) + 3),
                        Math.Min(At(x - 1, y - 1) + 4, At(x + 1, y - 1) + 4)));
        for (int y = h - 1; y >= 0; y--)
            for (int x = w - 1; x >= 0; x--)
                if (d[y * w + x] > 0)
                    d[y * w + x] = Math.Min(d[y * w + x], Math.Min(
                        Math.Min(At(x + 1, y) + 3, At(x, y + 1) + 3),
                        Math.Min(At(x + 1, y + 1) + 4, At(x - 1, y + 1) + 4)));
        return d;
    }
}
