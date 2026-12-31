using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

public sealed partial class PlanBranches
{
    /// <summary>
    /// The checks of <paramref name="checks"/> that need not run on <paramref name="commit"/>, carried or skipped;
    /// only a check with ignores is either. Both look at the newest commits behind it, by ancestry, at which a run of
    /// the same kind says how the check stood. The order of the log says nothing of which commit is newer, since a run
    /// the branch has passed may be recorded late. The runs are the log's, of the same kind, and
    /// <paramref name="taskRuns"/>, the own check results of the task <paramref name="taskId"/>; a landing also reads
    /// the branch's runs, for the ordinary checks only, and a run of the branch reads what a landing's run said at
    /// <paramref name="commit"/> itself, so that runs at one commit share passes. A check that one of the log's
    /// records holds as carried is a pass at the commit it was carried from, where no run read says how it stood
    /// there.
    /// A check is carried from such a commit where it passed there and ignores every path changed since. A pass got
    /// only on a rerun (<see cref="OnRerunOnly"/>) is carried to no other commit. A check not carried is skipped where
    /// it failed at none of those commits, there being none perhaps, and ignores every path by which the commit
    /// differs from the repository's (<see cref="BeyondRepository"/>). A skip is no run and no pass: nothing is
    /// carried from it. This is the one place the rules live.
    /// </summary>
    internal static ChecksNotRun NotRun(IRepository repository, PlanLog log, bool landing, SalonConfig config, IReadOnlyList<string> checks, string commit, string? taskId = null, IReadOnlyList<CheckRun>? taskRuns = null)
    {
        var ignoring = checks.Where(name => config.CheckIgnores.TryGetValue(name, out var ignores) && ignores.Count > 0).ToList();
        if (ignoring.Count == 0)
        {
            return new([], null);
        }

        var ordinary = config.OrdinaryChecks;
        var events = log.Read();
        // A task ran its own checks before its merge made any run of the plan's branch at the same commit.
        var runs = (taskRuns ?? []).Select(run => run with { TaskId = taskId })
            .Concat(events.Select(e => RunOf(e, landing) ?? (landing ? null : LandingRunAt(e, commit))).OfType<CheckRun>())
            .ToList();
        var onRerunOnly = OnRerunOnly(events);
        var known = new Dictionary<(string, string), bool>();
        bool Behind(string earlier, string later)
        {
            if (!known.TryGetValue((earlier, later), out var behind))
            {
                known[(earlier, later)] = behind = repository.IsAncestor(earlier, later);
            }

            return behind;
        }

        // Read once, and only where a check may be skipped.
        var beyond = new Lazy<IReadOnlyList<string>?>(() => BeyondRepository(repository, log, commit));
        List<CarriedCheck> carried = [];
        List<string> skipped = [];
        foreach (var name in ignoring)
        {
            bool Ignored(IReadOnlyList<string> paths) => paths.All(path => Globs.MatchesAny(config.CheckIgnores[name], path));
            // At one commit the later run stands, as a recheck's does over the run that failed.
            var stood = new Dictionary<string, bool>(StringComparer.Ordinal);
            var from = new Dictionary<string, string?>(StringComparer.Ordinal);
            var read = runs.Where(run => !run.OfBranch || ordinary.Contains(name)).ToList();
            foreach (var run in read)
            {
                var failed = run.Failed == name || run.Unpassed.Contains(name);
                if (run.Passed.Contains(name) || failed)
                {
                    stood[run.Commit] = !failed;
                    from[run.Commit] = run.TaskId;
                }
            }

            // Only once every run is in, as a carried check is no run and replaces none.
            foreach (var earlier in read.SelectMany(run => run.Carried).Where(c => c.Check == name))
            {
                if (stood.TryAdd(earlier.From, true))
                {
                    from[earlier.From] = earlier.Task;
                }
            }

            List<string> newest = [];
            foreach (var at in stood.Keys.Where(at => Behind(at, commit)))
            {
                if (!newest.Any(later => Behind(at, later)))
                {
                    newest.RemoveAll(earlier => Behind(earlier, at));
                    newest.Add(at);
                }
            }

            if (newest.Any(at => !stood[at]))
            {
                continue;
            }

            if (newest.Count > 0 && !newest.Any(at => at != commit && onRerunOnly.Contains((at, name))))
            {
                var changed = BearingOnChecks(repository.PathsChanged(newest[0], commit));
                if (Ignored(changed))
                {
                    carried.Add(new CarriedCheck(name, newest[0], changed.Count) { Task = from[newest[0]] });
                    continue;
                }
            }

            if (beyond.Value is { } differing && Ignored(differing))
            {
                skipped.Add(name);
            }
        }

        return new(carried, skipped.Count > 0 ? skipped : null);
    }

    /// <summary>
    /// The paths by which <paramref name="commit"/> differs from the commit of the repository's branch that it holds,
    /// the catalogue left out; null where that commit is unknown or the paths cannot be read.
    /// </summary>
    private static IReadOnlyList<string>? BeyondRepository(IRepository repository, PlanLog log, string commit)
    {
        var plan = log.State();
        try
        {
            // A mend holds the commit it takes in before the taking in is recorded.
            var from = plan.Conflict is { } conflict && repository.IsAncestor(conflict.From, commit) ? conflict.From : plan.Holds;
            return from is null ? null : BearingOnChecks(repository.PathsChanged(from, commit));
        }
        catch (Exception e) when (e is GitException or SourceControlException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// The checks a commit of a plan's branch is not run for: those carried, and the names of those skipped, null where
    /// none was.
    /// </summary>
    internal sealed record ChecksNotRun(IReadOnlyList<CarriedCheck> Carried, IReadOnlyList<string>? Skipped)
    {
        public bool Has(string check) => Carried.Any(carried => carried.Check == check) || Skipped?.Contains(check) == true;
    }

    /// <summary>
    /// The commit and check of each pass that a run of the plan's branch got only on a rerun, with no run since that
    /// passed the check there without one. A run records no identity, so a result is taken as another run's than the
    /// rerun's only where a run of its kind was recorded after the rerun with the check still to pass. A pass that was
    /// only kept is of no such run.
    /// </summary>
    private static HashSet<(string Commit, string Check)> OnRerunOnly(IReadOnlyList<PlanEvent> events)
    {
        // For each, the kinds of run recorded since the rerun with the check still to pass.
        Dictionary<(string Commit, string Check), HashSet<(bool Rechecked, BranchFailure Why, string? Of)>> marked = [];
        foreach (var e in events)
        {
            if (e is CheckPassedUnchanged rerun)
            {
                marked[(rerun.Commit, rerun.Rerun.Check)] = [];
            }
            else if (e is ChecksBegun begun)
            {
                foreach (var (at, since) in marked)
                {
                    if (at.Commit == begun.Commit && begun.Checks.Contains(at.Check) && !begun.Passed.Contains(at.Check) && begun.Advised?.Any(a => a.Check == at.Check) != true)
                    {
                        since.Add((begun.Rechecked, begun.Why, begun.Rechecked ? null : begun.Why == BranchFailure.ForLanding ? begun.Gate : begun.TaskId));
                    }
                }
            }
            else
            {
                (string Commit, (bool, BranchFailure, string?) Kind, IReadOnlyList<string>? Kept)? result = e switch
                {
                    LandingChecked x => (x.Commit, (false, BranchFailure.ForLanding, x.Gate), x.Kept),
                    BranchChecked x => (x.Commit, (false, x.TaskId.Length > 0 ? BranchFailure.AfterTask : BranchFailure.AfterTakingIn, x.TaskId), x.Kept),
                    BranchRechecked x => (x.Commit, (true, x.Of, null), null),
                    _ => null,
                };
                if (result is not var (commit, kind, kept) || RunOf(e, true) is not { } run)
                {
                    continue;
                }

                foreach (var name in run.Passed.Where(name => kept?.Contains(name) != true))
                {
                    if (marked.TryGetValue((commit, name), out var since) && since.Contains(kind))
                    {
                        marked.Remove((commit, name));
                    }
                }
            }
        }

        return [.. marked.Keys];
    }

    /// <summary>What an event says was run, where it is of a landing's checks or of the branch's, as asked; a landing's also takes the branch's, marked. A stopped run says nothing.</summary>
    private static CheckRun? RunOf(PlanEvent e, bool landing) => e switch
    {
        LandingChecked x when landing => Advised(new CheckRun(x.Commit, x.Passed, x.Failed) { Carried = x.Carried }, x.Advised),
        BranchChecked x => new CheckRun(x.Commit, x.Passed, x.Failed) { OfBranch = landing, Carried = x.Carried },
        BranchRechecked x when x.Of == BranchFailure.ForLanding => landing ? Advised(new CheckRun(x.Commit, x.Passed, x.Failed), x.Advised) : null,
        BranchRechecked x => new CheckRun(x.Commit, x.Passed, x.Failed) { OfBranch = landing },
        _ => null,
    };

    /// <summary>What a landing's run at the commit itself said, for a merge's or a taking in's run: its own results, not what it carried.</summary>
    private static CheckRun? LandingRunAt(PlanEvent e, string commit) =>
        e is LandingChecked or BranchRechecked { Of: BranchFailure.ForLanding } && RunOf(e, true) is { } run && run.Commit == commit
            ? run with { Carried = [] }
            : null;

    /// <summary>The run with what its advisory checks said of the commit: a pass stands as any pass, and what did not pass ends the carrying of an earlier one.</summary>
    private static CheckRun Advised(CheckRun run, IReadOnlyList<AdvisedCheck>? advised) => advised is null ? run : run with
    {
        Passed = [.. run.Passed, .. advised.Where(check => check.Outcome == AdvisedOutcome.Passed).Select(check => check.Check)],
        Unpassed = [.. advised.Where(check => check.Outcome != AdvisedOutcome.Passed).Select(check => check.Check)],
    };

    /// <summary>A run of checks: a commit, the names that passed there and the one that failed. <see cref="OfBranch"/> marks the branch's own run read for a landing.</summary>
    internal sealed record CheckRun(string Commit, IReadOnlyList<string> Passed, string? Failed)
    {
        /// <summary>The advisory checks that did not pass.</summary>
        public IReadOnlyList<string> Unpassed { get; init; } = [];

        /// <summary>The checks the run's record holds as carried: none was run.</summary>
        public IReadOnlyList<CarriedCheck> Carried { get; init; } = [];

        public string? TaskId { get; init; }

        public bool OfBranch { get; init; }
    }
}
