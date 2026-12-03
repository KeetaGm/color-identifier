using ColorIdentifier.Core.Naming;
using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.Core.Analysis;

public sealed record AnalysisResult(IReadOnlyList<Placement> Placements, IReadOnlyList<LegendEntry> Legend, bool TooManyColors = false);

/// <summary>Full pipeline: cluster colors → find chart marks → assign symbols → place them.</summary>
public static class ChartAnalyzer
{
    public static AnalysisResult Analyze(PixelImage img, IReadOnlyDictionary<BasicColor, SymbolShape?> map, AnalyzerOptions o)
    {
        var clusters = ColorClusterer.Cluster(img, o);
        if (clusters.TooManyColors) return new AnalysisResult([], [], TooManyColors: true);
        var regions = GlowFilter.Remove(RegionFinder.Find(clusters, img.Width, img.Height, o), clusters, img.Width, img.Height, o);
        var used = regions.Select(r => r.ClusterId).ToHashSet();
        var (marks, legend) = SymbolAssigner.Assign(clusters.Clusters.Where(c => used.Contains(c.Id)), map, o.Language);
        var placements = regions
            .Where(r => marks.ContainsKey(r.ClusterId))
            .SelectMany(r => SymbolPlacer.Place(r, marks[r.ClusterId], o))
            .ToList();
        return new AnalysisResult(placements, legend);
    }
}
