namespace Salon.Install;

/// <summary>What is installed under one data folder.</summary>
internal sealed record InstalledBuilds(string Root)
{
    public string Versions => Path.Combine(Root, "versions");

    /// <summary>Holds the launcher, and is the folder to put on the path.</summary>
    public string Bin => Path.Combine(Root, "bin");

    public string CurrentFile => Path.Combine(Root, "current");

    /// <summary>Names salon's own repository, as the last install found it, so that an install may be asked for anywhere.</summary>
    public string SourceFile => Path.Combine(Root, "source");

    public string Executable(string version) => Path.Combine(Versions, version, SalonHome.ExecutableName);

    public bool IsInstalled(string version) =>
        File.Exists(Executable(version)) && File.Exists(Path.Combine(Versions, version, SalonHome.CompleteMarker));

    /// <summary>The whole hash of the commit a version was made from; null where the version does not tell it.</summary>
    public string? Commit(string version)
    {
        try
        {
            var hash = File.ReadAllText(Path.Combine(Versions, version, SalonHome.CompleteMarker)).Trim();
            return hash.Length > 0 ? hash : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The version in use, or null when the file is missing or does not name a version.</summary>
    public string? Current()
    {
        try
        {
            // An install may be replacing the file at this moment.
            using var stream = new FileStream(CurrentFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            var name = reader.ReadToEnd().Trim();
            return SalonHome.IsVersionName(name) ? name : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}

/// <summary>Where installed builds live: a folder per version, and a file naming the one in use.</summary>
internal static class SalonHome
{
    public const string Variable = "SALON_HOME";

    /// <summary>The version of a build of the source tree, which is no installed one.</summary>
    public const string Dev = "dev";

    /// <summary>The data folder of this machine's installed salon.</summary>
    public static string Machine => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "salon");

    public static bool IsMachine => IsMachineFolder(Root);

    public static bool IsMachineFolder(string folder) =>
        string.Equals(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)),
            Machine,
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    public static string Root =>
        Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } set ? Path.GetFullPath(set) : Machine;

    public static string Versions => new InstalledBuilds(Root).Versions;

    public static string ExecutableName => OperatingSystem.IsWindows() ? "salon.exe" : "salon";

    public static string Executable(string version) => new InstalledBuilds(Root).Executable(version);

    /// <summary>Written last into a version folder, so a folder without it is one that was never finished.</summary>
    public const string CompleteMarker = "complete";

    public static bool IsInstalled(string version) => new InstalledBuilds(Root).IsInstalled(version);

    public static string CurrentFile => new InstalledBuilds(Root).CurrentFile;

    /// <summary>The first twelve characters of a commit hash, and so never a path.</summary>
    public static bool IsVersionName(string text) => text.Length == 12 && text.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'f'));

    /// <summary>The version in use under <see cref="Root"/>.</summary>
    public static string? Current() => new InstalledBuilds(Root).Current();
}
