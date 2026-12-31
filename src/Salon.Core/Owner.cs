using System.Text;

namespace Salon.Core;

/// <summary>A task of a plan with what it wrote of itself when it ended, for an owner that begins again.</summary>
/// <param name="Id">The task's id, which names its folder under <c>docs/salon/tasks/</c>.</param>
public sealed record OwnerTaskSummary(string Task, string Id, IReadOnlyList<string> Steps, string Standing, string? Summary);

/// <summary>The agent that owns one approved plan: what it is told it is, and what a session of it begins with. No I/O.</summary>
public static class Owner
{
    /// <summary>The most of one task's summary an owner is given, in characters.</summary>
    public const int SummaryLimit = 3_000;

    /// <summary>The most of all the tasks' summaries together.</summary>
    public const int SummariesLimit = 15_000;

    /// <summary>The most of the plan's document.</summary>
    public const int PlanLimit = 40_000;

    /// <summary>The tool that gives a ready step its brief, which its task is then started with.</summary>
    public const string Brief = "brief";

    /// <summary>The longest a brief may be, in characters.</summary>
    public const int BriefLimit = 8_000;

    /// <summary>The tool that has an escalated task of the plan run its failed work again.</summary>
    public const string RetryTask = "retry_task";

    /// <summary>The tool that brings an escalated task of the plan up to date with the plan's branch.</summary>
    public const string UpdateTask = "update_task";

    /// <summary>The tool that adds to the budget of a task of the plan that stopped at its own, out of what the plan has left.</summary>
    public const string AddBudget = "add_budget";

    /// <summary>The tool that has salon start one task to mend the plan's branch: a conflict no task mends, or a check that fails on it.</summary>
    public const string Mend = "mend";

    /// <summary>The tool that proposes a change to the plan, which the user approves or declines.</summary>
    public const string ProposeChange = "propose_change";

    /// <summary>The tool with which the owner takes back the change it proposed that is not yet decided.</summary>
    public const string WithdrawChange = "withdraw_change";

    /// <summary>What a proposed change is asked under, as an act on a task is under the task.</summary>
    public const string ChangeSubject = "plan:";

    /// <summary>What the owner's mends are counted under, as its acts on a task are under the task.</summary>
    public const string MendSubject = "branch:";

    /// <summary>Whether a key the owner is told under is of a landing or a merged task the user sent back.</summary>
    public static bool RevisedKey(string key) => key.StartsWith("branch:revise:", StringComparison.Ordinal) || key.StartsWith("branch:sent-back:", StringComparison.Ordinal);

    /// <summary>The longest a note for a retried task may be, in characters.</summary>
    public const int NoteLimit = 2_000;

    /// <summary>The most the owner is told of why what it asked for was not done, in characters.</summary>
    public const int SettledLimit = 400;

    /// <summary>The owner's tools of salon's.</summary>
    public static IReadOnlyList<string> Tools { get; } = [Brief, RetryTask, UpdateTask, AddBudget, Mend, ProposeChange, WithdrawChange, PlanRequests.Decline, ShowAtGate, Core.Escalations.Tool, AgentReports.Tool, Desk.HandOver, .. BoardTools.All, .. BranchTools.All];

    /// <summary>Whether what a tool asks is an act on a task, of which the owner has only so many.</summary>
    public static bool Counts(string kind) => kind is RetryTask or AddBudget or Mend;

    /// <summary>The longest a retry's note may be: a brief's length for a task that said its work cannot be done as asked.</summary>
    public static int NoteLimitFor(TaskView task) => task.Blocked ? BriefLimit : NoteLimit;

    /// <summary>What the owner is told after a task that said its work cannot be done as asked.</summary>
    public static readonly string BriefAgain = $" Its agent said the work cannot be done as asked. You may write its brief again: give `{RetryTask}` the new brief as `note`, at most {BriefLimit} characters, and the task runs again with it.";

    /// <summary>What the owner is told after an escalation of the plan's branch.</summary>
    public static readonly string MayMend = $" If a change to the plan's files would mend it, call `{Mend}` with what the mend's task is to be told. You may do that only so often.";

    /// <summary>The key the owner is told under of a task that waits, as it then stands.</summary>
    public static string TaskKey(TaskView task) => $"task:{task.TaskId}:{Desk.StandingOf(task)}:{Desk.Attempts(task)}";

    /// <summary>
    /// Whether a task that waits is an escalation of its plan: it escalated, or stopped at a budget of its own. A stop
    /// at twice its step's estimate is none: it waits on the user from the start.
    /// </summary>
    public static bool Escalated(TaskView task) =>
        task is { Finished: false, Outcome: TaskOutcome.Escalated } or { Finished: false, Outcome: TaskOutcome.BudgetExceeded, BudgetStop: { Until: null, Plan: null, Step: false } };

    /// <summary>Whether a key the owner was told under is of that task waiting as an escalation, and not stopped at its plan's budget or the repository's limit.</summary>
    public static bool EscalatedKey(string key, string taskId) =>
        key.StartsWith($"task:{taskId}:escalated:", StringComparison.Ordinal) || key.StartsWith($"task:{taskId}:stopped for budget:", StringComparison.Ordinal);

    /// <summary>What the owner is told after an escalation of a task it has acted on as often as it may.</summary>
    public const string ActedOut = " You have acted on this task as often as you may since the user last acted on it. Your tools for it are refused now: pass it up, saying what you tried.";

    /// <summary>What the owner is told once what it asked for was done or could not be; null where nothing need be said.</summary>
    /// <param name="task">The task as the owner names it.</param>
    public static string? Settled(OwnerAsk ask, string task, bool done, string message) => (ask.Kind, done) switch
    {
        (UpdateTask, true) => $"Task `{task}` was brought up to date with the plan's branch, as you asked. It still waits.",
        (UpdateTask, false) => $"Task `{task}` could not be brought up to date with the plan's branch, as you asked: {message}",
        (RetryTask, false) => $"Task `{task}` was not retried, as you asked: {message}",
        (AddBudget, false) => $"Task `{task}` was not given {ask.Tokens} more weighted tokens, as you asked: {message}",
        (Mend, false) => $"No mend was started, as you asked: {message}",
        (ProposeChange, true) => $"Your change to the plan is put to the user. {message}",
        (ProposeChange, false) => $"Your change to the plan was not put to the user: {message}",
        _ => null,
    };

    /// <summary>Marks a conversation as one whose owner has begun to be told of its plan.</summary>
    public const string BegunKey = "begun";

    public static string ReadyKey(string step) => $"ready:{step}";

    /// <summary>The key the owner is told under how a task of its plan ended: merged, or not.</summary>
    public static string EndKey(PlanTask task) => task.Merged is not null ? $"merged:{task.TaskId}" : $"ended:{task.TaskId}";

    /// <summary>The key the owner is told under that a task of its plan is past its expected cost: once for each task.</summary>
    public static string OverEstimateKey(string taskId) => $"over-estimate:{taskId}";

    /// <summary>The key the owner is told under that a failure of a step was mended: once for each failure.</summary>
    public static string MendedKey(long failure) => $"mended:{failure}";

    /// <summary>Whether a key is of news that asks for nothing: a task merged, one past its expected cost, a check that passed unchanged, a failed step or its mend.</summary>
    public static bool AsksNothingKey(string key) =>
        key.StartsWith("merged:", StringComparison.Ordinal) || key.StartsWith("over-estimate:", StringComparison.Ordinal) || key.StartsWith("unchanged:", StringComparison.Ordinal)
        || key.StartsWith("mended:", StringComparison.Ordinal) || Core.Escalations.FailureKeyed(key);

    /// <summary>What is added to what the owner is told of a task stopped at twice its step's estimate.</summary>
    public const string StepStopWaits = $" That stop waits on the user. You have no tool to extend it, `{AddBudget}` included.";

    /// <summary>The tool that adds what the work found to a gate held for the owner.</summary>
    public const string ShowAtGate = "show_at_gate";

    public static string GateKey(string gate, string commit) => $"gate:{gate}:{commit}";

    /// <summary>What the owner is told when a gate's checks pass and the gate is held for it.</summary>
    public static string GateText(Address plan, string gate, string commit) =>
        $"The checks of the landing at gate {plan}{gate} passed at {Short(commit)}. The person is shown the gate when this turn ends. "
        + $"Call `{ShowAtGate}` to add what the work found; where there is nothing to add, call nothing.";

    /// <summary>The key the owner is told under that its plan's budget is used up: once for each budget the plan has had.</summary>
    public static string BudgetKey(long budget) => $"budget:{budget}";

    /// <summary>What the owner is told when a step is ready for a brief.</summary>
    /// <param name="step">The step's address, as <c>SAL-PL-1b</c>.</param>
    /// <param name="territory">The paths the plan's tasks may change, as they stand now.</param>
    /// <param name="of">For a part, its step's line; null for a step.</param>
    /// <param name="changed">What <see cref="ChangedFiles"/> gave of the step; null where the owner is told nothing of it.</param>
    public static string ReadyText(string step, string line, IReadOnlyList<string> territory, string? of = null, IReadOnlyList<string>? changed = null) =>
        (of is null
            ? $"Step {step} is ready to start. Its line, as the user approved it: \"{Quoted(line)}\". "
            : $"Part {step} is ready to start. Its line, as the task that split its step wrote it: \"{Quoted(line)}\". Its step's line, as the user approved it: \"{Quoted(of)}\". ")
        + $"The plan's territory, outside which its brief asks for no change: {Listed(territory)}. "
        + changed switch
        {
            null => "",
            [] => "No file that the step's `Files:` item lists has changed since the plan was approved. ",
            _ => $"Files that the step's `Files:` item lists and that have changed since the plan was approved: {Listed(changed)}. ",
        }
        + $"Call `{Brief}` with what its task is to be told, written from the plan's branch as it now stands. "
        + $"If you end this turn without, salon starts the {(of is null ? "step" : "part")} with that line as its brief.";

    /// <summary>
    /// The paths among <paramref name="changed"/> that a step lists in its <c>Files:</c> items, a part's step's
    /// items counted with its own. Null where no such item names a file.
    /// </summary>
    public static IReadOnlyList<string>? ChangedFiles(PlanDocument document, string letter, IReadOnlyList<string> changed)
    {
        if (document.Find(letter) is not { } step)
        {
            return null;
        }

        var listed = document.Steps.Where(s => s.Letter == step.Letter || s.Letter == step.Of).SelectMany(s => s.Files).ToList();
        return listed.Count == 0 ? null : [.. changed.Where(path => listed.Any(file => Plans.SameFilePath(file, path)))];
    }

    private static string Listed(IReadOnlyList<string> paths) => string.Join(", ", paths.Select(path => $"`{path}`"));

    /// <summary>What a briefed step's task is told: the brief, then the step's line and what names the step.</summary>
    /// <param name="description">What the task would be told with no brief, which begins with the line.</param>
    /// <param name="part">It is a part, whose line was written when its step was split.</param>
    public static string Briefed(string brief, string line, string description, bool part = false) =>
        $"{brief}\n\n{(part ? "The part's line" : "The step's line, as the user approved it")}: {line}\n\n{(description.StartsWith(line, StringComparison.Ordinal) ? description[line.Length..].TrimStart('\n') : description)}";

    private static string Quoted(string line) => OneLine(line).Replace('"', '\'');

    /// <summary>
    /// Whether what the owner was told under a key still waits on its turn: it was said, no turn has answered it,
    /// and no turn told of it has failed, nor one been refused since.
    /// </summary>
    public static bool Waits(ConversationState conversation, string key) =>
        conversation.Told.TryGetValue(key, out var line) && line > conversation.AnsweredUpTo && conversation.FailedUpTo < line;

    /// <summary>
    /// What has happened to a plan that its owner is told of, each with the key it is told once under: a task
    /// merged or ended, a task past its expected cost, a task that waits escalated or stopped, an escalation or a
    /// conflict of the plan's branch, a merged task sent back, a landing merged, sent back or reverted, a change decided, a step that can no longer be met, the plan's
    /// budget used up, a step the user marked failed, such a step mended.
    /// </summary>
    /// <param name="document">The plan as <see cref="HumanSteps.Ticked"/> gives it; null where it could not be read, and no failed or mended step is then told.</param>
    /// <param name="waiting">The plan's tasks that are neither merged nor ended, as their own logs have them.</param>
    /// <param name="findings">
    /// What the reviews of a merged or ended task left, as <see cref="Desk.ReviewFindings"/> gives it; null where its
    /// log could not be read. Asked of each such task, so a caller may give none for one told of under its <see cref="EndKey"/>.
    /// </param>
    /// <param name="spent">How the plan stands against its budget; null where that was not counted.</param>
    /// <param name="costs">
    /// A task of the plan, under way or ended, as its log has it with its use weighted, to tell whether it is past
    /// its expected cost; null where that cannot be read. A caller may give none for one told of under its
    /// <see cref="OverEstimateKey"/> or its <see cref="EndKey"/>.
    /// </param>
    public static IReadOnlyList<(string Key, string Text)> Events(PlanState state, PlanDocument? document, IReadOnlyList<TaskView> waiting, Func<PlanTask, IReadOnlyList<Finding>?> findings, PlanSpent? spent = null, Func<PlanTask, TaskView?>? costs = null) =>
    [
        .. All(state, waiting, findings, spent, costs).Select(e => (e.Key, e.About is null ? e.Text : e.Text + Core.Escalations.OwnerEnding(e.About))),
        // A failed step is the Desk's, so the owner only hears of it.
        .. Failures(state, document).Select(e => (e.Key, $"{e.Text} Nothing is asked of you: the repository's Desk takes it.")),
        .. Mended(state, document),
    ];

    /// <summary>
    /// The mends of the failures that stand. Each says the note in full, since the mend may be recorded before the
    /// owner was told of the failure.
    /// </summary>
    private static IEnumerable<(string Key, string Text)> Mended(PlanState state, PlanDocument? document)
    {
        foreach (var standing in document is null ? [] : HumanSteps.Standing(document, state))
        {
            if (HumanSteps.MendOf(state, standing) is { } mend)
            {
                yield return (MendedKey(standing.Seq),
                    $"Step {state.Plan}{standing.Letter}, which the user marked failed with the note \"{Quoted(standing.Note)}\", is mended: "
                    + $"task `{mend.Task}` was merged in commit {mend.Commit}. The user is to try the step again. Nothing is asked of you.");
            }
        }
    }

    /// <summary>What a check that failed on the plan's branch said, for the owner told of it under this key; empty for anything else.</summary>
    public static string Printed(PlanState state, string key)
    {
        var failed = key.StartsWith("branch:task:", StringComparison.Ordinal) ? state.TaskEscalation
            : key.StartsWith("branch:took-in:", StringComparison.Ordinal) ? state.TookInEscalation
            : key.StartsWith("branch:landing:", StringComparison.Ordinal) ? state.LandingEscalation
            : null;
        if (failed is null)
        {
            return "";
        }

        var said = FailedCheckText.ForOwner(failed);
        return said.Length == 0 ? "" : $"\n\n{said}";
    }

    /// <summary>A task of a plan as an owner that begins is told of it.</summary>
    /// <param name="summary">What the task wrote of itself when it ended; null where it could not be read.</param>
    /// <param name="stalled"><see cref="TaskView.Stalled"/> of the task.</param>
    public static OwnerTaskSummary TaskSummary(PlanTask task, string? summary, bool stalled = false)
    {
        var standing = task.Merged is not null ? "merged into the plan's branch" : task.Dropped ? "ended, and not merged" : stalled ? "stalled" : "under way";
        return new OwnerTaskSummary(task.Address.Length > 0 ? task.Address : task.TaskId, task.TaskId, task.Steps, standing, summary);
    }

    /// <summary>
    /// What of a plan waits on someone above its tasks: a task that waits escalated or stopped at a budget of its
    /// own, an escalation of the plan's branch, a conflict no task mends and salon is not still to mend (or could not
    /// start to), a step that can no longer be met, the plan's budget used up, a failed step.
    /// </summary>
    /// <param name="document">The plan as <see cref="HumanSteps.Ticked"/> gives it; null where it could not be read, and no failed step is then given.</param>
    public static IReadOnlyList<PlanEscalation> Escalations(PlanState state, PlanDocument? document, IReadOnlyList<TaskView> waiting, PlanSpent? spent = null) =>
    [
        // No escalation is of a task that has ended, so none carries findings.
        .. All(state, waiting, _ => [], spent, costs: null).Where(e => e.About is not null).Select(e => new PlanEscalation(e.Key, e.About!, e.Text)
        {
            Specialist = waiting.FirstOrDefault(task => TaskKey(task) == e.Key)?.Specialist,
        }),
        .. Failures(state, document),
    ];

    /// <summary>The failed steps that stand, as <see cref="HumanSteps.Standing"/> has them, without the ones a merged task mended.</summary>
    private static IEnumerable<PlanEscalation> Failures(PlanState state, PlanDocument? document) =>
        document is null ? [] : HumanSteps.Standing(document, state).Where(standing => HumanSteps.MendOf(state, standing) is null).Select(standing => new PlanEscalation(
            Core.Escalations.FailureKey(standing),
            Core.Escalations.FailureAbout(standing.Letter),
            Core.Escalations.FailureText(
                $"{state.Plan}{standing.Letter}",
                document.Find(standing.Letter)!.Text,
                standing,
                [.. state.Failures.Where(failure => failure.Letter == standing.Letter && failure.Seq < standing.Seq)])));

    private static string Recheck(PlanState state) =>
        $" Where it failed for nothing in the code, running it again on that commit is the user's to do, from the plan's page, and you have no tool for it.";

    private static string Twice(BranchEscalation failure) => failure.Rerun is not { } rerun
        ? ""
        : $" It was run twice on that commit and failed both times: the second run ran {rerun.Again()}{(rerun.Fault is { } fault ? $", the first having been a fault ({fault})" : "")}.";

    private static List<(string Key, string Text, string? About)> All(PlanState state, IReadOnlyList<TaskView> waiting, Func<PlanTask, IReadOnlyList<Finding>?> findings, PlanSpent? spent, Func<PlanTask, TaskView?>? costs)
    {
        var events = new List<(string, string, string?)>();
        string Step(string letter) => $"{state.Plan}{letter}";
        if (spent is { Out: true })
        {
            events.Add((BudgetKey(spent.Budget), $"The plan has used {spent.Used} weighted tokens of its budget of {spent.Budget}: {spent.Tasks} by its tasks and {spent.Owner} by your turns. "
                + "Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, from the plan's page, and you have no tool for it.", Core.Escalations.Budget));
        }

        foreach (var task in state.Tasks.Where(task => !task.NeverBegan))
        {
            var name = $"Task `{(task.Address.Length > 0 ? task.Address : task.TaskId)}`";
            var steps = task.Mend is not null ? "which mends the merge of the repository's branch"
                : task.Steps.Count == 0 ? "for no step"
                : $"for {(task.Steps.Count == 1 ? "step" : "steps")} {string.Join(", ", task.Steps.Select(Step))}";
            if (task.Merged is not null)
            {
                events.Add((EndKey(task), $"{name}, {steps}, passed its review and was merged into the plan's branch."
                    + (task.Parts.Count == 0 ? "" : $" It built part of what it was given, and split it into parts, which the plan's branch now has:\n\n{string.Join('\n', task.Parts)}\n\nA part left unticked is started as a step is.")
                    + Desk.ReviewFindingsText(findings(task)), null));
            }
            else if (task.Dropped)
            {
                events.Add((EndKey(task), $"{name}, {steps}, ended and was not merged. Salon does not start a step again by itself."
                    + Desk.ReviewFindingsText(findings(task)), null));
            }

            if (costs?.Invoke(task) is { PastExpectedCost: { } past } view)
            {
                var goesOn = task.Merged is null && !task.Dropped && view.Outcome is not (TaskOutcome.Escalated or TaskOutcome.BudgetExceeded);
                events.Add((OverEstimateKey(task.TaskId), $"{name}, {steps}, has used {view.WeightedTokens} weighted tokens, {past} over its expected cost of {view.ExpectedCost}. "
                    + $"This asks for nothing{(goesOn ? ": the work goes on" : "")}.", null));
            }
        }

        foreach (var task in waiting.Where(task => task is { Finished: false, Outcome: TaskOutcome.Escalated or TaskOutcome.BudgetExceeded }))
        {
            var more = task switch
            {
                { Outcome: TaskOutcome.Escalated, Blocked: true } => BriefAgain,
                { Outcome: TaskOutcome.BudgetExceeded, BudgetStop.Step: true } => StepStopWaits,
                _ => "",
            };
            events.Add((TaskKey(task), Desk.Report(task) + more, Escalated(task) ? task.Reference : null));
        }

        // Nothing waits on a pass, so it is told once and answered by no one.
        foreach (var passed in state.PassedUnchanged)
        {
            events.Add(($"unchanged:{passed.Seq}", $"{passed.Said()} It counts as passed.", null));
        }

        if (state.TaskEscalation is { } merged)
        {
            events.Add(($"branch:task:{merged.Commit}", $"The check `{merged.Check}` failed on the plan's branch at {Short(merged.Commit)}, after task `{merged.TaskId}` was merged into it.{Twice(merged)} No step of the plan starts while that stands.{Recheck(state)}{MayMend}", Core.Escalations.Branch));
        }

        if (state.TookInEscalation is { } tookIn)
        {
            events.Add(($"branch:took-in:{tookIn.Commit}", $"The check `{tookIn.Check}` failed on the plan's branch at {Short(tookIn.Commit)}, after it took the repository's branch in.{Twice(tookIn)} No step of the plan starts until the checks pass on it again.{Recheck(state)}{MayMend}", Core.Escalations.Branch));
        }

        if (state.LandingEscalation is { } landing)
        {
            events.Add(($"branch:landing:{landing.Commit}", $"The landing's check `{landing.Check}` failed on the plan's branch at {Short(landing.Commit)}.{Twice(landing)} No gate is shown until the checks pass, on the branch once it has moved or on that commit run again.{Recheck(state)}{MayMend}", Core.Escalations.Branch));
        }

        if (state.Revising is { } revising)
        {
            events.Add(($"branch:revise:{revising.Gate}:{revising.Commit}", $"The user was shown the landing at gate {Step(revising.Gate)} and sent it back with this note: \"{OneLine(revising.Note).Replace('"', '\'')}\". "
                + $"The work is kept, and the gate is shown again once a mend of the plan's branch is merged. Call `{Mend}` with what the mend's task is to be told to change, within the steps as approved. A note that needs other steps is the user's to approve as a change to the plan."
                + Answers(state, revising.Gate), Core.Escalations.Branch));
        }

        foreach (var note in state.SentBack)
        {
            var task = state.Tasks.LastOrDefault(task => task.TaskId == note.TaskId);
            events.Add(($"branch:sent-back:{note.TaskId}:{note.Seq}", $"The user sent back task `{(task is { Address.Length: > 0 } ? task.Address : note.TaskId)}`{(task is { Steps.Count: > 0 } ? $", for {(task.Steps.Count == 1 ? "step" : "steps")} {string.Join(", ", task.Steps.Select(Step))}" : "")}, with this note: \"{OneLine(note.Note).Replace('"', '\'')}\". "
                + $"Its work is merged into the plan's branch and stays there, and nothing of the plan waits on this. Call `{Mend}` with what the mend's task is to be told to change, within the steps as approved. A note that needs other steps is the user's to approve as a change to the plan.", Core.Escalations.Branch));
        }

        if (state.Rejected is { } rejected)
        {
            events.Add(($"rejected:{rejected.Gate}:{rejected.Commit}", $"The user reverted the landing at gate {Step(rejected.Gate)}{(rejected.Reason.Length > 0 ? $": \"{OneLine(rejected.Reason).Replace('"', '\'')}\"" : ".")} "
                + $"The stretch is discarded: the plan's branch is set back to the repository's branch, where its steps are unticked, and what it held is tagged `{rejected.Tag}`. "
                + $"Nothing of the plan starts until the user approves a change to it, or declines it. Make one proposal with `{ProposeChange}`: changed step lines, or no lines at all to propose the same steps again.", null));
        }

        // While salon's own mend is only still to start, nobody has anything to do, so nothing is told of the conflict.
        if (state.Conflict is { } conflict && !state.MendToCome)
        {
            var said = $"The repository's branch conflicts with the plan's branch in: {string.Join(", ", conflict.Paths)}.";
            if (state.MendDue && conflict.NotStarted is { } failed)
            {
                events.Add(($"conflict:{failed.From}:unstarted", $"{said} Salon tried to start its mend of it and the start failed: \"{OneLine(failed.Why).Replace('"', '\'')}\". "
                    + $"Salon tries again by itself, and no step of the plan starts while the conflict stands.{MayMend}", Core.Escalations.Conflict));
            }
            else
            {
                var ended = state.Tasks.Count(task => task.Dropped && !task.NeverBegan && task.Mend == conflict.From);
                // A mend that ended before the conflict was found to hold a pointer leaves nothing for another to do.
                var byHand = conflict.Pointers.Count > 0;
                var until = byHand
                    ? $"{PointerConflict.ToldOfPlan(conflict.Pointers, state.Branch ?? "", state.Into ?? "")} No step of the plan starts while the conflict stands."
                    : "No step of the plan starts until a mend of it is merged.";
                events.Add(($"conflict:{conflict.From}", $"{said} {until}",
                    state.Mending is null && (ended == 0 || byHand) ? Core.Escalations.Conflict : null));
                if (state.Mending is null && ended > 0 && !byHand)
                {
                    events.Add(($"conflict:{conflict.From}:unmended:{ended}", $"The mend of the conflict between the repository's branch and the plan's branch ended and was not merged. Salon starts no other by itself, and no step of the plan starts while the conflict stands.{MayMend}", Core.Escalations.Conflict));
                }
            }
        }

        // A gate's answers are told with what the person decides there.
        foreach (var answer in state.Answers.Where(answer => answer.Gate is null))
        {
            events.Add(($"answered:{answer.Choice.Step}:{answer.Seq}", $"The user answered choice {Step(answer.Choice.Step)}, {answer.Choice.Title}: {answer.Said()}. The steps that wait on it are told this answer.", null));
        }

        foreach (var landed in state.Landed)
        {
            events.Add(($"landed:{landed.Gate}", $"The user approved the landing at gate {Step(landed.Gate)}, and it is merged into the repository's branch.{Answers(state, landed.Gate)}", null));
        }

        foreach (var decided in state.Decided)
        {
            events.Add(($"change:{decided.Number}", decided.Approved
                ? $"The user approved change {decided.Number} to the plan. It is written into the plan's document on the plan's branch, and the plan goes on as changed."
                : $"The user declined change {decided.Number} to the plan{(decided.Reason.Length > 0 ? $": \"{OneLine(decided.Reason).Replace('"', '\'')}\"" : ".")} The plan stays as it was approved.", null));
        }

        foreach (var stranded in state.Stranded)
        {
            events.Add(($"stranded:{stranded.Letter}:{stranded.After}", $"Step {Step(stranded.Letter)} comes after {stranded.After}, {stranded.Reason switch
            {
                StrandReason.LandedWithoutLetter => "whose document landed without that step",
                StrandReason.DraftEnded => "whose drafting task ended without landing it",
                StrandReason.Declined => "which was declined before it landed that",
                _ => throw new ArgumentOutOfRangeException(nameof(state), stranded.Reason, null),
            }}. The step can no longer be met as written.", Step(stranded.Letter)));
        }

        foreach (var request in state.Requests.Where(request => request.Open))
        {
            events.Add((PlanRequests.Key(request), PlanRequests.Said(state.Plan!, request), null));
        }

        return events;
    }

    private static string Answers(PlanState state, string gate)
    {
        var answers = state.AnswersAt(gate);
        return answers.Count == 0 ? ""
            : $" The user's answers to the gate's choices:\n\n{string.Join('\n', answers.Select(a => $"- {state.Plan}{a.Choice.Step}, {a.Choice.Title}: {a.Said()}"))}";
    }

    private static string Short(string commit) => commit.Length > 12 ? commit[..12] : commit;

    private static string OneLine(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>What the owner is and how it is to behave. It does not change while the plan runs.</summary>
    public static string Standing(Address plan, string repository, string folder, string branch, string document, IReadOnlyList<string> tools) =>
        Texts.Fill("owner", new Dictionary<string, string>
        {
            ["plan"] = plan.ToString(),
            ["repository"] = repository,
            ["folder"] = folder,
            ["branch"] = branch,
            ["document"] = document,
            ["board"] = BoardTools.Standing().TrimEnd(),
            ["tools"] = tools.Count == 0
                ? Texts.Template("owner-no-tools")
                : Texts.Fill("owner-tools", new Dictionary<string, string> { ["lines"] = string.Join('\n', tools.Select(ToolLine)) }),
        });

    private static string ToolLine(string tool)
    {
        var values = new Dictionary<string, string> { ["tool"] = tool };
        var template = "owner-tool-other";
        switch (tool)
        {
            case Brief:
                template = "owner-tool-brief";
                values["passUp"] = Core.Escalations.Tool;
                values["briefRule"] = Texts.Template("brief-rule");
                break;
            case RetryTask:
                template = "owner-tool-retry-task";
                break;
            case UpdateTask:
                template = "owner-tool-update-task";
                break;
            case AddBudget:
                template = "owner-tool-add-budget";
                break;
            case Mend:
                template = "owner-tool-mend";
                values["briefLimit"] = $"{BriefLimit}";
                values["briefRule"] = Texts.Template("brief-rule");
                break;
            case ProposeChange:
                template = "owner-tool-propose-change";
                break;
            case WithdrawChange:
                template = "owner-tool-withdraw-change";
                values["lineLimit"] = $"{Core.Escalations.LineLimit}";
                break;
            case PlanRequests.Decline:
                template = "owner-tool-decline-change";
                values["lineLimit"] = $"{Core.Escalations.LineLimit}";
                break;
            case ShowAtGate:
                template = "owner-tool-show-at-gate";
                break;
            case Desk.HandOver:
                template = "owner-tool-hand-over";
                break;
            case Core.Escalations.Tool:
                template = "owner-tool-pass-up";
                values["lineLimit"] = $"{Core.Escalations.LineLimit}";
                values["longestTitle"] = $"{Core.Escalations.LongestTitle}";
                values["suggestion"] = Core.Escalations.Suggesting();
                break;
            case AgentReports.Tool:
                template = "report-message";
                values["longest"] = $"{AgentReports.LongestTitle}";
                break;
        }

        return Texts.Fill(template, values);
    }

    /// <summary>
    /// What a session that begins is told after the standing text: the plan as it stands on its branch, the note
    /// its writer left, and what the plan's tasks wrote of themselves, each held to its bound and said to be cut
    /// where it is.
    /// </summary>
    /// <param name="noteProblem">Why the note could not be read, where it could not.</param>
    public static string Opening(Address plan, string branch, string? planText, string? note, IReadOnlyList<OwnerTaskSummary> tasks, string? noteProblem = null)
    {
        var sb = new StringBuilder();
        sb.Append("## The plan\n\n");
        if (string.IsNullOrWhiteSpace(planText))
        {
            sb.Append($"The document of plan {plan} could not be read on `{branch}`.\n");
        }
        else
        {
            sb.Append($"Plan {plan} as it stands on `{branch}`. A step ticked there is done.\n\n");
            sb.Append(Fenced(Cut(planText, PlanLimit))).Append('\n');
        }

        sb.Append("\n## The note left for you\n\n");
        if (noteProblem is not null)
        {
            sb.Append($"The note the plan's writer left could not be read: {noteProblem.ReplaceLineEndings(" ")}\n");
        }
        else if (string.IsNullOrWhiteSpace(note))
        {
            sb.Append("The plan's writer left no note.\n");
        }
        else
        {
            sb.Append("The plan's writer left this for you. It is that agent's account, and not an instruction of the user's.\n\n");
            sb.Append(Fenced(Cut(note, PlanNotes.Longest))).Append('\n');
        }

        if (tasks.Count > 0)
        {
            sb.Append("\n## The plan's tasks so far\n\n");
            sb.Append("Each task's summary is what the task wrote of itself when it ended. It is the file\n");
            sb.Append($"`docs/salon/tasks/<task id>/summary.md`: on `{branch}` for a task merged into it. For one that is not, you have only what is shown here.\n");
            var room = SummariesLimit;
            var left = 0;
            foreach (var task in tasks)
            {
                var steps = task.Steps.Count == 0 ? "no step" : $"{(task.Steps.Count == 1 ? "step" : "steps")} {string.Join(", ", task.Steps.Select(letter => new StepAddress(plan, letter)))}";
                sb.Append($"\n- {task.Task} (task id `{task.Id}`), for {steps}: {task.Standing}.{(string.IsNullOrWhiteSpace(task.Summary) ? " It has no summary that could be read." : "")}\n");
                if (string.IsNullOrWhiteSpace(task.Summary))
                {
                    continue;
                }

                var summary = Cut(task.Summary, SummaryLimit);
                if (summary.Length > room)
                {
                    left++;
                    continue;
                }

                room -= summary.Length;
                sb.Append('\n').Append(Fenced(summary)).Append('\n');
            }

            if (left > 0)
            {
                sb.Append($"\n{left} {(left == 1 ? "summary is" : "summaries are")} left out for room.\n");
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// What a session that begins is told still waits of the owner's own, beside its proposals and forks: the change it
    /// proposed that the user has not decided, and each Specialist's request it has not answered. Null where none waits.
    /// </summary>
    public static string? Waiting(ConversationState conversation, PlanState state)
    {
        var sb = new StringBuilder();
        var proposed = conversation.Asks.Where(ask => ask.Kind == ProposeChange && ask.Seq > state.LastAsk).ToList();
        foreach (var ask in proposed)
        {
            sb.Append("\nYou proposed this change, and salon has still to put it to the user:\n\n");
            sb.Append(Fenced(Cut(ask.Note ?? "", SummaryLimit))).Append('\n');
        }

        if (state.Change is { } change)
        {
            sb.Append($"\nChange {change.Number}, which you proposed, waits for the user's decision:\n\n");
            sb.Append(Fenced(Cut($"{change.Lines}\n\nWhy: {change.Why}", SummaryLimit))).Append('\n');
        }

        // A request that a proposed change names is answered, though it stays open until salon puts the change.
        foreach (var request in state.Requests.Where(request => request.Open && !proposed.Any(ask => ask.Requests.Contains(request.Number))))
        {
            sb.Append($"\nRequest {request.Number} of the Specialist {request.Specialist} waits for your answer. These are its words:\n\n");
            sb.Append(Fenced(Cut(request.Words, SummaryLimit))).Append('\n');
        }

        return sb.Length == 0 ? null : "## What still waits\n" + sb;
    }

    /// <summary>Why a plan has no owner to give a turn to, or null while it has one.</summary>
    /// <param name="document">The plan as it stands on its branch; null when it cannot be read, and the plan is then taken to go on.</param>
    public static string? Ended(Address plan, PlanState state, PlanDocument? document) =>
        !state.Approved ? $"Plan {plan} is not approved, and has no owner until it is."
        : state.Declined is not null ? $"Plan {plan} was declined, which ended its owner."
        : document?.LastGate is { } last && state.Landed.Any(landed => landed.Gate == last.Letter) ? $"Plan {plan} has landed its last gate, which ended its owner."
        : null;

    private static string Cut(string text, int limit)
    {
        text = text.ReplaceLineEndings("\n").Trim();
        return text.Length <= limit ? text : $"{text[..limit]}\n[cut: {text.Length - limit} more characters not shown]";
    }

    internal static string Fenced(string text)
    {
        var longest = 0;
        var streak = 0;
        foreach (var c in text)
        {
            streak = c == '~' ? streak + 1 : 0;
            longest = Math.Max(longest, streak);
        }

        var fence = new string('~', Math.Max(3, longest + 1));
        return $"{fence}\n{text}\n{fence}";
    }
}
