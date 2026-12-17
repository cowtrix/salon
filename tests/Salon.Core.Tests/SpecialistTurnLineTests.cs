namespace Salon.Core.Tests;

public class SpecialistTurnLineTests
{
    [Fact]
    public void A_problem_that_carries_salons_usage_text_is_shown_as_what_came_before_it()
    {
        var problem = "The Specialist's turn could not be given: salon refused the command.\n"
            + "salon validate <workflow>\nsalon task <workflow> --provider fake --script <script.json>\nsalon decide <task-id> approve|decline";

        Assert.Equal("The Specialist's turn could not be given: salon refused the command.", SpecialistTurnLine.Reason(problem));
    }

    [Fact]
    public void A_problem_that_is_only_usage_text_is_not_shown_as_the_reason()
    {
        var reason = SpecialistTurnLine.Reason("salon validate <workflow>\nsalon task <workflow> --provider fake\nsalon retry <task-id>");

        Assert.DoesNotContain("<workflow>", reason);
        Assert.DoesNotContain("\n", reason);
    }

    [Fact]
    public void A_long_multiline_problem_is_cut_to_one_line_and_a_stack_is_left_out()
    {
        var problem = "\n   at Salon.Cli.Program.Main()\n  " + new string('x', 400) + "\nSecond line.\n   at Salon.Engine.Thing.Run()";

        var reason = SpecialistTurnLine.Reason(problem);

        Assert.DoesNotContain("\n", reason);
        Assert.DoesNotContain("   ", reason);
        Assert.StartsWith("xxx", reason);
        Assert.Equal(SpecialistTurnLine.LongestReason, reason.Length);
        Assert.EndsWith("…", reason);
        Assert.DoesNotContain("Second line", reason);
    }

    [Fact]
    public void A_reason_that_begins_with_at_is_kept_where_it_is_no_stack_frame()
    {
        Assert.Equal("at the limit of the repository's spending", SpecialistTurnLine.Reason("at the limit of the repository's spending\nat Salon.Thing.Run()"));
    }

    private static ConversationState Told(params string[] texts) =>
        ConversationState.Initial with { Lines = [.. texts.Select((t, i) => new Line(i + 1, DateTimeOffset.UnixEpoch, ConversationState.Human, t))] };

    [Fact]
    public void A_turn_under_way_is_running_even_where_an_earlier_one_failed()
    {
        var state = Told("hello") with { OpenTurn = 2, LastProblem = "It broke." };

        Assert.StartsWith("running", SpecialistTurnLine.Standing(state, Now));
    }

    private static readonly DateTimeOffset Now = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private static ConversationState Limited(DateTimeOffset? until) =>
        ConversationState.Initial.Apply(new TurnStarted { Turn = 1, SessionId = "s", Seq = 1, At = Now - TimeSpan.FromMinutes(1) })
            .Apply(new TurnFinished { Turn = 1, Succeeded = false, Problem = "The provider's usage limit was reached.", AtLimit = true, Until = until, Seq = 2, At = Now - TimeSpan.FromMinutes(1) });

    [Fact]
    public void A_specialist_held_at_the_providers_limit_says_until_when_and_a_passed_limit_is_a_failed_turn()
    {
        var held = Limited(Now + TimeSpan.FromHours(1));

        Assert.Equal("2026-12-17 13:00 UTC", SpecialistTurnLine.HeldUntil(held, Now)!["until ".Length..]);
        Assert.Equal("held at the provider's usage limit until 2026-12-17 13:00 UTC", SpecialistTurnLine.Standing(held, Now));
        Assert.Null(SpecialistTurnLine.HeldUntil(held, Now + TimeSpan.FromHours(2)));
        Assert.Equal("last turn failed: The provider's usage limit was reached.", SpecialistTurnLine.Standing(held, Now + TimeSpan.FromHours(2)));
    }

    [Fact]
    public void A_limit_with_no_reset_named_holds_for_fifteen_minutes_at_the_latest()
    {
        var held = Limited(null);

        Assert.Contains("at the latest", SpecialistTurnLine.HeldUntil(held, Now)!);
        Assert.Contains("2026-12-17 12:14 UTC", SpecialistTurnLine.HeldUntil(held, Now)!);
        Assert.Null(SpecialistTurnLine.HeldUntil(held, Now + TimeSpan.FromMinutes(15)));
    }

    [Fact]
    public void A_failed_turn_stands_as_its_short_reason_and_never_as_usage_text()
    {
        var state = ConversationState.Initial with { LastProblem = "salon refused the command.\nsalon validate <workflow>\nsalon task <workflow>" };

        Assert.Equal("last turn failed: salon refused the command.", SpecialistTurnLine.Standing(state, Now));
    }

    [Theory]
    [InlineData(1, "waiting, 1 matter waits for its next turn")]
    [InlineData(2, "waiting, 2 matters wait for its next turn")]
    public void A_specialist_with_matters_waiting_says_how_many(int count, string expected)
    {
        Assert.Equal(expected, SpecialistTurnLine.Standing(Told([.. Enumerable.Range(1, count).Select(i => $"Matter {i}")]), Now));
    }

    [Fact]
    public void A_specialist_with_nothing_waiting_is_idle()
    {
        Assert.StartsWith("idle", SpecialistTurnLine.Standing(ConversationState.Initial, Now));
    }

    [Fact]
    public void A_short_problem_is_shown_whole()
    {
        Assert.Equal("The provider's usage limit was reached.", SpecialistTurnLine.Reason("The provider's usage limit  was reached.\n"));
    }
}
