using Salon.Core;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class DescribeChangeRunTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static FakeAttempt Saying(FakeAttempt attempt, params string[] texts) =>
        attempt with { ToolCalls = [.. texts.Select(text => new FakeToolCall { Tool = DescribeChange.Tool, Select = [text] })] };

    /// <summary>Whether the task branch's last commit is that attempt's, with that body and no other.</summary>
    private static bool Committed(SimulatedTestRepo repo, int attempt, string? body, string at = "")
    {
        var salon = repo.Source.Open(repo.Root, new Signature(SalonAuthor.Name, SalonAuthor.Email));
        var commit = salon.ResolveBranch(repo.Branch("task"));
        while (salon.Describe(commit).Subject.Contains(" summary]", StringComparison.Ordinal))
        {
            commit = salon.Describe(commit).Parents[0];
        }

        return salon.Carries(commit, new CommitMessage(CommitKind.Implement, $"task task{at}") { Task = Addresses.Parse("TST-TK-1"), Attempt = attempt, Body = body });
    }

    private static Task<TaskResult> Start(SimulatedTestRepo repo, Workflow workflow, FakeProvider provider) =>
        repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions { TaskId = "task" });

    [Fact]
    public async Task The_latest_text_of_the_attempt_is_the_body_of_its_commit()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Saying(Passing, "First.", "\r\nAdds a file.\r\nIt passes.\r\n")));

        await Start(repo, Direct, provider);

        Assert.True(Committed(repo, 1, "Adds a file.\nIt passes."));
        Assert.Contains(DescribeChange.Tool, provider.Requests[0].Tools!.Names);
        Assert.Contains("## Saying what you changed", provider.Requests[0].Prompt);
        Assert.Equal(2, repo.Events("task").OfType<ChangeDescribed>().Count());
        Assert.All(repo.Events("task").OfType<ChangeDescribed>(), said => Assert.Equal(("implement", 1), (said.StepId, said.Attempt)));
    }

    [Fact]
    public async Task A_refused_text_is_not_kept_and_the_step_works()
    {
        using var repo = new SimulatedTestRepo();
        var tooLong = string.Join(' ', Enumerable.Repeat("word", 101));

        var result = await Start(repo, Direct, new FakeProvider(Script(Saying(Passing, "Good.", "", tooLong, "One.\nSalon-Task: X"))));

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var refused = repo.Events("task").OfType<ToolCallRefused>().ToList();
        Assert.Equal(3, refused.Count);
        Assert.All(refused, r => Assert.Equal(DescribeChange.Tool, r.Tool));
        Assert.True(Committed(repo, 1, "Good."));
    }

    [Fact]
    public async Task A_step_that_is_not_an_authors_is_not_offered_the_tool_and_a_call_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Passing);
        script.Steps["review"] = [Saying(new FakeAttempt(), "Looks right.")];
        var provider = new FakeProvider(script);

        await Start(repo, Reviewed, provider);

        var review = Assert.Single(provider.Requests, r => r.StepId == "review");
        Assert.DoesNotContain(DescribeChange.Tool, review.Tools!.Names);
        Assert.DoesNotContain(DescribeChange.Tool, review.Prompt);
        Assert.Empty(repo.Events("task").OfType<ChangeDescribed>());
        Assert.Equal("review", Assert.Single(repo.Events("task").OfType<ToolCallRefused>()).StepId);
    }

    [Fact]
    public async Task A_retried_attempt_does_not_take_the_earlier_attempts_text()
    {
        using var repo = new SimulatedTestRepo();

        await Start(repo, Reviewed, new FakeProvider(Script(Saying(Failing, "The first try."), Passing)));

        Assert.True(Committed(repo, 2, null));
    }

    [Theory]
    [InlineData(nameof(DriverPoint.AfterProvider))]
    [InlineData(nameof(DriverPoint.AfterCommit))]
    public async Task A_resumed_task_keeps_the_text(string point)
    {
        using var repo = new SimulatedTestRepo();
        var stopAt = Enum.Parse<DriverPoint>(point);
        var first = repo.DriverWithChecks(new FakeProvider(Script(Saying(Passing, "Said before the stop."))));
        first.Probe = (p, s, _) => p == stopAt && s == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync("task");

        Assert.True(Committed(repo, 1, "Said before the stop."));
    }

    [Fact]
    public async Task A_resumed_task_numbers_its_next_event_above_a_skipped_passable_line()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        first.Probe = (p, s, _) => p == DriverPoint.AfterProvider && s == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Direct, new TaskOptions { TaskId = "task" }));
        var log = Path.Combine(repo.TasksDirectory, "task", "events.jsonl");
        var before = File.ReadAllLines(log).Length;
        var last = repo.Events("task").Max(e => e.Seq);
        File.AppendAllText(log, $"{{\"type\":\"fromTheFuture\",\"seq\":{last + 1},\"passable\":true}}\n");

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync("task");

        var seqs = File.ReadAllLines(log).Select(line => System.Text.Json.JsonDocument.Parse(line).RootElement.GetProperty("seq").GetInt64()).ToList();
        Assert.True(seqs.Count > before + 1);
        Assert.Equal(last + 2, seqs[before + 1]);
        Assert.Equal(seqs.Count, seqs.Distinct().Count());
    }
}
