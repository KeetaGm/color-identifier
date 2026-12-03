using ColorIdentifier.Core.Naming;
using ColorIdentifier.Core.Settings;
using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.Core.Tests;

public class SettingsTests
{
    [Fact]
    public void Defaults_match_spec()
    {
        var s = AppSettings.CreateDefault();
        Assert.Equal("Ctrl+Alt+C", s.PickColor.ToString());
        Assert.Equal("Ctrl+Alt+S", s.MarkSymbols.ToString());
        Assert.Equal("Ctrl+Alt+L", s.ToggleKeyPanel.ToString());
        Assert.Equal(DetailLevel.Basic, s.DetailLevel);
        Assert.Equal(SymbolShape.Square, s.Symbols[BasicColor.Red]);
        Assert.Equal(SymbolShape.Plus, s.Symbols[BasicColor.Gray]);
        Assert.Null(s.Symbols[BasicColor.Black]);
        Assert.Null(s.Symbols[BasicColor.White]);
        Assert.Empty(s.Validate());
    }

    [Fact]
    public void Clone_is_independent()
    {
        var s = AppSettings.CreateDefault();
        var c = s.Clone();
        c.Symbols[BasicColor.Red] = SymbolShape.Star;
        c.KeyPanel.Opacity = 0.5;
        c.DetailLevel = DetailLevel.Named;
        Assert.Equal(SymbolShape.Square, s.Symbols[BasicColor.Red]);
        Assert.Equal(0.9, s.KeyPanel.Opacity);
        Assert.Equal(DetailLevel.Basic, s.DetailLevel);
        Assert.Equal(s.PickColor, c.PickColor);
    }

    [Fact]
    public void Capture_hotkey_has_a_default_and_round_trips()
    {
        var s = AppSettings.CreateDefault();
        Assert.Equal("Ctrl+Alt+P", s.CaptureMarked.ToString());
        Assert.Equal(s.CaptureMarked, s.Clone().CaptureMarked);

        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "settings.json");
        var store = new SettingsStore(path);
        Assert.True(Hotkey.TryParse("Ctrl+Shift+F9", out var custom));
        s.CaptureMarked = custom!;
        store.Save(s);
        Assert.Equal("Ctrl+Shift+F9", store.Load().CaptureMarked.ToString());

        // A settings file from before this hotkey existed gets the default.
        File.WriteAllText(path, """{"PickColor":"Ctrl+Alt+C"}""");
        Assert.Equal("Ctrl+Alt+P", store.Load().CaptureMarked.ToString());
    }

    [Fact]
    public void Capture_hotkey_takes_part_in_validation()
    {
        var s = AppSettings.CreateDefault();
        s.CaptureMarked = s.PickColor;
        Assert.Single(s.Validate());
        s.CaptureMarked = new Hotkey(KeyModifiers.Shift, 'P');
        Assert.Single(s.Validate());
    }

    [Fact]
    public void Hotkey_parse_roundtrip()
    {
        Assert.True(Hotkey.TryParse("Alt+Ctrl+F5", out var h));
        Assert.Equal("Ctrl+Alt+F5", h!.ToString());
        Assert.False(Hotkey.TryParse("Ctrl+", out _));
    }

    [Fact]
    public void Validate_rejects_duplicates_and_bare_keys()
    {
        var s = AppSettings.CreateDefault();
        s.Symbols[BasicColor.Green] = SymbolShape.Square;          // same as red
        s.MarkSymbols = s.PickColor;                                // duplicate hotkey
        s.ToggleKeyPanel = new Hotkey(KeyModifiers.Shift, 0x41);    // no Ctrl/Alt/Win
        Assert.Equal(3, s.Validate().Count);
    }

    [Fact]
    public void Store_roundtrip_and_survives_bad_files()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "settings.json");
        var store = new SettingsStore(path);
        Assert.Equal("Ctrl+Alt+C", store.Load().PickColor.ToString());   // no file → defaults
        var s = AppSettings.CreateDefault();
        s.DetailLevel = DetailLevel.NamedWithHex;
        store.Save(s);                                                    // creates the folder
        Assert.Equal(DetailLevel.NamedWithHex, store.Load().DetailLevel);
        File.WriteAllText(path, "{ not json");
        Assert.Equal(DetailLevel.Basic, store.Load().DetailLevel);        // broken JSON → defaults
        File.WriteAllText(path, """{"DetailLevel":"NamedWithHex","PickColor":"Banana"}""");
        var partial = store.Load();
        Assert.Equal(DetailLevel.NamedWithHex, partial.DetailLevel);      // good parts kept
        Assert.Equal("Ctrl+Alt+C", partial.PickColor.ToString());         // bad parts → default
        Assert.Equal(12, partial.Symbols.Count);                          // missing colors filled
    }

    [Fact]
    public void Store_keeps_the_users_symbol_when_it_clashes_with_a_default()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """{"Symbols":{"Red":"Triangle","Pink":"Star"}}""");
        var s = new SettingsStore(path).Load();
        Assert.Equal(SymbolShape.Triangle, s.Symbols[BasicColor.Red]);   // the user's choice stays
        Assert.Equal(SymbolShape.Star, s.Symbols[BasicColor.Pink]);
        Assert.NotNull(s.Symbols[BasicColor.Green]);                     // default it clashed with is moved…
        Assert.NotNull(s.Symbols[BasicColor.Yellow]);
        Assert.Equal(SymbolShape.Circle, s.Symbols[BasicColor.Blue]);    // …and untouched colors stay put
        Assert.Empty(s.Validate());
    }

    [Theory]
    [InlineData("""{"PickColor":"Ctrl+Alt+C","PickColor":"Ctrl+Alt+X"}""")]
    [InlineData("""{"Symbols":{"Red":"Star","Red":"Square"}}""")]
    public void Store_survives_duplicate_keys(string json)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
        var s = new SettingsStore(path).Load();
        Assert.Equal(12, s.Symbols.Count);
        Assert.NotNull(s.PickColor);
    }
}
