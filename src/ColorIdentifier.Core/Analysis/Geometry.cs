namespace ColorIdentifier.Core.Analysis;

public readonly record struct PointI(int X, int Y);

public readonly record struct RectI(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
    public bool Contains(PointI p) => p.X >= X && p.X < Right && p.Y >= Y && p.Y < Bottom;
}

public static class CoordinateMap
{
    /// <summary>Maps a virtual-screen point to a pixel in a capture of the whole virtual screen.</summary>
    public static PointI ToImage(PointI screen, RectI virtualScreen) =>
        new(screen.X - virtualScreen.X, screen.Y - virtualScreen.Y);
}
