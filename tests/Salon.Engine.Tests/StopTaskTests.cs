using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class StopTaskTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static async Task<(SimulatedTestRepo Repo, Driver Driver, TaskResult Task)> Stalled(int eventsKept)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r" });
        var log = Path.Combine(task.TaskDirectory, "events.jsonl");
        File.WriteAllLines(log, File.ReadAllLines(log)[..eventsKept]);
        return (repo, driver, task);
    }

    [Fact]
    public async Task A_task_that_stalled_part_way_through_a_step_is_escalated_and_given_up_and_finishes()
    {
        var (repo, driver, _) = await Stalled(3);
        using var _ = repo;
        Assert.Equal(TaskOutcome.Running, TaskState.Fold(repo.Events("r")).Outcome);
        var before = repo.Events("r").Count;

        var result = await driver.GiveUpAsync("r", "not wanted");

        var events = repo.Events("r").Skip(before).ToList();
        var stopped = Assert.IsType<StepFinished>(events[0]);
        Assert.False(stopped.Succeeded);
        Assert.Equal("Stopped while it ran, by test.", stopped.Result);
        var escalated = Assert.IsType<Escalated>(events[1]);
        Assert.Equal("Stopped while it ran, by test.", escalated.Reason);
        var given = Assert.IsType<GivenUp>(events[2]);
        Assert.Equal(("test", "not wanted"), (given.By, given.Reason));
        Assert.Contains(events, e => e is TaskFinished { Outcome: TaskOutcome.Escalated });
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.True(TaskState.Fold(repo.Events("r")).Finished);
    }

    [Fact]
    public async Task The_stopped_attempt_is_recorded_as_failed_for_the_step_and_attempt_that_was_running()
    {
        var (repo, driver, _) = await Stalled(3);
        using var _ = repo;
        var state = TaskState.Fold(repo.Events("r"));
        Assert.Equal(StepPhase.InProgress, state.Phase);

        await driver.GiveUpAsync("r");

        var stopped = repo.Events("r").OfType<StepFinished>().Last();
        Assert.Equal((state.CurrentStep, state.CurrentAttempt, false), (stopped.StepId, stopped.Attempt, stopped.Succeeded));
    }

    [Fact]
    public async Task The_stopped_attempt_reads_as_finished_and_failed_not_as_still_running()
    {
        var (repo, driver, _) = await Stalled(3);
        using var _ = repo;
        var running = TaskState.Fold(repo.Events("r")).CurrentStep;

        await driver.GiveUpAsync("r");

        var view = TaskView.Build("r", Direct, repo.Events("r"));
        var step = view.Steps.Single(s => s.Step.Id == running);
        var attempt = step.Attempts[^1];
        Assert.NotNull(attempt.FinishedAt);
        Assert.False(attempt.Succeeded);
        Assert.False(attempt.Interrupted);
        Assert.Equal("Stopped while it ran, by test.", attempt.Result);
        Assert.NotEqual(StepStatus.Running, step.Status);
        Assert.All(view.Steps.SelectMany(s => s.Attempts), a => Assert.NotNull(a.FinishedAt));
    }

    [Fact]
    public async Task A_task_stopped_between_steps_gets_no_finished_step_added()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r" });
        var log = Path.Combine(task.TaskDirectory, "events.jsonl");
        var all = File.ReadAllLines(log);
        var between = Enumerable.Range(1, all.Length)
            .First(n => TaskState.Fold(repo.Events("r").Take(n).ToList()) is { Outcome: TaskOutcome.Running, CurrentStep: not null, Phase: not StepPhase.InProgress });
        File.WriteAllLines(log, all[..between]);
        var before = repo.Events("r").Count;

        await driver.GiveUpAsync("r");

        var added = repo.Events("r").Skip(before).ToList();
        Assert.DoesNotContain(added, e => e is StepFinished);
        Assert.IsType<Escalated>(added[0]);
        Assert.IsType<GivenUp>(added[1]);
    }

    [Fact]
    public async Task The_escalation_names_the_step_that_was_running()
    {
        var (repo, driver, _) = await Stalled(3);
        using var _ = repo;
        var running = TaskState.Fold(repo.Events("r")).CurrentStep;

        await driver.GiveUpAsync("r");

        Assert.NotNull(running);
        Assert.Equal(running, repo.Events("r").OfType<Escalated>().Single().StepId);
    }

    [Fact]
    public async Task A_task_stopped_before_any_step_began_is_escalated_at_the_first_step()
    {
        var (repo, driver, _) = await Stalled(1);
        using var _ = repo;
        Assert.Null(TaskState.Fold(repo.Events("r")).CurrentStep);
        var before = repo.Events("r").Count;

        var result = await driver.GiveUpAsync("r");

        Assert.DoesNotContain(repo.Events("r").Skip(before), e => e is StepFinished);
        Assert.Equal(Direct.Steps[0].Id, repo.Events("r").OfType<Escalated>().Single().StepId);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Fact]
    public async Task A_stopped_task_cannot_be_stopped_again()
    {
        var (repo, driver, _) = await Stalled(3);
        using var _ = repo;
        await driver.GiveUpAsync("r");
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.GiveUpAsync("r"));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(before, repo.Events("r").Count);
    }

    [Fact]
    public async Task A_task_at_a_gate_is_declined_by_escalating_at_the_gate_and_finishing_given_up()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r" });
        Assert.Equal(TaskOutcome.AwaitingGate, task.Outcome);
        var before = repo.Events("r").Count;

        var declined = await driver.GiveUpAsync("r", "no");

        Assert.Equal(TaskOutcome.Escalated, declined.Outcome);
        var added = repo.Events("r").Skip(before).ToList();
        var escalated = Assert.IsType<Escalated>(added[0]);
        Assert.Equal("approve", escalated.StepId);
        Assert.StartsWith("Declined at the gate, by ", escalated.Reason);
        var given = Assert.IsType<GivenUp>(added[1]);
        Assert.Equal("no", given.Reason);
        Assert.Contains(added, e => e is TaskFinished { Outcome: TaskOutcome.Escalated });
        var state = TaskState.Fold(repo.Events("r"));
        Assert.True(state.Finished);
        Assert.True(state.GivenUp);
    }

    [Fact]
    public async Task A_finished_task_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "r" });
        await driver.DecideAsync("r", approve: true);
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.GiveUpAsync("r"));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(before, repo.Events("r").Count);
    }

    [Fact]
    public async Task A_task_that_escalated_is_still_given_up_with_its_own_outcome_and_no_stop_record()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "r" });

        await driver.GiveUpAsync("r", "enough");

        var escalations = repo.Events("r").OfType<Escalated>().ToList();
        Assert.Single(escalations);
        Assert.DoesNotContain("Stopped while it ran", escalations[0].Reason);
        Assert.Single(repo.Events("r").OfType<GivenUp>());
    }

    [Fact]
    public async Task A_task_held_by_this_very_process_is_refused_as_busy_and_the_process_is_not_ended()
    {
        var (repo, driver, task) = await Stalled(3);
        using var _ = repo;
        using var held = TaskLock.Take(task.TaskDirectory, "r");

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.GiveUpAsync("r"));

        Assert.Equal(SetupError.TaskBusy, refused.Error);
    }
}
