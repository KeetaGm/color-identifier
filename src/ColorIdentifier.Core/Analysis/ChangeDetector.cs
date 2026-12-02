namespace ColorIdentifier.Core.Analysis;

/// <summary>Cheap check for whether the content under a symbol overlay has changed.</summary>
public static class ChangeDetector
{
    private const int Step = 4;

    public static bool HasChanged(PixelImage before, PixelImage after, double fraction = 0.02)
    {
        if (before.Width != after.Width || before.Height != after.Height) return true;
        int samples = 0, changed = 0;
        for (int y = 0; y < before.Height; y += Step)
            for (int x = 0; x < before.Width; x += Step)
            {
                samples++;
                if (before[x, y] != after[x, y]) changed++;
            }
        return samples > 0 && (double)changed / samples > fraction;
    }
}
