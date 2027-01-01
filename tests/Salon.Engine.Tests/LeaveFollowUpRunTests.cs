using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class LeaveFollowUpRunTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static FakeToolCall Left(string title) =>
        new() { Tool = LeaveFollowUp.Tool, Select = [title, "Read the log.", "No row is skipped.", "3"] };

    private static FakeAttempt Leaving(FakeAttempt attempt, params string[] titles) => attempt with { ToolCalls = [.. titles.Select(Left)] };

    private static Task<TaskResult> Start(SimulatedTestRepo repo, Workflow workflow, FakeProvider provider, params string[] steps) =>
        repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions { TaskId = "task", Steps = steps });

    private static string? Kept(SimulatedTestRepo repo) => TaskState.Fold(repo.Events("task")).FollowUp?.Title;

    [Fact]
    public async Task A_later_call_replaces_the_follow_up()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Leaving(Passing, "First", "Second")));

        await Start(repo, Direct, provider);

        Assert.Contains(LeaveFollowUp.Tool, provider.Requests[0].Tools!.Names);
        Assert.Contains("## A follow-up", provider.Requests[0].Prompt);
        Assert.Equal("Second", Kept(repo));
        Assert.Empty(repo.Events("task").OfType<ToolCallRefused>());
    }

    [Theory]
    [InlineData(null, "The first try")]
    [InlineData("The second try", "The second try")]
    public async Task A_later_attempt_keeps_the_follow_up_unless_it_leaves_another(string? again, string kept)
    {
        using var repo = new SimulatedTestRepo();
        var second = again is null ? Passing : Leaving(Passing, again);

        await Start(repo, Reviewed, new FakeProvider(Script(Leaving(Failing, "The first try"), second)));

        Assert.Equal(kept, Kept(repo));
    }

    [Fact]
    public async Task A_reviewer_is_not_offered_the_tool_and_a_call_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Passing);
        script.Steps["review"] = [Leaving(new FakeAttempt(), "Mine")];
        var provider = new FakeProvider(script);

        await Start(repo, Reviewed, provider);

        var review = Assert.Single(provider.Requests, r => r.StepId == "review");
        Assert.DoesNotContain(LeaveFollowUp.Tool, review.Tools!.Names);
        Assert.DoesNotContain(LeaveFollowUp.Tool, review.Prompt);
        Assert.Contains("Only an author", Assert.Single(repo.Events("task").OfType<ToolCallRefused>()).Reason);
        Assert.Null(Kept(repo));
    }

    [Fact]
    public async Task The_author_of_a_plans_task_is_not_offered_the_tool_and_a_call_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
        repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        var provider = new FakeProvider(Script(Leaving(Passing, "Mine")));

        await Start(repo, Direct, provider, "TST-PL-1a");

        Assert.DoesNotContain(LeaveFollowUp.Tool, provider.Requests[0].Tools!.Names);
        Assert.Contains("steps of the plan", Assert.Single(repo.Events("task").OfType<ToolCallRefused>()).Reason);
        Assert.Null(Kept(repo));
    }
}
