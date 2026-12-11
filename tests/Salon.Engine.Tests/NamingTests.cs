using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class NamingTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static FakeToolCall Call(string tool, params string[] select) => new() { Tool = tool, Select = [.. select] };

    private static FakeAttempt Calling(FakeAttempt attempt, params FakeToolCall[] calls) => attempt with { ToolCalls = [.. calls] };

    private static TaskView ViewOf(SimulatedTestRepo repo,Workflow workflow, string taskId) => TaskView.Build(taskId, workflow, [.. repo.Events(taskId)]);

    [Fact]
    public async Task The_first_author_names_the_task_and_the_name_and_icon_are_trimmed()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Calling(Passing, Call("name_task", "  Fix the login ", " 🔧\t"))));

        var result = await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var named = Assert.Single(events.OfType<TaskNamed>());
        Assert.Equal(("Fix the login", "🔧"), (named.Name, named.Icon));
        Assert.Empty(events.OfType<ToolCallRefused>());
        Assert.Empty(events.OfType<ToolCallStarted>());
        var view = ViewOf(repo, Direct, result.TaskId);
        Assert.Equal(("Fix the login", "🔧"), (view.Name, view.Icon));
        Assert.Contains("name_task", provider.Requests[0].Tools!.Names);
        Assert.Contains("## Naming the task", provider.Requests[0].Prompt);
    }

    [Fact]
    public async Task A_task_nobody_named_has_neither()
    {
        using var repo = new SimulatedTestRepo();

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        var view = ViewOf(repo, Direct, result.TaskId);
        Assert.Empty(repo.Events(result.TaskId).OfType<TaskNamed>());
        Assert.Equal((null, null), (view.Name, view.Icon));
    }

    [Fact]
    public async Task A_later_call_in_the_same_attempt_replaces_the_name()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Calling(Passing, Call("name_task", "First", "🥇"), Call("name_task", "Second", "🥈"))));

        var result = await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions());

        Assert.Equal(["First", "Second"], repo.Events(result.TaskId).OfType<TaskNamed>().Select(n => n.Name));
        var view = ViewOf(repo, Direct, result.TaskId);
        Assert.Equal(("Second", "🥈"), (view.Name, view.Icon));
    }

    [Fact]
    public async Task A_second_attempt_is_not_offered_the_tool_and_a_call_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Failing, Calling(Passing, Call("name_task", "Late", "🐢"))));

        var result = await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions());

        var implement = provider.Requests.Where(r => r.StepId == "implement").ToList();
        Assert.Equal(2, implement.Count);
        Assert.Contains("name_task", implement[0].Tools!.Names);
        Assert.DoesNotContain("name_task", implement[1].Tools!.Names);
        Assert.DoesNotContain("## Naming the task", implement[1].Prompt);
        var events = repo.Events(result.TaskId);
        Assert.Empty(events.OfType<TaskNamed>());
        var refused = Assert.Single(events.OfType<ToolCallRefused>());
        Assert.Equal(("implement", 2, "name_task"), (refused.StepId, refused.Attempt, refused.Tool));
        Assert.Contains("does not name the task", refused.Reason);
    }

    [Fact]
    public async Task After_a_name_is_given_a_second_attempt_cannot_change_it()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Calling(Failing, Call("name_task", "Early", "🐇")), Calling(Passing, Call("name_task", "Again", "🐢"))));

        var result = await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Equal("Early", Assert.Single(events.OfType<TaskNamed>()).Name);
        Assert.Equal(2, Assert.Single(events.OfType<ToolCallRefused>()).Attempt);
    }

    [Fact]
    public async Task A_later_provider_step_is_not_offered_the_tool_and_a_call_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Passing);
        script.Steps["review"] = [new FakeAttempt { ToolCalls = [Call("name_task", "Reviewer", "🧐")] }];
        var provider = new FakeProvider(script);

        var result = await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions());

        var review = Assert.Single(provider.Requests, r => r.StepId == "review");
        Assert.Equal(["build", "test", "report", "report_friction"], review.Tools!.Names);
        Assert.DoesNotContain("name_task", review.Prompt);
        var events = repo.Events(result.TaskId);
        Assert.Empty(events.OfType<TaskNamed>());
        var refused = Assert.Single(events.OfType<ToolCallRefused>());
        Assert.Equal("review", refused.StepId);
    }

    public static TheoryData<string, string, string> Bad() => new()
    {
        { "", "🔧", "empty" },
        { "   ", "🔧", "empty" },
        { "0123456789012345678901234567890123456789X", "🔧", "41 characters" },
        { "two\nlines", "🔧", "one line" },
        { "Fine", "x", "one emoji" },
        { "Fine", "🔧🔧", "one emoji" },
        { "Fine", "", "one emoji" },
        { "Fine", "7", "one emoji" },
    };

    [Theory]
    [MemberData(nameof(Bad))]
    public async Task A_bad_name_or_icon_is_refused_with_the_reason_and_the_agent_may_try_again(string name, string icon, string reason)
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Calling(Passing, Call("name_task", name, icon), Call("name_task", "Good", "✅"))));

        var result = await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var refused = Assert.Single(events.OfType<ToolCallRefused>());
        Assert.Contains(reason, refused.Reason);
        var named = Assert.Single(events.OfType<TaskNamed>());
        Assert.Equal("Good", named.Name);
        Assert.True(named.Seq > refused.Seq);
        Assert.Contains(events.OfType<AgentOutput>(), o => o.Text.Contains("Refused: ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_bad_call_alone_leaves_the_task_unnamed_and_the_step_working()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Calling(Passing, Call("name_task", "", "🔧"))));

        var result = await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions());

        Assert.Empty(repo.Events(result.TaskId).OfType<TaskNamed>());
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public async Task The_wrong_number_of_arguments_is_refused(int count)
    {
        using var repo = new SimulatedTestRepo();
        var given = new[] { "Name", "🔧", "extra" }[..count];
        var provider = new FakeProvider(Script(Calling(Passing, Call("name_task", given))));

        var result = await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Contains("Give a name and an icon", Assert.Single(events.OfType<ToolCallRefused>()).Reason);
        Assert.Empty(events.OfType<TaskNamed>());
    }

    [Fact]
    public async Task A_project_with_no_build_or_test_command_still_offers_the_naming_tool_and_the_step_works()
    {
        using var repo = new SimulatedTestRepo(DefaultConfig with { Checks = new Dictionary<string, string> { ["lint"] = "echo ok" } });
        var workflow = Direct with { Steps = [.. Direct.Steps.Select(s => s.Kind == StepKind.Check ? s with { Checks = ["lint"] } : s)] };
        var provider = new FakeProvider(Script(Calling(Passing, Call("name_task", "Plain", "📝"))));

        var result = await repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions());

        Assert.Equal([DeleteFiles.Tool, "name_task", "cannot_do", "describe_change", "report_friction"], provider.Requests[0].Tools!.Names);
        Assert.Equal("Plain", Assert.Single(repo.Events(result.TaskId).OfType<TaskNamed>()).Name);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task A_resumed_first_attempt_of_a_task_already_named_is_not_offered_the_tool()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.DriverWithChecks(new FakeProvider(Script(Calling(Passing, Call("name_task", "One", "🥇")))));
        first.Probe = (p, s, a) => p == DriverPoint.AfterProvider && s == "implement" && a == 1;
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Direct, new TaskOptions { TaskId = "task" }));
        var provider = new FakeProvider(Script(Calling(Passing, Call("name_task", "Two", "🥈"))));

        await repo.DriverWithChecks(provider).ResumeAsync("task");

        Assert.DoesNotContain("name_task", provider.Requests.First(r => r.StepId == "implement").Tools!.Names);
        var events = repo.Events("task");
        Assert.Equal("One", Assert.Single(events.OfType<TaskNamed>()).Name);
        Assert.Single(events.OfType<ToolCallRefused>());
    }
}
