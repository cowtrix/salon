using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>How a check ended, once run again where it may be.</summary>
/// <param name="Output">What the run that settled it said: of a failure of named tests, the first run's.</param>
/// <param name="Rerun">The two runs, where there were two.</param>
internal sealed record CheckOutcome(int ExitCode, string Output, CommandUsage? Usage, CheckRerun? Rerun)
{
    public bool PassedUnchanged => ExitCode == 0 && Rerun is not null;

    /// <summary>
    /// The tests named as failed, read from all the runs printed: of a failure, those of either run; of a pass
    /// unchanged, those that then passed.
    /// </summary>
    public IReadOnlyList<string> Tests { get; init; } = [];
}

/// <summary>
/// Runs a check, and once more on the same commit where it failed for a fault, or its few named tests failed. There is
/// never a third run, and an advisory check stopped at its limit gets no second.
/// </summary>
internal static class CheckReruns
{
    /// <param name="run">Runs the whole check when given null, else the command line given, of selected tests.</param>
    /// <param name="changed">The files changed up to the commit checked; null where they cannot be told, and no test is run again alone.</param>
    public static async Task<CheckOutcome> RunAsync(
        SalonConfig config,
        string name,
        Func<string?, Task<(int ExitCode, string Output, CommandUsage? Usage)>> run,
        Func<IReadOnlyList<string>?> changed)
    {
        var first = await run(null);
        var once = new CheckOutcome(first.ExitCode, first.Output, first.Usage, null);
        if (first.ExitCode == 0 || name == Plans.CheckName)
        {
            return once;
        }

        var failed = CheckFaults.NamedFailures(config, name, first.Output);
        once = once with { Tests = failed };

        // It holds nothing, and a second run would only delay what waits on it by its limit again.
        if (config.Advisory.ContainsKey(name) && CheckOutput.StopOf(first.Output) is not null)
        {
            return once;
        }

        var fault = CheckFaults.Of(config, name, first.Output);
        IReadOnlyList<string> tests = [];
        string? selected = null;
        if (fault is null)
        {
            if (changed() is not { } files || CheckFaults.TestsToRunAgain(config, name, first.Output, files) is not { } named)
            {
                return once;
            }

            // A check may run tiers that a selection leaves out, and a failed test filtered out would not run again.
            selected = ToolCommands.Plan(config, CheckFaults.Tool, [.. named, ToolCommands.EveryTier], OperatingSystem.IsWindows()).CommandLine;
            if (selected is null)
            {
                return once;
            }

            tests = named;
        }

        var second = await run(selected);
        var passed = selected is null ? second.ExitCode == 0 : CheckFaults.SelectedPassed(config, name, second.ExitCode, second.Output, tests.Count);
        var rerun = new CheckRerun
        {
            Check = name,
            Fault = fault,
            FaultAgain = fault is null || passed ? null : CheckFaults.Of(config, name, second.Output),
            Tests = tests,
            First = CheckOutput.Kept(first.Output),
            Second = CheckOutput.Kept(second.Output),
        };
        if (passed)
        {
            return new CheckOutcome(0, second.Output, second.Usage, rerun) { Tests = selected is null ? failed : tests };
        }

        IReadOnlyList<string> either = [.. failed.Union(CheckFaults.NamedFailures(config, name, second.Output), StringComparer.Ordinal)];
        return selected is null ? new CheckOutcome(second.ExitCode, second.Output, second.Usage, rerun) { Tests = either }
            // A run of named tests may have run nothing, and says less of the failure than the whole check did.
            : new CheckOutcome(first.ExitCode, first.Output, second.Usage, rerun) { Tests = either };
    }

    /// <summary>
    /// The files the plan's branch, at a commit, changed against the branch it lands in; what it took in from there
    /// is not counted. Null where that cannot be told, as where the two would not merge cleanly.
    /// </summary>
    public static IReadOnlyList<string>? Changed(IRepository repository, PlanState state, string commit)
    {
        try
        {
            if (state.Into is null)
            {
                return null;
            }

            var into = repository.ResolveBranch(state.Into);
            // Against the merge of the two, what the other branch changed since it was last taken in does not differ.
            var merged = repository.MergeCommits(commit, into, CommitLines.Message(CommitKind.TakeIn, state.Into));
            return merged is null ? null : repository.PathsChangedWithLibraries(into, merged);
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
