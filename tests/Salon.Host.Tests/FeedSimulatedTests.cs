using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;

namespace Salon.Host.Tests;

/// <summary>
/// A task archive over a given source control, in a type of its own: TestTierTests treats a whole type that holds
/// <c>new TaskArchive(</c> as a process starter, and this one starts none.
/// </summary>
internal static class SimulatedArchives
{
    public static TaskArchive ArchiveAt(this ISourceControl source, string path) => new TaskArchive(path, source);
}

public class FeedSimulatedTests
{
    private static readonly Address Plan = SimulatedFeeds.Plan;

    private static FolderTaskFeed Feed(SimulatedTestRepo repo, ISourceControl source) => SimulatedFeeds.Feed(repo, source);

    private static void Approved(SimulatedTestRepo repo) => SimulatedFeeds.Approved(repo);

    [Fact]
    public void A_feed_reads_an_approved_plan_over_simulated_source_control()
    {
        using var repo = new SimulatedTestRepo();
        Approved(repo);
        var feed = Feed(repo, repo.Source);

        feed.Open();

        var plan = Assert.Single(feed.Plans).Plan;
        Assert.Equal(Plan, plan.Address);
        Assert.Equal(["a", "b", "c"], plan.Steps.Select(s => s.Letter));
    }

    /// <summary>
    /// A quiet refresh of one approved plan, after a first one, asks the repository for neither the plan's branch
    /// (<c>ResolveBranch</c>), the commit checked out (<c>Head</c>) nor whether a branch exists: it was asked within the look interval.
    /// </summary>
    [Fact]
    public void A_quiet_refresh_calls_the_repository_a_known_number_of_times()
    {
        using var repo = new SimulatedTestRepo();
        Approved(repo);
        var calls = new Dictionary<string, int>();
        // The clock stands, so that a slow machine does not make the answers old enough to be asked for again.
        var feed = SimulatedFeeds.Feed(repo, CountingSource.Over(repo.Source, calls), new SteppedTime());
        feed.Open();
        Assert.True(calls.GetValueOrDefault(nameof(IRepository.ResolveBranch)) > 0);
        calls.Clear();

        Assert.False(feed.Refresh());

        Assert.Equal(
            (0, 0, 0),
            (calls.GetValueOrDefault(nameof(IRepository.ResolveBranch)), calls.GetValueOrDefault(nameof(IRepository.Head)), calls.GetValueOrDefault(nameof(IRepository.BranchExists))));
    }
}
