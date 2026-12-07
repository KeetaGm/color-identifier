using ColorIdentifier.Core.Settings;
using ColorIdentifier.Core.Startup;

namespace ColorIdentifier.Core.Tests;

public class StartupTests
{
    /// <summary>Stands in for the Windows "Run" registry key.</summary>
    private sealed class FakeRunKey : IRunKey
    {
        public Dictionary<string, string> Values { get; } = new(StringComparer.OrdinalIgnoreCase);
        public string? Get(string name) => Values.GetValueOrDefault(name);
        public void Set(string name, string value) => Values[name] = value;
        public void Delete(string name) => Values.Remove(name);
    }

    private const string Exe = @"D:\Cb\publish\ColorIdentifier.exe";

    [Fact]
    public void Enabling_registers_the_quoted_exe_path()
    {
        var key = new FakeRunKey();
        var startup = new StartupRegistration(key, Exe);
        Assert.False(startup.IsEnabled);
        startup.SetEnabled(true);
        Assert.Equal("\"" + Exe + "\"", key.Values[StartupRegistration.ValueName]);
        Assert.True(startup.IsEnabled);
    }

    [Fact]
    public void Disabling_removes_the_entry_and_is_safe_when_absent()
    {
        var key = new FakeRunKey();
        var startup = new StartupRegistration(key, Exe);
        startup.SetEnabled(false);                 // nothing there: no error
        startup.SetEnabled(true);
        startup.SetEnabled(false);
        Assert.Empty(key.Values);
        Assert.False(startup.IsEnabled);
    }

    [Fact]
    public void An_entry_for_another_copy_of_the_program_does_not_count_and_is_replaced()
    {
        var key = new FakeRunKey();
        key.Set(StartupRegistration.ValueName, "\"" + @"C:\Old place\ColorIdentifier.exe" + "\"");
        var startup = new StartupRegistration(key, Exe);
        Assert.False(startup.IsEnabled);
        startup.SetEnabled(true);
        Assert.True(startup.IsEnabled);
        Assert.Single(key.Values);
    }

    [Fact]
    public void Path_comparison_ignores_case_and_quotes()
    {
        var key = new FakeRunKey();
        key.Set(StartupRegistration.ValueName, @"d:\cb\PUBLISH\colorIdentifier.EXE");
        Assert.True(new StartupRegistration(key, Exe).IsEnabled);
    }

    [Fact]
    public void Start_with_Windows_is_copied_but_never_written_to_settings_json()
    {
        var s = AppSettings.CreateDefault();
        Assert.False(s.StartWithWindows);
        s.StartWithWindows = true;
        Assert.True(s.Clone().StartWithWindows);

        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "settings.json");
        new SettingsStore(path).Save(s);
        Assert.DoesNotContain("StartWithWindows", File.ReadAllText(path));
        Assert.False(new SettingsStore(path).Load().StartWithWindows);
    }
}
