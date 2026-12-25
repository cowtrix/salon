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
    private readonly string _data = Directory.CreateTempSubdirectory("salon-board-feed-").FullName;
    private readonly FixedRepositories _list;

    public BoardFeedTests() => _list = new FixedRepositories(new ListedRepository(Key, _repo.Root));

    public void Dispose()
    {
        _repo.Dispose();
        Directory.Delete(_data, recursive: true);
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
