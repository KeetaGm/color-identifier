using ColorIdentifier.Core.Colors;
using ColorIdentifier.Core.Localization;

namespace ColorIdentifier.Core.Naming;

/// <summary>Finds the perceptually nearest color name (CIEDE2000).</summary>
public static class ColorNamer
{
    private static readonly (BasicColor Name, Lab Lab)[] BasicLabs =
        BasicPalette.Points.Select(p => (p.Name, ColorSpace.ToLab(p.Color))).ToArray();

    /// <summary>
    /// Color words that appear in CSS names and the basic colors each may describe. A name containing a word
    /// is never given to a color of another family: a color-blind reader takes "Chocolate" or "Sandy Brown"
    /// at its word, so an orange must not get one.
    /// </summary>
    private static readonly Dictionary<string, BasicColor[]> FamilyWords = new()
    {
        ["Red"] = [BasicColor.Red, BasicColor.Pink],
        ["Orange"] = [BasicColor.Orange],
        ["Yellow"] = [BasicColor.Yellow],
        ["Green"] = [BasicColor.Green],
        ["Blue"] = [BasicColor.Blue, BasicColor.LightBlue],
        ["Cyan"] = [BasicColor.LightBlue],
        ["Purple"] = [BasicColor.Purple],
        ["Violet"] = [BasicColor.Purple, BasicColor.Pink],
        ["Magenta"] = [BasicColor.Pink, BasicColor.Purple],
        ["Pink"] = [BasicColor.Pink],
        ["Brown"] = [BasicColor.Brown],
        ["Chocolate"] = [BasicColor.Brown],
        ["Gray"] = [BasicColor.Gray],
        ["White"] = [BasicColor.White],
        ["Black"] = [BasicColor.Black],
    };

    private static readonly (string Name, Rgb Color, Lab Lab, BasicColor Family)[] Css =
        CssPalette.Colors.Select(p => (p.Name, p.Color, ColorSpace.ToLab(p.Color), Basic(p.Color))).ToArray();

    public static BasicColor Basic(Rgb c) => Nearest(BasicLabs, ColorSpace.ToLab(c));

    /// <summary>
    /// A standard color keeps its own name. Any other color gets the nearest name from its own level-1 family
    /// whose words don't name another color, so levels 1 and 2 never disagree.
    /// </summary>
    public static string CssName(Rgb c)
    {
        foreach (var e in Css)
            if (e.Color == c) return e.Name;

        var lab = ColorSpace.ToLab(c);
        var family = Basic(c);
        var sameFamily = Css.Where(e => e.Family == family && Fits(e.Name, family)).Select(e => (e.Name, e.Lab)).ToArray();
        if (sameFamily.Length > 0) return Nearest(sameFamily, lab);
        var notContradicting = Css.Where(e => Fits(e.Name, family)).Select(e => (e.Name, e.Lab)).ToArray();
        return Nearest(notContradicting.Length > 0 ? notContradicting : Css.Select(e => (e.Name, e.Lab)).ToArray(), lab);
    }

    public static string Describe(Rgb c, DetailLevel level, Language language = Language.Thai) => level switch
    {
        DetailLevel.Basic => UiText.For(language).ColorPhrase(Basic(c).Name(language)),
        DetailLevel.Named => CssName(c),
        _ => $"{CssName(c)} {c.ToHex()}",
    };

    /// <summary>True when no word of <paramref name="name"/> names a color outside <paramref name="family"/>.</summary>
    private static bool Fits(string name, BasicColor family) =>
        name.Split(' ').All(w => !FamilyWords.TryGetValue(w, out var allowed) || allowed.Contains(family));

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
