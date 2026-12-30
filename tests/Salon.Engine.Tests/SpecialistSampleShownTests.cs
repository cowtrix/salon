using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>The last sample as the page is given it. Each read builds its services anew, as after a restart.</summary>
public sealed class SpecialistSampleShownTests : IDisposable
{
    private const string Name = "writer";
    private const string Key = "atlas";

    private readonly SimulatedTestRepo _repo = new(DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] } },
        // A weight that leaves fractions, so that rounding each turn by itself gives another sum than rounding the whole.
        Weights = new Dictionary<string, double> { ["cheap"] = 0.3 },
    });

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();
    private readonly HandTime _time = new() { From = DateTimeOffset.UtcNow };
    private int _plans;

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    private IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private SpecialistEvents Events => new(_data.Path, TestEngine.Of<LandedWork>(_repo.Source, null));

    private void Commit(string message, string path, string content)
    {
        _repo.Write(path, content);
        _repo.Commit(message);
    }

    private void Activate(bool samples)
    {
        var asked = samples ? "\"samples\": { \"everyHours\": 24 }," : "";
        Commit("define", "docs/salon/specialists/writer.json", $$"""
            { "name": "writer", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "code",
              "workflows": ["direct"], "cap": 1000000, {{asked}}
              "listeners": [ { "name": "watched", "paths": ["src/watched/**"] } ] }
            """);
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Repository, Name, activations.Look(Repository, Name).Difference!).Refusal);
    }

    private SpecialistPicture Shown() =>
        TestEngine.Of<SpecialistPictures>(_repo.Source).Read(_data.Path, Key, _repo.Root).Single(p => p.Name == Name);

    /// <summary>Lands a new file and has a server's round draw it, a day later.</summary>
    private void Draw()
    {
        var news = TestEngine.OwnerNews(_data.Path, Key, _repo.Root, _repo.Source, _time, new Random(1));
        news.SpecialistTurnsDue();
        _time.Advance(TimeSpan.FromMinutes(1));
        var from = _repo.Head();
        Commit("land", "src/landed/one.txt", "one");
        new PlanLog(_repo.Root, new Address("TST", "PL", ++_plans)).Append(
            _time, _ => new LandingMerged { Gate = "a", Commit = _repo.Head(), From = from });
        _time.Advance(TimeSpan.FromHours(24));
        news.SpecialistTurnsDue();
    }

    private async Task Turn(long tokens, bool succeeds = true)
    {
        var provider = new FakeProvider(new FakeScript
        {
            Sessions = _sessions.Path,
            Replies = [new FakeReply { Say = "done", InputTokens = tokens, Succeeded = succeeds }],
        });
        var room = TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source);
        Assert.Null(await room.TakeTurnAsync(TestEngine.Conversations(provider), retry: true));
    }

    [Fact]
    public async Task The_cost_counts_every_try_at_the_sample_and_no_turn_on_another_batch()
    {
        Activate(samples: true);
        // The turn the activation gives, which is on no sample.
        await Turn(5000);
        Assert.Null(Shown().Sampling!.Last);
        Draw();

        var drawn = Shown().Sampling!.Last!;
        Assert.Null(drawn.Cost);

        await Turn(101, succeeds: false);
        Assert.Equal(31, Shown().Sampling!.Last!.Cost);

        await Turn(207);
        Commit("watched", "src/watched/a.txt", "a\n");
        await Turn(1000);
        // The turn above was given on a batch of its own, or it would prove nothing.
        Assert.Equal(3, Events.Read(Repository, Name).Record!.Inbox!.LastBatch);

        // 0.3 of 101 and 207, rounded up once.
        Assert.Equal(drawn with { Cost = 93 }, Shown().Sampling!.Last);
    }

    [Fact]
    public void A_pick_no_turn_has_been_given_on_is_shown_with_no_cost()
    {
        Activate(samples: true);
        Draw();

        var sample = Shown().Sampling!.Last!;

        var picked = Events.Read(Repository, Name).Record!.Inbox!.LastSample!;
        Assert.Equal((picked.At, picked.Address, picked.Title, (long?)null), (sample.At, sample.Address, sample.Title, sample.Cost));
    }

    [Fact]
    public async Task A_log_with_a_line_that_cannot_be_read_gives_no_cost()
    {
        Activate(samples: true);
        Draw();
        await Turn(101);
        var whole = Shown().Sampling!.Last!;
        Assert.Equal(31, whole.Cost);

        // What follows the line is not read, so a sum over the rest may be short.
        var log = Path.Combine(SpecialistRoom.Folder(_data.Path, Key, Name), ConversationHost.LogFile);
        File.AppendAllText(log, "not an event\n");

        Assert.Equal(whole with { Cost = null }, Shown().Sampling!.Last);
    }

    [Fact]
    public void A_specialist_without_samples_has_no_line()
    {
        Activate(samples: false);

        Assert.Null(Shown().Sampling);
    }
}
