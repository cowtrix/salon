using System.Globalization;
using System.Text;
using Salon.Core;

namespace Salon.Engine;

/// <summary>Builds summary.md from the event log. The same log under the same configurations always gives the same text.</summary>
public static class SummaryWriter
{
    /// <summary>The head line that holds the unweighted tokens of each model, which can be weighed again at any later time.</summary>
    internal const string ByModelKey = "by-model";

    private const string NoModels = "none";

    /// <param name="workflow">The task's workflow, which says what each of its steps is.</param>
    /// <param name="weights">The main checkout's configuration as it is now, whose weights the tokens are counted with. Null where it cannot be read, which leaves them unsaid.</param>
    /// <param name="config">Names the reader of each check's output, so that a failed check says what failed. Null leaves each check as its exit code alone.</param>
    public static string Write(IReadOnlyList<TaskEvent> log, Workflow workflow, SalonConfig? weights, SalonConfig? config = null)
    {
        var events = Process(log);
        var state = TaskState.Fold(events);
        var sb = new StringBuilder();

        sb.Append("---\n");
        sb.Append($"task: {state.TaskId}\n");
        if (state.Address is { } address)
        {
            sb.Append($"address: {address}\n");
        }

        sb.Append($"workflow: {state.WorkflowId}\n");
        if (state.PlanSteps.Count > 0)
        {
            sb.Append($"steps: {string.Join(", ", state.PlanSteps)}\n");
        }

        sb.Append($"stopped: {(state.Outcome == TaskOutcome.Approved ? "reviewed" : Stopped(state.Outcome))}\n");
        sb.Append($"started: {Stamp(events.FirstOrDefault()?.At)}\n");
        sb.Append($"ended: {Stamp(events.LastOrDefault()?.At)}\n");
        sb.Append($"branch: {state.TaskBranch}\n");
        sb.Append($"base: {state.BaseCommit}\n");
        sb.Append($"tokens: {Weighted(state.TokensByModel, weights)}\n");
        sb.Append($"{ByModelKey}: {ByModelText(state.TokensByModel)}\n");
        sb.Append($"budget: {state.Budget}\n");
        sb.Append("---\n\n");
        sb.Append($"# Task {state.TaskId}\n\n");
        if (state.Description.Length > 0)
        {
            sb.Append("## Task\n\n");
            foreach (var line in state.Description.ReplaceLineEndings("\n").Trim('\n').Split('\n'))
            {
                sb.Append(line.Length == 0 ? ">\n" : $"> {line}\n");
            }

            sb.Append('\n');
        }

        sb.Append("## Steps\n\n");
        sb.Append("| Step | Attempt | Model | Result | Weighted tokens | Commit |\n|---|---|---|---|---|---|\n");
        foreach (var finished in events.OfType<StepFinished>())
        {
            var started = events.OfType<StepStarted>().LastOrDefault(s => s.StepId == finished.StepId && s.Attempt == finished.Attempt);
            var model = started?.Model;
            var usage = events.OfType<UsageReported>()
                .Where(u => u.StepId == finished.StepId && u.Attempt == finished.Attempt)
                .ToList();
            var unweighted = usage.Sum(u => Spending.Uncached(u.InputTokens, u.CachedInputTokens) + u.OutputTokens);
            var tokens = Weighted([KeyValuePair.Create(model ?? "", unweighted)], weights);
            var reported = events.OfType<ModelsReported>().LastOrDefault(r => r.StepId == finished.StepId && r.Attempt == finished.Attempt);
            var ran = ModelsReported.Unlike(model, reported?.Models ?? []) is { Count: > 0 } other ? $" (reported {Cell(string.Join(", ", other))})" : "";
            sb.Append($"| {finished.StepId} | {finished.Attempt} | {model ?? "driver"}{(started?.Effort is null ? "" : $" ({Cell(started.Effort)})")}{ran} | {(finished.Asking ? "asked" : finished.Succeeded ? "passed" : "failed")}: {Cell(finished.Result)} | {tokens} | {Short(finished.Commit)} |\n");
        }

        Section(sb, "Stopped attempts", StoppedAttempts(events), line => line);
        Section(sb, "Texts that judged", LastReviews(events, workflow),
            s => $"- {s.StepId} attempt {s.Attempt}: role `{s.RoleMark}`, templates `{s.TextsMark}`");
        Section(sb, "Rights granted", events.OfType<RightsGranted>(),
            r => $"- {r.StepId} attempt {r.Attempt}: {string.Join(", ", r.Rights.Select(Right))}");
        Section(sb, "Checks", events.Where(e => e is CheckResult { Kept: false } or CheckSkipped), e => e switch
        {
            CheckResult c => $"- {c.StepId} attempt {c.Attempt}: `{c.Name}` exited {c.ExitCode}"
                + (ReportText.Of(config, c.Name, c.Output) is { } report ? $": {ReportText.Line(report)}" : "")
                + (c.Rerun is null ? "" : $". {FailedCheckText.Twice(c)}"),
            CheckSkipped c => $"- {c.StepId} attempt {c.Attempt}: `{c.Name}` skipped: {CheckSkipped.Why}",
            _ => "",
        });
        Section(sb, "Tool calls", ToolCalls(events), line => line);
        Section(sb, "Session compressions", events.OfType<SessionCompressed>().GroupBy(c => (c.StepId, c.Attempt)),
            g => $"- {g.Key.StepId} attempt {g.Key.Attempt}: {g.Count()}");
        Section(sb, "Scope violations", events.OfType<ScopeViolation>(),
            v => $"- {v.StepId} attempt {v.Attempt}: {string.Join(", ", v.Paths.Select(p => $"`{p}`"))}");
        Section(sb, "Files put back", FilesPutBack.ByAttempt(events.OfType<FilesPutBack>()),
            v => $"- {v.StepId} attempt {v.Attempt}: {string.Join(", ", v.Paths.Select(p => $"`{p}`"))}");
        Section(sb, "Loops", events.OfType<LoopIteration>(),
            l => $"- {l.From} back to {l.BackTo}, iteration {l.Count}");
        Section(sb, "Escalations", events.OfType<Escalated>(), e => $"- {e.StepId}: {e.Reason}");
        Section(sb, "Budget", events.OfType<BudgetExceeded>(), b => b.Specialist is not null
            ? $"- stopped at the cap of Specialist {b.Specialist} for the period: {b.Used} of {b.Budget} weighted tokens"
            : b.Until is not null
            ? $"- stopped at the repository's limit for the period: {b.Used} of {b.Budget} weighted tokens"
            : b.Plan is not null ? $"- stopped at the budget of plan {b.Plan}: {b.Used} of {b.Budget} weighted tokens"
            : b.Step ? $"- stopped at twice its step's estimate: {b.Used} of {b.Budget} weighted tokens"
            : $"- stopped at {b.Used} of {b.Budget} weighted tokens");
        Section(sb, "Brought up to date", events.Where(e => e is BroughtUpToDate or UpToDateHeld), e => e switch
        {
            BroughtUpToDate { MarksTakenOut: true } x => $"- {Short(x.Head)}, made by hand, takes the marks of the merge out; its base stays {Short(x.Base)}",
            BroughtUpToDate x when x.Head == x.Base => $"- to {Short(x.Base)}{On(x.With)}, which is its base from there",
            BroughtUpToDate x => $"- {Short(x.Base)}{On(x.With)} merged into its work as {Short(x.Head)}, and its base from there",
            UpToDateHeld x => $"- not done: {OneLine(x.Reason)}",
            _ => "",
        });
        Section(sb, "Waits ended without a retry", events.OfType<WaitEnded>(), w => $"- {OneLine(w.Reason)}");
        Section(sb, "Gate decisions", events.OfType<GateDecided>(), g => $"- {g.StepId}: {(g.Approved ? "approved" : "declined")}");
        Section(sb, "What the human did", events.Where(e => e is GateSentBack or Retried or WaitSet or BudgetRaised or BudgetAdded or GivenUp), e => e switch
        {
            WaitSet x => $"- had the task wait for {x.Address} to be merged before it is retried{(x.Note.Length > 0 ? $": {OneLine(x.Note)}" : "")}",
            GateSentBack x => $"- at gate {x.StepId}, sent the work back to {x.BackTo}: {OneLine(x.Note)}",
            Retried { BeforeRun: true } x => $"- had {x.StepId} run, which was stopped before it ran{(x.Note.Length > 0 ? $": {OneLine(x.Note)}" : "")}",
            Retried { FinishOnly: true } x => $"- after {x.From} escalated, had the task's finish tried again",
            Retried x => $"- after {x.From} escalated, had {x.StepId} run again{(x.Note.Length > 0 ? $": {OneLine(x.Note)}" : "")}",
            BudgetRaised { Tokens: 0 } => "- had the task go on after it stopped at the repository's limit, a Specialist's cap or its plan's budget",
            BudgetAdded x => $"- raised the budget by {x.Tokens} weighted tokens",
            BudgetRaised x => $"- raised the budget by {x.Tokens} weighted tokens",
            GivenUp x => $"- declined the task{(x.Reason.Length > 0 ? $": {OneLine(x.Reason)}" : "")}",
            _ => "",
        });

        Section(sb, "Friction", FrictionLines(Friction.Of(events, workflow), weights, config), line => line);

        var files = events.OfType<FileChanged>().Select(f => f.Path).Distinct().Order(StringComparer.Ordinal).ToList();
        Section(sb, "Files reported changed", files, f => $"- `{f}`");

        return sb.ToString();
    }

    /// <summary>
    /// The part of the log a summary covers: up to where it was last recorded, and never the decision that ended
    /// the task. Work sent back from a gate since then, or a task declined since then, is not yet covered by
    /// any summary, so the whole log is.
    /// </summary>
    internal static IReadOnlyList<TaskEvent> Process(IReadOnlyList<TaskEvent> log)
    {
        var recorded = -1;
        for (var i = 0; i < log.Count; i++)
        {
            recorded = log[i] switch
            {
                SummaryRecorded => i,
                GateSentBack or GivenUp or ConflictBegun or MergeReopened => -1,
                _ => recorded,
            };
        }

        var events = (recorded < 0 ? log : log.Take(recorded)).ToList();
        // A task declined after it was approved is covered whole: its summary says who declined it.
        if (TaskState.Fold(events) is { Outcome: TaskOutcome.Approved or TaskOutcome.Rejected, GivenUp: false } && events.FindLastIndex(e => e is GateDecided) is >= 0 and var decided && decided > events.FindLastIndex(e => e is StepFinished))
        {
            events = events[..decided];
        }

        return events;
    }

    /// <summary>
    /// What a <see cref="ByModelKey"/> line holds, as <c>model=tokens, model=tokens</c> in the order of the models'
    /// names. Tokens of no named model have an empty name, as <c>=120</c>. Null where the text is not such a line.
    /// </summary>
    internal static IReadOnlyDictionary<string, long>? ReadByModel(string text)
    {
        var byModel = new Dictionary<string, long>(StringComparer.Ordinal);
        if (text == NoModels)
        {
            return byModel;
        }

        foreach (var entry in text.Split(',', StringSplitOptions.TrimEntries))
        {
            var at = entry.LastIndexOf('=');
            if (at < 0
                || !long.TryParse(entry[(at + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var tokens)
                || !byModel.TryAdd(entry[..at], tokens))
            {
                return null;
            }
        }

        return byModel;
    }

    /// <summary>
    /// A line for each run of an attempt that was stopped while it ran: one the log holds no end of, or one a decline
    /// ended. A later start of the same step and number is the attempt run again, from the commit it began at.
    /// </summary>
    private static IEnumerable<string> StoppedAttempts(IReadOnlyList<TaskEvent> events)
    {
        for (var i = 0; i < events.Count; i++)
        {
            if (events[i] is not StepStarted started)
            {
                continue;
            }

            var next = events.Skip(i + 1).FirstOrDefault(e =>
                e is StepStarted again && again.StepId == started.StepId && again.Attempt == started.Attempt
                || e is StepFinished end && end.StepId == started.StepId && end.Attempt == started.Attempt
                || e is StepHeld held && held.StepId == started.StepId && held.Attempt == started.Attempt);
            // One a pause held is left out: its author's work was committed, and it did not begin anew from where it began.
            if (next is null or StepStarted or StepFinished { Declined: true })
            {
                yield return $"- {started.StepId} attempt {started.Attempt}: {(next is StepStarted ? "began anew" : "no later attempt came")}";
            }
        }
    }

    /// <summary>The start of each reviewing step's last attempt, in the workflow's order, where the log holds its marks.</summary>
    private static IEnumerable<StepStarted> LastReviews(IReadOnlyList<TaskEvent> events, Workflow workflow) =>
        workflow.Steps.Where(step => step.Kind == StepKind.Verify)
            .Select(step => events.OfType<StepStarted>().LastOrDefault(s => s.StepId == step.Id))
            .OfType<StepStarted>()
            .Where(s => s is { RoleMark.Length: > 0, TextsMark.Length: > 0 });

    /// <summary>What salon counted, a line an item, then apart from it what agents said, each quoted whole.</summary>
    private static List<string> FrictionLines(IReadOnlyList<FrictionItem> items, SalonConfig? weights, SalonConfig? config)
    {
        var lines = items.Where(item => item.Kind != FrictionKind.Said).Select(item => $"- {FrictionText.Line(item, weights, config)}").ToList();
        var said = items.Where(item => item.Kind == FrictionKind.Said).ToList();
        if (said.Count > 0)
        {
            if (lines.Count > 0)
            {
                lines.Add("");
            }

            lines.Add(Friction.SaidOpening);
            lines.Add("");
            lines.AddRange(said.SelectMany(item => Friction.SaidEntry(item)));
        }

        return lines.Count > 0 ? lines : ["None the log has."];
    }

    private static string ByModelText(IReadOnlyDictionary<string, long> byModel) =>
        byModel.Count == 0
            ? NoModels
            : string.Join(", ", byModel.OrderBy(m => m.Key, StringComparer.Ordinal).Select(m => string.Create(CultureInfo.InvariantCulture, $"{m.Key}={m.Value}")));

    private static long? Weighted(IEnumerable<KeyValuePair<string, long>> byModel, SalonConfig? weights) =>
        weights is null ? null : Spending.Weighted(byModel, weights);

    private static string Right(StepRight right) =>
        right.Any ? $"`{right.Name}` (any host)"
        : right.Hosts is { Count: > 0 } hosts ? $"`{right.Name}` ({string.Join(", ", hosts)})"
        : $"`{right.Name}`";

    private static string OneLine(string text) => text.ReplaceLineEndings(" ").Trim();

    private static string Stopped(TaskOutcome outcome) => outcome switch
    {
        TaskOutcome.Escalated => "escalated",
        TaskOutcome.BudgetExceeded => "budget",
        TaskOutcome.ProviderLimit => "provider limit",
        TaskOutcome.Paused => "paused",
        TaskOutcome.Running => "running",
        _ => "gate",
    };

    private static IEnumerable<string> ToolCalls(IReadOnlyList<TaskEvent> events)
    {
        var started = events.OfType<ToolCallStarted>().Select(c => (c.StepId, c.Attempt, c.Tool, Refused: false));
        var refused = events.OfType<ToolCallRefused>().Select(c => (c.StepId, c.Attempt, c.Tool, Refused: true));
        return started.Concat(refused)
            .GroupBy(c => (c.StepId, c.Attempt))
            .Select(g =>
            {
                var tools = string.Join(", ", g.Where(c => !c.Refused).GroupBy(c => c.Tool).Select(t => $"`{t.Key}` {t.Count()}"));
                var no = g.Count(c => c.Refused);
                return $"- {g.Key.StepId} attempt {g.Key.Attempt}: {(tools.Length == 0 ? "none carried out" : tools)}{(no > 0 ? $", {no} refused" : "")}";
            });
    }

    private static void Section<T>(StringBuilder sb, string title, IEnumerable<T> items, Func<T, string> line)
    {
        var lines = items.Select(line).ToList();
        if (lines.Count == 0)
        {
            return;
        }

        sb.Append($"\n## {title}\n\n");
        foreach (var l in lines)
        {
            sb.Append(l).Append('\n');
        }
    }

    internal static string Stamp(DateTimeOffset? at) =>
        at?.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? "";

    private static string On(string? branch) => branch is null ? "" : $" on {branch}";

    private static string Short(string? commit) => commit is null ? "" : commit[..Math.Min(8, commit.Length)];

    private static string Cell(string text) => text.Replace("|", "\\|").ReplaceLineEndings(" ");
}

/// <summary>Builds outcome.md from the event log: the human's decision on a task, kept apart from the summary.</summary>
public static class OutcomeWriter
{
    public static string Write(IReadOnlyList<TaskEvent> events)
    {
        var state = TaskState.Fold(events);
        // A gate with steps after it did not end the task: its review did.
        if (events.LastOrDefault(e => e is GateDecided or StepFinished) is not GateDecided decision)
        {
            return Reviewed(state, events);
        }

        var change = TaskState.Fold(SummaryWriter.Process(events)).Head;
        if (change == state.BaseCommit)
        {
            change = null;
        }

        var by = decision.By.Length == 0 ? "unknown" : decision.By;
        var sb = new StringBuilder();

        sb.Append("---\n");
        sb.Append($"task: {state.TaskId}\n");
        sb.Append($"decision: {(decision.Approved ? "accepted" : "declined")}\n");
        sb.Append($"by: {by}\n");
        sb.Append($"at: {SummaryWriter.Stamp(decision.At)}\n");
        sb.Append($"ran: worktree, branch {state.TaskBranch}\n");
        sb.Append($"change: {change ?? "none"}\n");
        sb.Append("---\n\n");
        sb.Append($"# Outcome of task {state.TaskId}\n\n");
        sb.Append($"{(decision.Approved ? "Accepted" : "Declined")} by {by} at gate `{decision.StepId}`.\n");
        if (decision.Reason.Length > 0)
        {
            sb.Append("\n## Reason\n\n").Append(decision.Reason.ReplaceLineEndings("\n").Trim()).Append('\n');
        }

        return sb.ToString();
    }

    /// <summary>The outcome of a task of a plan, which no person decided: its review passed.</summary>
    private static string Reviewed(TaskState state, IReadOnlyList<TaskEvent> events)
    {
        var change = TaskState.Fold(SummaryWriter.Process(events)).Head;
        var sb = new StringBuilder();
        sb.Append("---\n");
        sb.Append($"task: {state.TaskId}\n");
        sb.Append("decision: accepted\n");
        sb.Append("by: review\n");
        sb.Append($"at: {SummaryWriter.Stamp(events.OfType<TaskFinished>().LastOrDefault()?.At)}\n");
        sb.Append($"ran: worktree, branch {state.TaskBranch}\n");
        sb.Append($"change: {(change == state.BaseCommit ? "none" : change)}\n");
        sb.Append("---\n\n");
        sb.Append($"# Outcome of task {state.TaskId}\n\n");
        sb.Append(state.Plan is { } plan
            ? $"Accepted when its review passed, with no gate, as a task of {plan} {(state.Mend is not null ? "that mends a merge into its branch" : state.PlanSteps.Count == 0 ? "that mends its branch" : $"for {string.Join(", ", state.PlanSteps)}")}.\n"
            : "Accepted when its last step passed, with no gate.\n");
        return sb.ToString();
    }
}
