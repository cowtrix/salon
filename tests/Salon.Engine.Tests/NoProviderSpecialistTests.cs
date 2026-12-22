using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

/// <summary>A Specialist of a repository whose salon.json names no provider.</summary>
public sealed class NoProviderSpecialistTests : IDisposable
{
    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Provider = null,
        Scopes = new Dictionary<string, ScopeConfig> { ["manual"] = new() { Paths = ["docs/salon/manual/**"] } },
    });
    private readonly TempFolder _data = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    [Fact]
    public async Task A_Specialists_turn_is_refused_with_advice_and_what_the_person_said_is_kept()
    {
        _repo.Write("docs/salon/specialists/writer.json", """
            { "name": "writer", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "manual",
              "workflows": ["docs"], "sources": [], "cap": 800 }
            """);
        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, "writer", activations.Look(repository, "writer").Difference!).Refusal);
        var room = TestEngine.SpecialistRoom(_data.Path, "atlas", _repo.Root, "writer", "model-a", _repo.Source);
        var provider = new FakeProvider(new FakeScript());
        var host = TestEngine.Conversations(provider);
        host.Say(room.Settings, ConversationState.Human, "hello there");

        // `salon specialist` is told the refusal and records none; the server's turn records it.
        var held = await room.TakeTurnAsync(host);
        await room.RunTurnAsync(host);

        var state = ConversationHost.Read(room.Settings.Directory);
        var log = new EventStore(Path.Combine(room.Settings.Directory, ConversationHost.LogFile)).ReadAll();
        var problem = Assert.Single(log.OfType<TurnRefused>()).Problem;
        foreach (var text in new[] { held!, problem })
        {
            Assert.Contains("\"provider\"", text);
            Assert.Contains("claude-code", text);
            Assert.Contains("fake", text);
        }

        Assert.DoesNotContain(log, e => e is TurnStarted);
        Assert.Empty(provider.Turns);
        Assert.Contains((ConversationState.Human, "hello there"), state.Lines.Select(l => (l.From, l.Text)));
        Assert.Equal(problem, state.LastProblem);
    }
}
