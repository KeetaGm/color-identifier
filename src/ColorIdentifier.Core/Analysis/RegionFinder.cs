using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.Core.Analysis;

public enum RegionKind { Area, Line }

public sealed record Region(int ClusterId, RegionKind Kind, RectI Bounds, IReadOnlyList<PointI> Pixels);

/// <summary>
/// Finds connected same-color regions and keeps only chart marks: filled areas (bars, slices, legend swatches)
/// and long thin lines (series lines, legend line samples). Drops long 1 px straight lines (gridlines, axes,
/// borders), anti-aliasing fringes, text and noise.
/// </summary>
public static class RegionFinder
{
    private sealed record Component(int Label, RectI Bounds, List<PointI> Pixels);

    public static IReadOnlyList<Region> Find(ClusterResult c, int width, int height, AnalyzerOptions o)
    {
        var (components, compOf) = Components(c, width, height);
        int hairline = Math.Max(1, (int)Math.Round(o.Scale));
        int minArea = o.Count(o.MinAreaPixels);
        int minLine = o.Len(o.MinLineLength);
        int maxThick = o.Len(o.MaxLineThickness);
        int longHairline = o.Len(o.LongHairlineLength);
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
            if (n >= minArea && (double)n / (w * h) >= o.MinAreaFill)
                result.Add(new Region(comp.Label, RegionKind.Area, comp.Bounds, comp.Pixels));
            else if (Math.Max(w, h) >= minLine && (double)n / Math.Max(w, h) <= maxThick)
                result.Add(new Region(comp.Label, RegionKind.Line, comp.Bounds, comp.Pixels));
        }
        return result;
    }

    /// <summary>4-connected components of same-label pixels, excluding background and unassigned pixels.</summary>
    private static (List<Component>, int[]) Components(ClusterResult c, int width, int height)
    {
        var labels = c.Labels;
        var compOf = new int[labels.Length];
        Array.Fill(compOf, -1);
        var components = new List<Component>();
        var queue = new Queue<int>();
        for (int start = 0; start < labels.Length; start++)
        {
            int label = labels[start];
            if (compOf[start] >= 0 || label < 0 || label == c.BackgroundId) continue;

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
