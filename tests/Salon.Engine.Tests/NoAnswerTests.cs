using System.Runtime.CompilerServices;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class NoAnswerTests
{
    private static readonly Workflow Writing = new()
    {
        Id = "writing",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", Model = "strong", WriteScope = ["docs/notes/**"] },
            new Step { Id = "review", Kind = StepKind.Verify, Role = "Review it.", Model = "verifier", Verifies = ["implement"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
    };

    private static readonly FakeAttempt Writes = new() { Files = { ["docs/notes/a.txt"] = "a" } };

    private static FakeScript Script(FakeAttempt implement, FakeAttempt? review = null) =>
        new() { Steps = { ["implement"] = [implement], ["review"] = [review ?? new FakeAttempt()] } };

    private static StepFinished Finished(SimulatedTestRepo repo, string step) =>
        repo.Events("t").OfType<StepFinished>().Single(f => f.StepId == step);

    private static Task<TaskResult> Start(SimulatedTestRepo repo, IAgentProvider provider) =>
        repo.Driver(provider).StartAsync(Writing, new TaskOptions { TaskId = "t" });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_failed_review_records_whether_its_agent_answered_and_fails_either_way(bool noAnswer)
    {
        using var repo = new SimulatedTestRepo();

        var result = await Start(repo, new FakeProvider(Script(Writes, new FakeAttempt { Succeeded = false, NoAnswer = noAnswer })));

        var review = Finished(repo, "review");
        Assert.Equal((false, noAnswer), (review.Succeeded, review.NoAnswer));
        Assert.False(Finished(repo, "implement").NoAnswer);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_provider_that_throws_or_ends_without_finishing_gave_no_answer(bool throws)
    {
        using var repo = new SimulatedTestRepo();

        var result = await Start(repo, new Unfinished(throws));

        var implement = Finished(repo, "implement");
        Assert.Equal((false, true), (implement.Succeeded, implement.NoAnswer));
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Fact]
    public async Task A_step_whose_agent_said_it_cannot_be_done_and_then_gave_no_answer_records_both()
    {
        using var repo = new SimulatedTestRepo();
        var attempt = new FakeAttempt { NoAnswer = true, ToolCalls = [new FakeToolCall { Tool = "cannot_do", Select = ["no way"] }] };

        await Start(repo, new FakeProvider(Script(attempt)));

        var implement = Finished(repo, "implement");
        Assert.Equal((false, true, true), (implement.Succeeded, implement.Blocked, implement.NoAnswer));
    }

    [Fact]
    public async Task A_scope_violation_records_that_the_agent_gave_no_answer()
    {
        using var repo = new SimulatedTestRepo();
        var attempt = new FakeAttempt { NoAnswer = true, Files = { ["docs/salon/salon.json"] = "{}" } };

        await Start(repo, new FakeProvider(Script(attempt)));

        Assert.Single(repo.Events("t").OfType<ScopeViolation>());
        Assert.True(Finished(repo, "implement").NoAnswer);
    }

    [Fact]
    public async Task A_step_stopped_by_the_person_while_it_ran_gave_no_answer()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Writes)));
        driver.Probe = (point, step, _) => point == DriverPoint.AfterProvider && step == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => driver.StartAsync(Writing, new TaskOptions { TaskId = "t" }));

        await repo.Driver(new FakeProvider(new FakeScript())).GiveUpAsync("t");

        Assert.True(Finished(repo, "implement").NoAnswer);
    }

    private sealed class Unfinished(bool throws) : IAgentProvider
    {
        public string Name => "unfinished";

        public ProviderCapabilities Capabilities => ProviderCapabilities.None;

        public async IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Yield();
            yield return new AgentText("working");
            if (throws)
            {
                throw new InvalidOperationException("boom");
            }
        }
    }
}
