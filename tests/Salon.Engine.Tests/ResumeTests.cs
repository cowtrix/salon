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
    public async Task Resuming_after_the_commit_does_not_commit_twice()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        first.Probe = (p, s, _) => p == DriverPoint.AfterCommit && s == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "task" }));
        var orphan = repo.Rev(repo.Branch("task"));

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync("task");

        Assert.Equal(["salon: [TST-TK-1 summary] task task", "salon: [TST-TK-1 implement·1] task task"], repo.SubjectsAhead(repo.Branch("task"), "main"));
        Assert.NotEqual(repo.Rev("main"), orphan);
    }

    [Fact]
    public async Task Resuming_a_task_at_its_gate_changes_nothing()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Templates.Load("direct"), new TaskOptions());
        var before = repo.Events(task.TaskId).Count;

        var provider = new FakeProvider(Script(Passing));
        var resumed = await repo.DriverWithChecks(provider).ResumeAsync(task.TaskId);

        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        Assert.Equal(before, repo.Events(task.TaskId).Count);
        Assert.Empty(provider.Requests);
    }

    [Fact]
    public async Task An_unknown_task_is_refused()
    {
        using var repo = new SimulatedTestRepo();

        var e = await Assert.ThrowsAsync<SalonSetupException>(() => repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync("nope"));

        Assert.Equal(SetupError.TaskNotFound, e.Error);
    }
}
