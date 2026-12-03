using System.Drawing.Drawing2D;
using System.Drawing.Text;
using ColorIdentifier.App.Native;

namespace ColorIdentifier.App.Symbols;

/// <summary>
/// Small "capture" button attached to the symbol legend. The symbol overlay itself is click-through, so the
/// button is its own window. It never takes focus and is excluded from screen captures.
/// </summary>
public sealed class CaptureButtonForm : Form
{
    private readonly string _caption;
    private readonly Action _onClick;
    private readonly double _scale;
    private readonly Font _font;
    private bool _hover, _pressed;

    public CaptureButtonForm(Rectangle legend, double scale, string caption, Action onClick)
    {
        _caption = caption;
        _onClick = onClick;
        _scale = scale;
        _font = new Font("Segoe UI", (float)(13 * scale), FontStyle.Bold, GraphicsUnit.Pixel);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;

        int h = Px(30), gap = Px(4);
        var area = Screen.FromRectangle(legend).WorkingArea;
        int y = legend.Bottom + gap + h <= area.Bottom ? legend.Bottom + gap : legend.Top - gap - h;
        int textW;
        using (var tmp = new Bitmap(1, 1))
        using (var g = Graphics.FromImage(tmp)) textW = (int)Math.Ceiling(g.MeasureString(caption, _font).Width);
        int w = Math.Max(legend.Width, Px(8) + Px(18) + Px(8) + textW + Px(10));
        Bounds = new Rectangle(legend.X, Math.Max(area.Top, y), w, h);
    }

    private int Px(double v) => (int)Math.Round(v * _scale);

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOPMOST;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_DPICHANGED) { m.Result = IntPtr.Zero; return; }
        base.WndProc(ref m);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        LayeredWindow.ExcludeFromCapture(this);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _font.Dispose();
        base.OnFormClosed(e);
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = _pressed = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        bool click = _pressed && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location);
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
        if (click) _onClick();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        var bg = _pressed ? Color.FromArgb(20, 20, 20) : _hover ? Color.FromArgb(70, 70, 70) : Color.FromArgb(45, 45, 45);
        g.Clear(bg);

        // Camera icon: body, lens and viewfinder bump.
        float s = Px(18), x = Px(8), y = (Height - s * 0.75f) / 2;
        using (var pen = new Pen(Color.White, Math.Max(1.5f, Px(2))))
        {
            g.DrawRectangle(pen, x, y + s * 0.15f, s, s * 0.6f);
            g.DrawEllipse(pen, x + s * 0.32f, y + s * 0.27f, s * 0.36f, s * 0.36f);
            g.DrawLine(pen, x + s * 0.3f, y + s * 0.15f, x + s * 0.38f, y);
            g.DrawLine(pen, x + s * 0.38f, y, x + s * 0.62f, y);
            g.DrawLine(pen, x + s * 0.62f, y, x + s * 0.7f, y + s * 0.15f);
        }
        var size = g.MeasureString(_caption, _font);
        g.DrawString(_caption, _font, Brushes.White, x + s + Px(8), (Height - size.Height) / 2);
    }
}
