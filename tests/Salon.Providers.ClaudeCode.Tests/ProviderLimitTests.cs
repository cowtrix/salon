using System.Globalization;
using System.Text.Json;

namespace Salon.Providers.ClaudeCode.Tests;

/// <summary>
/// The input here is shaped on the line the harness shows, "You've hit your 5-hour limit · resets 5:50am", in the
/// result line of a session that failed. After the reset time the harness may add words, as in "You've hit your
/// 5-hour limit · resets 3am (Australia/Sydney) · out of usage credits".
/// </summary>
public sealed class ProviderLimitTests
{
    private const string Message = "You've hit your 5-hour limit · resets 5:50am";

    private static AgentFinished Ends(string text, bool isError = true, int exitCode = 1, string stderr = "", DateTimeOffset? now = null, bool verdict = false, TimeZoneInfo? local = null)
    {
        var clock = new Clock(now ?? new DateTimeOffset(2026, 3, 10, 2, 0, 0, TimeSpan.Zero), local ?? TimeZoneInfo.Utc);
        var stream = new ClaudeStream(".", verdict, clock);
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
    public void A_reset_time_well_past_today_is_tomorrows()
    {
        var finished = Ends(Message, now: new DateTimeOffset(2026, 3, 10, 9, 0, 0, TimeSpan.Zero));

        Assert.Equal(new DateTimeOffset(2026, 3, 11, 5, 50, 0, TimeSpan.Zero), finished.Limit!.ResetsAt);
    }

    [Theory]
    [InlineData("7am", "2026-03-10T07:00:20Z", "2026-03-10T07:00:00Z")]
    [InlineData("11:59pm", "2026-03-11T00:00:20Z", "2026-03-10T23:59:00Z")]
    public void A_reset_that_passed_as_the_session_ended_is_the_one_just_passed(string reset, string now, string expected)
    {
        var finished = Ends($"You've hit your 5-hour limit · resets {reset}", now: DateTimeOffset.Parse(now, CultureInfo.InvariantCulture));

        Assert.Equal(DateTimeOffset.Parse(expected, CultureInfo.InvariantCulture), finished.Limit!.ResetsAt);
    }

    // Built as salon is, with invariant globalisation, under which Windows finds no zone by an IANA id. The
    // machine's zone here is Sydney's in December, so the answer is the same where the named zone is found.
    [Theory]
    [InlineData("Australia/Sydney")]
    [InlineData("Nowhere/Nothing")]
    public void A_reset_that_names_a_zone_gives_a_time_whether_or_not_the_zone_can_be_found(string zone)
    {
        var finished = Ends(
            $"You've hit your 5-hour limit · resets 7am ({zone})",
            now: new DateTimeOffset(2026, 12, 18, 18, 30, 0, TimeSpan.Zero),
            local: TimeZoneInfo.CreateCustomTimeZone("eleven", TimeSpan.FromHours(11), "eleven", "eleven"));

        Assert.Equal(new DateTimeOffset(2026, 12, 19, 7, 0, 0, TimeSpan.FromHours(11)), finished.Limit!.ResetsAt);
    }

    [Fact]
    public void A_reset_followed_by_words_after_a_separator_gives_a_time()
    {
        var finished = Ends(
            "You've hit your 5-hour limit · resets 3am (Australia/Sydney) · out of usage credits",
            now: new DateTimeOffset(2027, 1, 1, 15, 41, 0, TimeSpan.Zero),
            local: TimeZoneInfo.CreateCustomTimeZone("eleven", TimeSpan.FromHours(11), "eleven", "eleven"));

        Assert.Equal(new DateTimeOffset(2027, 1, 2, 3, 0, 0, TimeSpan.FromHours(11)), finished.Limit!.ResetsAt);
        Assert.Equal("You've hit your 5-hour limit · resets 3am (Australia/Sydney) · out of usage credits", finished.Result);
    }

    [Theory]
    [InlineData("You've hit your 5-hour limit")]
    [InlineData("You've hit your weekly limit · resets Oct 9, 5am")]
    [InlineData("You've hit your limit · resets soon")]
    [InlineData("You've hit your weekly limit · resets Oct 9, 5am · out of usage credits")]
    [InlineData("You've hit your 5-hour limit · out of usage credits")]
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

    private sealed class Clock(DateTimeOffset now, TimeZoneInfo local) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone => local;
    }
}
