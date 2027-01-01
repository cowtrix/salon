using System.Security.Cryptography;
using System.Text;

namespace Salon.Core;

/// <summary>
/// An agent's word that it recommends the person approve something that waits on them, in that agent's log. It
/// approves nothing, starts nothing and gives no one a turn.
/// </summary>
public sealed record RecommendationMade : TaskEvent
{
    /// <summary>The address of the task, gate, plan or proposal.</summary>
    public required string Target { get; init; }

    /// <summary>What it holds for, as <see cref="Recommendable"/> gave it when it was made.</summary>
    public required string HoldsFor { get; init; }

    public required string Reason { get; init; }

    /// <summary>The checkout it was made in: one of another checkout does not count.</summary>
    public required string Checkout { get; init; }

    /// <summary>Only shown: no task, plan or proposal reads it.</summary>
    public override bool Passable => true;
}

/// <summary>The agent took its own recommendation of a target back.</summary>
public sealed record RecommendationWithdrawn : TaskEvent
{
    public required string Target { get; init; }

    public required string Checkout { get; init; }

    /// <summary>Only takes back what is only shown.</summary>
    public override bool Passable => true;
}

/// <summary>How a recommendation stands against what it names.</summary>
public enum RecommendationStanding
{
    /// <summary>What it was made for still waits, unchanged.</summary>
    Current,

    /// <summary>It still waits, and the work has changed since.</summary>
    Stale,

    /// <summary>It no longer waits on the person.</summary>
    Over,
}

/// <summary>
/// What waits on the person and may be recommended. Each method takes what is known of one thing and gives what a
/// recommendation of it would hold for now; null where it does not wait on the person. The values are plain, so that
/// whoever reads a repository and whoever holds only what a page shows ask the same rule.
/// </summary>
public static class Recommendable
{
    public const string Read = "read_waiting";
    public const string Recommend = "recommend";
    public const string Withdraw = "withdraw_recommendation";

    public static IReadOnlyList<string> Tools { get; } = [Read, Recommend, Withdraw];

    /// <summary>The longest a reason may be, in characters.</summary>
    public const int ReasonLimit = 120;

    /// <summary>A task waiting at a gate that the person decides.</summary>
    /// <param name="gate">The gate step it waits at; null where it waits at none.</param>
    /// <param name="goesToDesk">Whether that gate is answered by the Desk.</param>
    /// <param name="opened">The record of the task's log that last opened the gate.</param>
    /// <param name="head">The commit salon holds for the task's branch, which is what an approval would take.</param>
    /// <param name="finalGate">Whether the gate is the workflow's last step, where salon commits the summary after it opens.</param>
    /// <param name="summaryRecorded">Whether that commit has been made.</param>
    public static string? Task(
        TaskOutcome outcome, string? gate, bool goesToDesk, long? opened, string? head, bool finalGate, bool summaryRecorded) =>
        outcome == TaskOutcome.AwaitingGate && gate is not null && !goesToDesk && opened is { } record && head is not null
            && (summaryRecorded || !finalGate)
            ? $"{DraftActs.GateSubject(gate, record)}, commit {head}"
            : null;

    /// <summary>A plan's landing at a gate.</summary>
    /// <param name="landing">The landing that is ready at the tip of the plan's branch; null where none is.</param>
    /// <param name="approving">The landing the person has approved and salon has not yet merged.</param>
    public static string? Landing(PlanLanding? landing, PlanLanding? approving) =>
        landing is { } ready && approving?.Gate != ready.Gate ? DraftActs.LandingSubject(ready.Gate, ready.Commit) : null;

    /// <summary>An open proposal. A revised one is another proposal, with its own address.</summary>
    public static string? Proposal(Proposal proposal) =>
        proposal is { Open: true, Claimed: false } ? $"proposal {proposal.Asked.Id}" : null;

    /// <summary>A plan that is not approved yet.</summary>
    /// <param name="document">The text of its document as the checkout has it; null where there is none to approve.</param>
    public static string? Plan(bool approved, bool declined, bool finished, string? document) =>
        !approved && !declined && !finished && document is not null
            ? $"plan document {Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(document.TrimStart('\uFEFF').ReplaceLineEndings("\n"))))[..16].ToLowerInvariant()}"
            : null;

    /// <summary>A change to a running plan.</summary>
    /// <param name="change">The number of the change that waits; null where none does.</param>
    public static string? Change(bool approved, bool declined, bool finished, int? change) =>
        approved && !declined && !finished && change is { } number ? $"plan change {number}" : null;

    /// <summary>How a recommendation that holds for <paramref name="holdsFor"/> stands, where its target now gives <paramref name="now"/>.</summary>
    public static RecommendationStanding Standing(string holdsFor, string? now) =>
        now is null ? RecommendationStanding.Over
        : string.Equals(holdsFor, now, StringComparison.Ordinal) ? RecommendationStanding.Current
        : RecommendationStanding.Stale;

    /// <summary>
    /// The mark <c>read_waiting</c> gives for what a recommendation would hold for. It names the target too, so that
    /// the mark of one thing is not taken for another's.
    /// </summary>
    public static string Mark(string target, string holdsFor) => $"{target}: {holdsFor}";
}
