using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

public sealed partial class PlanBranches
{
    /// <summary>
    /// <paramref name="begun"/> with what need not run again of <paramref name="checks"/> as passed already: what the
    /// latest run of the same commit, reason, gate and task had passed, where it ended with no result, cut off or its
    /// runner gone. A check is kept only where its mark is as it was then. A recheck is no such run. This is the one
    /// place the rule lives.
    /// </summary>
    internal static ChecksBegun Resumed(PlanLog log, SalonConfig config, IReadOnlyList<string> checks, ChecksBegun begun)
    {
        if (CutShort(log.Read(), begun) is not { Marks: { } marks } source)
        {
            return begun;
        }

        // Salon's own check of the plans is never kept: its rule may have changed with the build of salon.
        bool Unchanged(string name) => name != Plans.CheckName && checks.Contains(name) && marks.GetValueOrDefault(name) == Mark(config, name);
        List<string> passed = [.. source.Passed.Where(Unchanged)];
        List<AdvisedCheck> advised = [.. (source.Advised ?? []).Where(run => run.Outcome == AdvisedOutcome.Passed && Unchanged(run.Check))];
        return passed.Count + advised.Count == 0 ? begun : begun with
        {
            Passed = passed,
            Advised = advised.Count > 0 ? advised : null,
            Took = [.. (source.Took ?? []).Where(took => passed.Contains(took.Check))],
            Kept = [.. checks.Where(name => passed.Contains(name) || advised.Any(run => run.Check == name))],
        };
    }

    /// <summary>The last record of the latest run of the kind of <paramref name="of"/>, where that run gave no result; null otherwise.</summary>
    private static ChecksBegun? CutShort(IReadOnlyList<PlanEvent> events, ChecksBegun of)
    {
        var cut = false;
        for (var at = events.Count - 1; at >= 0; at--)
        {
            switch (events[at])
            {
                case ChecksBegun { Rechecked: false } x when x.Commit == of.Commit && x.Why == of.Why && x.Gate == of.Gate && x.TaskId == of.TaskId:
                    return cut || !RunningChecks.Lives(x) ? x : null;
                case ChecksCutOff x when x.Commit == of.Commit:
                    cut = true;
                    break;
                case ChecksStopped x when x.Commit == of.Commit && x.Gate == of.Gate:
                case BranchChecked b when of.Why != BranchFailure.ForLanding && b.Commit == of.Commit && b.TaskId == of.TaskId:
                case LandingChecked l when of.Why == BranchFailure.ForLanding && l.Commit == of.Commit && l.Gate == of.Gate:
                case BranchRechecked r when r.Of == of.Why && r.Commit == of.Commit:
                    return null;
            }
        }

        return null;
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
