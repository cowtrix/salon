using System.Diagnostics;
using System.Runtime.CompilerServices;
using Salon.Core;

namespace Salon.Engine;

/// <summary>Checks recorded as begun, and whether what runs them still lives: one that was killed records no end.</summary>
public static class RunningChecks
{
    private static readonly Lazy<ChecksRunner> Own = new(() =>
    {
        using var process = Process.GetCurrentProcess();
        return new ChecksRunner(process.Id, ProcessIdentity.StartOf(process));
    });

    internal static ChecksRunner Here => Own.Value;

    public static bool Lives(ChecksBegun begun) =>
        begun.Runner is not { } runner || ProcessIdentity.IsAlive(runner.ProcessId, runner.StartedAt);

    // What is kept of a state is told by the object it was read for, so a state is cut once.
    private static readonly ConditionalWeakTable<PlanState, PlanState> CutOff = new();

    /// <summary>The state with no checks under way where what ran them is gone: the same object at each asking.</summary>
    public static PlanState Standing(PlanState state) =>
        state.Checking is { } begun && !Lives(begun)
            ? CutOff.GetValue(state, folded => folded with { Checking = null, LatestRun = PlanChecksRun.Cut(folded.LatestRun, begun.Commit) })
            : state;

    internal static void Begin(PlanLog log, TimeProvider time, ChecksBegun begun) =>
        log.Append(time, _ => begun with { Runner = Here });

    /// <summary>Ends what this process began on a commit and recorded no end of. It never hides why the run ended.</summary>
    internal static void End(PlanLog log, TimeProvider time, string commit)
    {
        try
        {
            log.Append(time, plan => plan.Checking is { } begun && begun.Commit == commit && begun.Runner == Here ? new ChecksCutOff { Commit = commit } : null);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
        }
    }
}
