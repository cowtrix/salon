using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

/// <summary>One repository of a made-up world: its live and finished tasks, and what each task holds.</summary>
internal sealed record Shape(string Key, int Live, int Finished, int Parts = 3, int Attempts = 0, int Boards = 0, bool Desk = true);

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

    public static TheoryData<int, int, string> Counts()
    {
        var data = new TheoryData<int, int, string>();
        foreach (var live in new[] { 1, 9, 30, 50 })
        {
            foreach (var finished in new[] { 0, 5, 25 })
            {
                foreach (var opened in new[] { "none", "first", "middle", "last" })
                {
                    data.Add(live, finished, opened);
                }
            }
        }

        return data;
    }

    private static MockWorld Load(string name) => Scenes.Load(name)!;

    private static double Apart(Mark a, Mark b) => Made.Apart(a, b);

    private static IEnumerable<WorldNode> Tasks(WorldView world) => world.Nodes.Where(n => n.Kind == NodeKind.Task);

    private static Func<string, bool> Open(params string[] ids) => ids.Contains;

    private static string Named(int live, string which) => Made.TaskId("r", which switch
    {
        "first" => "L00",
        "middle" => $"L{live / 2:00}",
        _ => $"L{live - 1:00}",
    });

    private static Func<string, bool>? Opened(int live, string which) => which == "none" ? null : Open(Named(live, which));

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

    private static void AssertSeparate(WorldView world, PlaneLayout layout, string what)
    {
        foreach (var region in layout.Regions)
        {
            var marks = Drawn(world, layout, region);
            Assert.All(marks, m => Assert.True(Inside(region.Box, m), $"{what}: {m.Id} leaves its region"));

            var level = marks.Where(m => !m.Over).ToList();
            for (var i = 0; i < level.Count; i++)
            {
                for (var j = i + 1; j < level.Count; j++)
                {
                    var (a, b) = (level[i], level[j]);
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
        Assert.Equal(regions[0].Box.X + regions[0].Box.Width + PlaneLayout.RegionGap, regions[1].Box.X);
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

    [Theory]
    [MemberData(nameof(Counts))]
    public void No_two_marks_of_a_region_overlap_and_none_lies_outside_its_region_or_in_another(int live, int finished, string opened)
    {
        var world = Made.World(new Shape("r", live, finished, Parts: 5), new Shape("s", 9, 3, Parts: 2), new Shape("t", 1, 0));

        var layout = PlaneLayout.Of(world, Opened(live, opened));

        AssertSeparate(world, layout, $"{live} live, {finished} finished, opened {opened}");
    }

    [Fact]
    public void Marks_do_not_overlap_when_an_agent_with_attempts_is_opened_too()
    {
        var world = Made.World(new Shape("r", 30, 5, Parts: 4, Attempts: 4));
        var task = Made.TaskId("r", "L10");

        var layout = PlaneLayout.Of(world, Open(task, $"{task}/p1"));

        Assert.All(Enumerable.Range(0, 4), a => Assert.True(layout.Find($"{task}/p1/a{a}")!.Over));
        AssertSeparate(world, layout, "an opened agent");
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void The_marks_of_a_scene_do_not_overlap_and_neither_do_they_when_its_first_live_task_is_opened(string name)
    {
        var world = Load(name).World;

        AssertSeparate(world, PlaneLayout.Of(world), name);
        var task = world.Nodes.FirstOrDefault(n => n is { Kind: NodeKind.Task, Live: true });
        if (task is not null)
        {
            AssertSeparate(world, PlaneLayout.Of(world, Open(task.Id)), $"{name}, {task.Id} opened");
        }
    }

    [Fact]
    public void Parts_have_marks_only_when_their_task_is_opened_and_attempts_only_when_their_agent_is()
    {
        var world = Made.World(new Shape("r", 9, 2, Parts: 3, Attempts: 2));
        var task = Made.TaskId("r", "L04");
        var agent = $"{task}/p1";

        var closed = PlaneLayout.Of(world);
        var one = PlaneLayout.Of(world, Open(task));
        var both = PlaneLayout.Of(world, Open(task, agent));

        Assert.All(world.Nodes.Where(n => n.Kind is NodeKind.Agent or NodeKind.Attempt), n => Assert.Null(closed.Find(n.Id)));
        Assert.All(world.Children(task), n => Assert.NotNull(one.Find(n.Id)));
        Assert.All(world.Nodes.Where(n => n.Kind is NodeKind.Agent && n.Parent != task), n => Assert.Null(one.Find(n.Id)));
        Assert.All(world.Nodes.Where(n => n.Kind is NodeKind.Attempt), n => Assert.Null(one.Find(n.Id)));
        Assert.All(world.Children(agent), n => Assert.True(both.Find(n.Id)!.Over));
        Assert.All(world.Nodes.Where(n => n.Kind is NodeKind.Attempt && n.Parent != agent), n => Assert.Null(both.Find(n.Id)));
    }

    [Fact]
    public void The_parts_of_an_opened_finished_task_are_drawn_too()
    {
        var world = Made.World(new Shape("r", 3, 4, Parts: 2));
        var task = Made.TaskId("r", "F01");

        var layout = PlaneLayout.Of(world, Open(task));

        Assert.All(world.Children(task), n => Assert.NotNull(layout.Find(n.Id)));
        Assert.Equal(PlaneLayout.FinishedRadius, PlaneLayout.Of(world).Find(task)!.R);
    }

    [Theory]
    [InlineData(9, "middle")]
    [InlineData(30, "first")]
    [InlineData(30, "middle")]
    [InlineData(50, "last")]
    public void The_parts_of_an_opened_task_lie_further_from_the_centre_than_it_and_no_other_task_stands_in_its_share(int live, string which)
    {
        var world = Made.World(new Shape("r", live, 25, Parts: 6));
        var task = Named(live, which);
        var layout = PlaneLayout.Of(world, Open(task));
        var centre = layout.Find("r")!;
        var mark = layout.Find(task)!;
        var parts = world.Children(task).Select(p => layout.Find(p.Id)!).ToList();

        Assert.Equal(6, parts.Count);
        Assert.All(parts, p => Assert.True(Apart(centre, p) > Apart(centre, mark), $"{p.Id} is not beyond {task}"));

        double Bearing(Mark m) => Math.Atan2(m.Y - centre.Y, m.X - centre.X);
        double Half(Mark m) => Math.Asin(Math.Min(1, m.R / Apart(centre, m)));
        double Turn(double angle) => Math.Abs(Math.IEEERemainder(angle - Bearing(mark), 2 * Math.PI));

        var share = new[] { mark }.Concat(parts).Max(m => Turn(Bearing(m)) + Half(m));
        var others = Tasks(world).Where(n => n.Id != task && layout.Find(n.Id) is not null).Select(n => layout.Find(n.Id)!)
            .Append(layout.RegionOf("r")!.Earlier!).ToList();

        Assert.Equal(live - 1 + 20 + 1, others.Count);
        Assert.All(others, o => Assert.True(Turn(Bearing(o)) - Half(o) >= share, $"{o.Id} stands in the share of {task}"));
    }

    [Theory]
    [InlineData(9)]
    [InlineData(50)]
    public void The_same_world_with_the_same_things_opened_gives_the_same_layout(int live)
    {
        var task = Named(live, "middle");

        var one = PlaneLayout.Of(Made.World(new Shape("r", live, 8)), Open(task));
        var other = PlaneLayout.Of(Made.World(new Shape("r", live, 8)), Open(task));

        Assert.Equal(one.Marks.OrderBy(m => m.Id, StringComparer.Ordinal), other.Marks.OrderBy(m => m.Id, StringComparer.Ordinal));
        Assert.Equal(one.Regions, other.Regions);
    }

    [Theory]
    [InlineData(9, "first")]
    [InlineData(9, "middle")]
    [InlineData(30, "middle")]
    [InlineData(50, "last")]
    public void Opening_a_task_moves_the_others_and_keeps_their_order_round_the_centre(int live, string which)
    {
        var world = Made.World(new Shape("r", live, 0));
        var task = Named(live, which);
        var shut = PlaneLayout.Of(world);
        var open = PlaneLayout.Of(world, Open(task));
        var others = Enumerable.Range(0, live).Select(i => Made.TaskId("r", $"L{i:00}")).Where(id => id != task).ToList();

        Assert.Equal(others, Round(shut, others));
        Assert.Equal(others, Round(open, others));
        Assert.Contains(others, id => shut.Find(id) != open.Find(id));
    }

    private const double MaxDrift = Math.PI / 3;

    [Theory]
    [InlineData(9, 4)]
    [InlineData(30, 4)]
    [InlineData(50, 4)]
    [InlineData(9, 12)]
    [InlineData(30, 12)]
    [InlineData(50, 12)]
    public void Opening_a_live_task_keeps_it_near_its_own_bearing_from_the_centre(int live, int parts)
    {
        var world = Made.World(new Shape("r", live, 8, Parts: parts));
        var shut = PlaneLayout.Of(world);
        var worst = (Id: "", Turn: 0d);
        foreach (var i in Enumerable.Range(0, live))
        {
            var id = Made.TaskId("r", $"L{i:00}");
            var open = PlaneLayout.Of(world, Open(id));
            var turn = Math.Abs(Math.IEEERemainder(Bearing(open, id) - Bearing(shut, id), 2 * Math.PI));
            worst = turn > worst.Turn ? (id, turn) : worst;
        }

        Assert.True(worst.Turn <= MaxDrift, $"{worst.Id} turned {worst.Turn * 180 / Math.PI:0.0} degrees, the bound is 60 ({live} live, {parts} parts)");
    }

    private sealed record Shift(int Moved, double WorstNeighbour, double Share, bool SameRings, bool SameOrder, double WorstOpened);

    /// <summary>
    /// What opening these tasks does to the other live tasks: whether each keeps its ring (by rank of its distance
    /// from the centre among the others) and its order within the ring, and how far each turns about the centre.
    /// </summary>
    private static Shift Opening(WorldView world, int live, params string[] ids)
    {
        var shut = PlaneLayout.Of(world);
        var open = PlaneLayout.Of(world, Open(ids));
        var centre = open.Find("r")!;
        var others = Enumerable.Range(0, live).Select(i => Made.TaskId("r", $"L{i:00}")).Where(id => !ids.Contains(id)).ToList();

        Dictionary<string, int> Rings(PlaneLayout layout)
        {
            var middle = layout.Find("r")!;
            var radii = others.Select(id => Math.Round(Apart(middle, layout.Find(id)!))).Distinct().Order().ToList();
            return others.ToDictionary(id => id, id => radii.IndexOf(Math.Round(Apart(middle, layout.Find(id)!))));
        }

        List<string> InOrder(PlaneLayout layout)
        {
            var rings = Rings(layout);
            var middle = layout.Find("r")!;
            return [.. others.OrderBy(id => rings[id]).ThenBy(id =>
            {
                var m = layout.Find(id)!;
                return (Math.Atan2(m.Y - middle.Y, m.X - middle.X) - (Math.PI / 2) + (4 * Math.PI)) % (2 * Math.PI);
            })];
        }

        double Turn(string id) => Math.Abs(Math.IEEERemainder(Bearing(open, id) - Bearing(shut, id), 2 * Math.PI));

        var before = Rings(shut);
        var after = Rings(open);
        var share = ids.Sum(id =>
        {
            var mark = open.Find(id)!;
            var marks = new[] { mark }.Concat(world.Children(id).Select(c => open.Find(c.Id)!)).ToList();
            return 2 * marks.Max(m => Math.Abs(Math.IEEERemainder(Math.Atan2(m.Y - centre.Y, m.X - centre.X) - Math.Atan2(mark.Y - centre.Y, mark.X - centre.X), 2 * Math.PI)) + Math.Asin(Math.Min(1, m.R / Apart(centre, m))));
        });
        return new Shift(
            others.Count(id => before[id] != after[id]),
            others.Max(Turn),
            share,
            others.All(id => before[id] == after[id]),
            InOrder(shut).SequenceEqual(InOrder(open)),
            ids.Max(Turn));
    }

    public static TheoryData<int, int> Worlds() => new() { { 9, 3 }, { 9, 6 }, { 30, 3 }, { 30, 6 }, { 50, 3 }, { 50, 6 } };

    [Theory]
    [MemberData(nameof(Worlds))]
    public void Opening_any_one_live_task_leaves_every_other_on_its_ring_and_in_its_order_and_turns_none_by_more_than_its_share(int live, int parts)
    {
        var world = Made.World(new Shape("r", live, 8, Parts: parts));
        foreach (var i in Enumerable.Range(0, live))
        {
            var id = Made.TaskId("r", $"L{i:00}");
            var shift = Opening(world, live, id);

            Assert.True(shift.SameRings, $"{id} moved {shift.Moved} other tasks to another ring");
            Assert.True(shift.SameOrder, $"{id} changed the order of the others");
            Assert.True(shift.WorstNeighbour <= 2 * shift.Share, $"{id}: a neighbour turned {shift.WorstNeighbour * 180 / Math.PI:0.0} degrees, its share is {shift.Share * 180 / Math.PI:0.0}");
        }
    }

    [Theory]
    [InlineData(9, 6, "L10,L11")]
    [InlineData(30, 6, "L10,L11")]
    [InlineData(30, 3, "L00,L29")]
    [InlineData(30, 6, "L04,L20")]
    [InlineData(50, 6, "L25,L26")]
    [InlineData(50, 3, "L03,L20,L41")]
    public void Opening_several_at_once_leaves_every_closed_task_on_its_ring(int live, int parts, string set)
    {
        if (live == 9)
        {
            set = "L03,L04";
        }

        var world = Made.World(new Shape("r", live, 8, Parts: parts));
        var ids = set.Split(',').Select(n => Made.TaskId("r", n)).ToArray();

        var shift = Opening(world, live, ids);

        Assert.True(shift.SameRings, $"{shift.Moved} closed tasks changed ring");
        Assert.True(shift.SameOrder, "the order of the closed tasks changed");
    }

    private static double Bearing(PlaneLayout layout, string id)
    {
        var (centre, m) = (layout.Find("r")!, layout.Find(id)!);
        return Math.Atan2(m.Y - centre.Y, m.X - centre.X);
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
    public void Reach_boxes_a_node_and_what_is_inside_it_and_gives_nothing_for_what_has_no_mark()
    {
        var world = Made.World(new Shape("r", 9, 25, Parts: 3));
        var task = Made.TaskId("r", "L03");
        var layout = PlaneLayout.Of(world, Open(task));

        var reach = layout.Reach(world, task, 50)!.Value;
        var own = layout.Reach(world, Made.TaskId("r", "L04"), 50)!.Value;
        var marks = new[] { task }.Concat(world.Children(task).Select(c => c.Id)).Select(id => layout.Find(id)!).ToList();

        Assert.Equal(marks.Min(m => m.X - m.R) - 50, reach.X, 1);
        Assert.Equal(marks.Max(m => m.X + m.R) + 50, reach.X + reach.Width, 1);
        Assert.Equal(marks.Min(m => m.Y - m.R) - 50, reach.Y, 1);
        Assert.Equal(marks.Max(m => m.Y + m.R) + 50, reach.Y + reach.Height, 1);
        Assert.Equal(2 * (PlaneLayout.TaskRadius + 50), own.Width, 1);
        Assert.Null(layout.Reach(world, Made.TaskId("r", "F24"), 50));
        Assert.Null(layout.Reach(world, "no/such", 50));
    }

    [Fact]
    public void Attempts_of_an_opened_agent_are_drawn_over_the_picture_and_nothing_else_is()
    {
        var world = Load("review-loop").World;
        var task = world.Nodes.First(n => n.Kind == NodeKind.Task && n.Live);
        var agent = world.Nodes.First(n => n.Kind == NodeKind.Agent && world.Children(n.Id).Any());

        var layout = PlaneLayout.Of(world, id => id == task.Id || id == agent.Id || id == agent.Parent);

        Assert.All(world.Children(agent.Id), n => Assert.True(layout.Find(n.Id)!.Over));
        Assert.All(layout.Marks.Where(m => world.Find(m.Id)?.Kind != NodeKind.Attempt), m => Assert.False(m.Over));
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

    [Fact]
    public void An_opened_task_stays_in_the_order_round_the_centre_when_it_stands_on_the_first_ring()
    {
        var world = Made.World(new Shape("r", 9, 8, Parts: 4));
        var shut = PlaneLayout.Of(world);
        var centre = shut.Find("r")!;
        var all = Enumerable.Range(0, 9).Select(i => Made.TaskId("r", $"L{i:00}")).ToList();
        var inner = all.Where(id => Math.Round(Apart(centre, shut.Find(id)!)) == Math.Round(Apart(centre, shut.Find(all[0])!))).ToList();

        Assert.NotEmpty(inner);
        Assert.All(inner, id => Assert.Equal(all, Round(PlaneLayout.Of(world, Open(id)), all)));
    }

    public static TheoryData<int, int, string> Fans()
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
    [MemberData(nameof(Fans))]
    public void No_marks_overlap_with_an_opened_task_of_many_parts(int live, int parts, string which)
    {
        var world = Made.World(new Shape("r", live, 5, Parts: parts));

        AssertSeparate(world, PlaneLayout.Of(world, Open(Named(live, which))), $"{parts} parts, {which}");
    }

    [Theory]
    [InlineData(5)]
    [InlineData(12)]
    public void No_marks_overlap_with_an_opened_agent_of_several_attempts_in_a_task_of_many_parts(int parts)
    {
        var world = Made.World(new Shape("r", 30, 5, Parts: parts, Attempts: 6));
        var task = Made.TaskId("r", "L12");

        var layout = PlaneLayout.Of(world, Open(task, $"{task}/p{parts - 1}", $"{task}/p0"));

        Assert.All(Enumerable.Range(0, 6), a => Assert.True(layout.Find($"{task}/p0/a{a}")!.Over));
        AssertSeparate(world, layout, "agents opened at either end of the fan");
    }

    public static TheoryData<string> OpenedSets() =>
    [
        "L10,L11",
        "L00,L29",
        "L03,L10,L17,L24",
        "F03",
        "F00,F19",
        "F03,L07",
        "F03,L07,L08,F10",
    ];

    [Theory]
    [MemberData(nameof(OpenedSets))]
    public void No_marks_overlap_when_several_tasks_are_opened_at_once(string set)
    {
        var world = Made.World(new Shape("r", 30, 25, Parts: 6), new Shape("s", 9, 4, Parts: 3));
        var ids = set.Split(',').Select(n => Made.TaskId("r", n)).ToArray();

        var layout = PlaneLayout.Of(world, Open(ids));

        Assert.All(ids, id => Assert.All(world.Children(id), p => Assert.NotNull(layout.Find(p.Id))));
        AssertSeparate(world, layout, set);
    }

    [Theory]
    [InlineData("L10,L11", 9)]
    [InlineData("L00,L08", 9)]
    [InlineData("F02,L04", 9)]
    public void No_marks_overlap_when_several_tasks_are_opened_at_nine_live(string set, int live)
    {
        var world = Made.World(new Shape("r", live, 25, Parts: 5));
        var layout = PlaneLayout.Of(world, Open(set.Split(',').Select(n => Made.TaskId("r", n)).ToArray()));

        AssertSeparate(world, layout, set);
    }

    [Theory]
    [InlineData(9, 3)]
    [InlineData(30, 0)]
    [InlineData(30, 12)]
    public void An_opened_finished_task_stands_at_the_far_end_of_the_circle_where_the_finished_share_begins(int live, int which)
    {
        var world = Made.World(new Shape("r", live, 25, Parts: 5));
        var task = Made.TaskId("r", $"F{which:00}");
        var layout = PlaneLayout.Of(world, Open(task));
        var centre = layout.Find("r")!;
        double Round(string id)
        {
            var m = layout.Find(id)!;
            return ((Math.Atan2(m.Y - centre.Y, m.X - centre.X) - (Math.PI / 2) + (4 * Math.PI)) % (2 * Math.PI));
        }

        var onTheCircle = Enumerable.Range(0, live).Select(i => Made.TaskId("r", $"L{i:00}")).ToList();

        Assert.All(onTheCircle, id => Assert.True(Round(task) > Round(id), $"{id} is further round than the opened finished task"));
        Assert.True(Round(task) > Math.PI);
        Assert.Equal(PlaneLayout.TaskRadius, layout.Find(task)!.R);
    }
}
