using ColorIdentifier.Core.Analysis;
using ColorIdentifier.Core.Colors;
using ColorIdentifier.Core.Naming;
using ColorIdentifier.Core.Settings;
using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.Core.Tests;

public class ChartAnalyzerTests
{
    private static readonly Rgb Blue = Rgb.FromHex("#4472C4"), Orange = Rgb.FromHex("#ED7D31"), Gray = Rgb.FromHex("#A5A5A5");

    private static IEnumerable<Placement> PlacementsIn(AnalysisResult r, RectI rect) =>
        r.Placements.Where(p => rect.Contains(p.Center));

    private static int S(double v, double s) => (int)(v * s);

    private static PixelImage ExcelBarChart(double s) => TestImage.Blank(S(600, s), S(400, s), new Rgb(255, 255, 255))
        .Line(0, S(300, s), S(599, s), S(300, s), 1, Rgb.FromHex("#D9D9D9"))
        .FillRect(S(50, s), S(100, s), S(30, s), S(200, s), Blue)
        .FillRect(S(90, s), S(150, s), S(30, s), S(150, s), Orange)
        .FillRect(S(130, s), S(200, s), S(30, s), S(100, s), Gray)
        .FillRect(S(300, s), S(350, s), S(7, s), S(7, s), Blue)
        .FillRect(S(360, s), S(350, s), S(7, s), S(7, s), Orange)
        .FillRect(S(420, s), S(350, s), S(7, s), S(7, s), Gray)
        .Text(S(50, s), S(320, s), 12, Rgb.FromHex("#595959"), s)
        .Text(S(200, s), S(20, s), 10, Rgb.FromHex("#595959"), s * 1.4).Build();

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    public void Bar_chart_bars_and_legend_share_marks_and_text_is_ignored(double s)
    {
        var r = ChartAnalyzer.Analyze(ExcelBarChart(s), AppSettings.CreateDefault().Symbols, new AnalyzerOptions { Scale = s });
        var bar = PlacementsIn(r, new RectI(S(50, s), S(100, s), S(30, s), S(200, s))).Single().Mark;
        var key = PlacementsIn(r, new RectI(S(300, s), S(350, s), S(7, s), S(7, s))).Single().Mark;
        Assert.Equal(bar, key);
        Assert.Equal(new SymbolMark(SymbolShape.Circle, true, null), bar);   // blue = filled circle
        Assert.Equal(3, r.Legend.Count);
        Assert.Empty(PlacementsIn(r, new RectI(0, S(315, s), S(600, s), S(30, s))));   // axis-label row
        Assert.Empty(PlacementsIn(r, new RectI(0, 0, S(600, s), S(60, s))));           // chart title
        Assert.Empty(r.Placements.Where(p => p.Center.Y == S(300, s)));                 // gridline
    }

    [Fact]
    public void Same_family_shades_get_distinct_marks_dark_first()
    {
        var img = TestImage.Blank(500, 200, new Rgb(255, 255, 255))
            .FillRect(20, 20, 60, 100, Rgb.FromHex("#1F3864"))
            .FillRect(100, 20, 60, 100, Rgb.FromHex("#2F5597"))
            .FillRect(180, 20, 60, 100, Rgb.FromHex("#4472C4")).Build();
        var r = ChartAnalyzer.Analyze(img, AppSettings.CreateDefault().Symbols, new());
        var marks = r.Placements.Select(p => p.Mark).Distinct().ToList();
        Assert.Equal(3, marks.Count);
        Assert.Contains(new SymbolMark(SymbolShape.Circle, true, null), marks);
        Assert.Contains(new SymbolMark(SymbolShape.Circle, false, null), marks);
        Assert.Contains(new SymbolMark(SymbolShape.Circle, false, 3), marks);
        Assert.Equal(new[] { "น้ำเงิน", "น้ำเงิน เฉด 2", "น้ำเงิน เฉด 3" }, r.Legend.Select(l => l.Label));
    }

    [Fact]
    public void Line_chart_lines_get_repeated_marks_and_legend_segments_one()
    {
        var img = TestImage.Blank(600, 400, new Rgb(255, 255, 255))
            .Line(20, 300, 580, 60, 3, Blue).Line(20, 60, 580, 300, 3, Orange)
            .FillRect(200, 370, 20, 3, Blue).FillRect(300, 370, 20, 3, Orange).Build();
        var r = ChartAnalyzer.Analyze(img, AppSettings.CreateDefault().Symbols, new());
        Assert.True(r.Placements.Count(p => p.Mark.Shape == SymbolShape.Circle) >= 4);   // ≥3 on the line + 1 in legend
        Assert.Single(PlacementsIn(r, new RectI(195, 365, 30, 13)));
    }

    [Fact]
    public void Antialiased_legend_line_with_1px_core_gets_a_mark_but_long_hairlines_do_not()
    {
        // Pixel rows copied from an anti-aliased 2.25 px legend sample: blend / solid core / blend.
        var navy = Rgb.FromHex("#1F3864");
        var img = TestImage.Blank(400, 200, new Rgb(255, 255, 255))
            .Line(0, 50, 399, 50, 1, Rgb.FromHex("#D9D9D9"))      // long gridline
            .Line(0, 150, 399, 150, 1, navy)                        // long 1 px line in a series color (axis/border)
            .FillRect(100, 99, 21, 1, Rgb.FromHex("#8F9BB1"))
            .FillRect(100, 100, 21, 1, navy)
            .FillRect(100, 101, 21, 1, Rgb.FromHex("#576A8B"))
            .Build();
        var r = ChartAnalyzer.Analyze(img, AppSettings.CreateDefault().Symbols, new());
        var mark = Assert.Single(r.Placements);
        Assert.Equal(new SymbolMark(SymbolShape.Circle, true, null), mark.Mark);
        Assert.InRange(mark.Center.X, 100, 120);
        Assert.InRange(mark.Center.Y, 98, 102);
    }

    private static readonly Rgb Yellow = Rgb.FromHex("#FFC000");

    [Theory]
    [InlineData(1.0, 0.0)]   // pie
    [InlineData(1.0, 0.5)]   // donut
    [InlineData(1.5, 0.0)]
    [InlineData(1.5, 0.5)]
    public void Every_pie_or_donut_slice_and_its_legend_swatch_get_the_same_mark(double s, double hole)
    {
        // Excel default pie: 50 / 25 / 15 / 10 %, starting at 12 o'clock.
        var colors = new[] { Blue, Orange, Gray, Yellow };
        var sweeps = new[] { 180.0, 90.0, 54.0, 36.0 };
        var img = TestImage.Blank(S(600, s), S(400, s), new Rgb(255, 255, 255));
        double start = -90, r = 150 * s;
        for (int i = 0; i < 4; i++)
        {
            img.FillWedge(S(200, s), S(200, s), r, start, sweeps[i], colors[i], r * hole);
            start += sweeps[i];
            img.FillRect(S(420, s), S(120 + 40 * i, s), S(7, s), S(7, s), colors[i]);
        }
        var result = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new AnalyzerOptions { Scale = s });
        Assert.Equal(4, result.Legend.Count);
        for (int i = 0; i < 4; i++)
        {
            var swatch = PlacementsIn(result, new RectI(S(420, s), S(120 + 40 * i, s), S(7, s), S(7, s))).Single().Mark;
            var inPie = PlacementsIn(result, new RectI(S(50, s), S(50, s), S(300, s), S(300, s))).Count(p => p.Mark == swatch);
            Assert.True(inPie >= 1, $"slice {i} has no mark matching its legend swatch");
        }
    }

    [Fact]
    public void Gray_outline_and_grid_get_no_marks()
    {
        // A chart-area border and, separately, a connected plot grid (both in shades named Gray).
        var img = TestImage.Blank(600, 400, new Rgb(255, 255, 255))
            .Outline(10, 10, 580, 380, Rgb.FromHex("#BFBFBF"));
        foreach (var y in new[] { 100, 200, 300 }) img.Line(160, y, 540, y, 1, Rgb.FromHex("#A6A6A6"));
        foreach (var x in new[] { 250, 350, 450 }) img.Line(x, 60, x, 340, 1, Rgb.FromHex("#A6A6A6"));
        img.FillRect(60, 120, 40, 260, Blue);
        var r = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new());
        Assert.All(r.Placements, p => Assert.Equal(SymbolShape.Circle, p.Mark.Shape));
        Assert.Single(r.Placements);
    }

    [Fact]
    public void Photo_like_region_is_reported_as_too_many_colors_quickly()
    {
        var img = TestImage.Blank(400, 300, new Rgb(255, 255, 255));
        var rnd = new Random(42);
        for (int by = 0; by < 30; by++)
            for (int bx = 0; bx < 40; bx++)
                img.FillRect(bx * 10, by * 10, 10, 10, new Rgb((byte)rnd.Next(256), (byte)rnd.Next(256), (byte)rnd.Next(256)));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var r = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new());
        Assert.True(r.TooManyColors);
        Assert.Empty(r.Placements);
        Assert.True(sw.ElapsedMilliseconds < 2000, $"took {sw.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void Tight_drag_around_a_pie_keeps_its_largest_slice()
    {
        var colors = new[] { Blue, Orange, Gray, Yellow };
        var sweeps = new[] { 180.0, 90.0, 54.0, 36.0 };
        var img = TestImage.Blank(310, 310, new Rgb(255, 255, 255));
        double start = -90;
        for (int i = 0; i < 4; i++) { img.FillWedge(155, 155, 150, start, sweeps[i], colors[i]); start += sweeps[i]; }
        var r = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new());
        Assert.Equal(4, r.Legend.Count);
        Assert.Contains(r.Placements, p => p.Mark == new SymbolMark(SymbolShape.Circle, true, null));
    }

    [Fact]
    public void Region_without_a_background_marks_every_color()
    {
        var img = TestImage.Blank(200, 200, Blue)
            .FillRect(100, 0, 100, 100, Orange).FillRect(0, 100, 100, 100, Gray).FillRect(100, 100, 100, 100, Yellow);
        var r = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new());
        Assert.Equal(4, r.Legend.Count);
        Assert.Equal(4, r.Placements.Count);
    }

    [Fact]
    public void Five_pixel_legend_swatch_gets_a_mark()
    {
        var img = TestImage.Blank(300, 200, new Rgb(255, 255, 255))
            .FillRect(20, 20, 30, 120, Blue).FillRect(100, 170, 5, 5, Blue);
        var r = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new());
        Assert.Single(PlacementsIn(r, new RectI(100, 170, 5, 5)));
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    public void ClearType_text_gets_no_marks(double s)
    {
        var img = TestImage.Blank(S(500, s), S(200, s), new Rgb(255, 255, 255))
            .FillRect(S(20, s), S(20, s), S(30, s), S(150, s), Blue)
            .ClearTypeText(S(100, s), S(40, s), 20, Rgb.FromHex("#595959"), s)
            .ClearTypeText(S(100, s), S(100, s), 12, Rgb.FromHex("#262626"), s * 1.4);
        var r = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new AnalyzerOptions { Scale = s });
        Assert.Single(r.Placements);
    }

    [Fact]
    public void Gradient_bar_gives_a_small_bounded_number_of_marks()
    {
        var img = TestImage.Blank(300, 300, new Rgb(255, 255, 255))
            .GradientRect(50, 20, 60, 260, Rgb.FromHex("#2F5597"), Rgb.FromHex("#8FAADC"));
        var r = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new());
        Assert.False(r.TooManyColors);
        Assert.InRange(r.Legend.Count, 1, 6);
        Assert.InRange(r.Placements.Count, 1, 6);
    }

    private static Rgb Mix(Rgb a, Rgb b, double t) => new(
        (byte)Math.Round(a.R * t + b.R * (1 - t)), (byte)Math.Round(a.G * t + b.G * (1 - t)), (byte)Math.Round(a.B * t + b.B * (1 - t)));

    /// <summary>A line with an Excel-style glow: wide bands blending the line color into the background.</summary>
    private static TestImage GlowLine(TestImage img, int x0, int y0, int x1, int y1, Rgb line, Rgb bg, double s)
    {
        foreach (var (width, t) in new[] { (27, 0.12), (19, 0.25), (13, 0.42), (8, 0.65) })
            img.Line(x0, y0, x1, y1, (int)Math.Round(width * s), Mix(line, bg, t));
        return img.Line(x0, y0, x1, y1, Math.Max(3, (int)Math.Round(3 * s)), line);
    }

    [Theory]
    [InlineData("#404040", 1.0)]   // dark chart area, as in Excel's dark styles
    [InlineData("#404040", 1.25)]
    [InlineData("#FFFFFF", 1.0)]
    public void Glow_around_lines_gets_no_marks(string bgHex, double s)
    {
        var bg = Rgb.FromHex(bgHex);
        var blue = Rgb.FromHex("#156082");
        var orange = Rgb.FromHex("#E97132");
        var img = TestImage.Blank(S(700, s), S(450, s), bg);
        GlowLine(img, S(40, s), S(350, s), S(660, s), S(150, s), blue, bg, s);
        GlowLine(img, S(40, s), S(420, s), S(660, s), S(40, s), orange, bg, s);
        img.FillRect(S(200, s), S(20, s), S(20, s), S(3, s), blue).FillRect(S(300, s), S(20, s), S(20, s), S(3, s), orange);

        var r = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new AnalyzerOptions { Scale = s });
        Assert.Equal(2, r.Legend.Count);
        Assert.Equal(new[] { blue, orange }.OrderBy(c => c.ToHex()), r.Legend.Select(l => l.Color).OrderBy(c => c.ToHex()));
        Assert.All(r.Legend, l => Assert.True(l.Mark.Filled && l.Mark.Number is null, $"{l.Label} got {l.Mark}"));
    }

    [Fact]
    public void Overlapping_glows_of_two_close_lines_get_no_marks()
    {
        // Two glowing lines run 22 px apart, so their glows overlap and mix with each other and the background.
        var bg = Rgb.FromHex("#404040");
        var lines = new[]
        {
            (A: (X: 40.0, Y: 300.0), B: (X: 660.0, Y: 120.0), Color: Rgb.FromHex("#156082")),
            (A: (X: 40.0, Y: 322.0), B: (X: 660.0, Y: 142.0), Color: Rgb.FromHex("#E97132")),
        };
        var px = new Rgb[700 * 450];
        for (int y = 0; y < 450; y++)
            for (int x = 0; x < 700; x++)
            {
                var c = bg;
                foreach (var l in lines)
                {
                    double d = DistanceToSegment(x, y, l.A, l.B);
                    double alpha = d <= 1.5 ? 1 : d >= 14 ? 0 : 0.7 * Math.Pow(1 - (d - 1.5) / 12.5, 2);
                    // Quantize like a real renderer's glow bands so the halo forms a few distinct colors.
                    alpha = Math.Round(alpha * 8) / 8;
                    c = Mix(l.Color, c, alpha);
                }
                px[y * 700 + x] = c;
            }
        var r = ChartAnalyzer.Analyze(new PixelImage(700, 450, px), AppSettings.CreateDefault().Symbols, new());
        Assert.Equal(2, r.Legend.Count);
        Assert.All(r.Legend, l => Assert.True(l.Mark.Filled && l.Mark.Number is null, $"{l.Label} got {l.Mark}"));
    }

    private static double DistanceToSegment(double x, double y, (double X, double Y) a, (double X, double Y) b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y;
        double t = Math.Clamp(((x - a.X) * dx + (y - a.Y) * dy) / (dx * dx + dy * dy), 0, 1);
        double px = a.X + t * dx - x, py = a.Y + t * dy - y;
        return Math.Sqrt(px * px + py * py);
    }

    [Fact]
    public void Gridline_tinted_in_pieces_by_a_glow_gets_no_marks()
    {
        // A 1 px gridline on a dark chart; where glows pass over it, it is tinted into short pieces of other grays.
        var img = TestImage.Blank(500, 300, Rgb.FromHex("#404040"));
        var tints = new[] { "#595959", "#6E6E6E", "#4E4E4E", "#666666" };
        for (int i = 0; i < 10; i++)
            img.FillRect(20 + i * 45, 150, 45, 1, Rgb.FromHex(tints[i % 4]));
        foreach (var x in new[] { 60, 240 }) img.FillRect(x, 170, 40, 120, Blue);
        var r = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new());
        Assert.DoesNotContain(r.Placements, p => p.Mark.Shape == SymbolShape.Plus);
        Assert.Equal(2, r.Placements.Count);
    }

    [Fact]
    public void Leftover_piece_of_a_gridline_color_gets_no_mark()
    {
        // Gridlines elsewhere are long and removed; where a glow swallows most of two crossing gridlines only a
        // small cross of the gridline color is left.
        var grid = Rgb.FromHex("#595959");
        var img = TestImage.Blank(500, 300, Rgb.FromHex("#404040"))
            .FillRect(20, 40, 460, 1, grid).FillRect(20, 260, 460, 1, grid)
            .FillRect(300, 150, 29, 1, grid).FillRect(314, 143, 1, 14, grid)
            .FillRect(60, 120, 40, 140, Blue);
        var r = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new());
        Assert.DoesNotContain(r.Placements, p => p.Mark.Shape == SymbolShape.Plus);
        Assert.Single(r.Placements);
    }

    [Fact]
    public void Gray_bars_near_light_gray_lines_are_not_mistaken_for_glow()
    {
        // Gray is a "blend" of light-gray gridlines and dark-gray text, and the bars hug the 2 px gridlines.
        var img = TestImage.Blank(500, 300, new Rgb(255, 255, 255));
        for (int y = 30; y < 270; y += 30) img.Line(20, y, 479, y, 2, Rgb.FromHex("#D9D9D9"));
        foreach (var x in new[] { 60, 160, 260, 360 }) img.FillRect(x, 60, 24, 210, Gray);
        img.Text(60, 280, 20, Rgb.FromHex("#595959"), 1.0);
        var r = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new());
        Assert.Contains(r.Legend, l => l.Color == Gray);
        Assert.Equal(4, r.Placements.Count(p => p.Mark.Shape == SymbolShape.Plus));
    }

    [Fact]
    public void Stacked_bars_in_shades_of_one_color_are_not_mistaken_for_glow()
    {
        var img = TestImage.Blank(300, 400, new Rgb(255, 255, 255))
            .FillRect(100, 40, 60, 100, Rgb.FromHex("#1F3864"))
            .FillRect(100, 140, 60, 12, Rgb.FromHex("#2F5597"))      // thin middle segment
            .FillRect(100, 152, 60, 100, Rgb.FromHex("#8FAADC"));
        var r = ChartAnalyzer.Analyze(img.Build(), AppSettings.CreateDefault().Symbols, new());
        Assert.Equal(3, r.Legend.Count);
    }

    [Fact]
    public void Unmapped_and_empty_regions_produce_nothing()
    {
        var map = AppSettings.CreateDefault().Symbols;
        map[BasicColor.Red] = null;
        var red = TestImage.Blank(200, 200, new Rgb(255, 255, 255)).FillRect(20, 20, 80, 80, new Rgb(255, 0, 0)).Build();
        Assert.Empty(ChartAnalyzer.Analyze(red, map, new()).Placements);
        var blank = TestImage.Blank(3, 3, new Rgb(255, 255, 255)).Build();
        var r = ChartAnalyzer.Analyze(blank, map, new());
        Assert.Empty(r.Placements);
        Assert.Empty(r.Legend);
    }
}
