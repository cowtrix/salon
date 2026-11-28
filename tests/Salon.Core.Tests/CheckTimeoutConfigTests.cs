using System.Text.Json;

namespace Salon.Core.Tests;

public class CheckTimeoutConfigTests
{
    [Fact]
    public void The_check_timeout_defaults_to_sixty_minutes()
    {
        var config = SalonJson.ParseConfig("""{ "checks": { "build": "make" } }""");

        Assert.Null(config.CheckTimeoutMinutes);
        Assert.Equal(60, config.CheckTimeoutOrDefault);
    }

    [Fact]
    public void A_given_check_timeout_is_read_and_written_back()
    {
        var config = SalonJson.ParseConfig("""{ "checkTimeoutMinutes": 90 }""");

        Assert.Equal(90, config.CheckTimeoutOrDefault);
        Assert.Contains("\"checkTimeoutMinutes\": 90", SalonJson.Serialize(config));
        Assert.Equal(90, SalonJson.ParseConfig(SalonJson.Serialize(config)).CheckTimeoutMinutes);
    }

    [Fact]
    public void The_check_timeout_is_not_written_unless_it_was_given()
    {
        var config = SalonJson.ParseConfig("""{ "checks": { "build": "make" } }""");

        Assert.DoesNotContain("checkTimeout", SalonJson.Serialize(config), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("""{ "checkTimeoutMinutes": 0 }""")]
    [InlineData("""{ "checkTimeoutMinutes": -5 }""")]
    [InlineData("""{ "checkTimeoutMinutes": 10081 }""")]
    public void A_check_timeout_out_of_range_is_refused(string json)
    {
        var error = Assert.ThrowsAny<JsonException>(() => SalonJson.ParseConfig(json));

        Assert.Contains("checkTimeoutMinutes", error.Message);
    }

    [Fact]
    public void The_longest_check_timeout_is_accepted()
    {
        var config = SalonJson.ParseConfig($$"""{ "checkTimeoutMinutes": {{SalonConfig.LongestStepTimeoutMinutes}} }""");

        Assert.Equal(SalonConfig.LongestStepTimeoutMinutes, config.CheckTimeoutMinutes);
    }
}
