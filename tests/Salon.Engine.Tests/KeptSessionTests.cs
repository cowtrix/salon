using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

/// <summary>Which rooms tell a session that begins what the person said and decided.</summary>
public sealed class KeptSessionTests : IDisposable
{
    private const string Key = "atlas";
    private const string Heading = "\n## What the person said and decided\n";
    private const string Words = "Keep the old scheduler.";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    /// <summary>
    /// Gives the message of a session that begins because the one before it was lost, after talk so long that its
    /// end no longer holds the person's first words.
    /// </summary>
    private async Task<string> BeginsAgain(ConversationSettings settings, Func<ConversationHost, Task<bool>> turn)
    {
        var provider = new FakeProvider(new FakeScript { Sessions = _sessions.Path });
        var host = TestEngine.Conversations(provider);
        async Task Say(string text)
        {
            host.Say(settings, ConversationState.Human, text);
            Assert.True(await turn(host));
        }

        await Say(Words);
        await Say(new string('y', 13_000));
        foreach (var kept in Directory.GetFiles(_sessions.Path))
        {
            File.Delete(kept);
        }

        await Say("Where are we?");

        var again = provider.Turns[^1];
        Assert.True(again.First);
        Assert.Contains("\n## What was said before\n", again.Message);
        return again.Message;
    }

    [Fact]
    public async Task An_owners_new_session_is_told_what_the_person_said()
    {
        var plan = new Address("TST", "PL", 1);
        const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
        _repo.ConfigureUserName("test");
        _repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
        var room = TestEngine.OwnerRoom(_data.Path, Key, _repo.Root, plan, "model-a", _repo.Source);

        var message = await BeginsAgain(room.Settings, host => room.RunTurnAsync(host));

        Assert.Contains(Heading, message);
        Assert.Contains(Words, message);
    }

    [Fact]
    public async Task A_Desks_new_session_is_told_what_the_person_said()
    {
        var room = TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["direct"], "model-a", _repo.Source);

        var message = await BeginsAgain(room.Settings, host => host.RunTurnAsync(room.Settings));

        Assert.Contains(Heading, message);
        Assert.Contains(Words, message);
    }

    [Fact]
    public async Task A_new_session_told_a_checkouts_proposal_is_marked_as_quoting_that_checkout()
    {
        var room = TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["direct"], "model-a", _repo.Source);
        var checkout = GateSources.CheckoutOf(_repo.Root);
        var settings = room.Settings with { Checkout = () => checkout };

        // The session before it was told of a passage and proposed, and said nothing: its words would quote the checkout too.
        Directory.CreateDirectory(settings.Directory);
        var log = new EventStore(Path.Combine(settings.Directory, ConversationHost.LogFile));
        TaskEvent[] before =
        [
            new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, Quoting = checkout },
            new TaskProposed { Id = "TST-PR-7", Name = "Kept", Description = "d", Workflow = "direct" },
            new TurnFinished { Turn = 1, Succeeded = true },
            new SessionLost { SessionId = "s" },
        ];
        foreach (var e in before)
        {
            log.Append(e with { Seq = log.ReadAll().Count + 1, At = DateTimeOffset.UnixEpoch });
        }

        var provider = new FakeProvider(new FakeScript { Sessions = _sessions.Path });
        var host = TestEngine.Conversations(provider);
        host.Say(settings, ConversationState.Human, "Where are we?");
        Assert.True(await host.RunTurnAsync(settings));

        Assert.Contains("TST-PR-7", provider.Turns[^1].Message);
        var started = log.ReadAll().OfType<TurnStarted>().Last();
        Assert.True(started.Fresh);
        Assert.Equal(checkout, started.Quoting);
    }

    [Fact]
    public async Task A_Specialists_new_session_is_not_given_the_part()
    {
        _repo.Write("docs/salon/specialists/migration.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, "migration", activations.Look(repository, "migration").Difference!).Refusal);
        var room = TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, "migration", "model-a", _repo.Source);

        var message = await BeginsAgain(room.Settings, host => host.RunTurnAsync(room.Settings));

        Assert.DoesNotContain(Heading, message);
        Assert.DoesNotContain(Words, message);
    }
}
