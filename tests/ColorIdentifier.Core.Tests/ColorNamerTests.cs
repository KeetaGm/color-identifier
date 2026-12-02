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

    [Fact]
    public void Thai_names()
        => Assert.Equal("แดง ส้ม เหลือง เขียว ฟ้า น้ำเงิน ม่วง ชมพู น้ำตาล เทา ดำ ขาว",
            string.Join(" ", Enum.GetValues<BasicColor>().Select(b => b.Thai())));
}
