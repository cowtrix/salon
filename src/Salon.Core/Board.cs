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
    /// <summary>Counts up from 1 in the order posted, so a reader's mark is the id of the last post it was given.</summary>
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

    /// <summary>The active posts by others that came after the reader's mark, in the order posted.</summary>
    /// <param name="given">The id of the last post the reader was given, or 0.</param>
    public static IReadOnlyList<BoardPost> Unread(IEnumerable<BoardPost> posts, BoardAgent reader, long given, DateTimeOffset now) =>
        [.. posts.Where(p => p.Id > given && IsActive(p, now) && !p.Author.Equals(reader))];

    private static string Written(DateTimeOffset at) => at.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture);
}
