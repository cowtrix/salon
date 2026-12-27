using System.Text.Json;

namespace Salon.Core;

/// <summary>The marks of the inputs an observation of a repository's Specialists is read from.</summary>
/// <param name="Head">The commit checked out in the main checkout.</param>
/// <param name="Ancestry">git's records of what a commit is, which <c>git replace</c> changes while its id stands.</param>
/// <param name="Activations">The stamp of the activations file.</param>
public sealed record SpecialistMarks(string Head, string Ancestry, string Activations);

/// <summary>What a scan of one Specialist's events came to.</summary>
public enum SpecialistScanOutcome
{
    /// <summary>Nothing to write, and so no lock to take.</summary>
    Unchanged,

    /// <summary>To be kept, or the same work is done at every look. It tells nothing and earns no turn.</summary>
    Moved,

    /// <summary>To be kept, with the reasons it adds.</summary>
    ToTell,
}

public static class SpecialistObservationRules
{
    /// <summary>How long marks alone are believed, since a mark can miss a write.</summary>
    public static readonly TimeSpan Believed = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Whether what was read at <paramref name="readAt"/> under <paramref name="read"/> still holds at
    /// <paramref name="time"/>, the inputs now marked <paramref name="now"/>.
    /// </summary>
    public static bool Holds(SpecialistMarks read, DateTimeOffset readAt, SpecialistMarks now, DateTimeOffset time) =>
        read == now && time >= readAt && time - readAt < Believed;

    /// <summary>
    /// What a scan came to, by what is held before it and what it found is to be held. Only the state is judged: a
    /// scan may still have something to say of a lost baseline, or of reasons that already wait.
    /// </summary>
    public static SpecialistScanOutcome Came(SpecialistInbox before, SpecialistInbox found) =>
        found.LastReason != before.LastReason ? SpecialistScanOutcome.ToTell
        : found.Cursor == before.Cursor
            && found.FeedbackHeard == before.FeedbackHeard
            && found.LastBatch == before.LastBatch
            && found.Tasks.Count == before.Tasks.Count
            && found.Tasks.All(task => before.Tasks.TryGetValue(task.Key, out var mark) && mark == task.Value)
            && found.Waits.SequenceEqual(before.Waits)
            // A reason holds lists, which records compare by reference.
            && JsonSerializer.Serialize(found.Reasons) == JsonSerializer.Serialize(before.Reasons)
            ? SpecialistScanOutcome.Unchanged
            : SpecialistScanOutcome.Moved;
}
