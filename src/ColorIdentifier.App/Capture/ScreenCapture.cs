using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ColorIdentifier.App.Native;
using ColorIdentifier.Core.Analysis;
using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.App.Capture;

/// <summary>Screen capture in physical virtual-screen pixels (the process is Per-Monitor V2 DPI aware).</summary>
public static class ScreenCapture
{
    public static RectI VirtualScreen
    {
        get
        {
            var v = SystemInformation.VirtualScreen;
            return new RectI(v.X, v.Y, v.Width, v.Height);
        }
    }

    public static Bitmap CaptureVirtualScreen() => CaptureBitmap(VirtualScreen);

    public static PixelImage CaptureArea(RectI screenArea)
    {
        using var bmp = CaptureBitmap(screenArea);
        return ToPixelImage(bmp, new RectI(0, 0, bmp.Width, bmp.Height));
    }

    /// <summary>Reads <paramref name="area"/> (bitmap coordinates) of a 32bpp bitmap into a PixelImage.</summary>
    public static PixelImage ToPixelImage(Bitmap bmp, RectI area)
    {
        var rect = Rectangle.Intersect(new Rectangle(area.X, area.Y, area.Width, area.Height),
            new Rectangle(0, 0, bmp.Width, bmp.Height));
        if (rect.Width <= 0 || rect.Height <= 0) return new PixelImage(0, 0, []);
        var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var row = new byte[rect.Width * 4];
            var px = new Rgb[rect.Width * rect.Height];
            for (int y = 0; y < rect.Height; y++)
            {
                Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
                for (int x = 0; x < rect.Width; x++)
                    px[y * rect.Width + x] = new Rgb(row[x * 4 + 2], row[x * 4 + 1], row[x * 4]);
            }
            return new PixelImage(rect.Width, rect.Height, px);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    /// <summary>DPI scale (DPI / 96) of the monitor that holds most of <paramref name="screenArea"/>.</summary>
    public static double ScaleAt(RectI screenArea)
    {
        var r = new NativeMethods.RECT
        {
            Left = screenArea.X, Top = screenArea.Y, Right = screenArea.Right, Bottom = screenArea.Bottom,
        };
        var mon = NativeMethods.MonitorFromRect(ref r, NativeMethods.MONITOR_DEFAULTTONEAREST);
        return NativeMethods.GetDpiForMonitor(mon, 0, out var dpiX, out _) == 0 ? dpiX / 96.0 : 1.0;
    }

    private static Bitmap CaptureBitmap(RectI area)
    {
        var bmp = new Bitmap(Math.Max(1, area.Width), Math.Max(1, area.Height), PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        // CopyFromScreen rejects SourceCopy|CaptureBlt; with DWM composition plain SourceCopy
        // already includes layered windows (ours are excluded via WDA_EXCLUDEFROMCAPTURE).
        g.CopyFromScreen(area.X, area.Y, 0, 0, new Size(area.Width, area.Height), CopyPixelOperation.SourceCopy);
        return bmp;
    }
}
