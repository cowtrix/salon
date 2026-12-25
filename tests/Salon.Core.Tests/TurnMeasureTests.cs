namespace Salon.Core.Tests;

public class TurnMeasureTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    /// <summary>A conversation's log, one event at a time. A turn starts at a minute after noon and takes one minute.</summary>
    private sealed class Log
    {
        private readonly List<TaskEvent> _events = [];
        private int _turn;
        private int _minute;

        private T Add<T>(T e)
            where T : TaskEvent
        {
            _events.Add(e with { Seq = _events.Count + 1, At = Noon.AddMinutes(_minute) });
            return (T)_events[^1];
        }

        /// <param name="fresh">Null where the turn's usage was not recorded.</param>
        public Log Turn(int minute, long? fresh, long held = 0, bool begins = false, string session = "s1", bool compressed = false, long output = 0, int calls = 0)
        {
            var turn = ++_turn;
            var upTo = _events.Count;
            _minute = minute;
            Add(new TurnStarted { Turn = turn, SessionId = session, Fresh = begins, UpTo = upTo, Provider = "one" });
            if (compressed)
            {
                Add(new TurnCompressed { Turn = turn });
            }

            for (var i = 0; i < calls; i++)
            {
                Add(new TurnToolCall { Turn = turn, Name = "Read" });
            }

            if (fresh is { } tokens)
            {
                Add(new TurnUsage { Turn = turn, InputTokens = tokens, OutputTokens = output, SessionTokens = held });
            }

            _minute = minute + 1;
            Add(new TurnFinished { Turn = turn, Succeeded = true });
            return this;
        }

        public Log Lost(int minute, bool forAge = false, string movedTo = "")
        {
            _minute = minute;
            Add(new SessionLost { SessionId = "s1", ForAge = forAge, MovedTo = movedTo });
            return this;
        }

        public Log Person()
        {
            Add(new Said { From = ConversationState.Human, Text = "Please look." });
            return this;
        }

        public Log Salon()
        {
            Add(new Said { From = ConversationState.Salon, Text = "Something happened." });
            return this;
        }

        public Log OwnerNews(string key)
        {
            var said = Add(new Said { From = ConversationState.Salon, Text = "News." });
            Add(new OwnerTold { Key = key, Line = said.Seq });
            return this;
        }

        public Log DeskNews(string standing)
        {
            Add(new TaskReported { TaskId = "t1", Standing = standing });
            return Salon();
        }

        public MeasuredConversation Of(ConversationRole role = ConversationRole.Owner) => new(role, "", _events);
    }

    private static IReadOnlyList<MeasuredTurn> Measure(Log log, DateTimeOffset? since = null) => TurnMeasure.Of([log.Of()], since);

    [Fact]
    public void The_size_of_a_compressed_session_is_the_one_its_turn_ends_with_and_a_turn_that_records_none_is_not_counted()
    {
        var turns = Measure(new Log()
            .Turn(0, 100, held: 90_000, begins: true)
            .Turn(2, 100, held: 20_000, compressed: true)
            .Turn(4, 100, compressed: true)
            .Turn(6, 100, held: 30_000));

        Assert.Equal(new CompressedSizes(20_000, 1), CompressedSizes.Of(turns));
    }

    [Fact]
    public void A_turn_that_begins_a_session_long_after_the_last_is_not_after_a_break()
    {
        var turns = Measure(new Log()
            .Turn(0, 100, held: 1000, begins: true)
            .Turn(500, 5000, held: 6000, begins: true, session: "s2"));

        Assert.False(turns[1].AfterBreak);
        Assert.Equal(TurnPlace.Began, turns[1].Place);
    }

    [Fact]
    public void The_old_session_read_again_is_no_more_than_the_turns_fresh_tokens_or_the_session_held()
    {
        var turns = Measure(new Log()
            .Turn(0, 100, held: 1000, begins: true)
            .Turn(121, 900, held: 2000)
            .Turn(243, 9000, held: 3000));

        Assert.Equal([0L, 900, 2000], turns.Select(t => t.ReadAgain));
    }

    [Fact]
    public void A_turn_with_no_recorded_usage_is_not_counted_as_free()
    {
        var turns = Measure(new Log()
            .Turn(0, 100, held: 1000, begins: true)
            .Turn(2, 300, held: 1000, begins: true, session: "s2")
            .Turn(4, null, begins: true, session: "s3")
            .Turn(200, null, session: "s2")
            .Turn(400, 1200, session: "s1"));

        var figures = TurnFigures.Of(turns, new SalonConfig());
        var estimate = SavingEstimate.Of(turns);

        Assert.Equal((5, 2, 1600L), (figures.Turns, figures.Unrecorded, figures.Fresh));
        Assert.Equal((1, 1), (figures.AfterBreak, figures.Unjudged));
        Assert.Equal((200.0, 1200.0, 1000.0), (estimate.BeganMedian, estimate.AfterBreakMedian, estimate.Saving));
    }

    [Fact]
    public void A_break_is_over_an_hour_and_takes_a_turn_that_read_most_of_the_session()
    {
        var turns = Measure(new Log()
            .Turn(0, 100, held: 1000, begins: true)
            .Turn(61, 1000, held: 1000)
            .Turn(123, 800, held: 1000)
            .Turn(185, 799, held: 1000));

        Assert.Equal([false, false, true, false], turns.Select(t => t.AfterBreak));
        Assert.Equal(BreakLength.FifteenToSixty, turns[1].Length);
    }

    [Fact]
    public void A_turn_at_the_start_of_the_range_still_knows_the_session_before_it()
    {
        var turns = Measure(
            new Log().Turn(0, 100, held: 1000, begins: true).Turn(121, 1000, held: 2000),
            since: Noon.AddMinutes(60));

        var turn = Assert.Single(turns);
        Assert.True(turn.AfterBreak);
        Assert.Equal(1000, turn.SessionBefore);
    }

    [Fact]
    public void Only_a_session_given_up_for_age_and_within_the_range_is_counted_as_given_up()
    {
        var log = new Log().Lost(1, forAge: true).Lost(60, forAge: true).Lost(61).Lost(62, movedTo: "two").Lost(90, forAge: true);

        var givenUp = TurnMeasure.GivenUp([log.Of(ConversationRole.Desk)], since: Noon.AddMinutes(60), until: Noon.AddMinutes(90));

        Assert.Equal(ConversationRole.Desk, Assert.Single(givenUp).Role);
    }

    [Fact]
    public void The_size_of_a_session_from_before_a_compression_does_not_count()
    {
        var turns = Measure(new Log()
            .Turn(0, 100, held: 1000, begins: true)
            .Turn(2, 100, compressed: true)
            .Turn(200, 900, held: 900));

        Assert.Equal(TurnPlace.Compressed, turns[1].Place);
        Assert.Null(turns[2].SessionBefore);
        Assert.True(turns[2].Unjudged);
    }

    [Fact]
    public void Each_turn_is_in_one_part_of_the_split_with_its_tokens_and_tool_calls()
    {
        var turns = Measure(new Log()
            .Turn(0, 100, held: 1000, begins: true, compressed: true, output: 1, calls: 1)
            .Turn(2, 200, held: 1000, output: 2)
            .Turn(4, 400, held: 1000, compressed: true, output: 4, calls: 2)
            .Turn(200, 800, held: 1000, compressed: true, output: 8, calls: 3)
            .Turn(400, 16, held: 1000, output: 16, calls: 4));

        var parts = turns.GroupBy(t => t.Place)
            .OrderBy(g => g.Key)
            .Select(g => (g.Key, Figures: TurnFigures.Of(g, new SalonConfig())))
            .Select(p => (p.Key, p.Figures.Fresh, p.Figures.Output, p.Figures.ToolCalls));

        Assert.Equal(
            [(TurnPlace.AfterBreak, 800L, 8L, 3), (TurnPlace.Began, 100, 1, 1), (TurnPlace.Compressed, 400, 4, 2), (TurnPlace.Rest, 216, 18, 4)],
            parts);
    }

    [Fact]
    public void An_owners_turn_told_nothing_that_asked_only_where_every_line_is_such_news()
    {
        var turns = Measure(new Log()
            .Turn(0, 100, begins: true)
            .OwnerNews("merged:a").OwnerNews("over-estimate:a").OwnerNews("unchanged:7").Turn(2, 100)
            .OwnerNews("merged:b").OwnerNews("ended:c").Turn(4, 100)
            .OwnerNews("merged:d").Person().Turn(6, 100)
            .OwnerNews("merged:e").Salon().Turn(8, 100));

        Assert.Equal([false, true, false, false, false], turns.Select(t => t.ToldNothingAsked));
    }

    [Fact]
    public void A_Desks_report_of_a_merged_task_asks_nothing_and_of_any_other_standing_may()
    {
        var turns = TurnMeasure.Of([new Log()
            .DeskNews("approved, and merged into `main`").Turn(0, 100, begins: true)
            .DeskNews("waiting at its gate").Turn(2, 100)
            .Of(ConversationRole.Desk)]);

        Assert.Equal([true, false], turns.Select(t => t.ToldNothingAsked));
    }

    [Fact]
    public void A_turn_with_no_recorded_cause_is_told_apart_by_whether_the_person_spoke()
    {
        var turns = Measure(new Log()
            .Salon().Person().Turn(0, 100, begins: true)
            .Salon().Turn(2, 100));

        Assert.Equal([MeasuredTurn.PersonsWords, MeasuredTurn.SalonsLines], turns.Select(t => t.Cause));
    }
}
