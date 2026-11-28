using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

[Trait("Tier", "process")]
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

        using var reference = new TestRepo();
        var expected = await reference.Driver(new FakeProvider(NewScript())).StartAsync(workflow, new TaskOptions { TaskId = "task" });

        using var repo = new TestRepo();
        var first = repo.Driver(new FakeProvider(NewScript()));
        first.Probe = (p, s, a) => p == stopAt && s == step && a == attempt;
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(workflow, new TaskOptions { TaskId = "task" }));
        Assert.Equal(stopAt == DriverPoint.AfterStepStarted ? 1 : 2, repo.WorktreeCount());

        var provider = new FakeProvider(NewScript());
        var resumed = await repo.Driver(provider).ResumeAsync("task");

        var expectedState = TaskState.Fold(reference.Events("task"));
        var actualState = TaskState.Fold(repo.Events("task"));
        Assert.Equal(expected.Outcome, resumed.Outcome);
        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        // The last commit on each branch is the summary, which carries its own task's timestamps.
        Assert.Equal(reference.Tree($"{expected.TaskBranch}~1"), repo.Tree($"{resumed.TaskBranch}~1"));
        Assert.Equal(expectedState.FinishedAttempts, actualState.FinishedAttempts);
        Assert.Equal(expectedState.LoopCounts, actualState.LoopCounts);
        Assert.Equal(attempt, provider.Requests.First(r => r.StepId == step || step == "check").Attempt);
        Assert.Equal(1, repo.WorktreeCount());
        Assert.Equal("pass", repo.Show(resumed.TaskBranch, "src/ok.txt"));
    }

    [Fact]
    public async Task Resuming_after_the_commit_does_not_commit_twice()
    {
        using var repo = new TestRepo();
        var first = repo.Driver(new FakeProvider(Script(Passing)));
        first.Probe = (p, s, _) => p == DriverPoint.AfterCommit && s == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "task" }));
        var orphan = repo.Git("rev-parse", repo.Branch("task"));

        await repo.Driver(new FakeProvider(Script(Passing))).ResumeAsync("task");

        Assert.Equal(["salon: summary of task task", "salon: implement (attempt 1)"], repo.Git("log", "--format=%s", $"main..{repo.Branch("task")}").Split('\n'));
        Assert.NotEqual(repo.Git("rev-parse", "main"), orphan);
    }

    [Fact]
    public async Task Resuming_a_task_at_its_gate_changes_nothing()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Templates.Load("direct"), new TaskOptions());
        var before = repo.Events(task.TaskId).Count;

        var provider = new FakeProvider(Script(Passing));
        var resumed = await repo.Driver(provider).ResumeAsync(task.TaskId);

        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        Assert.Equal(before, repo.Events(task.TaskId).Count);
        Assert.Empty(provider.Requests);
    }

    [Fact]
    public async Task An_unknown_task_is_refused()
    {
        using var repo = new TestRepo();

        var e = await Assert.ThrowsAsync<SalonSetupException>(() => repo.Driver(new FakeProvider(Script(Passing))).ResumeAsync("nope"));

        Assert.Equal(SetupError.TaskNotFound, e.Error);
    }
}
