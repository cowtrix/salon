using Salon.Core;

namespace Salon.UI;

/// <summary>
/// The moves a page may ask to have made on a plan: the user's decisions, which a terminal makes with
/// <c>salon plan</c>. A repository is named by its key. Each answers with whether it went through and what to tell
/// the user; a refusal is not done, with the reason. A host that makes no moves leaves each to refuse.
/// </summary>
public interface IPlanMoves
{
    /// <summary>
    /// Approves a plan that was never approved, as its document is committed, with the territory it names. The budget
    /// is used in place of any other; null takes the document's, else the one worked out from the plan's steps.
    /// </summary>
    Task<CommandOutcome> ApprovePlanAsync(string repository, Address plan, long? budget) => Refused();

    /// <summary>Marks a human step or part of the plan, named by its letter, done. The note may be empty.</summary>
    Task<CommandOutcome> MarkStepDoneAsync(string repository, Address plan, string letter, string note) => Refused();

    /// <summary>Drops a failed human step or part of an approved plan, as <c>salon plan drop</c> does.</summary>
    Task<CommandOutcome> DropStepAsync(string repository, Address plan, string letter, string note) => Refused();

    /// <summary>Records that a human step or part of an approved plan failed, as <c>salon plan fail</c> does.</summary>
    Task<CommandOutcome> FailStepAsync(string repository, Address plan, string letter, string note) => Refused();

    /// <summary>Marks a follow-up record done, failed or dropped, as <c>salon followup</c> does.</summary>
    Task<CommandOutcome> MarkFollowUpAsync(string repository, Address followUp, FollowUpMarkKind kind, string note) => Refused();

    /// <summary>
    /// Approves the landing that waits. Done when it lands, or when the approval is recorded and the server will
    /// land it; not done, though recorded, when it could not be merged as things stand.
    /// </summary>
    /// <param name="shown">
    /// The <see cref="Salon.Core.PlanLandingView.Commit"/> of the landing the decision was made on: it is refused where
    /// another landing waits, or none. Null names no landing. So for sending back and reverting.
    /// </param>
    Task<CommandOutcome> ApproveLandingAsync(string repository, Address plan, string? shown = null) => Refused();

    /// <summary>
    /// Answers a choice that the plan asks, named by its letter, with an option's letter or else words, in place of
    /// any answer given before.
    /// </summary>
    Task<CommandOutcome> AnswerChoiceAsync(string repository, Address plan, string choice, string? option, string? words) => Refused();

    /// <summary>Sends the landing that waits back with a note saying what is to change.</summary>
    Task<CommandOutcome> SendBackLandingAsync(string repository, Address plan, string note, string? shown = null) => Refused();

    /// <summary>Reverts the landing that waits, which sets the stretch back. The reason may be empty.</summary>
    Task<CommandOutcome> RejectLandingAsync(string repository, Address plan, string reason, string? shown = null) => Refused();

    /// <summary>Approves the change to the plan that waits, named by its number.</summary>
    Task<CommandOutcome> ApproveChangeAsync(string repository, Address plan, int number) => Refused();

    /// <summary>Declines the change to the plan that waits, named by its number. The reason may be empty.</summary>
    Task<CommandOutcome> RejectChangeAsync(string repository, Address plan, int number, string reason) => Refused();

    /// <summary>
    /// Runs the plan's failed checks again, on the commit they failed at. Done when they are under way: what they
    /// say is recorded in the plan's log.
    /// </summary>
    Task<CommandOutcome> RecheckAsync(string repository, Address plan) => Refused();

    /// <summary>Runs every check at the tip of an approved plan's branch, whether or not one failed.</summary>
    Task<CommandOutcome> RecheckAllAsync(string repository, Address plan) => Refused();

    /// <summary>Adds tokens to the plan's budget.</summary>
    Task<CommandOutcome> AddPlanBudgetAsync(string repository, Address plan, long tokens) => Refused();

    /// <summary>
    /// Declines the plan, which ends it and each of its tasks still under way. The reason may be empty. Not done
    /// when a task could not be ended, though the plan is declined: asking again ends what is left.
    /// </summary>
    Task<CommandOutcome> DeclineAsync(string repository, Address plan, string reason) => Refused();

    private static Task<CommandOutcome> Refused() => Task.FromResult(new CommandOutcome(false, "This server cannot do that."));
}
