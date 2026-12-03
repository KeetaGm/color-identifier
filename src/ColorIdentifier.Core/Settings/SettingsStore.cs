using System.Text.Json;
using System.Text.Json.Nodes;
using ColorIdentifier.Core.Localization;
using ColorIdentifier.Core.Naming;
using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.Core.Settings;

/// <summary>Reads and writes settings JSON. Never throws on a missing or damaged file.</summary>
public sealed class SettingsStore(string path)
{
    public static string DefaultPath { get; } = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ColorIdentifier", "settings.json");

    public string Path { get; } = path;

    public AppSettings Load()
    {
        try
        {
            return LoadCore();
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // e.g. duplicate keys in a hand-edited file; a broken file must never stop the app.
            return AppSettings.CreateDefault();
        }
    }

    private AppSettings LoadCore()
    {
        var s = AppSettings.CreateDefault();
        JsonNode? root;
        try
        {
            if (!File.Exists(Path)) return s;
            root = JsonNode.Parse(File.ReadAllText(Path));
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            return s;
        }
        if (root is not JsonObject o) return s;

        s.PickColor = ReadHotkey(o, "PickColor") ?? s.PickColor;
        s.MarkSymbols = ReadHotkey(o, "MarkSymbols") ?? s.MarkSymbols;
        s.ToggleKeyPanel = ReadHotkey(o, "ToggleKeyPanel") ?? s.ToggleKeyPanel;
        s.CaptureMarked = ReadHotkey(o, "CaptureMarked") ?? s.CaptureMarked;
        if (ReadEnum<DetailLevel>(o["DetailLevel"]) is { } level) s.DetailLevel = level;
        if (ReadEnum<Language>(o["Language"]) is { } language) s.Language = language;

        var chosen = new HashSet<BasicColor>();   // colors the file sets to something other than the default
        var defaults = AppSettings.DefaultSymbols();
        if (o["Symbols"] is JsonObject sym)
            foreach (var color in Enum.GetValues<BasicColor>())
                if (sym.TryGetPropertyValue(color.ToString(), out var node))
                {
                    if (node is null) s.Symbols[color] = null;
                    else if (ReadEnum<SymbolShape>(node) is { } shape) s.Symbols[color] = shape;
                    if (s.Symbols[color] != defaults[color]) chosen.Add(color);
                }

        if (o["KeyPanel"] is JsonObject kp)
        {
            s.KeyPanel.Visible = Read<bool>(kp["Visible"]) ?? s.KeyPanel.Visible;
            s.KeyPanel.X = Read<int>(kp["X"]);
            s.KeyPanel.Y = Read<int>(kp["Y"]);
            s.KeyPanel.Opacity = Math.Clamp(Read<double>(kp["Opacity"]) ?? s.KeyPanel.Opacity, 0.3, 1.0);
            s.KeyPanel.Collapsed = Read<bool>(kp["Collapsed"]) ?? s.KeyPanel.Collapsed;
        }

        if (s.HotkeyProblems().Any())
        {
            s.PickColor = AppSettings.DefaultPickColor;
            s.MarkSymbols = AppSettings.DefaultMarkSymbols;
            s.ToggleKeyPanel = AppSettings.DefaultToggleKeyPanel;
            s.CaptureMarked = AppSettings.DefaultCaptureMarked;
        }
        if (s.SymbolProblems().Any()) ResolveSymbolClashes(s.Symbols, chosen);
        return s;
    }

    public void Save(AppSettings s)
    {
        var symbols = new JsonObject();
        foreach (var (color, shape) in s.Symbols.OrderBy(kv => kv.Key))
            symbols[color.ToString()] = shape?.ToString();
        var o = new JsonObject
        {
            ["PickColor"] = s.PickColor.ToString(),
            ["MarkSymbols"] = s.MarkSymbols.ToString(),
            ["ToggleKeyPanel"] = s.ToggleKeyPanel.ToString(),
            ["CaptureMarked"] = s.CaptureMarked.ToString(),
            ["DetailLevel"] = s.DetailLevel.ToString(),
            ["Language"] = s.Language.ToString(),
            ["Symbols"] = symbols,
            ["KeyPanel"] = new JsonObject
            {
                ["Visible"] = s.KeyPanel.Visible,
                ["X"] = s.KeyPanel.X,
                ["Y"] = s.KeyPanel.Y,
                ["Opacity"] = s.KeyPanel.Opacity,
                ["Collapsed"] = s.KeyPanel.Collapsed,
            },
        };
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        var tmp = Path + ".tmp";
        File.WriteAllText(tmp, o.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, Path, overwrite: true);
    }

    /// <summary>
    /// Keeps the symbols the user chose (first in color order wins between two chosen ones) and moves every
    /// other clashing color to the first unused shape, so no two colors share a symbol.
    /// </summary>
    private static void ResolveSymbolClashes(Dictionary<BasicColor, SymbolShape?> symbols, HashSet<BasicColor> chosen)
    {
        var used = new HashSet<SymbolShape>();
        var needShape = new List<BasicColor>();
        var order = Enum.GetValues<BasicColor>().OrderBy(c => chosen.Contains(c) ? 0 : 1).ThenBy(c => c);
        foreach (var color in order)
        {
            if (symbols[color] is not { } shape) continue;
            if (used.Add(shape)) continue;
            needShape.Add(color);
        }
        var free = new Queue<SymbolShape>(Enum.GetValues<SymbolShape>().Where(sh => !used.Contains(sh)));
        foreach (var color in needShape)
            symbols[color] = free.Count > 0 ? free.Dequeue() : null;
    }

    private static Hotkey? ReadHotkey(JsonObject o, string name) =>
        o[name] is JsonValue v && v.TryGetValue<string>(out var str) && Hotkey.TryParse(str, out var h) ? h : null;

    private static T? ReadEnum<T>(JsonNode? n) where T : struct, Enum =>
        n is JsonValue v && v.TryGetValue<string>(out var str) && Enum.TryParse<T>(str, out var e) && Enum.IsDefined(e)
            ? e : null;

    private static T? Read<T>(JsonNode? n) where T : struct =>
        n is JsonValue v && v.TryGetValue<T>(out var x) ? x : null;
}
