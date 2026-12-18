namespace Salon.Core.Tests;

public class AgentReportsTests
{
    private static string One(string kind, string title) => $$"""[{ "kind": "{{kind}}", "title": "{{title}}", "detail": "" }]""";

    [Fact]
    public void A_title_over_the_limit_is_refused_and_the_refusal_names_the_limit()
    {
        var (findings, why) = AgentReports.Read(One("to fix", new string('a', 61)));

        Assert.Null(findings);
        Assert.Contains("60", why);
        Assert.NotNull(AgentReports.Read(One("to fix", new string('a', 60))).Findings);
    }

    [Theory]
    [InlineData("note")]
    [InlineData("bug")]
    [InlineData("")]
    public void A_kind_outside_the_three_is_refused(string kind)
    {
        var (findings, why) = AgentReports.Read(One(kind, "A title"));

        Assert.Null(findings);
        Assert.EndsWith("not one of: to fix, unverified, follow-up.", why);
    }

    [Fact]
    public void A_note_that_a_log_already_holds_is_still_named_in_a_reviews_result()
    {
        var line = SalonJson.SerializeEvent(new ReportSent { StepId = "review", Attempt = 1, Findings = [new Finding(FindingKind.Note, "An old remark", "")] });
        var logged = Assert.IsType<ReportSent>(SalonJson.ParseEvent(line));

        Assert.Equal("- note: An old remark", AgentReports.Result(logged.Findings, passed: true, otherwise: ""));
    }

    [Theory]
    [InlineData("mostly done")]
    [InlineData(null)]
    public void An_authors_verdict_outside_the_three_is_refused(string? verdict)
    {
        var (findings, _, why) = AgentReports.Sent(verdict is null ? ["[]"] : ["[]", verdict], author: true);

        Assert.Null(findings);
        Assert.Contains("done, partly done, needs you", why);
    }

    private static (SuggestedAct? Act, string? Refusal) Suggest(string suggestion, long? budget = 1000) =>
        AgentReports.Suggested(["[]", "", suggestion], budget);

    [Theory]
    [InlineData("approve")]
    [InlineData("send back")]
    [InlineData("retry")]
    [InlineData("retry with a note")]
    [InlineData("add budget")]
    [InlineData("merge")]
    [InlineData("resume")]
    [InlineData("archive")]
    [InlineData("message")]
    public void An_act_that_ends_and_undoes_nothing_may_be_suggested(string act)
    {
        var (suggested, why) = Suggest($$"""{ "act": "{{act}}", "reason": "The disk was full" }""");

        Assert.Null(why);
        Assert.Equal(new SuggestedAct(act, null, "The disk was full"), suggested);
    }

    [Theory]
    [InlineData("decline", "never suggested")]
    [InlineData("Revert", "never suggested")]
    [InlineData("delete the repository", "not one of")]
    public void Decline_revert_and_any_act_outside_the_list_are_refused_with_a_reason_for_the_agent(string act, string said)
    {
        var (suggested, why) = Suggest($$"""{ "act": "{{act}}", "reason": "Because" }""");

        Assert.Null(suggested);
        Assert.Contains(said, why);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1001)]
    public void An_amount_of_zero_or_below_or_above_the_budget_is_refused(long amount)
    {
        var (suggested, why) = Suggest($$"""{ "act": "add budget", "amount": {{amount}}, "reason": "Needs more" }""");

        Assert.Null(suggested);
        Assert.NotNull(why);
    }

    [Fact]
    public void An_amount_up_to_the_budget_is_kept_and_only_a_budget_act_takes_one()
    {
        Assert.Equal(1000, Suggest("""{ "act": "add budget", "amount": 1000, "reason": "Needs more" }""").Act?.Amount);
        Assert.Contains("Only add budget", Suggest("""{ "act": "retry", "amount": 5, "reason": "Again" }""").Refusal);
    }

    [Fact]
    public void A_reason_beyond_120_characters_is_refused_and_one_of_120_is_kept()
    {
        var (suggested, why) = Suggest($$"""{ "act": "retry", "reason": "{{new string('a', 121)}}" }""");

        Assert.Null(suggested);
        Assert.Contains("120", why);
        Assert.NotNull(Suggest($$"""{ "act": "retry", "reason": "{{new string('a', 120)}}" }""").Act);
    }

    [Fact]
    public void A_report_with_no_suggestion_has_none_and_a_reviewers_empty_verdict_is_no_verdict()
    {
        Assert.Equal((null, null), AgentReports.Suggested(["[]"], 1000));
        Assert.NotNull(AgentReports.Sent(["[]", "", "{}"], author: false).Findings);
    }
}
