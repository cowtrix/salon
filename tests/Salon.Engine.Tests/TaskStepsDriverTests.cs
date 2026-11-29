using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class TaskStepsDriverTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private const string Plan = "# A plan\n\n- [x] **a** Done.\n- [ ] **b** Two.\n- [ ] **c** (after b) Three.\n- [ ] **d** (gate) Land.\n";

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, params string[] steps) =>
        repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing))).StartAsync(Direct, new TaskOptions { TaskId = id, Steps = steps });

    [Fact]
    public async Task A_task_started_for_steps_records_them_in_its_first_event()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-1-a-plan.md", Plan);

        await Start(repo, "for-steps", "tst-pl-1c", "TST-PL-1b");

        Assert.Equal(["TST-PL-1c", "TST-PL-1b"], Assert.IsType<TaskStarted>(repo.Events("for-steps")[0]).Steps);
        Assert.Equal(["TST-PL-1c", "TST-PL-1b"], TaskState.Fold(repo.Events("for-steps")).PlanSteps);
    }

    [Fact]
    public async Task A_task_started_for_no_steps_records_none()
    {
        using var repo = new SimulatedTestRepo();

        await Start(repo, "plain");

        Assert.Null(Assert.IsType<TaskStarted>(repo.Events("plain")[0]).Steps);
    }

    [Theory]
    [InlineData("TST-PL-1a", "done already")]
    [InlineData("TST-PL-1d", "a gate")]
    [InlineData("TST-PL-1k", "not a step of TST-PL-1")]
    [InlineData("TST-PL-2a", "no plan TST-PL-2")]
    [InlineData("nonsense", "not a step of a plan")]
    public async Task A_start_for_steps_that_cannot_be_done_is_refused_and_leaves_no_task(string step, string says)
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-1-a-plan.md", Plan);

        var e = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "refused", step));

        Assert.Contains(says, e.Message);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "refused")));
        Assert.False(File.Exists(Path.Combine(repo.Root, "docs", "salon", "catalogue.json")));
    }
}
