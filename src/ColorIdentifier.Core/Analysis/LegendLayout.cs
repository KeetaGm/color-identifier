namespace ColorIdentifier.Core.Analysis;

/// <summary>Places the symbol legend box beside the marked region.</summary>
public static class LegendLayout
{
    /// <summary>
    /// Top-aligned with the region: outside on the right if it fits on screen, else outside on the left,
    /// else inside the region's top-right corner. Always clamped to the screen.
    /// </summary>
    public static PointI Place(RectI region, int legendWidth, int legendHeight, RectI screen, int gap = 8)
    {
        int ClampX(int x) => Math.Clamp(x, screen.X, Math.Max(screen.X, screen.Right - legendWidth));
        int ClampY(int y) => Math.Clamp(y, screen.Y, Math.Max(screen.Y, screen.Bottom - legendHeight));

        int right = region.Right + gap;
        if (right + legendWidth <= screen.Right) return new PointI(right, ClampY(region.Y));

        int left = region.X - gap - legendWidth;
        if (left >= screen.X) return new PointI(left, ClampY(region.Y));

        return new PointI(ClampX(region.Right - gap - legendWidth), ClampY(region.Y + gap));
    }
}
