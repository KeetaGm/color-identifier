namespace ColorIdentifier.App.Native;

/// <summary>Helpers for per-pixel-alpha, click-through overlay windows.</summary>
public static class LayeredWindow
{
    /// <summary>Extended styles for an overlay that never takes focus or clicks.</summary>
    public const int ClickThroughExStyle = NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_TRANSPARENT |
                                           NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE |
                                           NativeMethods.WS_EX_TOPMOST;

    /// <summary>Keeps the window out of screen captures (Windows 10 2004+). Ignored where unsupported.</summary>
    public static void ExcludeFromCapture(Form f) =>
        NativeMethods.SetWindowDisplayAffinity(f.Handle, NativeMethods.WDA_EXCLUDEFROMCAPTURE);

    /// <summary>Shows a 32bpp ARGB bitmap as the window's content at the form's current location.</summary>
    public static void Update(Form f, Bitmap argb)
    {
        IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
        IntPtr memDc = NativeMethods.CreateCompatibleDC(screenDc);
        IntPtr hBitmap = argb.GetHbitmap(Color.FromArgb(0));
        IntPtr old = NativeMethods.SelectObject(memDc, hBitmap);
        try
        {
            var size = new NativeMethods.SIZE { Cx = argb.Width, Cy = argb.Height };
            var src = new NativeMethods.POINT();
            var dst = new NativeMethods.POINT { X = f.Left, Y = f.Top };
            var blend = new NativeMethods.BLENDFUNCTION
            {
                BlendOp = NativeMethods.AC_SRC_OVER,
                SourceConstantAlpha = 255,
                AlphaFormat = NativeMethods.AC_SRC_ALPHA,
            };
            NativeMethods.UpdateLayeredWindow(f.Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend,
                NativeMethods.ULW_ALPHA);
        }
        finally
        {
            NativeMethods.SelectObject(memDc, old);
            NativeMethods.DeleteObject(hBitmap);
            NativeMethods.DeleteDC(memDc);
            NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
        }
    }
}
