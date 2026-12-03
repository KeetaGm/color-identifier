using ColorIdentifier.App.Capture;
using ColorIdentifier.App.KeyPanel;
using ColorIdentifier.App.Native;
using ColorIdentifier.App.Picking;
using ColorIdentifier.App.SettingsUi;
using ColorIdentifier.App.Symbols;
using ColorIdentifier.Core.Analysis;
using ColorIdentifier.Core.Naming;
using ColorIdentifier.Core.Settings;

namespace ColorIdentifier.App;

/// <summary>Background app living in the notification area; owns hotkeys and all modes.</summary>
public sealed class TrayApp : ApplicationContext
{
    private const string AppTitle = "ตัวช่วยบอกสี";

    private readonly SettingsStore _store = new(SettingsStore.DefaultPath);
    private readonly NotifyIcon _tray;
    private readonly HotkeyManager _hotkeys = new();
    private AppSettings _settings;
    private bool _busy;
    private SymbolOverlayForm? _overlay;
    private EscKeyWatcher? _esc;
    private KeyPanelForm? _keyPanel;

    public TrayApp()
    {
        _settings = _store.Load();

        var menu = new ContextMenuStrip();
        menu.Items.Add("ดูสี", null, (_, _) => PickColor());
        menu.Items.Add("แปะสัญลักษณ์", null, (_, _) => MarkSymbols());
        menu.Items.Add("ลบสัญลักษณ์", null, (_, _) => ClearSymbols());
        menu.Items.Add("แสดง/ซ่อนแผงสัญลักษณ์", null, (_, _) => ToggleKeyPanel());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("ตั้งค่า…", null, (_, _) => OpenSettings());
        menu.Items.Add("ออก", null, (_, _) => ExitThread());
        // While a picker or the settings window is open, the menu would act behind it.
        menu.Opening += (_, e) => e.Cancel = _busy;

        _tray = new NotifyIcon
        {
            Icon = LoadAppIcon(),
            Text = AppTitle,
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => PickColor();

        _hotkeys.Pressed += OnHotkey;
        bool hotkeysOk = RegisterHotkeys();
        if (_settings.KeyPanel.Visible) KeyPanel.Show();
        if (!hotkeysOk)
        {
            // Open settings once the message loop is running.
            var once = new System.Windows.Forms.Timer { Interval = 500 };
            once.Tick += (_, _) => { once.Dispose(); OpenSettings(); };
            once.Start();
        }
    }

    public void ReloadSettings(AppSettings s)
    {
        _settings = s;
        _keyPanel?.ApplySettings(s);
    }

    private void OnHotkey(HotkeyAction action)
    {
        switch (action)
        {
            case HotkeyAction.PickColor: PickColor(); break;
            case HotkeyAction.MarkSymbols: MarkSymbols(); break;
            case HotkeyAction.ToggleKeyPanel: ToggleKeyPanel(); break;
        }
    }

    /// <returns>True when every hotkey was registered.</returns>
    private bool RegisterHotkeys()
    {
        var failed = _hotkeys.RegisterAll(_settings);
        if (failed.Count == 0) return true;
        var names = string.Join(", ", failed.Select(a => HotkeyOf(a).ToString()));
        ShowBalloon($"คีย์ลัด {names} ถูกโปรแกรมอื่นใช้อยู่ กรุณาตั้งใหม่", ToolTipIcon.Warning);
        return false;
    }

    private Hotkey HotkeyOf(HotkeyAction a) => a switch
    {
        HotkeyAction.PickColor => _settings.PickColor,
        HotkeyAction.MarkSymbols => _settings.MarkSymbols,
        _ => _settings.ToggleKeyPanel,
    };

    private void PickColor()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            using var frozen = ScreenCapture.CaptureVirtualScreen();
            var level = _settings.DetailLevel;
            if (CaptureOverlayForm.PickPoint(frozen, c => ColorNamer.Describe(c, level)) is not { } screen) return;
            var p = CoordinateMap.ToImage(screen, ScreenCapture.VirtualScreen);
            if (p.X < 0 || p.Y < 0 || p.X >= frozen.Width || p.Y >= frozen.Height) return;
            var px = frozen.GetPixel(p.X, p.Y);
            var color = new Core.Colors.Rgb(px.R, px.G, px.B);
            var name = ColorNamer.Describe(color, level);
            // The name was already shown live; clicking means "keep it", so copy it.
            bool copied;
            try { Clipboard.SetText(name); copied = true; }
            catch (System.Runtime.InteropServices.ExternalException) { copied = false; }
            ColorPopupForm.ShowAt(screen, color, name, copied ? "คัดลอกแล้ว" : null);
        }
        finally
        {
            _busy = false;
        }
    }

    private void MarkSymbols()
    {
        if (_overlay is not null) { ClearSymbols(); return; }
        if (_busy) return;
        _busy = true;
        try
        {
            RectI region;
            PixelImage image;
            bool panelWasVisible = _keyPanel?.Visible == true;
            using (var frozen = ScreenCapture.CaptureVirtualScreen())
            {
                // The panel is excluded from captures, but it would sit above the selection window.
                if (panelWasVisible) _keyPanel!.Hide();
                RectI? pickedOrNull;
                try { pickedOrNull = CaptureOverlayForm.PickRectangle(frozen); }
                finally { if (panelWasVisible) _keyPanel!.Show(); }
                if (pickedOrNull is not { } picked) return;
                if (picked.Width < 10 || picked.Height < 10)
                {
                    ShowBalloon("ไม่พบสีที่ต้องแปะในกรอบนี้", ToolTipIcon.Info);
                    return;
                }
                region = picked;
                var origin = CoordinateMap.ToImage(new PointI(region.X, region.Y), ScreenCapture.VirtualScreen);
                image = ScreenCapture.ToPixelImage(frozen, new RectI(origin.X, origin.Y, region.Width, region.Height));
            }

            var options = new AnalyzerOptions { Scale = ScreenCapture.ScaleAt(region) };
            AnalysisResult result;
            Cursor.Current = Cursors.WaitCursor;
            try { result = ChartAnalyzer.Analyze(image, _settings.Symbols, options); }
            finally { Cursor.Current = Cursors.Default; }

            if (result.TooManyColors)
            {
                ShowBalloon("กรอบนี้มีสีมากเกินไป (เช่น มีรูปภาพ) ลองลากกรอบให้พอดีกับกราฟ", ToolTipIcon.Info);
                return;
            }
            if (result.Placements.Count == 0)
            {
                ShowBalloon("ไม่พบสีที่ต้องแปะในกรอบนี้", ToolTipIcon.Info);
                return;
            }

            var overlay = new SymbolOverlayForm(region, result, image);
            overlay.FormClosed += (_, _) =>
            {
                if (_overlay != overlay) return;
                _overlay = null;
                _esc?.Dispose();
                _esc = null;
            };
            _overlay = overlay;
            _esc = new EscKeyWatcher();
            _esc.EscPressed += ClearSymbols;
            overlay.Show();
        }
        finally
        {
            _busy = false;
        }
    }

    private void ClearSymbols() => _overlay?.Close();

    private void ToggleKeyPanel()
    {
        if (_busy) return; // the panel would appear above the picker or the settings window
        var panel = KeyPanel;
        if (panel.Visible) panel.Hide();
        else panel.Show();
        _settings.KeyPanel.Visible = panel.Visible;
        SaveSettings();
    }

    private KeyPanelForm KeyPanel => _keyPanel ??= new KeyPanelForm(_settings, kp =>
    {
        _settings.KeyPanel = kp;
        SaveSettings();
    });

    private void SaveSettings()
    {
        try { _store.Save(_settings); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ShowBalloon("บันทึกการตั้งค่าไม่สำเร็จ", ToolTipIcon.Warning);
        }
    }

    private void OpenSettings()
    {
        if (_busy) return;
        _busy = true;
        AppSettings? edited = null;
        bool reopen;
        try
        {
            // Our own hotkeys would swallow key combos typed into the hotkey boxes.
            _hotkeys.UnregisterAll();
            edited = SettingsForm.Edit(_settings);
            if (edited is not null)
            {
                edited.KeyPanel.Visible = _keyPanel?.Visible == true;
                edited.KeyPanel.X = _keyPanel?.Left ?? edited.KeyPanel.X;
                edited.KeyPanel.Y = _keyPanel?.Top ?? edited.KeyPanel.Y;
                _settings = edited;
                SaveSettings();
                ReloadSettings(edited);
            }
        }
        finally
        {
            _busy = false;
            // Always re-register, even if the settings window failed.
            reopen = !RegisterHotkeys() && edited is not null;
        }
        if (reopen) OpenSettings();
    }

    private static Icon LoadAppIcon()
    {
        using var stream = typeof(TrayApp).Assembly.GetManifestResourceStream("ColorIdentifier.app.ico");
        return stream is null ? SystemIcons.Application : new Icon(stream, SystemInformation.SmallIconSize);
    }

    private void ShowBalloon(string text, ToolTipIcon icon) => _tray.ShowBalloonTip(5000, AppTitle, text, icon);

    protected override void ExitThreadCore()
    {
        _overlay?.Close();
        _esc?.Dispose();
        _keyPanel?.Dispose();
        _hotkeys.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        base.ExitThreadCore();
    }
}
