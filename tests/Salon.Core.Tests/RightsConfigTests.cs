using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class RightsConfigTests
{
    private static SalonConfig Parse(string rights) => SalonJson.ParseConfig($$"""{ "rights": {{rights}} }""");

    private static string Refused(string rights) => Assert.Throws<JsonException>(() => Parse(rights)).Message;

    private const string Full = """
        {
          "web-read": { "hosts": ["docs.example.com", "example.org"], "any": true, "maxBytes": 5000, "timeoutSeconds": 10, "fetches": 3 },
          "search": { "provider": "tavily", "queries": 4 }
        }
        """;

    [Fact]
    public void A_file_without_the_section_offers_no_rights()
    {
        Assert.Null(SalonJson.ParseConfig("{}").Rights);
        Assert.Null(SalonJson.ParseConfig("""{ "rights": null }""").Rights);
    }

    [Fact]
    public void The_section_is_read()
    {
        var rights = Parse(Full).Rights!;
        Assert.Equal(["docs.example.com", "example.org"], rights.WebRead!.Hosts);
        Assert.True(rights.WebRead.Any);
        Assert.Equal(5000, rights.WebRead.MaxBytes);
        Assert.Equal(10, rights.WebRead.TimeoutSeconds);
        Assert.Equal(3, rights.WebRead.Fetches);
        Assert.Equal("tavily", rights.Search!.Provider);
        Assert.Equal(4, rights.Search.Queries);
    }

    [Fact]
    public void Any_is_off_and_limits_take_their_defaults_when_not_given()
    {
        var web = Parse("""{ "web-read": { "hosts": ["example.org"] } }""").Rights!.WebRead!;
        Assert.False(web.Any);
        Assert.Null(Parse("""{ "web-read": { "hosts": ["example.org"] } }""").Rights!.Search);
        // A salon.json that writes only hosts relies on these to bound what a step may read.
        Assert.Equal(WebReadConfig.DefaultFetches, web.FetchesOrDefault);
        Assert.Equal(WebReadConfig.DefaultMaxBytes, web.MaxBytesOrDefault);
        Assert.Equal(WebReadConfig.DefaultTimeoutSeconds, web.TimeoutSecondsOrDefault);
    }

    [Fact]
    public void An_unknown_right_is_refused_by_name()
    {
        var message = Refused("""{ "shell": { } }""");
        Assert.Contains("shell", message);
        Assert.Contains("web-read", message);
    }

    [Theory]
    [InlineData("""{ "web-read": { "hosts": [], "maxBytes": 0 } }""", "maxBytes")]
    [InlineData("""{ "web-read": { "hosts": [], "timeoutSeconds": -1 } }""", "timeoutSeconds")]
    [InlineData("""{ "web-read": { "hosts": [], "fetches": 0 } }""", "fetches")]
    [InlineData("""{ "search": { "provider": "tavily", "queries": 0 } }""", "queries")]
    public void A_limit_below_one_is_refused_by_name(string rights, string named) =>
        Assert.Contains(named, Refused(rights));

    [Theory]
    [InlineData("https://example.org")]
    [InlineData("example.org/path")]
    [InlineData("example.org?x=1")]
    [InlineData("example.org:8080")]
    [InlineData("exa mple.org")]
    [InlineData("")]
    [InlineData("*.example.org")]
    [InlineData("example..org")]
    [InlineData(".example.org")]
    [InlineData("user@example.org")]
    public void A_host_that_is_not_a_plain_host_name_is_refused(string host)
    {
        var message = Refused($$"""{ "web-read": { "hosts": ["{{host}}"] } }""");
        Assert.Contains("host", message);
    }

    [Fact]
    public void A_search_provider_salon_does_not_have_is_refused_naming_the_one_it_has() =>
        Assert.Contains("tavily", Refused("""{ "search": { "provider": "brave" } }"""));

    [Fact]
    public void A_search_without_a_provider_and_a_wrong_shape_are_refused()
    {
        Assert.Contains("provider", Refused("""{ "search": { } }"""));
        Assert.Contains("hostz", Refused("""{ "web-read": { "hostz": [] } }"""));
        Assert.Throws<JsonException>(() => Parse("""[ "web-read" ]"""));
        Assert.Throws<JsonException>(() => Parse("""{ "web-read": { "hosts": "example.org" } }"""));
        Assert.Throws<JsonException>(() => Parse("""{ "web-read": { "hosts": [], "fetches": 1.5 } }"""));
    }
}
