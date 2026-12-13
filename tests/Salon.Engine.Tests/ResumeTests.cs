using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class ResumeTests
{
    [Theory]
    [InlineData("direct", nameof(DriverPoint.AfterStepStarted), "implement", 1)]
    [InlineData("direct", nameof(DriverPoint.AfterProvider), "implement", 1)]
    [InlineData("direct", nameof(DriverPoint.AfterCommit), "implement", 1)]
    [InlineData("direct", nameof(DriverPoint.AfterStepStarted), "check", 1)]
    [InlineData("direct", nameof(DriverPoint.AfterProvider), "review", 1)]
    [InlineData("reviewed", nameof(DriverPoint.AfterStepStarted), "implement", 2)]
    [InlineData("reviewed", nameof(DriverPoint.AfterProvider), "implement", 2)]
    [InlineData("reviewed", nameof(DriverPoint.AfterCommit), "implement", 2)]
    public async Task A_task_stopped_dead_resumes_to_the_same_result(string template, string point, string step, int attempt)
    {
        var workflow = Templates.Load(template);
        var stopAt = Enum.Parse<DriverPoint>(point);
        FakeScript NewScript() => template == "direct" ? Script(Passing) : Script(Failing, Passing);

        using var reference = new SimulatedTestRepo();
        var expected = await reference.DriverWithChecks(new FakeProvider(NewScript())).StartAsync(workflow, new TaskOptions { TaskId = "task" });

        using var repo = new SimulatedTestRepo();
        var first = repo.DriverWithChecks(new FakeProvider(NewScript()));
        first.Probe = (p, s, a) => p == stopAt && s == step && a == attempt;
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(workflow, new TaskOptions { TaskId = "task" }));
        Assert.Equal(stopAt == DriverPoint.AfterStepStarted ? 0 : 1, repo.WorkingCopyCount());

        var provider = new FakeProvider(NewScript());
        var resumed = await repo.DriverWithChecks(provider).ResumeAsync("task");

        var expectedState = TaskState.Fold(reference.Events("task"));
        var actualState = TaskState.Fold(repo.Events("task"));
        Assert.Equal(expected.Outcome, resumed.Outcome);
        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        // The last commit on each branch is the summary, which carries its own task's timestamps.
        Assert.Equal(reference.TreeBefore(expected.TaskBranch), repo.TreeBefore(resumed.TaskBranch));
        Assert.Equal(expectedState.FinishedAttempts, actualState.FinishedAttempts);
        Assert.Equal(expectedState.LoopCounts, actualState.LoopCounts);
        Assert.Equal(attempt, provider.Requests.First(r => r.StepId == step || step == "check").Attempt);
        Assert.Equal(0, repo.WorkingCopyCount());
        Assert.Equal("pass", repo.Show(resumed.TaskBranch, "src/ok.txt"));
    }

    [Fact]
    public async Task Only_a_driver_that_did_not_finish_is_recorded_and_before_the_task_goes_on()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        first.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "task" }));
        var stopped = repo.Events("task").Count;

        var resumed = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync("task");
        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        Assert.IsType<DriverDied>(repo.Events("task")[stopped]);

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync("task");
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).DecideAsync("task", approve: true);
        Assert.Single(repo.Events("task").OfType<DriverDied>());
    }

    [Fact]
    public async Task A_refused_move_records_no_dead_driver()
    {
        using var repo = new SimulatedTestRepo();
        var started = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "task" });
        repo.RenameBranch(started.TaskBranch, "kept");
        repo.CreateBranch(started.TaskBranch);

        await Assert.ThrowsAsync<GitException>(() => repo.DriverWithChecks(new FakeProvider(Script(Passing))).DecideAsync("task", approve: true));
        repo.RenameBranch(started.TaskBranch, "moved");
        repo.RenameBranch("kept", started.TaskBranch);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).DecideAsync("task", approve: true);

        Assert.Empty(repo.Events("task").OfType<DriverDied>());
    }

    [Fact]
    public async Task An_unknown_task_is_refused()
    {
        using var repo = new SimulatedTestRepo();

        var e = await Assert.ThrowsAsync<SalonSetupException>(() => repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync("nope"));

        Assert.Equal(SetupError.TaskNotFound, e.Error);
    }
}
