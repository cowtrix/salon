using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;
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
    private const long Look = 5000;

    private static readonly Signature Author = new("test", "test@localhost");

    private static int Asked(Dictionary<string, int> calls) =>
        Count(calls, nameof(IRepository.ResolveBranch)) + Count(calls, nameof(IRepository.Head)) + Count(calls, nameof(IRepository.BranchExists));

    /// <summary>Puts a commit that adds step d to the plan's document on the plan's branch, leaving the main checkout alone.</summary>
    private static void AdvancePlanBranch(SimulatedTestRepo repo)
    {
        var source = (SimulatedSourceControl)repo.Source;
        var branch = new PlanLog(repo.Root, Plan).State().Branch!;
        var tip = source.Open(repo.Root, Author).ResolveBranch(branch);
        var commit = source.MakeCommit(repo.Root, tip, new Dictionary<string, string?> { [Document] = PlanText + "- [ ] [[d]] {after c} Four.\n" }, "Step d", Author);
        source.MoveBranch(repo.Root, branch, commit);
    }

    private static string[] Letters(FolderTaskFeed feed) => [.. feed.Plans.Single(p => p.Plan.Address == Plan).Plan.Steps.Select(s => s.Letter)];

    [Fact]
    public void A_quiet_refresh_makes_no_repository_call_inside_the_look_interval()
    {
        using var repo = new SimulatedTestRepo();
        Approved(repo);
        var calls = new Dictionary<string, int>();
        var time = new SteppedTime();
        var feed = Feed(repo, CountingSource.Over(repo.Source, calls), time);
        feed.Refresh();
        Assert.True(Asked(calls) > 0);
        calls.Clear();

        for (var i = 0; i < 10; i++)
        {
            time.Advance(Look / 20);
            feed.Refresh();
        }

        Assert.Equal(0, Asked(calls));
    }

    [Fact]
    public void A_branch_advanced_by_a_commit_is_seen_after_the_look_interval()
    {
        using var repo = new SimulatedTestRepo();
        Approved(repo);
        var time = new SteppedTime();
        var feed = Feed(repo, repo.Source, time);
        feed.Refresh();
        AdvancePlanBranch(repo);

        feed.Refresh();
        Assert.Equal(["a", "b", "c"], Letters(feed));

        time.Advance(Look);
        feed.Refresh();
        Assert.Equal(["a", "b", "c", "d"], Letters(feed));
    }

    [Fact]
    public void A_moved_plan_log_is_looked_at_at_once()
    {
        using var repo = new SimulatedTestRepo();
        Approved(repo);
        var time = new SteppedTime();
        var feed = Feed(repo, repo.Source, time);
        feed.Refresh();
        AdvancePlanBranch(repo);

        File.AppendAllText(new PlanLog(repo.Root, Plan).File, "\n");
        feed.Refresh();

        Assert.Equal(["a", "b", "c", "d"], Letters(feed));
    }

    [Fact]
    public void A_changed_checkout_head_is_seen_after_the_look_interval()
    {
        using var repo = new SimulatedTestRepo();
        Approved(repo);
        var second = new Address("TST", "PL", 2);
        repo.Write("docs/salon/plans/TST-PL-2-second.md", "# Second\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n");
        var time = new SteppedTime();
        var feed = Feed(repo, repo.Source, time);
        feed.Refresh();
        Assert.Contains(UncommittedRefusal, Refusals(feed, second));

        repo.Commit("A second plan");
        feed.Refresh();
        Assert.Contains(UncommittedRefusal, Refusals(feed, second));

        time.Advance(Look);
        feed.Refresh();
        Assert.DoesNotContain(UncommittedRefusal, Refusals(feed, second));
    }

    private const string UncommittedRefusal = "Its document has changes that are not committed.";

    private static IReadOnlyList<string> Refusals(FolderTaskFeed feed, Address plan) =>
        feed.Plans.Single(p => p.Plan.Address == plan).Plan.Refusals;
}
