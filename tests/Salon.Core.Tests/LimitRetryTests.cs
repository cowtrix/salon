namespace Salon.Core.Tests;

public class LimitRetryTests
{
    private static readonly DateTimeOffset Stopped = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    // Minutes from the stop: the reset named, and when it may be tried again.
    [Theory]
    [InlineData(60, 60)]
    [InlineData(0, 5)]
    [InlineData(-60, 5)]
    [InlineData(null, 15)]
    public void A_stop_is_tried_again_at_a_reset_ahead_and_else_a_while_after(int? reset, int again)
    {
        var named = reset is { } minutes ? Stopped.AddMinutes(minutes) : (DateTimeOffset?)null;

        Assert.Equal(Stopped.AddMinutes(again), LimitRetry.At(Stopped, named));
    }

    [Fact]
    public void A_conversation_whose_named_reset_was_already_past_is_held_for_five_minutes()
    {
        var limited = ConversationState.Initial.Apply(new TurnStarted { Turn = 1, SessionId = "s", Seq = 1, At = Stopped })
            .Apply(new TurnFinished { Turn = 1, Succeeded = false, AtLimit = true, Until = Stopped.AddHours(-1), Seq = 2, At = Stopped });

        Assert.True(limited.HeldAtLimit(Stopped.AddMinutes(5).AddSeconds(-1)));
        Assert.False(limited.HeldAtLimit(Stopped.AddMinutes(5)));
    }
}
