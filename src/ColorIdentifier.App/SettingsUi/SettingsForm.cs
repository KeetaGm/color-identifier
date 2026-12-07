using ColorIdentifier.App.Symbols;
using ColorIdentifier.Core.Localization;
using ColorIdentifier.Core.Naming;
using ColorIdentifier.Core.Settings;
using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.App.SettingsUi;

/// <summary>Settings window: hotkeys, name detail level, color → symbol table and key panel opacity.</summary>
public sealed class SettingsForm : Form
{
    private readonly AppSettings _work;
    private readonly UiText _t;
    private readonly ComboBox _language = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };
    private readonly HotkeyBox _pickBox = new(), _markBox = new(), _panelBox = new(), _captureBox = new();
    private readonly RadioButton[] _levels = new RadioButton[3];
    private readonly Dictionary<BasicColor, ComboBox> _shapeBoxes = [];
    private readonly TrackBar _opacity = new() { Minimum = 30, Maximum = 100, TickFrequency = 10, Width = 220 };
    private readonly Label _opacityValue = new() { AutoSize = true };
    private readonly CheckBox _startWithWindows = new() { AutoSize = true };

    private SettingsForm(AppSettings current)
    {
        _work = current.Clone();
        _t = UiText.For(_work.Language);
        Text = _t.SettingsTitle;
        Font = new Font("Segoe UI", 10f);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);
        TopMost = true;

        var root = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            WrapContents = false,
        };
        var columns = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        var left = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        left.Controls.Add(LanguageGroup());
        left.Controls.Add(HotkeyGroup());
        left.Controls.Add(LevelGroup());
        left.Controls.Add(PanelGroup());
        left.Controls.Add(StartupGroup());
        columns.Controls.Add(left);
        columns.Controls.Add(SymbolGroup());
        root.Controls.Add(columns);
        root.Controls.Add(Buttons());
        Controls.Add(root);

        LoadValues(_work);
    }

    /// <summary>Shows the window; returns the edited settings, or null when cancelled.</summary>
    public static AppSettings? Edit(AppSettings current)
    {
        var work = current;
        while (true)
        {
            using var f = new SettingsForm(work);
            var result = f.ShowDialog();
            // Changing the language reopens the window in that language, keeping the other edits.
            if (result == DialogResult.Retry) { work = f._work; continue; }
            return result == DialogResult.OK ? f._work : null;
        }
    }

    private GroupBox LanguageGroup()
    {
        _language.Items.AddRange(["ไทย (Thai)", "English"]);
        _language.SelectedIndex = _work.Language == Language.English ? 1 : 0;
        _language.SelectedIndexChanged += (_, _) =>
        {
            var chosen = _language.SelectedIndex == 1 ? Language.English : Language.Thai;
            if (chosen == _work.Language) return;
            Collect();
            _work.Language = chosen;
            DialogResult = DialogResult.Retry;
        };
        // A bare control docked in an auto-sizing group box gets no size; wrap it like the other groups.
        var p = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        p.Controls.Add(_language);
        return Group(_t.GroupLanguage, p);
    }

    private GroupBox HotkeyGroup()
    {
        var t = Table(2);
        AddRow(t, _t.HotkeyPick, _pickBox);
        AddRow(t, _t.HotkeyMark, _markBox);
        AddRow(t, _t.HotkeyPanel, _panelBox);
        AddRow(t, _t.HotkeyCapture, _captureBox);
        t.Controls.Add(new Label
        {
            Text = _t.HotkeyHelp,
            AutoSize = true,
            ForeColor = Color.DimGray,
        });
        t.SetColumnSpan(t.Controls[^1], 2);
        return Group(_t.GroupHotkeys, t);
    }

    private GroupBox LevelGroup()
    {
        var p = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        string[] samples = [_t.ColorPhrase(BasicColor.Red.Name(_work.Language)), "Indian Red", "Indian Red #CD5C5C"];
        for (int i = 0; i < 3; i++)
        {
            _levels[i] = new RadioButton { Text = $"{_t.LevelLabel(i + 1)}:  {samples[i]}", AutoSize = true };
            p.Controls.Add(_levels[i]);
        }
        return Group(_t.GroupDetail, p);
    }

    private GroupBox PanelGroup()
    {
        var p = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        p.Controls.Add(new Label { Text = _t.PanelOpacity, AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
        p.Controls.Add(_opacity);
        p.Controls.Add(_opacityValue);
        _opacityValue.Margin = new Padding(3, 8, 3, 3);
        _opacity.ValueChanged += (_, _) => _opacityValue.Text = $"{_opacity.Value}%";
        return Group(_t.GroupPanel, p);
    }

    private GroupBox StartupGroup()
    {
        _startWithWindows.Text = _t.StartWithWindows;
        var p = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        p.Controls.Add(_startWithWindows);
        return Group(_t.GroupStartup, p);
    }

    private GroupBox SymbolGroup()
    {
        var t = Table(4);
        foreach (var color in Enum.GetValues<BasicColor>())
        {
            var rgb = BasicPalette.Representative(color);
            var swatch = new Panel
            {
                Size = new Size(18, 18),
                BackColor = Color.FromArgb(rgb.R, rgb.G, rgb.B),
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(3, 6, 3, 3),
            };
            var name = new Label { Text = color.Name(_work.Language), AutoSize = true, Margin = new Padding(3, 6, 12, 3) };
            var combo = ShapeCombo();
            var preview = new Panel { Size = new Size(56, 26) };
            preview.Paint += (_, e) =>
            {
                if (SelectedShape(combo) is not { } shape) return;
                SymbolRenderer.Draw(e.Graphics, new SymbolMark(shape, true, null), new PointF(14, 13), 18);
                SymbolRenderer.Draw(e.Graphics, new SymbolMark(shape, false, null), new PointF(40, 13), 18);
            };
            combo.SelectedIndexChanged += (_, _) => preview.Invalidate();
            _shapeBoxes[color] = combo;
            t.Controls.AddRange([swatch, name, combo, preview]);
        }
        return Group(_t.GroupSymbols, t);
    }

    private ComboBox ShapeCombo()
    {
        var combo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 22,
            Width = 190,
        };
        combo.Items.Add(_t.NoSymbol);
        foreach (var s in Enum.GetValues<SymbolShape>()) combo.Items.Add(s);
        combo.DrawItem += (_, e) =>
        {
            e.DrawBackground();
            if (e.Index < 0) return;
            var item = combo.Items[e.Index];
            int textX = e.Bounds.X + 4;
            string text = _t.NoSymbol;
            if (item is SymbolShape shape)
            {
                SymbolRenderer.Draw(e.Graphics, new SymbolMark(shape, true, null),
                    new PointF(e.Bounds.X + 13, e.Bounds.Y + e.Bounds.Height / 2f), 16);
                textX = e.Bounds.X + 28;
                text = _t.ShapeNames[shape];
            }
            TextRenderer.DrawText(e.Graphics, text, combo.Font, new Point(textX, e.Bounds.Y + 2), e.ForeColor);
            e.DrawFocusRectangle();
        };
        return combo;
    }

    private FlowLayoutPanel Buttons()
    {
        var p = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(3, 12, 3, 3) };
        var save = new Button { Text = _t.Save, AutoSize = true };
        var cancel = new Button { Text = _t.Cancel, AutoSize = true, DialogResult = DialogResult.Cancel };
        var reset = new Button { Text = _t.Reset, AutoSize = true };
        save.Click += (_, _) => TrySave();
        reset.Click += (_, _) =>
        {
            var d = AppSettings.CreateDefault();
            d.KeyPanel = _work.KeyPanel;
            d.Language = _work.Language;
            d.StartWithWindows = _work.StartWithWindows; // "defaults" don't touch Windows' start-up list
            LoadValues(d);
        };
        p.Controls.AddRange([save, cancel, reset]);
        AcceptButton = save;
        CancelButton = cancel;
        return p;
    }

    private void LoadValues(AppSettings s)
    {
        _pickBox.Hotkey = s.PickColor;
        _markBox.Hotkey = s.MarkSymbols;
        _panelBox.Hotkey = s.ToggleKeyPanel;
        _captureBox.Hotkey = s.CaptureMarked;
        _levels[(int)s.DetailLevel - 1].Checked = true;
        foreach (var (color, combo) in _shapeBoxes)
            combo.SelectedIndex = s.Symbols.GetValueOrDefault(color) is { } shape ? (int)shape + 1 : 0;
        _opacity.Value = (int)Math.Round(Math.Clamp(s.KeyPanel.Opacity, 0.3, 1.0) * 100);
        _opacityValue.Text = $"{_opacity.Value}%";
        _startWithWindows.Checked = s.StartWithWindows;
    }

    private void TrySave()
    {
        var missing = new List<string>();
        if (_pickBox.Hotkey is null) missing.Add(_t.MissingPick);
        if (_markBox.Hotkey is null) missing.Add(_t.MissingMark);
        if (_panelBox.Hotkey is null) missing.Add(_t.MissingPanel);
        if (_captureBox.Hotkey is null) missing.Add(_t.MissingCapture);
        if (missing.Count > 0) { ShowProblems(missing); return; }

        Collect();
        var problems = _work.Validate();
        if (problems.Count > 0) { ShowProblems(problems); return; }
        DialogResult = DialogResult.OK;
    }

    /// <summary>Copies the window's values into the working settings (a cleared hotkey keeps its old value).</summary>
    private void Collect()
    {
        _work.PickColor = _pickBox.Hotkey ?? _work.PickColor;
        _work.MarkSymbols = _markBox.Hotkey ?? _work.MarkSymbols;
        _work.ToggleKeyPanel = _panelBox.Hotkey ?? _work.ToggleKeyPanel;
        _work.CaptureMarked = _captureBox.Hotkey ?? _work.CaptureMarked;
        _work.DetailLevel = (DetailLevel)(Array.FindIndex(_levels, r => r.Checked) + 1);
        foreach (var (color, combo) in _shapeBoxes) _work.Symbols[color] = SelectedShape(combo);
        _work.KeyPanel.Opacity = _opacity.Value / 100.0;
        _work.StartWithWindows = _startWithWindows.Checked;
    }

    private void ShowProblems(IEnumerable<string> problems) =>
        MessageBox.Show(this, string.Join("\n", problems), _t.CannotSave, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private static SymbolShape? SelectedShape(ComboBox c) => c.SelectedItem as SymbolShape?;

    private static TableLayoutPanel Table(int columns) => new()
    {
        ColumnCount = columns,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        Dock = DockStyle.Fill,
    };

    private static void AddRow(TableLayoutPanel t, string label, Control c)
    {
        t.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(3, 7, 12, 3) });
        t.Controls.Add(c);
    }

    private static GroupBox Group(string title, Control content)
    {
        var g = new GroupBox
        {
            Text = title,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(8),
            Margin = new Padding(3, 3, 9, 9),
        };
        content.Dock = DockStyle.Fill;
        g.Controls.Add(content);
        return g;
    }

    /// <summary>Read-only text box that records the next key combination pressed in it.</summary>
    private sealed class HotkeyBox : TextBox
    {
        private Hotkey? _hotkey;

        public HotkeyBox()
        {
            ReadOnly = true;
            BackColor = SystemColors.Window;
            Width = 160;
            ShortcutsEnabled = false;
        }

        public Hotkey? Hotkey
        {
            get => _hotkey;
            set { _hotkey = value; Text = value?.ToString() ?? ""; }
        }

        protected override bool IsInputKey(Keys keyData) => true;

        protected override void OnKeyDown(KeyEventArgs e)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
            if (e.KeyCode == Keys.Back && e.Modifiers == Keys.None) { Hotkey = null; return; }
            if (e.KeyCode == Keys.Tab && e.Modifiers == Keys.None) { Parent?.SelectNextControl(this, true, true, true, true); return; }
            var mods = KeyModifiers.None;
            if (e.Control) mods |= KeyModifiers.Control;
            if (e.Alt) mods |= KeyModifiers.Alt;
            if (e.Shift) mods |= KeyModifiers.Shift;
            int vk = (int)e.KeyCode;
            if (Core.Settings.Hotkey.IsSupportedKey(vk)) Hotkey = new Hotkey(mods, vk);
        }

        // Alt+key arrives as a system key; route it through the same handler.
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if ((keyData & Keys.Alt) != 0 && Focused)
            {
                OnKeyDown(new KeyEventArgs(keyData));
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
