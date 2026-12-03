using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.Core.Analysis;

public enum RegionKind { Area, Line }

public sealed record Region(int ClusterId, RegionKind Kind, RectI Bounds, IReadOnlyList<PointI> Pixels);

/// <summary>
/// Finds connected same-color regions and keeps only chart marks: long thin lines (series lines, legend line
/// samples) and areas deep enough not to be text (bars, pie slices, legend swatches). Drops long 1 px straight
/// runs (gridlines, axes, borders, outlines), anti-aliasing fringes, text and noise.
/// </summary>
public static class RegionFinder
{
    private sealed record Component(int Label, RectI Bounds, List<PointI> Pixels);

    public static IReadOnlyList<Region> Find(ClusterResult c, int width, int height, AnalyzerOptions o)
    {
        int hairline = Math.Max(1, (int)Math.Round(o.Scale));
        int minArea = o.Count(o.MinAreaPixels);
        int minDepth = o.Len(o.MinAreaDepth);
        int minLine = o.Len(o.MinLineLength);
        int maxThick = o.Len(o.MaxLineThickness);
        int longHairline = o.Len(o.LongHairlineLength);
        var labels = WithoutHairlineRuns(c, width, height, hairline, longHairline);
        var (components, compOf) = Components(labels, c.BackgroundId, width, height);
        var gridColor = GridlineColors(c, labels);
        var ink = InkStrength(c);

        var result = new List<Region>();
        for (int id = 0; id < components.Count; id++)
        {
            var comp = components[id];
            int w = comp.Bounds.Width, h = comp.Bounds.Height, n = comp.Pixels.Count;
            if (Math.Min(w, h) <= hairline)
            {
                if (Math.Max(w, h) >= longHairline) continue;                  // gridline, axis, border
                if (IsFringe(id, components, compOf, width, height, ink)) continue; // anti-aliasing beside a core
            }
            if (Math.Max(w, h) >= minLine && (double)n / Math.Max(w, h) <= maxThick)
            {
                // A short thin piece in a color that is mostly gridlines is a gridline remnant
                // (e.g. where a glow swallowed the rest of two crossing gridlines).
                if (!gridColor[comp.Label]) result.Add(new Region(comp.Label, RegionKind.Line, comp.Bounds, comp.Pixels));
            }
            else if (n >= minArea && Chamfer.Distance(comp.Bounds, comp.Pixels).Max() >= minDepth * Chamfer.Unit)
                result.Add(new Region(comp.Label, RegionKind.Area, comp.Bounds, comp.Pixels));
        }
        return result;
    }

    /// <summary>
    /// Copy of the labels with straight horizontal/vertical runs at most <paramref name="hairline"/> thick and at
    /// least <paramref name="longRun"/> long removed: borders, outlines and grids, even when they connect.
    /// </summary>
    private static int[] WithoutHairlineRuns(ClusterResult c, int width, int height, int hairline, int longRun)
    {
        var src = c.Labels;
        var hRun = new int[src.Length];
        var vRun = new int[src.Length];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width;)
            {
                int i = y * width + x, end = x;
                while (end < width && src[y * width + end] == src[i]) end++;
                for (int k = x; k < end; k++) hRun[y * width + k] = end - x;
                x = end;
            }
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height;)
            {
                int i = y * width + x, end = y;
                while (end < height && src[end * width + x] == src[i]) end++;
                for (int k = y; k < end; k++) vRun[k * width + x] = end - y;
                y = end;
            }

        // A 1 px row (or column) that is a different color from the pixels on both sides of it is one line
        // even where its own color changes along the way, e.g. a gridline tinted in pieces by a glow.
        bool IsMark(int i) => src[i] >= 0 && src[i] != c.BackgroundId;
        bool ThinRow(int x, int y)
        {
            int i = y * width + x;
            return IsMark(i) && (y == 0 || src[i - width] != src[i]) && (y == height - 1 || src[i + width] != src[i]);
        }
        bool ThinColumn(int x, int y)
        {
            int i = y * width + x;
            return IsMark(i) && (x == 0 || src[i - 1] != src[i]) && (x == width - 1 || src[i + 1] != src[i]);
        }
        var inThinRun = new bool[src.Length];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width;)
            {
                if (!ThinRow(x, y)) { x++; continue; }
                int end = x;
                while (end < width && ThinRow(end, y)) end++;
                if (end - x >= longRun) for (int k = x; k < end; k++) inThinRun[y * width + k] = true;
                x = end;
            }
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height;)
            {
                if (!ThinColumn(x, y)) { y++; continue; }
                int end = y;
                while (end < height && ThinColumn(x, end)) end++;
                if (end - y >= longRun) for (int k = y; k < end; k++) inThinRun[k * width + x] = true;
                y = end;
            }

        var labels = (int[])src.Clone();
        for (int i = 0; i < labels.Length; i++)
        {
            if (!IsMark(i)) continue;
            if ((hRun[i] >= longRun && vRun[i] <= hairline) || (vRun[i] >= longRun && hRun[i] <= hairline) || inThinRun[i])
                labels[i] = -1;
        }
        return labels;
    }

    /// <summary>
    /// Per cluster: true for a neutral (gray) color with at least two thirds of its pixels removed as hairline
    /// runs. Gridlines and axes are gray; a colored series may legitimately share its color with a long line.
    /// </summary>
    private static bool[] GridlineColors(ClusterResult c, int[] labels)
    {
        var removed = new int[c.Clusters.Count];
        var kept = new int[c.Clusters.Count];
        for (int i = 0; i < labels.Length; i++)
        {
            int l = c.Labels[i];
            if (l < 0 || l == c.BackgroundId) continue;
            if (labels[i] < 0) removed[l]++;
            else kept[l]++;
        }
        return removed.Select((r, l) => r > 0 && r >= 2 * kept[l] && IsNeutral(c.Clusters[l].Color)).ToArray();
    }

    private static bool IsNeutral(Rgb color)
    {
        var lab = ColorSpace.ToLab(color);
        return Math.Sqrt(lab.A * lab.A + lab.B * lab.B) < 10;
    }

    /// <summary>4-connected components of same-label pixels, excluding background and unassigned pixels.</summary>
    private static (List<Component>, int[]) Components(int[] labels, int backgroundId, int width, int height)
    {
        var compOf = new int[labels.Length];
        Array.Fill(compOf, -1);
        var components = new List<Component>();
        var queue = new Queue<int>();
        for (int start = 0; start < labels.Length; start++)
        {
            int label = labels[start];
            if (compOf[start] >= 0 || label < 0 || label == backgroundId) continue;

            int id = components.Count;
            var pixels = new List<PointI>();
            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            compOf[start] = id;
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
            components.Add(new Component(label, new RectI(minX, minY, maxX - minX + 1, maxY - minY + 1), pixels));

            void Visit(int j)
            {
                if (compOf[j] < 0 && labels[j] == label)
                {
                    compOf[j] = id;
                    queue.Enqueue(j);
                }
            }
        }
        return (components, compOf);
    }

    /// <summary>How far each cluster's color is from the background (ΔE00); fringes sit between ink and background.</summary>
    private static double[] InkStrength(ClusterResult c)
    {
        var ink = new double[c.Clusters.Count];
        if (c.BackgroundId < 0) return ink;
        var bg = ColorSpace.ToLab(c.Clusters[c.BackgroundId].Color);
        foreach (var cl in c.Clusters) ink[cl.Id] = DeltaE.Ciede2000(bg, ColorSpace.ToLab(cl.Color));
        return ink;
    }

    /// <summary>True if the component touches another component with stronger ink (it is that one's soft edge).</summary>
    private static bool IsFringe(int id, List<Component> comps, int[] compOf, int width, int height, double[] ink)
    {
        double own = ink[comps[id].Label];
        foreach (var p in comps[id].Pixels)
        {
            int i = p.Y * width + p.X;
            if (Stronger(p.X > 0 ? i - 1 : -1) || Stronger(p.X < width - 1 ? i + 1 : -1) ||
                Stronger(p.Y > 0 ? i - width : -1) || Stronger(p.Y < height - 1 ? i + width : -1))
                return true;
        }
        return false;

        bool Stronger(int j)
        {
            if (j < 0) return false;
            int other = compOf[j];
            return other >= 0 && other != id && ink[comps[other].Label] > own;
        }
    }
}
