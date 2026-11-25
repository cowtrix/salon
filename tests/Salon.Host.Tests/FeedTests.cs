using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

/// <summary>A feed of one repository, asked without naming it.</summary>
internal static class OneRepository
{
    public static string Key(this TestRepo repo) => RepositoryList.KeyFor(Path.GetFileName(repo.Root), []);

    public static string Only(this IRunFeed feed) => feed.Repositories.Single().Key;

    public static RunView? Find(this FolderRunFeed feed, string runId) => feed.Find(feed.Only(), runId);

    public static Task<string?> ChangeAsync(this FolderRunFeed feed, string runId) => feed.ChangeAsync(feed.Only(), runId);

    public static Task<string?> RecordAsync(this FolderRunFeed feed, string runId, string fileName) => feed.RecordAsync(feed.Only(), runId, fileName);
}

public class FolderRunFeedTests
{
    private static Workflow Direct => Templates.Load("direct");

    private static Workflow Reviewed => Templates.Load("reviewed");

    private static FolderRunFeed Feed(TestRepo repo) => new(FixedRepositories.Of(repo.Root), NullLogger<FolderRunFeed>.Instance);

    private static string LogPath(TestRepo repo, string runId) => Path.Combine(repo.RunsDirectory, runId, "events.jsonl");

    private static string Json(RunView view) => JsonSerializer.Serialize(view);

    private static RunView Rebuilt(TestRepo repo, string runId, Workflow workflow) => RunView.Build(runId, workflow, repo.Events(runId)) with { Repository = repo.Key() };

    [Fact]
    public async Task It_lists_the_runs_of_the_repository_newest_first()
    {
        using var repo = new TestRepo();
        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "z-oldest" });
        await repo.Driver(new FakeProvider(Script(Failing))).StartAsync(Direct, new RunOptions { RunId = "m-middle" });
        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Reviewed, new RunOptions { RunId = "a-newest", Task = "the task" });
        repo.Write("docs/salon/runs/20261124-by-hand/summary.md", "not a run");
        var feed = Feed(repo);

        Assert.Empty(feed.Runs);
        Assert.True(feed.Refresh());

        Assert.Equal([new RepositoryView(repo.Key(), Path.GetFullPath(repo.Root))], feed.Repositories);
        Assert.Equal(["a-newest", "m-middle", "z-oldest"], feed.Runs.Select(r => r.RunId));
        Assert.Equal([RunOutcome.AwaitingGate, RunOutcome.Escalated, RunOutcome.AwaitingGate], feed.Runs.Select(r => r.Outcome));
        Assert.Equal("the task", feed.Find("a-newest")!.Task);
        Assert.Equal(Json(Rebuilt(repo, "a-newest", Reviewed)), Json(feed.Find("a-newest")!));
        Assert.Null(feed.Find("20261124-by-hand"));
        Assert.Null(feed.Find("nothing"));
    }

    [Fact]
    public async Task A_poll_that_finds_something_new_says_so_once_and_one_that_finds_nothing_does_not()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var run = await driver.StartAsync(Direct, new RunOptions());
        var feed = Feed(repo);
        var raised = 0;
        feed.Changed += () => raised++;

        Assert.True(feed.Refresh());
        Assert.False(feed.Refresh());
        Assert.False(feed.Refresh());
        Assert.Equal(1, raised);
        var before = feed.Runs;
        Assert.Equal(RunOutcome.AwaitingGate, feed.Find(run.RunId)!.Outcome);

        await driver.DecideAsync(run.RunId, approve: true, reason: "fine");

        Assert.Equal(RunOutcome.AwaitingGate, feed.Find(run.RunId)!.Outcome);
        Assert.True(feed.Refresh());
        Assert.Equal(2, raised);
        Assert.Equal(RunOutcome.Approved, feed.Find(run.RunId)!.Outcome);
        Assert.True(feed.Find(run.RunId)!.Finished);
        Assert.Equal("fine", feed.Find(run.RunId)!.FindStep("approve")!.Attempts[0].Decision!.Reason);
        Assert.Equal(RunOutcome.AwaitingGate, before[0].Outcome);
        Assert.False(feed.Refresh());
        Assert.Equal(2, raised);
    }

    [Fact]
    public async Task A_run_started_or_removed_later_appears_and_disappears()
    {
        using var repo = new TestRepo();
        var feed = Feed(repo);
        feed.Refresh();
        Assert.False(feed.Refresh());

        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "later" });
        Assert.True(feed.Refresh());
        Assert.Equal(["later"], feed.Runs.Select(r => r.RunId));

        Directory.Delete(Path.Combine(repo.RunsDirectory, "later"), recursive: true);
        Assert.True(feed.Refresh());
        Assert.Empty(feed.Runs);
        Assert.Null(feed.Find("later"));
    }

    [Fact]
    public async Task A_log_with_an_unreadable_line_is_shown_up_to_that_line_with_the_problem_stated_and_other_runs_are_intact()
    {
        using var repo = new TestRepo();
        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "good" });
        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "damaged" });
        var readable = repo.Events("damaged").Count;
        File.AppendAllText(LogPath(repo, "damaged"), "{ this is not an event\n{\"type\":\"runFinished\",\"outcome\":\"Approved\",\"seq\":99}\n");
        var feed = Feed(repo);

        feed.Refresh();

        var damaged = feed.Find("damaged")!;
        Assert.NotNull(damaged.Problem);
        Assert.Equal(readable, damaged.EventCount);
        Assert.Equal(RunOutcome.AwaitingGate, damaged.Outcome);
        Assert.Null(feed.Find("good")!.Problem);
        Assert.Equal(Json(Rebuilt(repo, "good", Direct)), Json(feed.Find("good")!));
        Assert.False(feed.Refresh());
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"seq\":99,\"type\":\"runFinished\",\"outcome\":\"Approved\"}")]
    [InlineData("{\"type\":\"stepStarted\",\"stepId\":null,\"attempt\":1,\"baseCommit\":\"x\"}")]
    [InlineData("{\"type\":\"loopIteration\",\"from\":null,\"backTo\":null,\"count\":1}")]
    public async Task A_line_of_json_that_is_not_an_event_troubles_only_its_own_run(string line)
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Direct, new RunOptions { RunId = "good" });
        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "bad" });
        File.AppendAllText(LogPath(repo, "bad"), line + "\n");
        var feed = Feed(repo);

        feed.Refresh();
        await driver.DecideAsync("good", approve: true);
        feed.Refresh();

        Assert.NotNull(feed.Find("bad")!.Problem);
        Assert.Equal(RunOutcome.AwaitingGate, feed.Find("bad")!.Outcome);
        Assert.Equal(RunOutcome.Approved, feed.Find("good")!.Outcome);
        Assert.False(feed.Refresh());
        Assert.False(feed.Refresh());
    }

    [Fact]
    public async Task A_workflow_file_that_names_a_step_twice_troubles_no_run()
    {
        using var repo = new TestRepo();
        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "good" });
        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "twice" });
        var twice = Direct with { Steps = [.. Direct.Steps, Direct.Steps[0]] };
        File.WriteAllText(Path.Combine(repo.RunsDirectory, "twice", "workflow.json"), SalonJson.Serialize(twice));
        var feed = Feed(repo);

        feed.Refresh();

        Assert.Equal(["twice", "good"], feed.Runs.Select(r => r.RunId));
        Assert.Null(feed.Find("twice")!.Problem);
        Assert.Equal(Direct.Steps.Count, feed.Find("twice")!.Steps.Count);
        Assert.Equal(RunOutcome.AwaitingGate, feed.Find("good")!.Outcome);
        Assert.False(feed.Refresh());
    }

    [Fact]
    public async Task A_run_folder_deleted_and_made_again_under_the_same_id_is_read_as_the_new_run()
    {
        using var repo = new TestRepo();
        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "again" });
        var feed = Feed(repo);
        feed.Refresh();
        Assert.Equal("direct", feed.Find("again")!.WorkflowId);

        Directory.Delete(Path.Combine(repo.RunsDirectory, "again"), recursive: true);
        repo.Git("branch", "-D", "salon/again");
        var many = Enumerable.Range(0, 30).ToDictionary(i => $"src/file{i}.txt", i => $"content {i}");
        var script = new FakeScript { Steps = { ["implement"] = [new FakeAttempt { Files = new(many) { ["src/ok.txt"] = "pass" } }] } };
        await repo.Driver(new FakeProvider(script)).StartAsync(Reviewed, new RunOptions { RunId = "again", Task = "the second run" });

        Assert.True(feed.Refresh());
        Assert.Null(feed.Find("again")!.Problem);
        Assert.Equal(Json(Rebuilt(repo, "again", Reviewed)), Json(feed.Find("again")!));
        Assert.Equal("the second run", feed.Find("again")!.Task);
    }

    [Fact]
    public async Task A_listener_that_fails_does_not_keep_the_change_from_the_others()
    {
        using var repo = new TestRepo();
        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions());
        var feed = Feed(repo);
        var heard = 0;
        feed.Changed += () => throw new InvalidOperationException("a broken page");
        feed.Changed += () => heard++;

        Assert.True(feed.Refresh());

        Assert.Equal(1, heard);
        Assert.Single(feed.Runs);
    }

    [Fact]
    public async Task A_run_whose_workflow_file_is_damaged_is_listed_with_the_problem()
    {
        using var repo = new TestRepo();
        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "odd" });
        File.WriteAllText(Path.Combine(repo.RunsDirectory, "odd", "workflow.json"), "{ nope");
        var feed = Feed(repo);

        feed.Refresh();

        Assert.NotNull(feed.Find("odd")!.Problem);
        Assert.Empty(feed.Find("odd")!.Steps);
    }

    [Fact]
    public async Task A_log_replaced_by_a_shorter_one_is_read_again_from_its_start()
    {
        using var repo = new TestRepo();
        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "run" });
        var feed = Feed(repo);
        feed.Refresh();
        var lines = File.ReadAllLines(LogPath(repo, "run"));

        File.WriteAllText(LogPath(repo, "run"), string.Join('\n', lines.Take(2)) + "\n");

        Assert.True(feed.Refresh());
        Assert.Equal(2, feed.Find("run")!.EventCount);
        Assert.Equal(RunOutcome.Running, feed.Find("run")!.Outcome);
    }

    [Fact]
    public async Task A_run_driven_while_the_feed_reads_continually_finishes_untroubled_and_the_feed_ends_with_the_whole_log()
    {
        using var repo = new TestRepo();
        var feed = Feed(repo);
        using var stop = new CancellationTokenSource();
        var polls = 0;
        var reader = Task.Run(() =>
        {
            while (!stop.IsCancellationRequested)
            {
                feed.Refresh();
                polls++;
            }
        });

        var many = Enumerable.Range(0, 40).ToDictionary(i => $"src/file{i}.txt", i => $"content {i}");
        var script = new FakeScript
        {
            Steps =
            {
                ["implement"] = [new FakeAttempt { Files = new(many) { ["src/ok.txt"] = "nope" } }, new FakeAttempt { Files = new(many) { ["src/ok.txt"] = "pass" }, InputTokens = 10 }],
            },
        };
        var driver = repo.Driver(new FakeProvider(script));
        var run = await driver.StartAsync(Reviewed, new RunOptions { RunId = "watched" });
        var decided = await driver.DecideAsync("watched", approve: true);

        stop.Cancel();
        await reader;
        feed.Refresh();

        Assert.Equal(RunOutcome.AwaitingGate, run.Outcome);
        Assert.Equal(RunOutcome.Approved, decided.Outcome);
        Assert.True(polls > 1);
        Assert.Null(feed.Find("watched")!.Problem);
        Assert.Equal(Json(Rebuilt(repo, "watched", Reviewed)), Json(feed.Find("watched")!));
        Assert.Equal(2, feed.Find("watched")!.FindStep("implement")!.Attempts.Count);
    }

    [Fact]
    public async Task The_change_and_the_records_come_through_the_feed()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var run = await driver.StartAsync(Direct, new RunOptions());
        var feed = Feed(repo);
        feed.Refresh();

        var change = await feed.ChangeAsync(run.RunId);
        Assert.Contains("+pass", change);
        Assert.DoesNotContain("summary.md", change);
        Assert.Contains("stopped: gate", await feed.RecordAsync(run.RunId, IRunFeed.Summary));
        Assert.Null(await feed.RecordAsync(run.RunId, IRunFeed.Outcome));
        Assert.Null(await feed.ChangeAsync("nothing"));
        Assert.Null(await feed.RecordAsync("nothing", IRunFeed.Summary));

        await driver.DecideAsync(run.RunId, approve: false, reason: "no");
        feed.Refresh();

        Assert.Contains("no", await feed.RecordAsync(run.RunId, IRunFeed.Outcome));

        repo.Git("branch", "-D", run.RunBranch);
        repo.Git("reflog", "expire", "--expire=now", "--all");
        repo.Git("gc", "--prune=now", "--quiet");

        Assert.Null(await feed.ChangeAsync(run.RunId));
    }

    [Fact]
    public async Task The_hosted_loop_picks_up_changes_by_itself()
    {
        using var repo = new TestRepo();
        var feed = Feed(repo);
        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        feed.Changed += () => changed.TrySetResult();
        await feed.StartAsync(CancellationToken.None);
        try
        {
            await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions { RunId = "seen" });

            await changed.Task.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.NotNull(feed.Find("seen"));
        }
        finally
        {
            await feed.StopAsync(CancellationToken.None);
        }
    }
}
