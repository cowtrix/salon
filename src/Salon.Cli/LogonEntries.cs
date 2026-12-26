using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Salon.Cli;

/// <summary>What the system starts when the logged-on user logs on: command lines, each under a name.</summary>
internal interface ILogonEntries
{
    /// <summary>The command line of the entry of that name, or null where there is none.</summary>
    string? Read(string name);

    void Write(string name, string command);

    void Remove(string name);
}

/// <summary>The <c>Run</c> key of the user's own part of the registry, which takes no administrator.</summary>
[SupportedOSPlatform("windows")]
internal sealed class RunKey : ILogonEntries
{
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public string? Read(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(Run);
        return key?.GetValue(name)?.ToString();
    }

    public void Write(string name, string command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Run);
        key.SetValue(name, command);
    }

    public void Remove(string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(Run, writable: true);
        key?.DeleteValue(name, throwOnMissingValue: false);
    }
}

/// <summary>Entries kept in memory, which nothing starts: for a <c>salon</c> run inside its caller's process.</summary>
internal sealed class HeldLogonEntries : ILogonEntries
{
    public Dictionary<string, string> All { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string? Read(string name) => All.GetValueOrDefault(name);

    public void Write(string name, string command) => All[name] = command;

    public void Remove(string name) => All.Remove(name);
}
