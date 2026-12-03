using ColorIdentifier.App.Capture;
using ColorIdentifier.App.Native;
using ColorIdentifier.Core.Analysis;
using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.App.Picking;

/// <summary>Small popup next to the cursor with a swatch and the color name. Hides itself after 3 s.</summary>
public sealed class ColorPopupForm : Form
{
    private static ColorPopupForm? _current;
    private readonly string _text;
    private readonly string _copiedText;
    private readonly Label _label;
    private readonly Font _font;
    private readonly Font _noteFont;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 3000 };

    /// <param name="scale">DPI scale (DPI / 96) of the monitor the popup appears on.</param>
    /// <param name="copiedText">Shown after the popup is clicked to copy, e.g. "Copied".</param>
    /// <param name="note">Optional small second line, e.g. "Copied".</param>
    private ColorPopupForm(Rgb color, string text, double scale, string copiedText, string? note)
    {
        _copiedText = copiedText;
        int Px(double v) => (int)Math.Round(v * scale);
        _text = text;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None; // sized explicitly for the target monitor below
        ShowInTaskbar = false;
        TopMost = true;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Color.White;
        Padding = new Padding(Px(8));
        Cursor = Cursors.Hand;

        var layout = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            BackColor = Color.White,
            Margin = Padding.Empty,
        };
        var swatch = new Panel
        {
            Size = new Size(Px(32), Px(32)),
            BackColor = Color.FromArgb(color.R, color.G, color.B),
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 0, Px(8), 0),
        };
        // 16 pt at this monitor's DPI, in pixels, so the text is the same physical size on every screen.
        _font = new Font("Segoe UI", (float)(16 * 96 / 72.0 * scale), FontStyle.Bold, GraphicsUnit.Pixel);
        _label = new Label
        {
            AutoSize = true,
            Text = text,
            Font = _font,
            ForeColor = Color.Black,
            Margin = new Padding(0, Px(2), 0, 0),
        };
        var texts = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            BackColor = Color.White,
            Margin = Padding.Empty,
        };
        texts.Controls.Add(_label);
        _noteFont = new Font("Segoe UI", (float)(12 * scale), FontStyle.Regular, GraphicsUnit.Pixel);
        var noteLabel = new Label
        {
            AutoSize = true,
            Text = note ?? "",
            Visible = note is not null,
            Font = _noteFont,
            ForeColor = Color.DimGray,
            Margin = Padding.Empty,
        };
        texts.Controls.Add(noteLabel);
        layout.Controls.Add(swatch);
        layout.Controls.Add(texts);
        Controls.Add(layout);

        foreach (Control c in new Control[] { this, layout, swatch, texts, _label, noteLabel }) c.Click += (_, _) => CopyText();
        _timer.Tick += (_, _) => Close();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TOPMOST | NativeMethods.WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        // Already sized for its monitor; don't let WinForms rescale it on the way there.
        if (m.Msg == NativeMethods.WM_DPICHANGED) { m.Result = IntPtr.Zero; return; }
        base.WndProc(ref m);
    }

    public static void ShowAt(PointI screen, Rgb color, string text, string copiedText, string? note = null)
    {
        _current?.Close();
        var scale = ScreenCapture.ScaleAt(new RectI(screen.X, screen.Y, 1, 1));
        var f = new ColorPopupForm(color, text, scale, copiedText, note);
        _current = f;
        f.FormClosed += (_, _) =>
        {
            if (_current == f) _current = null;
            f._timer.Dispose();
            f._font.Dispose();
            f._noteFont.Dispose();
        };

        // Lay out and position before the window is ever visible, so it doesn't flash elsewhere first.
        var size = f.GetPreferredSize(Size.Empty);
        var area = Screen.FromPoint(new Point(screen.X, screen.Y)).WorkingArea;
        int gap = (int)Math.Round(16 * scale);
        int x = screen.X + gap, y = screen.Y + gap;
        if (x + size.Width > area.Right) x = screen.X - gap - size.Width;
        if (y + size.Height > area.Bottom) y = screen.Y - gap - size.Height;
        f.Location = new Point(Math.Max(area.Left, x), Math.Max(area.Top, y));
        f.Opacity = 0;
        f.Show();
        // Keeps the popup out of the symbol overlay's change detection and out of later captures.
        LayeredWindow.ExcludeFromCapture(f);
        f.Opacity = 1;
        f._timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.DrawRectangle(Pens.DimGray, 0, 0, Width - 1, Height - 1);
    }

    private void CopyText()
    {
        try
        {
            Clipboard.SetText(_text);
            _label.Text = _copiedText;
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // Clipboard busy; leave the text as is.
        }
        _timer.Stop();
        _timer.Start();
    }
}
