using System.Globalization;

namespace Salon.Core;

public enum BoardAgentKind
{
    Person,
    Salon,
    Desk,
    Specialist,
    Owner,
    Step,
}

/// <summary>Who writes, is tagged in, reads or withdraws a post on a repository's board.</summary>
/// <param name="Name">The Specialist's name, the plan's address for its owner, or the task's id for a step. Null for the others.</param>
/// <param name="Step">The step's id, for a step of a task.</param>
public sealed record BoardAgent(BoardAgentKind Kind, string? Name = null, string? Step = null)
{
    public static BoardAgent Person { get; } = new(BoardAgentKind.Person);

    public static BoardAgent Salon { get; } = new(BoardAgentKind.Salon);

    public static BoardAgent Desk { get; } = new(BoardAgentKind.Desk);

    public static BoardAgent Specialist(string name) => new(BoardAgentKind.Specialist, name);

    public static BoardAgent Owner(string plan) => new(BoardAgentKind.Owner, plan);

    public static BoardAgent TaskStep(string taskId, string stepId) => new(BoardAgentKind.Step, taskId, stepId);

    /// <summary>Whether a mark is kept of what this reader has been given. A step keeps nothing from one attempt to the next.</summary>
    public bool Lasts => Kind is BoardAgentKind.Desk or BoardAgentKind.Specialist or BoardAgentKind.Owner;

    /// <summary>Specialists' names that differ only in case are one, as their folders are.</summary>
    public bool Equals(BoardAgent? other) =>
        other is not null && Kind == other.Kind && Step == other.Step
        && string.Equals(Name, other.Name, Kind == BoardAgentKind.Specialist ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    public override int GetHashCode() =>
        HashCode.Combine(Kind, Step, Name is null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(Name));

    public override string ToString() => Kind switch
    {
        BoardAgentKind.Person => "the person",
        BoardAgentKind.Salon => "salon",
        BoardAgentKind.Desk => "the Desk",
        BoardAgentKind.Specialist => $"the Specialist {Name}",
        BoardAgentKind.Owner => $"the owner of {Name}",
        _ => $"the step {Step} of {Name}",
    };
}

/// <summary>What a post is asked to say. Where <paramref name="Expires"/> is null it lasts as long as a post may.</summary>
public sealed record BoardDraft(BoardAgent Author, string Text)
{
    public DateTimeOffset? Expires { get; init; }

    public IReadOnlyList<BoardAgent> Tags { get; init; } = [];

    public IReadOnlyList<string> Plans { get; init; } = [];

    public IReadOnlyList<string> Tasks { get; init; } = [];

    public IReadOnlyList<string> Paths { get; init; } = [];
}

public sealed record BoardWithdrawal(BoardAgent By, DateTimeOffset At);

/// <summary>A post as the board holds it.</summary>
public sealed record BoardPost
{
    /// <summary>Counts up from 1 in the order posted. A reader's <see cref="BoardMark"/> names posts by it.</summary>
    public required long Id { get; init; }

    public required BoardAgent Author { get; init; }

    public required string Text { get; init; }

    public required DateTimeOffset At { get; init; }

    public required DateTimeOffset Expires { get; init; }

    public IReadOnlyList<BoardAgent> Tags { get; init; } = [];

    public IReadOnlyList<string> Plans { get; init; } = [];

    public IReadOnlyList<string> Tasks { get; init; } = [];

    public IReadOnlyList<string> Paths { get; init; } = [];

    public BoardWithdrawal? Withdrawn { get; init; }

    /// <summary>
    /// Receipts were recorded from the start of this post, so an agent with none has not been given it since. False for
    /// a post from before there were receipts.
    /// </summary>
    public bool Receipted { get; init; }
}

/// <summary>A post a turn was shown, and when.</summary>
public sealed record BoardShown(long Id, DateTimeOffset At);

/// <summary>One turn of a lasting agent that succeeded, and the posts it was shown, which may be none.</summary>
public sealed record BoardTurn
{
    public required BoardAgent Agent { get; init; }

    public required int Turn { get; init; }

    /// <summary>Tells apart two turns of one number. Never the time of a receipt.</summary>
    public required DateTimeOffset Began { get; init; }

    public required IReadOnlyList<BoardShown> Posts { get; init; }
}

public enum BoardDeliveryState
{
    Given,
    NotYet,
    NoRecord,
}

/// <summary>How a post stands with one agent.</summary>
/// <param name="At">When the agent was given the post. Null unless given.</param>
/// <param name="TurnsSince">The agent's turns that succeeded after the one that gave it the post.</param>
public sealed record BoardDelivery(BoardDeliveryState State, DateTimeOffset? At = null, int TurnsSince = 0);

/// <summary>The first of an agent's turns that was shown a post.</summary>
/// <param name="At">When it was shown the post.</param>
/// <param name="Place">The turn's place among the agent's turns, counted from 0.</param>
public sealed record BoardGiving(DateTimeOffset At, int Place);

/// <summary>One agent's turns, counted, and for each post it was given the turn that gave it.</summary>
public sealed record BoardHistory(int Turns, IReadOnlyDictionary<long, BoardGiving> Given)
{
    public static BoardHistory None { get; } = Of([]);

    /// <param name="turns">One agent's turns, each once, in the order recorded.</param>
    public static BoardHistory Of(IEnumerable<BoardTurn> turns)
    {
        var given = new Dictionary<long, BoardGiving>();
        var count = 0;
        foreach (var turn in turns)
        {
            foreach (var shown in turn.Posts)
            {
                given.TryAdd(shown.Id, new(shown.At, count));
            }

            count++;
        }

        return new(count, given);
    }
}

/// <summary>Which posts a reader was given: every one up to <paramref name="UpTo"/>, and those in <paramref name="Above"/>.</summary>
public sealed record BoardMark(long UpTo, IReadOnlyList<long> Above)
{
    public static BoardMark None { get; } = new(0, []);

    public bool Holds(long id) => id <= UpTo || Above.Contains(id);
}

/// <summary>Which posts are active, archived or unread, and what is refused. The time is always given.</summary>
public static class BoardRules
{
    public const int MaxTextLength = 500;

    /// <summary>The text as a post keeps it, and as its length is counted.</summary>
    public static string Clean(string text) => (text ?? "").ReplaceLineEndings("\n").Trim();

    /// <summary>Why the draft may not be posted at <paramref name="now"/>, or null.</summary>
    public static string? Refusal(BoardDraft draft, DateTimeOffset now, BoardConfig config)
    {
        var length = Clean(draft.Text).Length;
        if (length == 0)
        {
            return "A post may not be empty.";
        }

        if (length > MaxTextLength)
        {
            return $"The post is {length} characters; a post may be at most {MaxTextLength}. Shorten it.";
        }

        if (draft.Expires is not { } expires)
        {
            return null;
        }

        if (expires <= now)
        {
            return $"A post must expire after it is posted. It is {Written(now)}, and the expiry given is {Written(expires)}.";
        }

        var latest = now.AddDays(config.MaxActiveDays);
        return expires > latest
            ? $"A post may be active for at most {config.MaxActiveDays} days, to {Written(latest)}. The expiry given is {Written(expires)}."
            : null;
    }

    /// <summary>The post that a draft with no <see cref="Refusal"/> makes.</summary>
    public static BoardPost Make(BoardDraft draft, long id, DateTimeOffset now, BoardConfig config) => new()
    {
        Id = id,
        Author = draft.Author,
        Text = Clean(draft.Text),
        At = now,
        Expires = draft.Expires?.ToUniversalTime() ?? now.AddDays(config.MaxActiveDays),
        Tags = [.. draft.Tags],
        Plans = [.. draft.Plans],
        Tasks = [.. draft.Tasks],
        Paths = [.. draft.Paths],
        Receipted = true,
    };

    /// <summary>Why <paramref name="by"/> may not withdraw the post, or null.</summary>
    public static string? WithdrawalRefusal(BoardPost post, BoardAgent by)
    {
        if (!by.Equals(BoardAgent.Person) && !by.Equals(post.Author))
        {
            return $"Post {post.Id} is by {post.Author}. Only its author or the person may withdraw it.";
        }

        return post.Withdrawn is null ? null : $"Post {post.Id} is withdrawn already.";
    }

    public static bool IsActive(BoardPost post, DateTimeOffset now) => post.Withdrawn is null && now < post.Expires;

    /// <summary>
    /// Counted from posting, whatever the expiry and any withdrawal. A post still active is not archived, which
    /// arises only where the archive time was shortened after it was posted.
    /// </summary>
    public static bool IsArchived(BoardPost post, DateTimeOffset now, BoardConfig config) =>
        !IsActive(post, now) && now >= post.At.AddDays(config.ArchiveDays);

    /// <summary>No longer active, by expiry or withdrawal, and not yet archived.</summary>
    public static bool IsExpired(BoardPost post, DateTimeOffset now, BoardConfig config) =>
        !IsActive(post, now) && !IsArchived(post, now, config);

    /// <summary>The active posts by others that came after the post <paramref name="given"/>, in the order posted.</summary>
    /// <param name="given">The id up to which the reader was given every post, or 0.</param>
    public static IReadOnlyList<BoardPost> Unread(IEnumerable<BoardPost> posts, BoardAgent reader, long given, DateTimeOffset now) =>
        Unread(posts, reader, new BoardMark(given, []), now);

    /// <summary>The active posts by others that the reader's mark does not hold, in the order posted.</summary>
    public static IReadOnlyList<BoardPost> Unread(IEnumerable<BoardPost> posts, BoardAgent reader, BoardMark mark, DateTimeOffset now) =>
        [.. posts.Where(p => !mark.Holds(p.Id) && IsActive(p, now) && !p.Author.Equals(reader))];

    /// <summary>
    /// The mark with these posts given as well. It moves up over posts that are given, and over those the reader
    /// can never be given: its own, and those no longer active. A post left out keeps the mark below it.
    /// </summary>
    public static BoardMark Marked(
        BoardMark mark, IEnumerable<long> given, IEnumerable<BoardPost> posts, BoardAgent reader, DateTimeOffset now)
    {
        var above = new SortedSet<long>(mark.Above.Concat(given).Where(id => id > mark.UpTo));
        var never = posts.Where(p => !IsActive(p, now) || p.Author.Equals(reader)).Select(p => p.Id).ToHashSet();
        var upTo = mark.UpTo;
        while (above.Remove(upTo + 1) || never.Contains(upTo + 1))
        {
            upTo++;
        }

        above.RemoveWhere(id => id <= upTo);
        return new BoardMark(upTo, [.. above]);
    }

    /// <summary>
    /// Whether the agent was given the post, by its receipts alone: a mark passes posts that were never given, so it
    /// only tells that one has not been given yet.
    /// </summary>
    /// <param name="turns">The turns recorded, each once, in the order recorded.</param>
    public static BoardDelivery Delivery(BoardPost post, BoardAgent agent, IEnumerable<BoardTurn> turns, BoardMark mark, DateTimeOffset now) =>
        Delivery(post, agent, BoardHistory.Of(turns.Where(t => t.Agent.Equals(agent))), mark, now);

    /// <summary>As the other, from the agent's history, so that many posts cost one pass over its turns.</summary>
    /// <param name="history">Of the agent's own turns.</param>
    public static BoardDelivery Delivery(BoardPost post, BoardAgent agent, BoardHistory history, BoardMark mark, DateTimeOffset now) =>
        history.Given.TryGetValue(post.Id, out var first)
            ? new(BoardDeliveryState.Given, first.At, history.Turns - first.Place - 1)
            : new(post.Receipted && Unread([post], agent, mark, now).Count > 0 ? BoardDeliveryState.NotYet : BoardDeliveryState.NoRecord);

    private static string Written(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
}
