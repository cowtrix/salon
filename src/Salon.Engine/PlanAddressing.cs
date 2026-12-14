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

/// <summary>Gives a plan written before it had an address the next one, when a task is first to build a step of it.</summary>
public sealed class PlanAddressing(ISourceControl sourceControl, CatalogueFactory catalogues, TaskArchiveFactory archives)
{
    /// <summary>
    /// Gives a document in the plans folder the next plan address from the catalogue, and renames it
    /// <c>&lt;address&gt;-&lt;name&gt;.md</c>. A document elsewhere, one with an address, and one the plan's check refuses
    /// are given none, and no number is used for them.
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
        var text = File.ReadAllText(path);
        var others = CurrentPlans.Marked(main, PlanFiles.Read(checkout));

        // The address the catalogue will most likely give; what the plan says is read against the one it does.
        if (Problems(checkout, new Address(prefix, Addresses.Plan, inUse + 1), text, others) is { Count: > 0 } before)
        {
            return Refused([.. before]);
        }

        var plan = catalogue.Mint(Addresses.Plan, inUse);
        if (plan.Number != inUse + 1 && Problems(checkout, plan, text, others) is { Count: > 0 } after)
        {
            return Refused([$"{plan} is used, and {name} is not renamed:", .. after]);
        }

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

    /// <summary>What a plan's check would refuse the document for as the plan at an address, among the others.</summary>
    private static List<string> Problems(string checkout, Address plan, string text, IReadOnlyList<PlanDocument> others)
    {
        var read = PlanFiles.WithNamed(checkout, Plans.Read(plan, text));
        return [.. Plans.Check(read).Concat(Plans.CheckTogether([.. others, read]).Problems.Where(p => p.Plan == plan)).Select(p => p.Message)];
    }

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
