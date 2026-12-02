using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.Core.Naming;

/// <summary>Reference points (light / mid / dark) for each basic color.</summary>
public static class BasicPalette
{
    public static readonly IReadOnlyList<(BasicColor Name, Rgb Color)> Points = Build();

    private static IReadOnlyList<(BasicColor, Rgb)> Build()
    {
        var table = new (BasicColor, string[])[]
        {
            (BasicColor.Red, ["#FF0000", "#C00000", "#8B0000", "#DC143C", "#B22222", "#CD5C5C", "#E04040"]),
            (BasicColor.Orange, ["#FFA500", "#FF8C00", "#ED7D31", "#FF7F50", "#F4B183", "#C55A11"]),
            (BasicColor.Yellow, ["#FFFF00", "#FFD700", "#FFC000", "#FFE699", "#FFFF99", "#BF9000"]),
            (BasicColor.Green, ["#00FF00", "#008000", "#006400", "#70AD47", "#228B22", "#90EE90", "#32CD32", "#548235", "#A9D18E"]),
            (BasicColor.LightBlue, ["#87CEEB", "#5B9BD5", "#00BFFF", "#ADD8E6", "#9DC3E6", "#00FFFF", "#1E90FF"]),
            (BasicColor.Blue, ["#0000FF", "#00008B", "#000080", "#4472C4", "#4169E1", "#1F3864", "#2F5597", "#0070C0"]),
            (BasicColor.Purple, ["#800080", "#7030A0", "#9370DB", "#8A2BE2", "#4B0082", "#B4A7D6"]),
            (BasicColor.Pink, ["#FFC0CB", "#FF69B4", "#FF1493", "#FFB6C1", "#FF00FF", "#C71585"]),
            (BasicColor.Brown, ["#8B4513", "#A0522D", "#7B3F00", "#D2691E", "#843C0C", "#5C4033", "#C4A484"]),
            (BasicColor.Gray, ["#808080", "#A5A5A5", "#BFBFBF", "#595959", "#696969"]),
            (BasicColor.Black, ["#000000", "#1A1A1A", "#262626"]),
            (BasicColor.White, ["#FFFFFF", "#F2F2F2", "#FAFAFA"]),
        };
        return table.SelectMany(t => t.Item2.Select(h => (t.Item1, Rgb.FromHex(h)))).ToArray();
    }

    /// <summary>The first (most typical) reference color of a basic color, used for swatches.</summary>
    public static Rgb Representative(BasicColor c) => Points.First(p => p.Name == c).Color;

}
