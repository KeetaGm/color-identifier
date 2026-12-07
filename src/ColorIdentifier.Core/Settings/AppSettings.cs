using ColorIdentifier.Core.Localization;
using ColorIdentifier.Core.Naming;
using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.Core.Settings;

public sealed class KeyPanelSettings
{
    public bool Visible { get; set; }
    public int? X { get; set; }
    public int? Y { get; set; }
    public double Opacity { get; set; } = 0.9;
    public bool Collapsed { get; set; }
}

public sealed class AppSettings
{
    internal static readonly Hotkey DefaultPickColor = new(KeyModifiers.Control | KeyModifiers.Alt, 'C');
    internal static readonly Hotkey DefaultMarkSymbols = new(KeyModifiers.Control | KeyModifiers.Alt, 'S');
    internal static readonly Hotkey DefaultToggleKeyPanel = new(KeyModifiers.Control | KeyModifiers.Alt, 'L');
    internal static readonly Hotkey DefaultCaptureMarked = new(KeyModifiers.Control | KeyModifiers.Alt, 'P');

    public Hotkey PickColor { get; set; } = DefaultPickColor;
    public Hotkey MarkSymbols { get; set; } = DefaultMarkSymbols;
    public Hotkey ToggleKeyPanel { get; set; } = DefaultToggleKeyPanel;
    public Hotkey CaptureMarked { get; set; } = DefaultCaptureMarked;
    public DetailLevel DetailLevel { get; set; } = DetailLevel.Basic;
    public Language Language { get; set; } = Language.Thai;
    public Dictionary<BasicColor, SymbolShape?> Symbols { get; set; } = DefaultSymbols();
    public KeyPanelSettings KeyPanel { get; set; } = new();

    /// <summary>
    /// Mirrors Windows' own start-up list for the settings window. Never written to settings.json: Windows'
    /// list is the only record, so it can't disagree with what Windows actually does.
    /// </summary>
    public bool StartWithWindows { get; set; }

    public static AppSettings CreateDefault() => new();

    /// <summary>A deep copy, for editing in the settings window without touching the live settings.</summary>
    public AppSettings Clone() => new()
    {
        PickColor = PickColor,
        MarkSymbols = MarkSymbols,
        ToggleKeyPanel = ToggleKeyPanel,
        CaptureMarked = CaptureMarked,
        DetailLevel = DetailLevel,
        Language = Language,
        StartWithWindows = StartWithWindows,
        Symbols = new Dictionary<BasicColor, SymbolShape?>(Symbols),
        KeyPanel = new KeyPanelSettings
        {
            Visible = KeyPanel.Visible,
            X = KeyPanel.X,
            Y = KeyPanel.Y,
            Opacity = KeyPanel.Opacity,
            Collapsed = KeyPanel.Collapsed,
        },
    };

    public static Dictionary<BasicColor, SymbolShape?> DefaultSymbols() => new()
    {
        [BasicColor.Red] = SymbolShape.Square,
        [BasicColor.Orange] = SymbolShape.Diamond,
        [BasicColor.Yellow] = SymbolShape.Star,
        [BasicColor.Green] = SymbolShape.Triangle,
        [BasicColor.LightBlue] = SymbolShape.TriangleDown,
        [BasicColor.Blue] = SymbolShape.Circle,
        [BasicColor.Purple] = SymbolShape.Hexagon,
        [BasicColor.Pink] = SymbolShape.Heart,
        [BasicColor.Brown] = SymbolShape.Pentagon,
        [BasicColor.Gray] = SymbolShape.Plus,
        [BasicColor.Black] = null,
        [BasicColor.White] = null,
    };

    /// <summary>Problems, in the settings' language; empty when the settings are valid.</summary>
    public IReadOnlyList<string> Validate() => [.. HotkeyProblems(), .. SymbolProblems()];

    internal IEnumerable<string> HotkeyProblems()
    {
        var keys = new[] { PickColor, MarkSymbols, ToggleKeyPanel, CaptureMarked };
        foreach (var k in keys)
            if ((k.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Win)) == 0)
                yield return UiText.For(Language).HotkeyNeedsModifier(k.ToString());
        foreach (var g in keys.GroupBy(k => k).Where(g => g.Count() > 1))
            yield return UiText.For(Language).HotkeyDuplicate(g.Key.ToString());
    }

    internal IEnumerable<string> SymbolProblems()
    {
        var groups = Symbols.Where(kv => kv.Value is not null)
            .OrderBy(kv => kv.Key)
            .GroupBy(kv => kv.Value)
            .Where(g => g.Count() > 1);
        foreach (var g in groups)
        {
            var names = g.Select(kv => kv.Key.Name(Language)).ToList();
            for (int i = 1; i < names.Count; i++)
                yield return UiText.For(Language).SameSymbol(names[0], names[i]);
        }
    }
}
