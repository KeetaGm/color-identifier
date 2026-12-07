using ColorIdentifier.App.Capture;
using ColorIdentifier.App.KeyPanel;
using ColorIdentifier.App.Native;
using ColorIdentifier.App.Picking;
using ColorIdentifier.App.SettingsUi;
using ColorIdentifier.App.Symbols;
using ColorIdentifier.Core.Analysis;
using ColorIdentifier.Core.Localization;
using ColorIdentifier.Core.Naming;
using ColorIdentifier.Core.Settings;
using ColorIdentifier.Core.Startup;

namespace ColorIdentifier.App;

/// <summary>Background app living in the notification area; owns hotkeys and all modes.</summary>
public sealed class TrayApp : ApplicationContext
{

    private readonly SettingsStore _store = new(SettingsStore.DefaultPath);
    private readonly NotifyIcon _tray;
    private readonly HotkeyManager _hotkeys = new();
    private readonly StartupRegistration _startup =
        new(new RegistryRunKey(), Environment.ProcessPath ?? Application.ExecutablePath);
    private AppSettings _settings;
    private bool _busy;
    private SymbolOverlayForm? _overlay;
    private EscKeyWatcher? _esc;
    private KeyPanelForm? _keyPanel;
    private OverlayToolbarForm? _toolbar;
    private string? _balloonOpensFile;   // a snapshot balloon opens the saved image when clicked
    private ToolStripItem? _captureItem;

    private UiText T => UiText.For(_settings.Language);

    public TrayApp()
    {
        _settings = _store.Load();

        AppText.Current = T;

        _tray = new NotifyIcon
        {
            Icon = LoadAppIcon(),
            Text = T.AppTitle,
            ContextMenuStrip = BuildMenu(),
            Visible = true,
        };
        _tray.DoubleClick += (_, _) => PickColor();
        _tray.BalloonTipClicked += (_, _) => OpenSnapshot();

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
        AppText.Current = T;
        _keyPanel?.ApplySettings(s);
        var old = _tray.ContextMenuStrip;
        _tray.ContextMenuStrip = BuildMenu();
        old?.Dispose();
        _tray.Text = T.AppTitle;
    }

    private ContextMenuStrip BuildMenu()
    {
        var t = T;
        var menu = new ContextMenuStrip();
        menu.Items.Add(t.MenuPick, null, (_, _) => PickColor());
        menu.Items.Add(t.MenuMark, null, (_, _) => MarkSymbols());
        menu.Items.Add(t.MenuClear, null, (_, _) => ClearSymbols());
        _captureItem = menu.Items.Add(t.MenuCapture, null, (_, _) => CaptureMarked());
        menu.Items.Add(t.MenuTogglePanel, null, (_, _) => ToggleKeyPanel());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(t.MenuSettings, null, (_, _) => OpenSettings());
        menu.Items.Add(t.MenuExit, null, (_, _) => ExitThread());
        // While a picker or the settings window is open, the menu would act behind it.
        menu.Opening += (_, e) =>
        {
            e.Cancel = _busy;
            if (_captureItem is not null) _captureItem.Enabled = _overlay is not null;
        };
        return menu;
    }

    private void OnHotkey(HotkeyAction action)
    {
        switch (action)
        {
            case HotkeyAction.PickColor: PickColor(); break;
            case HotkeyAction.MarkSymbols: MarkSymbols(); break;
            case HotkeyAction.ToggleKeyPanel: ToggleKeyPanel(); break;
            case HotkeyAction.CaptureMarked: CaptureMarked(); break;
        }
    }

    /// <returns>True when every hotkey was registered.</returns>
    private bool RegisterHotkeys()
    {
        var failed = _hotkeys.RegisterAll(_settings);
        if (failed.Count == 0) return true;
        var names = string.Join(", ", failed.Select(a => HotkeyOf(a).ToString()));
        ShowBalloon(T.HotkeysTaken(names), ToolTipIcon.Warning);
        return false;
    }

    private Hotkey HotkeyOf(HotkeyAction a) => a switch
    {
        HotkeyAction.PickColor => _settings.PickColor,
        HotkeyAction.MarkSymbols => _settings.MarkSymbols,
        HotkeyAction.ToggleKeyPanel => _settings.ToggleKeyPanel,
        _ => _settings.CaptureMarked,
    };

    private void PickColor()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            using var frozen = ScreenCapture.CaptureVirtualScreen();
            var level = _settings.DetailLevel;
            var language = _settings.Language;
            if (CaptureOverlayForm.PickPoint(frozen, c => ColorNamer.Describe(c, level, language), T) is not { } screen) return;
            var p = CoordinateMap.ToImage(screen, ScreenCapture.VirtualScreen);
            if (p.X < 0 || p.Y < 0 || p.X >= frozen.Width || p.Y >= frozen.Height) return;
            var px = frozen.GetPixel(p.X, p.Y);
            var color = new Core.Colors.Rgb(px.R, px.G, px.B);
            var name = ColorNamer.Describe(color, level, language);
            // The name was already shown live; clicking means "keep it", so copy it.
            bool copied;
            try { Clipboard.SetText(name); copied = true; }
            catch (System.Runtime.InteropServices.ExternalException) { copied = false; }
            ColorPopupForm.ShowAt(screen, color, name, T.Copied, copied ? T.Copied : null);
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
                try { pickedOrNull = CaptureOverlayForm.PickRectangle(frozen, T); }
                finally { if (panelWasVisible) _keyPanel!.Show(); }
                if (pickedOrNull is not { } picked) return;
                if (picked.Width < 10 || picked.Height < 10)
                {
                    ShowBalloon(T.NothingToMark, ToolTipIcon.Info);
                    return;
                }
                region = picked;
                var origin = CoordinateMap.ToImage(new PointI(region.X, region.Y), ScreenCapture.VirtualScreen);
                image = ScreenCapture.ToPixelImage(frozen, new RectI(origin.X, origin.Y, region.Width, region.Height));
            }

            var options = new AnalyzerOptions { Scale = ScreenCapture.ScaleAt(region), Language = _settings.Language };
            AnalysisResult result;
            Cursor.Current = Cursors.WaitCursor;
            try { result = ChartAnalyzer.Analyze(image, _settings.Symbols, options); }
            finally { Cursor.Current = Cursors.Default; }

            if (result.TooManyColors)
            {
                ShowBalloon(T.TooManyColors, ToolTipIcon.Info);
                return;
            }
            if (result.Placements.Count == 0)
            {
                ShowBalloon(T.NothingToMark, ToolTipIcon.Info);
                return;
            }

            var overlay = new SymbolOverlayForm(region, result, image);
            overlay.FormClosed += (_, _) =>
            {
                if (_overlay != overlay) return;
                _overlay = null;
                _esc?.Dispose();
                _esc = null;
                _toolbar?.Close();
                _toolbar = null;
            };
            _overlay = overlay;
            _esc = new EscKeyWatcher();
            _esc.EscPressed += OnEscape;
            overlay.Show();
            _toolbar = new OverlayToolbarForm(overlay.LegendBounds, overlay.DpiScale, T, CaptureMarked, ToggleRemoveMode);
            _toolbar.Show();
        }
        finally
        {
            _busy = false;
        }
    }

    private void ClearSymbols() => _overlay?.Close();

    /// <summary>Esc leaves remove mode first; otherwise it clears the marks.</summary>
    private void OnEscape()
    {
        if (_overlay is { RemoveMode: true }) ToggleRemoveMode();
        else ClearSymbols();
    }

    private void ToggleRemoveMode()
    {
        if (_overlay is null) return;
        _overlay.RemoveMode = !_overlay.RemoveMode;
        _toolbar?.SetRemoveMode(_overlay.RemoveMode);
    }

    /// <summary>Saves what is on screen under the marks, with the marks, and copies it to the clipboard.</summary>
    private void CaptureMarked()
    {
        if (_overlay is null)
        {
            ShowBalloon(T.NoMarksYet, ToolTipIcon.Info);
            return;
        }
        using var shot = _overlay.Snapshot();
        string? path = null;
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "ColorIdentifier");
            Directory.CreateDirectory(dir);
            path = Path.Combine(dir, $"ColorIdentifier_{DateTime.Now:yyyyMMdd_HHmmss}.png");
            shot.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException)
        {
            path = null;
        }
        bool copied;
        try { Clipboard.SetImage(shot); copied = true; }
        catch (System.Runtime.InteropServices.ExternalException) { copied = false; }

        var text = (path, copied) switch
        {
            (not null, true) => T.SavedAndCopied(path),
            (not null, false) => T.SavedOnly(path),
            (null, true) => T.CopiedImageOnly,
            _ => T.CaptureFailed,
        };
        ShowBalloon(text, path is null && !copied ? ToolTipIcon.Warning : ToolTipIcon.Info);
        _balloonOpensFile = path;
    }

    private void OpenSnapshot()
    {
        if (_balloonOpensFile is not { } path || !File.Exists(path)) return;
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception) { /* no app registered for PNG */ }
    }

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
            ShowBalloon(T.SettingsSaveFailed, ToolTipIcon.Warning);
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
            bool startsWithWindows = StartsWithWindows();
            _settings.StartWithWindows = startsWithWindows;
            edited = SettingsForm.Edit(_settings);
            if (edited is not null && edited.StartWithWindows != startsWithWindows)
                ApplyStartWithWindows(edited.StartWithWindows);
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

    private bool StartsWithWindows()
    {
        try { return _startup.IsEnabled; }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException) { return false; }
    }

    private void ApplyStartWithWindows(bool on)
    {
        try { _startup.SetEnabled(on); }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            ShowBalloon(T.StartupFailed, ToolTipIcon.Warning);
        }
    }

    private static Icon LoadAppIcon()
    {
        using var stream = typeof(TrayApp).Assembly.GetManifestResourceStream("ColorIdentifier.app.ico");
        return stream is null ? SystemIcons.Application : new Icon(stream, SystemInformation.SmallIconSize);
    }

    private void ShowBalloon(string text, ToolTipIcon icon)
    {
        _balloonOpensFile = null; // only a snapshot balloon (which sets it right after) opens a file
        _tray.ShowBalloonTip(5000, T.AppTitle, text, icon);
    }

    protected override void ExitThreadCore()
    {
        _overlay?.Close();
        _toolbar?.Close();
        _esc?.Dispose();
        _keyPanel?.Dispose();
        _hotkeys.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        base.ExitThreadCore();
    }
}
