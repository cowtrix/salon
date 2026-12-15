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
}

/// <param name="Main">The one prominent act, first in its list.</param>
/// <param name="Withheld">Not to be had now: the label says why, and nothing is pressed.</param>
public sealed record Act(ActKind Kind, string Label, string? Tip = null, bool Main = false, bool Withheld = false)
{
    /// <summary>Whether it ends the thing: such an act is last, apart, and asks again.</summary>
    public bool Ends => Kind == ActKind.Decline;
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

    public bool Resume { get; init; }

    public string? ResumeTip { get; init; }

    public string? DeclineTip { get; init; }

    public bool Archive { get; init; }

    public string? ArchiveTip { get; init; }

    /// <summary>Why approval is not offered at a gate, and its tip; null where it is offered.</summary>
    public (string Label, string Tip)? Unapproved { get; init; }

    /// <summary>The budget offered to be added, as shown.</summary>
    public string Amount { get; init; } = "";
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
                acts.Add(state.Unapproved is { } why
                    ? new Act(ActKind.Approve, why.Label, why.Tip, Withheld: true)
                    : new Act(ActKind.Approve, "Approve", Main: true));
                acts.Add(new Act(ActKind.SendBack, "Send back", "The note goes to the agent"));
                break;
            case Stands.Escalated:
                acts.Add(new Act(ActKind.Retry, "Retry", "Run the failed step again", Main: true));
                acts.Add(new Act(ActKind.RetryWithNote, "Retry with a note"));
                break;
            case Stands.OverBudget:
                acts.Add(new Act(ActKind.AddBudget, $"Add {state.Amount}", "Weighted tokens; the task resumes", Main: true));
                acts.Add(new Act(ActKind.OtherAmount, "Other amount"));
                break;
            case Stands.HeldMerge:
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

    /// <summary>How a task stands, for the list above.</summary>
    public static Stands StandsOf(TaskView task) => task switch
    {
        { Outcome: TaskOutcome.AwaitingGate } => Stands.Gate,
        { GivenUp: true, Outcome: TaskOutcome.Approved } => Stands.Finished,
        { MergeWaits: true } => Stands.HeldMerge,
        { Finished: true } or { GivenUp: true } => Stands.Finished,
        { ProviderStop: not null } => Stands.Stopped,
        { Outcome: TaskOutcome.Escalated } => Stands.Escalated,
        { BudgetStop: { Until: null, Plan: null } } => Stands.OverBudget,
        { BudgetStop: not null } => Stands.Stopped,
        { WaitsOnAnswers: true } => Stands.UnderWay,
        { Outcome: TaskOutcome.Running, EventCount: > 0, DrivenBy: null } => Stands.Stopped,
        { Outcome: TaskOutcome.Running, EventCount: > 0 } => Stands.UnderWay,
        _ => Stands.Idle,
    };
}
