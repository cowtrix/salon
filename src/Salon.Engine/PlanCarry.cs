using Salon.Core;

namespace Salon.Engine;

public sealed partial class PlanBranches
{
    /// <summary>
    /// The checks of <paramref name="checks"/> that need not run on <paramref name="commit"/>. Each is carried from
    /// the newest commit behind it, by ancestry, at which a run of the same kind says how the check stood: only where
    /// it passed there and ignores every path changed since. The order of the log says nothing of which commit is
    /// newer, since a run the branch has passed may be recorded late.
    /// </summary>
    private IReadOnlyList<CarriedCheck> Carried(PlanLog log, bool landing, SalonConfig config, IReadOnlyList<string> checks, string commit)
    {
        var ignoring = checks.Where(name => config.CheckIgnores.TryGetValue(name, out var ignores) && ignores.Count > 0).ToList();
        if (ignoring.Count == 0)
        {
            return [];
        }

        var runs = log.Read().Select(e => RunOf(e, landing)).OfType<CheckRun>().ToList();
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
            foreach (var run in runs)
            {
                if (run.Passed.Contains(name))
                {
                    stood[run.Commit] = true;
                }
                else if (run.Failed == name)
                {
                    stood[run.Commit] = false;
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
                carried.Add(new CarriedCheck(name, newest[0], changed.Count));
            }
        }

        return carried;
    }

    /// <summary>What an event says was run, where it is of a landing's checks or of the branch's, as asked. A stopped run says nothing.</summary>
    private static CheckRun? RunOf(PlanEvent e, bool landing) => e switch
    {
        LandingChecked x when landing => new CheckRun(x.Commit, x.Passed, x.Failed),
        BranchChecked x when !landing => new CheckRun(x.Commit, x.Passed, x.Failed),
        BranchRechecked x when (x.Of == BranchFailure.ForLanding) == landing => new CheckRun(x.Commit, x.Passed, x.Failed),
        _ => null,
    };

    private sealed record CheckRun(string Commit, IReadOnlyList<string> Passed, string? Failed);
}
