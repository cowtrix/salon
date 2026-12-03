using Salon.Core;

namespace Salon.Engine;

/// <summary>The plans of a repository that have an address, as their documents stand in a checkout.</summary>
public static class PlanFiles
{
    /// <summary>The documents that are a plan, as paths from the top of the checkout with forward slashes.</summary>
    public static IReadOnlyList<string> PathsOf(string checkout, Address plan)
    {
        var folder = Path.Combine(checkout, Plans.Folder);
        return !Directory.Exists(folder)
            ? []
            : [.. Directory.EnumerateFiles(folder, "*.md")
                .Select(Path.GetFileName)
                .Where(name => Plans.AddressOf(name!) == plan)
                .Order(StringComparer.Ordinal)
                .Select(name => $"{Plans.Folder}/{name}")];
    }

    /// <summary>
    /// The highest number of a prefix's plans in a checkout: the plans' documents, those finished in <c>done/</c>
    /// among them, and the folders of the plans' runs. Nought when there is none.
    /// </summary>
    public static long HighestNumber(string checkout, string prefix)
    {
        var plans = Path.Combine(checkout, Plans.Folder);
        var names = new[] { plans, Path.Combine(plans, "done") }.Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.md")).Select(Path.GetFileName)
            .Select(name => Plans.AddressOf(name!));
        var runs = Path.Combine(checkout, PlanRuns.Folder);
        var logged = Directory.Exists(runs) ? Directory.EnumerateDirectories(runs).Select(Path.GetFileName).Select(Addresses.Parse) : [];
        return names.Concat(logged).OfType<Address>().Where(a => a.Prefix == prefix && a.Kind == Addresses.Plan)
            .Select(a => a.Number).DefaultIfEmpty(0).Max();
    }

    /// <summary>The documents of the plans folder that are a plan, each by its file's name and with its text, in the order of their names.</summary>
    public static IReadOnlyList<(string Name, string Text)> Texts(string checkout)
    {
        var folder = Path.Combine(checkout, Plans.Folder);
        return !Directory.Exists(folder)
            ? []
            : [.. Directory.EnumerateFiles(folder, "*.md")
                .Where(path => Plans.AddressOf(Path.GetFileName(path)) is not null)
                .Order(StringComparer.Ordinal)
                .Select(path => (Path.GetFileName(path), File.ReadAllText(path)))];
    }

    /// <summary>A mark of the plans' documents and of <c>salon.json</c> as they stand on disk, which changes when either is written.</summary>
    public static string Stamp(string checkout)
    {
        var config = new FileInfo(Path.Combine(checkout, SalonConfig.RelativePath));
        return string.Join("|", [
            .. Marks(Path.Combine(checkout, Plans.Folder)),
            config.Exists ? $"{config.Length}:{config.LastWriteTimeUtc.Ticks}" : ""]);
    }

    /// <summary>The same mark of the finished plans' documents in <c>done/</c>.</summary>
    public static string FinishedStamp(string checkout) => string.Join("|", Marks(Finished(checkout)));

    /// <summary>Every such plan under a folder that holds the repository's files, in the order of their numbers.</summary>
    public static IReadOnlyList<PlanDocument> Read(string checkout) => ReadIn(Path.Combine(checkout, Plans.Folder));

    /// <summary>Those <see cref="Read"/> gives, and after them the finished ones in <c>done/</c>.</summary>
    public static IReadOnlyList<PlanDocument> ReadWithFinished(string checkout) => [.. Read(checkout), .. ReadIn(Finished(checkout))];

    private static string Finished(string checkout) => Path.Combine(checkout, Plans.Folder, "done");

    private static IEnumerable<string> Marks(string folder) =>
        !Directory.Exists(folder)
            ? []
            : Directory.EnumerateFiles(folder, "*.md").Where(path => Plans.AddressOf(Path.GetFileName(path)) is not null).Order(StringComparer.Ordinal)
                .Select(path => new FileInfo(path))
                .Select(f => $"{f.Name}:{f.Length}:{f.LastWriteTimeUtc.Ticks}");

    private static IReadOnlyList<PlanDocument> ReadIn(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return [];
        }

        return [.. Directory.EnumerateFiles(folder, "*.md")
            .Select(path => (path, address: Plans.AddressOf(Path.GetFileName(path))))
            .Where(file => file.address is not null)
            .OrderBy(file => file.address!.Value.Prefix, StringComparer.Ordinal).ThenBy(file => file.address!.Value.Number).ThenBy(file => file.path, StringComparer.Ordinal)
            .Select(file => Plans.Read(file.address!.Value, File.ReadAllText(file.path)))];
    }
}
