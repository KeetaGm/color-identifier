namespace ColorIdentifier.Core.Startup;

/// <summary>The per-user list of programs Windows starts at sign-in (the "Run" registry key).</summary>
public interface IRunKey
{
    string? Get(string name);
    void Set(string name, string value);
    void Delete(string name);
}

/// <summary>Turns "start with Windows" on or off for this program's executable.</summary>
public sealed class StartupRegistration(IRunKey key, string exePath)
{
    public const string ValueName = "ColorIdentifier";

    /// <summary>True only when the entry starts this very executable (not an older copy elsewhere).</summary>
    public bool IsEnabled => key.Get(ValueName) is { } command && SamePath(command, exePath);

    public void SetEnabled(bool on)
    {
        if (on) key.Set(ValueName, $"\"{exePath}\"");
        else if (key.Get(ValueName) is not null) key.Delete(ValueName);
    }

    private static bool SamePath(string command, string exe) =>
        string.Equals(command.Trim().Trim('"'), exe, StringComparison.OrdinalIgnoreCase);
}
