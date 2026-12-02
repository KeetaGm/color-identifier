using System.Drawing.Drawing2D;
using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.App.Symbols;

/// <summary>Draws symbols in black with a white halo so they read on any background.</summary>
public static class SymbolRenderer
{
    public static void Draw(Graphics g, SymbolMark mark, PointF center, float size)
    {
        var oldSmoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float stroke = Math.Max(1.5f, size / 8f);
        using (var path = ShapePath(mark.Shape, center, size / 2f))
        {
            using var halo = new Pen(Color.White, stroke + 4) { LineJoin = LineJoin.Round };
            g.DrawPath(halo, path);
            if (mark.Filled)
            {
                g.FillPath(Brushes.Black, path);
            }
            else
            {
                using var white = new SolidBrush(Color.FromArgb(200, Color.White));
                g.FillPath(white, path);
                using var pen = new Pen(Color.Black, stroke) { LineJoin = LineJoin.Round };
                g.DrawPath(pen, path);
            }
        }
        if (mark.Number is { } n) DrawNumber(g, n.ToString(), center, size);
        g.SmoothingMode = oldSmoothing;
    }

    private static void DrawNumber(Graphics g, string text, PointF center, float size)
    {
        float em = Math.Max(8f, size * 0.45f);
        using var path = new GraphicsPath();
        using var family = new FontFamily("Segoe UI");
        path.AddString(text, family, (int)FontStyle.Bold, em, PointF.Empty, StringFormat.GenericTypographic);
        var b = path.GetBounds();
        using var m = new Matrix();
        m.Translate(center.X + size / 2f - b.Width - b.X + 2, center.Y + size / 2f - b.Height - b.Y + 2);
        path.Transform(m);
        using var halo = new Pen(Color.White, 3f) { LineJoin = LineJoin.Round };
        g.DrawPath(halo, path);
        g.FillPath(Brushes.Black, path);
    }

    private static GraphicsPath ShapePath(SymbolShape shape, PointF c, float r)
    {
        var path = new GraphicsPath();
        PointF P(double x, double y) => new((float)(c.X + x * r), (float)(c.Y + y * r));
        PointF[] Regular(int n, double radius, double startDeg) =>
            Enumerable.Range(0, n).Select(i =>
            {
                double a = (startDeg + 360.0 * i / n) * Math.PI / 180;
                return P(radius * Math.Cos(a), radius * Math.Sin(a));
            }).ToArray();

        switch (shape)
        {
            case SymbolShape.Square:
                path.AddRectangle(RectangleF.FromLTRB(c.X - 0.8f * r, c.Y - 0.8f * r, c.X + 0.8f * r, c.Y + 0.8f * r));
                break;
            case SymbolShape.Triangle:
                path.AddPolygon([P(0, -0.95), P(0.95, 0.75), P(-0.95, 0.75)]);
                break;
            case SymbolShape.TriangleDown:
                path.AddPolygon([P(0, 0.95), P(0.95, -0.75), P(-0.95, -0.75)]);
                break;
            case SymbolShape.Circle:
                path.AddEllipse(c.X - 0.85f * r, c.Y - 0.85f * r, 1.7f * r, 1.7f * r);
                break;
            case SymbolShape.Diamond:
                path.AddPolygon([P(0, -1), P(0.8, 0), P(0, 1), P(-0.8, 0)]);
                break;
            case SymbolShape.Star:
                path.AddPolygon(Enumerable.Range(0, 10).Select(i =>
                {
                    double a = (-90 + 36.0 * i) * Math.PI / 180, rad = i % 2 == 0 ? 1.0 : 0.45;
                    return P(rad * Math.Cos(a), rad * Math.Sin(a));
                }).ToArray());
                break;
            case SymbolShape.Plus:
                path.AddPolygon(PlusPoints(0).Select(p => P(p.X, p.Y)).ToArray());
                break;
            case SymbolShape.Cross:
                path.AddPolygon(PlusPoints(45).Select(p => P(p.X, p.Y)).ToArray());
                break;
            case SymbolShape.Heart:
                path.AddBezier(P(0, 0.9), P(-0.3, 0.6), P(-1, 0.2), P(-0.95, -0.3));
                path.AddBezier(P(-0.95, -0.3), P(-0.9, -0.85), P(-0.2, -0.95), P(0, -0.45));
                path.AddBezier(P(0, -0.45), P(0.2, -0.95), P(0.9, -0.85), P(0.95, -0.3));
                path.AddBezier(P(0.95, -0.3), P(1, 0.2), P(0.3, 0.6), P(0, 0.9));
                path.CloseFigure();
                break;
            case SymbolShape.Pentagon:
                path.AddPolygon(Regular(5, 0.95, -90));
                break;
            case SymbolShape.Hexagon:
                path.AddPolygon(Regular(6, 0.95, 0));
                break;
            case SymbolShape.Crescent:
                path.AddPolygon(CrescentPoints().Select(p => P(p.X, p.Y)).ToArray());
                break;
        }
        return path;
    }

    private static IEnumerable<PointF> PlusPoints(double rotateDeg)
    {
        const double a = 0.3, b = 0.95;
        var pts = new (double X, double Y)[]
        {
            (-a, -b), (a, -b), (a, -a), (b, -a), (b, a), (a, a), (a, b), (-a, b), (-a, a), (-b, a), (-b, -a), (-a, -a),
        };
        double t = rotateDeg * Math.PI / 180, cos = Math.Cos(t), sin = Math.Sin(t);
        return pts.Select(p => new PointF((float)(p.X * cos - p.Y * sin), (float)(p.X * sin + p.Y * cos)));
    }

    /// <summary>Outer circle minus an offset inner circle: outer arc I1→I2 (away from the inner circle),
    /// then inner arc I2→I1 (the part inside the outer circle).</summary>
    private static IEnumerable<PointF> CrescentPoints()
    {
        const double R = 0.9, cx = 0.42, cy = -0.2, r = 0.72;
        double d = Math.Sqrt(cx * cx + cy * cy);
        double a = (R * R - r * r + d * d) / (2 * d), h = Math.Sqrt(R * R - a * a);
        double px = a * cx / d, py = a * cy / d, ox = -cy / d * h, oy = cx / d * h;
        (double X, double Y) i1 = (px + ox, py + oy), i2 = (px - ox, py - oy);

        double towardInner = Math.Atan2(cy, cx);
        var outer = Arc(0, 0, R, Math.Atan2(i1.Y, i1.X), Math.Atan2(i2.Y, i2.X), towardInner, include: false);
        var inner = Arc(cx, cy, r, Math.Atan2(i2.Y - cy, i2.X - cx), Math.Atan2(i1.Y - cy, i1.X - cx),
            towardInner + Math.PI, include: true);
        return outer.Concat(inner);
    }

    private static IEnumerable<PointF> Arc(double cx, double cy, double r, double from, double to, double probe, bool include)
    {
        static double Norm(double v) => (v % (2 * Math.PI) + 2 * Math.PI) % (2 * Math.PI);
        double ccw = Norm(to - from);                         // sweep in the positive direction
        bool ccwHasProbe = Norm(probe - from) < ccw;
        double sweep = ccwHasProbe == include ? ccw : ccw - 2 * Math.PI;
        const int N = 48;
        for (int i = 0; i <= N; i++)
        {
            double t = from + sweep * i / N;
            yield return new PointF((float)(cx + r * Math.Cos(t)), (float)(cy + r * Math.Sin(t)));
        }
    }
}
