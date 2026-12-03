namespace ColorIdentifier.Core.Analysis;

/// <summary>Lets the user take back marks the analysis put somewhere they don't want.</summary>
public static class MarkRemoval
{
    /// <summary>Removes every mark of one color and its legend row.</summary>
    public static AnalysisResult RemoveColor(AnalysisResult r, Symbols.SymbolMark mark) => r with
    {
        Placements = r.Placements.Where(p => p.Mark != mark).ToList(),
        Legend = r.Legend.Where(l => l.Mark != mark).ToList(),
    };

    /// <summary>
    /// Removes the mark under <paramref name="point"/> (region coordinates): the nearest one whose symbol,
    /// widened by <paramref name="slack"/> px, contains the point. Its legend row goes too once no mark of that
    /// color is left. Returns null when the point is on no mark.
    /// </summary>
    public static AnalysisResult? RemoveAt(AnalysisResult r, PointI point, int slack)
    {
        Placement? hit = null;
        double best = double.MaxValue;
        foreach (var p in r.Placements)
        {
            double dx = p.Center.X - point.X, dy = p.Center.Y - point.Y;
            double d = Math.Sqrt(dx * dx + dy * dy);
            if (d <= p.Size / 2.0 + slack && d < best) { best = d; hit = p; }
        }
        if (hit is null) return null;

        var placements = r.Placements.Where(p => !ReferenceEquals(p, hit)).ToList();
        var legend = r.Legend.Where(l => placements.Any(p => p.Mark == l.Mark)).ToList();
        return r with { Placements = placements, Legend = legend };
    }
}
