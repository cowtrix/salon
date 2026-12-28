using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class AuthorReportTests : BunitContext
{
    public AuthorReportTests() => Services.AddSingleton<ITaskFeed>(new FakeFeed());

    private static StepStarted Started(int attempt) => new() { StepId = "implement", Attempt = attempt, BaseCommit = "c0", Model = "m" };

    private static StepFinished Finished(int attempt, string result) => new() { StepId = "implement", Attempt = attempt, Succeeded = true, Result = result };

    [Fact]
    public void An_authors_report_is_drawn_on_the_attempt_that_sent_it_and_no_other()
    {
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "a", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/a" },
            Started(1),
            new ReportSent { StepId = "implement", Attempt = 1, Verdict = ReportVerdict.PartlyDone, Findings = [new Finding(FindingKind.Unverified, "A full disk was not tried", "")] },
            Finished(1, "Half of it."),
            Started(2),
            Finished(2, "The rest.\n\nAll of it."),
        ];
        var task = TaskView.Build("a", Samples.Reviewed, [.. events.Select((e, i) => e with { Seq = i + 1 })]);
        var detail = Render<StepDetail>(parameters => parameters.Add(p => p.Step, task.FindStep("implement")!));

        Assert.Equal("Passed", detail.Find(".agent-report h3").TextContent);
        Assert.Equal("The rest.", detail.Find(".agent-report .first-line").TextContent);
        Assert.Empty(detail.FindAll(".finding-title"));

        detail.FindAll(".tabs.small button")[0].Click();

        Assert.Equal("Partly done", detail.Find(".agent-report h3").TextContent);
        Assert.Equal("A full disk was not tried", detail.Find(".finding-title").TextContent);
    }

    [Theory]
    [InlineData("implement")]
    [InlineData("review")]
    public void A_report_of_an_attempt_a_pause_stopped_says_Paused_and_stands_after_the_transcript(string step)
    {
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "a", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/a" },
            new StepStarted { StepId = step, Attempt = 1, BaseCommit = "c0", Model = "m" },
            new AgentOutput { StepId = step, Attempt = 1, Kind = "text", Text = "Reading." },
            new StepHeld { StepId = step, Attempt = 1 },
        ];
        var task = TaskView.Build("a", Samples.Reviewed, [.. events.Select((e, i) => e with { Seq = i + 1 })]);
        JSInterop.Mode = JSRuntimeMode.Loose;

        var detail = Render<StepDetail>(parameters => parameters.Add(p => p.Step, task.FindStep(step)!));

        Assert.Equal("Paused", detail.Find(".agent-report h3").TextContent);
        // A report stands before the transcript only where it asks something of the person.
        Assert.Equal(["transcript", "result"], detail.FindAll(".attempt .transcript, .attempt .result").Select(e => e.ClassList.First()));
    }
}
