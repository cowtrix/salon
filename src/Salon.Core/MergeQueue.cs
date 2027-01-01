using System.Text.Json.Serialization;

namespace Salon.Core;

/// <summary>The gate a plan's place in a merge queue is for.</summary>
/// <param name="Approved">The person approved the landing at the gate.</param>
public sealed record MergeGate(string Gate, bool Approved)
{
    /// <summary>The approved landing has a mend of its conflict that is begun and not merged.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Mending { get; init; }
}

/// <summary>One place in the queue of work that is to merge into a branch.</summary>
/// <param name="Holder">
/// The task's id or the plan's address. It alone tells holders apart: a plan has at most one place in a queue.
/// </param>
/// <param name="Gate">For a plan's place; null for a task's.</param>
/// <param name="ProcessId">The process that works on the place: the one that asked for it last.</param>
public sealed record MergePlace(string Holder, MergeGate? Gate, int ProcessId, DateTimeOffset? ProcessStartedAt);

/// <summary>The queue for one branch of one repository, the head first.</summary>
public sealed record MergeQueue(string Branch, IReadOnlyList<MergePlace> Places);

/// <summary>A queue as the page and <c>salon status</c> show it: one in which someone waits.</summary>
/// <param name="Holders">Those whose place has a process that lives, the head first; two or more.</param>
/// <param name="Doing">What the head is doing; null where its state does not tell.</param>
public sealed record ShownQueue(string Branch, IReadOnlyList<string> Holders, string? Doing);

/// <summary>Where one that waits stands in the queue of <see cref="Branch"/>.</summary>
/// <param name="Place">2 or more: the head waits for no one.</param>
public sealed record MergeWait(string Branch, int Place, int Of)
{
    public const string Waiting = "Waiting to merge";

    public string Said => $"into {Branch}, place {Place} of {Of}";
}

/// <summary>Where a holder stands in a queue.</summary>
/// <param name="Position">1 for the head.</param>
public sealed record MergeTurn(int Position)
{
    public bool Head => Position == 1;
}
