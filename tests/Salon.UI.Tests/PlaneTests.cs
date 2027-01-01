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

public class PlaneByStateNotZoomTests : PlaneContext
{
    [Fact]
    public async Task Only_the_names_of_marks_change_with_the_zoom_the_module_reports()
    {
        Open("three-repositories");
        var cut = RenderPlane();

        // A name's words, size and place suit the zoom; all else drawn follows the state and the selection.
        string Unnamed() => System.Text.RegularExpressions.Regex.Replace(cut.Find(".plane-view").InnerHtml, "<text class=\"label( sized)?\"[^>]*>[^<]*</text>|<text class=\"region-name\"[^>]*><textPath[^>]*>[^<]*</textPath></text>|<path class=\"region-arc\"[^>]*>(</path>)?|<text class=\"label( sized)?\"[^>]*><textPath[^>]*>[^<]*</textPath></text>|<path class=\"name-arc\"[^>]*>(</path>)?| blazor:on\\w+=\"\\d+\"", "");

        foreach (var selected in new[] { null, FirstOf(World.World, NodeKind.Task, n => n.Live).Id })
        {
            Enter(cut, selected);
            await Settle(cut, 1, 0, 0);
            var at = Unnamed();
            Assert.Contains("mark", at);

            foreach (var zoom in new[] { 0.05, 0.29, 0.31, 0.7, 2 })
            {
                await Settle(cut, zoom, 0, 0);

                Assert.Equal(at, Unnamed());
            }
        }
    }
}

public class PlaneRegionDrawingTests : PlaneContext
{
    private static (double X, double Y, double R) Circle(AngleSharp.Dom.IElement region)
    {
        double Of(string name) => double.Parse(region.QuerySelector("circle.region-box")!.GetAttribute(name)!, System.Globalization.CultureInfo.InvariantCulture);
        return (Of("cx"), Of("cy"), Of("r"));
    }

    [Fact]
    public void Each_repositorys_marks_stand_inside_its_own_circle_and_no_circle_overlaps_another()
    {
        Open("three-repositories");
        var cut = RenderPlane();

        var circles = cut.Instance.Layout.Regions.ToDictionary(r => r.Repository, r => Circle(cut.Find($"[id='region:{r.Repository}']")));
        static double Apart(double x, double y, double toX, double toY) => Math.Sqrt(Math.Pow(x - toX, 2) + Math.Pow(y - toY, 2));

        Assert.Equal(3, circles.Count);
        Assert.All(Marks(cut).Keys, id =>
        {
            var mark = cut.Instance.Layout.Find(id)!;
            var circle = circles[World.World.Find(id)!.Repository!];
            Assert.True(Apart(mark.X, mark.Y, circle.X, circle.Y) + mark.R <= circle.R, $"{id} is outside its repository's circle");
        });
        Assert.All(circles, a => Assert.All(circles.Where(b => b.Key != a.Key), b =>
            Assert.True(Apart(a.Value.X, a.Value.Y, b.Value.X, b.Value.Y) >= a.Value.R + b.Value.R, $"{a.Key} and {b.Key} overlap")));
    }

    [Fact]
    public void A_repository_name_is_written_along_an_arc_over_the_top_of_its_circle()
    {
        Open("three-repositories");
        var cut = RenderPlane();

        foreach (var region in cut.Instance.Layout.Regions)
        {
            var name = cut.Find($"[id='region:{region.Repository}'] .region-name");
            Assert.Contains(region.Repository, name.TextContent);
            // From the circle's left to its right, turning clockwise, so over the top.
            var circle = Circle(cut.Find($"[id='region:{region.Repository}']"));
            var arc = System.Text.RegularExpressions.Regex.Matches(cut.Find($"[id='region:{region.Repository}'] path.region-arc").GetAttribute("d")!, @"-?\d+(\.\d+)?")
                .Select(m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture)).ToList();
            Assert.True(arc[0] < circle.X - circle.R && arc[7] > circle.X + circle.R, "the name's arc does not span the circle");
            Assert.Equal((circle.Y, circle.Y, 1d), (arc[1], arc[8], arc[6]));
            Assert.NotNull(name.QuerySelector("textPath"));
        }
    }

    [Fact]
    public async Task A_repository_name_longer_than_sixteen_characters_is_cut_in_the_name_under_the_region()
    {
        const string name = "a-repository-with-a-very-long-name";
        Open("quiet-task", show: false);
        var world = Made.World(new Shape(name, 2, 0), new Shape("short", 1, 0));
        Session.Show(world);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        await Settle(cut, 1, name);

        var names = cut.FindAll("text.region-name").Select(t => t.TextContent).ToList();

        Assert.Contains("short", names);
        var cutName = Assert.Single(names, n => n != "short");
        Assert.Equal(Format.Cut(name, 16), cutName);
        Assert.True(cutName.Length <= 16);
        Assert.StartsWith("a-repository-wi", cutName, StringComparison.Ordinal);
        Assert.Contains(name, cut.Find($"g.region[data-repository='{name}']").GetAttribute("aria-label"));
    }

    [Fact]
    public async Task A_world_the_tasks_alone_give_draws_a_desk_for_each_repository_a_missing_one_too()
    {
        Open("quiet-task", show: false);
        var world = WorldView.Of([new("a"), new("b"), new("c", Missing: true)], [Samples.AtGate() with { Repository = "a" }, Samples.Running() with { Repository = "b" }]);
        Session.Show(world);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        await Settle(cut, 1, "a");

        Assert.Equal(3, cut.FindAll(".mark.desk").Count);
        Assert.Contains("missing", cut.Find("g.region[data-repository='c'] circle.region-box").ClassList);
        Assert.DoesNotContain("missing", cut.Find("g.region[data-repository='a'] circle.region-box").ClassList);
    }
}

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

            if (identifier == "localStorage.removeItem")
            {
                Stored.Remove((string)args![0]!);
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

    /// <summary>The thing is selected and the plane given the world again, so that it draws the scene the selection is in.</summary>
    protected void Enter(IRenderedComponent<SkinPlane> cut, string? id)
    {
        Session.Select(id);
        cut.Render(p => p.Add(x => x.World, Session.World));
    }

    /// <summary>
    /// How far from a mark's centre an arrow into it ends. In a task's scene that is just past all that is drawn about
    /// it, which for a step includes the ring of what it holds, drawn or not; in another scene just off its edge.
    /// </summary>
    protected double Into(IRenderedComponent<SkinPlane> cut, Mark mark)
    {
        var layout = cut.Instance.Layout;
        if (layout.Scope is not { } scope || Session.World.Find(scope)?.Kind != NodeKind.Task)
        {
            return mark.R + 3;
        }

        // The head's tip is 0.9 past the path's end, and 2 is left between it and what it points at.
        var drawn = cut.FindAll(".mark").Single(m => m.GetAttribute("style")!.Contains(At(mark), StringComparison.Ordinal));
        var held = layout.IsStep(mark.Id) ? mark.R + 6 + Math.Max(4, mark.R * 0.11) : 0;
        return Math.Max(PlaneShapeTests.Edge(drawn), held) + 2.9;
    }

    /// <summary>What the page wrote for the module at the last change of scene; number 0 where there has been none.</summary>
    protected sealed record Passed(int Number, Box? Bounds, Box? To, Box? Was, Box? Now);

    protected static Passed Passage<T>(IRenderedComponent<T> cut)
        where T : IComponent
    {
        var written = cut.Find("g.plane-view").GetAttribute("data-passage");
        if (string.IsNullOrEmpty(written))
        {
            return new Passed(0, null, null, null, null);
        }

        var parts = written.Split('|');
        Assert.Equal(6, parts.Length);
        return new Passed(int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture), Read(parts[1]), Read(parts[2]), Read(parts[3]), Read(parts[4]));

        static Box? Read(string text)
        {
            if (text.Length == 0)
            {
                return null;
            }

            var n = text.Split(',').Select(v => double.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(4, n.Length);
            return new Box(n[0], n[1], n[2], n[3]);
        }
    }

    /// <summary>Two boxes are the same as far as a box is written: to two decimal places.</summary>
    protected static void AssertSame(Box? expected, Box? actual)
    {
        Assert.NotNull(expected);
        Assert.NotNull(actual);
        Assert.Equal(expected.Value.X, actual.Value.X, 0.006);
        Assert.Equal(expected.Value.Y, actual.Value.Y, 0.006);
        Assert.Equal(expected.Value.Width, actual.Value.Width, 0.006);
        Assert.Equal(expected.Value.Height, actual.Value.Height, 0.006);
    }

    /// <summary>The square about a mark, as a passage writes it.</summary>
    protected static Box Square(Mark mark) => new(mark.X - mark.R, mark.Y - mark.R, 2 * mark.R, 2 * mark.R);

    private static bool Holds(Box outer, Box inner) =>
        outer.X <= inner.X + 0.01 && outer.Y <= inner.Y + 0.01 && outer.X + outer.Width >= inner.X + inner.Width - 0.01 && outer.Y + outer.Height >= inner.Y + inner.Height - 0.01;

    /// <summary>
    /// A box the module is given to end on is of this scene: its bound with the name over it and every proxy, and
    /// no more than the picture.
    /// </summary>
    protected static void AssertShowsScene(Box? shown, PlaneLayout layout)
    {
        var box = Assert.NotNull(shown);
        var bound = layout.Bound!.Box;
        Assert.True(Holds(box, bound), $"{box} does not hold the bound {bound}");
        Assert.True(box.Y <= bound.Y - 60, "the name over the bound is out of the view");
        Assert.True(Holds(box, layout.Picture), $"{box} does not hold the proxies in {layout.Picture}");
        Assert.True(Holds(layout.Bounds, box), $"{box} is more than the picture {layout.Bounds}");
    }

    /// <summary>The nearest thing with a mark that is a node or holds it; null when nothing drawn does.</summary>
    protected static string? StandsFor(WorldView world, ICollection<string> marks, string id)
    {
        for (var node = world.Find(id); node is not null; node = node.Parent is { } parent ? world.Find(parent) : null)
        {
            if (marks.Contains(node.Id))
            {
                return node.Id;
            }
        }

        return null;
    }

    /// <summary>
    /// The links a picture draws: those whose ends are stood for by two different marks, and in a scene those
    /// with one end in it and the other outside, but for the wait of a step outside on one in it.
    /// </summary>
    protected static List<WorldLink> LinksDrawn(WorldView world, ICollection<string> marks, bool scene) =>
        [.. world.Links.Where(l => (scene || l.State != LinkState.Done) && (StandsFor(world, marks, l.From), StandsFor(world, marks, l.To)) is var (a, b) && a != b
            && (b is not null ? scene || a is not null : scene && !PlaneLayout.BetweenSteps(world, l)))];

    /// <summary>The first and the last point of a drawn path.</summary>
    protected static ((double X, double Y) From, (double X, double Y) To) Ends(AngleSharp.Dom.IElement path)
    {
        var numbers = System.Text.RegularExpressions.Regex.Matches(path.GetAttribute("d")!, @"-?\d+(\.\d+)?")
            .Select(m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture)).ToList();
        return ((numbers[0], numbers[1]), (numbers[^2], numbers[^1]));
    }

    /// <summary>The thing the picture is of; null at the top.</summary>
    protected static string? BoundOf<T>(IRenderedComponent<T> cut)
        where T : IComponent => cut.FindAll(".bound").SingleOrDefault()?.GetAttribute("data-of");

    protected static string NodeId(AngleSharp.Dom.IElement mark) => mark.GetAttribute("id")!["mark:".Length..];

    /// <summary>The marks of what is in the picture, by node; a proxy is not one.</summary>
    protected static Dictionary<string, AngleSharp.Dom.IElement> Marks(IRenderedComponent<SkinPlane> cut) => cut.FindAll(".mark:not(.proxy):not(.owner)").ToDictionary(NodeId);

    protected static Dictionary<string, AngleSharp.Dom.IElement> Marks(IRenderedComponent<PlanePage> cut) => cut.FindAll(".mark:not(.proxy):not(.owner)").ToDictionary(NodeId);

    /// <summary>The proxies drawn, by key.</summary>
    protected static Dictionary<string, AngleSharp.Dom.IElement> Proxies<T>(IRenderedComponent<T> cut)
        where T : IComponent => cut.FindAll(".mark.proxy").ToDictionary(m => m.GetAttribute("id")!["proxy:".Length..]);

    protected static string Kind(AngleSharp.Dom.IElement mark) => mark.ClassList.ElementAt(1);

    /// <summary>How far from its middle a mark of radius <paramref name="r"/> is drawn, rings and all.</summary>
    protected static double OuterEdge(AngleSharp.Dom.IElement mark, double r)
    {
        double Of(AngleSharp.Dom.IElement circle, string name) => double.Parse(circle.GetAttribute(name)!, System.Globalization.CultureInfo.InvariantCulture);
        return mark.QuerySelectorAll(":scope > circle.held").Select(c => Of(c, "r") + (Of(c, "stroke-width") / 2))
            // The stylesheet draws the progress arc 5 wide.
            .Concat(mark.QuerySelectorAll(":scope > circle.progress").Select(c => Of(c, "r") + 2.5))
            .Append(r)
            .Max();
    }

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
    public async Task A_plan_that_runs_is_one_mark_at_the_top_and_its_scene_has_its_steps_and_a_steps_scene_its_tasks()
    {
        Open("plans");
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");
        var marks = Marks(cut);
        var plan = Plan(live: true);
        var beneath = Beneath(plan);
        var steps = World.World.Children(plan.Id).ToList();

        Assert.Equal("plan", Kind(marks[plan.Id]));
        Assert.Contains(beneath, n => n.Kind == NodeKind.Task && n.Live);
        Assert.Contains(beneath, n => n.Kind == NodeKind.Task && !n.Live);
        Assert.Equal(8, steps.Count);
        Assert.All(beneath, node => Assert.DoesNotContain(node.Id, marks.Keys));
        Assert.Contains(plan.Address!, marks[plan.Id].TextContent);

        Enter(cut, plan.Id);
        marks = Marks(cut);

        Assert.Equal(steps.Select(s => s.Id).Order(StringComparer.Ordinal), marks.Keys.Order(StringComparer.Ordinal));
        Assert.All(steps.Where(n => !n.Marks.Contains("gate")), step => Assert.Equal(step.Letter, marks[step.Id].QuerySelector(".letter")!.TextContent));

        Assert.All(steps.Where(s => Session.HoldsScene(s.Id)), step =>
        {
            Enter(cut, step.Id);
            Assert.Equal(World.World.Children(step.Id).Select(t => t.Id).Order(StringComparer.Ordinal), Marks(cut).Keys.Order(StringComparer.Ordinal));
            Assert.All(Marks(cut).Values, m => Assert.Equal("task", Kind(m)));
        });
    }

    [Fact]
    public async Task A_plan_is_a_square_and_a_task_a_circle_and_a_steps_letter_is_not_drawn_as_an_icon()
    {
        Open("plans");
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");
        var marks = Marks(cut);

        Assert.Contains(marks.Values, m => Kind(m) == "plan");
        Assert.All(marks.Values.Where(m => Kind(m) == "plan"), m => Assert.Equal("rect", m.QuerySelector(".body")!.LocalName));
        Assert.All(marks.Values.Where(m => Kind(m) == "task"), m => Assert.Equal("circle", m.QuerySelector(".body")!.LocalName));

        Enter(cut, Plan(live: true).Id);
        var letters = Marks(cut).Values.SelectMany(m => m.QuerySelectorAll(".letter")).ToList();

        Assert.NotEmpty(letters);
        Assert.All(letters, letter => Assert.DoesNotContain("icon", letter.ClassList));
    }

    [Fact]
    public async Task A_task_of_no_plan_stands_at_the_top_and_a_task_of_a_plan_in_its_steps_scene()
    {
        Open("plans");
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");
        var world = World.World;
        var tasks = world.Nodes.Where(n => n.Kind == NodeKind.Task).ToList();
        var loose = tasks.Where(t => t.Parent == "demo").Select(t => t.Id).ToList();

        // One of the two tasks of no plan has finished, and has no mark.
        var live = loose.Where(id => world.Find(id)!.Live).ToList();
        Assert.NotEmpty(live);
        Assert.NotEqual(loose.Count, live.Count);
        Assert.Equal(live.Order(StringComparer.Ordinal), Marks(cut).Where(m => Kind(m.Value) == "task").Select(m => m.Key).Order(StringComparer.Ordinal));

        var inSteps = new List<string>();
        foreach (var step in world.Nodes.Where(n => n.Kind == NodeKind.PlanStep && world.Children(n.Id).Any()))
        {
            Enter(cut, step.Id);
            if (Session.OnlyTask(step.Id) is { } only)
            {
                // The step is passed over: choosing it chooses its one task.
                Assert.Equal(only.Id, Session.Selected);
                inSteps.Add(only.Id);
            }
            else
            {
                inSteps.AddRange(Marks(cut).Keys);
            }
        }

        Assert.NotEmpty(inSteps);
        Assert.Equal(tasks.Select(t => t.Id).Except(loose).Order(StringComparer.Ordinal), inSteps.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_plan_that_has_ended_has_no_mark_and_what_is_beneath_it_stands_only_in_its_scene_and_its_steps()
    {
        Open("plans");
        var plan = Plan(live: false);
        var beneath = Beneath(plan);
        var top = PlaneLayout.Of(World.World);
        var scene = InScene.AssertSound(World.World, plan.Id);

        Assert.Null(top.Find(plan.Id));
        Assert.NotEmpty(beneath);
        Assert.All(beneath, node => Assert.Null(top.Find(node.Id)));
        Assert.All(beneath.Where(n => n.Kind == NodeKind.PlanStep), node => Assert.Equal(PlaneLayout.TaskRadius, scene.Find(node.Id)!.R));
        Assert.All(beneath.Where(n => n.Kind == NodeKind.Task), node => Assert.NotNull(InScene.AssertSound(World.World, node.Parent!).Find(node.Id)));
        Assert.All(top.Marks, mark => Assert.Null(scene.Find(mark.Id)));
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
        var marks = layout.Marks.Where(m => world.Find(m.Id) is { Kind: not NodeKind.Repository }).ToList();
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
    public void Running_plans_and_loose_tasks_stand_clear_of_one_another_at_the_top_and_steps_and_their_tasks_in_their_scenes(int running, int steps, int tasksOfAStep, int liveLoose, int finishedLoose)
    {
        // The newer task of each step is finished and the older still live.
        bool[] tasks = tasksOfAStep switch { 0 => [], 1 => [true], _ => [false, true] };
        var world = Crowd(running, 2, steps, tasks, liveLoose, finishedLoose);
        var layout = PlaneLayout.Of(world);

        AssertNoneOverlap(world, layout);
        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Plan), plan => Assert.Equal(plan.Live ? PlaneLayout.TaskRadius : null, layout.Find(plan.Id)?.R));
        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Task && n.Parent == "r"), task => Assert.Equal(task.Live, layout.Find(task.Id) is not null));
        var region = layout.RegionOf("r")!.Box;
        Assert.All(layout.Marks, m => Assert.True(Math.Sqrt(Math.Pow(m.X - region.CentreX, 2) + Math.Pow(m.Y - region.CentreY, 2)) + m.R <= (region.Width / 2) + 0.05, $"{m.Id} is outside the region"));

        var holders = InScene.Holders(world);
        // A step with one task is no scene.
        Assert.Equal(steps == 0 ? 0 : (running + 2) * (1 + (tasksOfAStep > 1 ? steps : 0)), holders.Count);
        Assert.All(holders, id => InScene.AssertSound(world, id));
        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Task && holders.Contains(n.Parent!)), task => Assert.NotNull(PlaneLayout.Of(world, task.Parent).Find(task.Id)));
    }

    [Theory]
    [InlineData(0, 90, 2, 30)]
    [InlineData(5, 45, 2, 0)]
    [InlineData(9, 0, 6, 0)]
    public void However_many_plans_there_are_the_layout_is_made_and_live_tasks_have_marks_at_the_top_or_in_their_steps_scene(int running, int ended, int liveLoose, int finishedLoose)
    {
        var world = Crowd(running, ended, 8, [false, true], liveLoose, finishedLoose);
        var layout = PlaneLayout.Of(world);

        Assert.All(world.Nodes.Where(n => n is { Kind: NodeKind.Task, Live: true }), task =>
            Assert.NotNull((task.Parent == "r" ? layout : PlaneLayout.Of(world, task.Parent)).Find(task.Id)));
        Assert.Equal(running, world.Nodes.Count(n => n is { Kind: NodeKind.Plan, Live: true } && layout.Find(n.Id) is { R: PlaneLayout.TaskRadius }));
        Assert.DoesNotContain(world.Nodes, n => n is { Kind: NodeKind.Plan or NodeKind.Task, Live: false } && layout.Find(n.Id) is not null);
        Assert.All(layout.Marks, m => Assert.True(double.IsFinite(m.X) && double.IsFinite(m.Y)));
        AssertNoneOverlap(world, layout);
    }

    private static TaskView Stopped(string id, TaskOutcome outcome, bool finished) =>
        new() { TaskId = id, Repository = "a", Outcome = outcome, Finished = finished, EventCount = 1 };

    private static readonly TaskView Unreadable = new() { TaskId = "unread", Repository = "a", Problem = "line 1 cannot be read" };

    /// <summary>The ids of the nodes of a kind that have a mark at the top, in order.</summary>
    private static List<string> Marked(WorldView world, NodeKind kind)
    {
        var layout = PlaneLayout.Of(world);
        return [.. world.Nodes.Where(n => n.Kind == kind && layout.Find(n.Id) is not null).Select(n => n.Id).Order(StringComparer.Ordinal)];
    }

    [Fact]
    public void A_finished_task_has_no_mark_and_one_that_escalated_overran_or_cannot_be_read_has()
    {
        var world = WorldView.Of([new("a")],
        [
            Stopped("landed", TaskOutcome.Approved, finished: true),
            Stopped("declined", TaskOutcome.Rejected, finished: true),
            Stopped("given-up", TaskOutcome.Escalated, finished: true) with { GivenUpBy = "the person" },
            Stopped("escalated", TaskOutcome.Escalated, finished: false),
            Stopped("overran", TaskOutcome.BudgetExceeded, finished: false),
            Unreadable,
        ]);

        Assert.Equal(["a/escalated", "a/overran", "a/unread"], Marked(world, NodeKind.Task));
    }

    [Fact]
    public void A_plan_that_has_landed_leaves_only_when_nothing_of_it_waits_runs_or_cannot_be_read()
    {
        static RepositoryPlan Landed(int number, string? task = null, bool stepLeft = false) => new("a", new PlanView
        {
            Address = new Address("TST", "PL", number),
            Title = "A plan",
            Landed = true,
            Finished = !stepLeft,
            LeftToYou = stepLeft ? ["b"] : [],
            Steps =
            [
                new PlanStepView { Letter = "a", Text = "Land.", State = PlanStepState.Done, Gate = true, TaskIds = task is null ? [] : [task] },
                new PlanStepView { Letter = "b", Text = "Tell.", Human = true, YourTurn = stepLeft, MayMark = stepLeft, State = stepLeft ? PlanStepState.Waiting : PlanStepState.Done },
            ],
        });
        var world = WorldView.Of(
            [new("a")],
            [Stopped("landed", TaskOutcome.Approved, finished: true), Stopped("escalated", TaskOutcome.Escalated, finished: false), Unreadable],
            [Landed(1, stepLeft: true), Landed(2, "landed"), Landed(3, "escalated"), Landed(4, "unread")]);

        // The first has only a step left to the person, which is a follow-up and holds nothing on the plane.
        Assert.Equal(
            ["TST-PL-3", "TST-PL-4"],
            Marked(world, NodeKind.Plan).Select(id => world.Find(id)!.Address!).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task A_link_to_a_plan_that_has_left_the_plane_is_not_drawn_to_the_Desk()
    {
        Open("quiet-task", show: false);
        var desk = WorldView.DeskNodeId("r");
        var made = Crowd(1, 1, 1, [], 0, 0);
        var world = new WorldView(made.Nodes, [new WorldLink("r/@plan/P000/s00", "r/@plan/P001/s00", LinkKind.ComesBefore, LinkState.Waiting)]);
        Session.Show(world);

        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        await Settle(cut, 1, "r");

        Assert.NotNull(cut.Instance.Layout.Find(desk));
        Assert.Empty(cut.FindAll("path.link"));
    }

    [Fact]
    public void A_plan_that_has_ended_with_a_task_still_live_and_that_task_in_its_steps_scene_are_as_large_as_ones_that_run()
    {
        var world = Crowd(0, 1, 3, [true], 0, 0, declinedWithLiveTask: true);
        var task = world.Nodes.Single(n => n is { Kind: NodeKind.Task, Live: true });
        var plan = world.Find(world.Find(task.Parent!)!.Parent!)!;
        Assert.False(plan.Live);
        var top = PlaneLayout.Of(world);

        Assert.Equal(PlaneLayout.TaskRadius, top.Find(plan.Id)!.R);
        Assert.Equal(PlaneLayout.TaskRadius, InScene.AssertSound(world, task.Parent!).Find(task.Id)!.R);
        AssertNoneOverlap(world, top);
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

    private void AssertDrawnAsLaidOut(IRenderedComponent<SkinPlane> cut)
    {
        var world = World.World;
        var layout = cut.Instance.Layout;
        var expected = world.Nodes
            .Where(n => layout.Find(n.Id) is not null && !(n.Kind == NodeKind.Repository && world.Find(WorldView.DeskNodeId(n.Id)) is not null))
            .Select(n => n.Id).Order(StringComparer.Ordinal).ToList();
        var marks = Marks(cut);

        Assert.NotEmpty(expected);
        Assert.Equal(expected, marks.Keys.Order(StringComparer.Ordinal));
        Assert.All(marks, pair => Assert.Contains(At(layout.Find(pair.Key)!), pair.Value.GetAttribute("style")));
        var proxies = Proxies(cut);
        Assert.Equal(layout.Proxies.Select(p => p.Key).Order(StringComparer.Ordinal), proxies.Keys.Order(StringComparer.Ordinal));
        Assert.All(layout.Proxies, p => Assert.Contains(At(p.Mark), proxies[p.Key].GetAttribute("style")));
        Assert.Equal(layout.Bound is not null, proxies.Count > 0);
        var drawn = LinksDrawn(world, marks.Keys, layout.Bound is not null);
        Assert.Equal(
            drawn.Select(l => $"{l.Kind} {l.State}".ToLowerInvariant()).Order(),
            cut.FindAll("path.link").Select(p => string.Join(' ', p.ClassList.Skip(1).Take(2))).Order());
    }

    [Theory]
    [MemberData(nameof(Scenes_and_what_they_draw))]
    public async Task The_near_view_has_each_node_that_has_a_place_at_the_place_the_layout_gives_it_at_the_top_and_in_each_tasks_scene(string scene, string[] kinds)
    {
        var mock = Open(scene);
        var world = mock.World;
        var cut = RenderPlane();
        await Settle(cut, 1, mock.Repositories[0].Key);

        AssertDrawnAsLaidOut(cut);
        Assert.Subset(Marks(cut).Values.Select(Kind).ToHashSet(), new HashSet<string> { "desk", "task" });
        Assert.Subset(new HashSet<string> { "desk", "task", "board" }, Marks(cut).Values.Select(Kind).ToHashSet());
        Assert.Equal(mock.Repositories.Select(r => r.Key), cut.FindAll(".region").Select(r => r.GetAttribute("data-repository")));

        var within = new HashSet<string>();
        foreach (var task in world.Nodes.Where(n => n.Kind == NodeKind.Task && world.Children(n.Id).Any()))
        {
            Enter(cut, task.Id);
            AssertDrawnAsLaidOut(cut);
            Assert.Empty(cut.FindAll(".region"));
            within.UnionWith(Marks(cut).Values.Select(Kind));
        }

        Assert.Subset(within, kinds.Except(["desk", "task"]).ToHashSet());
        Assert.DoesNotContain("desk", within);
        Assert.DoesNotContain("task", within);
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
