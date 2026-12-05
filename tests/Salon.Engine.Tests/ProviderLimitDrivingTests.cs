using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

[Trait("Tier", "process")]
public sealed class ProviderLimitDrivingTests
{
    [Fact]
    public async Task A_task_stopped_at_the_providers_limit_is_not_escalated_uses_no_loop_count_and_resume_runs_the_step_again()
    {
        using var repo = new TestRepo(DefaultConfig);
        var resets = new DateTimeOffset(2026, 3, 10, 5, 50, 0, TimeSpan.Zero);
        var provider = new FakeProvider(Script(Passing with { Limit = new FakeLimit { ResetsAt = resets } }));
        var driver = new Driver(repo.Root, provider);

        var stopped = await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "r" });

        var events = repo.Events(stopped.TaskId);
        Assert.Equal(TaskOutcome.ProviderLimit, stopped.Outcome);
        Assert.Equal(resets, Assert.Single(events.OfType<ProviderLimitReached>()).Until);
        Assert.Empty(events.OfType<StepFinished>());
        Assert.Empty(events.OfType<Escalated>());
        Assert.Empty(events.OfType<LoopIteration>());
        Assert.Empty(events.OfType<TaskFinished>());

        var again = await driver.ResumeAsync(stopped.TaskId);

        events = repo.Events(stopped.TaskId);
        Assert.Equal(TaskOutcome.ProviderLimit, again.Outcome);
        Assert.Single(events.OfType<ProviderLimitResumed>());
        Assert.Equal([("implement", 1), ("implement", 1)], events.OfType<StepStarted>().Select(s => (s.StepId, s.Attempt)));
        Assert.Equal(2, provider.Requests.Count);
        Assert.Empty(events.OfType<LoopIteration>());
        Assert.Empty(events.OfType<Escalated>());
    }
}
