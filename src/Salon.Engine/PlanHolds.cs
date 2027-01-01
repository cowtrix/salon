using System.Collections.Concurrent;
using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// The merges asked about on one repository, each by its two commits: the paths the merge would change on the first,
/// or null where the two conflict, and never the merge commit. Shared by all who read the repository, and in no file.
/// </summary>
public sealed class KeptMerges
{
    private readonly Lock _lock = new();
    private string? _records;
    private ConcurrentDictionary<(string Tip, string From), IReadOnlyList<string>?> _pairs = new();

    // git can be told to put another commit in the place of one, so what was kept under other records is dropped.
    // Who still holds the old ones keeps its late answers there.
    internal ConcurrentDictionary<(string Tip, string From), IReadOnlyList<string>?> Under(string records)
    {
        lock (_lock)
        {
            if (_records != records)
            {
                (_records, _pairs) = (records, new());
            }

            return _pairs;
        }
    }

    internal int Count
    {
        get
        {
            lock (_lock)
            {
                return _pairs.Count;
            }
        }
    }
}

public sealed partial class PlanBranches
{
    /// <summary>
    /// Whether taking <paramref name="from"/> into the plan's branch at <paramref name="tip"/> waits: a landing's
    /// checks run there, and each of them ignores every path the taking in would change, so what passes is carried
    /// to what it leaves. Not where that cannot be told.
    /// </summary>
    internal bool WaitsOnLanding(PlanState plan, string tip, string from)
    {
        if (RunningChecks.Standing(plan).Checking is not { Why: BranchFailure.ForLanding } begun || begun.Commit != tip)
        {
            return false;
        }

        try
        {
            var config = ConfigLoader.Load(repository.MainRootFolder);
            return Incoming(tip, from) is { } incoming
                && BearingOnChecks(incoming) is var paths
                && config.LandingChecks.All(check => config.CheckIgnores.TryGetValue(check, out var ignores) && paths.All(path => Globs.MatchesAny(ignores, path)));
        }
        catch (Exception e) when (e is SalonSetupException or SourceControlException or JsonException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Whether the plan's branch at <paramref name="tip"/> has all of <paramref name="from"/> that bears on it: the
    /// commit itself, or everything but the catalogue, which moves the repository's branch with each address given.
    /// </summary>
    public bool HoldsAllOf(string tip, string from) =>
        repository.IsAncestor(from, tip) || Incoming(tip, from) is { Count: > 0 } paths && BearingOnChecks(paths).Count == 0;

    // Salon's catalogue changes with each address given, so no check's result is taken to rest on it.
    internal static IReadOnlyList<string> BearingOnChecks(IReadOnlyList<string> paths) =>
        [.. paths.Where(path => path != Catalogue.RelativePath)];

    internal int Kept => merges.Count;

    // Null where the two would not merge cleanly. Kept: each asking of git for the merge makes a commit. Where git
    // fails, it throws and nothing is kept. Null, and not kept, where the libraries cannot be told.
    private IReadOnlyList<string>? Incoming(string tip, string from)
    {
        var kept = merges.Under(repository.AncestryRecords());
        if (!kept.TryGetValue((tip, from), out var paths))
        {
            // An answer is asked for again only while both commits are still the tip of a branch.
            var tips = repository.BranchTips().Values.ToHashSet();
            foreach (var key in kept.Keys.Where(key => !tips.Contains(key.Tip) || !tips.Contains(key.From)))
            {
                kept.TryRemove(key, out _);
            }

            try
            {
                var merged = repository.MergeCommits(tip, from, CommitLines.Message(CommitKind.TakeIn, from[..Math.Min(7, from.Length)]));
                kept[(tip, from)] = paths = merged is null ? null : repository.PathsChanged(tip, merged);
            }
            catch (UnresolvedLibrariesException)
            {
                return null;
            }
        }

        return paths;
    }
}
