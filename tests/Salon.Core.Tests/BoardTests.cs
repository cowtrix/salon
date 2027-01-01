using System.Text.Json;

namespace Salon.Core.Tests;

public class BoardTests
{
    private static readonly DateTimeOffset Posted = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly BoardConfig Defaults = new();
    private static readonly BoardAgent Migration = BoardAgent.Specialist("Migration");

    private static BoardPost Post(long id = 1, double days = 14, BoardAgent? author = null) =>
        BoardRules.Make(
            new BoardDraft(author ?? BoardAgent.Desk, "a warning") { Expires = Posted.AddDays(days) }, id, Posted, Defaults);

    private static BoardPost Withdrawn(BoardPost post) => post with { Withdrawn = new(post.Author, Posted.AddHours(1)) };

    [Fact]
    public void An_expired_or_withdrawn_post_is_not_unread()
    {
        BoardPost[] posts = [Post(1, days: 1), Withdrawn(Post(2)), Post(3, days: 2)];

        var unread = BoardRules.Unread(posts, Migration, 0, Posted.AddDays(1));

        Assert.Equal([3], unread.Select(p => p.Id));
    }

    [Fact]
    public void A_readers_own_posts_and_those_up_to_its_mark_are_not_unread()
    {
        BoardPost[] posts = [Post(1), Post(2, author: BoardAgent.Specialist("migration")), Post(3)];

        Assert.Equal([1, 3], BoardRules.Unread(posts, Migration, 0, Posted).Select(p => p.Id));
        Assert.Equal([3], BoardRules.Unread(posts, Migration, 1, Posted).Select(p => p.Id));
    }

    private static BoardTurn Turn(BoardAgent agent, int number, params long[] shown) => new()
    {
        Agent = agent, Turn = number, Began = Posted.AddHours(number), Posts = [.. shown.Select(id => new BoardShown(id, Posted.AddHours(number)))],
    };

    [Fact]
    public void A_post_is_given_when_the_agents_first_turn_shown_it_says_and_its_later_turns_are_counted()
    {
        BoardTurn[] turns =
        [
            Turn(Migration, 1), Turn(Migration, 2, 1), Turn(BoardAgent.Desk, 3), Turn(BoardAgent.Specialist("migration"), 4, 1), Turn(Migration, 5),
        ];

        var delivery = BoardRules.Delivery(Post(), Migration, turns, BoardMark.None, Posted.AddDays(1));

        Assert.Equal(new BoardDelivery(BoardDeliveryState.Given, Posted.AddHours(2), 2), delivery);
    }

    [Theory]
    [InlineData(true, false, 1, BoardDeliveryState.NotYet)]
    [InlineData(false, false, 1, BoardDeliveryState.NoRecord)]
    [InlineData(true, true, 1, BoardDeliveryState.NoRecord)]
    [InlineData(true, true, 20, BoardDeliveryState.NoRecord)]
    public void A_post_with_no_receipt_is_not_yet_given_only_where_it_is_still_to_be_given(bool receipted, bool marked, int days, BoardDeliveryState state)
    {
        // A post from before there were receipts may have been given, and a mark passes a post that expired unread.
        var post = Post() with { Receipted = receipted, Tags = [Migration] };
        var mark = marked ? BoardRules.Marked(BoardMark.None, days > 14 ? [] : [post.Id], [post], Migration, Posted.AddDays(days)) : BoardMark.None;

        var delivery = BoardRules.Delivery(post, Migration, [Turn(Migration, 1)], mark, Posted.AddDays(days));

        Assert.Equal(new BoardDelivery(state), delivery);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_short_lived_post_is_archived_the_archive_time_after_its_date_and_no_sooner(bool withdrawn)
    {
        var post = withdrawn ? Withdrawn(Post(days: 1)) : Post(days: 1);
        var due = Posted.AddDays(Defaults.ArchiveDays);

        Assert.False(BoardRules.IsArchived(post, due.AddSeconds(-1), Defaults));
        Assert.True(BoardRules.IsExpired(post, due.AddSeconds(-1), Defaults));
        Assert.True(BoardRules.IsArchived(post, due, Defaults));
        Assert.False(BoardRules.IsExpired(post, due, Defaults));
    }

    [Fact]
    public void A_post_given_no_expiry_is_active_for_the_longest_a_post_may_be()
    {
        var post = BoardRules.Make(new BoardDraft(BoardAgent.Desk, "a warning"), 1, Posted, Defaults);

        Assert.True(BoardRules.IsActive(post, Posted.AddDays(14).AddSeconds(-1)));
        Assert.False(BoardRules.IsActive(post, Posted.AddDays(14)));
    }

    [Theory]
    [InlineData(500, 14 * 86400, null)]
    [InlineData(501, null, "at most 500")]
    [InlineData(0, null, "empty")]
    [InlineData(5, 14 * 86400 + 1, "at most 14 days")]
    [InlineData(5, 0, "after it is posted")]
    [InlineData(5, -60, "after it is posted")]
    [InlineData(5, 1, null)]
    public void A_post_too_long_or_with_an_expiry_out_of_bounds_is_refused(int length, int? seconds, string? refused)
    {
        var draft = new BoardDraft(BoardAgent.Desk, new string('x', length))
        {
            Expires = seconds is { } after ? Posted.AddSeconds(after) : null,
        };

        var why = BoardRules.Refusal(draft, Posted, Defaults);

        if (refused is null)
        {
            Assert.Null(why);
        }
        else
        {
            Assert.Contains(refused, why);
        }
    }

    [Fact]
    public void Only_the_author_and_the_person_may_withdraw_a_post()
    {
        var post = Post(author: BoardAgent.TaskStep("SAL-TK-1", "implement"));

        Assert.Null(BoardRules.WithdrawalRefusal(post, BoardAgent.TaskStep("SAL-TK-1", "implement")));
        Assert.Null(BoardRules.WithdrawalRefusal(post, BoardAgent.Person));
        Assert.All(
            [BoardAgent.TaskStep("SAL-TK-2", "implement"), BoardAgent.TaskStep("SAL-TK-1", "plan"), BoardAgent.Desk, BoardAgent.Salon],
            other => Assert.Contains("Only its author or the person", BoardRules.WithdrawalRefusal(post, other)));
    }

    [Theory]
    [InlineData("{}", 14, 90)]
    [InlineData("""{ "board": {} }""", 14, 90)]
    [InlineData("""{ "board": { "maxActiveDays": 3 } }""", 3, 90)]
    [InlineData("""{ "board": { "maxActiveDays": 30, "archiveDays": 30 } }""", 30, 30)]
    public void The_boards_times_are_read_from_salon_json_and_default_where_it_says_nothing(string json, int active, int archive)
    {
        var board = SalonJson.ParseConfig(json).Board;

        Assert.Equal((active, archive), (board.MaxActiveDays, board.ArchiveDays));
    }

    [Theory]
    [InlineData("""{ "board": { "maxActiveDays": 30, "archiveDays": 29 } }""", "may not be less than")]
    [InlineData("""{ "board": { "maxActiveDays": 91 } }""", "may not be less than")]
    [InlineData("""{ "board": { "maxActiveDays": 0 } }""", "from 1")]
    [InlineData("""{ "board": { "archiveDays": 0 } }""", "from 1")]
    [InlineData("""{ "board": null }""", "board")]
    public void Board_times_that_cannot_hold_are_refused_when_salon_json_is_read(string json, string expected)
    {
        var error = Assert.ThrowsAny<JsonException>(() => SalonJson.ParseConfig(json));

        Assert.Contains(expected, error.Message);
    }
}
