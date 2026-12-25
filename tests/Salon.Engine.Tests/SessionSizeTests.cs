using Salon.Core;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

/// <summary>What a provider says of a step's session and its cache writes reaches the task's log and state.</summary>
public class SessionSizeTests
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

    [Fact]
    public async Task A_step_s_session_size_and_cache_writes_are_logged_and_its_last_size_is_held()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(new FakeScript
        {
            Steps =
            {
                ["implement"] =
                [
                    new FakeAttempt
                    {
                        Files = { ["docs/notes/a.txt"] = "a" }, InputTokens = 1000, SessionTokens = 50_000, KeptFor = TimeSpan.FromHours(1),
                        FirstCallFresh = 200, FiveMinuteWriteTokens = 0, HourWriteTokens = 300,
                    },
                    new FakeAttempt { Files = { ["docs/notes/a.txt"] = "b" }, SessionTokens = 70_000 },
                    // A provider that cannot say the size.
                    new FakeAttempt { Files = { ["docs/notes/a.txt"] = "c" }, InputTokens = 10 },
                ],
                ["review"] = [new FakeAttempt { InputTokens = 5 }],
            },
        });
        var driver = repo.Driver(provider);
        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t" });
        await driver.SendBackAsync("t", "again");
        await driver.SendBackAsync("t", "once more");

        var events = repo.Events("t");
        var usage = events.OfType<UsageReported>().Where(u => u.StepId == "implement").ToList();

        Assert.Equal(3, usage.Count);
        Assert.Equal(
            (1000L, (long?)50_000, (TimeSpan?)TimeSpan.FromHours(1), (long?)200, (long?)0, (long?)300),
            (usage[0].InputTokens, usage[0].SessionTokens, usage[0].KeptFor, usage[0].FirstCallFresh, usage[0].FiveMinuteWriteTokens, usage[0].HourWriteTokens));
        Assert.Equal((null, null, null), (usage[2].SessionTokens, usage[2].FiveMinuteWriteTokens, usage[2].HourWriteTokens));
        var sizes = TaskState.Fold(events).SessionSizes;
        Assert.Equal(new SessionSize(70_000, usage[1].At), sizes["implement"]);
        Assert.False(sizes.ContainsKey("review"));
    }
}
