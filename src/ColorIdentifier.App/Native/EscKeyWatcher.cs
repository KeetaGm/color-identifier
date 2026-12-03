using System.Runtime.InteropServices;

namespace ColorIdentifier.App.Native;

/// <summary>
/// Observes Esc system-wide with a low-level keyboard hook. Never swallows the key, so the focused
/// program still receives it.
/// </summary>
public sealed class EscKeyWatcher : IDisposable
{
    private readonly NativeMethods.LowLevelKeyboardProc _proc; // keep alive while hooked
    private readonly SynchronizationContext? _ui = SynchronizationContext.Current;
    private IntPtr _hook;

    public EscKeyWatcher()
    {
        _proc = HookProc;
        _hook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _proc,
            NativeMethods.GetModuleHandle(null), 0);
    }

    public event Action? EscPressed;

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (wParam == NativeMethods.WM_KEYDOWN || wParam == NativeMethods.WM_SYSKEYDOWN))
        {
            var info = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
            // Esc pressed in one of our own windows (picker, settings) belongs to that window, not the marks.
            if (info.VkCode == NativeMethods.VK_ESCAPE && !OwnWindowIsForeground())
            {
                // Return from the hook quickly; handle the key on the UI thread afterwards.
                if (_ui is not null) _ui.Post(_ => EscPressed?.Invoke(), null);
                else EscPressed?.Invoke();
            }
        }
        return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private static bool OwnWindowIsForeground()
    {
        NativeMethods.GetWindowThreadProcessId(NativeMethods.GetForegroundWindow(), out var pid);
        return pid == (uint)Environment.ProcessId;
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }
}
