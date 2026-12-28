using System.Globalization;
using System.Text.Json;
using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// The board's tools as one agent calls them, whatever kind of agent it is. How often it may post is the caller's to
/// count.
/// </summary>
/// <param name="open">The repository's board. Throws where the agent can reach none.</param>
internal sealed class BoardCalls(BoardAgent agent, TimeProvider time, Func<ProjectBoard> open, Func<IRepository> repository)
{
    /// <summary>What the call answers: the answer, or why it is refused.</summary>
    /// <param name="spent">Why the agent may post no more, or null while it may.</param>
    public (string Text, bool Refused) Call(string tool, IReadOnlyList<string> select, string? spent)
    {
        try
        {
            return tool switch
            {
                BoardTools.Post when select.Count == 6 => spent is null ? Post(select) : No(spent),
                BoardTools.Read when select.Count == 2 => Read(expired: select[0] == "yes", before: select[1]),
                BoardTools.Withdraw when select.Count == 1 => Withdraw(select[0]),
                _ => No("That is not how this tool is called."),
            };
        }
        catch (Exception e) when (e is BoardException or SalonSetupException or SourceControlException or IOException or UnauthorizedAccessException)
        {
            return No(e.Message);
        }
    }

    private (string, bool) Post(IReadOnlyList<string> select)
    {
        DateTimeOffset? expires = null;
        if (select[1].Trim() is { Length: > 0 } days)
        {
            if (!int.TryParse(days, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var count) || Math.Abs((long)count) > 100_000)
            {
                return No("Give `days` as a whole number of days.");
            }

            expires = time.GetUtcNow().AddDays(count);
        }

        var tags = new List<BoardAgent>();
        var named = Lines(select[2]);
        if (named.Count > 0)
        {
            var specialists = Specialists();
            foreach (var tag in named)
            {
                if (BoardTools.Tagged(tag, specialists) is not { } tagged)
                {
                    return No($"'{(tag.Length <= 60 ? tag : tag[..60])}' is no one a post can tag. Tag `desk`, a Specialist by name, or a plan's owner by the plan's address.");
                }

                tags.Add(tagged);
            }
        }

        var post = open().Post(new BoardDraft(agent, select[0])
        {
            Expires = expires,
            Tags = [.. tags.Distinct()],
            Plans = Lines(select[3]),
            Tasks = Lines(select[4]),
            Paths = Lines(select[5]),
        });
        return ($"Posted as post {post.Id}. It gives no one a turn.", false);
    }

    /// <summary>Marks nothing given: what a turn was not told of is told to a later one, though read here.</summary>
    private (string, bool) Read(bool expired, string before)
    {
        long? below = null;
        if (before.Trim().TrimStart('#') is { Length: > 0 } given)
        {
            if (!long.TryParse(given, NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            {
                return No("Give `before` as the number of a post.");
            }

            below = id;
        }

        var posts = open().All();
        IReadOnlyList<BoardPost> Standing(PostStanding standing) => [.. posts.Where(p => p.Standing == standing).Select(p => p.Post)];
        return (BoardTelling.Page(Standing(PostStanding.Active), expired ? Standing(PostStanding.Expired) : null, agent, below), false);
    }

    private (string, bool) Withdraw(string given)
    {
        if (!long.TryParse(given.Trim().TrimStart('#'), NumberStyles.None, CultureInfo.InvariantCulture, out var id))
        {
            return No("Give the number of the post.");
        }

        open().Withdraw(id, agent);
        return ($"Withdrew post {id}.", false);
    }

    private IReadOnlyList<string> Specialists()
    {
        var opened = repository();
        return
        [
            .. opened.ListFilesAt(opened.Head(), SpecialistDefinition.Folder)
                .Where(path => path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .Select(path => Path.GetFileNameWithoutExtension(path)),
        ];
    }

    private static IReadOnlyList<string> Lines(string given) =>
        given.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static (string, bool) No(string why) => (why, true);
}

/// <summary>
/// The project board as one lasting agent has it: what a turn is told of it, and its tools. Posting writes the
/// board and nothing else, so it gives no one a turn.
/// </summary>
/// <param name="conversation">The folder of the agent's conversation, where what it was shown is recorded.</param>
internal sealed class RoomBoard(
    string dataFolder, string repositoryKey, string conversation, BoardAgent agent, TimeProvider time,
    Func<BoardConfig> config, Func<IRepository> repository)
{
    public const string RecordFileName = "board.json";

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private readonly object _gate = new();
    private readonly BoardCalls _calls = new(agent, time, () => new ProjectBoard(dataFolder, repositoryKey, config(), time), repository);
    private int _turn;
    private int _posted;

    /// <summary>The posts shown by the turn that began when the conversation was answered up to <paramref name="Answered"/>.</summary>
    private sealed record Kept(long Answered, IReadOnlyList<long> Shown);

    /// <summary>
    /// What this turn is told of the posts not yet given, or null. What the turn before showed is marked given here,
    /// and only where a turn has answered since: one that failed leaves its posts unread.
    /// </summary>
    public string? Told(ConversationState state)
    {
        try
        {
            lock (_gate)
            {
                var kept = Recorded();

                // A failed turn showed its posts to that turn alone, also where the board then cannot be read.
                if (kept is not null && state.AnsweredUpTo <= kept.Answered)
                {
                    Record(kept with { Shown = [] });
                }

                var board = Open();
                if (kept is { Shown.Count: > 0 } && state.AnsweredUpTo > kept.Answered)
                {
                    var there = board.Active().Concat(board.Expired()).Concat(board.Archived()).Select(p => p.Id).ToHashSet();
                    board.MarkGiven(agent, [.. kept.Shown.Where(there.Contains)]);
                }

                var told = BoardTelling.Turn(board.Unread(agent), agent);
                Record(new Kept(state.AnsweredUpTo, told?.Given ?? []));
                return told?.Text;
            }
        }
        catch (Exception e) when (e is BoardException or SalonSetupException or IOException or UnauthorizedAccessException)
        {
            return $"The project board could not be read: {e.Message.ReplaceLineEndings(" ")}";
        }
    }

    /// <summary>
    /// The unread posts that hold a start and that the turn under way has not been shown, told as a turn is told them,
    /// or null. They are recorded as shown by this turn, so they are given once it succeeds. Null too where the board
    /// cannot be read.
    /// </summary>
    public string? Untold()
    {
        try
        {
            lock (_gate)
            {
                var (answered, shown) = ShownThisTurn();

                // Salon's posts hold a start only where tagged to this agent: the rest are told at a turn's beginning.
                var holding = Open().Unread(agent)
                    .Where(p => !shown.Contains(p.Id) && (!p.Author.Equals(BoardAgent.Salon) || p.Tags.Contains(agent)));
                if (BoardTelling.Turn([.. holding], agent) is not { } told)
                {
                    return null;
                }

                Record(new Kept(answered, [.. shown, .. told.Given]));
                return told.Text;
            }
        }
        catch (Exception e) when (e is BoardException or SalonSetupException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public ToolCallResult Call(string tool, IReadOnlyList<string> select)
    {
        try
        {
            lock (_gate)
            {
                if (tool == BoardTools.Post && (ConversationHost.Read(conversation).OpenTurn ?? 0) is var turn && turn != _turn)
                {
                    (_turn, _posted) = (turn, 0);
                }

                var spent = _posted >= BoardTools.MostPostsInATurn ? $"You may post at most {BoardTools.MostPostsInATurn} times in a turn." : null;
                var (text, refused) = _calls.Call(tool, select, spent);
                if (refused)
                {
                    return Refused(text);
                }

                if (tool == BoardTools.Post)
                {
                    _posted++;
                }

                return new ToolCallResult(text, 0);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Refused(e.Message);
        }
    }

    private (long Answered, IReadOnlyList<long> Shown) ShownThisTurn()
    {
        var answered = ConversationHost.Read(conversation).AnsweredUpTo;
        return (answered, Recorded() is { } kept && kept.Answered == answered ? kept.Shown : []);
    }

    private ProjectBoard Open() => new(dataFolder, repositoryKey, config(), time);

    private static ToolCallResult Refused(string why) => new($"Refused: {why}", null, Refused: true);

    private string RecordPath => Path.Combine(conversation, RecordFileName);

    /// <summary>A record that cannot be read counts as none: its posts are then shown again, and none is lost.</summary>
    private Kept? Recorded()
    {
        try
        {
            return File.Exists(RecordPath) && JsonSerializer.Deserialize<Kept>(File.ReadAllText(RecordPath), Json) is { Shown: not null } kept ? kept : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private void Record(Kept kept)
    {
        Directory.CreateDirectory(conversation);
        var pending = RecordPath + ".pending";
        File.WriteAllText(pending, JsonSerializer.Serialize(kept, Json) + "\n");
        File.Move(pending, RecordPath, overwrite: true);
    }
}
