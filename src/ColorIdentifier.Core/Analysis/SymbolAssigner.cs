using ColorIdentifier.Core.Colors;
using ColorIdentifier.Core.Localization;
using ColorIdentifier.Core.Naming;
using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.Core.Analysis;

public sealed record LegendEntry(SymbolMark Mark, Rgb Color, string Label);

/// <summary>
/// Gives each color cluster the user's symbol for its basic color. Several shades of one basic color are
/// ordered dark → light: 1st filled, 2nd outlined, 3rd+ outlined with a number.
/// </summary>
public static class SymbolAssigner
{
    public static (IReadOnlyDictionary<int, SymbolMark> Marks, IReadOnlyList<LegendEntry> Legend) Assign(
        IEnumerable<ColorCluster> clusters, IReadOnlyDictionary<BasicColor, SymbolShape?> map,
        Language language = Language.Thai)
    {
        var marks = new Dictionary<int, SymbolMark>();
        var legend = new List<LegendEntry>();
        var groups = clusters
            .Select(c => (Cluster: c, Basic: ColorNamer.Basic(c.Color), L: ColorSpace.ToLab(c.Color).L))
            .Where(x => map.TryGetValue(x.Basic, out var shape) && shape is not null)
            .GroupBy(x => x.Basic)
            .OrderBy(g => g.Key);

        foreach (var g in groups)
        {
            var shape = map[g.Key]!.Value;
            int k = 0;
            foreach (var x in g.OrderBy(x => x.L))
            {
                k++;
                var mark = k switch
                {
                    1 => new SymbolMark(shape, true, null),
                    2 => new SymbolMark(shape, false, null),
                    _ => new SymbolMark(shape, false, k),
                };
                marks[x.Cluster.Id] = mark;
                var name = g.Key.Name(language);
                var label = k == 1 ? name : UiText.For(language).ShadeLabel(name, k.ToString());
                legend.Add(new LegendEntry(mark, x.Cluster.Color, label));
            }
        }
        return (marks, legend);
    }
}
