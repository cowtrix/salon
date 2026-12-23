using Salon.Core;
using Salon.Engine.Tests;
using static Salon.Host.Tests.SimulatedFeeds;

namespace Salon.Host.Tests;

/// <summary>A clock that moves only where a test moves it.</summary>
internal sealed class SteppedTime : TimeProvider
{
    private long _milliseconds;

    public override long TimestampFrequency => 1000;

    public override long GetTimestamp() => _milliseconds;

    public void Advance(long milliseconds) => _milliseconds += milliseconds;
}

public class FeedGitCallsTests
{
    [Fact]
    public void A_changed_checkout_head_is_seen_in_the_next_refresh()
    {
        using var repo = new SimulatedTestRepo();
        Approved(repo);
        var second = new Address("TST", "PL", 2);
        repo.Write("docs/salon/plans/TST-PL-2-second.md", "# Second\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n");
        var time = new SteppedTime();
        var feed = Feed(repo, repo.Source, time);
        feed.Open();
        Assert.Contains(UncommittedRefusal, Refusals(feed, second));

        repo.Commit("A second plan");
        time.Advance(100);
        feed.Refresh();
        Assert.DoesNotContain(UncommittedRefusal, Refusals(feed, second));
    }

    private const string UncommittedRefusal = "Its document has changes that are not committed.";

    private static IReadOnlyList<string> Refusals(FolderTaskFeed feed, Address plan) =>
        feed.Plans.Single(p => p.Plan.Address == plan).Plan.Refusals;
}
