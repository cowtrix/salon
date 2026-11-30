using System.Web;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Pages;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

/// <summary>The script runtime of a page: it records what the plane's module is asked and can hold the import back.</summary>
public sealed class FakeScript : IJSRuntime
{
    private readonly TaskCompletionSource _gate = new();

    public FakeScript(bool open = true)
    {
        if (open)
        {
            _gate.SetResult();
        }
    }

    public List<string> Imports { get; } = [];

    public Dictionary<string, string> Stored { get; } = [];

    public List<string> Writes { get; } = [];

    public bool StorageThrows { get; set; }

    public TaskCompletionSource? StorageGate { get; set; }

    public List<(string Name, object?[] Arguments)> Calls { get; } = [];

    public void Open() => _gate.TrySetResult();

    /// <summary>What the page itself asked the runtime for, other than an import or storage: a focus, for one.</summary>
    public List<(string Name, object?[] Arguments)> Direct { get; } = [];

    public IEnumerable<object?[]> Of(string name) => Calls.Where(c => c.Name == name).Select(c => c.Arguments);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => InvokeAsync<TValue>(identifier, CancellationToken.None, args);

    public async ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (identifier.StartsWith("localStorage.", StringComparison.Ordinal))
        {
            if (StorageGate is not null)
            {
                await StorageGate.Task;
            }

            if (StorageThrows)
            {
                throw new JSException("storage is refused");
            }

            if (identifier == "localStorage.setItem")
            {
                Stored[(string)args![0]!] = (string)args[1]!;
                Writes.Add((string)args[1]!);
                return default!;
            }

            return Stored.TryGetValue((string)args![0]!, out var value) ? (TValue)(object)value : default!;
        }

        if (identifier != "import")
        {
            Direct.Add((identifier, args ?? []));
            return default!;
        }

        Imports.Add((string)args![0]!);
        await _gate.Task;
        return (TValue)(object)new Module(this);
    }

    private sealed class Module(FakeScript owner) : IJSObjectReference
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            lock (owner.Calls)
            {
                owner.Calls.Add((identifier, args ?? []));
            }

            return default;
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);

        public ValueTask DisposeAsync() => default;
    }
}

/// <summary>A feed that counts who listens, over another.</summary>
public sealed class CountingFeed(IWorldFeed inner) : IWorldFeed
{
    private Action? _changed;

    public int Listeners => _changed?.GetInvocationList().Length ?? 0;

    public WorldView World => inner.World;

    public string? Notice => inner.Notice;

    public DeskDetail? Desk(string nodeId) => inner.Desk(nodeId);

    public BoardDetail? Board(string nodeId) => inner.Board(nodeId);

    public Conversation? Conversation(string id) => inner.Conversation(id);

    public event Action? Changed
    {
        add
        {
            _changed += value;
            inner.Changed += value;
        }
        remove
        {
            _changed -= value;
            inner.Changed -= value;
        }
    }
}

/// <summary>A feed that holds a conversation for every id, so that what is shown can only be what a page chooses to show.</summary>
public sealed class TalkativeFeed(IWorldFeed inner) : IWorldFeed
{
    public WorldView World => inner.World;

    public string? Notice => inner.Notice;

    public DeskDetail? Desk(string nodeId) => inner.Desk(nodeId);

    public BoardDetail? Board(string nodeId) => inner.Board(nodeId);

    public Conversation? Conversation(string id) => new([new ConversationItem("m1", new WorldMessage("someone", "hello", DateTimeOffset.UnixEpoch))]);

    public event Action? Changed
    {
        add => inner.Changed += value;
        remove => inner.Changed -= value;
    }
}

public abstract class PlaneContext : BunitContext
{
    protected const string ModulePath = "./_content/Salon.UI/plane.js";

    protected PlaneContext(bool importOpen = true)
    {
        Script = new FakeScript(importOpen);
        Services.AddSingleton<IJSRuntime>(Script);
        Services.AddSingleton(Session);
    }

    public FakeScript Script { get; }

    public WorldSession Session { get; } = new();

    public MockWorld World { get; private set; } = default!;

    protected MockWorld Open(string scene, Func<MockWorld, IWorldFeed>? feed = null, bool show = true)
    {
        World = Scenes.Load(scene)!;
        Services.AddSingleton<ITaskFeed>(World);
        Services.AddSingleton(feed?.Invoke(World) ?? World);
        if (show)
        {
            Session.Show(World.World);
        }

        return World;
    }

    protected IRenderedComponent<SkinPlane> RenderPlane(Action<string>? drawn = null) =>
        Render<SkinPlane>(p =>
        {
            p.Add(x => x.World, World.World).Add(x => x.Session, Session);
            if (drawn is not null)
            {
                p.Add(x => x.OnMarkDrawn, drawn);
            }
        });

    protected IRenderedComponent<PlanePage> RenderPage() => Render<PlanePage>();

    protected IRenderedComponent<TasksPage> RenderList() => Render<TasksPage>();

    protected IRenderedComponent<RepositoryPage> RenderRepository(string key) => Render<RepositoryPage>(p => p.Add(x => x.Repository, key));

    /// <summary>The host offers commands: the made-up world itself unless others are given.</summary>
    protected void WithCommands(ITaskCommands? commands = null) => Services.AddSingleton<ITaskCommands>(commands ?? World);

    /// <summary>The module reports a view of 1000 by 1000 about a point, at a zoom.</summary>
    protected static Task Settle(IRenderedComponent<SkinPlane> cut, double zoom, double x, double y) =>
        cut.InvokeAsync(() => cut.Instance.ViewSettled(x - 500, y - 500, 1000, 1000, zoom));

    protected static Task Settle(IRenderedComponent<SkinPlane> cut, double zoom, string repository)
    {
        var box = cut.Instance.Layout.RegionOf(repository)!.Box;
        return Settle(cut, zoom, box.CentreX, box.CentreY);
    }

    /// <summary>A view that holds the whole plane.</summary>
    protected static Task SettleOver(IRenderedComponent<SkinPlane> cut, double zoom)
    {
        var bounds = cut.Instance.Layout.Bounds;
        return cut.InvokeAsync(() => cut.Instance.ViewSettled(bounds.X, bounds.Y, bounds.Width, bounds.Height, zoom));
    }

    /// <summary>Every task of the world opened, so that its parts have marks.</summary>
    protected void OpenEveryTask()
    {
        foreach (var task in World.World.Nodes.Where(n => n.Kind == NodeKind.Task))
        {
            Session.Open(task.Id);
        }
    }

    protected static string NodeId(AngleSharp.Dom.IElement mark) => mark.GetAttribute("id")!["mark:".Length..];

    protected static Dictionary<string, AngleSharp.Dom.IElement> Marks(IRenderedComponent<SkinPlane> cut) => cut.FindAll(".mark").ToDictionary(NodeId);

    protected static Dictionary<string, AngleSharp.Dom.IElement> Marks(IRenderedComponent<PlanePage> cut) => cut.FindAll(".mark").ToDictionary(NodeId);

    protected static string Kind(AngleSharp.Dom.IElement mark) => mark.ClassList.ElementAt(1);

    protected static string At(Mark place) => $"translate({PlaneIcons.N(place.X)}px, {PlaneIcons.N(place.Y)}px)";

    /// <summary>A task of the scene that stands at its gate.</summary>
    protected WorldNode AtGate() =>
        World.World.Find(WorldView.TaskNodeId(World.Tasks.First(t => t.Outcome == TaskOutcome.AwaitingGate).Repository, World.Tasks.First(t => t.Outcome == TaskOutcome.AwaitingGate).TaskId))!;

    protected static WorldNode FirstOf(WorldView world, NodeKind kind, Func<WorldNode, bool>? where = null) =>
        world.Nodes.First(n => n.Kind == kind && (where?.Invoke(n) ?? true));
}

public class PlaneWithAPlanTests : PlaneContext
{
    [Fact]
    public async Task A_world_that_holds_a_plan_with_a_task_beneath_a_step_is_drawn_without_failing()
    {
        Open("quiet-task", show: false);
        var running = Samples.Running() with { Repository = "a" };
        var plan = new PlanView
        {
            Address = new Address("TST", "PL", 1),
            Title = "A plan",
            Runs = true,
            Steps =
            [
                new PlanStepView { Letter = "a", Text = "One.", State = PlanStepState.Running, TaskIds = [running.TaskId] },
                new PlanStepView { Letter = "b", Text = "Two.", State = PlanStepState.AtGate, Gate = true },
            ],
        };
        var world = WorldView.Of([new("a")], [running, Samples.AtGate() with { Repository = "a" }], [new RepositoryPlan("a", plan)]);
        Session.Show(world);

        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        await Settle(cut, 1, "a");

        Assert.Single(cut.FindAll(".mark.desk"));
        Assert.NotNull(cut.Instance.Layout.RegionOf("a"));
        Assert.Equal("", PlaneIcons.Kind(world.Nodes.First(n => n.Kind == NodeKind.Plan)));
        Assert.Equal("", PlaneIcons.Kind(world.Nodes.First(n => n.Kind == NodeKind.PlanStep)));
    }
}

public class PlaneDrawingTests : PlaneContext
{
    public static TheoryData<string, string[]> Scenes_and_what_they_draw() => new()
    {
        { "swarm", ["desk", "task", "agent", "check", "gate", "board"] },
        { "three-repositories", ["desk", "task", "agent", "check", "gate"] },
    };

    [Theory]
    [MemberData(nameof(Scenes_and_what_they_draw))]
    public async Task The_near_view_has_each_node_that_has_a_place_at_the_place_the_layout_gives_it(string scene, string[] kinds)
    {
        var mock = Open(scene);
        OpenEveryTask();
        var world = mock.World;
        var cut = RenderPlane();
        await Settle(cut, 1, mock.Repositories[0].Key);
        var layout = cut.Instance.Layout;

        var expected = world.Nodes
            .Where(n => layout.Find(n.Id) is { } placed && (!placed.Over || n.Kind != NodeKind.Attempt) && !(n.Kind == NodeKind.Repository && world.Find(WorldView.DeskNodeId(n.Id)) is not null))
            .Select(n => n.Id).Order(StringComparer.Ordinal).ToList();
        var marks = Marks(cut);

        Assert.Equal(expected, marks.Keys.Order(StringComparer.Ordinal));
        Assert.All(marks, pair => Assert.Contains(At(layout.Find(pair.Key)!), pair.Value.GetAttribute("style")));
        Assert.Equal(mock.Repositories.Select(r => r.Key), cut.FindAll(".region").Select(r => r.GetAttribute("data-repository")));
        Assert.Subset(marks.Values.Select(Kind).ToHashSet(), kinds.ToHashSet());
        var drawnLinks = world.Links.Count(l => marks.ContainsKey(l.From) && marks.ContainsKey(l.To));
        Assert.Equal(drawnLinks, cut.FindAll("path.link").Count);
        var drawn = world.Links.Where(l => marks.ContainsKey(l.From) && marks.ContainsKey(l.To)).ToList();
        Assert.Equal(
            drawn.Select(l => $"{l.Kind} {l.State}".ToLowerInvariant()).Order(),
            cut.FindAll("path.link").Select(p => string.Join(' ', p.ClassList.Skip(1).Take(2))).Order());
    }

    [Fact]
    public async Task The_swarm_draws_links_between_its_agents()
    {
        Open("swarm");
        OpenEveryTask();
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");

        Assert.NotEmpty(cut.FindAll("path.link"));
        Assert.All(cut.FindAll("path.link"), p => Assert.Equal("url(#plane-arrow)", p.GetAttribute("marker-end")));
    }

    [Fact]
    public void A_number_is_written_the_same_on_every_machine()
    {
        var comma = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
        comma.NumberFormat.NumberDecimalSeparator = ",";
        var previous = Thread.CurrentThread.CurrentCulture;
        Thread.CurrentThread.CurrentCulture = comma;
        try
        {
            Assert.Equal("1234.5", PlaneIcons.N(1234.5));
            Assert.Equal("0.25", PlaneIcons.N(0.2499));
            Assert.Equal("-3", PlaneIcons.N(-3.001));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = previous;
        }
    }
}
