using System.Diagnostics;

namespace Salon.SourceControl;

/// <summary>
/// The git program salon starts. On Windows the <c>git.exe</c> on the path can be Git for Windows' launcher
/// (<c>Git\cmd\git.exe</c>), which sets up an environment and starts the real program as a second process. There the
/// real program is started and given what the launcher would have set; elsewhere <c>git</c> is started from the path.
/// </summary>
internal sealed class GitProgram
{
    private static readonly GitProgram AsNamed = new("git", null, null);

    private static readonly Lazy<GitProgram> OnPath = new(() => Find(Environment.GetEnvironmentVariable("PATH")));

    private static readonly (string Folder, string MSystem)[] Systems = [("mingw64", "MINGW64"), ("clangarm64", "CLANGARM64"), ("mingw32", "MINGW32")];

    private readonly string? _installation;
    private readonly (string Folder, string MSystem)? _system;

    private GitProgram(string fileName, string? installation, (string, string)? system) =>
        (FileName, _installation, _system) = (fileName, installation, system);

    public static GitProgram Installed => OnPath.Value;

    public string FileName { get; }

    public static GitProgram Find(string? searchPath)
    {
        if (!OperatingSystem.IsWindows())
        {
            return AsNamed;
        }

        var first = (searchPath ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(entry => entry.Trim('"'))
            .Where(Path.IsPathFullyQualified)
            .Select(entry => Path.Combine(entry, "git.exe"))
            .FirstOrDefault(File.Exists);
        var folder = Path.GetDirectoryName(first);
        var name = Path.GetFileName(folder);
        if (!string.Equals(name, "cmd", StringComparison.OrdinalIgnoreCase) && !string.Equals(name, "bin", StringComparison.OrdinalIgnoreCase))
        {
            return AsNamed;
        }

        var installation = Path.GetDirectoryName(folder)!;
        foreach (var system in Systems)
        {
            var real = Path.Combine(installation, system.Folder, "bin", "git.exe");
            if (File.Exists(real))
            {
                return new GitProgram(real, installation, system);
            }
        }

        return AsNamed;
    }

    /// <summary>
    /// A start of this program with the environment salon gives git, to which a caller adds its own values.
    /// <paramref name="inherited"/> is for tests: it changes what is inherited before anything else is done to it.
    /// </summary>
    public ProcessStartInfo StartInfo(Action<IDictionary<string, string?>>? inherited = null)
    {
        var info = new ProcessStartInfo(FileName);
        var environment = info.Environment;
        inherited?.Invoke(environment);

        // Inherited values would point git at some other repository or index.
        foreach (var name in GitSourceControl.Variables)
        {
            environment.Remove(name);
        }

        // Salon's own switches, such as the one that lets its tests spend money, are not for a project's commands.
        foreach (var name in environment.Keys.Where(k => k.StartsWith("SALON_", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            environment.Remove(name);
        }

        if (_system is { } system)
        {
            StandInForLauncher(environment, system);
        }

        return info;
    }

    /// <summary>What Git for Windows' launcher sets, so that a person's hooks, signing and credential helpers find what they did.</summary>
    private void StandInForLauncher(IDictionary<string, string?> environment, (string Folder, string MSystem) system)
    {
        string? Get(string name) => environment.TryGetValue(name, out var value) && !string.IsNullOrEmpty(value) ? value : null;

        environment["MSYSTEM"] = system.MSystem;
        if (Get("PLINK_PROTOCOL") is null)
        {
            environment["PLINK_PROTOCOL"] = "ssh";
        }

        var home = Get("HOME");
        if (home is null)
        {
            var share = Get("HOMEDRIVE") + Get("HOMEPATH");
            home = Directory.Exists(share) ? share : Get("USERPROFILE");
            environment["HOME"] = home;
        }

        environment["PATH"] = string.Join(';', Path.Combine(_installation!, system.Folder, "bin"), Path.Combine(_installation!, "usr", "bin"), $@"{home}\bin", Get("PATH"));
    }
}
