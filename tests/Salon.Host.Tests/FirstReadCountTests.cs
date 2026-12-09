using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;

namespace Salon.Host.Tests;

public class FirstReadCountTests
{
    private static SimulatedTestRepo LargeWorldOn()
    {
        var repo = new SimulatedTestRepo();
        LargeWorld.Build(
            repo.Root,
            (path, text) => repo.Write(path, text),
            message => repo.Commit(message),
            () => repo.Head(),
            () => PlanApprovals.Approve(repo.Root, repo.Source, LargeWorld.Plan, 1_000_000_000, ["src/**"], TimeProvider.System),
            SimulatedTestRepo.DefaultConfig.Models,
            _ => { });
        return repo;
    }

    [Fact]
    public void A_first_read_opens_each_task_log_once_for_the_feeds_own_reading()
    {
        using var repo = LargeWorldOn();
        var feed = SimulatedFeeds.Feed(repo, repo.Source);

        feed.Refresh();

        Assert.Equal(LargeWorld.Tasks, feed.Tasks.Count);
        Assert.Single(feed.Plans);
        Assert.Equal(LargeWorld.Tasks, feed.Reads.LogOpens);
        Assert.False(feed.Refresh());
    }

    [Fact]
    public void A_first_read_asks_git_once_per_plan()
    {
        using var repo = LargeWorldOn();
        var calls = new Dictionary<string, int>();
        var feed = SimulatedFeeds.Feed(repo, CountingSource.Over(repo.Source, calls));

        feed.Refresh();

        Assert.Single(feed.Plans);
        // The plan's branch and the branch it lands into are each resolved once.
        Assert.Equal(
            (2, 1, 1),
            (SimulatedFeeds.Count(calls, nameof(IRepository.ResolveBranch)), SimulatedFeeds.Count(calls, nameof(IRepository.Head)), SimulatedFeeds.Count(calls, nameof(IRepository.BranchExists))));
    }
}
