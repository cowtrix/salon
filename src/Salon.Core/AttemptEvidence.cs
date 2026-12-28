namespace Salon.Core;

/// <summary>
/// What a task's log establishes about one attempt of a step, with check results, reviewers' verdicts, the author's
/// claims and recorded tool use kept apart. It holds no transcript, prompt, argument of a call, output of a call or a
/// check, reason of a refusal or question, so that whatever shows it cannot leak one.
/// </summary>
public sealed record AttemptEvidence
{
    /// <summary>The task's address, or its id where it has none.</summary>
    public required string Task { get; init; }
    public required string TaskId { get; init; }

    /// <summary>The log's identity, as a <see cref="RecordReference"/> names it.</summary>
    public required string Log { get; init; }

    public required string Step { get; init; }
    public required StepKind Kind { get; init; }

    /// <summary>Null for a gate and for a step that never ran.</summary>
    public required int? Attempt { get; init; }

    /// <summary>How many attempt numbers the step was started under.</summary>
    public required int Attempts { get; init; }

    /// <summary>The attempt was not asked for: it is the one last started.</summary>
    public required bool Latest { get; init; }

    public required IReadOnlyList<EvidenceStart> Starts { get; init; }

    /// <summary>The log's records of a gate, in its order; empty for any other step.</summary>
    public required IReadOnlyList<TaskEvent> Gate { get; init; }

    /// <summary>What is missing or disagrees about the task as a whole.</summary>
    public required IReadOnlyList<string> Doubts { get; init; }

    public string Cite(long record) => new RecordReference(null, null, TaskId, Log, record).Citation(Task);

    /// <summary>
    /// The evidence of the attempt asked for, or of the one last started where none is. Null where the task cannot
    /// answer, which <paramref name="refusal"/> then says.
    /// </summary>
    /// <param name="log">The identity of the log the task's events were read from.</param>
    /// <param name="config">Names the readers of checks' output; null where the configuration could not be read.</param>
    public static AttemptEvidence? Read(SavedTask task, string log, string stepId, int? attempt, SalonConfig? config, out string? refusal)
    {
        if (StepSelection.Select(task, stepId, attempt, out refusal) is not { } selected)
        {
            return null;
        }

        var record = selected.Record as AttemptRecord;
        var recorded = task.Events.OfType<TaskStarted>().First().Address;
        var named = task.Info?.Address;
        var doubts = new List<string>();
        if (task.Info is null)
        {
            doubts.Add("The task has no task.json, so what that file would say is unknown.");
        }
        else if (named is not null && recorded is not null && named != recorded)
        {
            doubts.Add($"The records disagree on the task's address: task.json says {named}, and the log says {recorded}.");
        }

        var evidence = new AttemptEvidence
        {
            Task = named ?? recorded ?? task.TaskId,
            TaskId = task.TaskId,
            Log = log,
            Step = stepId,
            Kind = selected.Step.Kind,
            Attempt = record?.Attempt,
            Attempts = task.Events.OfType<StepStarted>().Where(s => s.StepId == stepId).Select(s => s.Attempt).Distinct().Count(),
            Latest = attempt is null,
            Starts = [],
            Gate = (selected.Record as GateRecord)?.Moves ?? [],
            Doubts = doubts,
        };
        if (record is null)
        {
            return evidence;
        }

        evidence = evidence with { Starts = [.. record.Starts.Select(start => evidence.Of(task, selected.Step, record.Attempt, start, config))] };
        if (config is null && evidence.Starts.Any(s => s.Checks.Any(run => run.Checks.Any(c => c.ExitCode is not null))))
        {
            doubts.Add("The repository's configuration could not be read, so no check's report is given.");
        }

        return evidence;
    }

    private EvidenceStart Of(SavedTask task, Step step, int attempt, StartRecord start, SalonConfig? config)
    {
        var end = EvidenceEnd.Of(start);
        var doubts = new List<string>();
        if (start.Events.OfType<StepFinished>().Select(f => f.Succeeded).Distinct().Count() > 1)
        {
            doubts.Add($"The log records start {Cite(start.Seq)} as finished both passed and failed.");
        }

        List<EvidenceRun> runs = [];
        List<EvidenceReview> reviews = [];
        if (step.Kind == StepKind.Check)
        {
            runs.Add(Run(step, attempt, start, CommitMatch.Own, config, doubts));
        }
        else if (step.Kind == StepKind.Verify)
        {
            reviews.Add(Review(step, attempt, start, CommitMatch.Own));
        }
        else if (end is not null)
        {
            var authors = task.Workflow.Steps.Where(s => s.Kind == StepKind.Author).Select(s => s.Id).ToHashSet();
            var after = task.Events.OfType<StepStarted>()
                .Where(s => s.Seq > end.Seq)
                .TakeWhile(s => !authors.Contains(s.StepId));
            foreach (var started in after)
            {
                if (task.Workflow.FindStep(started.StepId) is not { Kind: StepKind.Check or StepKind.Verify } other
                    || StepSelection.Select(task, other.Id, started.Attempt, out _)?.Record is not AttemptRecord found
                    || found.Starts.FirstOrDefault(s => s.Seq == started.Seq) is not { } theirs)
                {
                    continue;
                }

                var match = end.Commit is null ? CommitMatch.Unknown : end.Commit == theirs.BaseCommit ? CommitMatch.Same : CommitMatch.Differs;
                if (other.Kind == StepKind.Check)
                {
                    runs.Add(Run(other, started.Attempt, theirs, match, config, doubts));
                }
                else
                {
                    reviews.Add(Review(other, started.Attempt, theirs, match));
                }
            }
        }

        var closing = Words(start);
        var claims = step.Kind == StepKind.Author
            ? new EvidenceClaims(
                closing is null ? null : end!.Seq,
                closing,
                start.Events.OfType<ChangeDescribed>().LastOrDefault(),
                start.Events.OfType<ReportSent>().LastOrDefault())
            : null;
        if (claims?.Report is { Verdict: ReportVerdict.Done } report && end is { Succeeded: false, Asking: false })
        {
            doubts.Add($"The records disagree: the author's report ({Cite(report.Seq)}) says done, and salon records the start as failed ({Cite(end.Seq)}).");
        }

        return new EvidenceStart(
            start.Seq,
            start.BaseCommit,
            end,
            start.Events.OfType<ProviderLimitReached>().Any(),
            runs,
            reviews,
            claims,
            ToolUse(start),
            doubts)
        {
            Held = start.Events.OfType<StepHeld>().Any(),
        };
    }

    /// <summary>The closing words kept for a start, where they are the agent's own.</summary>
    private static string? Words(StartRecord start) =>
        EvidenceEnd.Of(start) is { NoAnswer: false, Violated: false } && !string.IsNullOrWhiteSpace(start.Finished!.Result) ? start.Finished.Result : null;

    private EvidenceRun Run(Step step, int attempt, StartRecord start, CommitMatch match, SalonConfig? config, List<string> doubts)
    {
        var end = EvidenceEnd.Of(start);
        List<EvidenceCheck> checks = [];
        foreach (var e in start.Events)
        {
            if (e is CheckSkipped skipped)
            {
                checks.Add(new EvidenceCheck(skipped.Seq, skipped.Name, null, null, null));
            }
            else if (e is CheckResult result)
            {
                var report = ReportText.Of(config, result.Name, result.Output);
                // The names of the tests run again and a fault's reason come from the output, so neither is carried.
                var rerun = result.Rerun is { } twice ? new EvidenceRerun(twice.Fault is not null, twice.FaultAgain is not null, twice.Tests.Count) : null;
                checks.Add(new EvidenceCheck(result.Seq, result.Name, result.ExitCode, rerun, report is null ? null : ReportText.Tally(report)) { Kept = result.Kept });
                if (report is { End: ReportEnd.Passed } && result.ExitCode != 0 || report is { End: ReportEnd.Failed } && result.ExitCode == 0)
                {
                    doubts.Add($"The records of check `{result.Name}` ({Cite(result.Seq)}) disagree: exit code {result.ExitCode}, and its report reads as {(report.End == ReportEnd.Passed ? "passed" : "failed")}.");
                }
            }
        }

        string[] missing = [.. step.Checks.Where(name => checks.All(c => c.Name != name))];
        if (end is { Succeeded: true } && checks.FirstOrDefault(c => c.ExitCode is not (null or 0)) is { } failed)
        {
            doubts.Add($"The records disagree: check step `{step.Id}` is recorded as passed ({Cite(end.Seq)}), and check `{failed.Name}` as exit code {failed.ExitCode} ({Cite(failed.Seq)}).");
        }

        if (end is { Succeeded: false, Faulted: false } && missing.Length == 0 && checks.Count > 0 && checks.All(c => c.ExitCode is null or 0))
        {
            doubts.Add($"The records disagree: check step `{step.Id}` is recorded as failed ({Cite(end.Seq)}), and each of its checks as passed or skipped.");
        }

        return new EvidenceRun(step.Id, attempt, start.Seq, start.BaseCommit, match, end, checks, missing);
    }

    private static EvidenceReview Review(Step step, int attempt, StartRecord start, CommitMatch match)
    {
        var end = EvidenceEnd.Of(start);
        // A step that failed for want of an answer, or for what salon found, was not judged by its reviewer.
        bool? passed = end is null or { NoAnswer: true } or { Blocked: true } or { Violated: true } or { Asking: true } or { StoppedAtTime: true, Succeeded: false }
            ? null
            : end.Succeeded;
        var findings = start.Events.OfType<ReportSent>().LastOrDefault()?.Findings;
        var words = findings is { Count: > 0 } ? null : Words(start);
        return new EvidenceReview(step.Id, attempt, start.Seq, start.BaseCommit, match, passed, end?.Seq, findings, words == "pass" ? null : words);
    }

    private static IReadOnlyList<EvidenceToolUse> ToolUse(StartRecord start)
    {
        var calls = start.Calls.Select(call => (call.Started.Tool, Ended: call.Outcome switch
        {
            null => "with no end recorded",
            { End: ToolCallFinished.Completed, ExitCode: 0 } => "completed with exit code 0",
            { End: ToolCallFinished.Completed } => "completed with another exit code",
            { End: ToolCallFinished.TimedOut } => "timed out",
            { End: ToolCallFinished.Stopped } => "stopped",
            { End: ToolCallFinished.Waiting } => "still waiting for the machine",
            _ => "not carried out",
        }))
            .Concat(start.Events.OfType<ToolCallRefused>().Select(r => (r.Tool, Ended: "refused")));
        return
        [
            .. calls.GroupBy(c => c.Tool, StringComparer.Ordinal)
                .Select(tool => new EvidenceToolUse(tool.Key, [.. tool.GroupBy(c => c.Ended).Select(g => (g.Key, g.Count()))])),
        ];
    }
}

/// <summary>One start of the attempt, named by its <see cref="StepStarted"/> record.</summary>
/// <param name="End">Null where the log records no end.</param>
/// <param name="Checks">For an author's start, the check steps run after it; for a check step's, its own.</param>
/// <param name="Reviews">As <paramref name="Checks"/>, of review steps.</param>
/// <param name="Claims">Null for a step that is not an author's.</param>
public sealed record EvidenceStart(
    long Seq,
    string BaseCommit,
    EvidenceEnd? End,
    bool ProviderLimit,
    IReadOnlyList<EvidenceRun> Checks,
    IReadOnlyList<EvidenceReview> Reviews,
    EvidenceClaims? Claims,
    IReadOnlyList<EvidenceToolUse> Tools,
    IReadOnlyList<string> Doubts)
{
    /// <summary>A pause stopped this start: the attempt was neither passed nor failed.</summary>
    public bool Held { get; init; }
}

/// <summary>
/// How a start ended. The finish's result is not part of it: a check step's repeats what its checks printed, so an
/// agent's words are carried by the claims and reviews alone.
/// </summary>
/// <param name="Violated">Salon failed the start for what it wrote.</param>
public sealed record EvidenceEnd(
    long Seq,
    bool Succeeded,
    string? Commit,
    bool Asking,
    bool Blocked,
    bool NoAnswer,
    bool StoppedAtTime,
    bool Faulted,
    bool BaseFailed,
    bool Violated)
{
    internal static EvidenceEnd? Of(StartRecord start) =>
        start.Finished is { } f
            ? new(f.Seq, f.Succeeded, f.Commit, f.Asking, f.Blocked, f.NoAnswer, f.StoppedAtTime || f.TimedOut, f.Faulted, f.BaseFailed,
                start.Events.OfType<ScopeViolation>().Any())
            : null;
}

/// <summary>How the commit a check or review began from stands to the attempt's.</summary>
public enum CommitMatch
{
    /// <summary>The run is the attempt asked for, so there is nothing to compare.</summary>
    Own,
    Same,
    Differs,

    /// <summary>The attempt recorded no commit.</summary>
    Unknown,
}

/// <param name="NotRecorded">The step's checks of which the log holds neither a result nor a skip.</param>
public sealed record EvidenceRun(
    string Step,
    int Attempt,
    long Seq,
    string BaseCommit,
    CommitMatch Commit,
    EvidenceEnd? End,
    IReadOnlyList<EvidenceCheck> Checks,
    IReadOnlyList<string> NotRecorded);

/// <param name="ExitCode">Null for a check that was skipped.</param>
/// <param name="Rerun">Null where the check was run once. A check is run again only after its first run failed.</param>
/// <param name="Report">The report's counts in a line; it repeats no text of the output.</param>
public sealed record EvidenceCheck(long Seq, string Name, int? ExitCode, EvidenceRerun? Rerun, string? Report)
{
    /// <summary>The result is of a run before a pause, told of by an earlier start too: this start ran nothing for it.</summary>
    public bool Kept { get; init; }

    /// <summary>A failure of tests run again alone keeps the first run's output; any other rerun keeps the second's.</summary>
    public bool ReportOfFirstRun => Rerun is { Tests: > 0 } && ExitCode != 0;
}

/// <param name="Tests">How many tests were run again alone; 0 where the whole check was.</param>
public sealed record EvidenceRerun(bool FirstFault, bool SecondFault, int Tests);

/// <param name="Passed">Null where the log holds no verdict.</param>
/// <param name="Words">The reviewer's closing words, where it reported no findings.</param>
public sealed record EvidenceReview(
    string Step,
    int Attempt,
    long Seq,
    string BaseCommit,
    CommitMatch Commit,
    bool? Passed,
    long? Finished,
    IReadOnlyList<Finding>? Findings,
    string? Words);

public sealed record EvidenceClaims(long? ClosingRecord, string? Closing, ChangeDescribed? Description, ReportSent? Report);

/// <param name="Ended">How the calls ended, each way with its count.</param>
public sealed record EvidenceToolUse(string Tool, IReadOnlyList<(string How, int Count)> Ended);
