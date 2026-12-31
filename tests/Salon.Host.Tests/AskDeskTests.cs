using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Host.Tests;

public sealed class AskDeskTests
{
    private static readonly Address One = new("TST", "PL", 1);

    /// <summary>A plan whose landing is shown with one quotation, and the reference to it.</summary>
    internal static (QuoteReference Reference, Action Replace) Shown(SimulatedTestRepo repo, string key)
    {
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
        return (new QuoteReference(key, GateSources.CheckoutOf(repo.Root), One, "b", tip, record.Seq, 0), () => Quote("Something else."));
    }

    private static void Accept(SimulatedDesk world, QuoteReference reference) => Assert.Null(
        new DeskQuestions(new RepositoryList(world.Home, world.Repo.Source), world.Repo.Source, TimeProvider.System, world.Home).Accept(reference, "Why?"));

    [Fact]
    public async Task The_turn_that_answers_an_accepted_question_is_given_its_passage()
    {
        using var world = new SimulatedDesk();
        var (reference, _) = Shown(world.Repo, world.Key);
        Accept(world, reference);

        var (exit, output) = await world.RunAsync("desk", "turn", world.Key);

        Assert.True(exit == Program.Ok, output);
        Assert.Contains(world.Sessioned, line => line.Contains("It holds.", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("kept")]
    [InlineData("taken")]
    [InlineData("unknown")]
    public async Task Desk_turn_prints_what_it_answered_about_a_quotation_only_to_the_checkout_that_still_holds_the_key(string key)
    {
        var reply = SimulatedDesk.Proposes(when: "Why?", name: "Secret name", description: "Secret words.");
        using var world = new SimulatedDesk(new FakeReply { When = reply.When, Say = "Secret words.", ToolCalls = reply.ToolCalls });
        var (reference, _) = Shown(world.Repo, world.Key);
        Accept(world, reference);
        using var clone = new SimulatedTestRepo(beside: world.Repo);
        var list = new RepositoryList(world.Home, world.Repo.Source).FilePath;

        void DuringIt()
        {
            if (key == "taken")
            {
                File.WriteAllText(list, JsonSerializer.Serialize(new { repositories = new[] { new { key = world.Key, path = clone.Root } } }));
            }
            else if (key == "unknown")
            {
                File.WriteAllText(list, "not a list");
            }
        }

        var (exit, output) = await InProcessSalon.RunAsync(world.Repo.Root, world.Home, world.Repo.Source,
            salon => salon.AddSingleton<ProviderMaker>((_, _) => new DuringTurn(new FakeProvider(FakeScript.Load(world.Script)), DuringIt)),
            "desk", "turn", world.Key);

        Assert.True(key == "unknown" || exit == Program.Ok, output);
        Assert.Contains(world.State.Lines, l => l.Text.Contains("Secret words.", StringComparison.Ordinal));
        Assert.Single(world.State.Proposals);
        Assert.Equal(key == "kept", output.Contains("Secret words.", StringComparison.Ordinal));
        Assert.Equal(key == "kept", output.Contains("proposed TST-PR-1", StringComparison.Ordinal));
    }

    /// <summary>The fake provider, with something done on the machine while its turn is under way.</summary>
    internal sealed class DuringTurn(FakeProvider inner, Action during) : IAgentProvider, IConversationProvider
    {
        public string Name => inner.Name;

        public ProviderCapabilities Capabilities => inner.Capabilities;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) =>
            inner.RunStepAsync(request, cancellationToken);

        public IAsyncEnumerable<AgentEvent> RunTurnAsync(TurnRequest request, CancellationToken cancellationToken)
        {
            during();
            return inner.RunTurnAsync(request, cancellationToken);
        }
    }

    [Fact]
    public async Task A_stale_question_from_the_page_is_refused_and_nothing_is_written()
    {
        using var world = new SimulatedDesk();
        var (reference, replace) = Shown(world.Repo, world.Key);
        replace();
        // A refusal starts no turn, so the program named is never run.
        var machine = new MachineCommands(new RepositoryList(world.Home, world.Repo.Source), null, world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(world.Repo.Source), TestEngine.Of<DeskRoomFactory>(world.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(world.Repo.Source), "never-started", [], null, world.Home, new PauseFile(world.Home), TimeProvider.System);

        var refused = await machine.AskDeskAsync(reference, "Why?");

        Assert.Equal((false, "Not sent. The landing was quoted again. Ask from the current quotation."), (refused.Done, refused.Message));
        Assert.Empty(world.Log);
    }

    [Fact]
    public async Task A_paused_Desk_keeps_the_question_and_is_given_no_turn()
    {
        using var world = new SimulatedDesk();
        var (reference, _) = Shown(world.Repo, world.Key);
        Accept(world, reference);
        Assert.True(new PauseFile(world.Home).Pause(world.Repo.Source.Open(world.Repo.Root, new("test", "test@localhost")), PauseNode.Repository));

        await world.RunAsync("desk", "turn", world.Key);

        Assert.Empty(world.Log.OfType<TurnStarted>());
        Assert.Equal(reference, Assert.Single(world.State.Pending).About);
    }
}

// What an accepted question from the page starts is a process: the repository is simulated, the stand-in is not.
[Trait("Tier", "process")]
public sealed class AskDeskLaunchTests
{
    [Fact]
    public async Task A_question_asked_from_the_page_starts_the_turn_of_its_repositorys_Desk()
    {
        using var world = new DeskWorld();
        var (reference, _) = AskDeskTests.Shown(world.Repo, world.Key);

        var sent = await world.Machine.AskDeskAsync(reference, "Why?");
        var (exit, output) = await world.RunLastAsync();

        Assert.Equal((true, ""), (sent.Done, sent.Message));
        Assert.True(exit == Program.Ok, output);
        Assert.Contains(world.Sessioned, line => line.Contains("It holds.", StringComparison.Ordinal));
    }
}
