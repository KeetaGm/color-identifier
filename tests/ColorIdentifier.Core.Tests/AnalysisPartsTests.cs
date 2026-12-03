using ColorIdentifier.Core.Analysis;
using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.Core.Tests;

public class AnalysisPartsTests
{
    [Fact]
    public void Coordinate_map_handles_negative_origin()
        => Assert.Equal(new PointI(100, 50),
            CoordinateMap.ToImage(new PointI(-1820, 50), new RectI(-1920, 0, 3840, 1080)));

    [Fact]
    public void Clusterer_finds_background_and_merges_near_shades()
    {
        var img = TestImage.Blank(200, 100, Rgb.FromHex("#FFFFFF"))
            .FillRect(10, 10, 40, 40, Rgb.FromHex("#4472C4"))
            .FillRect(60, 10, 40, 40, Rgb.FromHex("#4573C5"))   // barely different → same cluster
            .FillRect(110, 10, 40, 40, Rgb.FromHex("#ED7D31")).Build();
        var r = ColorClusterer.Cluster(img, new AnalyzerOptions());
        Assert.Equal(Rgb.FromHex("#FFFFFF"), r.Clusters.Single(c => c.Id == r.BackgroundId).Color);
        Assert.Equal(3, r.Clusters.Count);
    }

    [Fact]
    public void RegionFinder_keeps_areas_and_lines_drops_text_and_gridlines()
    {
        var img = TestImage.Blank(400, 200, Rgb.FromHex("#FFFFFF"))
            .Line(0, 100, 399, 100, 1, Rgb.FromHex("#D9D9D9"))       // 1 px gridline
            .FillRect(20, 20, 30, 60, Rgb.FromHex("#4472C4"))         // bar
            .FillRect(20, 150, 7, 7, Rgb.FromHex("#ED7D31"))          // legend swatch
            .Line(100, 180, 380, 20, 3, Rgb.FromHex("#70AD47"))       // series line
            .Text(200, 150, 6, Rgb.FromHex("#595959"), 1.0).Build();  // text
        var regions = RegionFinder.Find(ColorClusterer.Cluster(img, new()), 400, 200, new());
        Assert.Equal(2, regions.Count(r => r.Kind == RegionKind.Area));
        Assert.Single(regions, r => r.Kind == RegionKind.Line);
    }

    [Fact]
    public void ChangeDetector_threshold()
    {
        var a = TestImage.Blank(100, 100, new Rgb(255, 255, 255)).Build();
        var small = TestImage.Blank(100, 100, new Rgb(255, 255, 255)).FillRect(0, 0, 10, 10, new Rgb(0, 0, 0)).Build(); // ~1%
        var big = TestImage.Blank(100, 100, new Rgb(255, 255, 255)).FillRect(0, 0, 30, 30, new Rgb(0, 0, 0)).Build();   // ~9%
        Assert.False(ChangeDetector.HasChanged(a, a));
        Assert.False(ChangeDetector.HasChanged(a, small));
        Assert.True(ChangeDetector.HasChanged(a, big));
    }

    [Fact]
    public void ChangeDetector_on_samples_matches_full_images()
    {
        var a = TestImage.Blank(100, 100, new Rgb(255, 255, 255)).Build();
        var small = TestImage.Blank(100, 100, new Rgb(255, 255, 255)).FillRect(0, 0, 10, 10, new Rgb(0, 0, 0)).Build();
        var big = TestImage.Blank(100, 100, new Rgb(255, 255, 255)).FillRect(0, 0, 30, 30, new Rgb(0, 0, 0)).Build();
        var sa = ChangeDetector.Sample(a);
        Assert.Equal(25 * 25, sa.Length);
        Assert.False(ChangeDetector.HasChanged(sa, ChangeDetector.Sample(small)));
        Assert.True(ChangeDetector.HasChanged(sa, ChangeDetector.Sample(big)));
        Assert.True(ChangeDetector.HasChanged(sa, ChangeDetector.Sample(TestImage.Blank(90, 100, new Rgb(255, 255, 255)).Build())));
    }

    [Fact]
    public void Legend_goes_outside_right_then_left_then_inside()
    {
        var screen = new RectI(0, 0, 1920, 1080);
        Assert.Equal(new PointI(908, 100), LegendLayout.Place(new RectI(100, 100, 800, 400), 150, 100, screen));
        Assert.Equal(new PointI(1462, 100), LegendLayout.Place(new RectI(1620, 100, 300, 400), 150, 100, screen));
        Assert.Equal(new PointI(1762, 8), LegendLayout.Place(new RectI(0, 0, 1920, 1080), 150, 100, screen));
    }
}
