namespace ColorIdentifier.Core.Analysis;

public enum RegionKind { Area, Line }

public sealed record Region(int ClusterId, RegionKind Kind, RectI Bounds, IReadOnlyList<PointI> Pixels);

/// <summary>
/// Finds connected same-color regions and keeps only chart marks: filled areas (bars, slices, legend swatches)
/// and long thin lines (series lines). Drops 1 px straight lines (gridlines, axes, borders), text and noise.
/// </summary>
public static class RegionFinder
{
    public static IReadOnlyList<Region> Find(ClusterResult c, int width, int height, AnalyzerOptions o)
    {
        var result = new List<Region>();
        var labels = c.Labels;
        var seen = new bool[labels.Length];
        var queue = new Queue<int>();
        int hairline = Math.Max(1, (int)Math.Round(o.Scale));
        int minArea = o.Count(o.MinAreaPixels);
        int minLine = o.Len(o.MinLineLength);
        int maxThick = o.Len(o.MaxLineThickness);

        for (int start = 0; start < labels.Length; start++)
        {
            int label = labels[start];
            if (seen[start] || label < 0 || label == c.BackgroundId) continue;

            var pixels = new List<PointI>();
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            seen[start] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                int x = i % width, y = i / width;
                pixels.Add(new PointI(x, y));
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
                if (x > 0) Visit(i - 1);
                if (x < width - 1) Visit(i + 1);
                if (y > 0) Visit(i - width);
                if (y < height - 1) Visit(i + width);
            }

            var bounds = new RectI(minX, minY, maxX - minX + 1, maxY - minY + 1);
            int w = bounds.Width, h = bounds.Height, n = pixels.Count;
            if (Math.Min(w, h) <= hairline) continue; // gridline, axis, border, or a speck
            if (n >= minArea && (double)n / (w * h) >= o.MinAreaFill)
                result.Add(new Region(label, RegionKind.Area, bounds, pixels));
            else if (Math.Max(w, h) >= minLine && (double)n / Math.Max(w, h) <= maxThick)
                result.Add(new Region(label, RegionKind.Line, bounds, pixels));

            void Visit(int j)
            {
                if (!seen[j] && labels[j] == label)
                {
                    seen[j] = true;
                    queue.Enqueue(j);
                }
            }
        }
        return result;
    }
}
