using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.Core.Analysis;

/// <summary>
/// Removes glow / soft-shadow halos around series lines. A halo is a color that is a blend of a line's color
/// with a color it touches (what the glow fades into: the chart background or the next, fainter glow band)
/// and whose pixels nearly all lie within <see cref="AnalyzerOptions.GlowRadius"/> of that line. Only lines can have halos: bars and other areas,
/// such as stacked shades of one color, are never treated as glow.
/// </summary>
internal static class GlowFilter
{
    private const double MinBlend = 0.02, MaxBlend = 0.95; // share of the line color in the halo color
    private const double MaxResidual = 14;                  // RGB distance from the blend line
    private const double MinContrast = 40;                  // line and background must differ this much (RGB)
    private const double NearShare = 0.85;                  // share of halo pixels that must hug the line
    private const double MinTouchShare = 0.10;              // a "behind" color must be this much of the halo's border

    public static IReadOnlyList<Region> Remove(IReadOnlyList<Region> regions, ClusterResult c, int width, int height, AnalyzerOptions o)
    {
        var colorOf = c.Clusters.ToDictionary(k => k.Id, k => k.Color);
        var lineIds = regions.Where(r => r.Kind == RegionKind.Line).Select(r => r.ClusterId).Distinct().ToList();
        if (lineIds.Count == 0) return regions;
        int radius = o.Len(o.GlowRadius);
        var nearLine = new Dictionary<int, bool[]>();
        var glow = new HashSet<int>();

        foreach (var group in regions.GroupBy(r => r.ClusterId))
        {
            var color = colorOf[group.Key];
            var touching = Touching(group.SelectMany(r => r.Pixels), group.Key, c.Labels, width, height);
            foreach (var lineId in lineIds)
            {
                if (lineId == group.Key) continue;
                var line = colorOf[lineId];
                bool isBlend = touching.Any(b => b != lineId && IsBlend(color, line, colorOf[b]));
                if (!isBlend) continue;

                if (!nearLine.TryGetValue(lineId, out var near))
                    nearLine[lineId] = near = Near(regions.Where(r => r.ClusterId == lineId && r.Kind == RegionKind.Line),
                        width, height, radius);
                int total = 0, inside = 0;
                foreach (var p in group.SelectMany(r => r.Pixels))
                {
                    total++;
                    if (near[p.Y * width + p.X]) inside++;
                }
                if (inside >= NearShare * total) { glow.Add(group.Key); break; }
            }
        }
        return glow.Count == 0 ? regions : regions.Where(r => !glow.Contains(r.ClusterId)).ToList();
    }

    /// <summary>Clusters that make up at least <see cref="MinTouchShare"/> of what borders these pixels.</summary>
    private static List<int> Touching(IEnumerable<PointI> pixels, int own, int[] labels, int width, int height)
    {
        var counts = new Dictionary<int, int>();
        int total = 0;
        void Count(int j)
        {
            int l = labels[j];
            if (l < 0 || l == own) return;
            counts[l] = counts.GetValueOrDefault(l) + 1;
            total++;
        }
        foreach (var p in pixels)
        {
            int i = p.Y * width + p.X;
            if (p.X > 0) Count(i - 1);
            if (p.X < width - 1) Count(i + 1);
            if (p.Y > 0) Count(i - width);
            if (p.Y < height - 1) Count(i + width);
        }
        return counts.Where(kv => kv.Value >= MinTouchShare * total).Select(kv => kv.Key).ToList();
    }

    /// <summary>True if <paramref name="c"/> ≈ t·line + (1−t)·behind for some t strictly between the two.</summary>
    private static bool IsBlend(Rgb c, Rgb line, Rgb behind)
    {
        double dr = line.R - behind.R, dg = line.G - behind.G, db = line.B - behind.B;
        double len2 = dr * dr + dg * dg + db * db;
        if (len2 < MinContrast * MinContrast) return false;
        double cr = c.R - behind.R, cg = c.G - behind.G, cb = c.B - behind.B;
        double t = (cr * dr + cg * dg + cb * db) / len2;
        if (t < MinBlend || t > MaxBlend) return false;
        double er = cr - t * dr, eg = cg - t * dg, eb = cb - t * db;
        return Math.Sqrt(er * er + eg * eg + eb * eb) <= MaxResidual;
    }

    /// <summary>Pixels within <paramref name="radius"/> (chessboard distance) of the given regions' pixels.</summary>
    private static bool[] Near(IEnumerable<Region> sources, int width, int height, int radius)
    {
        var dist = new int[width * height];
        Array.Fill(dist, -1);
        var queue = new Queue<int>();
        foreach (var p in sources.SelectMany(r => r.Pixels))
        {
            int i = p.Y * width + p.X;
            if (dist[i] < 0) { dist[i] = 0; queue.Enqueue(i); }
        }
        while (queue.Count > 0)
        {
            int i = queue.Dequeue();
            if (dist[i] == radius) continue;
            int x = i % width, y = i / width;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    int j = ny * width + nx;
                    if (dist[j] >= 0) continue;
                    dist[j] = dist[i] + 1;
                    queue.Enqueue(j);
                }
        }
        return Array.ConvertAll(dist, d => d >= 0);
    }
}
