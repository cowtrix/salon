using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

/// <summary>One repository of a made-up world: its live and finished tasks, and what each task holds.</summary>
internal sealed record Shape(string Key, int Live, int Finished, int Parts = 3, int Attempts = 0, int Boards = 0, bool Desk = true);

public class PlaneRegionCircleTests
{
    private const double Rounding = 0.05;

    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    public static TheoryData<int, int, int, string> Shapes()
    {
        var data = new TheoryData<int, int, int, string>();
        foreach (var live in new[] { 0, 1, 7, 30, 50 })
        {
            foreach (var finished in new[] { 0, 4, 25 })
            {
                foreach (var parts in new[] { 0, 3 })
                {
                    foreach (var scenes in new[] { "none", "first", "all" })
                    {
                        data.Add(live, finished, parts, scenes);
                    }
                }
            }
        }

        return data;
    }

    private static List<Mark> Drawn(WorldView world, PlaneLayout layout, Region region)
    {
        var marks = layout.Marks.Where(m => Made.RepositoryOf(m.Id) == region.Repository).ToList();
        if (world.Find(WorldView.DeskNodeId(region.Repository)) is not null)
        {
            marks.RemoveAll(m => m.Id == region.Repository);
        }

        if (region.Earlier is { } earlier)
        {
            marks.Add(earlier);
        }

        return marks;
    }

    private static void AssertCircle(WorldView world, PlaneLayout layout, string what)
    {
        foreach (var region in layout.Regions)
        {
            var (cx, cy, radius) = (region.Box.CentreX, region.Box.CentreY, region.Box.Width / 2);
            var marks = Drawn(world, layout, region);
            Assert.NotEmpty(marks);
            Assert.All(marks, m => Assert.True(
                Math.Sqrt(Math.Pow(m.X - cx, 2) + Math.Pow(m.Y - cy, 2)) + m.R <= radius + Rounding,
                $"{what}: {m.Id} leaves the circle of {region.Repository}"));

            // The name is set along an arc outside the circle, so no mark inside the circle can lie under it.
        }
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Every_mark_of_a_mock_scene_lies_in_the_circle_of_its_repository_at_the_top_and_in_its_bound_in_a_scene(string scene)
    {
        var world = Scenes.Load(scene)!.World;

        AssertCircle(world, PlaneLayout.Of(world), $"{scene}, the top");
        Assert.All(InScene.Holders(world), id => InScene.AssertSound(world, id, $"{scene}, {id}"));
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Every_mark_of_a_made_up_repository_lies_in_its_circle_and_every_mark_of_a_scene_in_its_bound(int live, int finished, int parts, string scenes)
    {
        var world = Made.World(new Shape("r", live, finished, parts, Attempts: parts > 0 ? 2 : 0), new Shape("s", 3, 2, parts), new Shape("t", 1, 0, parts, Desk: false), new Shape("a-repository-with-a-long-name", 2, 1, parts));
        var holders = InScene.Holders(world);
        var into = scenes switch
        {
            "first" => holders.Where(id => id == Made.TaskId("r", live > 0 ? "L00" : "F00")).ToList(),
            "all" => holders,
            _ => [],
        };

        AssertCircle(world, PlaneLayout.Of(world), $"{live}/{finished}/{parts}");
        Assert.Equal(parts == 0 ? 0 : live + finished + 5 + 1 + 3, holders.Count);
        Assert.Equal(scenes == "none" || parts == 0 ? 0 : scenes == "all" ? holders.Count : live + finished > 0 ? 1 : 0, into.Count);
        Assert.All(into, id => InScene.AssertSound(world, id, $"{live}/{finished}/{parts}, {id}"));
    }

    [Fact]
    public void A_repository_with_a_single_task_of_many_parts_fits_its_circle_and_the_tasks_scene_its_bound()
    {
        var world = Made.World(new Shape("r", 1, 0, Parts: 12, Attempts: 6));

        AssertCircle(world, PlaneLayout.Of(world), "twelve parts, the top");
        Assert.Equal(12, InScene.AssertSound(world, Made.TaskId("r", "L00")).Marks.Count);
    }
}

internal static class Made
{
    public static readonly DateTimeOffset Clock = new(2031, 3, 4, 5, 6, 7, TimeSpan.Zero);

    /// <summary>
    /// Live tasks are <c>key/L00</c> (oldest) and on; finished ones are <c>key/F00</c> (newest) and on. The world
    /// lists each repository's tasks newest first, as the real one does.
    /// </summary>
    public static WorldView World(params Shape[] shapes)
    {
        var nodes = new List<WorldNode>();
        foreach (var shape in shapes)
        {
            var key = shape.Key;
            nodes.Add(new WorldNode { Id = key, Kind = NodeKind.Repository, Label = key, Repository = key });
            if (shape.Desk)
            {
                nodes.Add(new WorldNode { Id = WorldView.DeskNodeId(key), Kind = NodeKind.Desk, Label = "Desk", Parent = key, Repository = key });
            }

            for (var b = 0; b < shape.Boards; b++)
            {
                nodes.Add(new WorldNode { Id = WorldView.BoardNodeId(key, $"b{b}"), Kind = NodeKind.Board, Label = $"b{b}", Parent = key, Repository = key });
            }

            var tasks = Enumerable.Range(0, shape.Live).Select(i => ($"L{i:00}", true, Clock.AddMinutes(i)))
                .Concat(Enumerable.Range(0, shape.Finished).Select(i => ($"F{i:00}", false, Clock.AddHours(-1 - i))))
                .OrderByDescending(t => t.Item3);
            foreach (var (name, live, at) in tasks)
            {
                var id = WorldView.TaskNodeId(key, name);
                nodes.Add(new WorldNode { Id = id, Kind = NodeKind.Task, Label = $"Task {name}", Parent = key, Repository = key, TaskId = name, Live = live, ChangedAt = at, State = live ? NodeState.Running : NodeState.Passed });
                for (var p = 0; p < shape.Parts; p++)
                {
                    var part = $"{id}/p{p}";
                    nodes.Add(new WorldNode { Id = part, Kind = NodeKind.Agent, Label = $"p{p}", Parent = id, Repository = key, TaskId = name, State = NodeState.Running });
                    for (var a = 0; a < shape.Attempts; a++)
                    {
                        nodes.Add(new WorldNode { Id = $"{part}/a{a}", Kind = NodeKind.Attempt, Label = $"a{a}", Parent = part, Repository = key, TaskId = name, Attempt = a + 1 });
                    }
                }
            }
        }

        return new WorldView(nodes, []);
    }

    public static string TaskId(string repository, string name) => WorldView.TaskNodeId(repository, name);

    public static double Apart(Mark a, Mark b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    public static string RepositoryOf(string markId) => markId.Split('/')[0];
}

public class PlaneLayoutTests
{
    /// <summary>Marks are rounded to hundredths, so touching circles may differ from the sum of their radii by that much.</summary>
    private const double Rounding = 0.05;

    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    private static MockWorld Load(string name) => Scenes.Load(name)!;

    private static double Apart(Mark a, Mark b) => Made.Apart(a, b);

    private static IEnumerable<WorldNode> Tasks(WorldView world) => world.Nodes.Where(n => n.Kind == NodeKind.Task);

    private static string Named(int live, string which) => Made.TaskId("r", which switch
    {
        "first" => "L00",
        "middle" => $"L{live / 2:00}",
        _ => $"L{live - 1:00}",
    });

    /// <summary>Every mark a region draws, the repository's own mark left out where a Desk stands in its place.</summary>
    private static List<Mark> Drawn(WorldView world, PlaneLayout layout, Region region)
    {
        var marks = layout.Marks.Where(m => Made.RepositoryOf(m.Id) == region.Repository).ToList();
        if (world.Find(WorldView.DeskNodeId(region.Repository)) is not null)
        {
            marks.RemoveAll(m => m.Id == region.Repository);
        }

        if (region.Earlier is { } earlier)
        {
            marks.Add(earlier);
        }

        return marks;
    }

    private static bool Inside(Box box, Mark m) =>
        m.X - m.R >= box.X && m.X + m.R <= box.X + box.Width && m.Y - m.R >= box.Y && m.Y + m.R <= box.Y + box.Height;

    private static bool Meets(Box a, Box b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    /// <summary>The top: no two marks of a region overlap, every mark lies in its region's box, and no region meets another.</summary>
    private static void AssertSeparate(WorldView world, PlaneLayout layout, string what)
    {
        Assert.Null(layout.Bound);
        foreach (var region in layout.Regions)
        {
            var marks = Drawn(world, layout, region);
            Assert.All(marks, m => Assert.True(Inside(region.Box, m), $"{what}: {m.Id} leaves its region"));
            for (var i = 0; i < marks.Count; i++)
            {
                for (var j = i + 1; j < marks.Count; j++)
                {
                    var (a, b) = (marks[i], marks[j]);
                    Assert.True(Apart(a, b) >= a.R + b.R - Rounding, $"{what}: {a.Id} (r {a.R}) and {b.Id} (r {b.R}) are {Apart(a, b):0.0} apart");
                }
            }

            foreach (var other in layout.Regions.Where(r => r != region))
            {
                Assert.False(Meets(region.Box, other.Box), $"{what}: the regions of {region.Repository} and {other.Repository} overlap");
                Assert.All(marks, m => Assert.False(Meets(other.Box, new Box(m.X - m.R, m.Y - m.R, 2 * m.R, 2 * m.R)), $"{what}: {m.Id} lies in the region of {other.Repository}"));
            }
        }
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void The_same_world_gives_the_same_layout(string name)
    {
        var one = PlaneLayout.Of(Load(name).World);
        var other = PlaneLayout.Of(Load(name).World);

        Assert.NotEmpty(one.Marks);
        Assert.Equal(one.Marks.OrderBy(m => m.Id, StringComparer.Ordinal), other.Marks.OrderBy(m => m.Id, StringComparer.Ordinal));
        Assert.Equal(one.Regions, other.Regions);
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Regions_follow_the_lists_order_and_do_not_overlap(string name)
    {
        var world = Load(name);
        var layout = PlaneLayout.Of(world.World);

        Assert.Equal(world.Repositories.Select(r => r.Key), layout.Regions.Select(r => r.Repository));
        foreach (var a in layout.Regions)
        {
            Assert.All(layout.Regions.Where(b => b != a), b => Assert.False(Meets(a.Box, b.Box)));
            Assert.Same(a, layout.RegionAt(a.Box.CentreX, a.Box.CentreY));
            Assert.Same(a, layout.RegionOf(a.Repository));
        }
    }

    [Fact]
    public void A_fifth_repository_begins_a_second_row()
    {
        var world = new WorldView(Enumerable.Range(1, 6).Select(n => new WorldNode { Id = $"r{n}", Kind = NodeKind.Repository }), []);

        var regions = PlaneLayout.Of(world).Regions;

        Assert.Equal(regions[0].Box.Y, regions[3].Box.Y);
        Assert.Equal(regions[0].Box.X, regions[4].Box.X);
        Assert.True(regions[4].Box.Y >= regions[0].Box.Y + regions[0].Box.Height);
        Assert.Equal("r6", PlaneLayout.Of(world).RegionAt(regions[5].Box.CentreX, regions[5].Box.Y + 9000)!.Repository);
        Assert.Null(PlaneLayout.Empty.RegionAt(0, 0));
    }

    [Fact]
    public void A_region_is_as_large_as_what_is_in_it_and_a_row_is_as_high_as_its_largest()
    {
        var world = Made.World(new Shape("small", 1, 0), new Shape("big", 120, 0), new Shape("mid", 30, 0), new Shape("also", 1, 0), new Shape("next", 1, 0));

        var regions = PlaneLayout.Of(world).Regions;

        var widths = string.Join(", ", regions.Select(r => r.Box.Width));
        Assert.True(regions[1].Box.Width > regions[2].Box.Width, widths);
        Assert.True(regions[2].Box.Width > regions[0].Box.Width, widths);
        Assert.Equal(regions[0].Box.Width, regions[3].Box.Width);
        Assert.Equal(regions[0].Box.Y, regions[1].Box.Y);
        Assert.True(regions[4].Box.Y >= regions[1].Box.Y + regions[1].Box.Height);
        Assert.True(regions[1].Box.X > regions[0].Box.X + regions[0].Box.Width, "two regions of a row touch");
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void A_desk_or_the_repositorys_mark_is_at_each_centre(string name)
    {
        var world = Load(name).World;
        var layout = PlaneLayout.Of(world);

        Assert.All(layout.Regions, region =>
        {
            var centre = layout.Find(region.Repository)!;
            Assert.Equal((region.Box.CentreX, region.Box.CentreY), (centre.X, centre.Y));
            if (world.Find(WorldView.DeskNodeId(region.Repository)) is { } desk)
            {
                Assert.Equal(centre with { Id = desk.Id }, layout.Find(desk.Id));
            }
        });
    }

    [Fact]
    public void Every_live_task_the_twenty_newest_finished_and_an_earlier_mark_have_a_place_and_the_rest_have_none()
    {
        var world = Made.World(new Shape("r", 30, 25, Boards: 2));

        var layout = PlaneLayout.Of(world);

        var region = Assert.Single(layout.Regions);
        Assert.NotNull(layout.Find("r"));
        Assert.NotNull(layout.Find(WorldView.DeskNodeId("r")));
        Assert.All(Enumerable.Range(0, 2), b => Assert.NotNull(layout.Find(WorldView.BoardNodeId("r", $"b{b}"))));
        Assert.All(Enumerable.Range(0, 30), i => Assert.Equal(PlaneLayout.TaskRadius, layout.Find(Made.TaskId("r", $"L{i:00}"))!.R));
        Assert.All(Enumerable.Range(0, 20), i => Assert.Equal(PlaneLayout.FinishedRadius, layout.Find(Made.TaskId("r", $"F{i:00}"))!.R));
        Assert.All(Enumerable.Range(20, 5), i => Assert.Null(layout.Find(Made.TaskId("r", $"F{i:00}"))));
        Assert.Equal(5, region.EarlierCount);
        Assert.NotNull(region.Earlier);
        Assert.Equal("r/@earlier", region.Earlier.Id);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5, 0)]
    [InlineData(20, 0)]
    [InlineData(21, 1)]
    public void The_earlier_mark_is_there_only_when_finished_tasks_are_behind_it(int finished, int behind)
    {
        var region = Assert.Single(PlaneLayout.Of(Made.World(new Shape("r", 3, finished))).Regions);

        Assert.Equal(behind, region.EarlierCount);
        Assert.Equal(behind > 0, region.Earlier is not null);
    }

    [Theory]
    [InlineData(48)]
    [InlineData(49)]
    [InlineData(80)]
    public void No_live_task_is_left_without_a_mark_for_want_of_room(int live)
    {
        var world = Made.World(new Shape("r", live, 0));

        var layout = PlaneLayout.Of(world);

        Assert.Equal(live, Tasks(world).Count(t => layout.Find(t.Id) is not null));
        AssertSeparate(world, layout, $"{live} live");
    }

    [Fact]
    public void Tasks_step_out_over_more_rings_when_one_ring_is_too_tight_for_all()
    {
        var few = Made.World(new Shape("r", 6, 0));
        var many = Made.World(new Shape("r", 50, 0));

        int Rings(WorldView world)
        {
            var layout = PlaneLayout.Of(world);
            var centre = layout.Find("r")!;
            return Tasks(world).Select(t => Math.Round(Apart(centre, layout.Find(t.Id)!) / 10)).Distinct().Count();
        }

        Assert.Equal(1, Rings(few));
        Assert.True(Rings(many) > 1);
    }

    /// <summary>The tasks as they come going round: the innermost ring first, each from the bottom on.</summary>
    private static List<string> Round(PlaneLayout layout, IEnumerable<string> ids)
    {
        var centre = layout.Find("r")!;
        return [.. ids.OrderBy(id => Math.Round(Apart(centre, layout.Find(id)!) / 10))
            .ThenBy(id =>
            {
                var m = layout.Find(id)!;
                return (Math.Atan2(m.Y - centre.Y, m.X - centre.X) - (Math.PI / 2) + (4 * Math.PI)) % (2 * Math.PI);
            })];
    }

    [Fact]
    public void Live_tasks_go_round_oldest_first_and_the_finished_ones_stand_apart_in_their_own_share()
    {
        var world = Made.World(new Shape("r", 9, 5));
        var layout = PlaneLayout.Of(world);
        var centre = layout.Find("r")!;
        var live = Enumerable.Range(0, 9).Select(i => Made.TaskId("r", $"L{i:00}")).ToList();
        Assert.Equal(live, Round(layout, live));
        double FromBottom(string id)
        {
            var m = layout.Find(id)!;
            return Math.Abs(Math.IEEERemainder(Math.Atan2(m.Y - centre.Y, m.X - centre.X) - (Math.PI / 2), 2 * Math.PI));
        }

        var finished = Enumerable.Range(0, 5).Select(i => Made.TaskId("r", $"F{i:00}")).ToList();
        Assert.True(finished.Max(FromBottom) < live.Min(FromBottom), "a finished task is among the live ones");
        Assert.True(layout.Find(Made.TaskId("r", "F00"))!.Y > centre.Y);
    }

    [Fact]
    public void A_board_stands_near_the_centre_and_overlaps_nothing()
    {
        var world = Made.World(new Shape("r", 9, 3, Boards: 3));
        var layout = PlaneLayout.Of(world);
        var centre = layout.Find("r")!;

        var boards = world.Nodes.Where(n => n.Kind == NodeKind.Board).Select(n => layout.Find(n.Id)!).ToList();

        Assert.Equal(3, boards.Count);
        Assert.All(boards, b => Assert.True(Apart(centre, b) > centre.R + b.R));
        Assert.All(boards, b => Assert.True(Apart(centre, b) < PlaneLayout.FirstRing - PlaneLayout.TaskRadius));
        AssertSeparate(world, layout, "boards");
    }

    [Fact]
    public async Task A_task_that_starts_is_given_a_mark_and_one_that_finishes_gets_a_small_one()
    {
        var world = Load("thirty-live");
        var before = PlaneLayout.Of(world.World);
        var gate = world.Tasks.First(t => t.Outcome == TaskOutcome.AwaitingGate);
        var id = $"demo/{gate.TaskId}";
        var started = await world.StartAsync("demo", "One more", "light", null);
        var grown = PlaneLayout.Of(world.World);

        Assert.Null(before.Find($"demo/{started.TaskId}"));
        Assert.Equal(PlaneLayout.TaskRadius, grown.Find($"demo/{started.TaskId}")!.R);
        Assert.Equal(PlaneLayout.TaskRadius, grown.Find(id)!.R);

        await world.DecideAsync("demo", gate.TaskId, true, "");

        Assert.Equal(PlaneLayout.FinishedRadius, PlaneLayout.Of(world.World).Find(id)!.R);
    }

    public static TheoryData<int, int> Counts()
    {
        var data = new TheoryData<int, int>();
        foreach (var live in new[] { 1, 9, 30, 50 })
        {
            foreach (var finished in new[] { 0, 5, 25 })
            {
                data.Add(live, finished);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Counts))]
    public void No_two_marks_of_a_region_overlap_and_none_lies_outside_its_region_or_in_another(int live, int finished)
    {
        var world = Made.World(new Shape("r", live, finished, Parts: 5), new Shape("s", 9, 3, Parts: 2), new Shape("t", 1, 0));

        AssertSeparate(world, PlaneLayout.Of(world), $"{live} live, {finished} finished");
    }

    [Theory]
    [MemberData(nameof(Counts))]
    public void The_scene_of_a_task_among_many_holds_its_parts_apart_and_inside_its_bound(int live, int finished)
    {
        var world = Made.World(new Shape("r", live, finished, Parts: 5), new Shape("s", 9, 3, Parts: 2), new Shape("t", 1, 0));

        foreach (var which in new[] { "first", "middle", "last" })
        {
            var layout = InScene.AssertSound(world, Named(live, which), $"{live} live, {finished} finished, {which}");
            Assert.Equal(5, layout.Marks.Count);
        }
    }

    [Fact]
    public void A_tasks_scene_among_many_holds_an_agent_with_attempts_as_one_mark_and_no_attempt()
    {
        var world = Made.World(new Shape("r", 30, 5, Parts: 4, Attempts: 4));
        var task = Made.TaskId("r", "L10");

        var layout = InScene.AssertSound(world, task);

        Assert.Equal(PlaneLayout.StepRadius, layout.Find($"{task}/p1")!.R);
        Assert.All(Enumerable.Range(0, 4), a => Assert.Null(layout.Find($"{task}/p1/a{a}")));
        AssertSeparate(world, PlaneLayout.Of(world), "the top");
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void The_marks_of_a_mock_scene_do_not_overlap_at_the_top_nor_in_the_scene_of_its_first_live_task(string name)
    {
        var world = Load(name).World;

        AssertSeparate(world, PlaneLayout.Of(world), name);
        var task = world.Nodes.FirstOrDefault(n => n is { Kind: NodeKind.Task, Live: true } && world.Children(n.Id).Any());
        if (task is not null)
        {
            InScene.AssertSound(world, task.Id, $"{name}, {task.Id}");
        }
    }

    [Fact]
    public void Parts_have_marks_only_in_their_tasks_scene_and_attempts_in_none()
    {
        var world = Made.World(new Shape("r", 9, 2, Parts: 3, Attempts: 2));
        var task = Made.TaskId("r", "L04");

        var top = PlaneLayout.Of(world);
        var scene = PlaneLayout.Of(world, task);

        Assert.All(world.Nodes.Where(n => n.Kind is NodeKind.Agent or NodeKind.Attempt), n => Assert.Null(top.Find(n.Id)));
        Assert.Equal(world.Children(task).Select(n => n.Id), scene.Marks.Select(m => m.Id));
        Assert.Equal(3, scene.Marks.Count);
        Assert.All(InScene.Holders(world), id => Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Attempt), n => Assert.Null(PlaneLayout.Of(world, id).Find(n.Id))));
    }

    [Fact]
    public void A_finished_tasks_scene_holds_its_parts_and_at_the_top_it_is_small()
    {
        var world = Made.World(new Shape("r", 3, 4, Parts: 2));
        var task = Made.TaskId("r", "F01");

        var layout = InScene.AssertSound(world, task);

        Assert.All(world.Children(task), n => Assert.Equal(PlaneLayout.StepRadius, layout.Find(n.Id)!.R));
        Assert.Equal(PlaneLayout.FinishedRadius, PlaneLayout.Of(world).Find(task)!.R);
    }

    [Theory]
    [InlineData(9, "middle")]
    [InlineData(30, "first")]
    [InlineData(30, "middle")]
    [InlineData(50, "last")]
    public void A_tasks_scene_holds_its_parts_at_part_size_and_no_other_task_and_the_top_holds_every_task_and_no_part(int live, string which)
    {
        var world = Made.World(new Shape("r", live, 25, Parts: 6));
        var task = Named(live, which);
        var top = PlaneLayout.Of(world);
        var layout = InScene.AssertSound(world, task);
        var parts = world.Children(task).Select(p => layout.Find(p.Id)!).ToList();

        Assert.Equal(6, parts.Count);
        Assert.All(parts, p => Assert.Equal(PlaneLayout.StepRadius, p.R));
        Assert.All(Tasks(world), n => Assert.Null(layout.Find(n.Id)));
        Assert.Null(layout.Find("r"));

        Assert.Equal(live + 20, Tasks(world).Count(n => top.Find(n.Id) is not null));
        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Agent), n => Assert.Null(top.Find(n.Id)));
    }

    [Theory]
    [InlineData(9)]
    [InlineData(50)]
    public void The_same_world_and_the_same_scope_give_the_same_layout(int live)
    {
        var task = Named(live, "middle");

        var one = PlaneLayout.Of(Made.World(new Shape("r", live, 8)), task);
        var other = PlaneLayout.Of(Made.World(new Shape("r", live, 8)), task);

        Assert.NotEmpty(one.Marks);
        Assert.Equal(one.Marks.OrderBy(m => m.Id, StringComparer.Ordinal), other.Marks.OrderBy(m => m.Id, StringComparer.Ordinal));
        Assert.Equal(one.Bound, other.Bound);
        Assert.Equal(one.Bounds, other.Bounds);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(30)]
    [InlineData(50)]
    public void Live_tasks_stand_in_order_round_the_centre_however_many(int live)
    {
        var layout = PlaneLayout.Of(Made.World(new Shape("r", live, 0)));
        var all = Enumerable.Range(0, live).Select(i => Made.TaskId("r", $"L{i:00}")).ToList();

        Assert.Equal(all, Round(layout, all));
    }

    [Fact]
    public void Reach_boxes_a_nodes_mark_or_in_its_scene_what_it_holds_and_gives_nothing_for_what_has_no_mark()
    {
        var world = Made.World(new Shape("r", 9, 25, Parts: 3));
        var task = Made.TaskId("r", "L03");
        var top = PlaneLayout.Of(world);
        var layout = PlaneLayout.Of(world, task);

        var reach = layout.Reach(world, task, 50)!.Value;
        var own = top.Reach(world, task, 50)!.Value;
        var marks = world.Children(task).Select(c => layout.Find(c.Id)!).ToList();

        Assert.Equal(3, marks.Count);
        Assert.Equal(marks.Min(m => m.X - m.R) - 50, reach.X, 1);
        Assert.Equal(marks.Max(m => m.X + m.R) + 50, reach.X + reach.Width, 1);
        Assert.Equal(marks.Min(m => m.Y - m.R) - 50, reach.Y, 1);
        Assert.Equal(marks.Max(m => m.Y + m.R) + 50, reach.Y + reach.Height, 1);
        Assert.Equal(2 * (PlaneLayout.TaskRadius + 50), own.Width, 1);
        Assert.Equal(top.Find(task)!.X - PlaneLayout.TaskRadius - 50, own.X, 1);
        Assert.Null(top.Reach(world, Made.TaskId("r", "F24"), 50));
        Assert.Null(layout.Reach(world, Made.TaskId("r", "L04"), 50));
        Assert.Null(top.Reach(world, "no/such", 50));
    }

    public static TheoryData<int, int, string> ManyParts()
    {
        var data = new TheoryData<int, int, string>();
        foreach (var parts in new[] { 12, 15 })
        {
            foreach (var which in new[] { "first", "middle", "last" })
            {
                data.Add(30, parts, which);
                data.Add(9, parts, which);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ManyParts))]
    public void A_tasks_scene_of_many_parts_holds_them_apart_and_inside_its_bound(int live, int parts, string which)
    {
        var world = Made.World(new Shape("r", live, 5, Parts: parts));

        var layout = InScene.AssertSound(world, Named(live, which), $"{parts} parts, {which}");

        Assert.Equal(parts, layout.Marks.Count);
        AssertSeparate(world, PlaneLayout.Of(world), $"{parts} parts, the top");
    }

    [Theory]
    [InlineData(5)]
    [InlineData(12)]
    public void The_scene_of_a_task_of_many_parts_each_of_several_attempts_is_sound_and_holds_no_attempt(int parts)
    {
        var world = Made.World(new Shape("r", 30, 5, Parts: parts, Attempts: 6));
        var task = Made.TaskId("r", "L12");

        var layout = InScene.AssertSound(world, task);

        Assert.Equal(parts, layout.Marks.Count);
        Assert.All(Enumerable.Range(0, 6), a => Assert.Null(layout.Find($"{task}/p0/a{a}")));
        AssertSeparate(world, PlaneLayout.Of(world), "the top");
    }

    public static TheoryData<string, int> SeveralTasks() => new()
    {
        { "L10,L11", 30 },
        { "L00,L29", 30 },
        { "L03,L10,L17,L24", 30 },
        { "F03", 30 },
        { "F00,F19", 30 },
        { "F03,L07", 30 },
        { "F03,L07,L08,F10", 30 },
        { "L03,L04", 9 },
        { "L00,L08", 9 },
        { "F02,L04", 9 },
    };

    [Theory]
    [MemberData(nameof(SeveralTasks))]
    public void The_scene_of_each_of_several_tasks_live_and_finished_holds_its_parts_apart_and_inside_its_bound(string set, int live)
    {
        var world = Made.World(new Shape("r", live, 25, Parts: 6), new Shape("s", 9, 4, Parts: 3));

        foreach (var id in set.Split(',').Select(n => Made.TaskId("r", n)))
        {
            var layout = InScene.AssertSound(world, id);
            Assert.All(world.Children(id), p => Assert.NotNull(layout.Find(p.Id)));
        }

        AssertSeparate(world, PlaneLayout.Of(world), set);
    }

    [Theory]
    [InlineData("L00")]
    [InlineData("L15")]
    [InlineData("L29")]
    [InlineData("F00")]
    [InlineData("F19")]
    public void A_task_of_twelve_parts_has_a_scene_that_stays_inside_its_bound(string name)
    {
        var world = Made.World(new Shape("r", 30, 25, Parts: 12, Attempts: 4), new Shape("s", 9, 3, Parts: 2));
        var task = Made.TaskId("r", name);

        Assert.Equal(12, InScene.AssertSound(world, task).Marks.Count);
        AssertSeparate(world, PlaneLayout.Of(world), $"twelve parts of {name}");
    }
}
