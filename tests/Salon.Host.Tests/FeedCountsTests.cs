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
    public void A_quiet_refresh_over_the_large_world_lists_the_branches_once_and_asks_nothing_of_a_branch_by_name()
    {
        using var repo = LargeWorld.OnSimulated();
        var calls = new Dictionary<string, int>();
        var time = new SteppedTime();
        var feed = SimulatedFeeds.Feed(repo, CountingSource.Over(repo.Source, calls), time);
        feed.Open();
        Assert.True(Asked(calls) > 0);

        for (var i = 0; i < 5; i++)
        {
            calls.Clear();
            time.Advance(100);
            Assert.False(feed.Refresh());
            // A refresh reads the branches once and the commit checked out once, and asks nothing of a branch by name.
            Assert.Equal(1, SimulatedFeeds.Count(calls, nameof(IRepository.BranchTips)));
            Assert.Equal(0, SimulatedFeeds.Count(calls, nameof(IRepository.ResolveBranch)) + SimulatedFeeds.Count(calls, nameof(IRepository.BranchExists)));
            Assert.True(SimulatedFeeds.Count(calls, nameof(IRepository.Head)) <= 1);
        }
    }

    private static int Asked(Dictionary<string, int> calls) =>
        SimulatedFeeds.Count(calls, nameof(IRepository.ResolveBranch)) + SimulatedFeeds.Count(calls, nameof(IRepository.Head)) + SimulatedFeeds.Count(calls, nameof(IRepository.BranchExists));

    private const int Approved = 12;

    /// <summary>The large world's plan, and eleven more beside it, each approved on a branch of its own. <c>LargeWorld</c> holds one.</summary>
    private static void ApproveMorePlans(Engine.Tests.SimulatedTestRepo repo)
    {
        for (var n = 2; n <= Approved; n++)
        {
            var plan = new Address("TST", "PL", n);
            repo.Write($"docs/salon/plans/{plan}-more.md", $"# Plan {n}\n\nTerritory: more/{n}/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {{after a; gate}} Two.\n");
            repo.Commit($"Plan {n}");
            PlanApprovals.Approve(repo.Root, repo.Source, plan, 1_000_000, [$"more/{n}/**"], TimeProvider.System);
        }
    }

    private static int StepsOf(FolderTaskFeed feed, int plan) =>
        feed.Plans.Single(p => p.Plan.Address.Number == plan).Plan.Steps.Count;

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
    public void A_first_read_lists_the_branches_once_and_reads_each_plans_document_once()
    {
        using var repo = LargeWorld.OnSimulated();
        ApproveMorePlans(repo);
        var calls = new Dictionary<string, int>();
        var feed = SimulatedFeeds.Feed(repo, CountingSource.Over(repo.Source, calls), new SteppedTime());

        feed.Open();

        Assert.Equal(Approved, feed.Plans.Count);
        Assert.Equal(1, SimulatedFeeds.Count(calls, nameof(IRepository.BranchTips)));
        Assert.Equal(0, SimulatedFeeds.Count(calls, nameof(IRepository.ResolveBranch)));
        Assert.Equal(0, SimulatedFeeds.Count(calls, nameof(IRepository.BranchExists)));
        // No document is read twice at one commit, and each plan's is read at its own tip.
        var each = calls.Where(call => call.Key.StartsWith("ReadFileAt ", StringComparison.Ordinal)).ToList();
        Assert.All(each, call => Assert.Equal(1, call.Value));
        Assert.True(each.Count >= Approved);
        Assert.Equal(1, SimulatedFeeds.Count(calls, nameof(IRepository.ReadFilesAt)));
    }

    [Fact]
    public void A_second_refresh_with_nothing_moved_reads_no_document_again()
    {
        using var repo = LargeWorld.OnSimulated();
        ApproveMorePlans(repo);
        var calls = new Dictionary<string, int>();
        var time = new SteppedTime();
        var feed = SimulatedFeeds.Feed(repo, CountingSource.Over(repo.Source, calls), time);
        feed.Open();
        calls.Clear();

        time.Advance(100);
        Assert.False(feed.Refresh());

        Assert.Equal(0, SimulatedFeeds.Count(calls, nameof(IRepository.ReadFileAt)));
        Assert.Equal(0, SimulatedFeeds.Count(calls, nameof(IRepository.ReadFilesAt)));
    }

    [Fact]
    public void A_branch_moved_between_two_refreshes_shows_its_new_tip_in_the_next_with_the_clock_stepped_less_than_five_seconds()
    {
        using var repo = LargeWorld.OnSimulated();
        ApproveMorePlans(repo);
        var time = new SteppedTime();
        var feed = SimulatedFeeds.Feed(repo, repo.Source, time);
        feed.Open();
        var moved = 5;
        Assert.Equal(2, StepsOf(feed, moved));

        var source = repo.Source.Open(repo.Root, new Signature("salon", "salon@localhost"));
        var branch = PlanState.Fold(new PlanLog(repo.Root, new Address("TST", "PL", moved)).ReadIdentified().Events).Branch!;
        var old = source.ResolveBranch(branch);
        var folder = Directory.CreateTempSubdirectory("salon-feed-counts-").FullName;
        try
        {
            var copy = source.AddWorkingCopy(Path.Combine(folder, "copy"), old);
            var document = $"docs/salon/plans/TST-PL-{moved}-more.md";
            File.WriteAllText(Path.Combine(copy.Folder, document), $"# Plan {moved}\n\nTerritory: more/{moved}/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {{after a}} Two.\n- [ ] [[c]] {{after b; gate}} Three.\n");
            var next = source.CommitAll(copy, new CommitMessage(CommitKind.Merge, "A step more"))!;
            source.RemoveWorkingCopy(copy.Folder);
            source.AdvanceBranch(branch, next, old);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }

        time.Advance(100);

        Assert.True(feed.Refresh());
        Assert.Equal(3, StepsOf(feed, moved));
    }
}
