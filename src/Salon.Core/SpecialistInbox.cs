namespace Salon.Core;

/// <summary>How far a Specialist has looked: a commit, and the branch that was checked out, null where none was.</summary>
public sealed record SpecialistBaseline(string? Branch, string Revision);

/// <summary>Something that happened and was heard, kept until a turn has handled it.</summary>
/// <param name="Turn">It earns a turn. One that does not goes along with the next that does.</param>
/// <param name="Matches">The rules that heard it, each with its evidence.</param>
public sealed record SpecialistReason(long Number, bool Turn, IReadOnlyList<ListenerMatch> Matches)
{
    /// <summary>The batch a turn has taken it in; null while it waits for one.</summary>
    public long? Batch { get; init; }
}

/// <summary>The reasons one turn answers.</summary>
public sealed record SpecialistBatch(long Number, IReadOnlyList<SpecialistReason> Reasons);

/// <summary>
/// What has been looked at for one Specialist and what waits for its turns. The two are kept in one write, so that
/// what is looked past is in <see cref="Reasons"/> and is not looked at again.
/// </summary>
/// <param name="Tasks">
/// Per task, the last event of its log looked at, or <see cref="NotItsOwn"/> for a task the Specialist did not delegate.
/// </param>
public sealed record SpecialistInbox(SpecialistBaseline Cursor, IReadOnlyDictionary<string, long> Tasks, IReadOnlyList<SpecialistReason> Reasons)
{
    public const long NotItsOwn = -1;

    /// <summary>
    /// The addresses of the tasks it waits on. A wait's end leaves this list in the write that adds its reason, so
    /// that it gives one turn.
    /// </summary>
    public IReadOnlyList<string> Waits { get; init; } = [];

    /// <summary>
    /// The highest number of a piece of feedback already heard or looked past, moved in the write that adds the reason.
    /// Null until the feedback has been read once, and then nothing given before that read is heard.
    /// </summary>
    public long? FeedbackHeard { get; init; }

    /// <summary>The number last given to a reason.</summary>
    public long LastReason { get; init; }

    /// <summary>The number last given to a batch.</summary>
    public long LastBatch { get; init; }

    /// <summary>The ends of tasks that its waits and listeners have heard, each as <see cref="End"/> words it.</summary>
    public IReadOnlyList<string> Ends { get; init; } = [];

    /// <summary>
    /// The ends of tasks that the news of an open fork has told it of, which its waits and listeners then pass over, so
    /// that it is told of an end once.
    /// </summary>
    public IReadOnlyList<string> ForkEnds { get; init; } = [];

    public static string End(string task, bool merged) => $"{task} {(merged ? "merged" : "unmerged")}";

    public SpecialistInbox Add(IEnumerable<EventMatches> heard)
    {
        var next = LastReason;
        var added = heard
            .Select(h => h with { Matches = [.. h.Matches.Where(m => EndOf(m) is not { } end || !ForkEnds.Contains(end))] })
            .Where(h => h.Matches.Count > 0)
            .Select(h => new SpecialistReason(++next, h.Turn, h.Matches))
            .ToList();
        var ends = added.SelectMany(r => r.Matches).Select(EndOf).OfType<string>().Except(Ends, StringComparer.Ordinal);
        return this with { Reasons = [.. Reasons, .. added], LastReason = next, Ends = [.. Ends, .. ends] };
    }

    /// <summary>The end of a task that a match tells of, or null.</summary>
    public static string? EndOf(ListenerMatch match) => (match.Task, match.Assignment) switch
    {
        ({ } task, "task-landed" or SpecialistListening.WaitMerged) => End(task, merged: true),
        ({ } task, "task-declined" or SpecialistListening.WaitDeclined or SpecialistListening.WaitGivenUp or SpecialistListening.WaitUnapproved) => End(task, merged: false),
        _ => null,
    };

    /// <summary>
    /// The batch a turn took and has not handled, the same again; otherwise all that waits, where any of it earns a
    /// turn. What arrives afterwards is left for the next batch.
    /// </summary>
    public (SpecialistInbox Inbox, SpecialistBatch? Batch) Take()
    {
        if (Reasons.FirstOrDefault(r => r.Batch is not null)?.Batch is { } taken)
        {
            return (this, new(taken, [.. Reasons.Where(r => r.Batch == taken)]));
        }

        if (!Reasons.Any(r => r.Turn))
        {
            return (this, null);
        }

        var number = LastBatch + 1;
        var reasons = Reasons.Select(r => r with { Batch = number }).ToList();
        return (this with { Reasons = reasons, LastBatch = number }, new(number, reasons));
    }

    public SpecialistInbox Handle(long batch) => this with { Reasons = [.. Reasons.Where(r => r.Batch != batch)] };
}
