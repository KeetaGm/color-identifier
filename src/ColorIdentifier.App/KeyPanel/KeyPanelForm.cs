using System.Drawing.Drawing2D;
using System.Drawing.Text;
using ColorIdentifier.App.Native;
using ColorIdentifier.App.Symbols;
using ColorIdentifier.Core.Localization;
using ColorIdentifier.Core.Naming;
using ColorIdentifier.Core.Settings;
using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.App.KeyPanel;

/// <summary>Always-on-top floating panel listing every color → symbol pair. Draggable and collapsible.</summary>
public sealed class KeyPanelForm : Form
{
    private readonly Action<KeyPanelSettings> _persist;
    private AppSettings _settings;
    private Point? _dragOffset;

    public KeyPanelForm(AppSettings s, Action<KeyPanelSettings> persist)
    {
        _settings = s;
        _persist = persist;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Color.White;
        ApplySettings(s);
        Location = InitialLocation();
    }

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

    public void ApplySettings(AppSettings s)
    {
        _settings = s;
        Opacity = Math.Clamp(s.KeyPanel.Opacity, 0.3, 1.0);
        Size = PanelSize();
        Invalidate();
    }

    private double DpiScale => DeviceDpi / 96.0;
    private int Px(double v) => (int)Math.Round(v * DpiScale);
    private int HeaderHeight => Px(28);
    private int RowHeight => Px(26);

    private IReadOnlyList<(BasicColor Color, SymbolShape Shape)> Rows =>
        _settings.Symbols.Where(kv => kv.Value is not null)
            .OrderBy(kv => kv.Key)
            .Select(kv => (kv.Key, kv.Value!.Value))
            .ToList();

    private Size PanelSize()
    {
        int rows = _settings.KeyPanel.Collapsed ? 0 : Rows.Count;
        return new Size(Px(210), HeaderHeight + rows * RowHeight + (rows > 0 ? Px(6) : 0));
    }

    private Rectangle ToggleButtonRect => new(Width - Px(26), Px(3), Px(22), Px(22));

    private Point InitialLocation()
    {
        var kp = _settings.KeyPanel;
        if (kp.X is { } x && kp.Y is { } y &&
            Screen.AllScreens.Any(sc => sc.WorkingArea.IntersectsWith(new Rectangle(x, y, Width, Height))))
            return new Point(x, y);
        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1024, 768);
        return new Point(area.Right - Width - 16, area.Bottom - Height - 16);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        LayeredWindow.ExcludeFromCapture(this);
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        Size = PanelSize();
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (ToggleButtonRect.Contains(e.Location))
        {
            _settings.KeyPanel.Collapsed = !_settings.KeyPanel.Collapsed;
            Size = PanelSize();
            Invalidate();
            Save();
            return;
        }
        if (e.Y < HeaderHeight) _dragOffset = e.Location;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragOffset is { } off)
        {
            var c = Cursor.Position;
            Location = new Point(c.X - off.X, c.Y - off.Y);
        }
        Cursor = e.Y < HeaderHeight && !ToggleButtonRect.Contains(e.Location) ? Cursors.SizeAll : Cursors.Default;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_dragOffset is null) return;
        _dragOffset = null;
        Save();
    }

    private void Save()
    {
        _settings.KeyPanel.X = Left;
        _settings.KeyPanel.Y = Top;
        _persist(_settings.KeyPanel);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        using (var header = new SolidBrush(Color.FromArgb(40, 40, 40)))
            g.FillRectangle(header, 0, 0, Width, HeaderHeight);
        using var titleFont = new Font("Segoe UI", Px(14), FontStyle.Bold, GraphicsUnit.Pixel);
        var title = UiText.For(_settings.Language).KeyPanelTitle;
        var titleSize = g.MeasureString(title, titleFont);
        g.DrawString(title, titleFont, Brushes.White, Px(8), (HeaderHeight - titleSize.Height) / 2);

        var btn = ToggleButtonRect;
        using (var pen = new Pen(Color.White, Math.Max(2, Px(2))))
        {
            int cy = btn.Y + btn.Height / 2, cx = btn.X + btn.Width / 2, half = Px(6);
            g.DrawLine(pen, cx - half, cy, cx + half, cy);
            if (_settings.KeyPanel.Collapsed) g.DrawLine(pen, cx, cy - half, cx, cy + half);
        }

        if (!_settings.KeyPanel.Collapsed)
        {
            using var font = new Font("Segoe UI", Px(14), FontStyle.Regular, GraphicsUnit.Pixel);
            int y = HeaderHeight + Px(3);
            foreach (var (color, shape) in Rows)
            {
                float mid = y + RowHeight / 2f;
                var rgb = BasicPalette.Representative(color);
                var sw = new Rectangle(Px(8), (int)(mid - Px(8)), Px(16), Px(16));
                using (var b = new SolidBrush(Color.FromArgb(rgb.R, rgb.G, rgb.B))) g.FillRectangle(b, sw);
                g.DrawRectangle(Pens.DimGray, sw);
                var name = color.Name(_settings.Language);
                var ts = g.MeasureString(name, font);
                g.DrawString(name, font, Brushes.Black, Px(32), mid - ts.Height / 2);
                SymbolRenderer.Draw(g, new SymbolMark(shape, true, null), new PointF(Width - Px(52), mid), Px(18));
                SymbolRenderer.Draw(g, new SymbolMark(shape, false, null), new PointF(Width - Px(24), mid), Px(18));
                y += RowHeight;
            }
        }
        g.DrawRectangle(Pens.Gray, 0, 0, Width - 1, Height - 1);
    }
}
