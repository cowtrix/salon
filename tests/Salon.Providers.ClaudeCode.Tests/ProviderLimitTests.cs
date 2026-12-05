using System.Text.Json;

namespace Salon.Providers.ClaudeCode.Tests;

/// <summary>
/// No recording of a usage limit's ending was to be had: the input here is shaped on the line the harness shows,
/// "You've hit your 5-hour limit · resets 5:50am", in the result line of a session that failed.
/// </summary>
public sealed class ProviderLimitTests
{
    private const string Message = "You've hit your 5-hour limit · resets 5:50am";

    private static AgentFinished Ends(string text, bool isError = true, int exitCode = 1, string stderr = "", DateTimeOffset? now = null, bool verdict = false)
    {
        var stream = new ClaudeStream(".", verdict, new Clock(now ?? new DateTimeOffset(2026, 3, 10, 2, 0, 0, TimeSpan.Zero)));
        stream.Read(JsonSerializer.Serialize(new { type = "result", subtype = "success", is_error = isError, result = text }));
        return stream.Finish(new ProcessEnd(exitCode, stderr, null)).OfType<AgentFinished>().Single();
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public void A_failed_session_that_ends_on_the_limits_line_carries_the_limit_and_its_next_reset(bool isError, int exitCode)
    {
        var finished = Ends(Message, isError, exitCode);

        Assert.False(finished.Succeeded);
        Assert.True(finished.NoAnswer);
        Assert.Equal(new ProviderLimit(new DateTimeOffset(2026, 3, 10, 5, 50, 0, TimeSpan.Zero)), finished.Limit);
        Assert.Equal(Message, finished.Result);
    }

    [Fact]
    public void A_reset_time_already_past_today_is_tomorrows()
    {
        var finished = Ends(Message, now: new DateTimeOffset(2026, 3, 10, 5, 50, 0, TimeSpan.Zero));

        Assert.Equal(new DateTimeOffset(2026, 3, 11, 5, 50, 0, TimeSpan.Zero), finished.Limit!.ResetsAt);
    }

    [Theory]
    [InlineData("You've hit your 5-hour limit")]
    [InlineData("You've hit your weekly limit · resets Oct 9, 5am")]
    [InlineData("You've hit your limit · resets soon")]
    [InlineData("You've hit your limit · resets 5am (Nowhere/Nothing)")]
    public void A_limit_whose_reset_cannot_be_read_carries_no_time(string text) =>
        Assert.Equal(new ProviderLimit(), Ends(text).Limit);

    [Fact]
    public void The_line_on_the_error_output_is_read_too() =>
        Assert.NotNull(Ends("", stderr: Message + "\n").Limit);

    [Fact]
    public void A_result_that_succeeded_is_no_limit_though_it_says_the_same()
    {
        var finished = Ends(Message, isError: false, exitCode: 0);

        Assert.True(finished.Succeeded);
        Assert.Null(finished.Limit);
    }

    [Fact]
    public void A_failure_that_only_mentions_a_limit_is_no_limit() =>
        Assert.Null(Ends("The test expects \"You've hit your 5-hour limit\" and got nothing.").Limit);

    [Fact]
    public void A_verify_step_ended_by_the_limit_gives_no_verdict() =>
        Assert.NotNull(Ends(Message, verdict: true).Limit);

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
