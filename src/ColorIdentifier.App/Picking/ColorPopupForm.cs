using ColorIdentifier.App.Native;
using ColorIdentifier.Core.Analysis;
using ColorIdentifier.Core.Colors;

namespace ColorIdentifier.App.Picking;

/// <summary>Small popup next to the cursor with a swatch and the color name. Hides itself after 3 s.</summary>
public sealed class ColorPopupForm : Form
{
    private static ColorPopupForm? _current;
    private readonly string _text;
    private readonly Label _label;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 3000 };

    private ColorPopupForm(Rgb color, string text)
    {
        _text = text;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Color.White;
        Padding = new Padding(8);
        Cursor = Cursors.Hand;

        var layout = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            BackColor = Color.White,
        };
        var swatch = new Panel
        {
            Size = new Size(32, 32),
            BackColor = Color.FromArgb(color.R, color.G, color.B),
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 0, 8, 0),
        };
        _label = new Label
        {
            AutoSize = true,
            Text = text,
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            ForeColor = Color.Black,
            Margin = new Padding(0, 2, 0, 0),
        };
        layout.Controls.Add(swatch);
        layout.Controls.Add(_label);
        Controls.Add(layout);

        foreach (Control c in new Control[] { this, layout, swatch, _label }) c.Click += (_, _) => CopyText();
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

    public static void ShowAt(PointI screen, Rgb color, string text)
    {
        _current?.Close();
        var f = new ColorPopupForm(color, text);
        _current = f;
        f.FormClosed += (_, _) => { if (_current == f) _current = null; f._timer.Dispose(); };
        f.Show();
        // Keeps the popup out of the symbol overlay's change detection and out of later captures.
        LayeredWindow.ExcludeFromCapture(f);
        var area = Screen.FromPoint(new Point(screen.X, screen.Y)).WorkingArea;
        int x = screen.X + 16, y = screen.Y + 16;
        if (x + f.Width > area.Right) x = screen.X - 16 - f.Width;
        if (y + f.Height > area.Bottom) y = screen.Y - 16 - f.Height;
        f.Location = new Point(Math.Max(area.Left, x), Math.Max(area.Top, y));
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
            _label.Text = "คัดลอกแล้ว";
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            // Clipboard busy; leave the text as is.
        }
        _timer.Stop();
        _timer.Start();
    }
}
