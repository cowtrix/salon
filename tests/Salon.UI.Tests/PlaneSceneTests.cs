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

    public static bool Within(Bound bound, Mark m) => bound.Square
        ? m.X - m.R >= bound.Box.X - Rounding && m.X + m.R <= bound.Box.X + bound.Box.Width + Rounding
            && m.Y - m.R >= bound.Box.Y - Rounding && m.Y + m.R <= bound.Box.Y + bound.Box.Height + Rounding
        : Math.Sqrt(Math.Pow(m.X - bound.Box.CentreX, 2) + Math.Pow(m.Y - bound.Box.CentreY, 2)) + m.R <= (bound.Box.Width / 2) + Rounding;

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
    /// overlapping, each wholly inside the bound, and the same when worked out again.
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

        var picture = layout.Bounds;
        Assert.True(picture.X < bound.Box.X && picture.Y < bound.Box.Y
            && picture.X + picture.Width > bound.Box.X + bound.Box.Width && picture.Y + picture.Height > bound.Box.Y + bound.Box.Height, $"{what}: the picture does not hold the bound");

        var again = PlaneLayout.Of(world, scope);
        Assert.Equal(bound, again.Bound);
        Assert.Equal(layout.Marks.OrderBy(m => m.Id, StringComparer.Ordinal), again.Marks.OrderBy(m => m.Id, StringComparer.Ordinal));
        Assert.Equal(picture, again.Bounds);
        return layout;
    }

    /// <summary>The top: no bound, and no two marks of it overlapping, the repository's own left out where a Desk stands on it.</summary>
    public static PlaneLayout AssertTopSound(WorldView world, string what)
    {
        var layout = PlaneLayout.Of(world);
        Assert.Null(layout.Bound);
        Assert.Null(layout.Scope);
        var marks = layout.Marks.Where(m => !(world.Find(m.Id) is { Kind: NodeKind.Repository } && world.Find(WorldView.DeskNodeId(m.Id)) is not null))
            .Concat(layout.Regions.Select(r => r.Earlier).OfType<Mark>());
        AssertApart(marks, what);
        Assert.Equal(layout.Marks.OrderBy(m => m.Id, StringComparer.Ordinal), PlaneLayout.Of(world).Marks.OrderBy(m => m.Id, StringComparer.Ordinal));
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
            new() { Id = Plan, Kind = NodeKind.Plan, Label = "TST-PL-1 A plan", Address = "TST-PL-1", Parent = WorldView.DeskNodeId("r"), Repository = "r", Live = live, State = live ? NodeState.Running : NodeState.Passed },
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
            world.Nodes.Where(n => n.Kind is NodeKind.Plan or NodeKind.PlanStep or NodeKind.Task && world.Children(n.Id).Any()).Select(n => n.Id),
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

    [Fact]
    public void A_scene_is_drawn_about_the_middle_of_its_bound_and_its_picture_keeps_room_about_the_bound_and_over_it_for_the_name()
    {
        var world = Made.World(new Shape("r", 3, 0, Parts: 5));
        var layout = PlaneLayout.Of(world, Made.TaskId("r", "L01"));
        var box = layout.Bound!.Box;

        Assert.Equal((0, 0), (box.CentreX, box.CentreY));
        Assert.Equal(box.Width, box.Height);
        Assert.Equal(
            new Box(box.X - PlaneLayout.BoundMargin, box.Y - PlaneLayout.BoundMargin - PlaneLayout.NameHeader, box.Width + (2 * PlaneLayout.BoundMargin), box.Height + (2 * PlaneLayout.BoundMargin) + PlaneLayout.NameHeader),
            layout.Bounds);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(30)]
    public void A_tasks_scene_holds_its_parts_at_part_size_clockwise_from_the_top_with_the_top_left_clear(int parts)
    {
        var world = Made.World(new Shape("r", 2, 1, Parts: parts));
        var task = Made.TaskId("r", "L00");

        var layout = InScene.AssertSound(world, task);
        var marks = Enumerable.Range(0, parts).Select(p => layout.Find($"{task}/p{p}")!).ToList();

        Assert.All(marks, m => Assert.Equal(PlaneLayout.PartRadius, m.R));
        if (parts == 1)
        {
            Assert.Equal((0, 0), (marks[0].X, marks[0].Y));
            return;
        }

        // The angle from straight up, clockwise: it grows from part to part and none stands at the top.
        var turns = marks.Select(m => (Math.Atan2(m.X, -m.Y) + (2 * Math.PI)) % (2 * Math.PI)).ToList();
        Assert.Equal(turns.Order(), turns);
        Assert.Equal(turns.Count, turns.Distinct().Count());
        Assert.True(turns[0] > 0.2 && turns[^1] < (2 * Math.PI) - 0.2, "a part stands where the flow comes in and goes out");
        Assert.Equal(turns[0], (2 * Math.PI) - turns[^1], 2);
        var ring = Made.Apart(marks[0], new Mark("", 0, 0, 0));
        Assert.All(marks, m => Assert.Equal(ring, Made.Apart(m, new Mark("", 0, 0, 0)), 1));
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
    [InlineData(6)]
    public void An_agent_with_attempts_is_one_mark_of_its_tasks_scene_and_an_attempt_has_none(int attempts)
    {
        var world = Made.World(new Shape("r", 2, 0, Parts: 3, Attempts: attempts));
        var task = Made.TaskId("r", "L01");

        var layout = InScene.AssertSound(world, task);

        Assert.Equal([$"{task}/p0", $"{task}/p1", $"{task}/p2"], layout.Marks.Select(m => m.Id));
        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Attempt), n => Assert.Null(layout.Find(n.Id)));
        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Attempt), n => Assert.Null(PlaneLayout.Of(world).Find(n.Id)));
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
    public void A_plans_scene_holds_each_step_as_large_as_a_task_and_no_step_stands_before_one_it_comes_after(string shape, int steps)
    {
        var world = PlanOf(shape, steps);

        var layout = InScene.AssertSound(world, MadePlan.Plan, $"{shape} of {steps}");

        Assert.Equal(steps, layout.Marks.Count);
        Assert.All(layout.Marks, m => Assert.Equal(PlaneLayout.TaskRadius, m.R));
        Assert.All(world.Links, link =>
        {
            var (before, after) = (layout.Find(link.From)!, layout.Find(link.To)!);
            Assert.True(after.X > before.X || after.Y - after.R >= before.Y + before.R, $"{link.To} stands before {link.From}");
        });
    }

    [Theory]
    [InlineData("chain", 7)]
    [InlineData("wide", 6)]
    [InlineData("diamond", 8)]
    [InlineData("backwards", 7)]
    public void In_one_band_of_a_plans_scene_a_step_stands_further_right_the_more_steps_lead_to_it(string shape, int steps)
    {
        var world = PlanOf(shape, steps);
        var layout = PlaneLayout.Of(world, MadePlan.Plan);
        var depths = MadePlan.Depths(world);

        var columns = depths.GroupBy(d => d.Value).OrderBy(g => g.Key).Select(g => g.Select(d => layout.Find(d.Key)!.X).Distinct().ToList()).ToList();

        Assert.All(columns, xs => Assert.Single(xs));
        Assert.Equal(columns.Select(xs => xs[0]).Order(), columns.Select(xs => xs[0]));
        Assert.Equal(columns.Count, columns.Select(xs => xs[0]).Distinct().Count());
        Assert.All(world.Links, link => Assert.True(layout.Find(link.To)!.X > layout.Find(link.From)!.X));
    }

    [Fact]
    public void A_plan_of_many_steps_in_a_row_goes_on_in_a_band_beneath_as_lines_of_text_do()
    {
        var world = MadePlan.Chain(40);
        var layout = PlaneLayout.Of(world, MadePlan.Plan);
        var marks = Enumerable.Range(0, 40).Select(s => layout.Find(MadePlan.Step(s))!).ToList();

        var bands = marks.Select(m => m.Y).Distinct().ToList();
        Assert.True(bands.Count > 1);
        Assert.Equal(bands.Order(), bands);
        for (var s = 1; s < marks.Count; s++)
        {
            Assert.True(marks[s].Y == marks[s - 1].Y ? marks[s].X > marks[s - 1].X : marks[s].Y > marks[s - 1].Y && marks[s].X < marks[s - 1].X, $"step {s} is out of its place");
        }

        var box = layout.Bound!.Box;
        Assert.True(box.Width < 40 * 2 * PlaneLayout.TaskRadius, "forty steps stand in one row");
    }

    [Theory]
    [InlineData("diamond", 8)]
    [InlineData("chain", 5)]
    public void A_gate_is_the_lowest_of_its_column(string shape, int steps)
    {
        var world = PlanOf(shape, steps);
        var layout = PlaneLayout.Of(world, MadePlan.Plan);
        var gates = world.Nodes.Where(n => n.Marks.Contains("gate")).ToList();

        Assert.NotEmpty(gates);
        Assert.All(gates, gate => Assert.All(layout.Marks.Where(m => m.X == layout.Find(gate.Id)!.X), m => Assert.True(m.Y <= layout.Find(gate.Id)!.Y)));
    }

    [Fact]
    public void A_gate_written_before_a_step_of_its_column_still_stands_beneath_it()
    {
        var world = MadePlan.World(4, s => s == 0 ? [] : [0], gate: s => s == 1);
        var layout = PlaneLayout.Of(world, MadePlan.Plan);

        var gate = layout.Find(MadePlan.Step(1))!;
        Assert.All(new[] { 2, 3 }, s => Assert.True(layout.Find(MadePlan.Step(s)) is { } other && other.X == gate.X && other.Y < gate.Y));
    }

    [Fact]
    public void The_steps_of_the_plans_mock_scene_stand_in_the_columns_their_document_gives()
    {
        var world = Scenes.Load("plans")!.World;
        var plan = world.Nodes.First(n => n is { Kind: NodeKind.Plan, Live: true });
        var layout = InScene.AssertSound(world, plan.Id);
        Mark At(string letter) => layout.Find(world.Children(plan.Id).Single(s => s.Letter == letter).Id)!;

        Assert.Equal(At("a").X, At("b").X);
        Assert.Equal(At("c").X, At("d").X);
        Assert.Equal(At("f").X, At("g").X);
        Assert.Equal(new[] { "a", "c", "e", "f", "h" }.Select(l => At(l).X).Order(), new[] { "a", "c", "e", "f", "h" }.Select(l => At(l).X));
        Assert.Equal(5, new[] { "a", "c", "e", "f", "h" }.Select(l => At(l).X).Distinct().Count());
        Assert.True(At("a").Y < At("b").Y && At("c").Y < At("d").Y);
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

    [Fact]
    public void A_plan_that_runs_stands_on_the_ring_before_the_live_tasks()
    {
        var world = MadePlan.World(2, _ => [], loose: 3);
        var layout = PlaneLayout.Of(world);
        var centre = layout.Find("r")!;
        double Turn(string id) => (Math.Atan2(layout.Find(id)!.Y - centre.Y, layout.Find(id)!.X - centre.X) - (Math.PI / 2) + (4 * Math.PI)) % (2 * Math.PI);

        // Loose tasks are made newest first; the oldest comes first round the circle.
        string[] round = [MadePlan.Plan, Made.TaskId("r", "loose02"), Made.TaskId("r", "loose01"), Made.TaskId("r", "loose00")];

        Assert.Equal(round, round.OrderBy(Turn));
        Assert.Single(round.Select(id => Math.Round(Made.Apart(centre, layout.Find(id)!))).Distinct());
    }

    [Fact]
    public void A_plan_that_has_ended_is_small_and_what_it_holds_has_no_mark()
    {
        var world = MadePlan.World(3, _ => [], tasks: _ => 2, live: false);
        var layout = PlaneLayout.Of(world);

        Assert.Equal(PlaneLayout.FinishedRadius, layout.Find(MadePlan.Plan)!.R);
        Assert.Equal(["r", WorldView.DeskNodeId("r"), MadePlan.Plan], layout.Marks.Select(m => m.Id));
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
