using System.Drawing.Drawing2D;
using ColorIdentifier.App.Capture;
using ColorIdentifier.App.Native;
using ColorIdentifier.Core.Analysis;

namespace ColorIdentifier.App.Picking;

/// <summary>
/// Full-virtual-screen window showing a frozen screenshot, used to pick a point or drag a rectangle.
/// Clicks land on this window, never on the programs underneath.
/// </summary>
public sealed class CaptureOverlayForm : Form
{
    public enum Mode { Point, Rectangle }

    private const int MagnifierSize = 120, Zoom = 8, MagnifierOffset = 20;

    private readonly Mode _mode;
    private readonly Bitmap _frozen;
    private readonly RectI _virtual;
    private Point _mouse;            // client coordinates
    private Point? _dragStart;
    private Rectangle _lastDrawn;
    private PointI? _resultPoint;
    private RectI? _resultRect;

    private CaptureOverlayForm(Mode mode, Bitmap frozen)
    {
        _mode = mode;
        _frozen = frozen;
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

    /// <summary>Lets the user click a point; returns it in virtual-screen coordinates, or null if cancelled.</summary>
    public static PointI? PickPoint(Bitmap frozen)
    {
        using var f = new CaptureOverlayForm(Mode.Point, frozen);
        f.ShowDialog();
        return f._resultPoint;
    }

    /// <summary>Lets the user drag a rectangle; returns it in virtual-screen coordinates, or null if cancelled.</summary>
    public static RectI? PickRectangle(Bitmap frozen)
    {
        using var f = new CaptureOverlayForm(Mode.Rectangle, frozen);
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
        if (_mode == Mode.Point) DrawMagnifier(g);
        else if (_dragStart is { } start) DrawSelection(g, DragRect(start, _mouse));
        else DrawHint(g);
    }

    // Mouse handlers use the event's own coordinates: Cursor.Position may have moved on by the
    // time a message is handled. With Per-Monitor V2 and no autoscaling, client pixels = screen pixels.

    private Rectangle CurrentDecorationBounds()
    {
        if (_mode == Mode.Point)
        {
            var r = MagnifierRect();
            r.Inflate(4, 4);
            return r;
        }
        if (_dragStart is { } s)
        {
            var r = DragRect(s, _mouse);
            r.Inflate(140, 40);
            return r;
        }
        return new Rectangle(_mouse.X - 10, _mouse.Y - 10, 400, 60);
    }

    private Rectangle MagnifierRect()
    {
        int x = _mouse.X + MagnifierOffset, y = _mouse.Y + MagnifierOffset;
        if (x + MagnifierSize > ClientSize.Width) x = _mouse.X - MagnifierOffset - MagnifierSize;
        if (y + MagnifierSize > ClientSize.Height) y = _mouse.Y - MagnifierOffset - MagnifierSize;
        return new Rectangle(x, y, MagnifierSize, MagnifierSize);
    }

    private void DrawMagnifier(Graphics g)
    {
        var dest = MagnifierRect();
        int n = MagnifierSize / Zoom;
        var src = new Rectangle(_mouse.X - n / 2, _mouse.Y - n / 2, n, n);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.FillRectangle(Brushes.Black, dest);
        g.DrawImage(_frozen, dest, src, GraphicsUnit.Pixel);
        g.PixelOffsetMode = PixelOffsetMode.Default;
        var center = new Rectangle(dest.X + n / 2 * Zoom, dest.Y + n / 2 * Zoom, Zoom, Zoom);
        g.DrawRectangle(Pens.White, center.X - 1, center.Y - 1, center.Width + 1, center.Height + 1);
        g.DrawRectangle(Pens.Black, center);
        using var border = new Pen(Color.Black, 2);
        g.DrawRectangle(border, dest);
    }

    private void DrawSelection(Graphics g, Rectangle r)
    {
        using var white = new Pen(Color.White, 2);
        using var black = new Pen(Color.Black, 2) { DashStyle = DashStyle.Dash };
        g.DrawRectangle(white, r);
        g.DrawRectangle(black, r);
    }

    private void DrawHint(Graphics g)
    {
        const string text = "ลากกรอบรอบกราฟ  (Esc = ยกเลิก)";
        using var font = new Font("Segoe UI", 11f, FontStyle.Bold);
        var size = g.MeasureString(text, font);
        var rect = new RectangleF(_mouse.X + 16, _mouse.Y + 16, size.Width + 8, size.Height + 4);
        g.FillRectangle(Brushes.Black, rect);
        g.DrawString(text, font, Brushes.White, rect.X + 4, rect.Y + 2);
    }

    private static Rectangle DragRect(Point a, Point b) =>
        Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
}
