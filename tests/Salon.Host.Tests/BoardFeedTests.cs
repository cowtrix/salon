using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>A repository's board as the server gives it, and what the command bar does to it.</summary>
public sealed class BoardFeedTests : IDisposable
{
    private const string Key = "repo";

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _data = TempFolder.Make();
    private readonly FixedRepositories _list;

    public BoardFeedTests() => _list = new FixedRepositories(new ListedRepository(Key, _repo.Root));

    public void Dispose()
    {
        _repo.Dispose();
        TempFolder.Remove(_data);
    }

    private ProjectBoard Store() => new(_data, Key, new BoardConfig(), TimeProvider.System);

    private (DeskFeed Feed, ITaskCommands Moves, string Board) WithBoard(TimeProvider? time = null)
    {
        var tasks = _repo.Source.FeedOf(_list, dataFolder: _data);
        tasks.Refresh();
        var feed = new DeskFeed(tasks, _data, NullLogger<DeskFeed>.Instance, time ?? TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source));
        var inner = new NoMoves();
        var commands = new FreshCommands(inner, tasks, new WorkflowFeed(tasks, inner), moves: null, desk: feed);
        return (feed, commands, Assert.Single(feed.World.Nodes, n => n.Kind == NodeKind.Board).Id);
    }

    [Fact]
    public async Task What_is_sent_to_the_board_is_a_post_of_the_person_that_the_board_holds()
    {
        var (feed, commands, board) = WithBoard();

        var outcome = await commands.SendAsync(board, "Hold the release.");

        Assert.True(outcome.Done, outcome.Message);
        var held = Assert.Single(Store().Active());
        Assert.Equal((BoardAgent.Person, "Hold the release."), (held.Author, held.Text));
        Assert.Empty(held.Tags);
        Assert.Equal("Hold the release.", Assert.Single(feed.Board(board)!.Posts).Text);
    }

    [Fact]
    public async Task A_post_the_board_refuses_is_reported_as_refused()
    {
        var (_, commands, board) = WithBoard();

        var outcome = await commands.SendAsync(board, new string('x', BoardRules.MaxTextLength + 1));

        Assert.False(outcome.Done);
        Assert.Empty(Store().Active());
    }

    [Fact]
    public async Task A_post_withdrawn_from_the_bar_is_withdrawn_on_the_board_and_shown_so()
    {
        var post = Store().Post(new BoardDraft(BoardAgent.Desk, "The index is rebuilt by hand."));
        var (feed, commands, board) = WithBoard();

        var outcome = await commands.WithdrawPostAsync(board, post.Id);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Empty(Store().Active());
        var shown = Assert.Single(feed.Board(board)!.Posts);
        Assert.Equal((BoardStanding.Expired, "the person"), (shown.Standing, shown.WithdrawnBy));
    }

    [Fact]
    public void An_archived_post_is_still_given_to_the_page()
    {
        new ProjectBoard(_data, Key, new BoardConfig(), new LongAgo()).Post(new BoardDraft(BoardAgent.Desk, "An old note."));

        var (feed, _, board) = WithBoard();

        var shown = Assert.Single(feed.Board(board)!.Posts);
        Assert.Equal((BoardStanding.Archived, "An old note."), (shown.Standing, shown.Text));
    }

    // A minute apart, so that the order of the times is the test's and not the clock's.
    private void Turn(BoardAgent agent, int turn, BoardPost? shown = null, int minute = 0)
    {
        var at = DateTimeOffset.UtcNow.AddMinutes(minute);
        Store().AddTurn(new BoardTurn { Agent = agent, Turn = turn, Began = at, Posts = shown is null ? [] : [new BoardShown(shown.Id, at)] });
    }

    private static (string, BoardDeliveryState, int)[] Listed(IEnumerable<BoardReceipt> receipts) =>
        [.. receipts.Select(r => (r.Agent.ToString(), r.Delivery.State, r.Delivery.TurnsSince))];

    [Fact]
    public void A_receipt_and_each_later_turn_reach_the_page_with_no_new_post()
    {
        var post = Store().Post(new BoardDraft(BoardAgent.Person, "Hold the release.") { Tags = [BoardAgent.Desk] });
        var (feed, _, board) = WithBoard();
        (string, BoardDeliveryState, int)[] Shown() => Listed(Assert.Single(feed.Board(board)!.Posts).Tagged);
        Assert.Equal([("the Desk", BoardDeliveryState.NotYet, 0)], Shown());

        Turn(BoardAgent.Desk, 1, post);

        Assert.True(feed.Refresh());
        Assert.Equal([("the Desk", BoardDeliveryState.Given, 0)], Shown());
        Assert.False(feed.Refresh());

        Turn(BoardAgent.Desk, 2);

        Assert.True(feed.Refresh());
        Assert.Equal([("the Desk", BoardDeliveryState.Given, 1)], Shown());
    }

    [Fact]
    public void Each_tagged_agent_is_listed_once_apart_from_the_others_given_the_post_latest_first()
    {
        var author = BoardAgent.Specialist("critic");
        var post = Store().Post(new BoardDraft(author, "The tests assume one currency.")
        {
            Tags = [BoardAgent.Desk, BoardAgent.Person, author, BoardAgent.Specialist("Writer"), BoardAgent.Owner("TST-PL-1")],
        });
        Store().MarkGiven(BoardAgent.Owner("TST-PL-1"), post.Id);
        Turn(BoardAgent.Specialist("writer"), 1, post);
        Turn(author, 1, post);
        foreach (var (plan, minute) in new[] { (2, 2), (3, 4), (4, 1), (5, 3) })
        {
            Turn(BoardAgent.Owner($"TST-PL-{plan}"), 1, post, minute);
        }

        var (feed, _, board) = WithBoard();

        var shown = Assert.Single(feed.Board(board)!.Posts);
        Assert.Equal(
            [
                ("the Desk", BoardDeliveryState.NotYet, 0), ("the Specialist Writer", BoardDeliveryState.Given, 0),
                ("the owner of TST-PL-1", BoardDeliveryState.NoRecord, 0),
            ],
            Listed(shown.Tagged));
        Assert.Equal(["the owner of TST-PL-3", "the owner of TST-PL-5", "the owner of TST-PL-2", "the owner of TST-PL-4"], shown.Others.Select(r => r.Agent.ToString()));
    }

    [Fact]
    public void A_post_from_before_there_were_receipts_is_given_to_the_page_as_one()
    {
        var folder = ProjectBoard.Folder(_data, Key);
        Directory.CreateDirectory(folder);
        var now = DateTimeOffset.UtcNow;
        File.AppendAllText(Path.Combine(folder, ProjectBoard.LogFileName),
            $$$"""{"post":{"id":1,"author":{"kind":"Person"},"text":"An old warning.","at":"{{{now:o}}}","expires":"{{{now.AddDays(1):o}}}","tags":[{"kind":"Desk"}],"plans":[],"tasks":[],"paths":[]}}""" + "\n");

        var (feed, _, board) = WithBoard();

        var shown = Assert.Single(feed.Board(board)!.Posts);
        Assert.False(shown.Receipted);
        Assert.Equal([("the Desk", BoardDeliveryState.NoRecord, 0)], Listed(shown.Tagged));
    }

    [Fact]
    public void A_board_with_posts_never_waits_on_the_person()
    {
        Store().Post(new BoardDraft(BoardAgent.Desk, "Which name do we use?") { Tags = [BoardAgent.Person] });

        var (feed, _, board) = WithBoard();

        var node = feed.World.Find(board)!;
        Assert.False(node.WaitsOnHuman);
        Assert.False(node.WaitsInside);
        Assert.False(feed.World.Find(Key)!.WaitsInside);
        Assert.Null(feed.Conversation(board));
    }

    [Fact]
    public void A_post_that_expires_with_nothing_written_is_shown_expired_at_the_next_refresh()
    {
        var clock = new SteppingClock();
        new ProjectBoard(_data, Key, new BoardConfig(), clock)
            .Post(new BoardDraft(BoardAgent.Desk, "The index is stale.") { Expires = clock.Now.AddMinutes(1) });
        var (feed, _, board) = WithBoard(clock);
        Assert.Equal(BoardStanding.Active, Assert.Single(feed.Board(board)!.Posts).Standing);

        clock.Now = clock.Now.AddMinutes(1);

        Assert.True(feed.Refresh());
        Assert.Equal(BoardStanding.Expired, Assert.Single(feed.Board(board)!.Posts).Standing);
    }

    // Many posts, so that wherever among its looks at the clock the feed reads the board, one changes under it.
    private const int Many = 100;

    [Fact]
    public void A_post_that_expires_while_the_board_is_read_is_listed_once()
    {
        var clock = new SteppingClock();
        var store = new ProjectBoard(_data, Key, new BoardConfig(), clock);
        var start = clock.Now;
        for (var i = 1; i <= Many; i++)
        {
            store.Post(new BoardDraft(BoardAgent.Desk, $"post {i}") { Expires = start.AddMinutes(i) });
        }

        clock.OnLook = () => clock.Now = clock.Now.AddMinutes(1);
        var (feed, _, board) = WithBoard(clock);

        Assert.Equal(Enumerable.Range(1, Many).Select(i => (long)i), feed.Board(board)!.Posts.Select(p => p.Id));
    }

    [Fact]
    public void A_post_withdrawn_while_the_board_is_read_is_listed_once()
    {
        for (var i = 1; i <= Many; i++)
        {
            Store().Post(new BoardDraft(BoardAgent.Desk, $"post {i}"));
        }

        // Another writer withdraws the next post each time the feed looks at the clock.
        var next = 0L;
        var clock = new SteppingClock { OnLook = () => Store().Withdraw(++next, BoardAgent.Person) };
        var (feed, _, board) = WithBoard(clock);

        Assert.Equal(Enumerable.Range(1, Many).Select(i => (long)i), feed.Board(board)!.Posts.Select(p => p.Id));
    }

    private sealed class SteppingClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;

        public Action? OnLook { get; set; }

        public override DateTimeOffset GetUtcNow()
        {
            OnLook?.Invoke();
            return Now;
        }
    }

    private sealed class LongAgo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow - TimeSpan.FromDays(400);
    }

    private sealed class NoMoves : ITaskCommands
    {
        public IReadOnlyList<string> Workflows(string repository) => [];

        public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => throw new NotSupportedException();

        public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => throw new NotSupportedException();

        public Task<CommandOutcome> AddRepositoryAsync(string path) => throw new NotSupportedException();

        public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => throw new NotSupportedException();

        public Task<CommandOutcome> SendAsync(string nodeId, string text) => throw new NotSupportedException();

        public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => throw new NotSupportedException();
    }
}
