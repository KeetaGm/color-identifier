namespace ColorIdentifier.Core.Analysis;

/// <summary>Cheap check for whether the content under a symbol overlay has changed.</summary>
public static class ChangeDetector
{
    /// <summary>Distance in pixels between sampled points, in both directions.</summary>
    public const int Step = 4;

    public static bool HasChanged(PixelImage before, PixelImage after, double fraction = 0.02) =>
        before.Width != after.Width || before.Height != after.Height || HasChanged(Sample(before), Sample(after), fraction);

    /// <summary>The pixels on a <see cref="Step"/>-spaced grid, row by row.</summary>
    public static Core.Colors.Rgb[] Sample(PixelImage img)
    {
        int cols = (img.Width + Step - 1) / Step, rows = (img.Height + Step - 1) / Step;
        var s = new Core.Colors.Rgb[cols * rows];
        int k = 0;
        for (int y = 0; y < img.Height; y += Step)
            for (int x = 0; x < img.Width; x += Step)
                s[k++] = img[x, y];
        return s;
    }

    /// <summary>Compares two <see cref="Sample"/> results; different lengths mean a different size.</summary>
    public static bool HasChanged(Core.Colors.Rgb[] before, Core.Colors.Rgb[] after, double fraction = 0.02)
    {
        if (before.Length != after.Length) return true;
        int changed = 0;
        for (int i = 0; i < before.Length; i++)
            if (before[i] != after[i]) changed++;
        return before.Length > 0 && (double)changed / before.Length > fraction;
    }
}
