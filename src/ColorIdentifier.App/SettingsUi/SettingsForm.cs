using ColorIdentifier.App.Symbols;
using ColorIdentifier.Core.Naming;
using ColorIdentifier.Core.Settings;
using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.App.SettingsUi;

/// <summary>Settings window: hotkeys, name detail level, color → symbol table and key panel opacity.</summary>
public sealed class SettingsForm : Form
{
    private static readonly Dictionary<SymbolShape, string> ShapeNames = new()
    {
        [SymbolShape.Square] = "สี่เหลี่ยม",
        [SymbolShape.Triangle] = "สามเหลี่ยม",
        [SymbolShape.Circle] = "วงกลม",
        [SymbolShape.Diamond] = "ข้าวหลามตัด",
        [SymbolShape.Star] = "ดาว",
        [SymbolShape.Plus] = "บวก",
        [SymbolShape.Cross] = "กากบาท",
        [SymbolShape.Heart] = "หัวใจ",
        [SymbolShape.Pentagon] = "ห้าเหลี่ยม",
        [SymbolShape.Hexagon] = "หกเหลี่ยม",
        [SymbolShape.TriangleDown] = "สามเหลี่ยมคว่ำ",
        [SymbolShape.Crescent] = "พระจันทร์เสี้ยว",
    };

    private const string NoSymbol = "ไม่ต้องแปะ";

    private readonly AppSettings _work;
    private readonly HotkeyBox _pickBox = new(), _markBox = new(), _panelBox = new();
    private readonly RadioButton[] _levels = new RadioButton[3];
    private readonly Dictionary<BasicColor, ComboBox> _shapeBoxes = [];
    private readonly TrackBar _opacity = new() { Minimum = 30, Maximum = 100, TickFrequency = 10, Width = 220 };
    private readonly Label _opacityValue = new() { AutoSize = true };

    private SettingsForm(AppSettings current)
    {
        _work = current.Clone();
        Text = "ตั้งค่า — ตัวช่วยบอกสี";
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
        left.Controls.Add(HotkeyGroup());
        left.Controls.Add(LevelGroup());
        left.Controls.Add(PanelGroup());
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
        using var f = new SettingsForm(current);
        return f.ShowDialog() == DialogResult.OK ? f._work : null;
    }

    private GroupBox HotkeyGroup()
    {
        var t = Table(2);
        AddRow(t, "ดูสี", _pickBox);
        AddRow(t, "แปะสัญลักษณ์", _markBox);
        AddRow(t, "แสดง/ซ่อนแผง", _panelBox);
        t.Controls.Add(new Label
        {
            Text = "คลิกช่องแล้วกดปุ่มผสม เช่น Ctrl+Alt+C\n(Backspace = ล้าง)",
            AutoSize = true,
            ForeColor = Color.DimGray,
        });
        t.SetColumnSpan(t.Controls[^1], 2);
        return Group("คีย์ลัด", t);
    }

    private GroupBox LevelGroup()
    {
        var p = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        string[] samples = ["สีแดง", "Indian Red", "Indian Red #CD5C5C"];
        for (int i = 0; i < 3; i++)
        {
            _levels[i] = new RadioButton { Text = $"ระดับ {i + 1}:  {samples[i]}", AutoSize = true };
            p.Controls.Add(_levels[i]);
        }
        return Group("ความละเอียดชื่อสี", p);
    }

    private GroupBox PanelGroup()
    {
        var p = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        p.Controls.Add(new Label { Text = "ความทึบของแผง", AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
        p.Controls.Add(_opacity);
        p.Controls.Add(_opacityValue);
        _opacityValue.Margin = new Padding(3, 8, 3, 3);
        _opacity.ValueChanged += (_, _) => _opacityValue.Text = $"{_opacity.Value}%";
        return Group("แผงสัญลักษณ์", p);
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
            var name = new Label { Text = color.Thai(), AutoSize = true, Margin = new Padding(3, 6, 12, 3) };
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
        return Group("สัญลักษณ์ของแต่ละสี", t);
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
        combo.Items.Add(NoSymbol);
        foreach (var s in Enum.GetValues<SymbolShape>()) combo.Items.Add(s);
        combo.DrawItem += (_, e) =>
        {
            e.DrawBackground();
            if (e.Index < 0) return;
            var item = combo.Items[e.Index];
            int textX = e.Bounds.X + 4;
            string text = NoSymbol;
            if (item is SymbolShape shape)
            {
                SymbolRenderer.Draw(e.Graphics, new SymbolMark(shape, true, null),
                    new PointF(e.Bounds.X + 13, e.Bounds.Y + e.Bounds.Height / 2f), 16);
                textX = e.Bounds.X + 28;
                text = ShapeNames[shape];
            }
            TextRenderer.DrawText(e.Graphics, text, combo.Font, new Point(textX, e.Bounds.Y + 2), e.ForeColor);
            e.DrawFocusRectangle();
        };
        return combo;
    }

    private FlowLayoutPanel Buttons()
    {
        var p = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, Margin = new Padding(3, 12, 3, 3) };
        var save = new Button { Text = "บันทึก", AutoSize = true };
        var cancel = new Button { Text = "ยกเลิก", AutoSize = true, DialogResult = DialogResult.Cancel };
        var reset = new Button { Text = "คืนค่าเริ่มต้น", AutoSize = true };
        save.Click += (_, _) => TrySave();
        reset.Click += (_, _) =>
        {
            var d = AppSettings.CreateDefault();
            d.KeyPanel = _work.KeyPanel;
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
        _levels[(int)s.DetailLevel - 1].Checked = true;
        foreach (var (color, combo) in _shapeBoxes)
            combo.SelectedIndex = s.Symbols.GetValueOrDefault(color) is { } shape ? (int)shape + 1 : 0;
        _opacity.Value = (int)Math.Round(Math.Clamp(s.KeyPanel.Opacity, 0.3, 1.0) * 100);
        _opacityValue.Text = $"{_opacity.Value}%";
    }

    private void TrySave()
    {
        var missing = new List<string>();
        if (_pickBox.Hotkey is null) missing.Add("กรุณาตั้งคีย์ลัดดูสี");
        if (_markBox.Hotkey is null) missing.Add("กรุณาตั้งคีย์ลัดแปะสัญลักษณ์");
        if (_panelBox.Hotkey is null) missing.Add("กรุณาตั้งคีย์ลัดแสดง/ซ่อนแผง");
        if (missing.Count > 0) { ShowProblems(missing); return; }

        _work.PickColor = _pickBox.Hotkey!;
        _work.MarkSymbols = _markBox.Hotkey!;
        _work.ToggleKeyPanel = _panelBox.Hotkey!;
        _work.DetailLevel = (DetailLevel)(Array.FindIndex(_levels, r => r.Checked) + 1);
        foreach (var (color, combo) in _shapeBoxes) _work.Symbols[color] = SelectedShape(combo);
        _work.KeyPanel.Opacity = _opacity.Value / 100.0;

        var problems = _work.Validate();
        if (problems.Count > 0) { ShowProblems(problems); return; }
        DialogResult = DialogResult.OK;
    }

    private void ShowProblems(IEnumerable<string> problems) =>
        MessageBox.Show(this, string.Join("\n", problems), "ยังบันทึกไม่ได้", MessageBoxButtons.OK, MessageBoxIcon.Warning);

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
