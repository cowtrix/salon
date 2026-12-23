using System.Text.RegularExpressions;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A plan's document given an address, or why it was not.</summary>
/// <param name="Document">Its path from the top of the checkout once renamed, with forward slashes.</param>
public sealed record PlanAddressed(Address? Plan, string? Document, IReadOnlyList<string> Refusals)
{
    /// <inheritdoc cref="Catalogue.LeftUncommitted"/>
    public string? CatalogueUncommitted { get; init; }
}

/// <summary>Gives a plan written by hand, before it has a document the plan check passes, the next address. <c>salon plan address</c> is its one caller.</summary>
public sealed partial class PlanAddressing(ISourceControl sourceControl, CatalogueFactory catalogues, TaskArchiveFactory archives)
{
    /// <summary>
    /// Gives a document in the plans folder the next plan address from the catalogue, and renames it
    /// <c>&lt;address&gt;-&lt;name&gt;.md</c>. A document elsewhere and one with an address
    /// are given none, and no number is used for them. A document the plan's check would refuse is given one: a draft may
    /// be waited on by its address before it is written whole.
    /// </summary>
    /// <param name="folder">A folder of the checkout, which <paramref name="file"/> is read from where it is relative.</param>
    public PlanAddressed Give(string folder, string file)
    {
        var repository = PlanLandings.Open(folder, sourceControl);
        var checkout = repository.RootFolder;
        var path = Path.GetFullPath(file, folder);
        var name = Path.GetFileName(path);
        var relative = Path.GetRelativePath(Path.Combine(checkout, Plans.Folder), path);
        if (relative != name || !name.EndsWith(".md", StringComparison.OrdinalIgnoreCase) || !File.Exists(path))
        {
            return Refused($"{file} is not a plan's document: one is a .md file in {Plans.Folder}/.");
        }

        if (Plans.AddressOf(name) is { } has)
        {
            return Refused($"{name} has an address already: {has}.");
        }

        var main = repository.MainRootFolder;
        var prefix = Addresses.PrefixFor(ConfigLoader.Load(main).Prefix, Path.GetFileName(main));
        var catalogue = catalogues.For(main, prefix);
        var inUse = new[] { archives.For(main).HighestAddress(prefix, Addresses.Plan), PlanFiles.HighestNumber(main, prefix), PlanFiles.HighestNumber(checkout, prefix) }.Max();
        var plan = catalogue.Mint(Addresses.Plan, inUse);
        var renamed = $"{plan}{Named(name)}.md";
        try
        {
            File.Move(path, Path.Combine(checkout, Plans.Folder, renamed));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Refused($"{plan} is used, and {name} could not be renamed {renamed}: {e.Message}");
        }
        return new PlanAddressed(plan, $"{Plans.Folder}/{renamed}", []) { CatalogueUncommitted = catalogue.LeftUncommitted };
    }

    /// <summary>
    /// The documents in the plans folder, at its top, that have no address in their file name, hold a step line and are not on
    /// the branch checked out in the main checkout, which is the one plans land in. A document there already is left as it is.
    /// </summary>
    /// <returns>Paths from the top of the checkout, with forward slashes.</returns>
    public static IReadOnlyList<string> Unaddressed(IRepository repository)
    {
        var folder = Path.Combine(repository.RootFolder, Plans.Folder);
        if (!Directory.Exists(folder))
        {
            return [];
        }

        var unaddressed = Directory.EnumerateFiles(folder, "*.md")
            .Where(file => Plans.AddressOf(Path.GetFileName(file)) is null && StepLine().IsMatch(File.ReadAllText(file)))
            .Select(file => $"{Plans.Folder}/{Path.GetFileName(file)}")
            .Order(StringComparer.Ordinal)
            .ToList();
        if (unaddressed.Count == 0)
        {
            return [];
        }

        var branch = repository.CheckedOutBranch();
        var main = branch is null ? repository.Head() : repository.ResolveBranch(branch);
        return [.. unaddressed.Where(path => repository.ReadFileAt(main, path) is null)];
    }

    [GeneratedRegex(@"^\s*[-*]\s+\[[ xX]\]\s*\[\[[a-z][a-z0-9]{0,7}(\.[a-z0-9]+)?\]\]", RegexOptions.Multiline)]
    private static partial Regex StepLine();

    /// <summary>The name a document goes by after its address: its own, in small words joined by hyphens, without "plan" at its end.</summary>
    private static string Named(string name)
    {
        var words = Path.GetFileNameWithoutExtension(name).ToLowerInvariant().Split(['_', '-', ' '], StringSplitOptions.RemoveEmptyEntries).ToList();
        if (words is [.., "plan"] && words.Count > 1)
        {
            words.RemoveAt(words.Count - 1);
        }

        return words.Count == 0 ? "" : $"-{string.Join('-', words)}";
    }

    private static PlanAddressed Refused(params string[] refusals) => new(null, null, refusals);
}
