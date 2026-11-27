using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public sealed class ConversationRefusalTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);

    public ConversationRefusalTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "work"));
        Settings = new ConversationSettings(Path.Combine(_root, "conversation"), Path.Combine(_root, "work"), "model-a", "You are the desk.");
    }

    private ConversationSettings Settings { get; }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_root, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private FakeProvider Fake() => new(new FakeScript { Sessions = Path.Combine(_root, "sessions") });

    private IReadOnlyList<TaskEvent> Log() => new EventStore(Path.Combine(Settings.Directory, ConversationHost.LogFile)).ReadAll();

    [Fact]
    public async Task When_something_was_asked_and_a_refusal_is_given_no_turn_is_run_and_the_refusal_is_recorded()
    {
        var provider = Fake();
        var host = new ConversationHost(provider);
        host.Say(Settings, ConversationState.Human, "hello");
        var first = false;

        var ran = await host.RunTurnAsync(Settings, first: () => first = true, refusal: () => "why");

        Assert.False(ran);
        Assert.False(first);
        Assert.Empty(provider.Turns);
        Assert.Equal(["Said", "TurnRefused"], Log().Select(e => e.GetType().Name));
        Assert.Equal("why", Assert.Single(Log().OfType<TurnRefused>()).Problem);
        var state = ConversationHost.Read(Settings.Directory);
        Assert.Equal("why", state.LastProblem);
        Assert.True(state.Asked);
        Assert.Equal(["hello"], state.Pending.Select(l => l.Text));
    }

    [Fact]
    public async Task A_refused_turn_is_given_once_the_refusal_is_lifted()
    {
        var provider = Fake();
        var host = new ConversationHost(provider);
        host.Say(Settings, ConversationState.Human, "hello");
        await host.RunTurnAsync(Settings, refusal: () => "why");

        var ran = await host.RunTurnAsync(Settings, refusal: () => null);

        Assert.True(ran);
        Assert.Single(provider.Turns);
        Assert.Empty(ConversationHost.Read(Settings.Directory).Pending);
    }

    [Fact]
    public async Task When_nothing_was_asked_the_refusal_is_not_consulted()
    {
        var provider = Fake();
        var host = new ConversationHost(provider);
        var asked = 0;

        var nothing = await host.RunTurnAsync(Settings, refusal: () => { asked++; return "why"; });
        host.Say(Settings, ConversationState.Salon, "the build is red");
        var onlySalon = await host.RunTurnAsync(Settings, refusal: () => { asked++; return "why"; });

        Assert.False(nothing);
        Assert.False(onlySalon);
        Assert.Equal(0, asked);
        Assert.Empty(Log().OfType<TurnRefused>());
    }

    [Fact]
    public async Task A_refusal_that_returns_null_lets_the_turn_run_as_before()
    {
        var provider = Fake();
        var host = new ConversationHost(provider);
        host.Say(Settings, ConversationState.Human, "hello");

        var ran = await host.RunTurnAsync(Settings, refusal: () => null);

        Assert.True(ran);
        Assert.Single(provider.Turns);
        Assert.Empty(Log().OfType<TurnRefused>());
        Assert.Single(Log().OfType<TurnFinished>());
    }

    [Fact]
    public void A_refused_turn_cannot_be_recorded_from_outside()
    {
        var host = new ConversationHost(Fake());

        Assert.Throws<ArgumentException>(() => host.Record(Settings, new TurnRefused { Problem = "x" }));
        Assert.Empty(Log());
    }

    [Fact]
    public async Task A_turn_records_the_provider_name_and_the_settings_model_and_its_usage_is_spent_on_them()
    {
        var provider = new FakeProvider(new FakeScript
        {
            Sessions = Path.Combine(_root, "sessions"),
            Replies = [new FakeReply { When = "", Say = "ok", InputTokens = 12, OutputTokens = 3 }],
        });
        var host = new ConversationHost(provider);
        host.Say(Settings, ConversationState.Human, "hello");

        await host.RunTurnAsync(Settings);

        var started = Assert.Single(Log().OfType<TurnStarted>());
        Assert.Equal(("fake", "model-a"), (started.Provider, started.Model));
        var spent = Assert.Single(ConversationHost.Read(Settings.Directory).Spending);
        Assert.Equal(("fake", "model-a", 15L), (spent.Provider, spent.Model, spent.Tokens));
    }
}
