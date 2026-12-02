using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.Core.Analysis;

public sealed record Placement(PointI Center, int Size, SymbolMark Mark);

/// <summary>Decides where symbols go: the deepest point of an area, or evenly spaced along a line.</summary>
public static class SymbolPlacer
{
    public static IReadOnlyList<Placement> Place(Region r, SymbolMark m, AnalyzerOptions o) =>
        r.Kind == RegionKind.Area ? [PlaceArea(r, m, o)] : PlaceLine(r, m, o);

    private static Placement PlaceArea(Region r, SymbolMark m, AnalyzerOptions o)
    {
        int w = r.Bounds.Width, h = r.Bounds.Height;
        // Chamfer 3-4 distance to the nearest pixel outside the region (outside the bounds counts as outside).
        var d = new int[w * h];
        foreach (var p in r.Pixels) d[(p.Y - r.Bounds.Y) * w + (p.X - r.Bounds.X)] = int.MaxValue / 2;
        int At(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? 0 : d[y * w + x];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (d[y * w + x] > 0)
                    d[y * w + x] = Math.Min(d[y * w + x], Math.Min(
                        Math.Min(At(x - 1, y) + 3, At(x, y - 1) + 3),
                        Math.Min(At(x - 1, y - 1) + 4, At(x + 1, y - 1) + 4)));
        for (int y = h - 1; y >= 0; y--)
            for (int x = w - 1; x >= 0; x--)
                if (d[y * w + x] > 0)
                    d[y * w + x] = Math.Min(d[y * w + x], Math.Min(
                        Math.Min(At(x + 1, y) + 3, At(x, y + 1) + 3),
                        Math.Min(At(x + 1, y + 1) + 4, At(x - 1, y + 1) + 4)));

        // Deepest point; ties go to the one nearest the bounds' center.
        double cx = (w - 1) / 2.0, cy = (h - 1) / 2.0;
        int best = 0, bx = 0, by = 0;
        double bestTie = double.MaxValue;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int v = d[y * w + x];
                double tie = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                if (v > best || (v == best && v > 0 && tie < bestTie)) { best = v; bestTie = tie; bx = x; by = y; }
            }

        double radius = best / 3.0;
        int size = Math.Clamp((int)Math.Round(2 * radius * 0.8), o.Len(o.MinSymbol), o.Len(o.MaxSymbol));
        return new Placement(new PointI(r.Bounds.X + bx, r.Bounds.Y + by), size, m);
    }

    private static IReadOnlyList<Placement> PlaceLine(Region r, SymbolMark m, AnalyzerOptions o)
    {
        bool alongX = r.Bounds.Width >= r.Bounds.Height;
        int start = alongX ? r.Bounds.X : r.Bounds.Y;
        int end = start + (alongX ? r.Bounds.Width : r.Bounds.Height) - 1;
        var minorByMajor = r.Pixels
            .GroupBy(p => alongX ? p.X : p.Y)
            .ToDictionary(g => g.Key, g => g.Select(p => alongX ? p.Y : p.X).OrderBy(v => v).ToArray());

        int spacing = o.Len(o.LineSpacing);
        var positions = new List<int>();
        for (int p = start + spacing / 2; p <= end; p += spacing) positions.Add(p);
        if (positions.Count == 0) positions.Add((start + end) / 2);

        int size = o.Len(o.MinSymbol);
        var result = new List<Placement>();
        foreach (var pos in positions)
        {
            int major = Enumerable.Range(0, end - start + 1)
                .SelectMany(off => new[] { pos - off, pos + off })
                .First(minorByMajor.ContainsKey);
            var minors = minorByMajor[major];
            int minor = minors[minors.Length / 2];
            result.Add(new Placement(alongX ? new PointI(major, minor) : new PointI(minor, major), size, m));
        }
        return result;
    }
}
