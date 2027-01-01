using System.Text.Json.Serialization;

namespace Salon.Core;

/// <summary>Something that happened to a plan, one line of its log.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(PlanApproved), "planApproved")]
[JsonDerivedType(typeof(TaskDispatched), "taskDispatched")]
[JsonDerivedType(typeof(TaskMerged), "taskMerged")]
[JsonDerivedType(typeof(TaskDropped), "taskDropped")]
[JsonDerivedType(typeof(TaskSentBack), "taskSentBack")]
[JsonDerivedType(typeof(BranchChecked), "branchChecked")]
[JsonDerivedType(typeof(BranchRechecked), "branchRechecked")]
[JsonDerivedType(typeof(CheckPassedUnchanged), "checkPassedUnchanged")]
[JsonDerivedType(typeof(BranchTookIn), "branchTookIn")]
[JsonDerivedType(typeof(BranchConflicted), "branchConflicted")]
[JsonDerivedType(typeof(MendNotStarted), "mendNotStarted")]
[JsonDerivedType(typeof(LandingChecked), "landingChecked")]
[JsonDerivedType(typeof(GateQuoted), "gateQuoted")]
[JsonDerivedType(typeof(GateAdded), "gateAdded")]
[JsonDerivedType(typeof(GateShown), "gateShown")]
[JsonDerivedType(typeof(ChoiceAnswered), "choiceAnswered")]
[JsonDerivedType(typeof(ChecksStopped), "checksStopped")]
[JsonDerivedType(typeof(ChecksBegun), "checksBegun")]
[JsonDerivedType(typeof(ChecksCutOff), "checksCutOff")]
[JsonDerivedType(typeof(ChecksHeld), "checksHeld")]
[JsonDerivedType(typeof(LandingApproved), "landingApproved")]
[JsonDerivedType(typeof(LandingSquashed), "landingSquashed")]
[JsonDerivedType(typeof(LandingMerged), "landingMerged")]
[JsonDerivedType(typeof(LandingWithdrawn), "landingWithdrawn")]
[JsonDerivedType(typeof(LandingRefused), "landingRefused")]
[JsonDerivedType(typeof(LandingRevised), "landingRevised")]
[JsonDerivedType(typeof(LandingRejected), "landingRejected")]
[JsonDerivedType(typeof(ChangeProposed), "changeProposed")]
[JsonDerivedType(typeof(ChangeApproved), "changeApproved")]
[JsonDerivedType(typeof(ChangeRejected), "changeRejected")]
[JsonDerivedType(typeof(ChangeWithdrawn), "changeWithdrawn")]
[JsonDerivedType(typeof(PlanDeclined), "planDeclined")]
[JsonDerivedType(typeof(StepsStranded), "stepsStranded")]
[JsonDerivedType(typeof(PlanBudgetRaised), "planBudgetRaised")]
[JsonDerivedType(typeof(EscalationPassed), "escalationPassed")]
[JsonDerivedType(typeof(StepMarkedDone), "stepMarkedDone")]
[JsonDerivedType(typeof(StepFailed), "stepFailed")]
[JsonDerivedType(typeof(StepDropped), "stepDropped")]
[JsonDerivedType(typeof(StepMended), "stepMended")]
[JsonDerivedType(typeof(ChangeAsked), "changeAsked")]
[JsonDerivedType(typeof(RequestsAnswered), "requestsAnswered")]
[JsonDerivedType(typeof(RequestDeclined), "requestDeclined")]
[JsonDerivedType(typeof(RequestUnanswered), "requestUnanswered")]
[JsonDerivedType(typeof(LandingLibraryLeft), "landingLibraryLeft")]
public abstract record PlanEvent
{
    public long Seq { get; init; }
    public DateTimeOffset At { get; init; }
}

/// <summary>What the person said of a human step or part that salon wrote into the plan's document in a commit of its own.</summary>
public abstract record StepWritten : PlanEvent
{
    public required string Step { get; init; }

    /// <summary>The branch it was committed on: the plan's while its last gate had not landed, else the repository's.</summary>
    public required string Branch { get; init; }

    /// <summary>The commit the branch was at before.</summary>
    public required string From { get; init; }

    /// <summary>The commit that holds it.</summary>
    public required string Commit { get; init; }
    public string By { get; init; } = "";

    /// <summary><c>command</c> or <c>page</c>.</summary>
    public string How { get; init; } = "";
    public string Note { get; init; } = "";
}

/// <summary>The person marked a human step or part done, and salon ticked it.</summary>
public sealed record StepMarkedDone : StepWritten;

/// <summary>The person gave up on a human step or part that had failed. The note says why.</summary>
public sealed record StepDropped : StepWritten;

/// <summary>The person said that a human step or part they tried did not work. Nothing is ticked and no branch moves.</summary>
public sealed record StepFailed : PlanEvent
{
    public required string Step { get; init; }

    /// <summary>What did not work, in the person's words.</summary>
    public required string Note { get; init; }
    public string By { get; init; } = "";

    /// <summary><c>command</c> or <c>page</c>.</summary>
    public string How { get; init; } = "";
}

/// <summary>A task that mends a failure of a step merged into the branch the plan lands into.</summary>
public sealed record StepMended : PlanEvent
{
    public required string Step { get; init; }

    /// <summary>The number of the <see cref="StepFailed"/> event that is mended.</summary>
    public required long Failure { get; init; }

    public required string Task { get; init; }

    /// <summary>The commit that brought the task's work into the branch.</summary>
    public required string Commit { get; init; }
}

/// <summary>A failure the person recorded of a step or part.</summary>
public sealed record StepFailure(string Letter, string Note, string By, string How, long Seq, DateTimeOffset At)
{
    /// <summary>A landing was reverted that took back what was tried, so the failure stands no more.</summary>
    public bool Reverted { get; init; }

    public string Said() =>
        $"failed{(By.Length > 0 ? $" by {By}" : "")}: {Escalations.OneLine(Note)}{(Reverted ? " (taken back by a reverted landing)" : "")}";
}

/// <summary>What the person marks done, failed or dropped of a plan: its human steps and parts.</summary>
public static class HumanSteps
{
    /// <summary>The step or part is the person's: marked so itself, or a part of a step that is.</summary>
    public static bool IsHuman(PlanDocument document, PlanStep step) =>
        step.Human || (step.Of is { } of && document.Find(of) is { Human: true });

    private static bool IsDropped(PlanDocument document, PlanStep step) =>
        step.Dropped || (step.Of is { } of && document.Find(of) is { Dropped: true });

    /// <summary>
    /// Whether what waits on a step may go on though its box is not ticked: it is a dropped human step or part, or a
    /// split step, whose box a dropped part leaves unticked, each of whose parts is ticked or is such a one.
    /// </summary>
    public static bool GivenUp(PlanDocument document, PlanStep step) =>
        (step.Dropped && IsHuman(document, step))
        || (document.PartsOf(step.Letter) is { Count: > 0 } parts
            && parts.All(part => part.Ticked || (part.Dropped && IsHuman(document, part))));

    /// <summary>
    /// The plan's document with what the person has ticked or dropped read so: what was marked or dropped, and, once
    /// the last gate has landed, each human one ticked or dropped in <paramref name="onInto"/>, the document as the
    /// repository's branch has it. A step whose parts are then all ticked is ticked.
    /// </summary>
    public static PlanDocument Ticked(PlanDocument document, PlanState state, PlanDocument? onInto = null)
    {
        var landed = HasLanded(document, state);
        PlanStep? OnInto(PlanStep step) => landed && IsHuman(document, step) ? onInto?.Find(step.Letter) : null;
        bool Said(PlanStep step, bool dropped) => state.Marked.Any(mark => mark.Letter == step.Letter && mark.Dropped == dropped);

        var steps = document.Steps.Select(step => step with
        {
            Ticked = step.Ticked || Said(step, dropped: false) || OnInto(step) is { Ticked: true },
            Dropped = step.Dropped || Said(step, dropped: true) || OnInto(step) is { Dropped: true },
        }).ToList();
        steps = [.. steps.Select(step => steps.Where(part => part.Of == step.Letter).ToList() is { Count: > 0 } parts
            ? step with { Ticked = step.Ticked || parts.All(part => part.Ticked) }
            : step)];
        return document with { Steps = steps };
    }

    /// <summary>The plan is approved and its last gate has landed, whatever still waits on the person.</summary>
    public static bool HasLanded(PlanDocument document, PlanState state) =>
        state.Approved && document.LastGate is { } last && state.Landed.Any(landed => landed.Gate == last.Letter);

    /// <summary>
    /// The approved human steps and parts that are neither ticked nor dropped, as written. A step with parts is
    /// named by its parts. <paramref name="document"/> is one <see cref="Ticked"/> gave.
    /// </summary>
    public static IReadOnlyList<PlanStep> Unticked(PlanDocument document, PlanState state) =>
    [
        .. document.Steps.Where(step =>
            document.PartsOf(step.Letter).Count == 0
            && IsHuman(document, step) && !step.Ticked && !IsDropped(document, step)
            && state.Steps.Any(approved => approved.Letter == (step.Of ?? step.Letter) && !approved.Dropped)),
    ];

    /// <summary>
    /// The failures that stand, at most one for a step or part: its latest, while it is neither ticked nor dropped
    /// and no reverted landing took it back. <paramref name="document"/> is one <see cref="Ticked"/> gave.
    /// </summary>
    public static IReadOnlyList<StepFailure> Standing(PlanDocument document, PlanState state) =>
    [
        .. state.Failures.GroupBy(failure => failure.Letter).Select(of => of.Last()).Where(failure =>
            !failure.Reverted && document.Find(failure.Letter) is { Ticked: false } step && !IsDropped(document, step)
            && !state.Steps.Any(approved => approved.Letter == (step.Of ?? step.Letter) && approved.Dropped)),
    ];

    /// <summary>
    /// The mend of a failure, or null where it has none. A mend is of one failure, so a step failed again has none.
    /// A mended failure still stands, but its step is no longer drawn as failed and is the person's to try again.
    /// </summary>
    public static StepMended? MendOf(PlanState state, StepFailure failure) =>
        state.StepMends.FirstOrDefault(mend => mend.Failure == failure.Seq);

    /// <summary>
    /// The commits of the work a step or part is there to try: the landing of each gate of its plan that it comes
    /// after, and the mend of its standing failure. A reverted landing is none of the state's.
    /// <paramref name="document"/> is one <see cref="Ticked"/> gave.
    /// </summary>
    public static IReadOnlyList<string> Work(PlanDocument document, PlanState state, string letter)
    {
        if (document.Find(letter) is not { } step)
        {
            return [];
        }

        var before = document.ComesAfter(step);
        var mend = Standing(document, state).FirstOrDefault(failure => failure.Letter == letter) is { } standing
            ? MendOf(state, standing)
            : null;
        return
        [
            .. state.Landed.Where(landed => before.Contains(landed.Gate)).Select(landed => landed.Commit)
                .Concat(mend is null ? [] : [mend.Commit])
                .Distinct(),
        ];
    }

    /// <summary>
    /// Why the step or part of that letter cannot be marked done, or null where its turn has come.
    /// <paramref name="document"/> is one <see cref="Ticked"/> gave, and <paramref name="met"/> says of anything
    /// outside the plan whether it is held.
    /// </summary>
    public static string? Refusal(PlanDocument document, PlanState state, string letter, Func<After, bool> met)
    {
        var address = $"{document.Address}{letter}";
        if (!state.Approved)
        {
            return $"{document.Address} is not approved.";
        }

        if (state.Declined is not null)
        {
            return $"{document.Address} is declined.";
        }

        if (document.Find(letter) is not { } step
            || !state.Steps.Any(approved => approved.Letter == (step.Of ?? step.Letter)))
        {
            return $"{address} is no step of the approved plan.";
        }

        if (!IsHuman(document, step))
        {
            return $"{address} is not the person's to do.";
        }

        if (IsDropped(document, step) || state.Steps.Any(approved => approved.Letter == (step.Of ?? step.Letter) && approved.Dropped))
        {
            return $"{address} is dropped.";
        }

        if (step.Ticked)
        {
            return $"{address} is done already.";
        }

        if (document.PartsOf(letter) is { Count: > 0 } parts)
        {
            var left = parts.Where(p => !p.Ticked && !p.Dropped).Select(p => $"{document.Address}{p.Letter}").ToList();
            return left.Count == 0
                ? $"{address} has parts, and none of them is left."
                : $"{address} has parts, and is marked done by them: {string.Join(", ", left)}.";
        }

        PlanStep[] held = step.Of is { } of && document.Find(of) is { } whole ? [step, whole] : [step];
        var undone = held.SelectMany(one =>
                document.WaitsOn(one).Where(before => document.Find(before) is not { } on || !PlanSchedule.Done(state, document, on, met)).Select(before => $"{document.Address}{before}")
                    .Concat(one.After.Where(after => after.Thing != document.Address && !met(after)).Select(after => $"{after.Thing}{after.Letter}")))
            .Distinct()
            .ToList();
        return undone.Count == 0 ? null : $"{address} comes after what is not done: {string.Join(", ", undone)}.";
    }
}

/// <summary>A step or part the person marked done or dropped, with the commit that holds it.</summary>
public sealed record MarkedStep(string Letter, string Commit)
{
    public bool Dropped { get; init; }
}

/// <summary>A step as the person approved it.</summary>
public sealed record ApprovedStep
{
    public required string Letter { get; init; }
    public string Text { get; init; } = "";

    /// <summary>What it comes after, each an address: a step of this or another plan, a plan, or a task.</summary>
    public IReadOnlyList<string> After { get; init; } = [];
    public bool Human { get; init; }
    public bool Spends { get; init; }
    public bool Gate { get; init; }
    public bool Planning { get; init; }
    public bool Dropped { get; init; }
    public bool Small { get; init; }
    public bool Large { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Choice { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? At { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Unawaited { get; init; }

    /// <summary>The lines beneath it that are read apart from its text, as <see cref="PlanStep.Beneath"/> gives them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Beneath { get; init; }

    /// <summary>It was ticked in the document when the plan was approved.</summary>
    public bool Ticked { get; init; }

    public static ApprovedStep Of(PlanStep step) => new()
    {
        Letter = step.Letter,
        Text = step.Text,
        After = [.. step.After.Select(a => a.ToString())],
        Human = step.Human,
        Spends = step.Spends,
        Gate = step.Gate,
        Planning = step.Planning,
        Dropped = step.Dropped,
        Small = step.Small,
        Large = step.Large,
        Choice = step.Choice,
        At = step.At,
        Unawaited = step.Unawaited,
        Beneath = step.Beneath.Count == 0 ? null : step.Beneath,
        Ticked = step.Ticked,
    };
}

/// <summary>The person approved the plan, and its branch was cut.</summary>
public sealed record PlanApproved : PlanEvent
{
    public required string Plan { get; init; }
    public required string Branch { get; init; }

    /// <summary>The plan's document, as a path from the top of the repository with forward slashes.</summary>
    public required string Document { get; init; }

    /// <summary>The commit the branch was cut at.</summary>
    public required string Base { get; init; }

    /// <summary>The branch the repository was on, which the plan lands in.</summary>
    public required string Into { get; init; }
    public required IReadOnlyList<ApprovedStep> Steps { get; init; }

    /// <summary>In weighted tokens.</summary>
    public required long Budget { get; init; }

    /// <summary>The paths the plan's tasks may write, as globs.</summary>
    public required IReadOnlyList<string> Territory { get; init; }
    public string By { get; init; } = "";
}

/// <summary>A task was started for steps of the plan, from the plan's branch.</summary>
public sealed record TaskDispatched : PlanEvent
{
    public required string TaskId { get; init; }
    public required string Address { get; init; }

    /// <summary>The steps it is for, as letters. None for a mend.</summary>
    public required IReadOnlyList<string> Steps { get; init; }

    /// <summary>For a mend of a merge that conflicted: the commit of the repository's branch it takes in.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Mend { get; init; }

    /// <summary>For a mend: the paths its branch began with the two sides in, between marks.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Marked { get; init; }

    /// <summary>
    /// For steps started on a plan's branch that lacked what the repository's branch held: when it last took that
    /// in. Null where it lacked nothing, or never took it in.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? TookInAt { get; init; }

    /// <summary>
    /// For the same: <see cref="PlanState.HeldSince"/> as the steps started. Null where the branch lacked nothing.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTimeOffset? HeldSince { get; init; }
}

/// <summary>A task's work was merged into the plan's branch and its steps ticked in the plan's document there.</summary>
public sealed record TaskMerged : PlanEvent
{
    public required string TaskId { get; init; }

    /// <summary>The commit the plan's branch was at once it held the task's work and the ticks.</summary>
    public required string Commit { get; init; }

    /// <summary>The parts of each step the task split, as the plan's document writes them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Parts { get; init; }
}

/// <summary>A task ended without its work being merged, or never began. Its steps are no one's again.</summary>
public sealed record TaskDropped : PlanEvent
{
    public required string TaskId { get; init; }
    public string Reason { get; init; } = "";

    /// <summary>Its start failed or was cut off, so no work was done for its steps.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool NeverBegan { get; init; }
}

/// <summary>
/// The person sent a task back after it was merged into the plan's branch. Nothing is unmerged: the note stands
/// until a mend of the branch started after it is merged.
/// </summary>
public sealed record TaskSentBack : PlanEvent
{
    public required string TaskId { get; init; }
    public required string Note { get; init; }
    public string By { get; init; } = "";
}

/// <summary>The plan's branch took in the branch the plan lands in. Its checks are owed until they are recorded.</summary>
public sealed record BranchTookIn : PlanEvent
{
    /// <summary>The commit of the repository's branch that was taken in.</summary>
    public required string From { get; init; }

    /// <summary>The commit the plan's branch was at once it held that.</summary>
    public required string Commit { get; init; }
}

/// <summary>
/// The repository's branch could not be taken in: the two conflict. No step of the plan starts until the plan's
/// branch holds that branch.
/// </summary>
public sealed record BranchConflicted : PlanEvent
{
    /// <summary>The commit the plan's branch was at.</summary>
    public required string Tip { get; init; }

    /// <summary>The commit of the repository's branch that conflicts with it.</summary>
    public required string From { get; init; }

    public required IReadOnlyList<string> Paths { get; init; }

    /// <summary>Those of <see cref="Paths"/> that are a submodule's pointer, which no mend can merge. A log written without them holds none.</summary>
    public IReadOnlyList<PointerConflict> Pointers { get; init; } = [];

    /// <summary>
    /// The landing was approved when this was found, and the approval stands until the mend of this conflict ends.
    /// A log written without it folds as it did: the conflict withdrew the approval.
    /// </summary>
    public bool ApprovalStands { get; init; }
}

/// <summary>
/// Salon tried to start its own mend of the conflict and the start failed. It tries again, and until a mend has run
/// the conflict waits on someone above the plan's tasks.
/// </summary>
public sealed record MendNotStarted : PlanEvent
{
    /// <summary>The commit of the repository's branch that conflicted.</summary>
    public required string From { get; init; }

    public required string Why { get; init; }
}

/// <summary>A check not run on a commit: it passed at an earlier one, and it ignores every path changed since.</summary>
/// <param name="From">The commit it was run and passed at.</param>
/// <param name="Changed">How many paths differ between the two commits.</param>
public sealed record CarriedCheck(string Check, string From, int Changed)
{
    /// <summary>The task whose own check step passed it at <see cref="From"/>; null where the plan's branch's checks did.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Task { get; init; }

    /// <summary>The check, the commit it passed at and the paths changed since, as salon says them.</summary>
    public string Said() => $"'{Check}' passed at {From[..Math.Min(12, From.Length)]}"
        + (Task is { } task ? $" in task {task}'s check step" : "")
        + $" ({Changed} {(Changed == 1 ? "path" : "paths")} changed since)";
}

/// <summary>What a run of a plan's checks carried to a commit or skipped there, and so did not run.</summary>
/// <param name="Checks">Those carried.</param>
/// <param name="NoneRan">Nothing was run on the commit: every check was carried or skipped, save advisory ones a landing left out. False of a landing that only left checks out.</param>
public sealed record CarriedRun(string Commit, IReadOnlyList<CarriedCheck> Checks, bool NoneRan)
{
    /// <summary><see cref="BranchChecked.Skipped"/>.</summary>
    public IReadOnlyList<string> Skipped { get; init; } = [];

    public bool Any => Checks.Count > 0 || Skipped.Count > 0;

    public static CarriedRun Of(BranchChecked x) =>
        new(x.Commit, x.Carried, x is { Failed: null, Passed.Count: 0 }) { Skipped = x.Skipped ?? [] };

    public static CarriedRun Of(LandingChecked x) =>
        new(x.Commit, x.Carried, x is { Failed: null, Passed.Count: 0, Advised: null } && (x.LeftOut is null || x.Carried.Count > 0 || x.Skipped is { Count: > 0 }))
        {
            Skipped = x.Skipped ?? [],
        };

    public string Said()
    {
        var there = NoneRan ? "" : ", not run there";
        string?[] parts =
        [
            NoneRan ? "No check was run there." : null,
            Checks.Count > 0 ? $"Carried{there}: {string.Join("; ", Checks.Select(check => check.Said()))}." : null,
            Skipped.Count > 0 ? $"Skipped{there}: {PlanChecksText.Skipped(Skipped)}." : null,
        ];
        return string.Join(" ", parts.OfType<string>());
    }
}

/// <summary>A check that failed and was run once more on the same commit: what each run said.</summary>
public sealed record CheckRerun
{
    public required string Check { get; init; }

    /// <summary>Why the first run was a fault; null where named tests failed.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Fault { get; init; }

    /// <summary>The tests run again alone; empty where the whole check was.</summary>
    public IReadOnlyList<string> Tests { get; init; } = [];

    /// <summary>What <see cref="CheckOutput.Kept"/> keeps of what the first run said.</summary>
    public required string First { get; init; }

    /// <summary>The same of the second.</summary>
    public required string Second { get; init; }

    /// <summary>Why the second run was a fault too, the first having been one; null otherwise. Recorded of a task's check.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? FaultAgain { get; init; }

    /// <summary>What the second run ran.</summary>
    public string Again() => Tests.Count == 0 ? "the whole check" : $"{string.Join(", ", Tests)} alone";
}

/// <summary>
/// A check on the plan's branch failed, then passed unchanged. It is recorded as the second run ends, so that it is
/// kept whatever becomes of the rest of the run; the run's own result counts the check as passed.
/// </summary>
public sealed record CheckPassedUnchanged : PlanEvent
{
    public required string Commit { get; init; }
    public required CheckRerun Rerun { get; init; }

    public string Said() =>
        $"The check '{Rerun.Check}' failed, then passed unchanged, at {PlanChecksText.Short(Commit)}: run again {(Rerun.Tests.Count == 0 ? "was" : "were")} {Rerun.Again()}"
        + (Rerun.Fault is { } fault ? $", the first run having been a fault ({fault})." : ".");
}

/// <summary>How an advisory check ended. None of these holds a landing.</summary>
public enum AdvisedOutcome
{
    Passed,
    Failed,
    TimedOut,
}

/// <summary>
/// One run of an advisory check (<see cref="SalonConfig.Advisory"/>). It alone says how the check stood: an advisory
/// check is in no record's passed or failed checks.
/// </summary>
/// <param name="Took">Its name, its exit code and how long it took.</param>
public sealed record AdvisedCheck(AdvisedOutcome Outcome, CheckTook Took)
{
    [JsonIgnore]
    public string Check => Took.Check;

    /// <summary>What <see cref="CheckOutput.Kept"/> keeps of what a check that did not pass said.</summary>
    public string Output { get; init; } = "";

    /// <summary><see cref="BranchChecked.Report"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FailureReport? Report { get; init; }

    /// <summary>The two runs of a check that was run again: it did not pass either time, or passed unchanged.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CheckRerun? Rerun { get; init; }

    /// <summary><see cref="BranchChecked.FailedTests"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? FailedTests { get; init; }
}

/// <summary>What the repository's checks said of the plan's branch after a merge, each run there, carried or skipped.</summary>
public sealed record BranchChecked : PlanEvent
{
    public required string Commit { get; init; }

    /// <summary>The task whose merge was checked; empty when the repository's branch was taken in.</summary>
    public string TaskId { get; init; } = "";

    /// <summary>The check that failed; null when none that ran did.</summary>
    public string? Failed { get; init; }

    /// <summary>The checks that were run on the commit and passed.</summary>
    public IReadOnlyList<string> Passed { get; init; } = [];

    /// <summary>The checks that were not run, being carried. A task's merge may carry checks too.</summary>
    public IReadOnlyList<CarriedCheck> Carried { get; init; } = [];

    /// <summary>
    /// The checks that were not run, being skipped: they read no path by which the commit differs from the repository's
    /// branch. A skip is no pass. Null where none was, and in a log written before it was recorded.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Skipped { get; init; }

    /// <summary><see cref="ChecksBegun.Kept"/>: each is among <see cref="Passed"/>, and was not run again for this result.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Kept { get; init; }

    /// <summary>What <see cref="CheckOutput.Kept"/> keeps of what the failed check said.</summary>
    public string Output { get; init; } = "";

    /// <summary>What the check's report says, made from all it printed; null where <see cref="FailureReport.Of"/> gives none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FailureReport? Report { get; init; }

    /// <summary>The first errors found in all the check said, a line each. Only logs written before <see cref="Report"/> have them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Errors { get; init; }

    /// <summary>The two runs of the failed check, where it was run again and failed again; null otherwise.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CheckRerun? Rerun { get; init; }

    /// <summary>The tests the failed check named as failed, in either run, read from all it printed; null where it named none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? FailedTests { get; init; }

    /// <summary>How each check that was run ended, and how long it took, the failed one among them. Null in a log written before it was recorded.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CheckTook>? Took { get; init; }

    /// <summary>
    /// The checks of a commit that came after this one had already been recorded, so this neither raises an
    /// escalation about the branch nor ends one: the newest commit checked says how the branch stands.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Overtaken { get; init; }
}

/// <summary>Which of the failed checks of a plan's branch.</summary>
public enum BranchFailure
{
    /// <summary><see cref="PlanState.TaskEscalation"/>.</summary>
    AfterTask,

    /// <summary><see cref="PlanState.TookInEscalation"/>.</summary>
    AfterTakingIn,

    /// <summary><see cref="PlanState.LandingEscalation"/>.</summary>
    ForLanding,
}

/// <summary>
/// The user had checks that failed run again, on the commit they failed at. It speaks only of a failure of that
/// kind and commit that still stands: passing ends it, failing replaces what it said.
/// </summary>
public sealed record BranchRechecked : PlanEvent
{
    /// <summary>The gate is not shown yet: the plan's owner is first given a turn.</summary>
    public bool Held { get; init; }

    public required BranchFailure Of { get; init; }
    public required string Commit { get; init; }

    /// <summary>The checks asked for: the one that had failed and those it left unrun, or every check, for a full run.</summary>
    public required IReadOnlyList<string> Checks { get; init; }

    /// <summary>
    /// Every check was run at the plan's branch tip, whether or not one had failed there: a failure raises the
    /// escalation of <see cref="Of"/> where none stood, and a pass ends it. No check was carried.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool All { get; init; }

    /// <summary>The task whose merge the checks of a full run were of; empty otherwise.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public string TaskId { get; init; } = "";

    /// <summary>The check that failed; null when all passed.</summary>
    public string? Failed { get; init; }

    /// <summary>The checks of those asked for that were run and passed.</summary>
    public IReadOnlyList<string> Passed { get; init; } = [];

    /// <summary><see cref="LandingChecked.Advised"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AdvisedCheck>? Advised { get; init; }

    /// <summary>What <see cref="CheckOutput.Kept"/> keeps of what the failed check said.</summary>
    public string Output { get; init; } = "";

    /// <summary><see cref="BranchChecked.Report"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FailureReport? Report { get; init; }

    /// <summary><see cref="BranchChecked.Errors"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Errors { get; init; }

    /// <summary><see cref="BranchChecked.Rerun"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CheckRerun? Rerun { get; init; }

    /// <summary><see cref="BranchChecked.FailedTests"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? FailedTests { get; init; }

    /// <summary><see cref="BranchChecked.Took"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CheckTook>? Took { get; init; }

    /// <summary>The gate a passing run of a landing's checks shows; null where it shows none, the plan's branch having moved or waiting on something else.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Gate { get; init; }

    /// <summary>A later commit's checks were recorded, so a pass after a taking in does not end what a task's checks said.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Overtaken { get; init; }

    public string By { get; init; } = "";
}

/// <summary>
/// What a gate quotes, taken from the commit its landing's checks passed on. It is recorded before the event that
/// shows the gate, so that a gate is never read as shown without it.
/// </summary>
public sealed record GateQuoted : PlanEvent
{
    public required string Gate { get; init; }

    public required string Commit { get; init; }

    public required IReadOnlyList<GateQuote> Quotes { get; init; }

    /// <summary>The unticked choices written <c>at</c> the gate, as the document at the commit has them.</summary>
    public IReadOnlyList<GateChoice> Choices { get; init; } = [];

    /// <summary>What the plan's owner found, in its own words.</summary>
    public IReadOnlyList<string> Findings { get; init; } = [];
}

/// <summary>A choice as a gate showed it.</summary>
/// <param name="Step">Its letter.</param>
/// <param name="Options">None for a choice of ticks.</param>
public sealed record GateChoice(string Step, string Title, IReadOnlyList<PlanOption> Options)
{
    /// <summary>The whole question, its title among it.</summary>
    public string Text { get; init; } = "";

    public string Why { get; init; } = "";

    /// <summary>The <c>Does:</c> lines of a choice of ticks.</summary>
    public IReadOnlyList<string> Does { get; init; } = [];

    /// <summary>
    /// What <see cref="Does"/> offers, each step as it stood when quoted. <see cref="Fits"/> leaves it out, so that
    /// an answer is kept when a named step changes or is ticked.
    /// </summary>
    public IReadOnlyList<PlanTick> Ticks { get; init; } = [];

    /// <summary>A choice as the plan's document writes it.</summary>
    public static GateChoice Of(PlanStep choice) => new(choice.Letter, choice.Title, choice.Options)
    {
        Text = choice.Text,
        Why = choice.Why ?? "",
        Does = [.. choice.Beneath.Where(line => line.StartsWith("Does:", StringComparison.Ordinal))],
    };

    /// <summary>
    /// Whether an answer given to this one still answers <paramref name="other"/>: the question and what may be
    /// picked are the same. Which option is recommended, and why, may differ.
    /// </summary>
    public bool Fits(GateChoice other) =>
        Step == other.Step && Text == other.Text && Does.SequenceEqual(other.Does)
        && Options.Select(o => o with { Recommended = false }).SequenceEqual(other.Options.Select(o => o with { Recommended = false }));
}

/// <summary>The person answered a choice, in place of what they had answered it before.</summary>
public sealed record ChoiceAnswered : PlanEvent
{
    /// <summary>The gate that asked it; null for a choice written away from a gate.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Gate { get; init; }

    /// <summary>The choice as it was when answered.</summary>
    public required GateChoice Choice { get; init; }

    /// <summary>The letter of the option taken; null where the answer is words alone.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Option { get; init; }

    /// <summary>The letters picked of a choice of ticks, none of them being an answer; null for any other choice.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Picked { get; init; }

    public string Words { get; init; } = "";
    public string By { get; init; } = "";

    /// <summary>The steps picked of a choice of ticks.</summary>
    [JsonIgnore]
    public IReadOnlyList<PlanTick> PickedTicks => [.. Choice.Ticks.Where(tick => Picked?.Contains(tick.Letter) == true)];

    /// <summary>The answer in one line.</summary>
    public string Said()
    {
        var words = string.Join(' ', Words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var taken = Picked is not null ? $"picked {(Picked.Count == 0 ? "none" : string.Join(", ", PickedTicks.Select(t => t.Name)))}"
            : Choice.Options.FirstOrDefault(o => o.Letter == Option) is { } option ? $"option {option.Letter}, \"{option.Label}\"" : "";
        return words.Length == 0 ? taken
            : taken.Length == 0 ? $"\"{words}\""
            : $"{taken}, in words \"{words}\"";
    }
}

/// <summary>
/// What the checks of a landing said of the plan's branch, each run there, carried or skipped, every step its gate
/// waits on being done. Passing, the gate is shown; failing, none is, and it is an escalation about the branch.
/// </summary>
public sealed record LandingChecked : PlanEvent
{
    /// <summary>The gate's letter.</summary>
    public required string Gate { get; init; }

    public required string Commit { get; init; }

    /// <summary>The check that failed; null when none that ran did.</summary>
    public string? Failed { get; init; }

    /// <summary>The gate is not shown yet: the plan's owner is first given a turn.</summary>
    public bool Held { get; init; }

    /// <summary>The checks that were run on the commit and passed.</summary>
    public IReadOnlyList<string> Passed { get; init; } = [];

    /// <summary>The advisory checks that were run on the commit, however they ended. Null where none was.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<AdvisedCheck>? Advised { get; init; }

    /// <summary>The advisory checks neither run, carried nor skipped, the landing having been approved already. Null where none was left out.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? LeftOut { get; init; }

    /// <summary>The checks that were not run, being carried.</summary>
    public IReadOnlyList<CarriedCheck> Carried { get; init; } = [];

    /// <summary><see cref="BranchChecked.Skipped"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Skipped { get; init; }

    /// <summary><see cref="ChecksBegun.Kept"/>: each is among <see cref="Passed"/> or <see cref="Advised"/>, and was not run again for this result.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Kept { get; init; }

    /// <summary>What <see cref="CheckOutput.Kept"/> keeps of what the failed check said.</summary>
    public string Output { get; init; } = "";

    /// <summary><see cref="BranchChecked.Report"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FailureReport? Report { get; init; }

    /// <summary><see cref="BranchChecked.Errors"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Errors { get; init; }

    /// <summary><see cref="BranchChecked.Rerun"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CheckRerun? Rerun { get; init; }

    /// <summary><see cref="BranchChecked.FailedTests"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? FailedTests { get; init; }

    /// <summary><see cref="BranchChecked.Took"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<CheckTook>? Took { get; init; }
}

/// <summary>
/// A run of checks on the plan's branch, for a landing or after a taking in, gave no result: the branch had left the
/// commit it checked. It says nothing of how either commit stands.
/// </summary>
public sealed record ChecksStopped : PlanEvent
{
    /// <summary>The landing's gate; null for the checks after a taking in.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Gate { get; init; }

    /// <summary>The commit that was being checked.</summary>
    public required string Commit { get; init; }

    /// <summary>The commit the plan's branch had moved to.</summary>
    public required string MovedTo { get; init; }

    /// <summary>The run had ended before the move was seen, and its result was dropped.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Ended { get; init; }
}

/// <summary>
/// The person approved the landing a gate showed. It stands while the repository's branch is taken in again and
/// the checks run, and ends when the landing is merged or one of those fails.
/// </summary>
public sealed record LandingApproved : PlanEvent
{
    public required string Gate { get; init; }

    /// <summary>The commit of the plan's branch the gate showed.</summary>
    public required string Commit { get; init; }
    public string By { get; init; } = "";
}

/// <summary>
/// The commits of a squashed landing were made, and no branch has moved for them yet. The landing is made once
/// <see cref="Commit"/> is behind the repository's branch.
/// </summary>
public sealed record LandingSquashed : PlanEvent
{
    public required string Gate { get; init; }

    /// <summary>The commit of the plan's branch that was approved, on which the stretch was written.</summary>
    public required string Approved { get; init; }

    /// <summary><see cref="LandingMerged.Stretch"/>.</summary>
    public required string Stretch { get; init; }

    /// <summary>The squash, whose one parent is <see cref="From"/>.</summary>
    public required string Commit { get; init; }

    /// <summary><see cref="LandingMerged.Join"/>.</summary>
    public required string Join { get; init; }

    public required string From { get; init; }

    /// <summary><see cref="LandingMerged.NotTicked"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? NotTicked { get; init; }
}

/// <summary>
/// A library's branch for the branch the plan landed into was not set to the pointer of its submodule. The landing
/// stays merged.
/// </summary>
public sealed record LandingLibraryLeft : PlanEvent
{
    /// <summary>The submodule's path.</summary>
    public required string Path { get; init; }

    /// <summary>The branch the plan landed into.</summary>
    public required string Branch { get; init; }

    public required string Reason { get; init; }
}

/// <summary>A landing was merged into the repository's branch, its gate ticked.</summary>
public sealed record LandingMerged : PlanEvent
{
    public required string Gate { get; init; }

    /// <summary>
    /// The commit of the repository's branch that holds the landing. Both branches were at it once it was merged; a
    /// squash leaves the plan's branch at <see cref="Join"/>.
    /// </summary>
    public required string Commit { get; init; }

    /// <summary>The commit the repository's branch was at before the merge; where the merge was found made already, the commit it was at then.</summary>
    public required string From { get; init; }

    /// <summary>For a squashed landing, the commit of the plan's branch whose files were squashed; null where it was merged.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Stretch { get; init; }

    /// <summary>
    /// For a squashed landing, the commit of the plan's branch whose parents are <see cref="Stretch"/> and then
    /// <see cref="Commit"/>; null where it was merged.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Join { get; init; }

    /// <summary>Why each step picked to be ticked in another plan was not; null where each was.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? NotTicked { get; init; }
}

/// <summary>An approved landing was not merged, and the person is to look again: the plan's branch is not what they approved.</summary>
public sealed record LandingWithdrawn : PlanEvent
{
    public required string Gate { get; init; }
    public string Reason { get; init; } = "";

    /// <summary>The gate stays shown, for the person to decide again.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Shown { get; init; }

    /// <summary>One of <see cref="AsksAgainWhy"/>, or <see cref="Reason"/> where that is plain already; null in an older log.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Why { get; init; }
}

/// <summary>
/// Why a gate asks again, one sentence with no commit and no command for each thing that clears an approval of its
/// landing. SAL-CN-10 lists them under "Why a gate asks again".
/// </summary>
public static class AsksAgainWhy
{
    public const string Unanswered = "A choice at the gate had no answer.";
    public const string MovedByHand = "The plan's branch was changed by hand after the approval.";
    public const string Ticked = "The gate was ticked on the plan's branch, and not by its landing.";
    public const string Unauthorised = "The plan holds work that its Specialist may no longer land.";
    public const string Withdrawn = "Salon withdrew the approval.";
    public const string LandingFailed = "The landing's checks failed.";
    public const string FailedAfterTask = "A check failed after a task was merged into the plan's branch.";
    public const string FailedAfterTakingIn = "A check failed after the repository's branch was taken in.";
    public const string FailedRerun = "All the checks were run again, and one failed.";
    public const string Merged = "A task was merged into the plan's branch.";
    public const string MarkedDone = "A step was marked done on the plan's branch.";
    public const string Dropped = "A step was dropped on the plan's branch.";
    public const string Changed = "A change to the plan that touches the gate was proposed.";
    public const string Conflicted = "The repository's branch conflicted with the plan's branch.";

    internal static string Of(PlanEvent cleared) => cleared switch
    {
        LandingWithdrawn x => x.Why ?? OfOlder(x),
        LandingChecked => LandingFailed,
        BranchRechecked => FailedRerun,
        BranchChecked { TaskId.Length: > 0 } => FailedAfterTask,
        BranchChecked => FailedAfterTakingIn,
        TaskMerged => Merged,
        StepDropped => Dropped,
        StepWritten => MarkedDone,
        ChangeProposed => Changed,
        BranchConflicted => Conflicted,
        _ => Withdrawn,
    };

    /// <summary>A record with no <see cref="LandingWithdrawn.Why"/> is told apart by the form of its reason.</summary>
    private static string OfOlder(LandingWithdrawn withdrawn)
    {
        var reason = withdrawn.Reason;
        bool Opens(string with) => reason.StartsWith(with, StringComparison.Ordinal);
        bool Holds(string part) => reason.Contains(part, StringComparison.Ordinal);

        return Opens("A choice has no answer") || Opens("Choices have no answer") ? Unanswered
            : Holds(" is at ") && Holds(", and what was approved is ") ? MovedByHand
            : Opens("Gate ") && Holds(" is ticked on ") ? Ticked
            : Opens("The mend of the conflict with ") ? reason
            : withdrawn.Shown ? Unauthorised
            : Withdrawn;
    }
}

/// <summary>An approval of a landing that was cleared by neither the person's own act nor its merge.</summary>
/// <param name="ApprovedAt">When the <see cref="LandingApproved"/> was.</param>
/// <param name="Why">What cleared it first, as <see cref="AsksAgainWhy"/> says it.</param>
public sealed record WithdrawnApproval(string Gate, DateTimeOffset ApprovedAt, string Why)
{
    /// <summary>The words the page and <c>salon plan show</c> say.</summary>
    /// <param name="when">How the reader writes a time.</param>
    public string Said(Func<DateTimeOffset, string> when) => $"Gate {Gate} was approved {when(ApprovedAt)}, and that approval was withdrawn. {Why}";
}

/// <summary>
/// The merge of an approved landing was refused by the checkout. The approval stands, and the merge is made once
/// the folder no longer holds the changes in the way.
/// </summary>
public sealed record LandingRefused : PlanEvent
{
    public required string Gate { get; init; }

    /// <summary>What refused it, in a line.</summary>
    public string Reason { get; init; } = "";

    /// <summary>The paths of the folder's uncommitted changes that the landing also changes; empty where none could be named.</summary>
    public IReadOnlyList<string> Paths { get; init; } = [];
}

/// <summary>
/// The person sent the landing a gate showed back with a note. The work is kept, and the gate is shown again once
/// a mend is merged into the plan's branch.
/// </summary>
public sealed record LandingRevised : PlanEvent
{
    public required string Gate { get; init; }

    /// <summary>The commit of the plan's branch the gate showed.</summary>
    public required string Commit { get; init; }
    public required string Note { get; init; }
    public string By { get; init; } = "";

    /// <summary>The id of the Desk's draft this was sent from; null where the person sent it from the page or the command line.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Draft { get; init; }

    /// <summary>Where it was sent from a draft, whether the note differs from the draft's text (<see cref="DraftActs.Differs"/>).</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Edited { get; init; }
}

/// <summary>
/// The person rejected the landing a gate showed. The plan's branch was tagged where it stood and set back to the
/// repository's branch, and nothing of the plan starts or lands while that stands.
/// </summary>
public sealed record LandingRejected : PlanEvent
{
    public required string Gate { get; init; }

    /// <summary>The commit the plan's branch was at.</summary>
    public required string Commit { get; init; }

    /// <summary>The tag put on that commit.</summary>
    public required string Tag { get; init; }

    /// <summary>The commit of the repository's branch the plan's branch was set back to.</summary>
    public required string To { get; init; }
    public string Reason { get; init; } = "";
    public string By { get; init; } = "";
}

/// <summary>
/// The plan's owner proposed a change to the plan, which waits on the person. It takes the place of one that
/// waited. The steps it changes, and those its change of territory is for, do not start while it waits.
/// </summary>
public sealed record ChangeProposed : PlanEvent
{
    /// <summary>The change's number, counted from 1 for the plan.</summary>
    public required int Change { get; init; }

    /// <summary>The step lines proposed, as the plan's document writes a step.</summary>
    public required string Lines { get; init; }

    /// <summary>The territory proposed; null where it is not changed.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Territory { get; init; }

    /// <summary>The weighted tokens to add to the plan's budget.</summary>
    public long Budget { get; init; }

    /// <summary>The number, in the owner's conversation, of the ask it came from; zero where it came from none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public long Ask { get; init; }

    public string Why { get; init; } = "";

    /// <summary>The letters of the approved steps it changes.</summary>
    public IReadOnlyList<string> Touches { get; init; } = [];

    /// <summary>The letters of the steps that what it adds to the territory is for.</summary>
    public IReadOnlyList<string> For { get; init; } = [];

    /// <summary>How the plan would differ from what was approved, each difference a line.</summary>
    public IReadOnlyList<string> Difference { get; init; } = [];

    /// <summary>The numbers of the Specialists' requests it answers.</summary>
    public IReadOnlyList<int> Requests { get; init; } = [];
}

/// <summary>A Specialist asked the plan's owner for a change.</summary>
public sealed record ChangeAsked : PlanEvent
{
    /// <summary>Counted from one within the plan.</summary>
    public required int Request { get; init; }

    public required string Specialist { get; init; }

    public required string Words { get; init; }
}

/// <summary>
/// A change was put to the user that answers these requests. A log written before <see cref="ChangeProposed.Requests"/>
/// holds this after the change; none is written now.
/// </summary>
public sealed record RequestsAnswered : PlanEvent
{
    public required IReadOnlyList<int> Requests { get; init; }

    public required int Change { get; init; }
}

/// <summary>The plan's owner declined a request.</summary>
public sealed record RequestDeclined : PlanEvent
{
    public required int Request { get; init; }

    public required string Why { get; init; }
}

/// <summary>No answer is coming to a request.</summary>
public sealed record RequestUnanswered : PlanEvent
{
    public required int Request { get; init; }

    /// <summary>The plan ended; otherwise its owner's turns on the request did with nothing done about it.</summary>
    public bool Ended { get; init; }
}

/// <summary>The person approved a change, and it was written into the plan's document on the plan's branch.</summary>
public sealed record ChangeApproved : PlanEvent
{
    public required int Change { get; init; }

    /// <summary>The plan's steps as they are approved now.</summary>
    public required IReadOnlyList<ApprovedStep> Steps { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Territory { get; init; }

    public long Budget { get; init; }

    /// <summary>The commit the plan's branch was at once its document held the change.</summary>
    public required string Commit { get; init; }
    public string By { get; init; } = "";
}

/// <summary>The plan's owner took back a change that waited on the person. The plan stays as approved.</summary>
public sealed record ChangeWithdrawn : PlanEvent
{
    public required int Change { get; init; }
    public string Why { get; init; } = "";
}

/// <summary>A change its owner took back, and why.</summary>
public sealed record ChangeWithdrawal(int Number, string Why);

/// <summary>The person rejected a change. The plan stays as approved.</summary>
public sealed record ChangeRejected : PlanEvent
{
    public required int Change { get; init; }
    public string Reason { get; init; } = "";
    public string By { get; init; } = "";
}

/// <summary>The person declined the plan, which ends it: nothing of it starts, is taken in or lands again.</summary>
public sealed record PlanDeclined : PlanEvent
{
    public string By { get; init; } = "";
    public string Reason { get; init; } = "";

    /// <summary>The commit the plan's branch was at.</summary>
    public required string Commit { get; init; }

    /// <summary>The tag put on that commit.</summary>
    public required string Tag { get; init; }
}

/// <summary>
/// Steps of the plan can no longer be met: the plan they come after will not land what they wait on, for
/// the <see cref="Reason"/>. An escalation of those steps.
/// </summary>
public sealed record StepsStranded : PlanEvent
{
    /// <summary>The steps' letters.</summary>
    public required IReadOnlyList<string> Steps { get; init; }

    /// <summary>The address of the plan they come after.</summary>
    public required string After { get; init; }

    /// <summary>Why the steps are stranded. An event written before the reason was recorded has none, and reads as declined.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public StrandReason? Reason { get; init; }
}

/// <summary>Why a step waits on what will never land.</summary>
public enum StrandReason
{
    /// <summary>The plan was declined before it landed what the step waits on.</summary>
    Declined,

    /// <summary>The plan's document landed without the step's letter that another step waits on.</summary>
    LandedWithoutLetter,

    /// <summary>The task drafting the plan ended without landing its document.</summary>
    DraftEnded,
}

/// <summary>The plan's budget was added to: by the person, or once by the repository's Desk.</summary>
public sealed record PlanBudgetRaised : PlanEvent
{
    public required long Tokens { get; init; }
    public string By { get; init; } = "";

    /// <summary>The Desk added it, which it may do once for a plan.</summary>
    public bool Desk { get; init; }
}

/// <summary>An escalation of the plan went from one agent to the one above it.</summary>
public sealed record EscalationPassed : PlanEvent
{
    public required string Key { get; init; }
    public string About { get; init; } = "";

    /// <summary>What the escalation was, as its owner was told of it.</summary>
    public string Text { get; init; } = "";

    public required string From { get; init; }
    public string Line { get; init; } = "";
    public string How { get; init; } = Escalations.Said;

    /// <summary><see cref="Escalations.Specialist"/> where the plan's owner passed it to a Specialist; else empty.</summary>
    public string To { get; init; } = "";

    /// <summary>What the agent named it. Empty where it gave none, as in every log written before titles.</summary>
    public string Title { get; init; } = "";

    public SuggestedAct? Suggestion { get; init; }
}

/// <summary>A task of a plan, as the plan's log has it.</summary>
public sealed record PlanTask(string TaskId, string Address, IReadOnlyList<string> Steps)
{
    /// <summary>The commit of the plan's branch that holds its work; null until it is merged.</summary>
    public string? Merged { get; init; }

    /// <summary>The parts of each step it split, as its merge left them in the plan's document.</summary>
    public IReadOnlyList<string> Parts { get; init; } = [];

    public bool Dropped { get; init; }

    /// <summary>It was dropped before it began.</summary>
    public bool NeverBegan { get; init; }

    /// <summary>The commit of the repository's branch it mends the merge of; null for a task of steps.</summary>
    public string? Mend { get; init; }

    /// <summary>The paths a mend's branch began with marks in.</summary>
    public IReadOnlyList<string> Marked { get; init; } = [];

    /// <summary><see cref="TaskDispatched.HeldSince"/>.</summary>
    public DateTimeOffset? HeldSince { get; init; }

    /// <summary>Its work was set back by a rejected landing: its steps are no one's again.</summary>
    public bool Discarded { get; init; }

    /// <summary>It was merged or dropped when the last landing was merged, so a later rejection leaves it alone.</summary>
    public bool Landed { get; init; }

    /// <summary>Where in the plan's log it was started.</summary>
    public long Started { get; init; }
}

/// <summary>The person's note on a merged task they sent back.</summary>
/// <param name="Seq">Where in the plan's log it was sent back.</param>
public sealed record TaskNote(string TaskId, string Note, string By, long Seq);

/// <summary>A change to a plan that waits on the person.</summary>
public sealed record PlanChange(int Number, string Lines, IReadOnlyList<string>? Territory, long Budget, string Why, IReadOnlyList<string> Touches, IReadOnlyList<string> Difference)
{
    /// <summary>The change that waited when this one was proposed, and no longer does; null where none did.</summary>
    public int? Replaces { get; init; }

    /// <summary><see cref="ChangeProposed.For"/>.</summary>
    public IReadOnlyList<string> For { get; init; } = [];

    /// <summary><see cref="ChangeProposed.Ask"/>.</summary>
    public long Ask { get; init; }

    /// <summary>When it was proposed.</summary>
    public DateTimeOffset Put { get; init; }

    /// <summary>Whether a step, by its letter and not a part's, may not start while the change waits.</summary>
    public bool Holds(string letter) => Holds(Touches, For, letter);

    /// <summary>The same of what a change not yet put touches and is for.</summary>
    public static bool Holds(IReadOnlyList<string> touches, IReadOnlyList<string> named, string letter) =>
        touches.Contains(letter) || named.Any(one => (StepLetters.StepOf(one) ?? one) == letter);
}

/// <summary>What the person decided of a change.</summary>
public sealed record ChangeDecision(int Number, bool Approved, string Reason);

/// <summary>How a change that waits no more ended.</summary>
public enum ChangeOutcomeKind
{
    Approved,
    Declined,
    TakenBack,
    Replaced,
}

/// <summary>A change that waits no more, and how it ended.</summary>
/// <param name="Put">When it was proposed.</param>
/// <param name="Ask"><see cref="ChangeProposed.Ask"/>.</param>
/// <param name="Ended">When it was decided, taken back or replaced.</param>
public sealed record PastChange(int Number, DateTimeOffset Put, long Ask, ChangeOutcomeKind Outcome, DateTimeOffset Ended)
{
    /// <summary>The person's reason for declining it, or its owner's for taking it back; empty where there is none.</summary>
    public string Reason { get; init; } = "";

    /// <summary>The number of the change that took its place; null where none did.</summary>
    public int? ReplacedBy { get; init; }
}

/// <summary>
/// Why the plan's branch waits on a mend, or on a merge by hand: the repository's branch conflicts with it.
/// </summary>
public sealed record BranchConflict(string Tip, string From, IReadOnlyList<string> Paths)
{
    /// <summary><see cref="BranchConflicted.Pointers"/>.</summary>
    public IReadOnlyList<PointerConflict> Pointers { get; init; } = [];

    /// <summary>A library lacked a commit, which a fetch into it mends without either branch moving.</summary>
    public bool AwaitsFetch => Pointers.Any(pointer => pointer.Lacks is { Count: > 0 });

    /// <summary>
    /// The first failed start of salon's own mend, kept as the repository's branch moves so that it is one matter
    /// throughout. Null where none failed since a mend last ran.
    /// </summary>
    public MendNotStarted? NotStarted { get; init; }
}

/// <summary>
/// A submodule's pointer among the files of a conflict, with the id it holds on each side: <see cref="Ours"/> on the
/// branch merged into, <see cref="Theirs"/> on the one merged. Null where that side has no submodule at the path.
/// </summary>
public sealed record PointerConflict(string Path, string? Ours, string? Theirs)
{
    /// <summary>
    /// The folder of the library behind the submodule, where it was opted in as the conflict was found; null otherwise,
    /// as in a log written before this was recorded.
    /// </summary>
    public string? Library { get; init; }

    /// <summary>
    /// Why salon did not merge the two commits in <see cref="Library"/>, where the reason is not that their files
    /// conflict: the commits the library lacked, or none where the merge bases record different pointers. Null otherwise,
    /// as in a log written before this was recorded.
    /// </summary>
    public IReadOnlyList<string>? Lacks { get; init; }

    /// <summary>What is told of a conflict that holds pointers, which only a person merges.</summary>
    public static string Told(IReadOnlyList<PointerConflict> pointers, string ours, string theirs)
    {
        static string On(string? commit, string branch) => commit is null ? $"no pointer on {branch}" : $"commit {commit} on {branch}";
        var named = string.Join("; ", pointers.Select(p => $"`{p.Path}` has {On(p.Ours, ours)} and {On(p.Theirs, theirs)}"));
        var two = pointers.Where(p => p is { Ours: not null, Theirs: not null }).ToList();
        var listed = two.Where(p => p.Library is not null).ToList();
        var others = two.Where(p => p.Library is null).ToList();
        var one = pointers.Any(p => p.Ours is null || p.Theirs is null);

        var steps = new List<string>();
        foreach (var p in listed)
        {
            if (p.Lacks is { Count: > 0 } lacks)
            {
                steps.Add($"The library of `{p.Path}` lacks commit {string.Join(" and ", lacks)}, so salon did not merge: fetch into the library's folder, `{p.Library}`, first. "
                    + "Salon merges the two commits itself once the folder has what it lacked, so the fetch may be all that is needed: retry a task then, and a plan's branch is tried again by itself. "
                    + "Where they conflict there, merge them by hand as follows.");
            }
            else if (p.Lacks is not null)
            {
                steps.Add($"The merge bases record different commits of `{p.Path}`, so which side moved it cannot be told, and salon did not merge.");
            }

            steps.Add($"Merge the two commits of `{p.Path}` in its library, listed at `{p.Library}`, on a branch of your own there. "
                + "Name them by their ids, as no branch there may show them. Nothing needs to be pushed.");
        }

        if (listed.Count > 0)
        {
            steps.Add("Where one commit already holds the other, git makes no merge: take the one that holds what both sides meant.");
        }

        if (others.Count > 0)
        {
            var of = listed.Count > 0 ? $"For {string.Join(" and ", others.Select(p => $"`{p.Path}`"))}: merge" : "Merge";
            steps.Add($"{of} the two commits in the library's repository, push, and fetch into the submodule here. Where one commit already holds the other, it is that merge. "
                + "A submodule that was never initialised needs `git submodule update --init <path>` first.");
        }

        steps.Add(two.Count > 0 ? "Then merge the branches here by hand, with the pointer at the library's merge." : "Merge the branches here by hand.");
        if (listed.Count > 0)
        {
            steps.Add($"`git update-index --cacheinfo 160000,<the library's merge>,<path>` puts the pointer of {string.Join(" and ", listed.Select(p => $"`{p.Path}`"))} there, "
                + "also where the submodule here has neither commit.");
        }

        return $"git could not merge a submodule's pointer: {named}. {string.Join(" ", steps)}{(one ? " Where a side has no pointer, choose in that merge what the path holds." : "")}";
    }

    /// <summary>
    /// <see cref="Told"/> of a plan's conflict, with the direction of the merge by hand: the other way round lands the
    /// plan's work without its gate. A task's escalation says its own direction.
    /// </summary>
    public static string ToldOfPlan(IReadOnlyList<PointerConflict> pointers, string branch, string into) =>
        $"{Told(pointers, branch, into)} That merge is of {into} into {branch}, in one merge commit, and not of {branch} into {into}, which would land the plan's work without its gate.";
}

/// <summary>A landing whose gate is shown: the plan's branch as it stood, having passed the landing's checks.</summary>
public sealed record PlanLanding(string Gate, string Commit);

/// <summary>Why an approved landing was not merged: the checkout refused it, and these paths of its changes stand in the way.</summary>
public sealed record LandingRefusal(string Gate, string Reason, IReadOnlyList<string> Paths)
{
    /// <summary>What clears it, as the person is told: where no path could be named, the reason itself.</summary>
    public string Clears => Paths.Count > 0
        ? $"Commit, stash or discard {string.Join(", ", Paths)} in the folder, and salon merges by itself."
        : $"{Reason}{(Reason.EndsWith('.') ? "" : ".")} Salon tries again when a branch moves.";
}

/// <summary>A landing sent back, with the person's note.</summary>
public sealed record LandingRevision(string Gate, string Commit, string Note, string By);

/// <summary>A landing rejected: where the plan's branch stood, the tag on that, and the commit it was set back to.</summary>
public sealed record LandingRejection(string Gate, string Commit, string Tag, string To, string Reason, string By);

/// <summary>How a plan was declined.</summary>
public sealed record PlanDecline(string By, string Reason, string Commit, string Tag);

/// <summary>A step that can no longer be met, the plan it comes after and why.</summary>
public sealed record StrandedStep(string Letter, string After, StrandReason Reason = StrandReason.Declined);

/// <summary>Why the plan's branch waits on someone: its checks failed after a merge.</summary>
public sealed record BranchEscalation(string Commit, string TaskId, string Check, string Output)
{
    /// <summary><see cref="BranchChecked.Report"/>.</summary>
    public FailureReport? Report { get; init; }

    /// <summary><see cref="BranchChecked.Errors"/>.</summary>
    public string? Errors { get; init; }

    /// <summary><see cref="BranchChecked.Rerun"/>.</summary>
    public CheckRerun? Rerun { get; init; }
}

/// <summary>A mend of the plan's branch as it was merged: when, and the commit each check that then failed had failed at.</summary>
public sealed record MendMerged(string TaskId, DateTimeOffset At, string? Task, string? TookIn, string? Landing);

/// <summary>The state of a plan, rebuilt by folding its log in order.</summary>
public sealed record PlanState
{
    public static PlanState Initial { get; } = new();

    public string? Plan { get; init; }
    public string? Branch { get; init; }
    public string? Document { get; init; }
    public string? Base { get; init; }
    public string? Into { get; init; }
    public IReadOnlyList<ApprovedStep> Steps { get; init; } = [];

    /// <summary>Every task started for the plan, in the order started.</summary>
    public IReadOnlyList<PlanTask> Tasks { get; init; } = [];

    /// <summary>The commits of the plan's branch the checks were run on.</summary>
    public IReadOnlyList<string> Checked { get; init; } = [];

    /// <summary>Every check of the plan's branch that failed, then passed unchanged, in the order recorded.</summary>
    public IReadOnlyList<CheckPassedUnchanged> PassedUnchanged { get; init; } = [];

    /// <summary>What the last landing's checks of each commit carried or skipped; a commit where they did neither is not here.</summary>
    public IReadOnlyList<CarriedRun> LandingCarried { get; init; } = [];

    /// <summary>The same of the checks after a taking in.</summary>
    public IReadOnlyList<CarriedRun> TookInCarried { get; init; } = [];

    /// <summary>The same of the checks after a task's merge.</summary>
    public IReadOnlyList<CarriedRun> TaskCarried { get; init; } = [];

    /// <summary>What the checks of that kind carried to a commit or skipped there; null where neither.</summary>
    public CarriedRun? CarriedAt(BranchFailure of, string commit) => of switch
    {
        BranchFailure.AfterTask => TaskCarried.FirstOrDefault(run => run.Commit == commit),
        BranchFailure.ForLanding => LandingCarried.FirstOrDefault(run => run.Commit == commit),
        BranchFailure.AfterTakingIn => TookInCarried.FirstOrDefault(run => run.Commit == commit),
        _ => null,
    };

    private IReadOnlyList<LeftOutRun> LandingLeftOut { get; init; } = [];

    /// <summary>The advisory checks a landing's checks left out at a commit, and nothing has run there since.</summary>
    public IReadOnlyList<string> LeftOutAt(string commit) => LandingLeftOut.FirstOrDefault(run => run.Commit == commit)?.Checks ?? [];

    private IReadOnlyList<LeftOutRun> WithLeftOut(string commit, IEnumerable<string> checks) =>
        checks.ToList() is { Count: > 0 } names ? [.. LandingLeftOut.Where(run => run.Commit != commit), new LeftOutRun(commit, names)]
        : [.. LandingLeftOut.Where(run => run.Commit != commit)];

    private sealed record LeftOutRun(string Commit, IReadOnlyList<string> Checks);

    private static IReadOnlyList<CarriedRun> WithRun(IReadOnlyList<CarriedRun> runs, CarriedRun made) =>
        made.Any ? [.. runs.Where(run => run.Commit != made.Commit), made]
        : [.. runs.Where(run => run.Commit != made.Commit)];

    // What a full run ran at the commit is carried or skipped there no more: all of it, unless the run failed before
    // reaching some. A recheck of failed checks runs none that was carried or skipped, so it changes nothing here.
    private static IReadOnlyList<CarriedRun> WithoutRan(IReadOnlyList<CarriedRun> runs, BranchRechecked x)
    {
        bool Ran(string check) => x.Failed is null || x.Failed == check || x.Passed.Contains(check) || x.Advised?.Any(advised => advised.Check == check) == true;
        return [.. runs
            .Select(run => run.Commit != x.Commit ? run
                : run with { Checks = [.. run.Checks.Where(c => !Ran(c.Check))], Skipped = [.. run.Skipped.Where(name => !Ran(name))], NoneRan = false })
            .Where(run => run.Any)];
    }

    /// <summary>What the checks of a task's merge left; null when they last passed or were never run.</summary>
    public BranchEscalation? TaskEscalation { get; init; }

    /// <summary>
    /// What the checks of taking the repository's branch in left, with no task. Only such checks end or replace
    /// it: a task's checks may be fewer.
    /// </summary>
    public BranchEscalation? TookInEscalation { get; init; }

    /// <summary>What a landing's checks left when they last failed; null once they pass.</summary>
    public BranchEscalation? LandingEscalation { get; init; }

    /// <summary>An escalation about the branch, that of taking in first and a task's last; null when there is none.</summary>
    public BranchEscalation? Escalation => TookInEscalation ?? LandingEscalation ?? TaskEscalation;

    /// <summary>
    /// The landing that waits on the person; null when no gate is shown. It is of the commit it names: a branch
    /// moved by hand since is not seen here.
    /// </summary>
    public PlanLanding? Landing { get; init; }

    /// <summary>
    /// The landing the person approved and that is not yet merged, with the commit of the plan's branch the
    /// approval is for: the one the gate showed, or what salon's taking in of the repository's branch has left
    /// since. Null when none is.
    /// </summary>
    public PlanLanding? Approving { get; init; }

    /// <summary>When the last <see cref="LandingApproved"/> was. A commit that <see cref="Approving"/> is carried to leaves it.</summary>
    public DateTimeOffset ApprovingAt { get; init; }

    /// <summary>
    /// The approval that was withdrawn, as what cleared it first says; null once the gate is approved again, sent
    /// back, reverted or landed, or the plan is declined.
    /// </summary>
    public WithdrawnApproval? AsksAgain { get; init; }

    /// <summary>The commits of the last squashed landing that was made and not yet recorded as merged.</summary>
    public LandingSquashed? Squashing { get; init; }

    /// <summary>
    /// Why the landing approved was not merged, while the checkout refuses it. It ends with the approval, and with
    /// a taking in, which changes the landing.
    /// </summary>
    public LandingRefusal? Refusal { get; init; }

    /// <summary>The landing the person sent back, until a task is merged into the plan's branch; null when none is.</summary>
    public LandingRevision? Revising { get; init; }

    /// <summary>Every landing the person sent back or reverted, kept once <see cref="Revising"/> or <see cref="Rejected"/> is cleared.</summary>
    public IReadOnlyList<PlanLanding> LandingsSentBack { get; init; } = [];

    /// <summary>The merged tasks the person sent back, each until a mend of the branch started after it is merged.</summary>
    public IReadOnlyList<TaskNote> SentBack { get; init; } = [];

    /// <summary>The landing the person rejected, which holds the plan; null when none is.</summary>
    public LandingRejection? Rejected { get; init; }

    /// <summary>The changes Specialists asked the plan's owner for, in the order asked.</summary>
    public IReadOnlyList<PlanRequest> Requests { get; init; } = [];

    /// <summary>What became of <see cref="Requests"/>, in the order it happened.</summary>
    public IReadOnlyList<RequestOutcome> Outcomes { get; init; } = [];

    /// <summary>The change that waits on the person; null when none does.</summary>
    public PlanChange? Change { get; init; }

    /// <summary>The number of the last change proposed. Zero while none was.</summary>
    public int Changes { get; init; }

    /// <summary>The <see cref="ChangeProposed.Ask"/> of the last change that came from an ask; zero where none did.</summary>
    public long LastAsk { get; init; }

    /// <summary>Every change its owner took back, in the order taken back.</summary>
    public IReadOnlyList<ChangeWithdrawal> Withdrawn { get; init; } = [];

    /// <summary>The last change proposed, where its owner took it back; null otherwise.</summary>
    public ChangeWithdrawal? TakenBack => Withdrawn.LastOrDefault(taken => taken.Number == Changes);

    /// <summary>Every change the person decided, in the order decided.</summary>
    public IReadOnlyList<ChangeDecision> Decided { get; init; } = [];

    /// <summary>Every change that waits no more, in the order ended.</summary>
    public IReadOnlyList<PastChange> PastChanges { get; init; } = [];

    /// <summary>The steps and parts the person marked done or dropped, in the order they did.</summary>
    public IReadOnlyList<MarkedStep> Marked { get; init; } = [];

    /// <summary>How many of <see cref="Marked"/> had been made when the last landing was merged.</summary>
    public int LandedMarks { get; init; }

    /// <summary>The number of the event that recorded the last landing merged. Zero while none was.</summary>
    public long LandedSeq { get; init; }

    /// <summary>When the last landing merged was recorded, whichever its gate; null while none was.</summary>
    public DateTimeOffset? LandedAt { get; init; }

    /// <summary>When the plan was declined; null while it is not.</summary>
    public DateTimeOffset? DeclinedAt { get; init; }

    /// <summary>Every failure the person recorded of a step or part, in the order made.</summary>
    public IReadOnlyList<StepFailure> Failures { get; init; } = [];

    /// <summary>The failures of steps that a merged task mended. They are no escalations any more.</summary>
    public IReadOnlyList<StepMended> StepMends { get; init; } = [];

    /// <summary>The record from which the landing has waited on the person, shown at its gate or approved and refused.</summary>
    public long LandingSince { get; init; }

    private (PlanLanding Landing, bool Refused)? LandingWait =>
        Approving is { } approved ? Refusal?.Gate == approved.Gate ? (approved, true) : null
        : Landing is { } shown ? (shown, false)
        : null;

    /// <summary>How the plan was declined; null while it is not.</summary>
    public PlanDecline? Declined { get; init; }

    /// <summary>The steps that can no longer be met, each with the declined plan it comes after.</summary>
    public IReadOnlyList<StrandedStep> Stranded { get; init; } = [];

    /// <summary>Why each step of another plan picked at a landing was not ticked.</summary>
    public IReadOnlyList<string> NotTicked { get; init; } = [];

    /// <summary>The landings merged, each with the commit the repository's branch was left at.</summary>
    public IReadOnlyList<PlanLanding> Landed { get; init; } = [];

    /// <summary>
    /// Whether the plan has landed what <paramref name="after"/> names: a step ticked when it was approved, or one that
    /// a landed gate carries in <paramref name="document"/>. A tick made on the plan's branch since is neither.
    /// </summary>
    public bool HasLanded(After after, PlanDocument? document)
    {
        if (after.Letter is { } letter && Steps.Any(step => step.Letter == letter && step.Ticked))
        {
            return true;
        }

        var gate = after.Letter is null ? document?.LastGate : document?.GateCarrying(after.Letter);
        return gate is not null && Landed.Any(landed => landed.Gate == gate.Letter);
    }

    /// <summary>The commit of the repository's branch that the plan's branch last took in, or was cut at or landed in.</summary>
    public string? Holds { get; init; }

    /// <summary>When that last came about: at the plan's approval, a landing or a taking in.</summary>
    public DateTimeOffset? HeldSince { get; init; }

    /// <summary>What each gate quotes at each commit it was quoted for, the last recorded of each.</summary>
    public IReadOnlyList<GateQuoted> Quoted { get; init; } = [];

    /// <summary>
    /// What the gate of a landing quotes. An approval is carried to what salon's taking in leaves, and until that
    /// commit's checks pass it says what its gate last quoted.
    /// </summary>
    public IReadOnlyList<GateQuote> QuotesOf(PlanLanding landing) => ShownAt(landing)?.Quotes ?? [];

    /// <summary>The choices a landing's gate asks, under the same rule as <see cref="QuotesOf"/>.</summary>
    public IReadOnlyList<GateChoice> ChoicesOf(PlanLanding landing) => ShownAt(landing)?.Choices ?? [];

    public IReadOnlyList<string> FindingsOf(PlanLanding landing) => ShownAt(landing)?.Findings ?? [];

    /// <summary>The landing whose checks passed and that is kept from being shown for one turn of the plan's owner.</summary>
    public PlanLanding? HeldGate { get; init; }

    /// <summary>What the plan's owner added at its gates. A rejected landing's is not kept.</summary>
    public IReadOnlyList<GateAdded> Added { get; init; } = [];

    /// <summary>The plan's document, as its branch has it, with what the owner added.</summary>
    public string WithAdded(string document) => Added.Count == 0 || Plan is null || Addresses.Parse(Plan) is not { } plan ? document : Plans.WithAdded(plan, document, Added);

    /// <summary>The record behind <see cref="QuotesOf"/>; null where there is none.</summary>
    public GateQuoted? ShownAt(PlanLanding landing) =>
        Quoted.LastOrDefault(q => q.Gate == landing.Gate && q.Commit == landing.Commit)
        ?? (Landing == landing ? null : Quoted.LastOrDefault(q => q.Gate == landing.Gate));

    /// <summary>The landing shown to the person, the plan's branch being at <paramref name="tip"/>: the one that waits there, else the one approved.</summary>
    public PlanLanding? DisplayedAt(string? tip) => Landing is { } shown && shown.Commit == tip ? shown : Approving;

    /// <summary>
    /// The last answer to each choice. A rejected landing's are not kept: those given at its gate, and those given
    /// away from a gate since the last landing.
    /// </summary>
    public IReadOnlyList<ChoiceAnswered> Answers { get; init; } = [];

    /// <summary>The answer to a choice as shown; null where there is none, or the choice has changed since it was given.</summary>
    public ChoiceAnswered? AnswerTo(GateChoice choice) => Answers.LastOrDefault(a => a.Choice.Step == choice.Step) is { } answer && answer.Choice.Fits(choice) ? answer : null;

    /// <summary>The answers that stand to the choices a gate last showed, in their order.</summary>
    public IReadOnlyList<ChoiceAnswered> AnswersAt(string gate) =>
        [.. (Quoted.LastOrDefault(q => q.Gate == gate)?.Choices ?? []).Select(AnswerTo).OfType<ChoiceAnswered>()];

    /// <summary>
    /// Whether a landing's checks are to be run for a gate reached, the plan's branch being at
    /// <paramref name="tip"/>: not where they passed or failed there and that stands, nor while the branch waits
    /// on anything else.
    /// </summary>
    public bool LandingDue(string gate, string tip) =>
        Approved && Declined is null && Revising is null && Rejected is null && Owed is null && Conflict is null && TookInEscalation is null && TaskEscalation is null
        && HeldChecks.Count == 0
        && Tasks.All(task => task.Dropped || task.Merged is not null)
        && Change?.Touches.Contains(gate) != true
        && Landing != new PlanLanding(gate, tip) && HeldGate != new PlanLanding(gate, tip) && LandingEscalation?.Commit != tip;

    /// <summary>The conflict that keeps the repository's branch from being taken in; null once the plan's branch holds it.</summary>
    public BranchConflict? Conflict { get; init; }

    /// <summary>The task that mends the conflict, running or merged; null when no one does.</summary>
    public PlanTask? Mending => Conflict is { } conflict ? Tasks.LastOrDefault(t => !t.Dropped && t.Mend == conflict.From) : null;

    /// <summary>
    /// Whether the conflict is one a task of the plan may mend: every file in it is in the plan's territory, none is
    /// the plan's document and none a submodule's pointer.
    /// </summary>
    public bool Mendable => Conflict is { Pointers.Count: 0 } conflict && Addresses.Parse(Plan ?? "") is { } plan
        && conflict.Paths.All(path => Globs.MatchesAny(Territory, path) && !Plans.IsDocumentOf(plan, path));

    /// <summary>
    /// Whether salon is still to start a mend of the conflict by itself: one a task may mend, of which none has begun
    /// a mend. It may have to wait for that.
    /// </summary>
    public bool MendDue => Conflict is { } conflict && Mendable && !Tasks.Any(t => t.Mend == conflict.From && !t.NeverBegan);

    /// <summary>
    /// Whether salon's own mend of the conflict is only still to start, so that no one is asked anything of it: one
    /// is due and no start of it has failed. A task's failed check ends that: it keeps every step from starting,
    /// and with no gate reached salon then starts no mend either.
    /// </summary>
    public bool MendToCome => MendDue && Conflict is { NotStarted: null } && TaskEscalation is null;

    /// <summary>The check that last failed on the plan's branch and still stands: after a task's merge, a taking in, or for a landing.</summary>
    public BranchEscalation? Failing => TaskEscalation ?? TookInEscalation ?? LandingEscalation;

    /// <summary>The task under way that mends the plan's branch for a check failing on it or a landing sent back: one of the plan for no step and no conflict.</summary>
    public PlanTask? Fixing => Tasks.LastOrDefault(t => t is { Dropped: false, Merged: null, Steps.Count: 0, Mend: null });

    /// <summary>The last mend of the branch to be merged, with the failing checks that stood when it was; null when there was none since a rejection.</summary>
    public MendMerged? Mended { get; init; }

    /// <summary>
    /// The commit the plan's branch was at when it last took the repository's branch in, until checks with no
    /// task are recorded for it: a task's checks of the same commit may be fewer. Where those checks are stopped
    /// because the branch left the commit, it is the commit the branch moved to.
    /// </summary>
    public string? Owed { get; init; }

    /// <summary>The tasks' merges whose checks a pause held, by commit, in the order held.</summary>
    public IReadOnlyList<TaskChecksHeld> HeldChecks { get; init; } = [];
    public long Budget { get; init; }

    /// <summary>What the repository's Desk has added to the budget. Zero while it has added nothing.</summary>
    public long DeskAdded { get; init; }

    /// <summary>Every passing of an escalation to the agent above, in the order made.</summary>
    public IReadOnlyList<EscalationPass> Passes { get; init; } = [];
    public IReadOnlyList<string> Territory { get; init; } = [];
    public string ApprovedBy { get; init; } = "";
    public DateTimeOffset? ApprovedAt { get; init; }
    public long LastSeq { get; init; }

    public bool Approved => ApprovedAt is not null;

    /// <summary>The task that has a step, running or merged; null when the step is no one's.</summary>
    public PlanTask? TaskOf(string letter) => Tasks.LastOrDefault(t => !t.Dropped && !t.Discarded && t.Steps.Contains(letter));

    public static PlanState Fold(IEnumerable<PlanEvent> events) => events.Aggregate(Initial, (s, e) => s.Apply(e));

    /// <summary>The failed check of that kind that stands; null when none does.</summary>
    public BranchEscalation? FailureOf(BranchFailure of) => of switch
    {
        BranchFailure.AfterTask => TaskEscalation,
        BranchFailure.AfterTakingIn => TookInEscalation,
        _ => LandingEscalation,
    };

    private PlanState RecheckedAll(BranchRechecked x)
    {
        BranchEscalation? Settled(BranchEscalation? standing) => x.Failed is { } failed
            ? new BranchEscalation(x.Commit, x.TaskId, failed, x.Output) { Report = x.Report, Errors = x.Errors, Rerun = x.Rerun }
            : standing?.Commit == x.Commit ? null : standing;

        var failing = x.Failed is not null;
        return x.Of switch
        {
            BranchFailure.AfterTask => this with
            {
                TaskCarried = WithoutRan(TaskCarried, x),
                TaskEscalation = Settled(TaskEscalation),
                Landing = failing ? null : Landing,
                HeldGate = failing ? null : HeldGate,
                Approving = failing ? null : Approving,
            },
            BranchFailure.AfterTakingIn => this with
            {
                TookInCarried = WithoutRan(TookInCarried, x),
                TookInEscalation = Settled(TookInEscalation),
                TaskEscalation = x.Overtaken ? TaskEscalation : null,
                Approving = failing ? null : Approving,
            },
            _ => this with
            {
                LandingCarried = WithoutRan(LandingCarried, x),
                LandingEscalation = Settled(LandingEscalation),
                Landing = failing ? null : !x.Held && x.Gate is { } gate ? new PlanLanding(gate, x.Commit) : Landing,
                HeldGate = failing ? null : x.Held && x.Gate is { } held ? new PlanLanding(held, x.Commit) : HeldGate,
                Approving = failing ? null : Approving,
            },
        };
    }

    private PlanState Rechecked(BranchRechecked x)
    {
        if (x.All)
        {
            return RecheckedAll(x);
        }

        // A run of a commit that no failure of its kind is of says nothing: a newer one has taken that one's place.
        if (FailureOf(x.Of) is not { } standing || standing.Commit != x.Commit)
        {
            return this;
        }

        var still = x.Failed is null ? null : standing with { Check = x.Failed, Output = x.Output, Report = x.Report, Errors = x.Errors, Rerun = x.Rerun };
        return x.Of switch
        {
            BranchFailure.AfterTask => this with { TaskEscalation = still },
            BranchFailure.AfterTakingIn => this with { TookInEscalation = still, TaskEscalation = still is null && !x.Overtaken ? null : TaskEscalation },
            _ => this with
            {
                LandingEscalation = still,
                Landing = still is null && !x.Held && x.Gate is { } gate ? new PlanLanding(gate, x.Commit) : Landing,
                HeldGate = still is null && x.Held && x.Gate is { } held ? new PlanLanding(held, x.Commit) : HeldGate,
            },
        };
    }

    public PlanState Apply(PlanEvent e)
    {
        var next = e switch
        {
            PlanApproved x => this with
            {
                Plan = x.Plan,
                Branch = x.Branch,
                Document = x.Document,
                Base = x.Base,
                Holds = x.Base,
                HeldSince = x.At,
                Into = x.Into,
                Steps = x.Steps,
                Budget = x.Budget,
                Territory = x.Territory,
                ApprovedBy = x.By,
                ApprovedAt = x.At,
            },
            TaskDispatched x => this with { Tasks = [.. Tasks, new PlanTask(x.TaskId, x.Address, x.Steps) { Mend = x.Mend, Marked = x.Marked ?? [], Started = x.Seq, HeldSince = x.HeldSince }] },
            // A mend of checks that failed after a taking in is checked as a taking in is: a task's own checks may be fewer.
            TaskMerged x => this with
            {
                Landing = null,
                HeldGate = null,
                Approving = Approving is { } carried && Mending?.TaskId == x.TaskId ? carried with { Commit = x.Commit } : null,
                Revising = null,
                Owed = TookInEscalation is not null && Fixing?.TaskId == x.TaskId ? x.Commit : Owed,
                Mended = Tasks.LastOrDefault(t => t.TaskId == x.TaskId) is { Steps.Count: 0, Mend: null }
                    ? new MendMerged(x.TaskId, x.At, TaskEscalation?.Commit, TookInEscalation?.Commit, LandingEscalation?.Commit)
                    : Mended,
                SentBack = Tasks.LastOrDefault(t => t.TaskId == x.TaskId) is { Steps.Count: 0, Mend: null, Started: var started } ? [.. SentBack.Where(note => note.Seq > started)] : SentBack,
                Tasks = [.. Tasks.Select(t => t.TaskId == x.TaskId ? t with { Merged = x.Commit, Parts = x.Parts ?? [] } : t)],
            },
            TaskSentBack x => this with { SentBack = [.. SentBack, new TaskNote(x.TaskId, x.Note, x.By, x.Seq)] },
            TaskDropped x => this with
            {
                Tasks = [.. Tasks.Select(t => t.TaskId == x.TaskId && t.Merged is null ? t with { Dropped = true, NeverBegan = x.NeverBegan } : t)],
                // A mend that ran ends what a failed start left standing: the next commit that conflicts gets its own.
                Conflict = !x.NeverBegan && Conflict is { } held && Tasks.Any(t => t.TaskId == x.TaskId && t.Mend is not null) ? held with { NotStarted = null } : Conflict,
            },
            // The commit a task's checks were run on is one a rejected landing's branch has left.
            BranchChecked { TaskId.Length: > 0 } when Rejected is not null => this,
            ChecksHeld x when HeldChecks.All(held => held.Commit != x.Commit) => this with { HeldChecks = [.. HeldChecks, new TaskChecksHeld(x.Commit, x.TaskId)] },
            BranchChecked { TaskId.Length: > 0 } x => this with
            {
                Checked = [.. Checked, x.Commit],
                HeldChecks = [.. HeldChecks.Where(held => held.Commit != x.Commit)],
                TaskCarried = WithRun(TaskCarried, CarriedRun.Of(x)),
                TaskEscalation = x.Overtaken ? TaskEscalation : x.Failed is null ? null : new BranchEscalation(x.Commit, x.TaskId, x.Failed, x.Output) { Report = x.Report, Errors = x.Errors, Rerun = x.Rerun },
                Landing = x.Overtaken || x.Failed is null ? Landing : null,
                HeldGate = x.Overtaken || x.Failed is null ? HeldGate : null,
                Approving = x.Overtaken || x.Failed is null ? Approving : null,
            },

            // The checks of taking in are those any task runs, on a commit that holds each task merged before it.
            BranchChecked x => this with
            {
                Checked = [.. Checked, x.Commit],
                HeldChecks = [.. HeldChecks.Where(held => held.Commit != x.Commit)],
                TookInCarried = WithRun(TookInCarried, CarriedRun.Of(x)),
                Owed = Owed == x.Commit ? null : Owed,
                TookInEscalation = x.Failed is null ? null : new BranchEscalation(x.Commit, "", x.Failed, x.Output) { Report = x.Report, Errors = x.Errors, Rerun = x.Rerun },
                TaskEscalation = x.Overtaken ? TaskEscalation : null,
                Approving = x.Failed is null ? Approving : null,
            },
            BranchRechecked { Of: BranchFailure.ForLanding, Advised: { } advised } x => Rechecked(x) with
            {
                LandingLeftOut = WithLeftOut(x.Commit, LeftOutAt(x.Commit).Where(name => advised.All(run => run.Check != name))),
            },
            BranchRechecked x => Rechecked(x),
            GateQuoted x => this with { Quoted = [.. Quoted.Where(q => q.Gate != x.Gate || q.Commit != x.Commit), x] },
            ChoiceAnswered x => this with { Answers = [.. Answers.Where(a => a.Choice.Step != x.Choice.Step), x] },
            CheckPassedUnchanged x => this with { PassedUnchanged = [.. PassedUnchanged, x] },
            BranchTookIn x => this with { Owed = x.Commit, Conflict = null, Landing = null, HeldGate = null, Holds = x.From, HeldSince = x.At, Refusal = null, Approving = Approving is null ? null : Approving with { Commit = x.Commit } },
            GateAdded x => this with { Added = [.. Added, x] },
            GateShown x when HeldGate == new PlanLanding(x.Gate, x.Commit) => this with { Landing = HeldGate, HeldGate = null },
            LandingChecked { Failed: null } x => this with
            {
                Landing = x.Held ? null : new PlanLanding(x.Gate, x.Commit),
                HeldGate = x.Held ? new PlanLanding(x.Gate, x.Commit) : null,
                LandingEscalation = null,
                LandingCarried = WithRun(LandingCarried, CarriedRun.Of(x)),
                LandingLeftOut = WithLeftOut(x.Commit, x.LeftOut ?? []),
            },
            LandingChecked x => this with
            {
                Landing = null,
                HeldGate = null,
                Approving = null,
                LandingEscalation = new BranchEscalation(x.Commit, "", x.Failed, x.Output) { Report = x.Report, Errors = x.Errors, Rerun = x.Rerun },
                LandingCarried = WithRun(LandingCarried, CarriedRun.Of(x)),
                LandingLeftOut = WithLeftOut(x.Commit, x.LeftOut ?? []),
            },
            // What was owed on the commit left is owed on the one the branch moved to: a task's merge moves no debt.
            ChecksStopped x => this with { Owed = Owed == x.Commit ? x.MovedTo : Owed },
            LandingApproved x => this with { Approving = new PlanLanding(x.Gate, x.Commit), ApprovingAt = x.At },
            LandingRefused x => this with { Refusal = new LandingRefusal(x.Gate, x.Reason, x.Paths) },
            LandingWithdrawn x => this with { Landing = x.Shown ? Landing : null, Approving = null },
            // The landing's commit wrote what was added into the plan's document.
            LandingSquashed x => this with { Squashing = x },
            LandingMerged x => this with { Squashing = null, Added = [], Landing = null, Approving = null, Holds = x.Commit, HeldSince = x.At, Landed = [.. Landed, new PlanLanding(x.Gate, x.Commit)], Tasks = [.. Tasks.Select(t => t with { Landed = t.Merged is not null || t.Dropped })], LandedMarks = Marked.Count, LandedSeq = x.Seq, LandedAt = x.At, NotTicked = [.. NotTicked, .. x.NotTicked ?? []] },
            // A tick or a drop committed on the plan's branch moves it, so a landing shown or approved is no longer of it. One on the repository's branch moves nothing of the plan's.
            StepWritten x when x.Branch == Branch => this with
            {
                Marked = [.. Marked, new MarkedStep(x.Step, x.Commit) { Dropped = x is StepDropped }],
                Landing = null,
                HeldGate = null,
                Approving = null,
                Owed = Owed == x.From ? x.Commit : Owed,
            },
            StepWritten x => this with { Marked = [.. Marked, new MarkedStep(x.Step, x.Commit) { Dropped = x is StepDropped }] },
            StepFailed x => this with { Failures = [.. Failures, new StepFailure(x.Step, x.Note, x.By, x.How, x.Seq, x.At)] },
            StepMended x => this with { StepMends = [.. StepMends, x] },
            BranchConflicted x => this with { Landing = null, HeldGate = null, Approving = x.ApprovalStands ? Approving : null, Conflict = new BranchConflict(x.Tip, x.From, x.Paths) { Pointers = x.Pointers, NotStarted = Conflict?.NotStarted } },
            MendNotStarted x => Conflict is { NotStarted: null } standing ? this with { Conflict = standing with { NotStarted = x } } : this,
            LandingRevised x => this with
            {
                Landing = null,
                Approving = null,
                Revising = new LandingRevision(x.Gate, x.Commit, x.Note, x.By),
                LandingsSentBack = [.. LandingsSentBack, new PlanLanding(x.Gate, x.Commit)],
            },
            LandingRejected x => this with
            {
                HeldGate = null,
                Added = [],
                Landing = null,
                Approving = null,
                Revising = null,
                Rejected = new LandingRejection(x.Gate, x.Commit, x.Tag, x.To, x.Reason, x.By),
                LandingsSentBack = [.. LandingsSentBack, new PlanLanding(x.Gate, x.Commit)],
                Holds = x.To,
                Answers = [.. Answers.Where(a => a.Gate is null ? a.Seq < LandedSeq : Landed.Any(l => l.Gate == a.Gate))],
                // The branch was set back past the ticks made since the last landing.
                Marked = [.. Marked.Take(LandedMarks)],
                // What was tried since the last landing is no longer there to have failed.
                Failures = [.. Failures.Select(failure => failure.Seq > LandedSeq ? failure with { Reverted = true } : failure)],
                Owed = null,
                Mended = null,
                Conflict = null,
                Checked = [],
                HeldChecks = [],
                TaskEscalation = null,
                TookInEscalation = null,
                LandingEscalation = null,
                SentBack = [.. SentBack.Where(note => Tasks.Any(task => task.Landed && task.TaskId == note.TaskId))],
                Tasks = [.. Tasks.Select(task => task.Landed ? task : task with { Discarded = true })],
            },
            ChangeProposed x => Proposed(x.Change, x.Requests) with
            {
                Changes = x.Change,
                LastAsk = x.Ask > 0 ? x.Ask : LastAsk,
                Change = new PlanChange(x.Change, x.Lines, x.Territory, x.Budget, x.Why, x.Touches, x.Difference) { Ask = x.Ask, Put = x.At, For = x.For, Replaces = Change?.Number },
                PastChanges = Ending(ChangeOutcomeKind.Replaced, x.At, replacedBy: x.Change),
                Landing = Landing is { } shown && x.Touches.Contains(shown.Gate) ? null : Landing,
                HeldGate = HeldGate is { } kept && x.Touches.Contains(kept.Gate) ? null : HeldGate,
                Approving = Approving is { } approving && x.Touches.Contains(approving.Gate) ? null : Approving,
            },
            ChangeApproved x => this with
            {
                Outcomes = DecidedFor(x.Change, RequestOutcomeKind.Approved, ""),
                Change = null,
                Decided = [.. Decided, new ChangeDecision(x.Change, true, "")],
                PastChanges = Ending(ChangeOutcomeKind.Approved, x.At),
                Steps = x.Steps,
                Territory = x.Territory ?? Territory,
                Budget = Budget + x.Budget,
                Rejected = null,
            },
            ChangeRejected x => this with
            {
                Outcomes = DecidedFor(x.Change, RequestOutcomeKind.Rejected, x.Reason),
                Change = null,
                Decided = [.. Decided, new ChangeDecision(x.Change, false, x.Reason)],
                PastChanges = Ending(ChangeOutcomeKind.Declined, x.At, x.Reason),
            },
            ChangeWithdrawn x => TookBack(x),
            PlanDeclined x => this with { Landing = null, HeldGate = null,Approving = null, Revising = null, Change = null, Declined = new PlanDecline(x.By, x.Reason, x.Commit, x.Tag), DeclinedAt = x.At },
            ChangeAsked x => this with { Requests = [.. Requests, new PlanRequest(x.Request, x.Specialist, x.Words)] },
            RequestsAnswered x => Answered(x),
            RequestDeclined x => this with
            {
                Requests = [.. Requests.Select(r => r.Number == x.Request ? r with { Declined = x.Why } : r)],
                Outcomes = [.. Outcomes, new RequestOutcome(x.Request, RequestOutcomeKind.Declined) { Why = x.Why }],
            },
            RequestUnanswered x => this with
            {
                Requests = [.. Requests.Select(r => r.Number == x.Request ? r with { Unanswered = true } : r)],
                Outcomes = [.. Outcomes, new RequestOutcome(x.Request, RequestOutcomeKind.Unanswered) { Change = Requests.FirstOrDefault(r => r.Number == x.Request)?.Change, PlanEnded = x.Ended }],
            },
            PlanBudgetRaised x => this with { Budget = Budget + x.Tokens, DeskAdded = x.Desk ? DeskAdded + x.Tokens : DeskAdded },
            EscalationPassed x => this with { Passes = [.. Passes, new EscalationPass(x.Key, x.About, x.Text, x.From, x.Line, x.How) { Title = x.Title, Suggestion = x.Suggestion, To = x.To }] },
            StepsStranded x => this with { Stranded = [.. Stranded, .. x.Steps.Select(letter => new StrandedStep(letter, x.After, x.Reason ?? StrandReason.Declined))] },
            _ => this,
        };

        var asksAgain = e is LandingApproved or LandingMerged or LandingRevised or LandingRejected or PlanDeclined ? null
            : Approving is { } was && next.Approving is null ? new WithdrawnApproval(was.Gate, ApprovingAt, AsksAgainWhy.Of(e))
            : AsksAgain;
        var followed = next.Followed(e) with { LastSeq = e.Seq, Refusal = next.Approving is null ? null : next.Refusal, AsksAgain = asksAgain };
        return followed.LandingWait is { } wait && wait != LandingWait ? followed with { LandingSince = e.Seq } : followed;
    }

    /// <summary>
    /// The requests once a change is put: those it names are answered by it, and those only the change it takes
    /// the place of answered are closed.
    /// </summary>
    private PlanState Proposed(int change, IReadOnlyList<int> named)
    {
        List<RequestOutcome> outcomes = [.. Outcomes];
        List<PlanRequest> requests = [];
        foreach (var request in Requests)
        {
            var carried = Change is { } waiting && request.Change == waiting.Number && !request.Closed;
            if (named.Contains(request.Number) && (request.Open || carried))
            {
                outcomes.Add(new RequestOutcome(request.Number, RequestOutcomeKind.Put) { Change = change, Before = carried ? request.Change : null });
                requests.Add(request with { Change = change });
            }
            else if (carried)
            {
                outcomes.Add(new RequestOutcome(request.Number, RequestOutcomeKind.Replaced) { Change = change, Before = request.Change });
                requests.Add(request with { Replaced = change });
            }
            else
            {
                requests.Add(request);
            }
        }

        return this with { Requests = requests, Outcomes = outcomes };
    }

    /// <summary>The change is gone, undecided, and what it answered is open again.</summary>
    private PlanState TookBack(ChangeWithdrawn x)
    {
        bool Answered(PlanRequest request) => request.Change == x.Change && !request.Closed;
        return this with
        {
            Change = null,
            Withdrawn = [.. Withdrawn, new ChangeWithdrawal(x.Change, x.Why)],
            PastChanges = Ending(ChangeOutcomeKind.TakenBack, x.At, x.Why),
            Outcomes = DecidedFor(x.Change, RequestOutcomeKind.Withdrawn, x.Why),
            Requests = [.. Requests.Select(r => Answered(r) ? r with { Change = null, Reopened = x.Change } : r)],
        };
    }

    /// <summary><see cref="PastChanges"/> with the change that waits, if one does, ended.</summary>
    private IReadOnlyList<PastChange> Ending(ChangeOutcomeKind outcome, DateTimeOffset at, string reason = "", int? replacedBy = null) =>
        Change is { } waiting
            ? [.. PastChanges, new PastChange(waiting.Number, waiting.Put, waiting.Ask, outcome, at) { Reason = reason, ReplacedBy = replacedBy }]
            : PastChanges;

    /// <summary>A log that names the requests after the change has, until then, taken it to replace them.</summary>
    private PlanState Answered(RequestsAnswered x) => this with
    {
        Requests = [.. Requests.Select(r => x.Requests.Contains(r.Number) ? r with { Change = x.Change, Replaced = null } : r)],
        Outcomes =
        [
            .. Outcomes.Where(o => !(o.Kind == RequestOutcomeKind.Replaced && o.Change == x.Change && x.Requests.Contains(o.Request))),
            .. Requests.Where(r => x.Requests.Contains(r.Number))
                .Select(r => new RequestOutcome(r.Number, RequestOutcomeKind.Put) { Change = x.Change, Before = r.Replaced == x.Change ? r.Change : null }),
        ],
    };

    private IReadOnlyList<RequestOutcome> DecidedFor(int change, RequestOutcomeKind kind, string why) =>
        [.. Outcomes, .. Requests.Where(r => r.Change == change && !r.Closed).Select(r => new RequestOutcome(r.Number, kind) { Change = change, Why = why })];

    /// <summary>The checks that began and have not ended. Whether what ran them still lives is not known here.</summary>
    public ChecksBegun? Checking { get; init; }

    /// <summary>The latest run of checks of any kind: under way, or as it ended. It stays until a later run begins.</summary>
    public PlanChecksRun? LatestRun { get; init; }

    /// <summary>The last run that gave no result because the branch moved, until a result is recorded.</summary>
    public ChecksStopped? DroppedRun { get; init; }

    /// <summary>Why the landing under way last went round again; null where it has not.</summary>
    public LandingRestart? Restarted { get; init; }

    /// <summary>The gate whose landing is being checked, shown or approved, or failed its checks; null when none is.</summary>
    public string? Gating { get; init; }

    private BranchTookIn? LastTakingIn { get; init; }

    /// <summary>When the plan's branch last took the repository's branch in; null where it never has.</summary>
    public DateTimeOffset? TookInAt => LastTakingIn?.At;

    /// <summary><see cref="Restarted"/>, where <see cref="AsksAgain"/> does not say the same already.</summary>
    public LandingRestart? RestartedUntold => Restarted is { } restart && AsksAgain is { } asks && asks.Gate == restart.Gate
        && asks.Why == restart.Cause switch
        {
            LandingRestartCause.TaskMerged => AsksAgainWhy.Merged,
            LandingRestartCause.BranchMoved => AsksAgainWhy.MovedByHand,
            _ => null,
        }
            ? null
            : Restarted;

    private ChecksBegun? Unended(string commit) => Checking?.Commit == commit ? null : Checking;

    private ChecksBegun? BegunOf(string commit) => Checking?.Commit == commit ? Checking : null;

    private PlanState Followed(PlanEvent e) => e switch
    {
        ChecksBegun x => this with { Checking = x, Gating = x.Why == BranchFailure.ForLanding ? x.Gate ?? Gating : Gating, LatestRun = PlanChecksRun.Under(x, PassedUnchanged, LatestRun) },
        ChecksCutOff x => this with { Checking = Unended(x.Commit), LatestRun = PlanChecksRun.Cut(LatestRun, x.Commit) },
        BranchChecked x => this with { Checking = Unended(x.Commit), DroppedRun = null, LatestRun = PlanChecksRun.Latest(LatestRun, PlanChecksRun.Ended(x, BegunOf(x.Commit), PassedUnchanged)) },
        BranchRechecked x => this with { Checking = Unended(x.Commit), DroppedRun = null, LatestRun = PlanChecksRun.Latest(LatestRun, PlanChecksRun.Ended(x, BegunOf(x.Commit), PassedUnchanged, LatestRun)) },
        LandingChecked x => this with { Checking = Unended(x.Commit), DroppedRun = null, Gating = x.Gate, LatestRun = PlanChecksRun.Latest(LatestRun, PlanChecksRun.Ended(x, BegunOf(x.Commit), PassedUnchanged)) },
        LandingApproved x => this with { Gating = x.Gate },
        BranchTookIn x => this with
        {
            LastTakingIn = x,
            Restarted = Gating is { } gate ? new LandingRestart(gate, LandingRestartCause.TookIn, x.From, x.Commit) : Restarted,
        },
        TaskMerged x when Gating is { } gate => this with { Restarted = new LandingRestart(gate, LandingRestartCause.TaskMerged, x.Commit, x.Commit) },
        ChecksStopped x => this with
        {
            Checking = Unended(x.Commit),
            LatestRun = PlanChecksRun.Cut(LatestRun, x.Commit),
            DroppedRun = x,
            Gating = x.Gate ?? Gating,
            Restarted = (x.Gate ?? Gating) is not { } gate || Restarted?.To == x.MovedTo ? Restarted
                : LastTakingIn is { } took && took.Commit == x.MovedTo ? new LandingRestart(gate, LandingRestartCause.TookIn, took.From, x.MovedTo)
                : new LandingRestart(gate, LandingRestartCause.BranchMoved, x.MovedTo, x.MovedTo),
        },
        LandingMerged or LandingRevised or LandingRejected or PlanDeclined => this with { Checking = null, DroppedRun = null, Restarted = null, Gating = null },
        _ => this,
    };
}

/// <summary>Which steps of an approved plan may be started.</summary>
public static class PlanSchedule
{
    /// <summary>
    /// The steps and parts to start now, in the order written: each approved, unticked, a task's to do, and after
    /// nothing that is unmet. A part is approved with its step and comes after what its step does as well as its
    /// own; a step with parts is started only by its parts. Each is started once: one a task began on is not ready
    /// again, however that task ended, and a part is not ready while a task of its step is under way.
    /// <paramref name="onBranch"/> is the plan's document as it stands on the plan's branch, where a step of the
    /// plan is met once ticked, and a choice as <see cref="Done"/> says. <paramref name="met"/> says of anything else a step comes after whether the plan's
    /// branch holds it. None while the branch has an escalation of a task's merge or of taking in, or a conflict with
    /// the repository's branch, none while a gate is reached, since what a landing shows does not grow,
    /// and none of a plan that was declined or whose landing was rejected. A step that a change which waits on
    /// the person would alter is not ready. Checks owed since the branch took that in hold no step.
    /// </summary>
    public static IReadOnlyList<PlanStep> Ready(PlanState state, PlanDocument onBranch, Func<After, bool> met)
    {
        // A landing's failed checks hold only the plan at its gate, which starts nothing anyway.
        if (!state.Approved || state.Declined is not null || state.Rejected is not null || state.TookInEscalation is not null || state.TaskEscalation is not null || state.Conflict is not null
            || Reached(state, onBranch, met) is not null)
        {
            return [];
        }

        return [.. onBranch.Steps.Where(step => Startable(state, onBranch, step, met))];
    }

    /// <summary>
    /// Whether the <paramref name="ready"/> steps start on the plan's branch as it is, though the repository's branch
    /// has moved: the branch held that less than <paramref name="interval"/> ago (<see cref="PlanState.HeldSince"/>) or
    /// its checks are still owed, neither a conflict nor a failed check waits on the next taking in, and no step comes
    /// after what only the repository's branch holds.
    /// <paramref name="onTip"/> says whether the plan's branch holds what a step comes after.
    /// </summary>
    public static bool StartsAsItIs(PlanState state, PlanDocument onBranch, IReadOnlyList<PlanStep> ready, Func<After, bool> onTip, TimeSpan interval, DateTimeOffset now)
    {
        // While checks are owed the interval takes nothing in: a moved branch stops their run, and it begins again.
        // A time ahead of the clock by the interval or more is no recent one: a clock set back holds nothing off.
        if (ready.Count == 0 || state.Conflict is not null || state.TookInEscalation is not null
            || state.Owed is null && (state.HeldSince is not { } since || (now - since).Duration() >= interval))
        {
            return false;
        }

        var held = Ready(state, onBranch, onTip).Select(step => step.Letter).ToHashSet();
        return ready.All(step => held.Contains(step.Letter) && HumanWaitsHeld(onBranch, step, onTip));
    }

    /// <summary>
    /// Whether the plan's branch holds what the ticked or dropped human steps before <paramref name="step"/>, and their
    /// parts, come after outside the plan: a mark or a drop was accepted where only the repository's branch held it.
    /// </summary>
    private static bool HumanWaitsHeld(PlanDocument onBranch, PlanStep step, Func<After, bool> onTip)
    {
        var seen = new HashSet<string>();
        var pending = new Stack<PlanStep>([step]);
        while (pending.TryPop(out var current))
        {
            foreach (var letter in onBranch.WaitsOn(current))
            {
                if (onBranch.Find(letter) is not { } before
                    || !((before.Ticked && HumanSteps.IsHuman(onBranch, before)) || HumanSteps.GivenUp(onBranch, before))
                    || !seen.Add(letter))
                {
                    continue;
                }

                foreach (var one in onBranch.PartsOf(letter).Prepend(before))
                {
                    if (!one.After.Where(after => after.Thing != onBranch.Address).All(onTip))
                    {
                        return false;
                    }

                    pending.Push(one);
                }
            }
        }

        return true;
    }

    /// <summary>
    /// What a reached gate holds: the gate <see cref="Reached"/> finds, and each step or part, as written, that
    /// <see cref="Ready"/> would give were no gate reached and the plan's branch had no failed check and no conflict.
    /// Null where no gate is reached.
    /// </summary>
    public static (PlanStep Gate, IReadOnlyList<PlanStep> Steps)? Held(PlanState state, PlanDocument onBranch, Func<After, bool> met) =>
        Reached(state, onBranch, met) is { } gate
            ? (gate, [.. onBranch.Steps.Where(step => Startable(state, onBranch, step, met))])
            : null;

    /// <summary>What <see cref="Ready"/> asks of a step itself, whatever holds the plan or its branch.</summary>
    private static bool Startable(PlanState state, PlanDocument onBranch, PlanStep step, Func<After, bool> met) =>
        step is { Runs: true, Ticked: false, Gate: false, Planning: false }
        && onBranch.PartsOf(step.Letter).Count == 0
        && (step.Of is null ? step : onBranch.Find(step.Of)) is { Runs: true } whole
        && state.Steps.Any(approved => approved.Letter == whole.Letter && !approved.Dropped)
        && state.Change?.Holds(whole.Letter) != true
        && state.Tasks.All(task => task.NeverBegan || task.Discarded
            || (!task.Steps.Contains(step.Letter) && (step.Of is null || task.Merged is not null || task.Dropped || !task.Steps.Contains(step.Of))))
        && Met(state, onBranch, step, met) && (step.Of is null || Met(state, onBranch, whole, met));

    /// <summary>
    /// Whether what waits on a step or choice of the plan may go on: it is ticked, or the person gave it up
    /// (<see cref="HumanSteps.GivenUp"/>), or it is a choice written away from a gate whose answer still fits it, which the next landing ticks. Such an answer counts only while all
    /// the choice itself waits on is done: the work it was given on may since have been discarded, or a change may
    /// have put the choice after more.
    /// </summary>
    public static bool Done(PlanState state, PlanDocument onBranch, PlanStep step, Func<After, bool> met) =>
        step.Ticked || HumanSteps.GivenUp(onBranch, step)
        || (step.Choice && onBranch.GateOfChoice(step) is null && state.AnswerTo(GateChoice.Of(step)) is not null
            // A choice written in a circle by hand is never done, and is not followed round it.
            && !onBranch.ChoicesBefore(step).Contains(step)
            && Met(state, onBranch, step, met));

    /// <summary>
    /// What is not done of all a step or part comes after: the steps, parts and choices of its plan as written, a split
    /// step by its open parts, and the waits on other plans of these. What is done or given up is not followed, as
    /// nothing waits on what it waited on.
    /// </summary>
    public static (IReadOnlyList<PlanStep> Steps, IReadOnlyList<After> Waits) StillBefore(PlanState state, PlanDocument onBranch, PlanStep step, Func<After, bool> met)
    {
        var steps = new List<PlanStep>();
        var waits = new List<After>();
        var seen = new HashSet<string>();
        var next = new Stack<PlanStep>([step]);
        while (next.TryPop(out var one))
        {
            waits.AddRange(one.After.Where(after => after.Thing != onBranch.Address && !met(after)));
            if (one.Of is { } of && onBranch.Find(of) is { } whole)
            {
                next.Push(whole);
            }

            foreach (var on in onBranch.WaitsOn(one).Select(onBranch.Find).OfType<PlanStep>())
            {
                Follow(on);
            }
        }

        return ([.. steps.OrderBy(before => before.Line)], [.. waits.Distinct()]);

        void Follow(PlanStep on)
        {
            if (!seen.Add(on.Letter) || on.Dropped || Done(state, onBranch, on, met))
            {
                return;
            }

            if (onBranch.PartsOf(on.Letter) is { Count: > 0 } parts)
            {
                foreach (var part in parts)
                {
                    Follow(part);
                }
            }
            else
            {
                steps.Add(on);
            }

            next.Push(on);
        }
    }

    // A choice further back is asked for again where it has changed since what was built after it.
    private static bool Met(PlanState state, PlanDocument onBranch, PlanStep step, Func<After, bool> met) =>
        onBranch.WaitsOn(step).All(letter => onBranch.Find(letter) is { } on && Done(state, onBranch, on, met))
        && onBranch.ChoicesBefore(step).All(choice => Done(state, onBranch, choice, met))
        && step.After.Where(after => after.Thing != onBranch.Address).All(met);

    /// <summary>
    /// The choices written away from a gate that are asked, answered or not, in the order written: each approved,
    /// unticked, and everything it waits on done.
    /// </summary>
    public static IReadOnlyList<PlanStep> Asked(PlanState state, PlanDocument onBranch, Func<After, bool> met) =>
        !state.Approved || state.Declined is not null || state.Rejected is not null ? [] : [.. onBranch.Steps.Where(step =>
            step is { Choice: true, Ticked: false, Dropped: false }
            && onBranch.GateOfChoice(step) is null
            && state.Steps.Any(approved => approved.Letter == step.Letter && !approved.Dropped)
            && Met(state, onBranch, step, met))];

    /// <summary>A task that began on a step which waits on a choice; null where none has.</summary>
    public static PlanTask? BegunAfter(PlanState state, PlanDocument onBranch, string choice) =>
        state.Tasks.FirstOrDefault(task => !task.NeverBegan && !task.Discarded && task.Steps.Any(letter =>
            onBranch.Find(letter) is { } step && onBranch.ChoicesBefore(step).Any(before => before.Letter == choice)));

    /// <summary>
    /// The first gate, as written, whose landing is next: approved, unticked, and everything it waits on done.
    /// Null when the plan is at no gate.
    /// </summary>
    public static PlanStep? Reached(PlanState state, PlanDocument onBranch, Func<After, bool> met) =>
        !state.Approved || state.Declined is not null || state.Rejected is not null ? null : onBranch.Steps.FirstOrDefault(step =>
            step is { Gate: true, Ticked: false, Dropped: false }
            && state.Steps.Any(approved => approved.Letter == step.Letter && !approved.Dropped)
            && Met(state, onBranch, step, met));
}

/// <summary>Where a repository keeps what happened to its plans.</summary>
public static class PlanRuns
{
    /// <summary>One folder for each plan, named by its address. Only salon writes under it.</summary>
    public const string Folder = "docs/salon/plan-runs";

    public const string Log = "events.jsonl";

    public static string FolderOf(Address plan) => $"{Folder}/{plan}";

    /// <summary>A plan and every plan its steps come after, and theirs in turn.</summary>
    public static IReadOnlySet<Address> Needed(Address plan, IReadOnlyList<PlanDocument> plans)
    {
        var needed = new HashSet<Address>();
        var left = new Stack<Address>([plan]);
        while (left.TryPop(out var next))
        {
            if (!needed.Add(next))
            {
                continue;
            }

            foreach (var after in plans.Where(p => p.Address == next).SelectMany(p => p.Steps).Where(s => !s.Dropped).SelectMany(s => s.After))
            {
                if (after.Thing.Kind == Addresses.Plan)
                {
                    left.Push(after.Thing);
                }
            }
        }

        return needed;
    }

    /// <summary>
    /// What stands in the way of approving a plan, each in words; empty when nothing does. The plan is one of
    /// <paramref name="plans"/>, which are every plan of the repository as committed. Each is held by itself to what
    /// <see cref="Plans.Binding"/> holds against it, and all of them to what they are refused for together.
    /// </summary>
    /// <param name="change">
    /// The plan is read as a change would leave it. A change may leave no step open, which finishes the plan; an
    /// approval starts from none such.
    /// </param>
    public static IReadOnlyList<string> Refusals(Address plan, IReadOnlyList<PlanDocument> plans, long budget, IReadOnlyList<string> territory, IReadOnlyList<string> protectedPaths, IReadOnlySet<Address>? drafted = null, bool change = false)
    {
        var refusals = new List<string>();
        var named = plans.Where(p => p.Address == plan).ToList();
        if (named.Count == 0)
        {
            return [$"There is no plan {plan} in {Plans.Folder}."];
        }

        // A plan that waits on one that is refused could never finish.
        var needed = Needed(plan, plans);
        refusals.AddRange(plans.Where(p => needed.Contains(p.Address)).SelectMany(Plans.Binding)
            .Concat(Plans.CheckTogether(plans, drafted: drafted).Problems.Where(p => needed.Contains(p.Plan)))
            .Select(p => p.Plan == plan ? p.Message : $"{p.Plan}: {p.Message}")
            .Distinct());
        if (named.Count == 1 && !named[0].Steps.Any(s => s.Runs && !s.Ticked) && !(change && named[0].Open().Count == 0))
        {
            refusals.Add($"Plan {plan} has no step left to run.");
        }

        if (budget <= 0)
        {
            refusals.Add("A plan is approved with a budget in weighted tokens, more than none.");
        }

        if (territory.Count == 0 || territory.Any(string.IsNullOrWhiteSpace))
        {
            refusals.Add("A plan is approved with a territory: the paths its tasks may write.");
        }

        refusals.AddRange(
            from path in territory
            where !string.IsNullOrWhiteSpace(path)
            from guarded in protectedPaths
            where Globs.Overlaps(path, guarded)
            select $"The territory '{path}' overlaps the protected path '{guarded}'.");
        return refusals;
    }
}
