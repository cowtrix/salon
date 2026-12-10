using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;

namespace Salon.Host.Tests;

/// <summary>
/// What the mends of SAL-PL-23 save, held by counts over the large world and never by a clock. The look interval is
/// stepped by hand. Only the mends that were made are held here: the reads of a task's log start and kept files, and of
/// icons and lock files, were not mended, so no test here counts them.
/// </summary>
public class FeedCountsTests
{
    [Fact]
    public void A_quiet_refresh_over_the_large_world_makes_no_repository_call()
    {
        using var repo = LargeWorld.OnSimulated();
        var calls = new Dictionary<string, int>();
        var time = new SteppedTime();
        var feed = SimulatedFeeds.Feed(repo, CountingSource.Over(repo.Source, calls), time);
        feed.Refresh();
        Assert.True(Asked(calls) > 0);
        calls.Clear();

        for (var i = 0; i < 5; i++)
        {
            time.Advance(100);
            Assert.False(feed.Refresh());
        }

        Assert.Equal(0, Asked(calls));
    }

    private static int Asked(Dictionary<string, int> calls) =>
        SimulatedFeeds.Count(calls, nameof(IRepository.ResolveBranch)) + SimulatedFeeds.Count(calls, nameof(IRepository.Head)) + SimulatedFeeds.Count(calls, nameof(IRepository.BranchExists));

    [Fact]
    public void A_new_line_in_a_plan_task_reads_one_plan_log()
    {
        using var repo = LargeWorld.OnSimulated();
        var feed = SimulatedFeeds.Feed(repo, repo.Source, new SteppedTime());
        feed.Refresh();
        Assert.False(feed.Refresh());
        var before = feed.Reads.PlanTaskLogs;

        var store = new EventStore(Path.Combine(repo.Root, "docs", "salon", "tasks", LargeWorld.TaskId(0), "events.jsonl"));
        store.Append(new AgentOutput { StepId = "review-5", Attempt = 1, Kind = "text", Text = "One more line.", Seq = store.ReadAll()[^1].Seq + 1, At = DateTimeOffset.UnixEpoch });
        Assert.True(feed.Refresh());

        Assert.Equal(before + 1, feed.Reads.PlanTaskLogs);
    }

    [Fact]
    public void A_first_read_over_the_large_world_opens_each_log_once()
    {
        using var repo = LargeWorld.OnSimulated();
        var feed = SimulatedFeeds.Feed(repo, repo.Source, new SteppedTime());

        feed.Refresh();

        Assert.Equal(LargeWorld.Tasks, feed.Tasks.Count);
        Assert.Equal(LargeWorld.Tasks, feed.Reads.LogOpens);
    }
}
