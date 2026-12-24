using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

public sealed partial class PlanBranches
{
    private readonly Dictionary<(string Tip, string From), IReadOnlyList<string>?> _incoming = [];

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

    internal int Kept => _incoming.Count;

    // Null where the two would not merge cleanly. Kept: each asking of git for the merge makes a commit.
    private IReadOnlyList<string>? Incoming(string tip, string from)
    {
        if (!_incoming.TryGetValue((tip, from), out var paths))
        {
            // An answer is asked for again only while both commits are still the tip of a branch.
            var tips = repository.BranchTips().Values.ToHashSet();
            foreach (var key in _incoming.Keys.Where(key => !tips.Contains(key.Tip) || !tips.Contains(key.From)).ToList())
            {
                _incoming.Remove(key);
            }

            var merged = repository.MergeCommits(tip, from, CommitLines.Message(CommitKind.TakeIn, from[..Math.Min(7, from.Length)]));
            _incoming[(tip, from)] = paths = merged is null ? null : repository.PathsChanged(tip, merged);
        }

        return paths;
    }
}
