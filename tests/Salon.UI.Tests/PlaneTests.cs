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
    private WorldNode Plan(bool live) => World.World.Nodes.First(n => n.Kind == NodeKind.Plan && n.Live == live);

    private List<WorldNode> Beneath(WorldNode plan) =>
        [.. World.World.Children(plan.Id).SelectMany(step => World.World.Children(step.Id).Prepend(step))];

    [Fact]
    public async Task A_plan_that_runs_is_drawn_with_its_steps_and_each_task_of_a_step()
    {
        Open("plans");
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");
        var marks = Marks(cut);
        var plan = Plan(live: true);
        var beneath = Beneath(plan);

        Assert.Equal("plan", Kind(marks[plan.Id]));
        Assert.Contains(beneath, n => n.Kind == NodeKind.Task && n.Live);
        Assert.Contains(beneath, n => n.Kind == NodeKind.Task && !n.Live);
        Assert.Equal(8, beneath.Count(n => n.Kind == NodeKind.PlanStep));
        Assert.All(beneath, node => Assert.Contains(node.Id, marks.Keys));
        Assert.All(beneath.Append(plan), node => Assert.Single(cut.FindAll("path.spoke"), p => p.GetAttribute("data-of") == node.Id));
        Assert.Contains(plan.Address!, marks[plan.Id].TextContent);
        Assert.All(beneath.Where(n => n.Kind == NodeKind.PlanStep && !n.Marks.Contains("gate")), step => Assert.Equal(step.Letter, marks[step.Id].QuerySelector(".letter")!.TextContent));
    }

    [Fact]
    public async Task A_plan_is_a_square_and_a_task_a_circle_and_a_steps_letter_is_not_drawn_as_an_icon()
    {
        Open("plans");
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");
        var marks = Marks(cut);

        Assert.All(marks.Values.Where(m => Kind(m) == "plan"), m => Assert.Equal("rect", m.QuerySelector(".body")!.LocalName));
        Assert.All(marks.Values.Where(m => Kind(m) == "task"), m => Assert.Equal("circle", m.QuerySelector(".body")!.LocalName));
        Assert.All(marks.Values.SelectMany(m => m.QuerySelectorAll(".letter")), letter => Assert.DoesNotContain("icon", letter.ClassList));
    }

    [Fact]
    public async Task A_task_of_no_plan_and_a_task_of_a_plan_are_both_on_the_plane()
    {
        Open("plans");
        Session.Select(Plan(live: false).Id);
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");

        Assert.Equal(
            World.World.Nodes.Where(n => n.Kind == NodeKind.Task).Select(n => n.Id).Order(StringComparer.Ordinal),
            Marks(cut).Where(m => Kind(m.Value) == "task").Select(m => m.Key).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_plan_that_has_ended_is_small_and_shows_what_is_beneath_it_only_when_opened()
    {
        Open("plans");
        var plan = Plan(live: false);
        var beneath = Beneath(plan);
        var closed = PlaneLayout.Of(World.World);
        var opened = PlaneLayout.Of(World.World, id => id == plan.Id);

        Assert.Equal(PlaneLayout.FinishedRadius, closed.Find(plan.Id)!.R);
        Assert.NotEmpty(beneath);
        Assert.All(beneath, node => Assert.Null(closed.Find(node.Id)));
        Assert.All(beneath, node => Assert.True(opened.Find(node.Id)!.Over));
        Assert.All(closed.Marks, mark => Assert.Equal(mark, opened.Find(mark.Id)));
        Assert.Equal(closed.Regions, opened.Regions);
        Assert.All(beneath, node => Assert.True(opened.RegionOf("demo")!.Box.Holds(opened.Find(node.Id)!.X, opened.Find(node.Id)!.Y)));
    }

    [Fact]
    public void No_mark_of_a_plan_lies_on_another_mark()
    {
        Open("plans");
        var layout = PlaneLayout.Of(World.World, id => World.World.Find(id) is { Kind: NodeKind.Plan });
        var marks = layout.Marks.Where(m => World.World.Find(m.Id) is { Kind: not NodeKind.Repository }).ToList();

        Assert.All(marks, a => Assert.All(marks.Where(b => b != a && !(a.Over ^ b.Over)), b => Assert.True(Made.Apart(a, b) >= a.R + b.R - 0.05, $"{a.Id} lies on {b.Id}")));
    }

    /// <summary>A repository with a Desk, plans beneath it, each step with the tasks given, newest first, and loose tasks.</summary>
    private static WorldView Crowd(int running, int ended, int steps, bool[] stepTasksLive, int liveLoose, int finishedLoose, bool declinedWithLiveTask = false)
    {
        var nodes = new List<WorldNode>
        {
            new() { Id = "r", Kind = NodeKind.Repository, Label = "r", Repository = "r" },
            new() { Id = WorldView.DeskNodeId("r"), Kind = NodeKind.Desk, Label = "Desk", Parent = "r", Repository = "r" },
        };
        for (var p = 0; p < running + ended; p++)
        {
            var live = p < running;
            var plan = $"r/@plan/P{p:000}";
            nodes.Add(new WorldNode { Id = plan, Kind = NodeKind.Plan, Label = plan, Address = $"TST-PL-{p + 1}", Parent = WorldView.DeskNodeId("r"), Repository = "r", Live = live });
            for (var s = 0; s < steps; s++)
            {
                var step = $"{plan}/s{s:00}";
                nodes.Add(new WorldNode { Id = step, Kind = NodeKind.PlanStep, Label = $"s{s}", Letter = "a", Parent = plan, Repository = "r" });
                for (var t = 0; t < stepTasksLive.Length; t++)
                {
                    var name = $"P{p:000}s{s:00}t{t}";
                    var taskLive = (live && stepTasksLive[t]) || (declinedWithLiveTask && !live && p == running && s == 0 && t == 0);
                    nodes.Add(new WorldNode { Id = Made.TaskId("r", name), Kind = NodeKind.Task, Label = name, Parent = step, Repository = "r", TaskId = name, Live = taskLive });
                }
            }
        }

        for (var i = 0; i < liveLoose + finishedLoose; i++)
        {
            var name = $"loose{i:00}";
            nodes.Add(new WorldNode { Id = Made.TaskId("r", name), Kind = NodeKind.Task, Label = name, Parent = "r", Repository = "r", TaskId = name, Live = i < liveLoose, ChangedAt = Made.Clock.AddMinutes(-i) });
        }

        return new WorldView(nodes, []);
    }

    private static void AssertNoneOverlap(WorldView world, PlaneLayout layout)
    {
        var marks = layout.Marks.Where(m => world.Find(m.Id) is { Kind: not NodeKind.Repository } && !m.Over).ToList();
        for (var i = 0; i < marks.Count; i++)
        {
            for (var j = i + 1; j < marks.Count; j++)
            {
                Assert.True(Made.Apart(marks[i], marks[j]) >= marks[i].R + marks[j].R - 0.05, $"{marks[i].Id} lies on {marks[j].Id}");
            }
        }
    }

    [Theory]
    [InlineData(1, 0, 0, 0, 0)]
    [InlineData(1, 8, 2, 0, 0)]
    [InlineData(1, 24, 1, 3, 5)]
    [InlineData(2, 8, 2, 4, 25)]
    [InlineData(3, 5, 2, 9, 3)]
    public void Running_plans_their_steps_and_every_task_stand_clear_of_one_another(int running, int steps, int tasksOfAStep, int liveLoose, int finishedLoose)
    {
        // The newer task of each step is finished and the older still live, the widest a step can be.
        bool[] tasks = tasksOfAStep switch { 0 => [], 1 => [true], _ => [false, true] };
        var world = Crowd(running, 2, steps, tasks, liveLoose, finishedLoose);
        var layout = PlaneLayout.Of(world);

        AssertNoneOverlap(world, layout);
        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Task && (n.Live || n.Parent == "r") && n.Id.CompareTo(Made.TaskId("r", "loose20")) != 0), task =>
            Assert.True(layout.Find(task.Id) is not null || (!task.Live && task.Parent == "r"), $"{task.Id} has no mark"));
        var region = layout.RegionOf("r")!.Box;
        Assert.All(layout.Marks, m => Assert.True(Math.Sqrt(Math.Pow(m.X - region.CentreX, 2) + Math.Pow(m.Y - region.CentreY, 2)) + m.R <= (region.Width / 2) + 0.05, $"{m.Id} is outside the region"));
    }

    [Theory]
    [InlineData(0, 90, 2, 30)]
    [InlineData(5, 45, 2, 0)]
    [InlineData(9, 0, 6, 0)]
    public void However_many_plans_there_are_the_layout_is_made_and_live_tasks_have_marks(int running, int ended, int liveLoose, int finishedLoose)
    {
        var world = Crowd(running, ended, 8, [false, true], liveLoose, finishedLoose);
        var layout = PlaneLayout.Of(world);

        Assert.All(world.Nodes.Where(n => n is { Kind: NodeKind.Task, Live: true }), task => Assert.NotNull(layout.Find(task.Id)));
        Assert.True(world.Nodes.Count(n => n is { Kind: NodeKind.Plan, Live: false } && layout.Find(n.Id) is not null) <= PlaneLayout.EndedPlansShown);
        Assert.All(layout.Marks, m => Assert.True(double.IsFinite(m.X) && double.IsFinite(m.Y)));
        AssertNoneOverlap(world, layout);
    }

    [Fact]
    public void The_ended_plans_drawn_are_the_newest_by_number_whatever_order_they_come_in()
    {
        var made = Crowd(0, 12, 1, [], 0, 0);
        var plans = made.Nodes.Where(n => n.Kind == NodeKind.Plan).OrderBy(n => n.Address, StringComparer.Ordinal).ToList();
        var world = new WorldView([.. made.Nodes.Where(n => n.Kind != NodeKind.Plan), .. plans], []);
        var layout = PlaneLayout.Of(world);

        Assert.Equal(
            Enumerable.Range(7, 6).Select(n => $"TST-PL-{n}"),
            plans.Where(p => layout.Find(p.Id) is not null).Select(p => p.Address).OrderBy(a => int.Parse(a![7..], System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void A_live_task_of_a_plan_that_has_ended_has_a_mark_with_nothing_opened()
    {
        var world = Crowd(0, 1, 3, [true], 0, 0, declinedWithLiveTask: true);
        var layout = PlaneLayout.Of(world);
        var task = world.Nodes.Single(n => n is { Kind: NodeKind.Task, Live: true });

        Assert.Equal(PlaneLayout.TaskRadius, layout.Find(task.Id)!.R);
        AssertNoneOverlap(world, layout);
    }

    [Fact]
    public async Task A_gate_that_waits_on_the_person_is_counted_at_the_Desk()
    {
        Open("quiet-task", show: false);
        var plan = new PlanView
        {
            Address = new Address("TST", "PL", 1),
            Title = "A plan",
            Runs = true,
            Steps =
            [
                new PlanStepView { Letter = "a", Text = "One.", State = PlanStepState.Done },
                new PlanStepView { Letter = "b", Text = "Two.", State = PlanStepState.AtGate, Gate = true },
            ],
        };
        var world = WorldView.Of([new("a")], [], [new RepositoryPlan("a", plan)]);
        Session.Show(world);

        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        await Settle(cut, 1, "a");

        Assert.Equal("1", cut.Find(".mark.desk .waiting-count").TextContent.Trim());
        Assert.Equal(PlaneIcons.Kind(new WorldNode { Id = "g", Kind = NodeKind.Gate }), PlaneIcons.Kind(world.Nodes.First(n => n.Letter == "b")));
    }

    [Fact]
    public void The_list_opens_a_Desk_that_holds_a_plan_that_runs_and_it_may_be_closed()
    {
        Open("plans");
        var desk = WorldView.DeskNodeId("demo");

        Assert.True(Session.IsOpened(desk));
        Assert.NotEmpty(RenderList().FindAll(".row.is-plan"));

        Session.Open(desk, false);
        Session.Show(World.World);

        Assert.False(Session.IsOpened(desk));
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
