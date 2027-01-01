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
    /// <param name="printed">The posts the answer prints where it is a page of the board, and none otherwise.</param>
    public (string Text, bool Refused) Call(string tool, IReadOnlyList<string> select, string? spent, out IReadOnlyList<long> printed)
    {
        printed = [];
        try
        {
            return tool switch
            {
                BoardTools.Post when select.Count == 6 => spent is null ? Post(select) : No(spent),
                BoardTools.Read when select.Count == 2 => Read(expired: select[0] == "yes", before: select[1], out printed),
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

    /// <summary>
    /// Records and marks nothing: <see cref="RoomBoard"/> records what a lasting agent was answered with, and a step
    /// has no record.
    /// </summary>
    private (string, bool) Read(bool expired, string before, out IReadOnlyList<long> printed)
    {
        printed = [];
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
        var page = BoardTelling.Page(Standing(PostStanding.Active), expired ? Standing(PostStanding.Expired) : null, agent, below);
        printed = page.Printed;
        return (page.Text, false);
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

    /// <summary>
    /// The posts shown by the turn <see cref="Turn"/>, which began when the conversation was answered up to
    /// <paramref name="Answered"/>. An older build records no turn, and goes by the answer alone.
    /// </summary>
    private sealed record Kept(long Answered, IReadOnlyList<long> Shown)
    {
        public int? Turn { get; init; }

        public DateTimeOffset Began { get; init; }

        public IReadOnlyList<BoardShown> ShownAt { get; init; } = [];
    }

    /// <summary>
    /// What this turn, which has not yet begun, is told of the posts not yet given, or null. What an earlier turn left
    /// undone is done first.
    /// </summary>
    public string? Told(ConversationState state)
    {
        try
        {
            lock (_gate)
            {
                var kept = Recorded();

                // This turn is shown only what it is told below: not what was recorded at an earlier telling of it, or by a
                // failed turn of an older build. That goes before the board is opened, which may fail.
                if (kept is { Turn: { } recorded } ? recorded == state.Turns + 1 : kept is not null && state.AnsweredUpTo <= kept.Answered)
                {
                    Record(kept with { Shown = [], ShownAt = [] });
                }

                Settle(kept, state);
                var board = Open();
                var told = BoardTelling.Turn(board.Unread(agent), agent);
                var shown = new Kept(state.AnsweredUpTo, []) { Turn = state.Turns + 1, Began = time.GetUtcNow() };
                Record(Showing(shown, told?.Given ?? []));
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
                var shown = UnderWay();

                // Salon's posts hold a start only where tagged to this agent: the rest are told at a turn's beginning.
                var holding = Open().Unread(agent)
                    .Where(p => !shown.Shown.Contains(p.Id) && (!p.Author.Equals(BoardAgent.Salon) || p.Tags.Contains(agent)));
                if (BoardTelling.Turn([.. holding], agent) is not { } told)
                {
                    return null;
                }

                Record(Showing(shown, told.Given));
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
                var (text, refused) = _calls.Call(tool, select, spent, out var printed);
                if (refused)
                {
                    return Refused(text);
                }

                if (tool == BoardTools.Post)
                {
                    _posted++;
                }

                if (printed.Count > 0)
                {
                    RecordRead(printed);
                }

                return new ToolCallResult(text, 0);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Refused(e.Message);
        }
    }

    /// <summary>
    /// Records the turn that has just succeeded, and marks given what it was shown. A turn that nothing is on record
    /// for was shown no post.
    /// </summary>
    public void TurnSucceeded(int turn, DateTimeOffset began)
    {
        lock (_gate)
        {
            var kept = Recorded();
            if (kept?.Turn == turn)
            {
                Close(kept, turn);
            }
            else
            {
                // Turns since are counted in the order of the lines, so an earlier turn's line goes first.
                Settle(kept, ConversationHost.Read(conversation));
                Open().AddTurn(new BoardTurn { Agent = agent, Turn = turn, Began = began, Posts = [] });
            }
        }
    }

    /// <summary>The record of the turn under way, once what an earlier turn left undone is done.</summary>
    private Kept UnderWay()
    {
        var state = ConversationHost.Read(conversation);
        var turn = state.OpenTurn ?? state.Turns + 1;
        var kept = Recorded();
        Settle(kept, state);
        return kept?.Turn == turn ? kept : new Kept(state.AnsweredUpTo, []) { Turn = turn, Began = time.GetUtcNow() };
    }

    /// <summary>
    /// Records as shown by this turn those of a page's posts that are unread and that it was not shown before. Where
    /// that fails, the agent has its page all the same and the posts stay unread.
    /// </summary>
    private void RecordRead(IReadOnlyList<long> printed)
    {
        try
        {
            var shown = UnderWay();
            var unread = Open().Unread(agent).Select(p => p.Id).ToHashSet();
            List<long> read = [.. printed.Where(id => unread.Contains(id) && !shown.Shown.Contains(id))];
            if (read.Count > 0)
            {
                Record(Showing(shown, read));
            }
        }
        catch (Exception e) when (e is BoardException or SalonSetupException or IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Takes the posts' time from the clock now, after they were read, so that none is shown before it was written.</summary>
    private Kept Showing(Kept kept, IReadOnlyList<long> ids)
    {
        var now = time.GetUtcNow();
        return kept with { Shown = [.. kept.Shown, .. ids], ShownAt = [.. kept.ShownAt, .. ids.Select(id => new BoardShown(id, now))] };
    }

    /// <summary>
    /// Does what is left of a turn on record that ended well, as after a crash. A turn that failed is left out of both
    /// the receipts and the mark.
    /// </summary>
    private void Settle(Kept? kept, ConversationState state)
    {
        if (kept is { Turn: { } turn } && state.EndedWell.Any(t => t.Turn == turn))
        {
            Close(kept, turn);
        }
        else if (kept is { Turn: null } && state.AnsweredUpTo > kept.Answered)
        {
            Mark(Open(), kept.Shown);
        }
    }

    /// <summary>
    /// The receipt, then the mark, and only then the record goes. A crash between any two leaves the record, and the
    /// receipt made again counts for nothing. A mark so never comes without its receipt.
    /// </summary>
    private void Close(Kept kept, int turn)
    {
        var board = Open();
        board.AddTurn(new BoardTurn { Agent = agent, Turn = turn, Began = kept.Began, Posts = kept.ShownAt });
        Mark(board, kept.Shown);
        File.Delete(RecordPath);
    }

    private void Mark(ProjectBoard board, IReadOnlyList<long> shown)
    {
        if (shown.Count > 0)
        {
            var there = board.All().Select(p => p.Post.Id).ToHashSet();
            board.MarkGiven(agent, [.. shown.Where(there.Contains)]);
        }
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
