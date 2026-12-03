using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.Core.Analysis;

public sealed record ColorCluster(int Id, Rgb Color, int PixelCount);

/// <param name="Labels">Cluster id per pixel (row-major); -1 = not assigned (anti-aliasing, noise).</param>
/// <param name="BackgroundId">Id of the cluster covering at least half of the region's border; -1 when none does
/// (e.g. a heatmap filling the whole region), in which case every color is a candidate mark.</param>
/// <param name="TooManyColors">True when the region has more distinct colors than AnalyzerOptions.MaxColors;
/// clustering then stops early and returns no clusters.</param>
public sealed record ClusterResult(IReadOnlyList<ColorCluster> Clusters, int[] Labels, int BackgroundId, bool TooManyColors = false);

/// <summary>Groups pixels into perceptually distinct colors.</summary>
public static class ColorClusterer
{
    public static ClusterResult Cluster(PixelImage img, AnalyzerOptions o)
    {
        var histogram = new Dictionary<Rgb, int>();
        foreach (var p in img.Pixels)
            histogram[p] = histogram.GetValueOrDefault(p) + 1;

        // Seeds: frequent exact colors, most frequent first; near-identical seeds merge into the bigger one.
        int minSeed = o.Count(o.MinSeedPixels);
        var seeds = new List<(Rgb Color, Lab Lab)>();
        foreach (var (color, _) in histogram.Where(kv => kv.Value >= minSeed).OrderByDescending(kv => kv.Value))
        {
            var lab = ColorSpace.ToLab(color);
            if (!seeds.Any(s => DeltaE.Ciede2000(s.Lab, lab) < o.ClusterDeltaE))
                seeds.Add((color, lab));
            if (seeds.Count > o.MaxColors)
                return new ClusterResult([], Enumerable.Repeat(-1, img.Pixels.Length).ToArray(), -1, TooManyColors: true);
        }

        // Every exact color → nearest seed within the threshold, else unassigned.
        var labelOf = new Dictionary<Rgb, int>(histogram.Count);
        foreach (var color in histogram.Keys)
        {
            var lab = ColorSpace.ToLab(color);
            int best = -1;
            double bestD = o.ClusterDeltaE;
            for (int i = 0; i < seeds.Count; i++)
            {
                var d = DeltaE.Ciede2000(seeds[i].Lab, lab);
                if (d < bestD) { bestD = d; best = i; }
            }
            labelOf[color] = best;
        }

        var labels = new int[img.Pixels.Length];
        var counts = new int[seeds.Count];
        for (int i = 0; i < labels.Length; i++)
        {
            var l = labelOf[img.Pixels[i]];
            labels[i] = l;
            if (l >= 0) counts[l]++;
        }

        var clusters = seeds.Select((s, i) => new ColorCluster(i, s.Color, counts[i])).ToList();
        return new ClusterResult(clusters, labels, BorderBackground(labels, img.Width, img.Height, seeds.Count));
    }

    /// <summary>
    /// The background is what surrounds the chart, so it is judged on the region's border rather than by total
    /// area: on a tight drag around a pie the biggest slice can outnumber the background.
    /// </summary>
    private static int BorderBackground(int[] labels, int width, int height, int clusterCount)
    {
        if (clusterCount == 0 || width == 0 || height == 0) return -1;
        var counts = new int[clusterCount];
        int total = 0;
        void Count(int x, int y)
        {
            total++;
            int l = labels[y * width + x];
            if (l >= 0) counts[l]++;
        }
        for (int x = 0; x < width; x++) { Count(x, 0); if (height > 1) Count(x, height - 1); }
        for (int y = 1; y < height - 1; y++) { Count(0, y); if (width > 1) Count(width - 1, y); }
        int best = Array.IndexOf(counts, counts.Max());
        return counts[best] * 2 >= total ? best : -1;
    }
}
