using Salon.Core;

namespace Salon.UI;

public enum ActKind
{
    Approve,
    SendBack,
    Retry,
    RetryWithNote,
    AddBudget,
    OtherAmount,
    Merge,
    Resume,
    Message,
    Archive,
    Unarchive,
    Decline,
    OtherBudget,
    ApproveAgain,
    CheckAgain,
    CheckAllAgain,
    CompleteStep,
    FailStep,
    DropStep,
    Revert,
    Pause,
    Abort,
    PauseOwner,
    ResumeOwner,
    AbortOwner,
    Activate,
    Confirm,
    Rescan,
}

/// <param name="Main">The one prominent act, first in its list.</param>
/// <param name="Withheld">Not to be had now: the label says why, and nothing is pressed.</param>
/// <param name="Disabled">Shown as a button that cannot be pressed yet.</param>
/// <param name="Part">The letter of the step or part the act is on, where the list holds one for each.</param>
public sealed record Act(ActKind Kind, string Label, string? Tip = null, bool Main = false, bool Withheld = false, bool Disabled = false, string? Part = null)
{
    /// <summary>
    /// Whether it ends the thing: such an act is last, apart, and asks again. Declining ends a task or a plan; a
    /// Specialist is ended by Archive, and its Decline refuses one difference only.
    /// </summary>
    public bool Ends { get; init; } = Kind == ActKind.Decline;

    /// <summary>Whether it is offered behind a menu.</summary>
    public bool InMenu => Kind is ActKind.Revert or ActKind.PauseOwner or ActKind.AbortOwner;
}

/// <summary>A plan, or a step of one, as the list of its acts needs it told.</summary>
public sealed record PlanActState
{
    public string? Message { get; init; }

    /// <summary>The plan waits for its approval.</summary>
    public bool Unapproved { get; init; }

    /// <summary>Approval is refused whatever budget is given.</summary>
    public bool Refused { get; init; }

    /// <summary>Approval has a budget to go by without one being given.</summary>
    public bool Budgeted { get; init; }

    /// <summary>A landing waits to be decided.</summary>
    public bool Landing { get; init; }

    /// <summary>The choices of that landing's gate with no answer.</summary>
    public int Unanswered { get; init; }

    /// <summary>A fork holds that landing.</summary>
    public bool ForkHeld { get; init; }

    /// <summary>A landing was approved, is not merged, and waits to be approved again.</summary>
    public bool ApproveAgain { get; init; }

    public bool FailedChecks { get; init; }

    public bool MayCheckAll { get; init; }

    /// <summary>The step the toolbar is drawn for; null where drawn for the plan.</summary>
    public string? Step { get; init; }

    /// <summary>The letters of that step and its parts that the person may mark done or failed now, a failed one among them.</summary>
    public IReadOnlyList<string> Yours { get; init; } = [];

    /// <summary>Those of <see cref="Yours"/> with a failure that stands, which may be dropped.</summary>
    public IReadOnlyList<string> Droppable { get; init; } = [];

    /// <summary>The budget offered to a plan that has used its own up, as shown; null where it has not.</summary>
    public string? Amount { get; init; }

    public bool MayAddBudget { get; init; }

    public bool Decline { get; init; }

    public string? DeclineTip { get; init; }

    /// <summary>The page is a paired device's, which raises no budget and runs no check that did not fail.</summary>
    public bool Paired { get; init; }

    /// <summary>What holds the plan; null where it is offered no pause act.</summary>
    public PauseHolds? Pause { get; init; }

    /// <summary>What holds the plan's owner; null where it has none to act on.</summary>
    public PauseHolds? OwnerPause { get; init; }
}

/// <summary>What a thing waits for, as far as that settles what may be done to it.</summary>
public enum Stands
{
    /// <summary>Nothing to be done to it but to speak and to archive.</summary>
    Idle,
    Gate,
    Escalated,
    OverBudget,
    HeldMerge,

    /// <summary>Stopped until it is resumed: at a limit, or stalled.</summary>
    Stopped,
    UnderWay,
    Finished,
    Archived,
}

/// <summary>A thing as the list of its acts needs it told, whatever the thing is.</summary>
public sealed record ActState(Stands Stands)
{
    public string? Message { get; init; }

    /// <summary>The page is a paired device's, which raises no budget.</summary>
    public bool Paired { get; init; }

    public bool Resume { get; init; }

    public string? ResumeTip { get; init; }

    /// <summary>A fork holds the task, so its gate is not approved.</summary>
    public bool ForkHeld { get; init; }

    public string? DeclineTip { get; init; }

    public bool Archive { get; init; }

    public string? ArchiveTip { get; init; }

    /// <summary>Why approval is not offered at a gate, and its tip; null where it is offered.</summary>
    public (string Label, string Tip)? Unapproved { get; init; }

    /// <summary>The budget offered to be added, as shown.</summary>
    public string Amount { get; init; } = "";

    /// <summary>Its merge waits its turn in a merge queue, so a merge asked for now would be refused.</summary>
    public bool Queued { get; init; }

    /// <summary>It is open and has a budget, so more may be added whatever it waits for.</summary>
    public bool MayAdd { get; init; }

    /// <summary>What holds the thing; null where it is offered no pause act.</summary>
    public PauseHolds? Pause { get; init; }
}

/// <summary>A Specialist as the list of its acts needs it told.</summary>
public sealed record SpecialistActState
{
    /// <summary>Its state on this machine; null where it cannot be read or cannot be acted on here.</summary>
    public SpecialistControlState? Control { get; init; }

    public string? Message { get; init; }

    /// <summary>The page is a paired device's, which neither rescans nor archives a Specialist.</summary>
    public bool Paired { get; init; }

    /// <summary>Its last turn failed, and neither the provider nor a spending limit holds the next one.</summary>
    public bool TurnFailed { get; init; }

    /// <summary>What holds it; null where that is not known.</summary>
    public PauseHolds? Pause { get; init; }
}

/// <summary>The one list of what may be done to a thing in each state, in the order it is offered.</summary>
public static class Acts
{
    public static IReadOnlyList<Act> For(ActState state)
    {
        var acts = new List<Act>();
        switch (state.Stands)
        {
            case Stands.Gate:
                acts.Add(state.ForkHeld
                    ? new Act(ActKind.Approve, "Approve", "A fork holds this task", Main: true, Disabled: true)
                    : state.Unapproved is { } why
                        ? new Act(ActKind.Approve, why.Label, why.Tip, Withheld: true)
                        : new Act(ActKind.Approve, "Approve", Main: true));
                acts.Add(new Act(ActKind.SendBack, "Send back", "The note goes to the agent"));
                break;
            case Stands.Escalated:
                acts.Add(new Act(ActKind.Retry, "Retry", "Run the failed work again", Main: true));
                acts.Add(new Act(ActKind.RetryWithNote, "Retry with a note"));
                break;
            case Stands.OverBudget when !state.Paired:
                acts.Add(new Act(ActKind.AddBudget, $"Add {state.Amount}", "Weighted tokens; the task resumes", Main: true));
                acts.Add(new Act(ActKind.OtherAmount, "Other amount"));
                break;
            case Stands.HeldMerge when !state.Queued:
                acts.Add(new Act(ActKind.Merge, "Merge", "Merge into the current branch", Main: true));
                break;
            case Stands.Stopped or Stands.UnderWay when state.Resume:
                acts.Add(new Act(ActKind.Resume, "Resume", state.ResumeTip, Main: true));
                break;
            case Stands.Archived:
                acts.Add(new Act(ActKind.Unarchive, "Unarchive", Main: true));
                break;
            default:
                break;
        }

        if (state.Stands == Stands.Finished && state.Archive)
        {
            acts.Add(new Act(ActKind.Archive, "Archive", state.ArchiveTip, Main: true));
        }

        if (state.Message is { } message)
        {
            acts.Add(new Act(ActKind.Message, message, Main: acts.Count == 0));
        }

        // At a stop for the task's own budget the adding is above, and takes the main place. Elsewhere it never does.
        if (state.MayAdd && !state.Paired && state.Stands is not (Stands.OverBudget or Stands.Finished or Stands.Archived or Stands.HeldMerge))
        {
            acts.Add(new Act(ActKind.OtherAmount, "Add budget", "Weighted tokens"));
        }

        AddPauses(acts, state.Pause);

        if (state.Stands is not (Stands.Finished or Stands.Archived) && state.Archive)
        {
            acts.Add(new Act(ActKind.Archive, "Archive", state.ArchiveTip));
        }

        if (state.Stands is Stands.Gate or Stands.Escalated or Stands.OverBudget or Stands.HeldMerge or Stands.Stopped or Stands.UnderWay)
        {
            acts.Add(new Act(ActKind.Decline, "Decline", state.DeclineTip));
        }

        return acts;
    }

    /// <summary>
    /// The main act is first: Activate, a Confirm that waits, Retry, a Resume that can be pressed, or Message. A
    /// Specialist's pauses are not added by <see cref="AddPauses"/>, so that Confirm and Retry stay ahead of Resume.
    /// </summary>
    public static IReadOnlyList<Act> For(SpecialistActState state)
    {
        var acts = new List<Act>();
        void Add(ActKind kind, string label, string? tip = null) => acts.Add(new Act(kind, label, tip));

        var control = state.Control;
        var standing = control?.Standing;
        var active = standing is { Active: true, Archived: false };
        var difference = standing is { Archived: false, Difference: not null };
        var waits = active && difference && !standing!.Declined;
        var parentHolds = state.Pause?.Parents.Count > 0;

        if (difference && !active)
        {
            Add(ActKind.Activate, "Activate");
        }

        if (waits)
        {
            Add(ActKind.Confirm, "Confirm");
            acts.Add(new Act(ActKind.Decline, "Decline") { Ends = false });
        }

        if (state.TurnFailed && active && !standing!.Paused && !parentHolds && standing.CannotRun() is null)
        {
            Add(ActKind.Retry, "Retry", "Give the turn again");
        }

        var resume = !active || !(standing!.Paused || parentHolds) ? null
            : parentHolds ? new Act(ActKind.Resume, "Resume", state.Pause!.ResumeRefusal, Withheld: true)
            : new Act(ActKind.Resume, "Resume", "Lift its pause");
        if (resume is { Withheld: false })
        {
            acts.Add(resume);
        }

        if (state.Message is { } message)
        {
            Add(ActKind.Message, message);
        }

        if (resume is { Withheld: true })
        {
            acts.Add(resume);
        }

        if (active && difference && standing!.Declined)
        {
            Add(ActKind.Confirm, "Confirm");
        }

        if (active)
        {
            if (control!.Pause is null)
            {
                Add(ActKind.Pause, "Pause", "What runs goes to its next safe point");
            }

            // A paused one is aborted again, to end what could not be ended.
            Add(ActKind.Abort, "Abort", "Pause, and end what runs now");
            if (control.Rescan is null)
            {
                Add(ActKind.Rescan, "Rescan");
            }

            acts.Add(new Act(ActKind.Archive, "Archive", control.Archive, Disabled: control.Archive is not null) { Ends = true });
        }

        if (state.Paired)
        {
            acts.RemoveAll(a => a.Kind is not (ActKind.Activate or ActKind.Confirm or ActKind.Decline or ActKind.Message or ActKind.Retry
                or ActKind.Resume or ActKind.Pause or ActKind.Abort));
        }

        if (acts.Count > 0 && acts[0] is { Withheld: false, Kind: ActKind.Activate or ActKind.Confirm or ActKind.Retry or ActKind.Resume or ActKind.Message } first
            && (first.Kind != ActKind.Confirm || waits))
        {
            acts[0] = first with { Main = true };
        }

        return acts;
    }

    /// <summary>The acts on a Specialist that the machine's page offers in this state and this page does not.</summary>
    public static IReadOnlyList<Act> AtTheMachine(SpecialistActState state)
    {
        var here = For(state).Select(act => act.Kind).ToHashSet();
        return [.. For(state with { Paired = false }).Where(act => !here.Contains(act.Kind))];
    }

    public static IReadOnlyList<Act> For(PlanActState state)
    {
        var acts = new List<Act>();
        void Add(ActKind kind, string label, string? tip = null, bool disabled = false, string? part = null) =>
            acts.Add(new Act(kind, label, tip, Main: acts.Count == 0, Disabled: disabled, Part: part));

        if (state.Unapproved)
        {
            // A plan with no budget of its own is given one with its approval, which is raising one.
            Add(ActKind.Approve, "Approve", state.Paired && !state.Budgeted ? "Budgeted at the machine" : null, disabled: state.Refused || !state.Budgeted);
            if (!state.Paired)
            {
                Add(ActKind.OtherBudget, "Other budget", disabled: state.Refused);
            }
        }

        if (state.Landing)
        {
            var label = state.Unanswered switch
            {
                0 => "Approve",
                1 => "1 choice to answer",
                var count => $"{count} choices to answer",
            };
            Add(ActKind.Approve, label, "Lands this work on the repository's branch", disabled: state.Unanswered > 0 || state.ForkHeld);
            Add(ActKind.SendBack, "Send back", "The note goes to the owner");
        }

        if (state.ApproveAgain)
        {
            Add(ActKind.ApproveAgain, "Approve again", "Lands this work on the repository's branch");
        }

        if (state.FailedChecks)
        {
            Add(ActKind.CheckAgain, "Rerun failed checks", "Runs what failed or was left unrun, on the commit that failed");
        }

        foreach (var letter in state.Yours)
        {
            Add(ActKind.CompleteStep, letter == state.Step ? "Complete step" : $"Complete {letter}", part: letter);
            Add(ActKind.FailStep, letter == state.Step ? "Fail step" : $"Fail {letter}", "The note says what did not work", part: letter);
        }

        if (state.Amount is { } amount && !state.Paired)
        {
            Add(ActKind.AddBudget, $"Add {amount}", "Weighted tokens");
            Add(ActKind.OtherAmount, "Other amount");
        }

        if (state.Message is { } message)
        {
            Add(ActKind.Message, message);
        }

        if (state.Amount is null && state.MayAddBudget && !state.Paired)
        {
            Add(ActKind.OtherAmount, "Add budget", "Weighted tokens");
        }

        if (state.MayCheckAll && !state.Paired)
        {
            // Rarely needed: it never takes the main place from the act the plan waits for.
            acts.Add(new Act(ActKind.CheckAllAgain, "Rerun all checks", "Runs every check at the tip, passed ones too"));
        }

        AddPauses(acts, state.Pause);

        var owner = state.OwnerPause;
        if (owner is { Parents.Count: > 0 })
        {
            acts.Add(new Act(ActKind.ResumeOwner, "Resume owner", owner.ResumeRefusal, Withheld: true));
        }
        else if (owner is { Own: true })
        {
            acts.Add(new Act(ActKind.ResumeOwner, "Resume owner"));
        }

        if (state.Landing)
        {
            acts.Add(new Act(ActKind.Revert, "Revert…", "The work is kept under a tag", Main: acts.Count == 0));
        }

        if (owner is { Own: false })
        {
            acts.Add(new Act(ActKind.PauseOwner, "Pause owner", "Its turn runs to its end"));
        }

        if (owner is not null)
        {
            acts.Add(new Act(ActKind.AbortOwner, "Abort owner", "Ends its turn now"));
        }

        if (state.Decline)
        {
            Add(ActKind.Decline, "Decline", state.DeclineTip);
        }

        // It ends the step, so it is last and apart, and is never the main act.
        foreach (var letter in state.Droppable)
        {
            acts.Add(new Act(ActKind.DropStep, letter == state.Step ? "Drop step" : $"Drop {letter}", "Gives it up, so that nothing waits on it", Part: letter) { Ends = true });
        }

        return acts;
    }

    /// <summary>
    /// The acts of a pause. A node with its own pause has Resume as its one main act, first; while a parent holds it,
    /// Resume is withheld whether or not it has a pause of its own, as the command would refuse it. It takes the place
    /// of the Resume of a task that stands stopped.
    /// </summary>
    private static void AddPauses(List<Act> acts, PauseHolds? holds)
    {
        if (holds is null)
        {
            return;
        }

        if (holds.Held)
        {
            var stopped = acts.RemoveAll(a => a.Kind == ActKind.Resume) > 0;
            if (holds.ResumeRefusal is { } parent)
            {
                acts.Add(new Act(ActKind.Resume, "Resume", parent, Withheld: true));
            }
            else
            {
                for (var i = 0; i < acts.Count; i++)
                {
                    acts[i] = acts[i] with { Main = false };
                }

                acts.Insert(0, new Act(ActKind.Resume, "Resume", stopped ? "Lift its pause and go on" : "Lift its pause", Main: true));
            }
        }

        if (!holds.Own)
        {
            acts.Add(new Act(ActKind.Pause, "Pause", "What runs goes to its next safe point"));
        }

        acts.Add(new Act(ActKind.Abort, "Abort", "Pause, and end what runs now"));
    }

    /// <summary>The act an agent names, as the toolbar words it; null for any the toolbar's list does not hold for suggestion.</summary>
    public static ActKind? OfSuggestion(string name) => name switch
    {
        "complete step" => ActKind.CompleteStep,
        "approve" => ActKind.Approve,
        "send back" => ActKind.SendBack,
        "retry" => ActKind.Retry,
        "retry with a note" => ActKind.RetryWithNote,
        "add budget" => ActKind.AddBudget,
        "merge" => ActKind.Merge,
        "resume" => ActKind.Resume,
        "archive" => ActKind.Archive,
        "message" => ActKind.Message,
        _ => null,
    };

    /// <summary>How a task stands, for the list above.</summary>
    public static Stands StandsOf(TaskView task) => task switch
    {
        { Outcome: TaskOutcome.AwaitingGate } => Stands.Gate,
        { GivenUp: true, Outcome: TaskOutcome.Approved } => Stands.Finished,
        { MergeWaits: true } => Stands.HeldMerge,
        { Finished: true } or { GivenUp: true } => Stands.Finished,
        { ProviderStop: not null } or { Outcome: TaskOutcome.Paused } => Stands.Stopped,
        { Outcome: TaskOutcome.Escalated } => Stands.Escalated,
        { BudgetStop: { Until: null, Plan: null } } => Stands.OverBudget,
        { BudgetStop: not null } => Stands.Stopped,
        { WaitsOnAnswers: true } => Stands.UnderWay,
        { Outcome: TaskOutcome.Running, EventCount: > 0, DrivenBy: null } => Stands.Stopped,
        { Outcome: TaskOutcome.Running, EventCount: > 0 } => Stands.UnderWay,
        _ => Stands.Idle,
    };
}
