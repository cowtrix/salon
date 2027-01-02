using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

/// <summary>What is true of the scene of any one thing, whatever it holds.</summary>
internal static class InScene
{
    /// <summary>Marks are rounded to hundredths.</summary>
    public const double Rounding = 0.05;

    /// <summary>Every thing of a world that has a scene of its own.</summary>
    public static List<string> Holders(WorldView world)
    {
        var session = new WorldSession();
        session.Show(world);
        return [.. world.Nodes.Where(n => session.HoldsScene(n.Id)).Select(n => n.Id)];
    }

    /// <summary>A mark is wholly inside a bound: a circle, or a square with its corners rounded.</summary>
    public static bool Within(Bound bound, Mark m) => bound.Square
        ? Enumerable.Range(0, 360).All(degree => InRounded(bound.Box, m.X + (m.R * Math.Cos(degree * Math.PI / 180)), m.Y + (m.R * Math.Sin(degree * Math.PI / 180))))
        : Math.Sqrt(Math.Pow(m.X - bound.Box.CentreX, 2) + Math.Pow(m.Y - bound.Box.CentreY, 2)) + m.R <= (bound.Box.Width / 2) + Rounding;

    private static bool InRounded(Box box, double x, double y)
    {
        var corner = PlaneLayout.Corner(box);
        var (dx, dy) = (Math.Abs(x - box.CentreX), Math.Abs(y - box.CentreY));
        var (straightX, straightY) = ((box.Width / 2) - corner, (box.Height / 2) - corner);
        return dx <= (box.Width / 2) + Rounding && dy <= (box.Height / 2) + Rounding
            && (dx <= straightX || dy <= straightY || Math.Sqrt(Math.Pow(dx - straightX, 2) + Math.Pow(dy - straightY, 2)) <= corner + Rounding);
    }

    /// <summary>How far a point is from a bound: nothing when it is on or in it.</summary>
    public static double Outside(Bound bound, double x, double y)
    {
        var box = bound.Box;
        if (!bound.Square)
        {
            return Math.Max(0, Math.Sqrt(Math.Pow(x - box.CentreX, 2) + Math.Pow(y - box.CentreY, 2)) - (box.Width / 2));
        }

        var (dx, dy) = (Math.Max(0, Math.Abs(x - box.CentreX) - (box.Width / 2)), Math.Max(0, Math.Abs(y - box.CentreY) - (box.Height / 2)));
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    private static bool Holds(Box outer, Box inner) =>
        outer.X <= inner.X && outer.Y <= inner.Y && outer.X + outer.Width >= inner.X + inner.Width && outer.Y + outer.Height >= inner.Y + inner.Height;

    /// <summary>The mark of a scene that is a thing or holds it; null for a thing outside the scene.</summary>
    public static Mark? Stand(WorldView world, PlaneLayout layout, string id)
    {
        for (var node = world.Find(id); node is not null; node = node.Parent is { } parent ? world.Find(parent) : null)
        {
            if (layout.Find(node.Id) is { } mark)
            {
                return mark;
            }
        }

        return null;
    }

    /// <summary>
    /// The proxies of a scene: each for a thing of the world that has no mark in the scene, wholly outside the
    /// bound, no two on one another, none over the bound where its name is, and all of them in the picture.
    /// </summary>
    public static void AssertProxiesSound(WorldView world, PlaneLayout layout, string what)
    {
        var bound = layout.Bound!;
        var box = bound.Box;
        var proxies = layout.Proxies;

        Assert.Equal(proxies.Count, proxies.Select(p => p.Key).Distinct(StringComparer.Ordinal).Count());
        Assert.All(proxies, p =>
        {
            Assert.Equal(p.Key, p.Mark.Id);
            Assert.True(world.Find(p.Of) is not null, $"{what}: the proxy {p.Key} is of nothing");
            Assert.True(layout.Find(p.Of) is null, $"{what}: {p.Of} has a mark and a proxy");
            Assert.NotEqual(layout.Scope, p.Of);
            Assert.True(double.IsFinite(p.Mark.X) && double.IsFinite(p.Mark.Y) && p.Mark.R > 0, $"{what}: the proxy {p.Key} has no place");
            Assert.True(Outside(bound, p.Mark.X, p.Mark.Y) >= p.Mark.R - Rounding, $"{what}: the proxy {p.Key} reaches into the bound");
            // Over the bound only the flow into a plan and a step that is waited on stand, and the name is over them.
            var above = (bound.Square && p == layout.FlowIn) || world.Find(p.Of)!.Kind == NodeKind.PlanStep;
            Assert.True(
                p.Mark.Y - p.Mark.R >= box.Y - Rounding || Math.Abs(p.Mark.X - box.CentreX) >= (box.Width / 2) + p.Mark.R - Rounding
                    || (above && layout.NameLine < p.Mark.Y - p.Mark.R),
                $"{what}: the proxy {p.Key} stands over the bound, where its name is");
        });
        AssertApart(proxies.Select(p => p.Mark), $"{what}, proxies");

        if (layout.FlowIn is { } flowIn)
        {
            Assert.Contains(flowIn, proxies);
            if (bound.Square)
            {
                Assert.True(flowIn.Mark.Y + flowIn.Mark.R < box.Y, $"{what}: the flow does not come in from above");
                Assert.Equal(box.CentreX, flowIn.Mark.X);
                Assert.True(layout.NameLine < flowIn.Mark.Y - flowIn.Mark.R, $"{what}: the proxy above stands on the scene's name");
            }
            else
            {
                Assert.True(flowIn.Mark.X + flowIn.Mark.R < box.X, $"{what}: the flow does not come in from the left");
                Assert.Equal(box.CentreY, flowIn.Mark.Y);
                Assert.True(layout.NameLine <= box.Y - 30);
            }
        }

        var gates = world.Children(layout.Scope!).Where(n => n.Kind == NodeKind.PlanStep && n.Marks.Contains("gate")).ToList();
        Assert.All(gates, gate =>
        {
            var beyond = layout.FlowOut(gate.Id);
            if (beyond is not null)
            {
                Assert.Contains(beyond, proxies);
                Assert.Equal(layout.FlowIn!.Of, beyond.Of);
                Assert.NotEqual(layout.FlowIn.Key, beyond.Key);
            }
        });
        Assert.All(world.Children(layout.Scope!).Except(gates), n => Assert.Null(layout.FlowOut(n.Id)));

        // A link with one end in the scene has a proxy for the other, but for another plan's step that only waits.
        Assert.All(world.Links, link =>
        {
            var (from, to) = (Stand(world, layout, link.From), Stand(world, layout, link.To));
            if ((from is null) != (to is null) && !(bound.Square && to is null && PlaneLayout.BetweenSteps(world, link)))
            {
                var outside = from is null ? link.From : link.To;
                var proxy = layout.ProxyFor(world, outside);
                Assert.True(proxy is not null, $"{what}: {outside} is linked into the scene and has no proxy");
                Assert.Contains(proxy, proxies);
            }
        });
        Assert.All(layout.Marks, m => Assert.Null(layout.ProxyFor(world, m.Id)));

        var picture = layout.Picture;
        Assert.True(Holds(picture, box), $"{what}: the picture does not hold the bound");
        Assert.All(proxies, p => Assert.True(
            Holds(picture, new Box(p.Mark.X - p.Mark.R, p.Mark.Y - p.Mark.R, 2 * p.Mark.R, 2 * p.Mark.R)), $"{what}: the proxy {p.Key} is out of the picture"));
        if (proxies.Count == 0)
        {
            // Only a plan's name takes the picture past the bound, and only at the sides.
            Assert.Equal((box.Y, box.Height), (picture.Y, picture.Height));
            if (!bound.Square)
            {
                Assert.Equal(box, picture);
            }
        }

        // A plan's background may be narrower than its name, which is held whole and lies on nothing.
        if (bound.Square && layout.TitleBox is { } title)
        {
            Assert.True(picture.X <= title.X && picture.X + picture.Width >= title.X + title.Width, $"{what}: the picture does not hold the whole name");
            var things = layout.Marks.Concat(proxies.Select(p => p.Mark))
                .Select(m => (m.Id, Box: new Box(m.X - m.R, m.Y - m.R, 2 * m.R, 2 * m.R)))
                .Concat(layout.Owner is { } owner ? [(owner.Id, Box: PlaneLayout.OwnerBox(owner))] : []);
            Assert.All(things, thing => Assert.False(PlaneLabels.Overlap(title, thing.Box), $"{what}: the name lies on {thing.Id}"));
        }

        var bounds = layout.Bounds;
        Assert.True(
            bounds.X < picture.X && bounds.Y < picture.Y && bounds.X + bounds.Width > picture.X + picture.Width && bounds.Y + bounds.Height > picture.Y + picture.Height,
            $"{what}: the bounds do not hold the picture");
    }

    public static void AssertApart(IEnumerable<Mark> all, string what)
    {
        var marks = all.ToList();
        for (var i = 0; i < marks.Count; i++)
        {
            for (var j = i + 1; j < marks.Count; j++)
            {
                var (a, b) = (marks[i], marks[j]);
                Assert.True(Made.Apart(a, b) >= a.R + b.R - Rounding, $"{what}: {a.Id} (r {a.R}) and {b.Id} (r {b.R}) are {Made.Apart(a, b):0.0} apart");
            }
        }
    }

    /// <summary>
    /// The scene of <paramref name="scope"/>: a mark for each thing it holds and for nothing else, no two
    /// overlapping, each wholly inside the bound, a task's or a step's bound as wide as high, its proxies sound, and the same when
    /// worked out again.
    /// </summary>
    public static PlaneLayout AssertSound(WorldView world, string scope, string? what = null)
    {
        what ??= scope;
        var layout = PlaneLayout.Of(world, scope);
        var bound = layout.Bound;

        Assert.True(bound is not null, $"{what}: no bound");
        Assert.Equal(scope, bound.Id);
        Assert.Equal(scope, layout.Scope);
        Assert.Equal(world.Find(scope)!.Kind == NodeKind.Plan, bound.Square);
        Assert.Empty(layout.Regions);
        Assert.Equal(
            world.Children(scope).Select(n => n.Id).Order(StringComparer.Ordinal),
            layout.Marks.Select(m => m.Id).Order(StringComparer.Ordinal));
        Assert.All(layout.Marks, m => Assert.True(double.IsFinite(m.X) && double.IsFinite(m.Y) && m.R > 0, $"{what}: {m.Id} has no place"));
        AssertApart(layout.Marks, what);
        Assert.All(layout.Marks, m => Assert.True(Within(bound, m), $"{what}: {m.Id} leaves the bound"));
        if (!bound.Square)
        {
            Assert.Equal(bound.Box.Width, bound.Box.Height);
        }

        // Every way of a link between steps is within the bound, with the reach of its arrowheads.
        Assert.All(world.Links, link => Assert.All(
            layout.WayOf(link.Id) is { } way ? PlaneChevrons.Flatten(way.Path) : [],
            p => Assert.True(Within(bound, new Mark(link.Id, p.X, p.Y, PlaneShape.HeadSize)), $"{what}: {link.Id} leaves the bound")));
        AssertProxiesSound(world, layout, what);

        var picture = layout.Bounds;
        Assert.True(picture.X < bound.Box.X && picture.Y < bound.Box.Y
            && picture.X + picture.Width > bound.Box.X + bound.Box.Width && picture.Y + picture.Height > bound.Box.Y + bound.Box.Height, $"{what}: the picture does not hold the bound");

        var again = PlaneLayout.Of(world, scope);
        Assert.Equal(bound, again.Bound);
        Assert.Equal(layout.Marks.OrderBy(m => m.Id, StringComparer.Ordinal), again.Marks.OrderBy(m => m.Id, StringComparer.Ordinal));
        Assert.Equal(picture, again.Bounds);
        Assert.Equal(layout.Proxies, again.Proxies);
        Assert.Equal(layout.Picture, again.Picture);
        return layout;
    }

    /// <summary>The top: no bound, and no two marks of it overlapping, the repository's own left out where a Desk stands on it.</summary>
    public static PlaneLayout AssertTopSound(WorldView world, string what)
    {
        var layout = PlaneLayout.Of(world);
        Assert.Null(layout.Bound);
        Assert.Null(layout.Scope);
        var marks = layout.Marks.Where(m => !(world.Find(m.Id) is { Kind: NodeKind.Repository } && world.Find(WorldView.DeskNodeId(m.Id)) is not null))
            .Concat(layout.Regions.Select(r => r.Archive));
        AssertApart(marks, what);
        var again = PlaneLayout.Of(world);
        Assert.Equal(layout.Marks.OrderBy(m => m.Id, StringComparer.Ordinal), again.Marks.OrderBy(m => m.Id, StringComparer.Ordinal));
        Assert.Equal(layout.Regions, again.Regions);
        return layout;
    }
}

/// <summary>One repository with a Desk and one plan that runs, its steps numbered from nothing in the order of the document.</summary>
internal static class MadePlan
{
    public const string Plan = "r/@plan/TST-PL-1";

    public static string Step(int n) => $"{Plan}/s{n:00}";

    public static string TaskOf(int step, int n) => Made.TaskId("r", $"s{step:00}t{n}");

    public static WorldView World(int steps, Func<int, int[]> after, Func<int, bool>? gate = null, Func<int, int>? tasks = null, bool live = true, int loose = 0)
    {
        var nodes = new List<WorldNode>
        {
            new() { Id = "r", Kind = NodeKind.Repository, Label = "r", Repository = "r" },
            new() { Id = WorldView.DeskNodeId("r"), Kind = NodeKind.Desk, Label = "Desk", Parent = "r", Repository = "r" },
            new() { Id = Plan, Kind = NodeKind.Plan, Label = "TST-PL-1 A plan", Address = "TST-PL-1", Parent = WorldView.DeskNodeId("r"), Repository = "r", Live = live, Owned = live, State = live ? NodeState.Running : NodeState.Passed },
        };
        var links = new List<WorldLink>();
        for (var s = 0; s < steps; s++)
        {
            nodes.Add(new WorldNode
            {
                Id = Step(s),
                Kind = NodeKind.PlanStep,
                Label = $"s{s}",
                Letter = $"s{s}",
                Text = $"Step {s} is done.",
                Address = $"TST-PL-1s{s}",
                Marks = gate?.Invoke(s) == true ? ["gate"] : [],
                Parent = Plan,
                Repository = "r",
            });
            links.AddRange(after(s).Select(b => new WorldLink(Step(b), Step(s), LinkKind.ComesBefore, LinkState.Waiting)));
            for (var t = 0; t < (tasks?.Invoke(s) ?? 0); t++)
            {
                var name = $"s{s:00}t{t}";
                nodes.Add(new WorldNode { Id = Made.TaskId("r", name), Kind = NodeKind.Task, Label = name, Parent = Step(s), Repository = "r", TaskId = name, Live = live && t == 0, State = t == 0 ? NodeState.Running : NodeState.Passed });
            }
        }

        for (var i = 0; i < loose; i++)
        {
            var name = $"loose{i:00}";
            nodes.Add(new WorldNode { Id = Made.TaskId("r", name), Kind = NodeKind.Task, Label = name, Parent = "r", Repository = "r", TaskId = name, Live = true, ChangedAt = Made.Clock.AddMinutes(-i) });
        }

        return new WorldView(nodes, links);
    }

    public static WorldView Chain(int steps) => World(steps, s => s == 0 ? [] : [s - 1], gate: s => s == steps - 1);

    /// <summary>Every step but the first comes after the first.</summary>
    public static WorldView Wide(int steps) => World(steps, s => s == 0 ? [] : [0]);

    /// <summary>How many steps lie on the longest way to a step from one that comes after none.</summary>
    public static Dictionary<string, int> Depths(WorldView world)
    {
        var before = world.Links.Where(l => l.Kind == LinkKind.ComesBefore).ToLookup(l => l.To, l => l.From);
        var depth = new Dictionary<string, int>(StringComparer.Ordinal);
        int Of(string id) => depth.TryGetValue(id, out var known) ? known : depth[id] = before[id].Select(b => Of(b) + 1).DefaultIfEmpty(0).Max();
        foreach (var step in world.Nodes.Where(n => n.Kind == NodeKind.PlanStep))
        {
            Of(step.Id);
        }

        return depth;
    }
}

public class PlaneSceneTests
{
    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void The_top_of_a_mock_scene_and_the_scene_of_each_thing_in_it_that_holds_one_are_sound(string name)
    {
        var world = Scenes.Load(name)!.World;

        InScene.AssertTopSound(world, name);
        var holders = InScene.Holders(world);
        Assert.All(holders, id => InScene.AssertSound(world, id, $"{name}, {id}"));
        Assert.Equal(
            world.Nodes.Where(n => n.Kind is NodeKind.Plan or NodeKind.PlanStep or NodeKind.Task && world.Children(n.Id).Any()
                // A step that holds exactly one task is passed over for the task.
                && !(n.Kind == NodeKind.PlanStep && world.Children(n.Id).Count(c => c.Kind == NodeKind.Task) == 1)).Select(n => n.Id),
            holders);
        Assert.All(holders, id => Assert.DoesNotContain(PlaneLayout.Of(world, id).Marks, m => world.Find(m.Id)!.Kind == NodeKind.Attempt));
    }

    [Fact]
    public void Every_mock_scene_is_looked_into_and_between_them_they_hold_a_scene_of_each_kind()
    {
        var kinds = Scenes.All.Select(s => Scenes.Load(s.Name)!.World).SelectMany(world => InScene.Holders(world).Select(id => world.Find(id)!.Kind)).ToHashSet();

        Assert.Subset(
            Scenes.All.Select(s => s.Name).ToHashSet(),
            new HashSet<string> { "quiet-task", "review-loop", "swarm", "three-repositories", "concept", "questions", "sixty-finished", "thirty-live", "fifty-live", "plans" });
        Assert.Equal([NodeKind.Task, NodeKind.Plan, NodeKind.PlanStep], kinds.Order());
    }

    [Theory]
    [InlineData(9, 5, 3, 2)]
    [InlineData(30, 25, 6, 4)]
    [InlineData(50, 0, 12, 6)]
    public void The_scene_of_each_thing_of_a_made_world_is_sound(int live, int finished, int parts, int attempts)
    {
        var world = Made.World(new Shape("r", live, finished, parts, attempts, Boards: 2), new Shape("s", 2, 1, Parts: 1, Attempts: 1));

        InScene.AssertTopSound(world, "top");
        var holders = InScene.Holders(world);
        Assert.Equal(live + finished + 3, holders.Count);
        Assert.All(holders, id => InScene.AssertSound(world, id));
    }

    [Fact]
    public void A_scope_that_is_not_in_the_world_or_holds_nothing_gives_the_top()
    {
        var world = Made.World(new Shape("r", 3, 2, Parts: 0), new Shape("s", 1, 0, Parts: 2));
        var top = PlaneLayout.Of(world);

        foreach (var scope in new[] { "no/such", Made.TaskId("r", "L01"), $"{Made.TaskId("s", "L00")}/p0" })
        {
            var layout = PlaneLayout.Of(world, scope);

            Assert.Null(layout.Bound);
            Assert.Equal(top.Regions, layout.Regions);
            Assert.Equal(top.Marks.OrderBy(m => m.Id, StringComparer.Ordinal), layout.Marks.OrderBy(m => m.Id, StringComparer.Ordinal));
            Assert.Equal(top.Bounds, layout.Bounds);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_scene_is_drawn_about_the_middle_of_its_bound_and_its_bounds_keep_room_about_the_bound_and_its_proxies_and_over_them_for_the_name(bool proxies)
    {
        var world = proxies ? Made.World(new Shape("r", 3, 0, Parts: 5)) : MadePlan.World(3, _ => [], tasks: s => s == 1 ? 2 : 0);
        var layout = PlaneLayout.Of(world, proxies ? Made.TaskId("r", "L01") : MadePlan.Step(1));
        var box = layout.Bound!.Box;
        var picture = layout.Picture;

        Assert.Equal((0, 0), (box.CentreX, box.CentreY));
        Assert.Equal(box.Width, box.Height);
        Assert.Equal(proxies, layout.Proxies.Count > 0);
        Assert.Equal(proxies, picture != box);
        var bounds = layout.Bounds;
        var left = picture.X - bounds.X;
        var right = bounds.X + bounds.Width - (picture.X + picture.Width);
        var over = picture.Y - bounds.Y;
        var under = bounds.Y + bounds.Height - (picture.Y + picture.Height);
        Assert.True(left > 0 && right > 0 && under > 0, "there is no room about the picture");
        Assert.True(over > under, "there is no room over the picture for the name");
    }

    [Fact]
    public void The_top_has_no_proxy_and_its_picture_is_its_bounds()
    {
        var world = Scenes.Load("plans")!.World;
        var layout = PlaneLayout.Of(world);

        Assert.Empty(layout.Proxies);
        Assert.Null(layout.FlowIn);
        Assert.Equal(layout.Bounds, layout.Picture);
        Assert.All(world.Nodes, n => Assert.Null(layout.ProxyFor(world, n.Id)));
        Assert.All(world.Nodes, n => Assert.Null(layout.FlowOut(n.Id)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(30)]
    public void A_tasks_scene_holds_its_parts_at_part_size_clockwise_from_the_left_with_the_left_left_clear(int parts)
    {
        var world = Made.World(new Shape("r", 2, 1, Parts: parts));
        var task = Made.TaskId("r", "L00");

        var layout = InScene.AssertSound(world, task);
        var marks = Enumerable.Range(0, parts).Select(p => layout.Find($"{task}/p{p}")!).ToList();

        Assert.All(marks, m => Assert.Equal(PlaneLayout.StepRadius, m.R));
        if (parts == 1)
        {
            Assert.Equal((0, 0), (marks[0].X, marks[0].Y));
            return;
        }

        // The angle from straight left, clockwise: it grows from part to part and none stands at the left.
        var turns = marks.Select(m => (Math.Atan2(m.Y, m.X) + Math.PI) % (2 * Math.PI)).ToList();
        Assert.Equal(turns.Order(), turns);
        Assert.Equal(turns.Count, turns.Distinct().Count());
        Assert.True(turns[0] > 0.2 && turns[^1] < (2 * Math.PI) - 0.2, "a part stands where the flow comes in and goes out");
        Assert.Equal(turns[0], (2 * Math.PI) - turns[^1], 2);
        var ring = Made.Apart(marks[0], new Mark("", 0, 0, 0));
        Assert.All(marks, m => Assert.Equal(ring, Made.Apart(m, new Mark("", 0, 0, 0)), 0.05));
        Assert.True(marks[0].Y < 0 && marks[^1].Y > 0, "the first part is not over the gap at the left or the last not under it");
        Assert.True(parts < 5 || (marks[0].X < 0 && marks[^1].X < 0), "the first and the last part are not the nearest to the left");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void One_part_of_a_task_that_has_boards_stands_at_the_left_of_them_where_the_flow_comes_in(int boards)
    {
        var made = Made.World(new Shape("r", 1, 0, Parts: 1));
        var task = Made.TaskId("r", "L00");
        var world = new WorldView(
            [.. made.Nodes, .. Enumerable.Range(0, boards).Select(b => new WorldNode { Id = $"{task}/@board/b{b}", Kind = NodeKind.Board, Label = $"b{b}", Parent = task, Repository = "r" })],
            []);

        var layout = InScene.AssertSound(world, task);
        var part = layout.Find($"{task}/p0")!;

        Assert.Equal(0, part.Y, 0.01);
        Assert.All(Enumerable.Range(0, boards), b => Assert.True(part.X + part.R < layout.Find($"{task}/@board/b{b}")!.X));
        Assert.True(layout.FlowIn!.Mark.X < part.X);
    }

    public static TheoryData<string> PlanShapes() => [.. Plans().Select(row => $"{row[0]} {row[1]}")];

    [Theory]
    [MemberData(nameof(PlanShapes))]
    public void A_plans_bound_is_about_the_middle_with_round_corners_that_stop_growing(string shape)
    {
        var world = PlanOf(shape.Split(' ')[0], int.Parse(shape.Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture));
        var layout = InScene.AssertSound(world, MadePlan.Plan, shape);
        var bound = layout.Bound!;

        Assert.True(bound.Square);
        Assert.Equal((0, 0), (bound.Box.CentreX, bound.Box.CentreY));
        Assert.InRange(PlaneLayout.Corner(bound.Box), 1, Math.Min(bound.Box.Width, bound.Box.Height) / 2);
        // Past a size a bound gets no rounder, so that a large plan's keeps its corners.
        Assert.Equal(PlaneLayout.Corner(new Box(0, 0, 1e5, 1e5)), PlaneLayout.Corner(new Box(0, 0, 1e6, 1e6)));
    }

    [Fact]
    public void A_tall_plan_is_drawn_narrow_and_a_wide_plan_low_each_with_corners_that_fit_its_shorter_side()
    {
        var tall = InScene.AssertSound(MadePlan.Chain(8), MadePlan.Plan, "tall").Bound!.Box;
        var wide = InScene.AssertSound(MadePlan.Wide(21), MadePlan.Plan, "wide").Bound!.Box;

        Assert.True(tall.Height > 3 * tall.Width, $"a chain is drawn {tall.Width} by {tall.Height}");
        Assert.True(wide.Width > 3 * wide.Height, $"a wide plan is drawn {wide.Width} by {wide.Height}");
        Assert.All([tall, wide], box => Assert.Equal(PlaneLayout.Corner(new Box(0, 0, Math.Min(box.Width, box.Height), Math.Min(box.Width, box.Height))), PlaneLayout.Corner(box)));
    }

    [Fact]
    public void A_mark_in_the_corner_of_a_square_bound_is_not_within_it()
    {
        var bound = new Bound("p", new Box(-500, -500, 1000, 1000), Square: true);

        Assert.True(InScene.Within(bound, new Mark("m", 0, 0, 80)));
        Assert.True(InScene.Within(bound, new Mark("m", 420, 0, 80)));
        Assert.False(InScene.Within(bound, new Mark("m", 420, 420, 80)));
        Assert.False(InScene.Within(bound, new Mark("m", 430, 0, 80)));
    }

    [Fact]
    public void Two_gates_of_one_row_with_a_step_beneath_each_have_the_Desk_beside_them_one_at_each_side()
    {
        // One step, two gates after it in one row, and two steps in turn after each gate.
        var world = MadePlan.World(7, s => s is 1 or 2 ? [0] : s > 2 ? [s - 2] : [], gate: s => s is 1 or 2);

        var layout = InScene.AssertSound(world, MadePlan.Plan);
        var (left, right) = (layout.Find(MadePlan.Step(1))!, layout.Find(MadePlan.Step(2))!);
        var (first, second) = (layout.FlowOut(MadePlan.Step(1))!.Mark, layout.FlowOut(MadePlan.Step(2))!.Mark);

        Assert.Equal(left.Y, right.Y);
        Assert.True(left.X < right.X);
        Assert.Equal((left.Y, right.Y), (first.Y, second.Y));
        Assert.True(first.X < layout.Bound!.Box.X && second.X > layout.Bound.Box.X + layout.Bound.Box.Width);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(3, 2)]
    public void A_plans_scene_has_the_Desk_above_it_where_it_has_steps_and_again_beneath_or_beside_for_its_gates(int gatesAtTheEnd, int gatesWithAStepBeneath)
    {
        // Steps in a chain; of the gates named, the first have a later step beneath them and the rest are the last row.
        var steps = (2 * gatesWithAStepBeneath) + 2;
        var world = MadePlan.World(
            steps + gatesAtTheEnd,
            s => s == 0 ? [] : s < steps ? [s - 1] : [steps - 1],
            gate: s => s >= steps || (s % 2 == 1 && s < 2 * gatesWithAStepBeneath));
        var desk = WorldView.DeskNodeId("r");

        var layout = InScene.AssertSound(world, MadePlan.Plan);
        var box = layout.Bound!.Box;

        Assert.Equal((desk, desk), (layout.FlowIn!.Key, layout.FlowIn.Of));
        Assert.True(layout.FlowIn.Mark.Y + layout.FlowIn.Mark.R < box.Y, "the Desk is not above the bound");
        Assert.Equal(PlaneLayout.PartRadius, layout.FlowIn.Mark.R);
        Assert.Same(layout.FlowIn, layout.ProxyFor(world, desk));
        Assert.Same(layout.FlowIn, layout.ProxyFor(world, "r"));

        var beside = Enumerable.Range(0, steps).Where(s => world.Find(MadePlan.Step(s))!.Marks.Contains("gate")).ToList();
        Assert.Equal(gatesWithAStepBeneath, beside.Count);
        Assert.All(beside, s =>
        {
            var (gate, beyond) = (layout.Find(MadePlan.Step(s))!, layout.FlowOut(MadePlan.Step(s))!);
            Assert.Equal(desk, beyond.Of);
            Assert.Equal(gate.Y, beyond.Mark.Y);
            Assert.True(beyond.Mark.X - beyond.Mark.R > box.X + box.Width, "the Desk is not beside the bound");
        });
        Assert.Equal(beside.Count, beside.Select(s => layout.FlowOut(MadePlan.Step(s))!.Key).Distinct().Count());

        var last = Enumerable.Range(steps, gatesAtTheEnd).Select(s => layout.FlowOut(MadePlan.Step(s))!).ToList();
        Assert.All(last, beyond =>
        {
            Assert.Equal(desk, beyond.Of);
            Assert.Equal(box.CentreX, beyond.Mark.X);
            Assert.True(beyond.Mark.Y - beyond.Mark.R > box.Y + box.Height, "the Desk is not beneath the bound");
        });
        Assert.True(last.Distinct().Count() <= 1);
        Assert.Equal(1 + beside.Count + (gatesAtTheEnd > 0 ? 1 : 0), layout.Proxies.Count);
    }

    [Theory]
    // Two trees whose children are written in the other order.
    [InlineData("- - 1 0 3 2")]
    [InlineData("- - - 2 1 0")]
    // Two steps that each come after two of three, one of the three shared.
    [InlineData("- - - 0,2 0,1")]
    // A fan that joins again, written crosswise.
    [InlineData("- 0 0 0 3 1 2 4,5,6")]
    // A link past a row, beside a chain.
    [InlineData("- 0 1 0 2,3")]
    public void Links_of_a_plan_that_can_be_drawn_without_crossing_do_not_cross(string after)
    {
        var written = after.Split(' ').Select(s => s == "-" ? [] : s.Split(',').Select(n => int.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).ToList();
        var world = MadePlan.World(written.Count, s => written[s]);

        var layout = InScene.AssertSound(world, MadePlan.Plan, after);

        Assert.Empty(Crossing(world, layout));
    }

    [Fact]
    public void A_step_stands_under_the_middle_of_what_it_comes_after()
    {
        var world = MadePlan.World(7, s => s switch { 0 => [], 1 or 2 => [0], 3 or 4 => [1], 5 => [3, 4], _ => [2] });

        var layout = InScene.AssertSound(world, MadePlan.Plan);
        double X(int s) => layout.Find(MadePlan.Step(s))!.X;

        Assert.Equal((X(3) + X(4)) / 2, X(5), InScene.Rounding);
        Assert.Equal(X(2), X(6), InScene.Rounding);
        Assert.Equal((X(1) + X(2)) / 2, X(0), InScene.Rounding);
    }

    [Fact]
    public void The_plan_tree_mock_scene_has_its_rows_one_crossing_it_cannot_avoid_and_a_clear_lane_for_the_link_past_a_row()
    {
        var world = Scenes.Load("plan-tree")!.World;
        var plan = world.Nodes.Single(n => n.Address == "DEM-PL-1");
        var layout = InScene.AssertSound(world, plan.Id);
        string Id(string letter) => world.Children(plan.Id).Single(s => s.Letter == letter).Id;
        Mark At(string letter) => layout.Find(Id(letter))!;

        Assert.Contains(world.Links, l => l.From == Id("d") && l.To == Id("f"));
        Assert.Equal((At("a").Y, At("c").Y), (At("b").Y, At("d").Y));
        Assert.True(At("a").Y < At("c").Y && At("c").Y < At("e").Y && At("e").Y < At("f").Y);
        Assert.Equal((At("a").X + At("b").X) / 2, (At("c").X + At("d").X) / 2, InScene.Rounding);
        Assert.Equal(At("c").X, At("e").X, InScene.Rounding);
        Assert.Equal((At("d").X + At("e").X) / 2, At("f").X, InScene.Rounding);

        // Each of c and d comes after both a and b, which no order of two rows draws without one crossing.
        Assert.Single(Crossing(world, layout));
        Assert.True(layout.Clear(At("d"), At("f")), "the link past a row runs through a step");
    }

    /// <summary>The pairs of links between steps that cross, each drawn straight. Two that share an end do not.</summary>
    private static List<(WorldLink, WorldLink)> Crossing(WorldView world, PlaneLayout layout)
    {
        var links = world.Links.Where(l => l.Kind == LinkKind.ComesBefore && layout.Find(l.From) is not null && layout.Find(l.To) is not null).ToList();
        double Side(Mark a, Mark b, Mark p) => Math.Sign(((b.X - a.X) * (p.Y - a.Y)) - ((b.Y - a.Y) * (p.X - a.X)));
        bool Cross(WorldLink one, WorldLink other)
        {
            var (a, b, c, d) = (layout.Find(one.From)!, layout.Find(one.To)!, layout.Find(other.From)!, layout.Find(other.To)!);
            return Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0;
        }

        return [.. links.SelectMany((one, i) => links.Skip(i + 1).Where(other => Cross(one, other)).Select(other => (one, other)))];
    }

    [Fact]
    public void A_scene_with_no_flow_has_no_proxy_of_what_holds_it()
    {
        var steps = MadePlan.World(3, _ => [], tasks: s => s == 1 ? 2 : 0);
        var made = Made.World(new Shape("r", 1, 0, Parts: 0));
        var task = Made.TaskId("r", "L00");
        var boards = new WorldView([.. made.Nodes, new WorldNode { Id = $"{task}/@board/b", Kind = NodeKind.Board, Label = "b", Parent = task, Repository = "r" }], []);

        Assert.Null(InScene.AssertSound(steps, MadePlan.Step(1)).FlowIn);
        Assert.Empty(PlaneLayout.Of(steps, MadePlan.Step(1)).Proxies);
        Assert.Null(InScene.AssertSound(boards, task).FlowIn);
        Assert.Empty(PlaneLayout.Of(boards, task).Proxies);
    }

    [Fact]
    public void A_tasks_scene_has_what_holds_the_task_at_its_left_its_step_or_for_a_steps_only_task_its_plan_and_else_the_Desk_or_the_repository()
    {
        var planTask = MadePlan.TaskOf(1, 0);
        WorldView WithParts(int tasks)
        {
            var ofPlan = MadePlan.World(2, s => s == 0 ? [] : [0], tasks: _ => tasks);
            return new WorldView(
                [.. ofPlan.Nodes, new WorldNode { Id = $"{planTask}/a", Kind = NodeKind.Agent, Label = "a", Parent = planTask, Repository = "r" }, new WorldNode { Id = $"{planTask}/b", Kind = NodeKind.Agent, Label = "b", Parent = planTask, Repository = "r" }],
                ofPlan.Links);
        }

        var loose = Made.World(new Shape("r", 1, 0, Parts: 2), new Shape("bare", 1, 0, Parts: 2, Desk: false));
        var several = WithParts(2);
        var only = WithParts(1);

        Assert.Equal(MadePlan.Step(1), InScene.AssertSound(several, planTask).FlowIn!.Of);
        Assert.Equal(only.Find(MadePlan.Step(1))!.Parent, InScene.AssertSound(only, planTask).FlowIn!.Of);
        Assert.Equal(WorldView.DeskNodeId("r"), InScene.AssertSound(loose, Made.TaskId("r", "L00")).FlowIn!.Of);
        Assert.Equal("bare", InScene.AssertSound(loose, Made.TaskId("bare", "L00")).FlowIn!.Of);
    }

    /// <summary>A task of four parts with links out to and in from each of a number of other tasks, and one to the Desk.</summary>
    private static WorldView Linked(int others)
    {
        var made = Made.World(new Shape("r", others + 1, 0, Parts: 4));
        var task = Made.TaskId("r", "L00");
        var links = Enumerable.Range(1, others).SelectMany(o => new[]
        {
            new WorldLink($"{task}/p{o % 4}", $"{Made.TaskId("r", $"L{o:00}")}/p0", LinkKind.Spawned, LinkState.Done),
            new WorldLink($"{Made.TaskId("r", $"L{o:00}")}/p1", $"{task}/p{(o + 1) % 4}", LinkKind.TalksTo, LinkState.Live),
        }).Append(new WorldLink($"{task}/p0", WorldView.DeskNodeId("r"), LinkKind.TalksTo, LinkState.Live)).ToList();
        return new WorldView(made.Nodes, links);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(30)]
    public void A_task_linked_to_many_other_tasks_has_a_proxy_in_its_scene_for_each_of_them(int others) =>
        InScene.AssertSound(Linked(others), Made.TaskId("r", "L00"));

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(7)]
    public void The_outside_end_of_each_link_into_a_tasks_scene_has_one_proxy_the_task_that_holds_it_and_not_that_tasks_part(int others)
    {
        var world = Linked(others);
        var task = Made.TaskId("r", "L00");

        var layout = InScene.AssertSound(world, task);

        Assert.Equal(
            Enumerable.Range(1, others).Select(o => Made.TaskId("r", $"L{o:00}")).Append(WorldView.DeskNodeId("r")).Order(StringComparer.Ordinal),
            layout.Proxies.Select(p => p.Key).Order(StringComparer.Ordinal));
        Assert.All(layout.Proxies, p => Assert.Equal(p.Key, p.Of));
        Assert.All(Enumerable.Range(1, others), o =>
        {
            var other = Made.TaskId("r", $"L{o:00}");
            Assert.Equal(other, layout.ProxyFor(world, $"{other}/p0")!.Key);
            Assert.Equal(other, layout.ProxyFor(world, $"{other}/p1")!.Key);
            Assert.Equal(other, layout.ProxyFor(world, other)!.Key);
        });
        Assert.Null(layout.ProxyFor(world, task));
        Assert.Null(layout.ProxyFor(world, $"{task}/p0"));
        Assert.Null(layout.ProxyFor(world, "no/such"));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(4, 1)]
    [InlineData(4, 3)]
    [InlineData(0, 2)]
    public void A_tasks_boards_stand_in_a_row_at_the_middle_of_its_scene_inside_the_ring_of_its_parts(int parts, int boards)
    {
        var made = Made.World(new Shape("r", 1, 0, Parts: parts));
        var task = Made.TaskId("r", "L00");
        var world = new WorldView(
            [.. made.Nodes, .. Enumerable.Range(0, boards).Select(b => new WorldNode { Id = $"{task}/@board/b{b}", Kind = NodeKind.Board, Label = $"b{b}", Parent = task, Repository = "r" })],
            []);

        var layout = InScene.AssertSound(world, task);
        var held = Enumerable.Range(0, boards).Select(b => layout.Find($"{task}/@board/b{b}")!).ToList();
        var flow = Enumerable.Range(0, parts).Select(p => layout.Find($"{task}/p{p}")!).ToList();

        Assert.All(held, b => Assert.Equal(0, b.Y));
        Assert.Equal(held.OrderBy(b => b.X), held);
        Assert.Equal(0, held.Average(b => b.X), 1);
        Assert.All(flow, p => Assert.All(held, b => Assert.True(Made.Apart(p, new Mark("", 0, 0, 0)) > Made.Apart(b, new Mark("", 0, 0, 0)) + b.R)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(12)]
    public void A_steps_scene_holds_its_tasks_as_large_as_a_task_one_alone_at_the_middle_and_more_on_a_ring(int tasks)
    {
        var world = MadePlan.World(3, s => s == 0 ? [] : [s - 1], tasks: s => s == 1 ? tasks : 0);

        var layout = InScene.AssertSound(world, MadePlan.Step(1));
        var marks = Enumerable.Range(0, tasks).Select(t => layout.Find(MadePlan.TaskOf(1, t))!).ToList();

        Assert.All(marks, m => Assert.Equal(PlaneLayout.TaskRadius, m.R));
        var out_ = marks.Select(m => Math.Round(Made.Apart(m, new Mark("", 0, 0, 0)))).Distinct().ToList();
        Assert.Single(out_);
        Assert.Equal(tasks == 1, out_[0] == 0);
    }

    public static TheoryData<string, int> Plans() => new()
    {
        { "chain", 1 }, { "chain", 2 }, { "chain", 7 }, { "chain", 8 }, { "chain", 40 }, { "chain", 60 },
        { "wide", 2 }, { "wide", 21 },
        { "loose", 5 }, { "loose", 30 },
        { "diamond", 12 }, { "backwards", 9 },
    };

    private static WorldView PlanOf(string shape, int steps) => shape switch
    {
        "chain" => MadePlan.Chain(steps),
        "wide" => MadePlan.Wide(steps),
        "loose" => MadePlan.World(steps, _ => []),
        // Threes: the first of each after the last of the one before, the other two after the first, a gate after both.
        "diamond" => MadePlan.World(steps, s => (s % 4) switch { 0 => s == 0 ? [] : [s - 1], 3 => [s - 1, s - 2], var n => [s - n] }, gate: s => s % 4 == 3, tasks: s => s % 3),
        // Written last step first: each comes after the one written after it.
        _ => MadePlan.World(steps, s => s == steps - 1 ? [] : [s + 1], gate: s => s == 0),
    };

    [Theory]
    [MemberData(nameof(Plans))]
    public void A_plans_scene_holds_each_step_as_large_as_a_task_and_a_later_step_stands_lower(string shape, int steps)
    {
        var world = PlanOf(shape, steps);

        var layout = InScene.AssertSound(world, MadePlan.Plan, $"{shape} of {steps}");

        Assert.Equal(steps, layout.Marks.Count);
        Assert.All(layout.Marks, m => Assert.Equal(PlaneLayout.TaskRadius, m.R));
        Assert.All(world.Links, link =>
        {
            var (before, after) = (layout.Find(link.From)!, layout.Find(link.To)!);
            Assert.True(after.Y - after.R > before.Y + before.R, $"{link.To} does not stand lower than {link.From}");
        });
    }

    [Theory]
    [InlineData("chain", 7)]
    [InlineData("wide", 6)]
    [InlineData("diamond", 8)]
    [InlineData("backwards", 7)]
    public void In_a_plans_scene_a_step_stands_in_a_lower_row_the_more_steps_lead_to_it(string shape, int steps)
    {
        var world = PlanOf(shape, steps);
        var layout = PlaneLayout.Of(world, MadePlan.Plan);
        var depths = MadePlan.Depths(world);

        var rows = depths.GroupBy(d => d.Value).OrderBy(g => g.Key).Select(g => g.Select(d => layout.Find(d.Key)!.Y).Distinct().ToList()).ToList();

        Assert.All(rows, ys => Assert.Single(ys));
        Assert.Equal(rows.Select(ys => ys[0]).Order(), rows.Select(ys => ys[0]));
        Assert.Equal(rows.Count, rows.Select(ys => ys[0]).Distinct().Count());
    }

    [Fact]
    public void A_plan_of_many_steps_in_a_chain_stands_in_one_line_from_the_top_down()
    {
        var layout = PlaneLayout.Of(MadePlan.Chain(40), MadePlan.Plan);
        var marks = Enumerable.Range(0, 40).Select(s => layout.Find(MadePlan.Step(s))!).ToList();

        Assert.All(marks, m => Assert.Equal(0, m.X));
        Assert.Equal(marks.Select(m => m.Y).Order(), marks.Select(m => m.Y));
        Assert.Equal(40, marks.Select(m => m.Y).Distinct().Count());
    }

    /// <summary>A plan's world with mends of its branch, each linked to the step given, where one is given.</summary>
    private static WorldView Mended(WorldView plan, int? gate, params string[] mends) => new(
        [.. plan.Nodes, .. mends.Select(m => new WorldNode { Id = Made.TaskId("r", m), Kind = NodeKind.Task, Label = m, Parent = MadePlan.Plan, Repository = "r", TaskId = m, Live = true, State = NodeState.Running })],
        [.. plan.Links, .. gate is { } step ? mends.Select(m => new WorldLink(Made.TaskId("r", m), MadePlan.Step(step), LinkKind.ComesBefore, LinkState.Waiting)) : []]);

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(8)]
    [InlineData(11)]
    public void Each_mend_of_a_gate_stands_in_the_row_just_above_it_with_a_line_however_long_the_plan(int gate)
    {
        var world = Mended(MadePlan.World(12, s => s == 0 ? [] : [s - 1], gate: s => s == gate), gate, "one", "two");

        // Sound holds that the two do not overlap, nor either a step of their row.
        var layout = InScene.AssertSound(world, MadePlan.Plan);
        var rows = layout.Marks.Select(m => m.Y).Distinct().Order().ToList();

        var above = rows[rows.IndexOf(layout.Find(MadePlan.Step(gate))!.Y) - 1];
        Assert.All(new[] { "one", "two" }, mend =>
        {
            var id = Made.TaskId("r", mend);
            Assert.Equal(above, layout.Find(id)!.Y);
            Assert.NotNull(layout.WayOf(world.Links.Single(l => l.From == id).Id));
        });
    }

    [Fact]
    public void A_mend_that_holds_up_no_step_stands_beneath_the_steps()
    {
        var world = Mended(MadePlan.Chain(6), null, "mend");

        var layout = InScene.AssertSound(world, MadePlan.Plan);

        Assert.All(Enumerable.Range(0, 6), s => Assert.True(layout.Find(Made.TaskId("r", "mend"))!.Y > layout.Find(MadePlan.Step(s))!.Y));
    }

    [Fact]
    public void A_gate_written_before_a_step_of_its_row_still_stands_after_it()
    {
        var world = MadePlan.World(4, s => s == 0 ? [] : [0], gate: s => s == 1);
        var layout = PlaneLayout.Of(world, MadePlan.Plan);

        var gate = layout.Find(MadePlan.Step(1))!;
        Assert.All(new[] { 2, 3 }, s => Assert.True(layout.Find(MadePlan.Step(s)) is { } other && other.Y == gate.Y && other.X < gate.X));
    }

    [Fact]
    public void The_steps_of_the_plans_mock_scene_stand_in_the_rows_their_document_gives()
    {
        var world = Scenes.Load("plans")!.World;
        var plan = world.Nodes.First(n => n is { Kind: NodeKind.Plan, Live: true });
        var layout = InScene.AssertSound(world, plan.Id);
        Mark At(string letter) => layout.Find(world.Children(plan.Id).Single(s => s.Letter == letter).Id)!;

        Assert.Equal(At("a").Y, At("b").Y);
        Assert.Equal(At("c").Y, At("d").Y);
        Assert.Equal(At("f").Y, At("g").Y);
        Assert.Equal(new[] { "a", "c", "e", "f", "h" }.Select(l => At(l).Y).Order(), new[] { "a", "c", "e", "f", "h" }.Select(l => At(l).Y));
        Assert.Equal(5, new[] { "a", "c", "e", "f", "h" }.Select(l => At(l).Y).Distinct().Count());
        Assert.True(At("a").X < At("b").X && At("c").X < At("d").X);
        Assert.Empty(Crossing(world, layout));
    }
}

public class PlaneTopSceneTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, 4)]
    [InlineData(3, 9)]
    public void A_plan_that_runs_takes_one_place_as_large_as_a_task_and_its_steps_and_their_tasks_have_no_mark(int tasksOfAStep, int loose)
    {
        var world = MadePlan.World(8, s => s == 0 ? [] : [s - 1], gate: s => s == 7, tasks: _ => tasksOfAStep, loose: loose);

        var layout = InScene.AssertTopSound(world, "a plan that runs");

        Assert.Equal(PlaneLayout.TaskRadius, layout.Find(MadePlan.Plan)!.R);
        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.PlanStep), step => Assert.Null(layout.Find(step.Id)));
        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Task && n.Parent != "r"), task => Assert.Null(layout.Find(task.Id)));
        Assert.Equal(loose, world.Nodes.Count(n => n.Kind == NodeKind.Task && layout.Find(n.Id) is { R: PlaneLayout.TaskRadius }));
        Assert.Equal(["r", WorldView.DeskNodeId("r"), MadePlan.Plan], layout.Marks.Select(m => m.Id).Where(id => !id.Contains("loose", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 0)]
    [InlineData(12, 6)]
    public void A_region_is_no_larger_for_what_its_tasks_hold(int parts, int attempts)
    {
        var bare = PlaneLayout.Of(Made.World(new Shape("r", 9, 5, Parts: 0), new Shape("s", 2, 0, Parts: 0)));
        var full = PlaneLayout.Of(Made.World(new Shape("r", 9, 5, parts, attempts), new Shape("s", 2, 0, parts, attempts)));

        Assert.Equal(bare.Regions, full.Regions);
        Assert.Equal(bare.Bounds, full.Bounds);
        Assert.Equal(bare.Marks.OrderBy(m => m.Id, StringComparer.Ordinal), full.Marks.OrderBy(m => m.Id, StringComparer.Ordinal));
    }

    [Fact]
    public void A_region_is_no_larger_for_the_steps_and_tasks_of_its_plan()
    {
        var bare = PlaneLayout.Of(MadePlan.World(0, _ => [], loose: 4));
        var full = PlaneLayout.Of(MadePlan.World(40, s => s == 0 ? [] : [s - 1], tasks: _ => 3, loose: 4));

        Assert.Equal(bare.Regions, full.Regions);
        Assert.Equal(bare.Marks.OrderBy(m => m.Id, StringComparer.Ordinal), full.Marks.OrderBy(m => m.Id, StringComparer.Ordinal));
    }
}
