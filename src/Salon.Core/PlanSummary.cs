using System.Globalization;
using System.Text;

namespace Salon.Core;

/// <summary>Builds a plan's summary from its log. The same logs, document and spending always give the same text.</summary>
public static class PlanSummary
{
    public const string FileName = "summary.md";

    /// <summary>Where a plan's summary is committed, as a path from the top of the repository.</summary>
    public static string PathOf(Address plan) => $"{PlanRuns.FolderOf(plan)}/{FileName}";

    /// <param name="document">The plan as it stands where it ended; null where it could not be read.</param>
    /// <param name="spent">What the plan used; null where the weights it is counted with could not be read.</param>
    /// <param name="used">The weighted tokens each task used, by its id. A task whose usage could not be had is not in it.</param>
    /// <param name="friction">The items of each task's log, by its id. A task whose log could not be had is not in it.</param>
    public static string Write(Address plan, IReadOnlyList<PlanEvent> events, PlanDocument? document, PlanSpent? spent, IReadOnlyDictionary<string, long> used, IReadOnlyDictionary<string, IReadOnlyList<FrictionItem>> friction)
    {
        var state = PlanState.Fold(events);
        var steps = document?.Steps ?? Plans.AsApproved(plan, state.Steps).Steps;
        var last = steps.LastOrDefault(step => step.Gate && !step.Dropped)?.Letter;
        var finished = state.Declined is null && last is not null && state.Landed.Any(landed => landed.Gate == last);
        // Said of the landing, since a mark made afterwards changes the plan's document and not this.
        IReadOnlyList<string> left = finished && document is not null
            ? [.. HumanSteps.Unticked(HumanSteps.Ticked(document, state), state).Select(step => $"{plan}{step.Letter}")]
            : [];
        var sb = new StringBuilder();
        sb.Append("---\n");
        sb.Append($"plan: {plan}\n");
        sb.Append($"outcome: {(state.Declined is not null ? "declined" : left.Count > 0 ? "landed" : finished ? "finished" : "running")}\n");
        sb.Append($"approved: {Stamp(state.ApprovedAt)}\n");
        sb.Append($"ended: {Stamp(events.LastOrDefault()?.At)}\n");
        sb.Append($"branch: {state.Branch}\n");
        sb.Append($"into: {state.Into}\n");
        sb.Append($"base: {state.Base}\n");
        sb.Append($"tokens: {spent?.Used}\n");
        sb.Append($"budget: {spent?.Budget ?? state.Budget}\n");
        sb.Append("---\n\n");
        sb.Append($"# Plan {plan}\n\n");
        sb.Append(state.Declined is { } declined
            ? $"Declined{By(declined.By)}{Why(declined.Reason)} Its branch as it stood is tagged {declined.Tag}.\n\n"
            : left.Count > 0 ? $"Landed: its last gate, {last}, landed in {state.Into}. At that landing these waited on the person to be marked done: {string.Join(", ", left)}.\n\n"
            : finished ? $"Finished: its last gate, {last}, landed in {state.Into}.\n\n"
            : "Still running.\n\n");

        sb.Append("## Steps\n\n");
        foreach (var step in steps.Where(step => !step.Choice))
        {
            sb.Append($"- **{step.Letter}** {OneLine(step.Text)}\n  {Became(state, step, events, used)}\n");
            foreach (var failure in state.Failures.Where(failure => failure.Letter == step.Letter))
            {
                sb.Append($"  - {Stamp(failure.At)} {failure.Said()}\n");
            }
        }

        sb.Append('\n');
        Section(sb, "Mends", state.Tasks.Where(task => task.Steps.Count == 0).Select(task => $"- {Name(task)}: {Ended(task, events)}"));
        Section(sb, "Landings", events.Select(Landing).Where(line => line is not null).Select(line => line!));
        Section(sb, $"{NotRunHeading(events.OfType<BranchChecked>().Where(x => x.TaskId.Length == 0))} after taking in", events.Select(TookIn).Where(line => line is not null).Select(line => line!));
        Section(sb, $"{NotRunHeading(events.OfType<BranchChecked>().Where(x => x.TaskId.Length > 0))} after a task's merge", events.Select(TaskMerge).Where(line => line is not null).Select(line => line!));
        Section(sb, "Kept over a restart", events.Select(KeptOnBranch).Where(line => line is not null).Select(line => line!));
        Section(sb, "Changes", events.Select(Change).Where(line => line is not null).Select(line => line!));

        sb.Append("## Escalations\n\n");
        var passed = state.Passes.GroupBy(pass => pass.Key).ToList();
        if (passed.Count == 0)
        {
            sb.Append("Nothing went above the plan's owner.\n");
        }

        foreach (var escalation in passed)
        {
            var reached = Escalations.With(state.Passes, escalation.Key) switch
            {
                Escalations.User => "the user",
                Escalations.Specialist => "its Specialist",
                _ => "the Desk",
            };
            sb.Append($"- {OneLine(escalation.First().Text)}\n  It went as far as {reached}.\n");
            foreach (var pass in escalation)
            {
                sb.Append($"  {Escalations.Passing(pass)}\n");
            }
        }

        sb.Append("\n## Budget\n\n");
        sb.Append(spent is null
            ? $"What the plan and each task used is unknown: {SalonConfig.RelativePath} could not be read when this was written. The budget was {Number(state.Budget)} weighted tokens.\n"
            : $"{Number(spent.Used)} of {Number(spent.Budget)} weighted tokens used: {Number(spent.Tasks)} by its tasks, {Number(spent.Owner)} by its owner's turns.\n");
        sb.Append($"- Approved with {Number(events.OfType<PlanApproved>().FirstOrDefault()?.Budget ?? 0)} weighted tokens{By(state.ApprovedBy)}.\n");
        foreach (var e in events)
        {
            switch (e)
            {
                case PlanBudgetRaised raised:
                    sb.Append($"- {Number(raised.Tokens)} weighted tokens added by {(raised.Desk ? "the Desk" : raised.By.Length > 0 ? raised.By : "the user")}.\n");
                    break;
                case ChangeApproved { Budget: > 0 } change:
                    sb.Append($"- {Number(change.Budget)} weighted tokens added with change {change.Change}.\n");
                    break;
            }
        }

        sb.Append("\n## Friction\n\n");
        var ofPlan = events.Select(e => OfPlan(state, e)).Where(line => line is not null).ToList();
        // A task that never began and has no log had nothing to get in the way of.
        var tasks = state.Tasks.DistinctBy(task => task.TaskId).Where(task => !task.NeverBegan || friction.ContainsKey(task.TaskId)).ToList();
        var ofTasks = tasks.Any(task => !friction.TryGetValue(task.TaskId, out var items) || items.Count > 0);
        if (ofPlan.Count == 0 && !ofTasks)
        {
            sb.Append("None the plan's log has.\n");
        }

        foreach (var line in ofPlan)
        {
            sb.Append($"- {line}\n");
        }

        if (ofTasks)
        {
            sb.Append(ofPlan.Count > 0 ? "\n" : "").Append("By task, as each task's log shows it:\n\n");
            foreach (var task in tasks)
            {
                sb.Append($"- {Name(task)}: {Counts(friction.GetValueOrDefault(task.TaskId))}\n");
            }
        }

        var said = tasks.SelectMany(task => friction.GetValueOrDefault(task.TaskId, [])
                .Where(item => item.Kind == FrictionKind.Said)
                .SelectMany(item => Friction.SaidEntry(item, Name(task))))
            .ToList();
        if (said.Count > 0)
        {
            sb.Append($"\n{Friction.SaidOpening}\n\n");
            foreach (var line in said)
            {
                sb.Append(line).Append('\n');
            }
        }

        return sb.ToString();
    }

    private static string Counts(IReadOnlyList<FrictionItem>? items) =>
        items is null ? "unknown: its log is not on this machine or could not be read."
        : items.Count == 0 ? "none."
        : $"{string.Join(", ", items.GroupBy(item => item.Kind).OrderBy(kind => kind.Key).Select(kind => $"{Friction.Name(kind.Key)} {Number(kind.Count())}"))}.";

    private static string Became(PlanState state, PlanStep step, IReadOnlyList<PlanEvent> events, IReadOnlyDictionary<string, long> used)
    {
        if (step.Dropped)
        {
            return "Dropped.";
        }

        if (step.Gate)
        {
            return events.OfType<LandingMerged>().LastOrDefault(merged => merged.Gate == step.Letter) is { } merged ? $"Landed {Stamp(merged.At)}." : "Not landed.";
        }

        if (step.Choice && state.Answers.LastOrDefault(a => a.Choice.Step == step.Letter) is { } answer && step.Ticked)
        {
            return $"Answered: {answer.Said()}";
        }

        // A step's tasks are its parts' too. Only the step gives their tokens, so that none is read twice under it.
        var sized = step is { Of: null, Human: false, Planning: false };
        var tasks = state.Tasks
            .Where(task => task.Steps.Any(letter => letter == step.Letter || StepLetters.StepOf(letter) == step.Letter))
            .Select(task => $"{Name(task)}{(sized ? $" ({Tokens(task, used)})" : "")}: {Ended(task, events)}")
            .ToList();
        var became = tasks.Count > 0 ? string.Join(" ", tasks)
            : events.OfType<PlanApproved>().FirstOrDefault()?.Steps.Any(approved => approved.Letter == step.Letter && approved.Ticked) == true ? "Done before the plan was approved."
            : step.Ticked ? "Done, and by no task of the plan."
            : "Not done.";
        return sized ? $"Size: {PlanBudget.Name(step.Size)}. {became}" : became;
    }

    private static string Tokens(PlanTask task, IReadOnlyDictionary<string, long> used) =>
        used.TryGetValue(task.TaskId, out var tokens) ? $"{Number(tokens)} weighted tokens" : "weighted tokens unknown";

    private static string Name(PlanTask task) => task.Address.Length > 0 ? task.Address : task.TaskId;

    private static string Ended(PlanTask task, IReadOnlyList<PlanEvent> events) =>
        task.Discarded && task.Merged is not null ? "merged, and discarded with a reverted landing."
        : task.Merged is not null ? "merged."
        : task.NeverBegan ? "never began."
        : task.Dropped ? $"ended unmerged.{(events.OfType<TaskDropped>().LastOrDefault(dropped => dropped.TaskId == task.TaskId)?.Reason is { Length: > 0 } reason ? $" {OneLine(reason)}" : "")}"
        : "not ended.";

    private static string? Landing(PlanEvent e) => e switch
    {
        LandingChecked x when x.Carried.Count > 0 || x.Skipped is not null || x.Kept is not null || DidNotHold(x.Advised).Length > 0 =>
            $"- {Stamp(x.At)} gate {x.Gate}: checks at {Short(x.Commit)}{(x.Failed is { } check ? $", where '{check}' failed" : "")}.{DidNotHold(x.Advised)}{(CarriedRun.Of(x) is { Any: true } notRun ? $" {notRun.Said()}" : "")}{KeptFromBefore(x.Kept)}",
        BranchRechecked x when DidNotHold(x.Advised).Length > 0 =>
            $"- {Stamp(x.At)} {(x.Gate is { } gate ? $"gate {gate}: " : "")}checks run again at {Short(x.Commit)}{(x.Failed is { } check ? $", where '{check}' failed" : "")}.{DidNotHold(x.Advised)}",
        ChoiceAnswered x => $"- {Stamp(x.At)} {(x.Gate is null ? "" : $"gate {x.Gate}: ")}choice {x.Choice.Step} answered{By(x.By)}: {x.Said()}",
        LandingApproved x => $"- {Stamp(x.At)} gate {x.Gate}: approved{By(x.By)}.",
        LandingRevised x => $"- {Stamp(x.At)} gate {x.Gate}: sent back{By(x.By)}: {OneLine(x.Note)}",
        LandingRejected x => $"- {Stamp(x.At)} gate {x.Gate}: reverted{By(x.By)}{Why(x.Reason)} The plan's branch as it stood is tagged {x.Tag}.",
        LandingWithdrawn x => $"- {Stamp(x.At)} gate {x.Gate}: the approval was withdrawn. {OneLine(x.Reason)}",
        LandingMerged x => $"- {Stamp(x.At)} gate {x.Gate}: landed.",
        _ => null,
    };

    private static string? TookIn(PlanEvent e) => e is BranchChecked { TaskId.Length: 0 } x && CarriedRun.Of(x) is { Any: true } notRun
        ? $"- {Stamp(x.At)} checks at {Short(x.Commit)}{(x.Failed is { } check ? $", where '{check}' failed" : "")}. {notRun.Said()}"
        : null;

    private static string? TaskMerge(PlanEvent e) => e is BranchChecked { TaskId.Length: > 0 } x && CarriedRun.Of(x) is { Any: true } notRun
        ? $"- {Stamp(x.At)} checks of task {x.TaskId}'s merge at {Short(x.Commit)}{(x.Failed is { } check ? $", where '{check}' failed" : "")}. {notRun.Said()}"
        : null;

    // A log with no skip keeps the heading it had.
    private static string NotRunHeading(IEnumerable<BranchChecked> runs) => runs.Any(x => x.Skipped is not null) ? "Carried or skipped" : "Carried";

    // A landing's are said with its line under Landings.
    private static string? KeptOnBranch(PlanEvent e) => e is BranchChecked { Kept: not null } x
        ? $"- {Stamp(x.At)} checks{(x.TaskId.Length > 0 ? $" of task {x.TaskId}'s merge" : "")} at {Short(x.Commit)}{(x.Failed is { } check ? $", where '{check}' failed" : "")}.{KeptFromBefore(x.Kept)}"
        : null;

    private static string KeptFromBefore(IReadOnlyList<string>? kept) => kept is null ? "" : $" {PlanChecksText.Kept(kept)}";

    private static string? Change(PlanEvent e) => e switch
    {
        ChangeProposed x => $"- {Stamp(x.At)} change {x.Change} proposed: {OneLine(x.Why)}{string.Concat(x.Difference.Select(line => $"\n  - {OneLine(line)}"))}",
        ChangeApproved x => $"- {Stamp(x.At)} change {x.Change}: approved{By(x.By)}.",
        ChangeRejected x => $"- {Stamp(x.At)} change {x.Change}: declined{By(x.By)}{Why(x.Reason)}",
        ChangeWithdrawn x => $"- {Stamp(x.At)} change {x.Change}: taken back by the plan's owner{Why(x.Why)}",
        _ => null,
    };

    private static string? OfPlan(PlanState state, PlanEvent e) => e switch
    {
        BranchChecked { Failed: { } check, Overtaken: false, TaskId.Length: > 0 } x =>
            $"The check '{check}' failed on the plan's branch after the merge of {(state.Tasks.FirstOrDefault(task => task.TaskId == x.TaskId) is { } task ? Name(task) : x.TaskId)}.{Twice(x.Rerun)}",
        BranchChecked { Failed: { } check, Overtaken: false } x => $"The check '{check}' failed on the plan's branch after it took in {state.Into}.{Twice(x.Rerun)}",
        LandingChecked x when x.Failed is not null || DidNotHold(x.Advised).Length > 0 =>
            $"{(x.Failed is { } check ? $"The check '{check}' failed for the landing at gate {x.Gate}.{Twice(x.Rerun)}" : "")}{DidNotHold(x.Advised, $" for the landing at gate {x.Gate}")}".TrimStart(),
        BranchRechecked x => $"The check '{x.Checks.FirstOrDefault(name => x.Advised?.Any(advised => advised.Check == name) != true) ?? x.Checks[0]}' was run again on asking{By(x.By)}{(x.Failed is { } check ? $", and '{check}' failed" : ", and passed")}.{Twice(x.Rerun)}{DidNotHold(x.Advised)}",
        CheckPassedUnchanged x => x.Said(),
        ChecksStopped x => $"{(x.Gate is { } gate ? $"The checks for the landing at gate {gate}" : $"The checks on the plan's branch after it took in {state.Into}")} {(x.Ended ? "ended and their result was dropped" : "were stopped")}: the branch moved from {Short(x.Commit)} to {Short(x.MovedTo)}.",
        BranchConflicted x => $"{state.Into} conflicted with the plan's branch in {string.Join(", ", x.Paths)}.",
        MendNotStarted x => $"Salon could not start its mend of the conflict: {OneLine(x.Why)}",
        TaskDropped { NeverBegan: true } x => $"Task {x.TaskId} never began.",
        TaskDropped x => $"Task {(state.Tasks.FirstOrDefault(task => task.TaskId == x.TaskId) is { } task ? Name(task) : x.TaskId)} ended unmerged.",
        TaskSentBack x => $"Task {(state.Tasks.FirstOrDefault(task => task.TaskId == x.TaskId) is { } task ? Name(task) : x.TaskId)} was sent back after it was merged{By(x.By)}: {OneLine(x.Note)}",
        LandingRevised x => $"The landing at gate {x.Gate} was sent back.",
        LandingRejected x => $"The landing at gate {x.Gate} was reverted.",
        LandingWithdrawn x => $"An approval of the landing at gate {x.Gate} was withdrawn.",
        ChangeRejected x => $"Change {x.Change} was declined.",
        ChangeWithdrawn x => $"Change {x.Change} was taken back by the plan's owner.",
        StepsStranded x => $"{(x.Steps.Count == 1 ? "Step" : "Steps")} {string.Join(", ", x.Steps)} could no longer be met: {x.After} {(x.Reason ?? StrandReason.Declined) switch
        {
            StrandReason.LandedWithoutLetter => "landed without the step they wait on",
            StrandReason.DraftEnded => "was drafted by a task that ended without landing it",
            StrandReason.Declined => "was declined",
            var other => throw new ArgumentOutOfRangeException(nameof(x), other, null),
        }}.",
        PlanBudgetRaised x => $"The budget was added to{(x.Desk ? " by the Desk" : "")}.",
        _ => null,
    };

    private static string Twice(CheckRerun? rerun) => rerun is null ? "" : $" It failed twice: the second run ran {rerun.Again()}.";

    /// <summary>A sentence, led by a space, for each advisory check that did not pass.</summary>
    private static string DidNotHold(IReadOnlyList<AdvisedCheck>? advised, string at = "") =>
        string.Concat((advised ?? []).Where(check => check.Outcome != AdvisedOutcome.Passed).Select(check =>
            $" The advisory check '{check.Check}' {(check.Outcome == AdvisedOutcome.TimedOut ? "timed out" : "failed")}{at}, which did not hold the gate.{Twice(check.Rerun)}"));

    private static void Section(StringBuilder sb, string title, IEnumerable<string> lines)
    {
        var all = lines.ToList();
        if (all.Count == 0)
        {
            return;
        }

        sb.Append($"## {title}\n\n");
        foreach (var line in all)
        {
            sb.Append(line).Append('\n');
        }

        sb.Append('\n');
    }

    private static string Short(string commit) => commit.Length > 12 ? commit[..12] : commit;

    private static string By(string who)=> who.Length > 0 ? $" by {who}" : "";

    private static string Why(string reason) =>
        OneLine(reason) is { Length: > 0 } said ? $": {said}{(".!?".Contains(said[^1]) ? "" : ".")}" : ".";

    private static string OneLine(string text) => Escalations.OneLine(text);

    private static string Number(long tokens) => tokens.ToString("N0", CultureInfo.InvariantCulture);

    private static string Stamp(DateTimeOffset? at) =>
        at?.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) ?? "";
}
