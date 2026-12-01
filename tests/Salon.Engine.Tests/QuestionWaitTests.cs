using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class QuestionWaitTests
{
    private static readonly Workflow Planning = Templates.Load("direct") with { Id = Plans.Workflow };

    private const string Options = """[{"label":"One","leadsTo":"here","costToUndo":"little"},{"label":"Two","leadsTo":"there","costToUndo":"much"}]""";

    private static FakeToolCall Ask => new() { Tool = Questions.Ask, Select = ["Who reads it?", "", "Step b"] };

    private static FakeToolCall Meanwhile => new() { Tool = Questions.Choose, Select = ["Which", Options, "a", "smaller", "", "true"] };

    private static FakeToolCall Blocking => new() { Tool = Questions.Choose, Select = ["Which", Options, "a", "smaller", "", ""] };

    private static async Task<(SimulatedTestRepo Repo, TaskResult Result, FakeProvider Provider)> Start(FakeAttempt attempt)
    {
        var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(SimulatedTestRepo.Script(attempt));
        var result = await repo.DriverWithChecks(provider).StartAsync(Planning, new TaskOptions { TaskId = "asking" });
        return (repo, result, provider);
    }

    [Theory]
    [MemberData(nameof(Waiting))]
    public async Task A_planning_step_that_ends_with_a_question_open_neither_passes_nor_fails_and_nothing_after_it_runs(FakeToolCall[] calls)
    {
        var (repo, result, provider) = await Start(SimulatedTestRepo.Passing with { ToolCalls = [.. calls] });
        using var _ = repo;

        var events = repo.Events(result.TaskId);
        var finished = Assert.Single(events.OfType<StepFinished>());
        Assert.True(finished.Asking);
        Assert.False(finished.Succeeded);
        Assert.NotNull(finished.Commit);
        Assert.Equal(["src/ok.txt"], finished.Files);
        Assert.Empty(events.OfType<CheckResult>());
        Assert.Empty(events.OfType<Escalated>());
        Assert.Single(provider.Requests);

        var state = TaskState.Fold(events);
        Assert.Equal(TaskOutcome.Running, result.Outcome);
        Assert.True(state.WaitsOnAnswers);
        Assert.Equal(new WaitForAnswers("implement"), Planner.Next(state, Planning));
        Assert.Equal(finished.Commit, repo.Rev(result.TaskBranch));
    }

    public static TheoryData<FakeToolCall[]> Waiting => new() { new[] { Ask }, new[] { Blocking }, new[] { Meanwhile, Ask } };

    [Fact]
    public async Task A_step_that_asks_and_writes_nothing_waits_and_has_not_failed_for_changing_nothing()
    {
        var (repo, result, _) = await Start(new FakeAttempt { ToolCalls = [Ask] });
        using var _ = repo;

        var finished = Assert.Single(repo.Events(result.TaskId).OfType<StepFinished>());
        Assert.True(finished.Asking);
        Assert.Null(finished.Commit);
        Assert.DoesNotContain("changed nothing", finished.Result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_fork_the_plan_may_go_on_past_holds_nothing_and_the_task_goes_on_to_its_checks_and_review()
    {
        var (repo, result, provider) = await Start(SimulatedTestRepo.Passing with { ToolCalls = [Meanwhile] });
        using var _ = repo;

        var events = repo.Events(result.TaskId);
        Assert.False(events.OfType<StepFinished>().First().Asking);
        Assert.NotEmpty(events.OfType<CheckResult>());
        Assert.Contains(provider.Requests, r => r.Kind == AgentStepKind.Verify);
        Assert.False(TaskState.Fold(events).WaitsOnAnswers);
    }

    [Fact]
    public async Task A_step_whose_agent_failed_after_asking_fails_as_any_does()
    {
        var (repo, result, _) = await Start(SimulatedTestRepo.Passing with { ToolCalls = [Ask], Succeeded = false });
        using var _ = repo;

        var finished = repo.Events(result.TaskId).OfType<StepFinished>().First();
        Assert.False(finished.Asking);
        Assert.False(finished.Succeeded);
    }

    [Fact]
    public async Task Resuming_a_task_that_waits_on_answers_runs_nothing()
    {
        var (repo, result, provider) = await Start(SimulatedTestRepo.Passing with { ToolCalls = [Ask] });
        using var _ = repo;
        var before = repo.Events(result.TaskId).Count;

        var resumed = await repo.DriverWithChecks(provider).ResumeAsync(result.TaskId);

        Assert.Equal(TaskOutcome.Running, resumed.Outcome);
        Assert.Single(provider.Requests);
        Assert.True(TaskState.Fold(repo.Events(result.TaskId)).WaitsOnAnswers);
        Assert.DoesNotContain(repo.Events(result.TaskId).Skip(before), e => e is StepStarted or StepFinished);
    }

    [Fact]
    public async Task A_task_that_waits_on_answers_may_be_declined()
    {
        var (repo, result, provider) = await Start(SimulatedTestRepo.Passing with { ToolCalls = [Ask] });
        using var _ = repo;

        var declined = await repo.DriverWithChecks(provider).GiveUpAsync(result.TaskId, "not now");

        Assert.True(declined.Declined);
        var events = repo.Events(result.TaskId);
        Assert.Contains("Declined while it waited on answers", Assert.Single(events.OfType<Escalated>()).Reason, StringComparison.Ordinal);
        Assert.Single(events.OfType<GivenUp>());
        Assert.False(TaskState.Fold(events).WaitsOnAnswers);
    }
}
