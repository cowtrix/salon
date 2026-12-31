namespace Salon.Core;

/// <summary>How a check that was run ended, and how long it took, recorded as it ended.</summary>
/// <param name="DurationMs">From when the run took its turn to when it ended, a second run of the check included, less what it waited for its claim in the machine's queue.</param>
/// <param name="WaitedMs">How long it waited in the machine's queue; null where it did not wait, and in a log written before this was kept.</param>
/// <param name="WaitedFor">How much of <paramref name="WaitedMs"/> went by with the line held by each resource.</param>
public sealed record CheckTook(string Check, int ExitCode, long DurationMs, long? WaitedMs = null, WaitShares? WaitedFor = null);

/// <summary>Where one check of a run stands.</summary>
public enum PlanCheckState
{
    Passed,
    Failed,

    /// <summary>Not run: it passed at an earlier commit, and ignores every path changed since.</summary>
    Carried,

    /// <summary>Not run: it reads no path by which the commit differs from the repository's branch. It is no pass.</summary>
    Skipped,
    Running,

    /// <summary>Its turn has not come, as another run of the check is under way.</summary>
    Waiting,

    /// <summary>Not begun yet, or never run: an earlier check failed or the run was cut off.</summary>
    ToRun,
}

/// <summary>
/// One check of a run of a plan's checks, with what the page and <c>salon plan show</c> say of it. A check that was
/// run gives its exit code and time only where the log recorded them.
/// </summary>
public sealed record PlanCheckRow(string Name, PlanCheckState State)
{
    public int? ExitCode { get; init; }
    public long? DurationMs { get; init; }

    /// <summary><see cref="CheckTook.WaitedMs"/>.</summary>
    public long? WaitedMs { get; init; }

    /// <summary><see cref="CheckTook.WaitedFor"/>.</summary>
    public WaitShares? WaitedFor { get; init; }

    /// <summary>How an advisory check ended, whose row is passed or failed and never ends the run failed; null of any other check.</summary>
    public AdvisedOutcome? Advisory { get; init; }

    /// <summary>What <see cref="CheckOutput.Kept"/> keeps of what a failed check said.</summary>
    public string Output { get; init; } = "";

    /// <summary><see cref="BranchChecked.Report"/>.</summary>
    public FailureReport? Report { get; init; }

    /// <summary><see cref="BranchChecked.Errors"/>.</summary>
    public string? Errors { get; init; }

    /// <summary>The two runs of a check that was run again: it failed again, or passed unchanged.</summary>
    public CheckRerun? Rerun { get; init; }

    public IReadOnlyList<string> FailedTests { get; init; } = [];

    /// <summary>For a carried check: where it passed and how many paths changed since.</summary>
    public CarriedCheck? CarriedBy { get; init; }

    public bool PassedUnchanged => State == PlanCheckState.Passed && Rerun is not null;

    /// <summary>It passed in an earlier run of the commit that gave no result, and was not run again (<see cref="ChecksBegun.Kept"/>).</summary>
    public bool KeptFromBefore { get; init; }
}

public enum PlanRunEnd
{
    Passed,
    Failed,

    /// <summary>Cut off, or the branch moved: it gave no result.</summary>
    Stopped,
}

/// <summary>
/// The latest run of a plan's checks of any kind, each check in order of its running, those carried and then those
/// skipped first. Built from the run under way and, once it ends, from its end record.
/// </summary>
/// <param name="Why">What the checks are for; of a recheck, the failure it runs again.</param>
public sealed record PlanChecksRun(string Commit, BranchFailure Why, IReadOnlyList<PlanCheckRow> Checks)
{
    /// <summary>The gate reached, for a landing's checks.</summary>
    public string? Gate { get; init; }

    /// <summary>The commit of the repository's branch taken in, for the checks after a taking in.</summary>
    public string? From { get; init; }

    /// <summary>The task whose merge is checked; empty otherwise.</summary>
    public string TaskId { get; init; } = "";

    /// <summary>The user asked for the run, to run failed checks again.</summary>
    public bool Rechecked { get; init; }

    /// <summary>When the run's last record was made: its last begin, or its end.</summary>
    public DateTimeOffset At { get; init; }

    /// <summary>Null while the run is under way.</summary>
    public PlanRunEnd? End { get; init; }

    public bool UnderWay => End is null;

    /// <summary><see cref="LandingChecked.LeftOut"/>: advisory checks neither run, carried nor skipped, which have no row.</summary>
    public IReadOnlyList<string> LeftOut { get; init; } = [];

    /// <summary>
    /// Every check with a row was carried or skipped, so none was run on the commit: those of <see cref="LeftOut"/>
    /// were not run either. False of a run with no row.
    /// </summary>
    public bool NoneRan => Checks.Count > 0 && Checks.All(row => row.State is PlanCheckState.Carried or PlanCheckState.Skipped);

    /// <summary>The run under way, as <paramref name="begun"/> says it. A recheck keeps what its commit's last run passed, carried or skipped.</summary>
    public static PlanChecksRun Under(ChecksBegun begun, IReadOnlyList<CheckPassedUnchanged> unchanged, PlanChecksRun? latest)
    {
        List<PlanCheckRow> rows = [.. Kept(begun.Rechecked ? latest : null, begun.Commit, begun.Checks)];
        rows.AddRange(Carried(begun.Carried));
        rows.AddRange(Skipped(begun.Skipped));
        rows.AddRange(Marked(begun.Checks.Select(name =>
            begun.Advised?.FirstOrDefault(ended => ended.Check == name) is { } advised ? Advised(advised)
            : begun.Passed.Contains(name) ? Passed(name, begun.Commit, begun.Took, unchanged)
            : name == begun.Running ? new PlanCheckRow(name, begun.AwaitsTurn ? PlanCheckState.Waiting : PlanCheckState.Running)
            : new PlanCheckRow(name, PlanCheckState.ToRun)), begun.Kept));
        return new PlanChecksRun(begun.Commit, begun.Why, rows)
        {
            Gate = begun.Gate,
            From = begun.From,
            TaskId = begun.TaskId,
            Rechecked = begun.Rechecked,
            At = begun.At,
            LeftOut = StillLeftOut(begun.Rechecked ? latest : null, begun.Commit, begun.Checks),
        };
    }

    public static PlanChecksRun Ended(BranchChecked x, ChecksBegun? begun, IReadOnlyList<CheckPassedUnchanged> unchanged) =>
        new(x.Commit, x.TaskId.Length > 0 ? BranchFailure.AfterTask : BranchFailure.AfterTakingIn,
            Finished(x.Commit, x.Carried, x.Passed, x.Took, x.Failed is null ? null : Failed(x.Failed, x.Took, x.Output, x.Report, x.Errors, x.Rerun, x.FailedTests), [], begun, unchanged, keptBefore: x.Kept, skipped: x.Skipped))
        {
            From = begun?.From,
            TaskId = x.TaskId,
            At = x.At,
            End = x.Failed is null ? PlanRunEnd.Passed : PlanRunEnd.Failed,
        };

    public static PlanChecksRun Ended(LandingChecked x, ChecksBegun? begun, IReadOnlyList<CheckPassedUnchanged> unchanged) =>
        new(x.Commit, BranchFailure.ForLanding,
            Finished(x.Commit, x.Carried, x.Passed, x.Took, x.Failed is null ? null : Failed(x.Failed, x.Took, x.Output, x.Report, x.Errors, x.Rerun, x.FailedTests), [], begun, unchanged, advised: x.Advised, keptBefore: x.Kept, skipped: x.Skipped))
        {
            Gate = x.Gate,
            LeftOut = x.LeftOut ?? [],
            At = x.At,
            End = x.Failed is null ? PlanRunEnd.Passed : PlanRunEnd.Failed,
        };

    /// <summary>A recheck: the checks of its commit's last run that it did not ask for stand as they were.</summary>
    public static PlanChecksRun Ended(BranchRechecked x, ChecksBegun? begun, IReadOnlyList<CheckPassedUnchanged> unchanged, PlanChecksRun? latest) =>
        new(x.Commit, x.Of,
            Finished(x.Commit, [], x.Passed, x.Took, x.Failed is null ? null : Failed(x.Failed, x.Took, x.Output, x.Report, x.Errors, x.Rerun, x.FailedTests), Kept(latest, x.Commit, x.Checks), begun, unchanged, x.Checks, x.Advised))
        {
            Gate = begun?.Gate ?? x.Gate ?? (latest?.Commit == x.Commit ? latest.Gate : null),
            From = begun?.From,
            TaskId = begun?.TaskId ?? "",
            Rechecked = true,
            LeftOut = StillLeftOut(latest, x.Commit, x.Checks),
            At = x.At,
            End = x.Failed is null ? PlanRunEnd.Passed : PlanRunEnd.Failed,
        };

    /// <summary>The run as it stands where it was cut off, or where the branch left its commit: nothing is running or waits.</summary>
    public static PlanChecksRun? Cut(PlanChecksRun? latest, string commit) =>
        latest is { End: null } run && run.Commit == commit
            ? run with
            {
                End = PlanRunEnd.Stopped,
                Checks = [.. run.Checks.Select(row => row.State is PlanCheckState.Running or PlanCheckState.Waiting ? row with { State = PlanCheckState.ToRun } : row)],
            }
            : latest;

    /// <summary>The run that ended, unless another run's under way: that one stays the latest.</summary>
    public static PlanChecksRun Latest(PlanChecksRun? latest, PlanChecksRun ended) =>
        latest is { End: null } under && under.Commit != ended.Commit ? under : ended;

    private static IEnumerable<PlanCheckRow> Kept(PlanChecksRun? latest, string commit, IReadOnlyList<string> asked) =>
        latest?.Commit == commit ? latest.Checks.Where(row => !asked.Contains(row.Name)) : [];

    private static IReadOnlyList<string> StillLeftOut(PlanChecksRun? latest, string commit, IReadOnlyList<string> asked) =>
        latest?.Commit == commit ? [.. latest.LeftOut.Where(name => !asked.Contains(name))] : [];

    private static IEnumerable<PlanCheckRow> Carried(IReadOnlyList<CarriedCheck>? carried) =>
        (carried ?? []).Select(check => new PlanCheckRow(check.Check, PlanCheckState.Carried) { CarriedBy = check });

    private static IEnumerable<PlanCheckRow> Skipped(IReadOnlyList<string>? skipped) =>
        (skipped ?? []).Select(name => new PlanCheckRow(name, PlanCheckState.Skipped));

    private static List<PlanCheckRow> Finished(
        string commit, IReadOnlyList<CarriedCheck> carried, IReadOnlyList<string> passed, IReadOnlyList<CheckTook>? took, PlanCheckRow? failed,
        IEnumerable<PlanCheckRow> kept, ChecksBegun? begun, IReadOnlyList<CheckPassedUnchanged> unchanged, IReadOnlyList<string>? asked = null,
        IReadOnlyList<AdvisedCheck>? advised = null, IReadOnlyList<string>? keptBefore = null, IReadOnlyList<string>? skipped = null)
    {
        var order = (asked ?? begun?.Checks ?? []).ToList();
        List<PlanCheckRow> ran = [.. Marked([.. passed.Select(name => Passed(name, commit, took, unchanged)), .. (advised ?? []).Select(Advised)], keptBefore)];
        if (failed is not null)
        {
            ran.Add(failed);
        }

        // An advisory check ran among the others, not after them.
        List<PlanCheckRow> rows = [.. kept, .. Carried(carried), .. Skipped(skipped), .. ran.OrderBy(row => order.IndexOf(row.Name))];

        // What a failed run left unrun is known only from the run's own record of the checks it was to make.
        rows.AddRange(order.Where(name => rows.All(row => row.Name != name)).Select(name => new PlanCheckRow(name, PlanCheckState.ToRun)));
        return rows;
    }

    private static IEnumerable<PlanCheckRow> Marked(IEnumerable<PlanCheckRow> rows, IReadOnlyList<string>? keptBefore) =>
        rows.Select(row => keptBefore?.Contains(row.Name) == true ? row with { KeptFromBefore = true } : row);

    private static PlanCheckRow Passed(string name, string commit, IReadOnlyList<CheckTook>? took, IReadOnlyList<CheckPassedUnchanged> unchanged) =>
        new(name, PlanCheckState.Passed)
        {
            ExitCode = took?.LastOrDefault(t => t.Check == name)?.ExitCode,
            DurationMs = took?.LastOrDefault(t => t.Check == name)?.DurationMs,
            WaitedMs = took?.LastOrDefault(t => t.Check == name)?.WaitedMs,
            WaitedFor = took?.LastOrDefault(t => t.Check == name)?.WaitedFor,
            Rerun = unchanged.LastOrDefault(u => u.Commit == commit && u.Rerun.Check == name)?.Rerun,
        };

    private static PlanCheckRow Advised(AdvisedCheck check) =>
        new(check.Check, check.Outcome == AdvisedOutcome.Passed ? PlanCheckState.Passed : PlanCheckState.Failed)
        {
            Advisory = check.Outcome,
            ExitCode = check.Took.ExitCode,
            DurationMs = check.Took.DurationMs,
            WaitedMs = check.Took.WaitedMs,
            WaitedFor = check.Took.WaitedFor,
            Output = check.Output,
            Report = check.Report,
            Rerun = check.Rerun,
            FailedTests = check.FailedTests ?? [],
        };

    private static PlanCheckRow Failed(string name, IReadOnlyList<CheckTook>? took, string output, FailureReport? report, string? errors, CheckRerun? rerun, IReadOnlyList<string>? tests) =>
        new(name, PlanCheckState.Failed)
        {
            ExitCode = took?.LastOrDefault(t => t.Check == name)?.ExitCode,
            DurationMs = took?.LastOrDefault(t => t.Check == name)?.DurationMs,
            WaitedMs = took?.LastOrDefault(t => t.Check == name)?.WaitedMs,
            WaitedFor = took?.LastOrDefault(t => t.Check == name)?.WaitedFor,
            Output = output,
            Report = report,
            Errors = errors,
            Rerun = rerun,
            FailedTests = tests ?? [],
        };
}
