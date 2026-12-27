using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// The plans of a repository that have an address, as their documents stand in a checkout: those in the plans folder
/// the finished ones in its <c>done/</c> and the declined ones in its <c>declined/</c>.
/// </summary>
public static class PlanFiles
{
    public const string DoneFolder = Plans.Folder + "/done";

    public const string DeclinedFolder = Plans.Folder + "/declined";

    /// <summary>The documents that are a plan, as paths from the top of the checkout with forward slashes.</summary>
    public static IReadOnlyList<string> PathsOf(string checkout, Address plan) =>
        [.. Documents(checkout).Where(path => Plans.AddressOf(Path.GetFileName(path)) == plan)];

    /// <summary>The addresses of the documents that are a plan in a checkout.</summary>
    public static IReadOnlyList<Address> AddressesIn(string checkout) =>
        [.. Documents(checkout).Select(path => Plans.AddressOf(Path.GetFileName(path))).OfType<Address>()];

    /// <summary>The highest number of a prefix's plans in a checkout: the plans' documents and the folders of the plans' runs. Nought when there is none.</summary>
    public static long HighestNumber(string checkout, string prefix)
    {
        var names = Documents(checkout).Select(path => Plans.AddressOf(Path.GetFileName(path)));
        var runs = Path.Combine(checkout, PlanRuns.Folder);
        var logged = Directory.Exists(runs) ? Directory.EnumerateDirectories(runs).Select(Path.GetFileName).Select(Addresses.Parse) : [];
        return names.Concat(logged).OfType<Address>().Where(a => a.Prefix == prefix && a.Kind == Addresses.Plan)
            .Select(a => a.Number).DefaultIfEmpty(0).Max();
    }

    /// <summary>The documents that are a plan, each by its path from the top of the checkout and with its text.</summary>
    public static IReadOnlyList<(string Path, string Text)> Texts(string checkout) =>
        [.. Documents(checkout).Select(path => (path, File.ReadAllText(Path.Combine(checkout, path))))];

    /// <summary>A mark of the plans' documents and of <c>salon.json</c> as they stand on disk, which changes when either is written.</summary>
    public static string Stamp(string checkout)
    {
        var config = new FileInfo(Path.Combine(checkout, SalonConfig.RelativePath));
        return string.Join("|", [
            .. Documents(checkout).Select(path => (path, file: new FileInfo(Path.Combine(checkout, path))))
                .Select(d => $"{d.path}:{d.file.Length}:{d.file.LastWriteTimeUtc.Ticks}"),
            config.Exists ? $"{config.Length}:{config.LastWriteTimeUtc.Ticks}" : ""]);
    }

    /// <summary>Every such plan under a folder that holds the repository's files, in the order of their numbers.</summary>
    public static IReadOnlyList<PlanDocument> Read(string checkout) =>
        [.. Documents(checkout)
            .Select(path => (path, address: Plans.AddressOf(Path.GetFileName(path))!.Value))
            .OrderBy(file => file.address.Prefix, StringComparer.Ordinal).ThenBy(file => file.address.Number).ThenBy(file => file.path, StringComparer.Ordinal)
            .Select(file => WithNamed(checkout, Plans.Read(file.address, File.ReadAllText(Path.Combine(checkout, file.path))) with { Finished = IsFinished(file.path), Declined = IsDeclined(file.path) }))];

    /// <summary>A plan with the text of the files its <c>Does:</c> lines name, as a checkout has them. None is read from outside it.</summary>
    public static PlanDocument WithNamed(string checkout, PlanDocument plan) => Plans.WithNamed(plan, path =>
    {
        var file = Path.GetFullPath(Path.Combine(checkout, path));
        var from = Path.GetRelativePath(checkout, file);
        return !from.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(from) && File.Exists(file) ? File.ReadAllText(file) : null;
    });

    /// <summary>Whether a document's path is of one in <c>done/</c>.</summary>
    public static bool IsFinished(string path) => path.StartsWith($"{DoneFolder}/", StringComparison.Ordinal);

    /// <summary>Whether a document's path is of one in <c>declined/</c>.</summary>
    public static bool IsDeclined(string path) => path.StartsWith($"{DeclinedFolder}/", StringComparison.Ordinal);

    /// <summary>
    /// A plan's document as a commit has it, at <paramref name="path"/> or, where it has been finished since, in
    /// <c>done/</c>; null where it is in neither place.
    /// </summary>
    public static string? ReadAt(IRepository repository, string commit, string path) =>
        ReadAt(repository.ReadFileAt, commit, path);

    /// <summary>As the other, for a caller that has a way of its own to read a file at a commit.</summary>
    public static string? ReadAt(Func<string, string, string?> read, string commit, string path) =>
        read(commit, path) ?? read(commit, Finished(path));

    /// <summary>Where a plan's document goes once finished.</summary>
    public static string Finished(string path) => $"{DoneFolder}/{path[(path.LastIndexOf('/') + 1)..]}";

    /// <summary>Where a plan's document goes once declined.</summary>
    public static string Declined(string path) => $"{DeclinedFolder}/{path[(path.LastIndexOf('/') + 1)..]}";

    private static IEnumerable<string> Documents(string checkout) =>
        new[] { Plans.Folder, DoneFolder, DeclinedFolder }
            .Where(folder => Directory.Exists(Path.Combine(checkout, folder)))
            .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(checkout, folder), "*.md")
                .Select(Path.GetFileName)
                .Where(name => Plans.AddressOf(name!) is not null)
                .Order(StringComparer.Ordinal)
                .Select(name => $"{folder}/{name}"));
}
