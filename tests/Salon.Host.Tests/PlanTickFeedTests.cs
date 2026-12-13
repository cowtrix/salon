using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

public class PlanTickFeedTests
{
    [Fact]
    public async Task A_choice_of_ticks_asked_away_from_a_gate_offers_the_named_steps_on_the_page()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write("docs/hand.md", "- [ ] R1. Sweep.\n- [ ] R2. Mop.\n");
        repo.Write(SimulatedFeeds.Document, "# First\n\n- [ ] [[a]] One.\n- [ ] [[e]] {after a; choice} Which are done?\n"
            + "  - Does: R1, R2 of `docs/hand.md`\n- [ ] [[c]] {after e} Paint.\n- [ ] [[b]] {after c; gate} Land.\n");
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, SimulatedFeeds.Plan, 100_000, ["src/**"], TimeProvider.System);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        var feed = SimulatedFeeds.Feed(repo, repo.Source);
        feed.Open();

        var choice = Assert.Single(feed.Plans.Single().Plan.Choices).Choice;
        Assert.Equal(["- [ ] R1. Sweep.", "- [ ] R2. Mop."], choice.Ticks.Select(tick => tick.Line));
    }
}
