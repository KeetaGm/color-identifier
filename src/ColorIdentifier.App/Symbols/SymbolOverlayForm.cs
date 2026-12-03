using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using ColorIdentifier.App.Capture;
using ColorIdentifier.App.Native;
using ColorIdentifier.Core.Analysis;
using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.App.Symbols;

/// <summary>
/// Click-through window drawing symbols over a marked region plus a small legend box. Closes itself
/// when the content under the region changes (scroll, window switch, move).
/// </summary>
public sealed class SymbolOverlayForm : Form
{
    private readonly RectI _region;
    private AnalysisResult _result;
    private bool _removeMode;
    private readonly Rgb[] _baseline;      // ChangeDetector samples of the marked content
    private Bitmap? _buffer;               // reused for every change check
    private readonly double _scale;
    private Rectangle _legendRect;            // screen coordinates; shrinks as rows are removed
    private readonly System.Windows.Forms.Timer _watch = new() { Interval = 500 };

    public SymbolOverlayForm(RectI region, AnalysisResult result, PixelImage baseline)
    {
        _region = region;
        _result = result;
        _baseline = ChangeDetector.Sample(baseline);
        _scale = ScreenCapture.ScaleAt(region);

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = false;

        var legendSize = MeasureLegend();
        var screen = Screen.FromRectangle(new Rectangle(region.X, region.Y, region.Width, region.Height)).Bounds;
        var pos = LegendLayout.Place(region, legendSize.Width, legendSize.Height,
            new RectI(screen.X, screen.Y, screen.Width, screen.Height), Px(8));
        _legendRect = new Rectangle(pos.X, pos.Y, legendSize.Width, legendSize.Height);
        Bounds = Rectangle.Union(new Rectangle(region.X, region.Y, region.Width, region.Height), _legendRect);

        _watch.Tick += (_, _) => CheckForChange();
    }

    /// <summary>The legend box, in screen coordinates.</summary>
    public Rectangle LegendBounds => _legendRect;

    /// <summary>
    /// In remove mode the drawn symbols and the legend take clicks (transparent pixels still pass clicks
    /// through): clicking a symbol removes it, clicking a legend row removes that color. Otherwise the whole
    /// window is click-through.
    /// </summary>
    public bool RemoveMode
    {
        get => _removeMode;
        set
        {
            if (_removeMode == value) return;
            _removeMode = value;
            var ex = (long)NativeMethods.GetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE);
            ex = value ? ex & ~NativeMethods.WS_EX_TRANSPARENT : ex | NativeMethods.WS_EX_TRANSPARENT;
            NativeMethods.SetWindowLongPtr(Handle, NativeMethods.GWL_EXSTYLE, (IntPtr)ex);
            Cursor = value ? Cursors.Hand : Cursors.Default;
            Redraw();
        }
    }

    /// <summary>DPI scale (DPI / 96) of the monitor the marks are on.</summary>
    public double DpiScale => _scale;

    /// <summary>
    /// What the user sees: the screen under the marks and legend (this window is excluded from captures) with
    /// the symbols and legend drawn on top.
    /// </summary>
    public Bitmap Snapshot()
    {
        var area = new RectI(Left, Top, Width, Height);
        var shot = ScreenCapture.NewBuffer(area);
        ScreenCapture.CaptureInto(shot, area);
        using var layer = Render(forSnapshot: true);
        using var g = Graphics.FromImage(shot);
        g.DrawImage(layer, new Rectangle(0, 0, layer.Width, layer.Height)); // explicit size: no DPI rescaling
        return shot;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= LayeredWindow.ClickThroughExStyle;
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
        Redraw();
        _watch.Start();
    }

    private void Redraw()
    {
        using var bmp = Render(forSnapshot: false);
        LayeredWindow.Update(this, bmp);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!_removeMode || e.Button != MouseButtons.Left) return;

        AnalysisResult? next = null;
        var box = LegendBox();
        if (box.Contains(e.Location))
        {
            int row = (e.Y - box.Y - Px(6)) / RowHeight;
            if (row >= 0 && row < _result.Legend.Count) next = MarkRemoval.RemoveColor(_result, _result.Legend[row].Mark);
        }
        else
        {
            var p = new PointI(e.X + Left - _region.X, e.Y + Top - _region.Y);
            next = MarkRemoval.RemoveAt(_result, p, Px(3));
        }
        if (next is null) return;

        _result = next;
        if (_result.Placements.Count == 0) { Close(); return; }
        _legendRect = _legendRect with { Height = MeasureLegend().Height };
        Redraw();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _watch.Dispose();
        _buffer?.Dispose();
        base.OnFormClosed(e);
    }

    private void CheckForChange()
    {
        try
        {
            _buffer ??= ScreenCapture.NewBuffer(_region);
            ScreenCapture.CaptureInto(_buffer, _region);
            if (ChangeDetector.HasChanged(_baseline, ScreenCapture.Sample(_buffer, ChangeDetector.Step))) Close();
        }
        catch (Exception ex) when (ex is ExternalException or ArgumentException or InvalidOperationException)
        {
            Close(); // e.g. the desktop is locked; the marks can no longer be trusted
        }
    }

    private int Px(double v) => (int)Math.Round(v * _scale);

    private Font LegendFont() => new("Segoe UI", (float)(15 * _scale), FontStyle.Regular, GraphicsUnit.Pixel);

    private int RowHeight => Px(24);

    private Size MeasureLegend()
    {
        using var font = LegendFont();
        using var tmp = new Bitmap(1, 1);
        using var g = Graphics.FromImage(tmp);
        int textW = _result.Legend.Select(l => (int)Math.Ceiling(g.MeasureString(l.Label, font).Width)).DefaultIfEmpty(0).Max();
        // The last part leaves room for the ✕ shown on each row in remove mode.
        int w = Px(8) + Px(18) + Px(6) + Px(14) + Px(8) + textW + Px(8) + Px(20);
        int h = Px(6) + RowHeight * _result.Legend.Count + Px(6);
        return new Size(w, h);
    }

    private Rectangle LegendBox() =>
        new(_legendRect.X - Left, _legendRect.Y - Top, _legendRect.Width - 1, _legendRect.Height - 1);

    /// <param name="forSnapshot">Leaves out remove-mode decorations, so captures show only the marks.</param>
    private Bitmap Render(bool forSnapshot)
    {
        var bmp = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        int ox = _region.X - Left, oy = _region.Y - Top;
        foreach (var p in _result.Placements)
            SymbolRenderer.Draw(g, p.Mark, new PointF(ox + p.Center.X, oy + p.Center.Y), p.Size);

        var box = LegendBox();
        bool decorate = _removeMode && !forSnapshot;
        using (var bg = new SolidBrush(Color.FromArgb(230, Color.White))) g.FillRectangle(bg, box);
        using (var border = new Pen(decorate ? Color.FromArgb(200, 40, 40) : Color.Gray, decorate ? Math.Max(2, Px(2)) : 1))
            g.DrawRectangle(border, box);

        using var font = LegendFont();
        int y = box.Y + Px(6);
        foreach (var entry in _result.Legend)
        {
            int x = box.X + Px(8);
            float mid = y + RowHeight / 2f;
            SymbolRenderer.Draw(g, entry.Mark, new PointF(x + Px(9), mid), Px(18));
            x += Px(18) + Px(6);
            var sw = new Rectangle(x, (int)(mid - Px(7)), Px(14), Px(14));
            using (var swatch = new SolidBrush(Color.FromArgb(entry.Color.R, entry.Color.G, entry.Color.B)))
                g.FillRectangle(swatch, sw);
            g.DrawRectangle(Pens.DimGray, sw);
            x += Px(14) + Px(8);
            var textSize = g.MeasureString(entry.Label, font);
            g.DrawString(entry.Label, font, Brushes.Black, x, mid - textSize.Height / 2);
            if (decorate)
            {
                float cx = box.Right - Px(12), r = Px(5);
                using var pen = new Pen(Color.FromArgb(200, 40, 40), Math.Max(2, Px(2)));
                g.DrawLine(pen, cx - r, mid - r, cx + r, mid + r);
                g.DrawLine(pen, cx - r, mid + r, cx + r, mid - r);
            }
            y += RowHeight;
        }
        return bmp;
    }
}
