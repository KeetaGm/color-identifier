using ColorIdentifier.App.Native;
using ColorIdentifier.Core.Settings;

namespace ColorIdentifier.App;

public enum HotkeyAction { PickColor = 1, MarkSymbols = 2, ToggleKeyPanel = 3, CaptureMarked = 4 }

/// <summary>Registers system-wide hotkeys on a hidden message-only window.</summary>
public sealed class HotkeyManager : NativeWindow, IDisposable
{
    private static readonly IntPtr HwndMessage = new(-3);
    private readonly List<int> _registered = [];

    public HotkeyManager() => CreateHandle(new CreateParams { Parent = HwndMessage });

    public event Action<HotkeyAction>? Pressed;

    /// <summary>Re-registers all hotkeys; returns the actions whose hotkey is taken by another program.</summary>
    public IReadOnlyList<HotkeyAction> RegisterAll(AppSettings s)
    {
        UnregisterAll();
        var failed = new List<HotkeyAction>();
        foreach (var (action, key) in new[]
                 {
                     (HotkeyAction.PickColor, s.PickColor),
                     (HotkeyAction.MarkSymbols, s.MarkSymbols),
                     (HotkeyAction.ToggleKeyPanel, s.ToggleKeyPanel),
                     (HotkeyAction.CaptureMarked, s.CaptureMarked),
                 })
        {
            var ok = NativeMethods.RegisterHotKey(Handle, (int)action,
                (uint)key.Modifiers | NativeMethods.MOD_NOREPEAT, (uint)key.VirtualKey);
            if (ok) _registered.Add((int)action);
            else failed.Add(action);
        }
        return failed;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_HOTKEY) Pressed?.Invoke((HotkeyAction)(int)m.WParam);
        base.WndProc(ref m);
    }

    // NativeWindow's default swallows exceptions thrown by handlers; report them like any UI error.
    protected override void OnThreadException(Exception e) => Application.OnThreadException(e);

    public void UnregisterAll()
    {
        foreach (var id in _registered) NativeMethods.UnregisterHotKey(Handle, id);
        _registered.Clear();
    }

    public void Dispose()
    {
        UnregisterAll();
        DestroyHandle();
    }
}
