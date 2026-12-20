using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

public sealed class GateSourceFeedTests
{
    private static readonly Address One = new("TST", "PL", 1);

    [Fact]
    public void The_feed_names_each_quotation_so_that_it_resolves_and_publishes_a_new_record_of_the_same_words()
    {
        using var repo = new SimulatedTestRepo();
        const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
        repo.ConfigureUserName("test");
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        var log = new PlanLog(repo.Root, One);
        var tip = repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1");
        void Quote() => log.Append(TimeProvider.System, _ => new GateQuoted { Gate = "b", Commit = tip, Quotes = [new("Claim", "It holds.", true)] });
        Quote();
        log.Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = tip });
        var listed = new FixedRepositories(new ListedRepository("atlas", repo.Root));
        var feed = repo.Source.FeedOf(listed);
        var sources = new GateSources(listed, repo.Source);
        feed.Open();
        var first = feed.Plans.Single().Plan.Landing!;

        Assert.Equal(log.Identity(), first.ReferenceTo("atlas", One, 0)!.Log);
        Assert.Equal("It holds.", sources.ForSending(first.ReferenceTo("atlas", One, 0)!).Passage!.Text);

        Quote();

        Until.True(() => feed.Refresh(), "the new record to be published");
        var second = feed.Plans.Single().Plan.Landing!;
        Assert.False(first.Same(second));
        Assert.Equal(QuoteRefusal.Replaced, sources.ForSending(first.ReferenceTo("atlas", One, 0)!).Refusal);
        Assert.Equal("It holds.", sources.ForSending(second.ReferenceTo("atlas", One, 0)!).Passage!.Text);
    }
}
