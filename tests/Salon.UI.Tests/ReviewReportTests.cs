using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class ReviewReportTests : BunitContext
{
    public ReviewReportTests()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        // An opened report is drawn in a dialog, which asks the browser for its script.
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<StepDetail> Open(params TaskEvent[] after)
    {
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/r" },
            Started(1),
            .. after,
        ];
        var task = TaskView.Build("r", Samples.Reviewed, [.. events.Select((e, i) => e with { Seq = i + 1 })]);
        return Render<StepDetail>(parameters => parameters.Add(p => p.Step, task.FindStep("review")!));
    }

    private static StepStarted Started(int attempt) => new() { StepId = "review", Attempt = attempt, BaseCommit = "c0", Model = "m" };

    private static StepFinished Finished(bool passed, string result, int attempt = 1, bool noAnswer = false) =>
        new() { StepId = "review", Attempt = attempt, Succeeded = passed, Result = result, NoAnswer = noAnswer };

    private static ReportSent Sent(params Finding[] findings) => new() { StepId = "review", Attempt = 1, Findings = findings };

    private static IEnumerable<string> Titles(IRenderedComponent<StepDetail> detail) =>
        detail.FindAll(".finding-title").Select(t => t.TextContent);

    [Fact]
    public void A_reported_review_draws_its_verdict_and_every_finding_with_its_detail_closed()
    {
        var detail = Open(
            Sent(
                new Finding(FindingKind.ToFix, "The last row is written twice", "Start one later."),
                new Finding(FindingKind.Unverified, "A full disk was not tried", ""),
                new Finding(FindingKind.FollowUp, "The importer does the same", ""),
                new Finding(FindingKind.Note, "The offset file is new", "")),
            Finished(false, "- to fix: The last row is written twice"));

        Assert.Equal("Failed", detail.Find(".agent-report h3").TextContent);
        Assert.Equal(["To fix", "Unverified", "Follow-up", "Note"], detail.FindAll(".finding-kind").Select(k => k.TextContent));
        Assert.Equal(["The last row is written twice", "A full disk was not tried", "The importer does the same", "The offset file is new"], Titles(detail));
        var opened = Assert.Single(detail.FindAll(".findings details"));
        Assert.False(opened.HasAttribute("open"));
        Assert.Contains("Start one later.", opened.TextContent);

        detail.Find(".agent-report .long-open").Click();

        Assert.Contains("to fix: The last row is written twice", detail.Find("[role=dialog]").TextContent);
    }

    [Fact]
    public void A_review_with_no_report_keeps_its_text()
    {
        var detail = Open(Finished(true, "It resumes where it stopped.\n\nThe importer does not."));

        Assert.Equal("Passed", detail.Find(".agent-report h3").TextContent);
        Assert.Equal("It resumes where it stopped.", detail.Find(".agent-report .first-line").TextContent);

        detail.Find(".agent-report .long-open").Click();

        Assert.Contains("The importer does not.", detail.Find("[role=dialog]").TextContent);
    }

    [Fact]
    public void A_failed_review_that_reported_no_findings_keeps_the_reviewers_words()
    {
        var detail = Open(Sent(), Finished(false, "The tests do not run."));

        Assert.Equal("The tests do not run.", detail.Find(".agent-report .markdown").TextContent.Trim());
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, true)]
    public void A_review_that_gave_no_verdict_is_not_drawn_as_a_fail(bool noAnswer, bool stoppedAtTime, bool timedOutInAnOlderLog)
    {
        var detail = Open(Finished(false, "it ended early", noAnswer: noAnswer) with { StoppedAtTime = stoppedAtTime, TimedOut = timedOutInAnOlderLog });

        Assert.Equal("No verdict", detail.Find(".agent-report h3").TextContent);
        Assert.Empty(detail.FindAll(".result.failed"));
        Assert.Contains("it ended early", detail.Find(".agent-report").TextContent);
    }

    [Fact]
    public void Each_attempt_of_a_review_keeps_its_own_findings_and_those_of_a_cut_off_one_do_not_count()
    {
        var detail = Open(
            Sent(new Finding(FindingKind.ToFix, "Of the first", "")),
            Finished(false, "- to fix: Of the first"),
            Started(2),
            new ReportSent { StepId = "review", Attempt = 2, Findings = [new Finding(FindingKind.Note, "Before the cut", "")] },
            Started(2),
            Finished(true, "pass", attempt: 2));

        Assert.Empty(Titles(detail));

        detail.FindAll(".tabs.small button")[1].Click();
        Assert.Empty(Titles(detail));

        detail.FindAll(".tabs.small button")[0].Click();
        Assert.Equal(["Of the first"], Titles(detail));
    }
}
