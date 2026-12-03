using System.Reflection;
using ColorIdentifier.Core.Analysis;
using ColorIdentifier.Core.Colors;
using ColorIdentifier.Core.Localization;
using ColorIdentifier.Core.Naming;
using ColorIdentifier.Core.Settings;
using ColorIdentifier.Core.Symbols;

namespace ColorIdentifier.Core.Tests;

public class LanguageTests
{
    private static bool HasThai(string s) => s.Any(ch => ch >= '฀' && ch <= '๿');

    [Fact]
    public void Language_defaults_to_Thai_and_round_trips()
    {
        Assert.Equal(Language.Thai, AppSettings.CreateDefault().Language);
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "settings.json");
        var store = new SettingsStore(path);
        var s = AppSettings.CreateDefault();
        s.Language = Language.English;
        store.Save(s);
        Assert.Equal(Language.English, store.Load().Language);
        Assert.Equal(Language.English, store.Load().Clone().Language);
        File.WriteAllText(path, """{"Language":"Klingon"}""");
        Assert.Equal(Language.Thai, store.Load().Language);
    }

    [Theory]
    [InlineData("#FF0000", "Red")]
    [InlineData("#87CEEB", "Light blue")]
    [InlineData("#808080", "Gray")]
    public void English_level_1_names(string hex, string expected)
        => Assert.Equal(expected, ColorNamer.Describe(Rgb.FromHex(hex), DetailLevel.Basic, Language.English));

    [Fact]
    public void Thai_level_1_is_unchanged()
        => Assert.Equal("สีแดง", ColorNamer.Describe(Rgb.FromHex("#FF0000"), DetailLevel.Basic, Language.Thai));

    [Fact]
    public void English_names_for_every_basic_color()
        => Assert.Equal("Red Orange Yellow Green Light blue Blue Purple Pink Brown Gray Black White",
            string.Join(" ", Enum.GetValues<BasicColor>().Select(b => b.Name(Language.English))));

    [Fact]
    public void Legend_labels_follow_the_language()
    {
        var img = TestImage.Blank(500, 200, new Rgb(255, 255, 255))
            .FillRect(20, 20, 60, 100, Rgb.FromHex("#1F3864"))
            .FillRect(100, 20, 60, 100, Rgb.FromHex("#2F5597")).Build();
        var r = ChartAnalyzer.Analyze(img, AppSettings.CreateDefault().Symbols, new AnalyzerOptions { Language = Language.English });
        Assert.Equal(new[] { "Blue", "Blue shade 2" }, r.Legend.Select(l => l.Label));
    }

    [Fact]
    public void Validation_messages_follow_the_language()
    {
        var s = AppSettings.CreateDefault();
        s.Language = Language.English;
        s.Symbols[BasicColor.Green] = SymbolShape.Square;
        s.MarkSymbols = s.PickColor;
        s.ToggleKeyPanel = new Hotkey(KeyModifiers.Shift, 0x41);
        var problems = s.Validate();
        Assert.Equal(3, problems.Count);
        Assert.All(problems, p => Assert.False(HasThai(p), p));
        Assert.Contains(problems, p => p.Contains("Red") && p.Contains("Green"));
    }

    [Theory]
    [InlineData(Language.Thai)]
    [InlineData(Language.English)]
    public void Every_ui_text_exists_in_both_languages(Language language)
    {
        var t = UiText.For(language);
        foreach (var prop in typeof(UiText).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var value = prop.GetValue(t);
            var text = value switch
            {
                string s => s,
                Func<string, string> f => f("X"),
                Func<string, string, string> f2 => f2("X", "Y"),
                Func<int, string> fi => fi(1),
                IReadOnlyDictionary<SymbolShape, string> shapes => string.Join(" ", shapes.Values),
                _ => throw new InvalidOperationException($"unexpected type for {prop.Name}"),
            };
            Assert.False(string.IsNullOrWhiteSpace(text), $"{language}: {prop.Name} is empty");
            if (language == Language.English) Assert.False(HasThai(text), $"English {prop.Name} contains Thai: {text}");
        }
        Assert.Equal(12, t.ShapeNames.Count);
    }
}
