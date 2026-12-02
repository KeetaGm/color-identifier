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

    [Theory]
    [InlineData(255, 255, 255, 100.0, 0.0, 0.0)]
    [InlineData(255, 0, 0, 53.24, 80.09, 67.20)]
    [InlineData(0, 0, 0, 0.0, 0.0, 0.0)]
    public void ToLab_matches_reference(byte r, byte g, byte b, double l, double a, double bb)
    {
        var lab = ColorSpace.ToLab(new Rgb(r, g, b));
        Assert.Equal(l, lab.L, 1);
        Assert.Equal(a, lab.A, 1);
        Assert.Equal(bb, lab.B, 1);
    }

    // Reference values from Sharma, Wu, Dalal (2005).
    [Theory]
    [InlineData(50, 2.6772, -79.7751, 50, 0, -82.7485, 2.0425)]
    [InlineData(50, 2.8361, -74.0200, 50, 0, -82.7485, 3.4412)]
    [InlineData(50, 0, 0, 50, -1, 2, 2.3669)]
    [InlineData(50, 2.5, 0, 73, 25, -18, 27.1492)]
    [InlineData(60.2574, -34.0099, 36.2677, 60.4626, -34.1751, 39.4387, 1.2644)]
    public void Ciede2000_matches_sharma(double l1, double a1, double b1, double l2, double a2, double b2, double expected)
        => Assert.Equal(expected, DeltaE.Ciede2000(new Lab(l1, a1, b1), new Lab(l2, a2, b2)), 4);
}
