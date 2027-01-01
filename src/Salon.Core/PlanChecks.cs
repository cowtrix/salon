using System.Text.Json.Serialization;

namespace Salon.Core;

/// <summary>The process that runs checks, told apart from a later one of the same id by when it started.</summary>
public sealed record ChecksRunner(int ProcessId, DateTimeOffset? StartedAt);

/// <summary>
/// A check on the plan's branch began. One is recorded for each check run; carried and skipped checks are not run. A later one
/// replaces it, and a result, a stop or a cut-off of its commit ends it.
/// </summary>
public sealed record ChecksBegun : PlanEvent
{
    public required string Commit { get; init; }

    /// <summary>The checks the run is to make, in order.</summary>
    public required IReadOnlyList<string> Checks { get; init; }

    /// <summary>Those of <see cref="Checks"/> the run has passed; the first that has not ended is running, or waits its turn.</summary>
    public IReadOnlyList<string> Passed { get; init; } = [];

    /// <summary>The advisory checks of <see cref="Checks"/> that have ended, however they did: none is in <see cref="Passed"/>. Null where none has.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AdvisedCheck>? Advised { get; init; }

    /// <summary>What the checks are for; of a recheck, the failure it runs again.</summary>
    public required BranchFailure Why { get; init; }

    /// <summary>The gate reached, for a landing's checks.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Gate { get; init; }

    /// <summary>The commit of the repository's branch taken in, for the checks after a taking in.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? From { get; init; }

    /// <summary>The task whose merge is checked; empty otherwise.</summary>
    public string TaskId { get; init; } = "";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ChecksRunner? Runner { get; init; }

    /// <summary>The checks the run did not make because an earlier commit's pass carried; not among <see cref="Checks"/>. Null where it carried none, and in a log written before it was recorded.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CarriedCheck>? Carried { get; init; }

    /// <summary><see cref="BranchChecked.Skipped"/>: none is among <see cref="Checks"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Skipped { get; init; }

    /// <summary>How each of <see cref="Passed"/> ended and how long it took. Null in a log written before it was recorded.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CheckTook>? Took { get; init; }

    /// <summary>
    /// Those of <see cref="Passed"/> and <see cref="Advised"/> that the run did not make: an earlier run of the commit
    /// passed them and gave no result. Null where there is none, and in a log written before it was recorded.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Kept { get; init; }

    /// <summary>
    /// A mark of each check's command and of the settings that bear on how it ends, by check name: a later run keeps a
    /// pass only where the mark is the same. Null in a log written before it was recorded.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, string>? Marks { get; init; }

    /// <summary>The user asked for the run, to run failed checks again.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Rechecked { get; init; }

    /// <summary>Whether <see cref="Running"/> has not begun, as another run of the check is under way.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AwaitsTurn { get; init; }

    /// <summary>The check the run is at.</summary>
    public string? Running => Checks.FirstOrDefault(check => !Passed.Contains(check) && Advised?.Any(ended => ended.Check == check) != true);
}

/// <summary>A run of checks ended with nothing to record: it was cut off, or its result had no place.</summary>
public sealed record ChecksCutOff : PlanEvent
{
    public required string Commit { get; init; }
}

/// <summary>
/// A pause held the checks of a task's merge, before the first or between two. They are to be run once no pause holds
/// the task.
/// </summary>
public sealed record ChecksHeld : PlanEvent
{
    public required string Commit { get; init; }
    public required string TaskId { get; init; }
}

/// <summary>A task's merge whose checks a pause held (<see cref="ChecksHeld"/>) and that has had no result yet.</summary>
public sealed record TaskChecksHeld(string Commit, string TaskId);

public enum LandingRestartCause
{
    TookIn,
    BranchMoved,
    TaskMerged,
}

/// <summary>Why a landing last went round again.</summary>
/// <param name="Commit">The commit that sent it: of the repository's branch where that moved, else of the plan's.</param>
/// <param name="To">The commit the plan's branch was left at.</param>
public sealed record LandingRestart(string Gate, LandingRestartCause Cause, string Commit, string To)
{
    public string Said(string? into) => $"Started again: {Cause switch
    {
        LandingRestartCause.TookIn => $"{into ?? "main"} moved",
        LandingRestartCause.TaskMerged => "a task was merged",
        _ => "the branch moved",
    }} ({PlanChecksText.Short(Commit)}).";
}

/// <summary>What is going on with the checks of a plan's branch, as the page shows it.</summary>
/// <param name="Gate">The gate whose landing it is of; null where of none.</param>
/// <param name="UnderWay">The checks that run now.</param>
/// <param name="Restarted">The line saying the landing went round again.</param>
/// <param name="Dropped">The line saying a run's result was dropped.</param>
public sealed record PlanChecksView(string? Gate, ChecksBegun? UnderWay, string? Restarted, string? Dropped)
{
    /// <summary>Whether two say the same; a record of the log is told apart by its number.</summary>
    public bool Same(PlanChecksView other) =>
        Gate == other.Gate && Restarted == other.Restarted && Dropped == other.Dropped && UnderWay?.Seq == other.UnderWay?.Seq;

    /// <summary>Null where there is nothing to say.</summary>
    public static PlanChecksView? Of(PlanState state)
    {
        var restarted = state.RestartedUntold?.Said(state.Into);
        var dropped = state.DroppedRun is { } run ? PlanChecksText.Dropped(run) : null;
        return state.Checking is null && restarted is null && dropped is null
            ? null
            : new PlanChecksView(state.Checking?.Gate ?? state.Restarted?.Gate ?? state.DroppedRun?.Gate ?? state.Gating, state.Checking, restarted, dropped);
    }
}

public static class PlanChecksText
{
    public static string Short(string commit) => commit.Length > 7 ? commit[..7] : commit;

    /// <summary>The checks of a run that were skipped (<see cref="BranchChecked.Skipped"/>), each with why.</summary>
    public static string Skipped(IReadOnlyList<string> checks) =>
        string.Join("; ", checks.Select(check => $"'{check}' ({CheckSkipped.Why})"));

    /// <summary>What a record of a run says of the checks it did not run again (<see cref="ChecksBegun.Kept"/>).</summary>
    public static string Kept(IReadOnlyList<string> checks) =>
        $"Kept from before the restart, not run again: {string.Join(", ", checks.Select(check => $"'{check}'"))}.";

    public static string Dropped(ChecksStopped stopped) =>
        $"{(stopped.Ended ? "Result" : "Checks")} on {Short(stopped.Commit)} {(stopped.Ended ? "dropped" : "stopped, no result")}: the branch moved ({Short(stopped.MovedTo)}).";
}
