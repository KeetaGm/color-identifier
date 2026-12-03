using ColorIdentifier.Core.Localization;

namespace ColorIdentifier.Core.Naming;

/// <summary>The 12 basic color names used at detail level 1 and for symbols.</summary>
public enum BasicColor { Red, Orange, Yellow, Green, LightBlue, Blue, Purple, Pink, Brown, Gray, Black, White }

public static class BasicColorNames
{
    private static readonly Dictionary<Language, string[]> Names = Enum.GetValues<Language>()
        .ToDictionary(l => l, l => UiText.For(l).BasicNames.Split('|'));

    /// <summary>The bare name in a language, e.g. "แดง" or "Red".</summary>
    public static string Name(this BasicColor c, Language language) => Names[language][(int)c];

    /// <summary>Thai name without the "สี" prefix, e.g. "แดง".</summary>
    public static string Thai(this BasicColor c) => c.Name(Language.Thai);
}
