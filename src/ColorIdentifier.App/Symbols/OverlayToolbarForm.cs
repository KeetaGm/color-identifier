using System.Drawing.Drawing2D;
using System.Drawing.Text;
using ColorIdentifier.App.Native;
using ColorIdentifier.Core.Localization;

namespace ColorIdentifier.App.Symbols;

/// <summary>
/// Buttons attached under the symbol legend: capture with symbols, and remove symbols (a toggle; in remove
/// mode a hint line is shown). The symbol overlay itself is click-through, so the buttons are their own
/// window. It never takes focus and is excluded from screen captures.
/// </summary>
public sealed class OverlayToolbarForm : Form
{
    private enum Row { Capture, Remove, Hint }

    private readonly UiText _t;
    private readonly double _scale;
    private readonly Rectangle _legend;
    private readonly Action _onCapture, _onToggleRemove;
    private readonly Font _font, _hintFont;
    private bool _removeMode;
    private Row? _hover, _pressed;

    public OverlayToolbarForm(Rectangle legend, double scale, UiText text, Action onCapture, Action onToggleRemove)
    {
        _t = text;
        _scale = scale;
        _legend = legend;
        _onCapture = onCapture;
        _onToggleRemove = onToggleRemove;
        _font = new Font("Segoe UI", (float)(13 * scale), FontStyle.Bold, GraphicsUnit.Pixel);
        _hintFont = new Font("Segoe UI", (float)(12 * scale), FontStyle.Regular, GraphicsUnit.Pixel);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        Arrange();
    }

    /// <summary>Updates the remove button's text and shows or hides the hint line.</summary>
    public void SetRemoveMode(bool on)
    {
        _removeMode = on;
        Arrange();
        Invalidate();
    }

    private int Px(double v) => (int)Math.Round(v * _scale);
    private int ButtonHeight => Px(30);
    private int Gap => Px(4);

    private string RemoveCaption => _removeMode ? _t.RemoveDone : _t.RemoveMarks;

    private int HintHeight
    {
        get
        {
            using var tmp = new Bitmap(1, 1);
            using var g = Graphics.FromImage(tmp);
            return (int)Math.Ceiling(g.MeasureString(_t.RemoveHint, _hintFont).Height) + Px(8);
        }
    }

    private void Arrange()
    {
        int textW;
        using (var tmp = new Bitmap(1, 1))
        using (var g = Graphics.FromImage(tmp))
        {
            textW = new[] { _t.CaptureButton, _t.RemoveMarks, _t.RemoveDone }
                .Max(s => (int)Math.Ceiling(g.MeasureString(s, _font).Width));
            if (_removeMode) textW = Math.Max(textW, (int)Math.Ceiling(g.MeasureString(_t.RemoveHint, _hintFont).Width) - Px(26));
        }
        int w = Math.Max(_legend.Width, Px(8) + Px(18) + Px(8) + textW + Px(10));
        int h = ButtonHeight * 2 + Gap + (_removeMode ? Gap + HintHeight : 0);
        var area = Screen.FromRectangle(_legend).WorkingArea;
        int y = _legend.Bottom + Gap + h <= area.Bottom ? _legend.Bottom + Gap : _legend.Top - Gap - h;
        Bounds = new Rectangle(_legend.X, Math.Max(area.Top, y), w, h);
    }

    private Rectangle RowRect(Row row) => row switch
    {
        Row.Capture => new Rectangle(0, 0, Width, ButtonHeight),
        Row.Remove => new Rectangle(0, ButtonHeight + Gap, Width, ButtonHeight),
        _ => new Rectangle(0, 2 * (ButtonHeight + Gap), Width, Height - 2 * (ButtonHeight + Gap)),
    };

    private Row? RowAt(Point p) =>
        RowRect(Row.Capture).Contains(p) ? Row.Capture : RowRect(Row.Remove).Contains(p) ? Row.Remove : null;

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
        _hintFont.Dispose();
        base.OnFormClosed(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var row = RowAt(e.Location);
        Cursor = row is null ? Cursors.Default : Cursors.Hand;
        if (row != _hover) { _hover = row; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = _pressed = null; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) { _pressed = RowAt(e.Location); Invalidate(); }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        var clicked = e.Button == MouseButtons.Left && _pressed is { } p && RowAt(e.Location) == p ? p : (Row?)null;
        _pressed = null;
        Invalidate();
        base.OnMouseUp(e);
        if (clicked == Row.Capture) _onCapture();
        else if (clicked == Row.Remove) _onToggleRemove();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Color.Magenta); // never visible: every pixel is painted below
        using (var gap = new SolidBrush(Color.FromArgb(30, 30, 30))) g.FillRectangle(gap, ClientRectangle);

        DrawButton(g, Row.Capture, _t.CaptureButton, DrawCamera);
        DrawButton(g, Row.Remove, RemoveCaption, _removeMode ? DrawCheck : DrawEraser,
            highlight: _removeMode);

        if (_removeMode)
        {
            var r = RowRect(Row.Hint);
            using var bg = new SolidBrush(Color.FromArgb(255, 250, 225));
            g.FillRectangle(bg, r);
            g.DrawString(_t.RemoveHint, _hintFont, Brushes.Black, r.X + Px(8), r.Y + Px(4));
        }
    }

    private void DrawButton(Graphics g, Row row, string caption, Action<Graphics, float, float, float> icon, bool highlight = false)
    {
        var r = RowRect(row);
        var bg = _pressed == row ? Color.FromArgb(20, 20, 20)
            : highlight ? Color.FromArgb(180, 40, 40)
            : _hover == row ? Color.FromArgb(70, 70, 70) : Color.FromArgb(45, 45, 45);
        using (var b = new SolidBrush(bg)) g.FillRectangle(b, r);
        float s = Px(18), x = r.X + Px(8), y = r.Y + (r.Height - s) / 2;
        icon(g, x, y, s);
        var size = g.MeasureString(caption, _font);
        g.DrawString(caption, _font, Brushes.White, x + s + Px(8), r.Y + (r.Height - size.Height) / 2);
    }

    private void DrawCamera(Graphics g, float x, float y, float s)
    {
        using var pen = new Pen(Color.White, Math.Max(1.5f, Px(2)));
        y += s * 0.12f;
        g.DrawRectangle(pen, x, y + s * 0.15f, s, s * 0.6f);
        g.DrawEllipse(pen, x + s * 0.32f, y + s * 0.27f, s * 0.36f, s * 0.36f);
        g.DrawLine(pen, x + s * 0.3f, y + s * 0.15f, x + s * 0.38f, y);
        g.DrawLine(pen, x + s * 0.38f, y, x + s * 0.62f, y);
        g.DrawLine(pen, x + s * 0.62f, y, x + s * 0.7f, y + s * 0.15f);
    }

    private void DrawEraser(Graphics g, float x, float y, float s)
    {
        using var pen = new Pen(Color.White, Math.Max(1.5f, Px(2)));
        g.DrawEllipse(pen, x + s * 0.05f, y + s * 0.05f, s * 0.9f, s * 0.9f);
        g.DrawLine(pen, x + s * 0.32f, y + s * 0.32f, x + s * 0.68f, y + s * 0.68f);
        g.DrawLine(pen, x + s * 0.32f, y + s * 0.68f, x + s * 0.68f, y + s * 0.32f);
    }

    private void DrawCheck(Graphics g, float x, float y, float s)
    {
        using var pen = new Pen(Color.White, Math.Max(2f, Px(2.5)));
        g.DrawLines(pen, [new PointF(x + s * 0.1f, y + s * 0.55f), new PointF(x + s * 0.4f, y + s * 0.82f), new PointF(x + s * 0.9f, y + s * 0.2f)]);
    }
}
