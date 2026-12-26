using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class StoppedAttemptSummaryTests
{
    private const string Heading = "## Stopped attempts";

    private static IReadOnlyList<TaskEvent> Log(params TaskEvent[] events)
    {
        var at = new DateTimeOffset(2026, 11, 24, 9, 0, 0, TimeSpan.Zero);
        TaskEvent[] all = [new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = "salon/r", Budget = 1000 }, .. events];
        return [.. all.Select((e, i) => e with { Seq = i + 1, At = at.AddSeconds(i) })];
    }

    private static string Summary(params TaskEvent[] events) => SummaryWriter.Write(Log(events), Templates.Load("reviewed"), new SalonConfig());

    private static string Section(string summary)
    {
        var start = summary.IndexOf(Heading, StringComparison.Ordinal);
        Assert.True(start >= 0, "no section");
        var rest = summary[(start + Heading.Length)..];
        var end = rest.IndexOf("\n## ", StringComparison.Ordinal);
        return (end < 0 ? rest : rest[..end]).Trim().ReplaceLineEndings("\n");
    }

    private static StepStarted Started(int attempt = 1) => new() { StepId = "implement", Attempt = attempt, BaseCommit = "abc" };

    private static StepFinished Finished(int attempt = 1, bool succeeded = true) =>
        new() { StepId = "implement", Attempt = attempt, Succeeded = succeeded, Result = "r" };

    [Fact]
    public void Each_stop_of_an_attempt_that_was_resumed_is_listed_as_begun_anew()
    {
        var summary = Summary(
            Started(),
            new TaskPaused { Held = [], Aborted = true },
            new TaskResumed { By = "sean" },
            Started(),
            new DriverDied(),
            Started(),
            Finished());

        Assert.Equal("- implement attempt 1: began anew\n- implement attempt 1: began anew", Section(summary));
    }

    [Fact]
    public void A_stop_at_the_providers_limit_says_what_became_of_the_attempt()
    {
        var summary = Summary(
            Started(),
            Finished(succeeded: false),
            Started(2),
            new ProviderLimitReached { StepId = "implement", Attempt = 2 },
            new ProviderLimitResumed { By = "sean" },
            Started(2),
            new ProviderLimitReached { StepId = "implement", Attempt = 2 },
            new GivenUp { By = "sean" },
            new TaskFinished { Outcome = TaskOutcome.ProviderLimit });

        Assert.Equal("- implement attempt 2: began anew\n- implement attempt 2: no later attempt came", Section(summary));
    }

    [Fact]
    public void A_task_with_no_stop_has_no_such_section_though_an_attempt_failed()
    {
        var summary = Summary(Started(), Finished(succeeded: false), Started(2), Finished(2));

        Assert.DoesNotContain(Heading, summary);
    }

    [Fact]
    public async Task A_task_declined_after_its_step_was_stopped_says_no_later_attempt_came()
    {
        using var repo = new SimulatedTestRepo();
        var stopped = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        stopped.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => stopped.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "r" }));

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).GiveUpAsync("r");

        var written = File.ReadAllText(Path.Combine(repo.TasksDirectory, "r", "summary.md"));
        Assert.Equal("- implement attempt 1: no later attempt came", Section(written));
    }
}
