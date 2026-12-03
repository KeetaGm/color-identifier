using ColorIdentifier.Core.Localization;

namespace ColorIdentifier.App;

/// <summary>The text set for the current language, for places that have no settings at hand (e.g. crash dialog).</summary>
public static class AppText
{
    public static UiText Current { get; set; } = UiText.Thai;
}
