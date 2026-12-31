using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

public sealed partial class PlanBranches
{
    /// <summary>
    /// <paramref name="begun"/> with what need not run again of <paramref name="checks"/> as passed already: what a
    /// run of the same commit had passed, after a task's merge, after a taking in or at a landing, where it ended with
    /// no result and none was recorded there since. A check stands as the newest such run that ended it says, and is
    /// kept only where its mark is as it was in that run. A recheck is no such run. This is the one place the rule
    /// lives.
    /// </summary>
    internal static ChecksBegun Resumed(PlanLog log, SalonConfig config, IReadOnlyList<string> checks, ChecksBegun begun)
    {
        var cut = CutShort(log.Read(), begun);
        List<string> passed = [];
        List<AdvisedCheck> advised = [];
        List<CheckTook> took = [];
        // Salon's own check of the plans is never kept: its rule may have changed with the build of salon.
        foreach (var name in checks.Where(name => name != Plans.CheckName))
        {
            // A run may be asked for fewer checks than one before it, so the latest run alone does not say all.
            var source = cut.FirstOrDefault(run => run.Passed.Contains(name) || run.Advised?.Any(ended => ended.Check == name) == true);
            if (source?.Marks?.GetValueOrDefault(name) != Mark(config, name))
            {
                continue;
            }

            if (source.Passed.Contains(name))
            {
                passed.Add(name);
                took.AddRange((source.Took ?? []).Where(one => one.Check == name));
            }
            else
            {
                advised.AddRange(source.Advised!.Where(ended => ended.Check == name && ended.Outcome == AdvisedOutcome.Passed));
            }
        }

        return passed.Count + advised.Count == 0 ? begun : begun with
        {
            Passed = passed,
            Advised = advised.Count > 0 ? advised : null,
            Took = took,
            Kept = [.. checks.Where(name => passed.Contains(name) || advised.Any(ended => ended.Check == name))],
        };
    }

    /// <summary>
    /// The records, newest first, of the runs of the commit of <paramref name="of"/>, of whatever kind, since a result
    /// was last recorded there. The caller holds the commit's lock, so those runs have ended.
    /// </summary>
    private static List<ChecksBegun> CutShort(IReadOnlyList<PlanEvent> events, ChecksBegun of)
    {
        List<ChecksBegun> cut = [];
        for (var at = events.Count - 1; at >= 0; at--)
        {
            switch (events[at])
            {
                case ChecksBegun { Rechecked: false } x when x.Commit == of.Commit:
                    cut.Add(x);
                    break;
                case ChecksStopped x when x.Commit == of.Commit:
                case BranchChecked b when b.Commit == of.Commit:
                case LandingChecked l when l.Commit == of.Commit:
                case BranchRechecked r when r.Commit == of.Commit:
                    return cut;
            }
        }

        return cut;
    }

    /// <summary>The mark of each check's command and of the settings that bear on how it ends, as a run records them.</summary>
    internal static IReadOnlyDictionary<string, string> Marks(SalonConfig config, IReadOnlyList<string> checks) =>
        checks.Distinct(StringComparer.Ordinal).ToDictionary(name => name, name => Mark(config, name), StringComparer.Ordinal);

    // The configuration is read from the main checkout's disk, so one commit does not prove one command.
    internal static string Mark(SalonConfig config, string name)
    {
        var advisory = config.Advisory.TryGetValue(name, out var minutes);
        return TextMarks.Of(JsonSerializer.Serialize(new object?[]
        {
            config.Checks.GetValueOrDefault(name),
            config.CheckReaders.GetValueOrDefault(name),
            advisory,
            advisory ? minutes : config.CheckTimeoutOrDefault,
            // What runs a test reader's failed tests again alone, whose pass counts as the check's.
            config.ReaderOf(name) is DotnetTestReader ? config.Tools.Test : null,
        }));
    }
}
