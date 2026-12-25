using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

/// <summary>When a session the provider no longer keeps is given up for a new one.</summary>
public sealed class RenewedSessionTests : IDisposable
{
    private const string Key = "atlas";
    private const string Earlier = "Keep the old scheduler.";
    private const string Unanswered = "Where are we?";
    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();
    private readonly Clock _clock = new();

    public RenewedSessionTests() => Settings = new ConversationSettings(_data.Path, _data.Path, "model-a", "You are the desk.") { RenewFrom = 40_000 };

    private ConversationSettings Settings { get; }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    private IReadOnlyList<TaskEvent> Log(ConversationSettings settings) => new EventStore(Path.Combine(settings.Directory, ConversationHost.LogFile)).ReadAll();

    private static Talk.Scripted Large(TimeSpan? keptFor) =>
        new(_ => Talk.Events(new AgentText("ok"), new AgentUsage(10, 1, SessionTokens: 50_000, KeptFor: keptFor), new AgentFinished("", true)));

    private async Task Say(ConversationHost host, string text)
    {
        host.Say(Settings, ConversationState.Human, text);
        Assert.True(await host.RunTurnAsync(Settings));
    }

    /// <summary>The settings of the role's own room, and how that room gives a turn.</summary>
    private (ConversationSettings Settings, Func<ConversationHost, Task<bool>> Turn) Room(ConversationRole role)
    {
        if (role == ConversationRole.Owner)
        {
            var plan = new Address("TST", "PL", 1);
            const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
            _repo.ConfigureUserName("test");
            _repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
            _repo.CommitPath(document, "A plan");
            PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
            var owner = TestEngine.OwnerRoom(_data.Path, Key, _repo.Root, plan, "model-a", _repo.Source);
            return (owner.Settings, host => owner.RunTurnAsync(host));
        }

        if (role == ConversationRole.Desk)
        {
            var desk = TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["direct"], "model-a", _repo.Source);
            return (desk.Settings, host => host.RunTurnAsync(desk.Settings));
        }

        _repo.Write("docs/salon/specialists/migration.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, "migration", activations.Look(repository, "migration").Difference!).Refusal);
        var specialist = TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, "migration", "model-a", _repo.Source);
        return (specialist.Settings, host => host.RunTurnAsync(specialist.Settings));
    }

    [Theory]
    [InlineData(ConversationRole.Owner, 40_000, 3601, true)]
    [InlineData(ConversationRole.Desk, 40_000, 3601, true)]
    [InlineData(ConversationRole.Owner, 39_999, 36_000, false)]
    [InlineData(ConversationRole.Desk, 40_000, 3600, false)]
    [InlineData(ConversationRole.Specialist, 200_000, 36_000, false)]
    public async Task An_owners_or_a_Desks_large_session_unused_longer_than_it_is_kept_is_given_up_and_no_other(
        ConversationRole role, long size, int seconds, bool renewed)
    {
        var (settings, turn) = Room(role);
        var provider = new FakeProvider(new FakeScript { Sessions = _sessions.Path, Replies = [new() { SessionTokens = size, KeptFor = Hour }] });
        var host = TestEngine.Conversations(provider, _clock);
        host.Say(settings, ConversationState.Human, Earlier);
        Assert.True(await turn(host));

        _clock.Now += TimeSpan.FromSeconds(seconds);
        host.Say(settings, ConversationState.Human, Unanswered);
        Assert.True(await turn(host));

        var (first, second) = (provider.Turns[0], provider.Turns[1]);
        Assert.Equal(renewed, second.First);
        Assert.Equal(renewed, first.SessionId != second.SessionId);
        Assert.Contains(Unanswered, second.Message);
        Assert.Equal(renewed, second.Message.Contains(Earlier, StringComparison.Ordinal));
        (string, bool)[] givenUp = renewed ? [(first.SessionId!, true)] : [];
        Assert.Equal(givenUp, Log(settings).OfType<SessionLost>().Select(l => (l.SessionId, l.ForAge)));
    }

    [Fact]
    public async Task A_session_is_continued_where_the_provider_gave_no_time()
    {
        var provider = Large(keptFor: null);
        var host = TestEngine.Conversations(provider, _clock);
        await Say(host, Earlier);

        _clock.Now += TimeSpan.FromDays(10);
        await Say(host, Unanswered);

        Assert.False(provider.Turns[1].First);
    }

    [Fact]
    public async Task A_turn_that_gives_no_time_leaves_the_sessions_earlier_one()
    {
        var turns = 0;
        var provider = new Talk.Scripted(_ => Talk.Events(new AgentUsage(10, 1, SessionTokens: 50_000, KeptFor: ++turns == 1 ? Hour : null), new AgentFinished("", true)));
        var host = TestEngine.Conversations(provider, _clock);
        await Say(host, Earlier);
        _clock.Now += TimeSpan.FromMinutes(10);
        await Say(host, "And?");

        _clock.Now += TimeSpan.FromMinutes(61);
        await Say(host, Unanswered);

        Assert.True(provider.Turns[2].First);
    }

    [Fact]
    public async Task A_new_session_does_not_take_the_time_of_the_one_before_it()
    {
        var turns = 0;
        var provider = new Talk.Scripted(_ => ++turns switch
        {
            1 => Talk.Events(new AgentUsage(10, 1, SessionTokens: 50_000, KeptFor: Hour), new AgentFinished("", true)),
            2 => Talk.Events(new AgentSessionLost(), new AgentFinished("lost", false)),
            _ => Talk.Events(new AgentUsage(10, 1, SessionTokens: 50_000), new AgentFinished("", true)),
        });
        var host = TestEngine.Conversations(provider, _clock);
        await Say(host, Earlier);
        _clock.Now += TimeSpan.FromMinutes(10);
        await Say(host, "And?");

        _clock.Now += TimeSpan.FromHours(2);
        await Say(host, Unanswered);

        Assert.False(provider.Turns[^1].First);
    }

    // The turn that was cut off began 30 minutes after the one before it, and last said something 10 minutes later.
    [Theory]
    [InlineData(120, false, true)]
    [InlineData(120, true, true)]
    [InlineData(95, false, false)]
    public async Task A_cut_off_turns_session_was_last_used_by_what_the_turn_recorded_and_not_when_it_is_closed(int minutes, bool cut, bool renewed)
    {
        var provider = Large(Hour);
        var host = TestEngine.Conversations(provider, _clock);
        var start = _clock.Now;
        await Say(host, Earlier);
        var session = ConversationHost.Read(Settings.Directory).SessionId!;

        _clock.Now = start + TimeSpan.FromMinutes(30);
        var asked = host.Say(Settings, ConversationState.Human, Unanswered);
        var store = new EventStore(Path.Combine(Settings.Directory, ConversationHost.LogFile));
        store.Append(new TurnStarted { Turn = 2, SessionId = session, Fresh = false, UpTo = asked, Seq = asked + 1, At = _clock.Now });
        store.Append(new Said { From = ConversationState.Agent, Text = "Looking.", Seq = asked + 2, At = start + TimeSpan.FromMinutes(40) });

        _clock.Now = start + TimeSpan.FromMinutes(minutes);
        if (cut)
        {
            Assert.True(host.Cut(Settings.Directory));
        }

        // A line said after the cut is no sign that the session was used.
        await Say(host, "Still there?");

        Assert.Equal(renewed, provider.Turns[^1].First);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
