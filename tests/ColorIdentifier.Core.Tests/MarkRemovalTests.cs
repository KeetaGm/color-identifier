using ColorIdentifier.Core.Analysis;
using ColorIdentifier.Core.Colors;
using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.Core.Tests;

public class MarkRemovalTests
{
    private static readonly SymbolMark Diamond = new(SymbolShape.Diamond, true, null);
    private static readonly SymbolMark Plus = new(SymbolShape.Plus, true, null);
    private static readonly SymbolMark PlusOutline = new(SymbolShape.Plus, false, null);

    private static AnalysisResult Sample() => new(
        [
            new Placement(new PointI(100, 100), 20, Diamond),
            new Placement(new PointI(200, 100), 20, Diamond),
            new Placement(new PointI(300, 100), 20, Plus),
            new Placement(new PointI(400, 50), 12, PlusOutline),
            new Placement(new PointI(450, 300), 12, PlusOutline),
        ],
        [
            new LegendEntry(Diamond, Rgb.FromHex("#ED7D31"), "ส้ม"),
            new LegendEntry(Plus, Rgb.FromHex("#A5A5A5"), "เทา"),
            new LegendEntry(PlusOutline, Rgb.FromHex("#D0D0D0"), "เทา เฉด 2"),
        ]);

    [Fact]
    public void Removing_a_color_drops_all_its_marks_and_its_legend_row()
    {
        var r = MarkRemoval.RemoveColor(Sample(), PlusOutline);
        Assert.DoesNotContain(r.Placements, p => p.Mark == PlusOutline);
        Assert.Equal(3, r.Placements.Count);
        Assert.Equal(new[] { "ส้ม", "เทา" }, r.Legend.Select(l => l.Label));
    }

    [Fact]
    public void Clicking_on_a_mark_removes_only_that_mark()
    {
        var r = MarkRemoval.RemoveAt(Sample(), new PointI(205, 96), slack: 3);
        Assert.NotNull(r);
        Assert.Equal(4, r!.Placements.Count);
        Assert.DoesNotContain(r.Placements, p => p.Center == new PointI(200, 100));
        Assert.Contains(r.Placements, p => p.Center == new PointI(100, 100));
        Assert.Equal(3, r.Legend.Count);   // the other diamond is still there
    }

    [Fact]
    public void Clicking_beside_every_mark_removes_nothing()
        => Assert.Null(MarkRemoval.RemoveAt(Sample(), new PointI(150, 100), slack: 3));

    [Fact]
    public void Removing_the_last_mark_of_a_color_drops_its_legend_row()
    {
        var r = MarkRemoval.RemoveAt(Sample(), new PointI(300, 100), slack: 3)!;
        Assert.DoesNotContain(r.Legend, l => l.Mark == Plus);
        Assert.Equal(2, r.Legend.Count);
    }

    [Fact]
    public void When_marks_overlap_the_nearest_one_is_removed()
    {
        var crowded = new AnalysisResult(
            [new Placement(new PointI(100, 100), 20, Diamond), new Placement(new PointI(108, 100), 20, Plus)],
            [new LegendEntry(Diamond, Rgb.FromHex("#ED7D31"), "ส้ม"), new LegendEntry(Plus, Rgb.FromHex("#A5A5A5"), "เทา")]);
        var r = MarkRemoval.RemoveAt(crowded, new PointI(107, 100), slack: 3)!;
        Assert.Equal(Diamond, Assert.Single(r.Placements).Mark);
    }
}
