using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.Core.Naming;

/// <summary>Finds the perceptually nearest color name (CIEDE2000).</summary>
public static class ColorNamer
{
    private static readonly (BasicColor Name, Lab Lab)[] BasicLabs =
        BasicPalette.Points.Select(p => (p.Name, ColorSpace.ToLab(p.Color))).ToArray();

    private static readonly (string Name, Lab Lab)[] CssLabs =
        CssPalette.Colors.Select(p => (p.Name, ColorSpace.ToLab(p.Color))).ToArray();

    public static BasicColor Basic(Rgb c) => Nearest(BasicLabs, ColorSpace.ToLab(c));

    public static string CssName(Rgb c) => Nearest(CssLabs, ColorSpace.ToLab(c));

    public static string Describe(Rgb c, DetailLevel level) => level switch
    {
        DetailLevel.Basic => "สี" + Basic(c).Thai(),
        DetailLevel.Named => CssName(c),
        _ => $"{CssName(c)} {c.ToHex()}",
    };

    private static T Nearest<T>((T Name, Lab Lab)[] table, Lab target)
    {
        var best = table[0].Name;
        var bestD = double.MaxValue;
        foreach (var (name, lab) in table)
        {
            var d = DeltaE.Ciede2000(target, lab);
            if (d < bestD) { bestD = d; best = name; }
        }
        return best;
    }
}
