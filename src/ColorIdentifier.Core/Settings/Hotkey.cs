namespace ColorIdentifier.Core.Settings;

/// <summary>Modifier flags; values match the Win32 MOD_* constants.</summary>
[Flags]
public enum KeyModifiers { None = 0, Alt = 1, Control = 2, Shift = 4, Win = 8 }

/// <summary>A global hotkey: modifiers plus one virtual key (A–Z, 0–9, F1–F24).</summary>
public sealed record Hotkey(KeyModifiers Modifiers, int VirtualKey)
{
    private const int VkF1 = 0x70;

    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(KeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(KeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(KeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(KeyModifiers.Win)) parts.Add("Win");
        parts.Add(KeyName(VirtualKey));
        return string.Join("+", parts);
    }

    public static bool TryParse(string? s, out Hotkey? hotkey)
    {
        hotkey = null;
        if (string.IsNullOrWhiteSpace(s)) return false;
        var mods = KeyModifiers.None;
        int? key = null;
        foreach (var raw in s.Split('+'))
        {
            var t = raw.Trim();
            switch (t.ToUpperInvariant())
            {
                case "CTRL" or "CONTROL": mods |= KeyModifiers.Control; continue;
                case "ALT": mods |= KeyModifiers.Alt; continue;
                case "SHIFT": mods |= KeyModifiers.Shift; continue;
                case "WIN": mods |= KeyModifiers.Win; continue;
            }
            var vk = ParseKey(t);
            if (vk is null || key is not null) return false;
            key = vk;
        }
        if (key is null) return false;
        hotkey = new Hotkey(mods, key.Value);
        return true;
    }

    /// <summary>True if <paramref name="vk"/> is a key this type supports.</summary>
    public static bool IsSupportedKey(int vk) =>
        vk is >= 'A' and <= 'Z' or >= '0' and <= '9' or >= VkF1 and < VkF1 + 24;

    private static int? ParseKey(string t)
    {
        t = t.ToUpperInvariant();
        if (t.Length == 1 && IsSupportedKey(t[0])) return t[0];
        if (t.Length > 1 && t[0] == 'F' && int.TryParse(t[1..], out var n) && n is >= 1 and <= 24) return VkF1 + n - 1;
        return null;
    }

    private static string KeyName(int vk) =>
        vk >= VkF1 && vk < VkF1 + 24 ? $"F{vk - VkF1 + 1}" : ((char)vk).ToString();
}
