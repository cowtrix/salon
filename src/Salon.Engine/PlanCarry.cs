using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

public sealed partial class PlanBranches
{
    /// <summary>
    /// The checks of <paramref name="checks"/> that need not run on <paramref name="commit"/>. Each is carried from
    /// the newest commit behind it, by ancestry, at which a run of the same kind says how the check stood: only where
    /// it passed there and ignores every path changed since. The order of the log says nothing of which commit is
    /// newer, since a run the branch has passed may be recorded late. The runs are the log's, of the same kind, and
    /// <paramref name="taskRuns"/>, the own check results of the task <paramref name="taskId"/>; a landing also reads
    /// the branch's runs, for the ordinary checks only. This is the one place the rule lives.
    /// </summary>
    internal static IReadOnlyList<CarriedCheck> Carried(IRepository repository, PlanLog log, bool landing, SalonConfig config, IReadOnlyList<string> checks, string commit, string? taskId = null, IReadOnlyList<CheckRun>? taskRuns = null)
    {
        var ignoring = checks.Where(name => config.CheckIgnores.TryGetValue(name, out var ignores) && ignores.Count > 0).ToList();
        if (ignoring.Count == 0)
        {
            return [];
        }

        var ordinary = config.OrdinaryChecks;
        var runs = log.Read().Select(e => RunOf(e, landing)).OfType<CheckRun>()
            .Concat((taskRuns ?? []).Select(run => run with { TaskId = taskId })).ToList();
        var known = new Dictionary<(string, string), bool>();
        bool Behind(string earlier, string later)
        {
            if (!known.TryGetValue((earlier, later), out var behind))
            {
                known[(earlier, later)] = behind = repository.IsAncestor(earlier, later);
            }

            return behind;
        }

        List<CarriedCheck> carried = [];
        foreach (var name in ignoring)
        {
            // At one commit the later run stands, as a recheck's does over the run that failed.
            var stood = new Dictionary<string, bool>(StringComparer.Ordinal);
            var from = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (var run in runs.Where(run => !run.OfBranch || ordinary.Contains(name)))
            {
                var failed = run.Failed == name || run.Unpassed.Contains(name);
                if (run.Passed.Contains(name) || failed)
                {
                    stood[run.Commit] = !failed;
                    from[run.Commit] = run.TaskId;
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

            if (newest.Count == 0 || newest.Any(at => !stood[at]))
            {
                continue;
            }

            var changed = BearingOnChecks(repository.PathsChanged(newest[0], commit));
            if (changed.All(path => Globs.MatchesAny(config.CheckIgnores[name], path)))
            {
                carried.Add(new CarriedCheck(name, newest[0], changed.Count) { Task = from[newest[0]] });
            }
        }

        return carried;
    }

    /// <summary>What an event says was run, where it is of a landing's checks or of the branch's, as asked; a landing's also takes the branch's, marked. A stopped run says nothing.</summary>
    private static CheckRun? RunOf(PlanEvent e, bool landing) => e switch
    {
        LandingChecked x when landing => Advised(new CheckRun(x.Commit, x.Passed, x.Failed), x.Advised),
        BranchChecked x => new CheckRun(x.Commit, x.Passed, x.Failed) { OfBranch = landing },
        BranchRechecked x when x.Of == BranchFailure.ForLanding => landing ? Advised(new CheckRun(x.Commit, x.Passed, x.Failed), x.Advised) : null,
        BranchRechecked x => new CheckRun(x.Commit, x.Passed, x.Failed) { OfBranch = landing },
        _ => null,
    };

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

        public string? TaskId { get; init; }

        public bool OfBranch { get; init; }
    }
}
