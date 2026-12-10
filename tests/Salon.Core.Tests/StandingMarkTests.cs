using Salon.Core;

namespace Salon.Core.Tests;

public class StandingMarkTests
{
    private const string S1 = "11111111-1111-4111-8111-111111111111";
    private const string Standing = "You are the desk.\nBe brief.";

    private static readonly DateTimeOffset Start = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private static ConversationState Fold(params TaskEvent[] events) =>
        ConversationState.Fold(events.Select((e, i) => e with { Seq = i + 1, At = Start.AddSeconds(i) }));

    private static Said Human(string text) => new() { From = ConversationState.Human, Text = text };

    private static Said Salon(string text) => new() { From = ConversationState.Salon, Text = text };

    private static Said Agent(string text) => new() { From = ConversationState.Agent, Text = text };

    private static TurnStarted Begin(int turn, long upTo, string mark = "", bool fresh = false) => new() { Turn = turn, SessionId = S1, UpTo = upTo, Fresh = fresh, Standing = mark };

    private static TurnFinished End(int turn, bool ok = true) => new() { Turn = turn, Succeeded = ok };

    [Fact]
    public void A_turn_started_keeps_its_mark_through_the_log_and_an_old_line_has_none()
    {
        var line = SalonJson.SerializeEvent(Begin(2, 5, "abc123") with { Seq = 3, At = Start });
        const string Old = """{"type":"turnStarted","seq":1,"at":"2026-11-26T09:00:00+00:00","turn":1,"sessionId":"s","fresh":true,"upTo":1}""";

        Assert.Equal("abc123", Assert.IsType<TurnStarted>(SalonJson.ParseEvent(line)).Standing);
        Assert.Equal("", Assert.IsType<TurnStarted>(SalonJson.ParseEvent(Old)).Standing);
    }

    [Fact]
    public void No_mark_is_known_before_a_turn_has_started_and_a_started_turn_sets_it()
    {
        Assert.Null(Fold(Human("a")).StandingMark);
        Assert.Equal("m1", Fold(Human("a"), Begin(1, 1, "m1")).StandingMark);
    }

    [Fact]
    public void The_mark_is_that_of_the_last_turn_started()
    {
        var state = Fold(Human("a"), Begin(1, 1, "m1", fresh: true), Agent("x"), End(1), Human("b"), Begin(2, 4, "m2"), Agent("y"), End(2));

        Assert.Equal("m2", state.StandingMark);
    }

    [Fact]
    public void A_turn_that_failed_still_leaves_its_mark_because_the_text_was_given()
    {
        var state = Fold(Human("a"), Begin(1, 1, "m1", fresh: true), End(1), Human("b"), Begin(2, 3, "m2"), End(2, ok: false));

        Assert.Equal("m2", state.StandingMark);
    }

    [Fact]
    public void A_failed_first_turn_leaves_its_mark()
    {
        Assert.Equal("m1", Fold(Human("a"), Begin(1, 1, "m1", fresh: true), End(1, ok: false)).StandingMark);
    }

    [Fact]
    public void A_turn_cut_off_leaves_its_mark()
    {
        Assert.Equal("m2", Fold(Human("a"), Begin(1, 1, "m1", fresh: true), End(1), Human("b"), Begin(2, 3, "m2")).StandingMark);
    }

    [Fact]
    public void A_lost_session_forgets_the_mark_and_another_session_being_lost_does_not()
    {
        var held = Fold(Human("a"), Begin(1, 1, "m1", fresh: true), End(1));

        Assert.Null(held.Apply(new SessionLost { SessionId = S1 }).StandingMark);
        Assert.Equal("m1", held.Apply(new SessionLost { SessionId = "other" }).StandingMark);
    }

    [Fact]
    public void After_a_lost_session_the_next_message_is_a_first_turn_with_no_notice_of_a_change()
    {
        var lost = Fold(Human("a"), Begin(1, 1, "m1", fresh: true), End(1), Human("b"), new SessionLost { SessionId = S1 });

        var message = lost.Message(first: true, Standing, again: lost.StandingMark != "m1");

        Assert.DoesNotContain("has changed", message);
        Assert.Equal(1, Count(message, "You are the desk."));
    }

    [Fact]
    public void A_turn_of_an_old_log_that_succeeded_leaves_an_empty_mark()
    {
        var state = Fold(Human("a"), Begin(1, 1, fresh: true), End(1));

        Assert.True(string.IsNullOrEmpty(state.StandingMark));
        Assert.NotEqual("m1", state.StandingMark);
    }

    [Fact]
    public void A_first_turn_says_the_standing_once_and_never_that_it_changed()
    {
        var message = Fold(Human("hello")).Message(first: true, Standing, again: true);

        Assert.Equal(1, Count(message, "You are the desk."));
        Assert.DoesNotContain("has changed", message);
        Assert.DoesNotContain("[Salon]", message);
        Assert.Equal(Fold(Human("hello")).Message(true, Standing), message);
    }

    [Fact]
    public void A_later_turn_with_the_standing_unchanged_says_nothing_of_it()
    {
        var message = Fold(Human("a"), Begin(1, 1, "m1", fresh: true), End(1), Human("b")).Message(first: false, Standing, again: false);

        Assert.Equal("b\n", message);
    }

    [Fact]
    public void A_later_turn_with_the_standing_changed_says_so_and_repeats_it_set_in_once()
    {
        var message = Fold(Human("a"), Begin(1, 1, "m1", fresh: true), End(1), Human("b")).Message(first: false, Standing, again: true);

        // The mark salon's own words in a conversation stand under, which its log is read back by.
        Assert.StartsWith("[Salon]\n  ", message);
        Assert.Contains("\n\n  You are the desk.\n  Be brief.\n\n", message);
        Assert.Equal(1, Count(message, "You are the desk."));
    }

    [Fact]
    public void When_the_standing_is_repeated_each_pending_line_is_marked_with_who_said_it_after_the_standing()
    {
        var message = Fold(Human("a"), Begin(1, 1, "m1", fresh: true), End(1), Human("question"), Salon("the build is red"))
            .Message(first: false, Standing, again: true);

        Assert.True(message.IndexOf("You are the desk.", StringComparison.Ordinal) < message.IndexOf("[The user]\n  question", StringComparison.Ordinal));
        Assert.Contains("[The user]\n  question\n", message);
        Assert.Contains("[Salon]\n  the build is red\n", message);
    }

    [Fact]
    public void Nothing_is_marked_when_the_standing_is_not_repeated_and_the_lines_are_the_persons()
    {
        var message = Fold(Human("a"), Begin(1, 1, "m1", fresh: true), End(1), Human("b")).Message(first: false, Standing, again: false);

        Assert.DoesNotContain("[The user]", message);
    }

    private static int Count(string text, string part) => text.Split(part).Length - 1;
}
