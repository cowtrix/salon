using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class ReportFrictionRunTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static FakeAttempt Reporting(FakeAttempt attempt, params string[] texts) =>
        attempt with { ToolCalls = [.. texts.Select(text => new FakeToolCall { Tool = ReportFriction.Tool, Select = [text] })] };

    private static Task<TaskResult> Start(SimulatedTestRepo repo, FakeProvider provider) =>
        repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions { TaskId = "task" });

    [Fact]
    public async Task An_author_and_a_reviewer_are_offered_the_tool_and_what_each_says_is_logged()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Reporting(Passing, "\r\nThe look tool.\r\nTwenty calls.\r\n"));
        script.Steps["review"] = [Reporting(new FakeAttempt(), "The diff was cut.")];
        var provider = new FakeProvider(script);

        await Start(repo, provider);

        Assert.All(provider.Requests, request =>
        {
            Assert.Contains(ReportFriction.Tool, request.Tools!.Names);
            Assert.Contains(Texts.Template("report-friction"), request.Prompt);
        });
        Assert.Equal(["implement", "review"], provider.Requests.Select(r => r.StepId));
        Assert.Equal(
            [("implement", 1, "The look tool.\nTwenty calls."), ("review", 1, "The diff was cut.")],
            repo.Events("task").OfType<FrictionReported>().Select(r => (r.StepId, r.Attempt, r.Text)));
        Assert.Empty(repo.Events("task").OfType<ToolCallRefused>());
    }

    [Fact]
    public async Task A_step_that_calls_nothing_passes_and_is_not_asked_again()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing));

        var result = await Start(repo, provider);

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(2, provider.Requests.Count);
        Assert.Empty(repo.Events("task").OfType<FrictionReported>());
    }

    [Fact]
    public async Task An_empty_text_a_long_one_and_a_third_report_are_refused_and_the_step_works()
    {
        using var repo = new SimulatedTestRepo();
        var longest = new string('a', ReportFriction.Longest);

        var result = await Start(repo, new FakeProvider(Script(Reporting(Passing, " \n ", longest + "a", longest, "Second.", "Third."))));

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal([longest, "Second."], repo.Events("task").OfType<FrictionReported>().Select(r => r.Text));
        var refused = repo.Events("task").OfType<ToolCallRefused>().ToList();
        Assert.All(refused, r => Assert.Equal(ReportFriction.Tool, r.Tool));
        Assert.Collection(refused,
            r => Assert.Contains("empty", r.Reason),
            r => Assert.Contains("601 characters", r.Reason),
            r => Assert.Contains("the most it may make", r.Reason));
    }

    [Fact]
    public async Task A_later_attempt_has_reports_of_its_own()
    {
        using var repo = new SimulatedTestRepo();

        await Start(repo, new FakeProvider(Script(Reporting(Failing, "One.", "Two."), Reporting(Passing, "Three."))));

        Assert.Equal([1, 1, 2], repo.Events("task").OfType<FrictionReported>().Select(r => r.Attempt));
    }

    [Fact]
    public async Task A_resumed_attempt_counts_the_reports_it_left_before_the_stop()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.DriverWithChecks(new FakeProvider(Script(Reporting(Passing, "One."))));
        first.Probe = (p, s, _) => p == DriverPoint.AfterProvider && s == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Reviewed, new TaskOptions { TaskId = "task" }));

        await repo.DriverWithChecks(new FakeProvider(Script(Reporting(Passing, "Two.", "Three.")))).ResumeAsync("task");

        Assert.Equal(["One.", "Two."], repo.Events("task").OfType<FrictionReported>().Select(r => r.Text));
        Assert.Equal(("implement", 1), Assert.Single(repo.Events("task").OfType<ToolCallRefused>().Select(r => (r.StepId, r.Attempt))));
    }
}
