namespace Salon.Core.Tests;

public class AgentReportsTests
{
    private static string One(string kind, string title) => $$"""[{ "kind": "{{kind}}", "title": "{{title}}", "detail": "" }]""";

    [Fact]
    public void A_title_over_the_limit_is_refused_and_the_refusal_names_the_limit()
    {
        var (findings, why) = AgentReports.Read(One("note", new string('a', 61)));

        Assert.Null(findings);
        Assert.Contains("60", why);
        Assert.NotNull(AgentReports.Read(One("note", new string('a', 60))).Findings);
    }

    [Theory]
    [InlineData("bug")]
    [InlineData("")]
    public void A_kind_outside_the_four_is_refused(string kind)
    {
        var (findings, why) = AgentReports.Read(One(kind, "A title"));

        Assert.Null(findings);
        Assert.Contains("to fix, unverified, follow-up, note", why);
    }
}
