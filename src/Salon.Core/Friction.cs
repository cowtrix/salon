using System.Globalization;

namespace Salon.Core;

/// <summary>What got in a task's way, of one sort.</summary>
public enum FrictionKind
{
    Refused,
    BrokeOff,
    Repeated,
    WentRound,
    NothingNew,
    PassedUnchanged,
    Waited,
    Stopped,
    ReviewFinding,

    /// <summary>A step's session was compressed <see cref="Friction.CompressedTimes"/> times or more in one attempt.</summary>
    Compressed,

    /// <summary>What a step's agent said got in its way. Salon counted nothing here.</summary>
    Said,
}

/// <summary>One thing that got in a task's way, as its log shows it.</summary>
public sealed record FrictionItem
{
    public required FrictionKind Kind { get; init; }
    public required string TaskId { get; init; }

    /// <summary>Null where the item is of the task as a whole: a budget stop, the waits summed, or the steps that went round.</summary>
    public string? StepId { get; init; }

    /// <summary>Null with no step, and where the step had started no attempt.</summary>
    public int? Attempt { get; init; }

    public required DateTimeOffset At { get; init; }

    /// <summary>What happened, in salon's words. It holds names from the log, in backticks, and none of its free text.</summary>
    public required string What { get; init; }

    /// <summary>Free text from the log, whole and as written, to be shown only as a quotation. Null where there is none.</summary>
    public string? Quote { get; init; }

    /// <summary>Where the item is about attempts, the unweighted tokens they used, by model. Null for any other item.</summary>
    public IReadOnlyDictionary<string, long>? TokensByModel { get; init; }

    /// <summary>The tool, salon's or the harness's, of a call refused, broken off or repeated.</summary>
    public string? Tool { get; init; }

    /// <summary>How many times: calls refused or repeated, compressions of an attempt's session, or the most attempts that a step which went round reached by being run again.</summary>
    public int? Count { get; init; }

    /// <summary>The check that passed unchanged, or that was stopped at its time.</summary>
    public string? Check { get; init; }

    /// <summary>For a check that passed unchanged, what its failed run printed, which the check's reader can name the failed tests from.</summary>
    public string? Output { get; init; }

    /// <summary>How long was waited. Null for any other item, and for a stop nobody has acted on in the log given.</summary>
    public TimeSpan? Waited { get; init; }
}

/// <summary>Works out from a task's log what got in its way. A pure function of the log and the workflow: it reads no clock.</summary>
public static class Friction
{
    /// <summary>How many times the same call is made before it is repeated.</summary>
    public const int Repeats = 3;

    /// <summary>The attempt by which a step that is run again has gone round.</summary>
    public const int RoundsAttempt = 4;

    /// <summary>How many times one attempt's session is compressed before it is listed. A resumed attempt keeps its number, so its compressions before and after the resume count together.</summary>
    public const int CompressedTimes = 2;

    /// <summary>The least a task's waits to start and for resources come to before they are listed.</summary>
    public static readonly TimeSpan LongWait = TimeSpan.FromMinutes(5);

    /// <summary>
    /// What the name of one of salon's tools holds where a harness lists it among its own calls. Salon records those
    /// calls itself, so they are counted from its records alone.
    /// </summary>
    private const string SalonsOwn = "__salon__";

    private const string ToolCall = "toolCall";

    public static string Name(FrictionKind kind) => kind switch
    {
        FrictionKind.Refused => "refused",
        FrictionKind.BrokeOff => "broke off",
        FrictionKind.Repeated => "repeated",
        FrictionKind.WentRound => "went round",
        FrictionKind.NothingNew => "nothing new",
        FrictionKind.PassedUnchanged => "passed unchanged",
        FrictionKind.Waited => "waited",
        FrictionKind.Stopped => "stopped",
        FrictionKind.ReviewFinding => "review finding",
        FrictionKind.Compressed => "compressed",
        FrictionKind.Said => "said",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null),
    };

    /// <summary>What a summary puts above the reports of <see cref="SaidEntry"/>, apart from what salon counted.</summary>
    public const string SaidOpening = "Said by agents, in their own words:";

    /// <summary>
    /// The lines of a Markdown list entry for what an agent said: where it is from, then its text whole, each line of
    /// it quoted so that none can pass for one of salon's.
    /// </summary>
    /// <param name="task">The task's name, where the list holds the reports of more than one.</param>
    public static IEnumerable<string> SaidEntry(FrictionItem item, string? task = null) =>
        Quoted(item.Quote!).Prepend($"- {(task is null ? "" : $"{task} ")}{item.StepId} attempt {item.Attempt}:");

    /// <summary>Text salon did not write, each line behind a margin, so that no line of it can pass for salon's own.</summary>
    public static IEnumerable<string> Quoted(string text) =>
        text.ReplaceLineEndings("\n").Split('\n').Select(line => line.Length == 0 ? "  >" : $"  > {line}");

    /// <summary>The failed tests of a check that passed unchanged, where the configuration names a reader that can tell them; none for any other item.</summary>
    public static IReadOnlyList<string> FailedTests(FrictionItem item, SalonConfig? config) =>
        item.Check is { } check && ReportText.Of(config, check, item.Output) is { } report
            ? [.. report.FailedTests.Select(test => test.Name.ReplaceLineEndings(" ").Trim())]
            : [];

    /// <summary>The items of a log, in the order of the events that made each one so.</summary>
    public static IReadOnlyList<FrictionItem> Of(IReadOnlyList<TaskEvent> log, Workflow workflow)
    {
        var reading = new Reading(log, workflow);
        return Refused(reading)
            .Concat(BrokeOff(reading))
            .Concat(RepeatedByHarness(reading))
            .Concat(RepeatedOfSalon(reading))
            .Concat(WentRound(reading))
            .Concat(NothingNew(reading))
            .Concat(PassedUnchanged(reading))
            .Concat(WaitedInAll(reading))
            .Concat(Stops(reading))
            .Concat(StoppedAtTime(reading))
            .Concat(OutsideScope(reading))
            .Concat(ReviewFindings(reading))
            .Concat(Compressed(reading))
            .Concat(Reports(reading))
            .OrderBy(found => found.Seq)
            .Select(found => found.Item)
            .ToList();
    }

    private readonly record struct Found(long Seq, FrictionItem Item);

    private sealed class Reading(IReadOnlyList<TaskEvent> log, Workflow workflow)
    {
        public IReadOnlyList<TaskEvent> Log { get; } = log;
        public Workflow Workflow { get; } = workflow;
        private string TaskId { get; } = log.OfType<TaskStarted>().FirstOrDefault()?.TaskId ?? "";

        private readonly Dictionary<long, ToolCallStarted> _calls = log.OfType<ToolCallStarted>().GroupBy(c => c.Seq).ToDictionary(g => g.Key, g => g.First());

        public ToolCallStarted? Call(long seq) => _calls.GetValueOrDefault(seq);

        public Found Item(FrictionKind kind, TaskEvent at, string? step, int? attempt, string what, Func<FrictionItem, FrictionItem>? with = null)
        {
            var item = new FrictionItem { Kind = kind, TaskId = TaskId, StepId = step, Attempt = attempt, At = at.At, What = what };
            return new Found(at.Seq, with is null ? item : with(item));
        }

        public IReadOnlyDictionary<string, long> Tokens(string step, Func<int, bool> attempts)
        {
            var models = Log.OfType<StepStarted>().Where(s => s.StepId == step)
                .GroupBy(s => s.Attempt)
                .ToDictionary(g => g.Key, g => g.Last().Model ?? "");
            return Log.OfType<UsageReported>()
                .Where(u => u.StepId == step && attempts(u.Attempt))
                .GroupBy(u => models.GetValueOrDefault(u.Attempt, ""))
                .ToDictionary(g => g.Key, g => g.Sum(u => Spending.Uncached(u.InputTokens, u.CachedInputTokens) + u.OutputTokens), StringComparer.Ordinal);
        }
    }

    private static IEnumerable<Found> Refused(Reading reading) =>
        reading.Log.OfType<ToolCallRefused>()
            .GroupBy(c => (c.StepId, c.Attempt, c.Tool))
            .Select(g => reading.Item(FrictionKind.Refused, g.First(), g.Key.StepId, g.Key.Attempt, $"`{g.Key.Tool}` refused {Times(g.Count())}",
                item => item with { Tool = g.Key.Tool, Count = g.Count(), Quote = g.First().Reason }));

    private static bool BrokenOff(ToolCallFinished call) => call.End is ToolCallFinished.TimedOut or ToolCallFinished.Failed;

    private static IEnumerable<Found> BrokeOff(Reading reading)
    {
        foreach (var finished in reading.Log.OfType<ToolCallFinished>().Where(BrokenOff))
        {
            var tool = reading.Call(finished.Call)?.Tool ?? "";
            var failed = finished.End == ToolCallFinished.Failed;
            yield return reading.Item(FrictionKind.BrokeOff, finished, finished.StepId, finished.Attempt,
                $"`{tool}` {(failed ? "could not be carried out" : "was stopped at a call's time")}",
                // The output of a call stopped at its time is its log, which says nothing of why.
                item => item with { Tool = tool, Quote = failed && finished.Output.Length > 0 ? finished.Output : null });
        }
    }

    private static IEnumerable<Found> RepeatedByHarness(Reading reading)
    {
        // Per attempt, the calls made since a file last changed, each with the events that made it.
        var runs = new Dictionary<(string Step, int Attempt), Dictionary<string, List<AgentOutput>>>();
        var found = new List<Found>();
        foreach (var e in reading.Log)
        {
            switch (e)
            {
                case AgentOutput { Kind: ToolCall } call when !ToolOf(call.Text).Contains(SalonsOwn, StringComparison.Ordinal):
                    if (!runs.TryGetValue((call.StepId, call.Attempt), out var calls))
                    {
                        runs[(call.StepId, call.Attempt)] = calls = new(StringComparer.Ordinal);
                    }

                    if (!calls.TryGetValue(call.Text, out var made))
                    {
                        calls[call.Text] = made = [];
                    }

                    made.Add(call);
                    break;
                case FileChanged file:
                    End((file.StepId, file.Attempt));
                    break;
                case ToolCallFinished { ChangedPaths.Count: > 0 } changed:
                    End((changed.StepId, changed.Attempt));
                    break;
                // A resumed attempt starts again from where it began.
                case StepStarted started:
                    End((started.StepId, started.Attempt));
                    break;
            }
        }

        foreach (var attempt in runs.Keys.ToList())
        {
            End(attempt);
        }

        return found;

        void End((string Step, int Attempt) attempt)
        {
            if (!runs.Remove(attempt, out var calls))
            {
                return;
            }

            foreach (var made in calls.Values.Where(made => made.Count >= Repeats))
            {
                var third = made[Repeats - 1];
                var tool = ToolOf(third.Text);
                found.Add(reading.Item(FrictionKind.Repeated, third, attempt.Step, attempt.Attempt, $"`{tool}` called {Times(made.Count)} alike with no file changed between",
                    item => item with { Tool = tool, Count = made.Count, Quote = third.Text }));
            }
        }
    }

    /// <summary>The name in the text of a harness's call, which is the name, a space and the input.</summary>
    private static string ToolOf(string call) => call.IndexOf(' ') is >= 0 and var space ? call[..space] : call;

    private static IEnumerable<Found> RepeatedOfSalon(Reading reading)
    {
        var failures = reading.Log.Select(e => e switch
        {
            ToolCallRefused r => (Event: e, r.StepId, r.Attempt, r.Tool, r.Select),
            ToolCallFinished f when BrokenOff(f) && reading.Call(f.Call) is { } c => (Event: e, f.StepId, f.Attempt, c.Tool, c.Select),
            _ => default,
        }).Where(f => f.Event is not null);

        return failures
            .GroupBy(f => (f.StepId, f.Attempt, f.Tool, Select: string.Join('\n', f.Select)))
            .Where(g => g.Count() >= Repeats)
            .Select(g =>
            {
                var selection = string.Join(' ', g.First().Select);
                return reading.Item(FrictionKind.Repeated, g.ElementAt(Repeats - 1).Event, g.Key.StepId, g.Key.Attempt,
                    $"`{g.Key.Tool}` refused or broken off {Times(g.Count())} for the same selection",
                    item => item with { Tool = g.Key.Tool, Count = g.Count(), Quote = selection.Length > 0 ? selection : null });
            });
    }

    /// <summary>
    /// Counts for each step its first attempt and each later one that was the first it started after a loop, a gate's
    /// send-back or a retry. An attempt run for answers, for a conflict alone or again after its time is not counted.
    /// </summary>
    private static IEnumerable<Found> WentRound(Reading reading)
    {
        var sentBack = 0;
        var steps = new Dictionary<string, (int Last, int SentBack, List<StepStarted> Counted)>(StringComparer.Ordinal);
        foreach (var e in reading.Log)
        {
            if (e is LoopIteration or GateSentBack or Retried { FinishOnly: false, BeforeRun: false })
            {
                sentBack++;
            }
            else if (e is StepStarted started)
            {
                if (!steps.TryGetValue(started.StepId, out var step))
                {
                    steps[started.StepId] = (started.Attempt, sentBack, [started]);
                }
                else if (started.Attempt > step.Last)
                {
                    if (sentBack > step.SentBack)
                    {
                        step.Counted.Add(started);
                    }

                    steps[started.StepId] = (started.Attempt, sentBack, step.Counted);
                }
            }
        }

        // One loop makes several steps go round together, so they are one item of the task.
        var rounds = steps
            .Where(step => step.Value.Counted.Count >= RoundsAttempt)
            .Select(step => (Id: step.Key, step.Value.Counted.Count, Reached: step.Value.Counted[RoundsAttempt - 1]))
            .OrderBy(round => round.Reached.Seq)
            .ToList();
        if (rounds.Count == 0)
        {
            yield break;
        }

        var tokens = rounds
            .SelectMany(round => reading.Tokens(round.Id, attempt => attempt >= round.Reached.Attempt))
            .GroupBy(used => used.Key, used => used.Value)
            .ToDictionary(model => model.Key, model => model.Sum(), StringComparer.Ordinal);
        yield return reading.Item(FrictionKind.WentRound, rounds[0].Reached, null, null,
            $"attempts reached by loops, send-backs and retries: {string.Join(", ", rounds.Select(round => $"`{round.Id}` {round.Count}"))}",
            item => item with { Count = rounds.Max(round => round.Count), TokensByModel = tokens });
    }

    private static IEnumerable<Found> NothingNew(Reading reading) =>
        reading.Log.OfType<StepFinished>()
            // A failed attempt that committed nothing was kept from changing anything, and says nothing of what it would.
            .Where(f => f is { Succeeded: true, Commit: null, Attempt: > 1 } && reading.Workflow.FindStep(f.StepId) is { Kind: StepKind.Author })
            // What it wrote before a pause stopped it was committed then, under the same number.
            .Where(f => !reading.Log.OfType<StepHeld>().Any(h => h.Commit is not null && h.StepId == f.StepId && h.Attempt == f.Attempt))
            .Select(f => reading.Item(FrictionKind.NothingNew, f, f.StepId, f.Attempt, "changed no file",
                item => item with { TokensByModel = reading.Tokens(f.StepId, attempt => attempt == f.Attempt) }));

    private static IEnumerable<Found> PassedUnchanged(Reading reading)
    {
        // Per check, its last result where that failed and the task's work has stood since.
        var failed = new Dictionary<string, CheckResult>(StringComparer.Ordinal);
        foreach (var e in reading.Log)
        {
            switch (e)
            {
                case StepFinished { Commit: not null } or StepHeld { Commit: not null } or BroughtUpToDate or ConflictBegun:
                    failed.Clear();
                    break;
                case CheckResult { Kept: true }:
                    break;
                case CheckResult { ExitCode: not 0 } check:
                    failed[check.Name] = check;
                    break;
                case CheckResult check when failed.Remove(check.Name, out var before):
                    yield return reading.Item(FrictionKind.PassedUnchanged, check, before.StepId, before.Attempt,
                        $"`{check.Name}` failed, and passed in {check.StepId} attempt {check.Attempt} with the work unchanged",
                        item => item with { Check = check.Name, Output = before.Output });
                    break;
            }
        }
    }

    private static IEnumerable<Found> WaitedInAll(Reading reading)
    {
        var total = TimeSpan.Zero;
        TaskEvent? reached = null;
        foreach (var e in reading.Log)
        {
            var waited = e switch
            {
                StartAdmitted s => s.WaitedMs,
                ResourceGranted r => r.WaitedMs,
                _ => 0,
            };
            total += TimeSpan.FromMilliseconds(waited);
            if (reached is null && total >= LongWait)
            {
                reached = e;
            }
        }

        if (reached is not null)
        {
            yield return reading.Item(FrictionKind.Waited, reached, null, null, $"{Spoken(total)} in all to start or for the machine's resources",
                item => item with { Waited = total });
        }
    }

    /// <summary>Each escalation and budget stop, once as a stop and once with how long it stood.</summary>
    private static IEnumerable<Found> Stops(Reading reading)
    {
        var attempts = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < reading.Log.Count; i++)
        {
            var e = reading.Log[i];
            if (e is StepStarted started)
            {
                attempts[started.StepId] = started.Attempt;
                continue;
            }

            if (e is not (Escalated or BudgetExceeded))
            {
                continue;
            }

            var step = (e as Escalated)?.StepId;
            int? attempt = step is not null && attempts.TryGetValue(step, out var last) ? last : null;
            var (name, what, quote) = e switch
            {
                Escalated x => ("escalation", "escalated", x.Reason),
                BudgetExceeded { Specialist: { } specialist } => ("budget stop", $"stopped at the cap of Specialist {specialist} for the period", null),
                BudgetExceeded { Until: not null } => ("budget stop", "stopped at the repository's limit for the period", null),
                BudgetExceeded { Plan: { } plan } => ("budget stop", $"stopped at the budget of plan {plan}", null),
                BudgetExceeded { Step: true } => ("budget stop", "stopped at twice its step's estimate", null),
                _ => ("budget stop", "stopped at the task's budget", (string?)null),
            };
            yield return reading.Item(FrictionKind.Stopped, e, step, attempt, what, item => item with { Quote = quote });

            var acted = reading.Log.Skip(i + 1).FirstOrDefault(later => later is Retried or WaitSet or BudgetRaised or GivenUp);
            TimeSpan? stood = acted is null ? null : acted.At - e.At;
            yield return reading.Item(FrictionKind.Waited, e, step, attempt,
                stood is { } time ? $"the {name} stood {Spoken(time)} until it was acted on" : $"the {name} has not been acted on",
                item => item with { Waited = stood });
        }
    }

    private static IEnumerable<Found> StoppedAtTime(Reading reading)
    {
        foreach (var e in reading.Log)
        {
            if (e is StepFinished finished && (finished.TimedOut || finished.StoppedAtTime))
            {
                yield return reading.Item(FrictionKind.Stopped, e, finished.StepId, finished.Attempt, "stopped at the step's time");
            }
            else if (e is CheckResult { Kept: false } check && CheckStop.Stopped(check))
            {
                yield return reading.Item(FrictionKind.Stopped, e, check.StepId, check.Attempt, $"`{check.Name}` stopped at a check's time",
                    item => item with { Check = check.Name });
            }
        }
    }

    private static IEnumerable<Found> OutsideScope(Reading reading) =>
        reading.Log.OfType<ScopeViolation>()
            .Select(v => reading.Item(FrictionKind.Stopped, v, v.StepId, v.Attempt,
                $"wrote outside the write scope: {string.Join(", ", v.Paths.Select(p => $"`{p}`"))}"))
            .Concat(FilesPutBack.ByAttempt(reading.Log.OfType<FilesPutBack>())
                .Select(v => reading.Item(FrictionKind.Stopped, v, v.StepId, v.Attempt, PutBack(v))));

    /// <summary>One item for a put-back, which says of each path why: written outside the write scope, or left by a command.</summary>
    private static string PutBack(FilesPutBack put)
    {
        static string Listed(IEnumerable<string> paths) => string.Join(", ", paths.Select(p => $"`{p}`"));

        var beyond = put.Paths.Except(put.ByCommand).ToList();
        var outside = beyond.Count == 0 ? null : $"wrote outside the write scope, and salon put back: {Listed(beyond)}";
        var left = put.ByCommand.Count == 0 ? null : $"a command left files, and salon put them back: {Listed(put.ByCommand)}";
        return string.Join("; ", new[] { outside, left }.OfType<string>());
    }

    private static IEnumerable<Found> ReviewFindings(Reading reading) =>
        reading.Log.OfType<StepFinished>()
            // A review that passed with nothing to say ends with no more than its verdict.
            .Where(f => f.Succeeded && f.Result.Trim() is not ("" or "pass") && reading.Workflow.FindStep(f.StepId) is { Kind: StepKind.Verify })
            .Select(f => reading.Item(FrictionKind.ReviewFinding, f, f.StepId, f.Attempt, "passed with findings",
                item => item with { Quote = f.Result }));

    /// <summary>The sizes in tokens before each compression, in order, with "unknown" where the record gives none.</summary>
    public static string CompressionSizes(IEnumerable<SessionCompressed> compressions) =>
        string.Join(", ", compressions.Select(c => c.TokensBefore > 0 ? c.TokensBefore.ToString(CultureInfo.InvariantCulture) : "unknown"));

    private static IEnumerable<Found> Compressed(Reading reading) =>
        reading.Log.OfType<SessionCompressed>()
            .GroupBy(c => (c.StepId, c.Attempt))
            .Where(g => g.Count() >= CompressedTimes)
            .Select(g => reading.Item(FrictionKind.Compressed, g.ElementAt(CompressedTimes - 1), g.Key.StepId, g.Key.Attempt,
                $"session compressed {Times(g.Count())}; tokens before each: {CompressionSizes(g)}",
                item => item with { Count = g.Count() }));

    private static IEnumerable<Found> Reports(Reading reading) =>
        reading.Log.OfType<FrictionReported>()
            .Select(r => reading.Item(FrictionKind.Said, r, r.StepId, r.Attempt, "its agent reported",
                item => item with { Quote = r.Text }));

    private static string Times(int count) => count == 1 ? "once" : $"{count.ToString(CultureInfo.InvariantCulture)} times";

    private static string Spoken(TimeSpan span) =>
        span.TotalMinutes < 1 ? "under a minute"
        : span.TotalHours < 1 ? string.Create(CultureInfo.InvariantCulture, $"{(int)span.TotalMinutes} min")
        : string.Create(CultureInfo.InvariantCulture, $"{(int)span.TotalHours} h {span.Minutes} min");
}

/// <summary>
/// The line that ends the output of a check or a call stopped at its time. It is all a <see cref="CheckResult"/> says
/// of it.
/// </summary>
public static class CheckStop
{
    private const string Opening = "[The check was stopped after ";
    private const string Closing = " minutes.]";

    public static string Note(TimeSpan timeout) => string.Create(CultureInfo.InvariantCulture, $"{Opening}{timeout.TotalMinutes:0.##}{Closing}");

    public static string CallNote(TimeSpan timeout) => string.Create(CultureInfo.InvariantCulture, $"[The call was stopped after {timeout.TotalMinutes:0.##}{Closing}");

    public static bool Stopped(CheckResult check)
    {
        var output = check.Output.TrimEnd();
        var last = output[(output.LastIndexOf('\n') + 1)..];
        // The number may have been written with a decimal comma, so it is not read.
        return check.ExitCode == -1 && last.StartsWith(Opening, StringComparison.Ordinal) && last.EndsWith(Closing, StringComparison.Ordinal);
    }
}
