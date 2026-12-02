namespace ColorIdentifier.Core.Colors;

/// <summary>Conversions between sRGB and CIELAB (D65).</summary>
public static class ColorSpace
{
    private const double Xn = 0.95047, Yn = 1.00000, Zn = 1.08883;
    private static readonly double[] Linear = BuildLinearTable();

    public static Lab ToLab(Rgb c)
    {
        double r = Linear[c.R], g = Linear[c.G], b = Linear[c.B];
        double x = 0.4124564 * r + 0.3575761 * g + 0.1804375 * b;
        double y = 0.2126729 * r + 0.7151522 * g + 0.0721750 * b;
        double z = 0.0193339 * r + 0.1191920 * g + 0.9503041 * b;
        double fx = F(x / Xn), fy = F(y / Yn), fz = F(z / Zn);
        return new Lab(116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz));
    }

    private static double F(double t)
    {
        const double e = 216.0 / 24389.0, k = 24389.0 / 27.0;
        return t > e ? Math.Cbrt(t) : (k * t + 16) / 116;
    }

    private static double[] BuildLinearTable()
    {
        var t = new double[256];
        for (int i = 0; i < 256; i++)
        {
            double v = i / 255.0;
            t[i] = v <= 0.04045 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        return t;
    }
}
