using ColorIdentifier.Core.Colors;
using ColorIdentifier.Core.Naming;

namespace ColorIdentifier.Core.Tests;

public class ColorNamerTests
{
    [Theory]
    // Excel default Office theme colors (spec 7.2)
    [InlineData("#4472C4", BasicColor.Blue)]
    [InlineData("#ED7D31", BasicColor.Orange)]
    [InlineData("#A5A5A5", BasicColor.Gray)]
    [InlineData("#FFC000", BasicColor.Yellow)]
    [InlineData("#5B9BD5", BasicColor.LightBlue)]
    [InlineData("#70AD47", BasicColor.Green)]
    // Obvious colors
    [InlineData("#FF0000", BasicColor.Red)]
    [InlineData("#8B0000", BasicColor.Red)]
    [InlineData("#00FF00", BasicColor.Green)]
    [InlineData("#006400", BasicColor.Green)]
    [InlineData("#0000FF", BasicColor.Blue)]
    [InlineData("#00008B", BasicColor.Blue)]
    [InlineData("#FFFF00", BasicColor.Yellow)]
    [InlineData("#FFA500", BasicColor.Orange)]
    [InlineData("#800080", BasicColor.Purple)]
    [InlineData("#FFC0CB", BasicColor.Pink)]
    [InlineData("#FF69B4", BasicColor.Pink)]
    [InlineData("#8B4513", BasicColor.Brown)]
    [InlineData("#808080", BasicColor.Gray)]
    [InlineData("#87CEEB", BasicColor.LightBlue)]
    [InlineData("#000000", BasicColor.Black)]
    [InlineData("#FFFFFF", BasicColor.White)]
    public void Basic_names(string hex, BasicColor expected)
        => Assert.Equal(expected, ColorNamer.Basic(Rgb.FromHex(hex)));

    [Fact]
    public void Describe_levels()
    {
        var c = Rgb.FromHex("#CD5C5C");
        Assert.Equal("สีแดง", ColorNamer.Describe(c, DetailLevel.Basic));
        Assert.Equal("Indian Red", ColorNamer.Describe(c, DetailLevel.Named));
        Assert.Equal("Indian Red #CD5C5C", ColorNamer.Describe(c, DetailLevel.NamedWithHex));
    }

    [Fact]
    public void Css_nearest_and_dedup()
    {
        Assert.Equal("Indian Red", ColorNamer.CssName(Rgb.FromHex("#CD5C5D")));
        Assert.Equal("Magenta", ColorNamer.CssName(Rgb.FromHex("#FF00FF")));
        Assert.Equal("Cyan", ColorNamer.CssName(Rgb.FromHex("#00FFFF")));
        Assert.Equal("Light Goldenrod Yellow", ColorNamer.CssName(Rgb.FromHex("#FAFAD2")));
    }

    [Fact]
    public void Representative_color_names_back_to_itself()
    {
        foreach (var c in Enum.GetValues<BasicColor>())
            Assert.Equal(c, ColorNamer.Basic(BasicPalette.Representative(c)));
        Assert.Equal(Rgb.FromHex("#FF0000"), BasicPalette.Representative(BasicColor.Red));
    }

    // A color word in a CSS name and the basic colors it may describe.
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

    [Theory]
    [InlineData("#ED7D31")] [InlineData("#4472C4")] [InlineData("#A5A5A5")]
    [InlineData("#FFC000")] [InlineData("#5B9BD5")] [InlineData("#70AD47")]
    [InlineData("#C55A11")] [InlineData("#F4B183")] [InlineData("#843C0C")]
    public void Excel_colors_get_a_name_in_the_same_family_as_level_1(string hex)
    {
        var c = Rgb.FromHex(hex);
        var basic = ColorNamer.Basic(c);
        var name = ColorNamer.CssName(c);
        Assert.Equal(basic, ColorNamer.Basic(CssPalette.Colors.Single(e => e.Name == name).Color));
        foreach (var word in name.Split(' '))
            if (FamilyWords.TryGetValue(word, out var allowed))
                Assert.True(allowed.Contains(basic), $"{hex} is {basic} but named '{name}'");
    }

    [Fact]
    public void Excel_orange_is_not_called_chocolate()
        => Assert.NotEqual("Chocolate", ColorNamer.CssName(Rgb.FromHex("#ED7D31")));

    [Fact]
    public void No_name_contains_a_color_word_that_contradicts_level_1()
    {
        var bad = new List<string>();
        for (int r = 0; r < 256; r += 17)
            for (int g = 0; g < 256; g += 17)
                for (int b = 0; b < 256; b += 17)
                {
                    var c = new Rgb((byte)r, (byte)g, (byte)b);
                    var name = ColorNamer.CssName(c);
                    if (CssPalette.Colors.Any(e => e.Color == c)) continue; // exact standard colors keep their own name
                    var basic = ColorNamer.Basic(c);
                    foreach (var word in name.Split(' '))
                        if (FamilyWords.TryGetValue(word, out var allowed) && !allowed.Contains(basic))
                            bad.Add($"{c.ToHex()} {basic} → {name}");
                }
        Assert.True(bad.Count == 0, $"{bad.Count} contradictions, e.g. {string.Join("; ", bad.Take(8))}");
    }

    [Fact]
    public void Thai_names()
        => Assert.Equal("แดง ส้ม เหลือง เขียว ฟ้า น้ำเงิน ม่วง ชมพู น้ำตาล เทา ดำ ขาว",
            string.Join(" ", Enum.GetValues<BasicColor>().Select(b => b.Thai())));
}
