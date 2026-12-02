using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.Core.Tests;

public class ColorSpaceTests
{
    [Fact]
    public void Hex_roundtrip()
    {
        Assert.Equal("#CD5C5C", new Rgb(205, 92, 92).ToHex());
        Assert.Equal(new Rgb(205, 92, 92), Rgb.FromHex("cd5c5c"));
        Assert.Equal(new Rgb(205, 92, 92), Rgb.FromHex("#CD5C5C"));
        Assert.Throws<FormatException>(() => Rgb.FromHex("#12"));
    }
}
