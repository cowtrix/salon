using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class StoppedAtItsTimeTests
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

    private static FakeAttempt Stopped(string path) => new() { Files = { [path] = "half" }, TimedOut = true, Result = "claude was stopped after 30 minutes without finishing." };

    private static FakeAttempt Finishes(string path) => new() { Files = { [path] = "whole" } };

    private static List<StepFinished> Finished(SimulatedTestRepo repo) => [.. repo.Events("t").OfType<StepFinished>()];

    [Fact]
    public async Task An_author_stopped_at_its_time_keeps_what_it_wrote_and_is_run_once_more_from_there()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [Stopped("docs/notes/a.txt"), Finishes("docs/notes/b.txt")] } });

        var result = await repo.Driver(provider).StartAsync(Writing, new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var implemented = Finished(repo).Where(f => f.StepId == "implement").ToList();
        var (first, second) = (implemented[0], implemented[1]);
        Assert.Equal((false, true), (first.Succeeded, first.TimedOut));
        Assert.Equal(["docs/notes/a.txt"], first.Files);
        Assert.NotNull(first.Commit);
        Assert.True(second.Succeeded);
        Assert.False(second.TimedOut);
        Assert.Equal("half", repo.Show(repo.Branch("t"), "docs/notes/a.txt"));
        Assert.Equal("whole", repo.Show(repo.Branch("t"), "docs/notes/b.txt"));

        var again = provider.Requests.Single(r => r.StepId == "implement" && r.Attempt == 2).Prompt;
        Assert.Contains("## Your last attempt\n\nYour last attempt was stopped at its time. What it wrote is in your working copy: go on from it.\n", again, StringComparison.Ordinal);
        Assert.DoesNotContain("## Your last attempt", provider.Requests.Single(r => r.StepId == "implement" && r.Attempt == 1).Prompt, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_author_stopped_twice_in_a_row_escalates_its_work_still_kept()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [Stopped("docs/notes/a.txt"), Stopped("docs/notes/b.txt"), Finishes("docs/notes/c.txt")] } });

        var result = await repo.Driver(provider).StartAsync(Writing, new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal(2, provider.Requests.Count(r => r.StepId == "implement"));
        Assert.Equal("Stopped at its time 2 times in a row", repo.Events("t").OfType<Escalated>().Single().Reason);
        Assert.Equal("half", repo.Show(repo.Branch("t"), "docs/notes/b.txt"));

        var retried = await repo.Driver(provider).RetryAsync("t");

        Assert.Equal(TaskOutcome.AwaitingGate, retried.Outcome);
        Assert.Contains("Your last attempt was stopped at its time.", provider.Requests.Last(r => r.StepId == "implement").Prompt, StringComparison.Ordinal);
        Assert.Equal("whole", repo.Show(repo.Branch("t"), "docs/notes/c.txt"));
    }

    [Fact]
    public async Task What_a_stopped_author_wrote_outside_its_scope_is_not_kept()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [Stopped("src/a.txt"), Finishes("docs/notes/b.txt")] } });

        var result = await repo.Driver(provider).StartAsync(Writing, new TaskOptions { TaskId = "t" });

        var first = Finished(repo)[0];
        Assert.Equal((false, false, true, null), (first.Succeeded, first.TimedOut, first.StoppedAtTime, first.Commit));
        Assert.Equal(["src/a.txt"], Assert.Single(repo.Events("t").OfType<FilesPutBack>()).Paths);
        Assert.StartsWith("Everything it wrote was outside where it may write, and salon put it back: src/a.txt. ", first.Result, StringComparison.Ordinal);
        Assert.False(repo.BranchHas(repo.Branch("t"), "src/a.txt"));
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Single(provider.Requests, r => r.StepId == "implement");
    }

    [Fact]
    public async Task A_stopped_author_keeps_what_it_wrote_inside_its_scope_and_the_rest_is_put_back()
    {
        using var repo = new SimulatedTestRepo();
        var slip = new FakeAttempt { Files = { ["docs/notes/a.txt"] = "half", ["src/a.txt"] = "half" }, TimedOut = true };
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [slip, Finishes("docs/notes/b.txt")] } });

        var result = await repo.Driver(provider).StartAsync(Writing, new TaskOptions { TaskId = "t" });

        var first = Finished(repo)[0];
        Assert.True(first.TimedOut);
        Assert.Equal(["docs/notes/a.txt"], first.Files);
        Assert.Equal("half", repo.Show(repo.Branch("t"), "docs/notes/a.txt"));
        Assert.False(repo.BranchHas(repo.Branch("t"), "src/a.txt"));
        Assert.Equal(["src/a.txt"], Assert.Single(repo.Events("t").OfType<FilesPutBack>()).Paths);
        Assert.Contains("step implement, attempt 1: src/a.txt", provider.Requests.Single(r => r.StepId == "implement" && r.Attempt == 2).Prompt, StringComparison.Ordinal);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task A_reviewer_stopped_at_its_time_keeps_nothing_and_is_not_run_again_by_itself()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(new FakeScript
        {
            Steps = { ["implement"] = [Finishes("docs/notes/a.txt")], ["review"] = [new FakeAttempt { TimedOut = true }, new FakeAttempt()] },
        });

        var result = await repo.Driver(provider).StartAsync(Writing, new TaskOptions { TaskId = "t" });

        var review = Finished(repo).Single(f => f.StepId == "review");
        Assert.Equal((false, false, null), (review.Succeeded, review.TimedOut, review.Commit));
        Assert.True(review.StoppedAtTime);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Single(provider.Requests, r => r.StepId == "review");
    }

    [Fact]
    public async Task An_author_stopped_before_it_wrote_anything_fails_as_any_attempt_does()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [new FakeAttempt { TimedOut = true }, Finishes("docs/notes/b.txt")] } });

        var result = await repo.Driver(provider).StartAsync(Writing, new TaskOptions { TaskId = "t" });

        var first = Finished(repo)[0];
        Assert.Equal((false, false, null), (first.Succeeded, first.TimedOut, first.Commit));
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Single(provider.Requests, r => r.StepId == "implement");
    }
}
