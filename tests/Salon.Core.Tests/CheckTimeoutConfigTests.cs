using System.Text.Json;

namespace Salon.Core.Tests;

public class CheckTimeoutConfigTests
{
    [Fact]
    public void The_check_timeout_defaults_to_sixty_minutes()
    {
        var config = SalonJson.ParseConfig("""{ "checks": { "build": "make" } }""");

        Assert.Null(config.CheckTimeoutMinutes);
        // A repository that writes no timeout relies on this one to stop a hung check.
        Assert.Equal(60, config.CheckTimeoutOrDefault);
    }

    [Fact]
    public void A_given_check_timeout_is_read()
    {
        var config = SalonJson.ParseConfig("""{ "checkTimeoutMinutes": 90 }""");

        Assert.Equal(90, config.CheckTimeoutOrDefault);
    }

    [Theory]
    [InlineData("""{ "checkTimeoutMinutes": 0 }""")]
    [InlineData("""{ "checkTimeoutMinutes": 10081 }""")]
    public void A_check_timeout_out_of_range_is_refused(string json)
    {
        var error = Assert.ThrowsAny<JsonException>(() => SalonJson.ParseConfig(json));

        Assert.Contains("checkTimeoutMinutes", error.Message);
    }

    [Fact]
    public void A_negative_interval_between_takings_in_is_refused()
    {
        var error = Assert.ThrowsAny<JsonException>(() => SalonJson.ParseConfig("""{ "takeInIntervalMinutes": -1 }"""));

        Assert.Contains("takeInIntervalMinutes", error.Message);
    }

    [Fact]
    public void The_longest_check_timeout_is_accepted()
    {
        var config = SalonJson.ParseConfig($$"""{ "checkTimeoutMinutes": {{SalonConfig.LongestStepTimeoutMinutes}} }""");

        Assert.Equal(SalonConfig.LongestStepTimeoutMinutes, config.CheckTimeoutMinutes);
    }
}
