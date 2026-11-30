using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Layout;

namespace Salon.UI.Tests;

/// <summary>The size of the agent's context and the time its turn has run, beside the conversation in the bar's panel.</summary>
public class TurnFiguresTests : BunitContext
{
    private static readonly DateTimeOffset Began = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    /// <summary>A clock the test sets, which ticks only when the test says.</summary>
    private sealed class Clock : IPageClock
    {
        private readonly List<Action> _ticks = [];

        public DateTimeOffset Now { get; set; } = Began;

        public int Ticking => _ticks.Count;

        public IDisposable Every(TimeSpan period, Action tick)
        {
            _ticks.Add(tick);
            return new Stop(() => _ticks.Remove(tick));
        }

        public void Pass(TimeSpan span)
        {
            Now += span;
            foreach (var tick in _ticks.ToList())
            {
                tick();
            }
        }

        private sealed class Stop(Action stop) : IDisposable
        {
            public void Dispose() => stop();
        }
    }

    private sealed class Feed : IWorldFeed
    {
        public event Action? Changed;

        public WorldView World { get; set; } = WorldView.Empty;
        public string? Notice => null;
        public Dictionary<string, Conversation> Conversations { get; } = [];

        public DeskDetail? Desk(string nodeId) => null;
        public BoardDetail? Board(string nodeId) => null;
        public Conversation? Conversation(string id) => Conversations.GetValueOrDefault(id);

        public void Raise() => Changed?.Invoke();
    }

    private readonly Clock _clock = new();
    private readonly Feed _feed = new();
    private readonly WorldSession _session = new();

    private IRenderedComponent<CommandBar> Bar(WorldView world, string selected, IWorldFeed? feed = null)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        Services.AddSingleton(feed ?? _feed);
        Services.AddSingleton<ITaskCommands>(new FakeCommands());
        Services.AddSingleton(_session);
        Services.AddSingleton<IPageClock>(_clock);
        _feed.World = world;
        _session.Show(world);
        _session.Select(selected);
        return Render<CommandBar>();
    }

    private static string Text(IRenderedComponent<CommandBar> cut, string css) => cut.Find($".bar-panel .turn-figures {css}").TextContent;

    public static TheoryData<string, NodeKind> Agents() => new()
    {
        { "r/@desk", NodeKind.Desk },
        { "r/@plan/TST-PL-1", NodeKind.Plan },
        { "r/t1/a", NodeKind.Agent },
    };

    private static WorldView Only(string id, NodeKind kind) => new(
        [
            BarWorld.Node("r", NodeKind.Repository, null),
            BarWorld.Node(id, kind, "r", talk: true),
        ],
        []);

    [Theory]
    [MemberData(nameof(Agents))]
    public void The_context_and_the_running_time_are_shown_and_the_time_moves_with_the_clock(string id, NodeKind kind)
    {
        _feed.Conversations[id] = new Conversation([]) { Answering = true, ContextTokens = 45_678, TurnSince = Began };
        _clock.Now = Began.AddSeconds(5);

        var cut = Bar(Only(id, kind), id);

        Assert.Equal("Context 45,678 tokens", Text(cut, ".context"));
        Assert.Equal("Running 5s", Text(cut, ".running"));

        // Only the clock moves: the feed says nothing.
        _clock.Pass(TimeSpan.FromSeconds(80));

        cut.WaitForAssertion(() => Assert.Equal("Running 1m 25s", Text(cut, ".running")));
    }

    [Theory]
    [MemberData(nameof(Agents))]
    public void Neither_is_shown_where_there_is_no_turn(string id, NodeKind kind)
    {
        _feed.Conversations[id] = new Conversation([new ConversationItem("m1", new WorldMessage("you", "hello", Began, true))]);

        var cut = Bar(Only(id, kind), id);

        Assert.Contains("hello", cut.Find(".bar-panel").TextContent);
        Assert.Empty(cut.FindAll(".turn-figures"));
        Assert.Equal(0, _clock.Ticking);
    }

    [Fact]
    public void When_the_turn_ends_the_running_time_goes_the_context_stays_and_the_clock_is_let_go()
    {
        const string Id = "r/@desk";
        _feed.Conversations[Id] = new Conversation([]) { Answering = true, TurnSince = Began };
        var cut = Bar(Only(Id, NodeKind.Desk), Id);
        Assert.Empty(cut.FindAll(".turn-figures .context"));
        Assert.Equal(1, _clock.Ticking);

        _feed.Conversations[Id] = new Conversation([]) { ContextTokens = 900 };
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.Equal("Context 900 tokens", Text(cut, ".context")));
        Assert.Empty(cut.FindAll(".turn-figures .running"));
        Assert.Equal(0, _clock.Ticking);
    }

    [Fact]
    public void A_clock_behind_the_turns_start_shows_no_negative_time()
    {
        const string Id = "r/@desk";
        _feed.Conversations[Id] = new Conversation([]) { TurnSince = Began.AddSeconds(30) };

        var cut = Bar(Only(Id, NodeKind.Desk), Id);

        Assert.Equal("Running under 1s", Text(cut, ".running"));
    }

    [Fact]
    public void A_made_up_tasks_agent_shows_both_while_its_step_runs()
    {
        var world = Scenes.Load("questions")!;
        var agent = world.World.Nodes.First(n => n.Kind == NodeKind.Agent && n.MayBeTalkedTo).Id;
        var conversation = world.Conversation(agent)!;
        Assert.NotNull(conversation.ContextTokens);
        Assert.NotNull(conversation.TurnSince);

        _clock.Now = conversation.TurnSince.Value.AddSeconds(7);
        var cut = Bar(world.World, agent, world);

        Assert.StartsWith("Context ", Text(cut, ".context"));
        Assert.Equal("Running 7s", Text(cut, ".running"));
    }

    [Fact]
    public async Task A_made_up_desk_has_no_figures_until_it_is_spoken_to()
    {
        var world = Scenes.Load("three-repositories")!;
        var desk = WorldView.DeskNodeId("demo");
        var before = world.Conversation(desk)!;
        Assert.Equal((null, null), (before.ContextTokens, before.TurnSince));

        await world.SendAsync(desk, "hello");
        var under = world.Conversation(desk)!;
        Assert.Equal((null, (DateTimeOffset?)world.Moment), (under.ContextTokens, under.TurnSince));

        world.Advance(Began);
        world.Advance(Began.AddSeconds(10));
        var after = world.Conversation(desk)!;
        Assert.NotNull(after.ContextTokens);
        Assert.Null(after.TurnSince);
    }
}
