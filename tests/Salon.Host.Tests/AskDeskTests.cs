using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

public sealed class AskDeskTests
{
    private static readonly Address One = new("TST", "PL", 1);

    /// <summary>A plan whose landing is shown with one quotation, and the reference to it.</summary>
    private static (QuoteReference Reference, Action Replace) Shown(DeskWorld world)
    {
        var repo = world.Repo;
        const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
        repo.ConfigureUserName("test");
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        var log = new PlanLog(repo.Root, One);
        var tip = repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1");
        void Quote(string words) => log.Append(TimeProvider.System, _ => new GateQuoted { Gate = "b", Commit = tip, Quotes = [new("Claim", words, true)] });
        Quote("It holds.");
        log.Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = tip });
        var record = Assert.Single(log.Read().OfType<GateQuoted>());
        return (new QuoteReference(world.Key, GateSources.CheckoutOf(repo.Root), One, "b", tip, record.Seq, 0), () => Quote("Something else."));
    }

    [Fact]
    public async Task A_question_asked_from_the_page_reaches_the_Desk_with_its_passage_and_a_stale_one_is_refused()
    {
        using var world = new DeskWorld();
        var (reference, replace) = Shown(world);

        var sent = await world.Machine.AskDeskAsync(reference, "Why?");
        var (exit, output) = await world.RunLastAsync();

        Assert.Equal((true, ""), (sent.Done, sent.Message));
        Assert.True(exit == Program.Ok, output);
        Assert.Contains(world.Sessioned, line => line.Contains("It holds.", StringComparison.Ordinal));
        replace();
        var refused = await world.Machine.AskDeskAsync(reference, "And now?");
        Assert.Equal((false, "Not sent. The landing was quoted again. Ask from the current quotation."), (refused.Done, refused.Message));
        Assert.Single(world.State.Lines, l => l.From == ConversationState.Human);
        Assert.Single(world.StandIn.Launches);
    }

    [Fact]
    public async Task A_paused_Desk_keeps_the_question_and_is_given_no_turn()
    {
        using var world = new DeskWorld();
        var (reference, _) = Shown(world);
        Assert.True(new PauseFile(world.Home).Pause(world.Repo.Source.Open(world.Repo.Root, new("test", "test@localhost")), PauseNode.Repository));

        var sent = await world.Machine.AskDeskAsync(reference, "Why?");
        await world.RunLastAsync();

        Assert.True(sent.Done, sent.Message);
        Assert.Empty(world.Log.OfType<TurnStarted>());
        Assert.Equal(reference, Assert.Single(world.State.Pending).About);
    }
}
