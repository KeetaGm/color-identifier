namespace ColorIdentifier.Core.Analysis;

/// <summary>
/// Tuning values for chart analysis, in pixels at 96 DPI. Lengths are multiplied by <see cref="Scale"/>,
/// pixel counts by Scale².
/// </summary>
public sealed record AnalyzerOptions
{
    public double Scale { get; init; } = 1.0;
    public double ClusterDeltaE { get; init; } = 5;
    public int MinSeedPixels { get; init; } = 20;
    public int MinAreaPixels { get; init; } = 30;
    public double MinAreaFill { get; init; } = 0.6;
    public int MinLineLength { get; init; } = 18;
    public int MaxLineThickness { get; init; } = 6;
    /// <summary>1 px lines at least this long are gridlines, axes or borders and get no symbol.</summary>
    public int LongHairlineLength { get; init; } = 60;
    public int LineSpacing { get; init; } = 90;
    public int MinSymbol { get; init; } = 10;
    public int MaxSymbol { get; init; } = 28;

    internal int Len(int v) => Math.Max(1, (int)Math.Round(v * Scale));
    internal int Count(int v) => Math.Max(1, (int)Math.Round(v * Scale * Scale));
}
