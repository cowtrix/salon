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
        feed.Open();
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
    public void A_first_read_over_the_large_world_opens_each_log_once()
    {
        using var repo = LargeWorld.OnSimulated();
        var feed = SimulatedFeeds.Feed(repo, repo.Source, new SteppedTime());

        feed.Open();

        Assert.Equal(LargeWorld.Tasks, feed.Tasks.Count);
        Assert.Single(feed.Plans);
        Assert.Equal(LargeWorld.Tasks, feed.Reads.LogOpens);
        Assert.False(feed.Refresh());
    }

    [Fact]
    public void A_first_read_asks_git_once_per_plan()
    {
        using var repo = LargeWorld.OnSimulated();
        var calls = new Dictionary<string, int>();
        // The clock stands, so that the readings it takes to open the repository ask git no second time.
        var feed = SimulatedFeeds.Feed(repo, CountingSource.Over(repo.Source, calls), new SteppedTime());

        feed.Open();

        Assert.Single(feed.Plans);
        // The plan's branch and the branch it lands into are each resolved once.
        Assert.Equal(
            (2, 1, 1),
            (SimulatedFeeds.Count(calls, nameof(IRepository.ResolveBranch)), SimulatedFeeds.Count(calls, nameof(IRepository.Head)), SimulatedFeeds.Count(calls, nameof(IRepository.BranchExists))));
    }
}
