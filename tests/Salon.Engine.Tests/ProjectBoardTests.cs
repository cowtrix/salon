using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class ProjectBoardTests : IDisposable
{
    private static readonly BoardAgent Migration = BoardAgent.Specialist("Migration");

    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "board-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly HandClock _clock = new();

    private ProjectBoard Board => new(_data, "repo", new BoardConfig(), _clock);

    private string Log => Path.Combine(ProjectBoard.Folder(_data, "repo"), ProjectBoard.LogFileName);

    public void Dispose()
    {
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, true);
        }
    }

    private sealed class HandClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private BoardPost Say(string text, BoardAgent? author = null) => Board.Post(new BoardDraft(author ?? BoardAgent.Desk, text));

    private static IEnumerable<string> Texts(IEnumerable<BoardPost> posts) => posts.Select(p => p.Text);

    [Fact]
    public void A_post_and_its_withdrawal_are_read_back_by_another_instance_and_stay_in_the_log()
    {
        var made = Board.Post(new BoardDraft(BoardAgent.Owner("SAL-PL-3"), "splitting PL-3")
        {
            Tags = [Migration], Plans = ["SAL-PL-3"], Tasks = ["SAL-TK-1"], Paths = ["docs/plan"],
        });

        var read = Board.Active().Single();
        Assert.Equal(BoardAgent.Owner("SAL-PL-3"), read.Author);
        Assert.Equal([Migration], read.Tags);
        Assert.Equal(["SAL-PL-3", "SAL-TK-1", "docs/plan"], read.Plans.Concat(read.Tasks).Concat(read.Paths));

        Board.Withdraw(made.Id, BoardAgent.Person);

        Assert.Empty(Board.Active());
        Assert.Empty(Board.Unread(Migration));
        Assert.Equal(BoardAgent.Person, Board.Expired().Single().Withdrawn?.By);
        Assert.Equal(2, File.ReadAllLines(Log).Length);
    }

    [Fact]
    public void A_refused_post_or_withdrawal_changes_nothing()
    {
        Assert.Throws<BoardException>(() => Say(new string('x', 501)));
        Assert.Empty(Board.Active());

        var made = Say("mine");
        Assert.Throws<BoardException>(() => Board.Withdraw(made.Id, Migration));
        Assert.Throws<BoardException>(() => Board.Withdraw(made.Id + 1, BoardAgent.Person));
        Assert.Single(Board.Active());
    }

    [Fact]
    public void A_post_is_unread_until_marked_and_is_not_given_again_after()
    {
        var first = Say("first");

        Assert.Equal(["first"], Texts(Board.Unread(Migration)));
        Assert.Equal(["first"], Texts(Board.Unread(Migration)));

        Board.MarkGiven(Migration, first.Id);
        Say("second");

        Assert.Equal(["second"], Texts(Board.Unread(BoardAgent.Specialist("migration"))));
        Assert.Equal(["first", "second"], Texts(Board.Unread(BoardAgent.Owner("SAL-PL-3"))));
        Board.MarkGiven(Migration, 2);
        Board.MarkGiven(Migration, first.Id);
        Assert.Empty(Board.Unread(Migration));
    }

    [Fact]
    public void An_expired_post_leaves_the_active_and_unread_posts_and_is_later_archived()
    {
        Board.Post(new BoardDraft(BoardAgent.Desk, "brief") { Expires = _clock.Now.AddDays(1) });
        _clock.Now = _clock.Now.AddDays(1);

        Assert.Empty(Board.Unread(Migration));
        Assert.Empty(Board.Active());
        Assert.Empty(Board.Archived());
        Assert.Equal(["brief"], Texts(Board.Expired()));

        _clock.Now = _clock.Now.AddDays(89);

        Assert.Empty(Board.Expired());
        Assert.Equal(["brief"], Texts(Board.Archived()));
    }

    [Fact]
    public void Each_post_is_read_once_in_the_one_standing_it_has_at_that_time()
    {
        Say("old");
        _clock.Now = _clock.Now.AddDays(90);
        Board.Post(new BoardDraft(BoardAgent.Desk, "brief") { Expires = _clock.Now.AddDays(1) });
        Board.Withdraw(Say("taken back").Id, BoardAgent.Person);
        Say("current");
        _clock.Now = _clock.Now.AddDays(1);

        Assert.Equal(
            [
                ("old", PostStanding.Archived), ("brief", PostStanding.Expired),
                ("taken back", PostStanding.Expired), ("current", PostStanding.Active),
            ],
            Board.All().Select(p => (p.Post.Text, p.Standing)));
    }

    [Theory]
    [InlineData("""{"post":{"id":2,"author":{"ki""")]
    [InlineData("""{"post":{"id":2,"author":{"kind":"Robot"},"text":"new","at":"2026-12-01T00:00:00Z","expires":"2026-12-02T00:00:00Z"}}""")]
    [InlineData("""{"pin":{"id":1}}""")]
    public void A_torn_or_unknown_last_line_loses_no_other_post(string line)
    {
        Say("before");
        File.AppendAllText(Log, line);

        Assert.Equal(["before"], Texts(Board.Active()));
        Say("after");
        Assert.Equal(["before", "after"], Texts(Board.Active()));
        Assert.Contains(line, File.ReadAllText(Log));
    }

    private BoardTurn Turn(int number, string agent = "Migration") =>
        new() { Agent = BoardAgent.Specialist(agent), Turn = number, Began = _clock.Now, Posts = [new BoardShown(1, _clock.Now)] };

    [Fact]
    public void A_turn_recorded_twice_counts_once_and_a_torn_line_loses_no_other_turn()
    {
        Board.AddTurn(Turn(1));
        Board.AddTurn(Turn(1, "migration"));
        File.AppendAllText(Path.Combine(ProjectBoard.Folder(_data, "repo"), ProjectBoard.ReceiptsFileName), """{"agent":{"ki""");
        Board.AddTurn(Turn(2));

        Assert.Equal([1, 2], Board.ReadingSince().Receipts.Turns.Select(t => t.Turn));
    }

    [Fact]
    public void The_turns_are_parsed_again_only_once_more_have_been_written()
    {
        Board.AddTurn(Turn(1));
        var first = Board.ReadingSince();
        var unchanged = Board.ReadingSince(first);
        Board.AddTurn(Turn(2));
        var grown = Board.ReadingSince(unchanged);

        Assert.Same(first.Receipts, unchanged.Receipts);
        Assert.Equal([1, 2], grown.Receipts.Turns.Select(t => t.Turn));
    }

    [Fact]
    public void The_posts_are_parsed_again_only_once_more_has_been_written()
    {
        var post = Say("first");
        var first = Board.ReadingSince();
        var unchanged = Board.ReadingSince(first);
        Say("second");
        var posted = Board.ReadingSince(unchanged);
        Board.Withdraw(post.Id, BoardAgent.Desk);
        var withdrawn = Board.ReadingSince(posted);

        Assert.Same(first.Log, unchanged.Log);
        Assert.Equal(["first", "second"], Texts(posted.Posts.Select(p => p.Post)));
        Assert.Equal([PostStanding.Expired, PostStanding.Active], withdrawn.Posts.Select(p => p.Standing));
    }

    [Fact]
    public async Task Two_writers_on_one_board_lose_no_post()
    {
        const int each = 50;
        await Task.WhenAll(Enumerable.Range(0, 2).Select(w => Task.Run(() =>
        {
            var board = new ProjectBoard(_data, "repo", new BoardConfig(), TimeProvider.System);
            for (var i = 0; i < each; i++)
            {
                board.Post(new BoardDraft(BoardAgent.Desk, $"w{w}-{i}"));
            }
        })));

        var read = new ProjectBoard(_data, "repo", new BoardConfig(), TimeProvider.System).Active();
        Assert.Equal(2 * each, Texts(read).Distinct().Count());
        Assert.Equal(2 * each, read.Select(p => p.Id).Distinct().Count());
    }
}
