using Salon.Engine.Tests;
using Salon.SourceControl;

namespace Salon.Host.Tests;

/// <summary>What the first refresh of a new feed, as <c>salon status</c> makes one, asks of git as plans end.</summary>
public class FirstRefreshCountsTests
{
    [Fact]
    public void A_first_read_asks_no_more_of_git_for_many_ended_plans_than_for_a_few()
    {
        // Enough of each to have both landed and declined plans among the many.
        Assert.Equal(FirstRead(ended: 3), FirstRead(ended: 24));
    }

    /// <summary>How often each question was put to the repository in the first read of the large world with plans ended.</summary>
    private static Dictionary<string, int> FirstRead(int ended)
    {
        using var repo = LargeWorld.OnSimulated();
        var work = LargeWorld.AddEnded(
            repo.Root, (path, text) => repo.Write(path, text), message => repo.Commit(message), () => repo.Head(),
            SimulatedTestRepo.DefaultConfig.Models, tasks: 0, plans: ended);
        foreach (var branch in work.Branches)
        {
            repo.CreateBranchAt(branch, work.Commit);
        }

        repo.Commit("Ended plans are finished");
        var calls = new Dictionary<string, int>();
        var feed = SimulatedFeeds.Feed(repo, CountingSource.Over(repo.Source, calls), new SteppedTime());

        feed.Open();

        Assert.Equal(1 + ended, feed.Plans.Count);
        // A name with a space in it counts what one file or pair of commits was asked about, not a question, and a
        // property of a repository starts no git.
        return calls.Where(call => !call.Key.Contains(' ') && !call.Key.StartsWith("get_", StringComparison.Ordinal)).ToDictionary();
    }
}
