using System.Drawing.Drawing2D;
using ColorIdentifier.App.Capture;
using ColorIdentifier.App.Native;
using System.Drawing.Text;
using ColorIdentifier.Core.Analysis;
using ColorIdentifier.Core.Colors;
using ColorIdentifier.Core.Localization;

namespace ColorIdentifier.App.Picking;

/// <summary>
/// Full-virtual-screen window showing a frozen screenshot, used to pick a point or drag a rectangle.
/// In point mode a card beside the cursor shows a magnifier and the name of the color under the cursor,
/// updated live as the mouse moves. Clicks land on this window, never on the programs underneath.
/// </summary>
public sealed class CaptureOverlayForm : Form
{
    public enum Mode { Point, Rectangle }

    // Sizes at 96 DPI; scaled to the monitor under the cursor.
    private const int MagnifierSize = 120, Zoom = 8, CardOffset = 20, CardPadding = 8, SwatchSize = 22;

    private readonly Mode _mode;
    private readonly Bitmap _frozen;
    private readonly RectI _virtual;
    private readonly Func<Rgb, string>? _describe;
    private readonly UiText _t;
    private double _fontScale;
    private Font? _nameFont, _hintFont, _dragFont;
    private Point _mouse;            // client coordinates
    private Point? _dragStart;
    private Rectangle _lastDrawn;
    private PointI? _resultPoint;
    private RectI? _resultRect;

    private CaptureOverlayForm(Mode mode, Bitmap frozen, UiText text, Func<Rgb, string>? describe = null)
    {
        _mode = mode;
        _t = text;
        _frozen = frozen;
        _describe = describe;
        _virtual = ScreenCapture.VirtualScreen;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        DoubleBuffered = true;
        Cursor = Cursors.Cross;
        BackgroundImage = frozen;
        BackgroundImageLayout = ImageLayout.None;
        Bounds = new Rectangle(_virtual.X, _virtual.Y, _virtual.Width, _virtual.Height);
    }

    /// <summary>
    /// Shows the live color name under the cursor (<paramref name="describe"/> turns a color into its name).
    /// Returns the clicked point in virtual-screen coordinates, or null if cancelled.
    /// </summary>
    public static PointI? PickPoint(Bitmap frozen, Func<Rgb, string> describe, UiText text)
    {
        using var f = new CaptureOverlayForm(Mode.Point, frozen, text, describe);
        f.ShowDialog();
        return f._resultPoint;
    }

    /// <summary>Lets the user drag a rectangle; returns it in virtual-screen coordinates, or null if cancelled.</summary>
    public static RectI? PickRectangle(Bitmap frozen, UiText text)
    {
        using var f = new CaptureOverlayForm(Mode.Rectangle, frozen, text);
        f.ShowDialog();
        return f._resultRect;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Bounds = new Rectangle(_virtual.X, _virtual.Y, _virtual.Width, _virtual.Height);
        // Keeps the magnifier out of the symbol overlay's change detection.
        LayeredWindow.ExcludeFromCapture(this);
        Activate();
        _mouse = PointToClient(Cursor.Position);
        Invalidate();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _nameFont?.Dispose();
        _hintFont?.Dispose();
        _dragFont?.Dispose();
        base.OnFormClosed(e);
    }

    protected override void WndProc(ref Message m)
    {
        // A window spanning monitors must not be rescaled by WinForms when its DPI changes.
        if (m.Msg == NativeMethods.WM_DPICHANGED) { m.Result = IntPtr.Zero; return; }
        base.WndProc(ref m);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Escape) Close();
        base.OnKeyDown(e);
    }

    // Results are taken on button-down but the window closes on the matching button-up: closing on
    // button-down would hand the button-up to the program underneath (e.g. its context menu).
    private bool _closeOnUp;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) { _resultPoint = null; _resultRect = null; _dragStart = null; _closeOnUp = true; return; }
        if (e.Button != MouseButtons.Left || _closeOnUp) return;
        var p = e.Location;
        if (_mode == Mode.Point)
        {
            _resultPoint = new PointI(p.X + _virtual.X, p.Y + _virtual.Y);
            _closeOnUp = true;
        }
        else
        {
            _dragStart = p;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (_closeOnUp) { Close(); return; }
        if (_mode != Mode.Rectangle || _dragStart is null || e.Button != MouseButtons.Left) return;
        var r = DragRect(_dragStart.Value, e.Location);
        _resultRect = new RectI(r.X + _virtual.X, r.Y + _virtual.Y, r.Width, r.Height);
        Close();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        _mouse = e.Location;
        var now = CurrentDecorationBounds();
        Invalidate(Rectangle.Union(_lastDrawn, now));
        _lastDrawn = now;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        if (_mode == Mode.Point) DrawCard(g);
        else if (_dragStart is { } start) DrawSelection(g, DragRect(start, _mouse));
        else DrawHint(g);
    }

    // Mouse handlers use the event's own coordinates: Cursor.Position may have moved on by the
    // time a message is handled. With Per-Monitor V2 and no autoscaling, client pixels = screen pixels.

    private Rectangle CurrentDecorationBounds()
    {
        if (_mode == Mode.Point)
        {
            using var g = CreateGraphics();
            var r = CardLayout(g).Card;
            r.Inflate(4, 4);
            return r;
        }
        if (_dragStart is { } s)
        {
            var r = DragRect(s, _mouse);
            r.Inflate(140, 40);
            return r;
        }
        // Same rectangle the hint is drawn in, so nothing is left behind when the mouse moves.
        using (var g = CreateGraphics())
        {
            var hint = Rectangle.Ceiling(HintRect(g));
            hint.Inflate(4, 4);
            return hint;
        }
    }

    private double ScaleAtCursor() =>
        ScreenCapture.ScaleAt(new RectI(_mouse.X + _virtual.X, _mouse.Y + _virtual.Y, 1, 1));

    private int Px(double v) => (int)Math.Round(v * _fontScale);

    private void EnsureFonts()
    {
        var scale = ScaleAtCursor();
        if (_nameFont is not null && Math.Abs(scale - _fontScale) < 0.01) return;
        _fontScale = scale;
        _nameFont?.Dispose();
        _hintFont?.Dispose();
        _dragFont?.Dispose();
        _dragFont = new Font("Segoe UI", (float)(15 * scale), FontStyle.Bold, GraphicsUnit.Pixel);
        _nameFont = new Font("Segoe UI", (float)(20 * scale), FontStyle.Bold, GraphicsUnit.Pixel);
        _hintFont = new Font("Segoe UI", (float)(12 * scale), FontStyle.Regular, GraphicsUnit.Pixel);
    }

    private Rgb ColorUnderCursor()
    {
        int x = Math.Clamp(_mouse.X, 0, _frozen.Width - 1), y = Math.Clamp(_mouse.Y, 0, _frozen.Height - 1);
        var c = _frozen.GetPixel(x, y);
        return new Rgb(c.R, c.G, c.B);
    }

    private string ColorName(Rgb c) => _describe?.Invoke(c) ?? c.ToHex();

    /// <summary>Card = magnifier on top, then swatch + color name, then a hint line; kept on screen.</summary>
    private (Rectangle Card, Rectangle Magnifier, Rectangle Swatch, PointF Name, PointF Hint, string Text) CardLayout(Graphics g)
    {
        EnsureFonts();
        var text = ColorName(ColorUnderCursor());
        var nameSize = g.MeasureString(text, _nameFont!);
        var hintSize = g.MeasureString(_t.PickHint, _hintFont!);
        int pad = Px(CardPadding), mag = Px(MagnifierSize) / Zoom * Zoom, sw = Px(SwatchSize);
        int rowH = Math.Max(sw, (int)Math.Ceiling(nameSize.Height));
        int w = Math.Max(mag, Math.Max(sw + pad + (int)Math.Ceiling(nameSize.Width), (int)Math.Ceiling(hintSize.Width))) + 2 * pad;
        int h = pad + mag + pad + rowH + Px(2) + (int)Math.Ceiling(hintSize.Height) + pad;

        int off = Px(CardOffset);
        int x = _mouse.X + off, y = _mouse.Y + off;
        if (x + w > ClientSize.Width) x = _mouse.X - off - w;
        if (y + h > ClientSize.Height) y = _mouse.Y - off - h;
        x = Math.Max(0, x);
        y = Math.Max(0, y);

        var card = new Rectangle(x, y, w, h);
        var magnifier = new Rectangle(x + (w - mag) / 2, y + pad, mag, mag);
        int rowY = magnifier.Bottom + pad;
        var swatch = new Rectangle(x + pad, rowY + (rowH - sw) / 2, sw, sw);
        var name = new PointF(swatch.Right + pad, rowY + (rowH - nameSize.Height) / 2);
        var hint = new PointF(x + pad, rowY + rowH + Px(2));
        return (card, magnifier, swatch, name, hint, text);
    }

    private void DrawCard(Graphics g)
    {
        var (card, dest, swatch, namePos, hintPos, text) = CardLayout(g);
        g.FillRectangle(Brushes.White, card);
        using (var border = new Pen(Color.FromArgb(60, 60, 60), Math.Max(1, Px(1)))) g.DrawRectangle(border, card);

        int n = dest.Width / Zoom;
        var src = new Rectangle(_mouse.X - n / 2, _mouse.Y - n / 2, n, n);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.FillRectangle(Brushes.Black, dest);
        g.DrawImage(_frozen, dest, src, GraphicsUnit.Pixel);
        g.PixelOffsetMode = PixelOffsetMode.Default;
        var center = new Rectangle(dest.X + n / 2 * Zoom, dest.Y + n / 2 * Zoom, Zoom, Zoom);
        g.DrawRectangle(Pens.White, center.X - 1, center.Y - 1, center.Width + 1, center.Height + 1);
        g.DrawRectangle(Pens.Black, center);
        g.DrawRectangle(Pens.Black, dest);

        var c = ColorUnderCursor();
        using (var b = new SolidBrush(Color.FromArgb(c.R, c.G, c.B))) g.FillRectangle(b, swatch);
        g.DrawRectangle(Pens.DimGray, swatch);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.DrawString(text, _nameFont!, Brushes.Black, namePos);
        g.DrawString(_t.PickHint, _hintFont!, Brushes.DimGray, hintPos);
    }

    private void DrawSelection(Graphics g, Rectangle r)
    {
        using var white = new Pen(Color.White, 2);
        using var black = new Pen(Color.Black, 2) { DashStyle = DashStyle.Dash };
        g.DrawRectangle(white, r);
        g.DrawRectangle(black, r);
    }

    /// <summary>Where the drag hint goes: sized to its text, beside the cursor, kept on screen.</summary>
    private RectangleF HintRect(Graphics g)
    {
        EnsureFonts();
        var size = g.MeasureString(_t.DragHint, _dragFont!);
        float w = size.Width + Px(8), h = size.Height + Px(4), off = Px(16);
        float x = _mouse.X + off, y = _mouse.Y + off;
        if (x + w > ClientSize.Width) x = _mouse.X - off - w;
        if (y + h > ClientSize.Height) y = _mouse.Y - off - h;
        return new RectangleF(Math.Max(0, x), Math.Max(0, y), w, h);
    }

    private void DrawHint(Graphics g)
    {
        var rect = HintRect(g);
        g.FillRectangle(Brushes.Black, rect);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.DrawString(_t.DragHint, _dragFont!, Brushes.White, rect.X + Px(4), rect.Y + Px(2));
    }

    private static Rectangle DragRect(Point a, Point b) =>
        Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
}
