using Bunit;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

/// <summary>
/// The invariants of a stable plane (plane_stable_layout_plan, step A): what is opened, closed or zoomed out of
/// moves no mark that is not one of the opened node's own parts. They state what the plan wants; a test the layout
/// does not yet meet is skipped, naming the step that makes it pass, and loses its skip there.
/// </summary>
internal static class Stable
{
    /// <summary>Every place of a layout, the "earlier" marks too, in the plane's units rounded as the layout rounds them.</summary>
    public static Dictionary<string, (double X, double Y)> Places(PlaneLayout layout)
    {
        var places = layout.Marks.ToDictionary(m => m.Id, m => (m.X, m.Y));
        foreach (var region in layout.Regions)
        {
            if (region.Earlier is { } earlier)
            {
                places[earlier.Id] = (earlier.X, earlier.Y);
            }
        }

        return places;
    }

    /// <summary>Every node inside the given ones, to any depth: what opening them draws, as against what is already there.</summary>
    public static HashSet<string> Inside(WorldView world, params string[] ids)
    {
        var inside = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>(ids);
        while (pending.TryPop(out var next))
        {
            foreach (var child in world.Children(next))
            {
                if (inside.Add(child.Id))
                {
                    pending.Push(child.Id);
                }
            }
        }

        return inside;
    }

    /// <summary>
    /// Null when every mark outside <paramref name="except"/> stands in the same place in both, to two decimals
    /// and with none made or lost; else a line that says how many moved, which first (by id) and by how much.
    /// </summary>
    public static string? Moved(Dictionary<string, (double X, double Y)> before, Dictionary<string, (double X, double Y)> after, HashSet<string> except)
    {
        var moved = new List<(string Id, string What, double By)>();
        foreach (var id in before.Keys.Union(after.Keys).Where(id => !except.Contains(id)).Order(StringComparer.Ordinal))
        {
            if (!before.TryGetValue(id, out var was))
            {
                moved.Add((id, "appeared", double.PositiveInfinity));
            }
            else if (!after.TryGetValue(id, out var now))
            {
                moved.Add((id, "vanished", double.PositiveInfinity));
            }
            else
            {
                var by = Math.Round(Math.Sqrt(Math.Pow(was.X - now.X, 2) + Math.Pow(was.Y - now.Y, 2)), 2);
                if (by > 0)
                {
                    moved.Add((id, $"moved {by:0.00}", by));
                }
            }
        }

        if (moved.Count == 0)
        {
            return null;
        }

        var worst = moved.MaxBy(m => m.By);
        return $"{moved.Count} marks changed; first {moved[0].Id} {moved[0].What}; worst {worst.Id} {worst.What}";
    }
}

public class PlaneStableLayoutTests
{
    private static readonly Func<string, bool> Closed = _ => false;

    public static TheoryData<string> SceneNames() => ["thirty-live", "sixty-finished", "three-repositories"];

    private static Func<string, bool> Open(params string[] ids) => ids.Contains;

    private static string Live(int live, string which) => Made.TaskId("r", which switch
    {
        "first" => "L00",
        "middle" => $"L{live / 2:00}",
        _ => $"L{live - 1:00}",
    });

    /// <summary>Opening, then closing again: what is opened changes nothing outside its own parts, and closing gives back what was.</summary>
    private static void AssertNothingMoves(WorldView world, Func<string, bool> before, Func<string, bool> after, string[] opened, string what)
    {
        var shut = PlaneLayout.Of(world, before);
        var open = PlaneLayout.Of(world, after);
        var closedAgain = PlaneLayout.Of(world, before);
        var parts = Stable.Inside(world, opened);

        Assert.Null(Stable.Moved(Stable.Places(shut), Stable.Places(closedAgain), []));
        Assert.True(parts.Count > 0 || opened.Length == 0, $"{what}: nothing is inside {string.Join(", ", opened)}");
        var opening = Stable.Moved(Stable.Places(shut), Stable.Places(open), parts);
        Assert.True(opening is null, $"{what}: opening moved: {opening}");
        var closing = Stable.Moved(Stable.Places(open), Stable.Places(closedAgain), parts);
        Assert.True(closing is null, $"{what}: closing moved: {closing}");
    }

    private static WorldView Made2(int live, int finished, int parts = 4, int attempts = 2) =>
        Made.World(new Shape("r", live, finished, Parts: parts, Attempts: attempts), new Shape("s", 5, 2, Parts: 2), new Shape("t", 1, 0));

    [Theory(Skip = "plane_stable_layout_plan step B, D, E: today opening moves others, e.g. (1 live) r by 299.81, s by 424.00; (9 live, 5 finished, middle) r/L00 by 419.65; (30 live, 25 finished, middle) r by 172.53")]
    [InlineData(1, 0, "first")]
    [InlineData(9, 5, "middle")]
    [InlineData(30, 5, "first")]
    [InlineData(30, 25, "middle")]
    [InlineData(50, 0, "last")]
    public void Opening_and_closing_a_live_task_moves_no_mark_outside_its_parts(int live, int finished, string which)
    {
        var world = Made2(live, finished);
        var task = Live(live, which);

        AssertNothingMoves(world, Closed, Open(task), [task], $"{live} live, {finished} finished, {which} opened");
    }

    [Theory(Skip = "plane_stable_layout_plan step C, D, E: today opening a finished task moves others, e.g. (9 live, 5 finished, F02) r by 1.41 and r/L08 by 778.26; (30 live, 25 finished, F00) r by 172.53; (1 live, 3 finished, F01) r by 299.81")]
    [InlineData(9, 5, "F02")]
    [InlineData(30, 25, "F00")]
    [InlineData(30, 25, "F19")]
    [InlineData(1, 3, "F01")]
    public void Opening_and_closing_a_finished_task_moves_no_mark_outside_its_parts(int live, int finished, string which)
    {
        var world = Made2(live, finished);
        var task = Made.TaskId("r", which);

        AssertNothingMoves(world, Closed, Open(task), [task], $"{live} live, {finished} finished, {which} opened");
    }

    [Theory]
    [InlineData(30, 1)]
    public void Opening_and_closing_an_agent_in_the_middle_of_a_fan_moves_no_mark_outside_its_attempts(int live, int part) =>
        AgentOpens(live, part);

    [Theory(Skip = "plane_stable_layout_plan step D, E: the attempts widen the opened task's share of the circle and its region, so today (9 live, agent 0) r moves 21.21 and r/L05 140.67; (30 live, agent 3) r/L00 moves 9.75 and r/L28 218.71")]
    [InlineData(9, 0)]
    [InlineData(9, 3)]
    [InlineData(30, 3)]
    public void Opening_and_closing_an_agent_at_the_end_of_a_fan_moves_no_mark_outside_its_attempts(int live, int part) =>
        AgentOpens(live, part);

    private static void AgentOpens(int live, int part)
    {
        var world = Made2(live, 5, parts: 4, attempts: 4);
        var task = Live(live, "middle");
        var agent = $"{task}/p{part}";

        AssertNothingMoves(world, Open(task), Open(task, agent), [agent], $"{live} live, agent {part} opened");
    }

    [Theory(Skip = "plane_stable_layout_plan step B, D, E: today opening moves others, e.g. thirty-live demo by 278.60 and demo/20261125-0856-reviewed by 841.30; sixty-finished demo by 166.88; three-repositories atlas by 422.00")]
    [MemberData(nameof(SceneNames))]
    public void Opening_and_closing_a_live_task_of_a_scene_moves_no_mark_outside_its_parts(string name)
    {
        var world = Scenes.Load(name)!.World;
        var live = world.Nodes.Where(n => n is { Kind: NodeKind.Task, Live: true }).ToList();
        Assert.NotEmpty(live);
        var task = live[live.Count / 2].Id;

        AssertNothingMoves(world, Closed, Open(task), [task], $"{name}, {task} opened");
    }

    [Theory(Skip = "plane_stable_layout_plan step C, D, E: today opening a finished task moves others, e.g. thirty-live demo by 80.61 and demo/20261125-0845-light by 1559.49; sixty-finished demo by 176.78; three-repositories atlas by 436.00")]
    [MemberData(nameof(SceneNames))]
    public void Opening_and_closing_a_finished_task_of_a_scene_moves_no_mark_outside_its_parts(string name)
    {
        var world = Scenes.Load(name)!.World;
        var shown = PlaneLayout.Of(world);
        var task = world.Nodes.First(n => n is { Kind: NodeKind.Task, Live: false } && shown.Find(n.Id) is not null && world.Children(n.Id).Any()).Id;

        AssertNothingMoves(world, Closed, Open(task), [task], $"{name}, {task} opened");
    }

    [Theory(Skip = "plane_stable_layout_plan step D, E: today opening an agent moves others, e.g. sixty-finished demo by 46.67; three-repositories demo/20261125-0830-reviewed and 7 more")]
    [InlineData("sixty-finished")]
    [InlineData("three-repositories")]
    public void Opening_and_closing_an_agent_of_a_scene_that_has_attempts_moves_no_mark_outside_them(string name) => AgentOfScene(name);

    [Theory]
    [InlineData("thirty-live")]
    public void Opening_and_closing_an_agent_of_a_scene_whose_agents_have_no_attempts_moves_nothing(string name) => AgentOfScene(name);

    private static void AgentOfScene(string name)
    {
        var world = Scenes.Load(name)!.World;
        var task = world.Nodes.First(n => n is { Kind: NodeKind.Task, Live: true } && world.Children(n.Id).Any(c => c.Kind == NodeKind.Agent));
        var agent = world.Children(task.Id).First(c => c.Kind == NodeKind.Agent).Id;
        var parts = Stable.Inside(world, agent);

        var shut = PlaneLayout.Of(world, Open(task.Id));
        var open = PlaneLayout.Of(world, Open(task.Id, agent));

        Assert.Null(Stable.Moved(Stable.Places(shut), Stable.Places(open), parts));
        Assert.Null(Stable.Moved(Stable.Places(open), Stable.Places(PlaneLayout.Of(world, Open(task.Id))), parts));
    }
}

/// <summary>A wheel zoom-out that steps the selection out, on the plane as a component (as <see cref="PlaneStepOutTests"/> does).</summary>
public class PlaneStableZoomTests : PlaneContext
{
    private const string Repo = "r";

    private static readonly string Task = Made.TaskId(Repo, "L04");

    private WorldView _world = null!;

    private IRenderedComponent<SkinPlane> Draw(string? selected)
    {
        Open("quiet-task", show: false);
        _world = Made.World(new Shape(Repo, 9, 5, Parts: 3, Attempts: 1), new Shape("other", 2, 0));
        Session.Show(_world);
        if (selected is not null)
        {
            Session.Select(selected);
        }

        return Render<SkinPlane>(p => p.Add(x => x.World, _world).Add(x => x.Session, Session));
    }

    private static Task Rest(IRenderedComponent<SkinPlane> cut, Box view, double zoom, bool byWheel = true) =>
        cut.InvokeAsync(() => cut.Instance.ViewSettled(view.X, view.Y, view.Width, view.Height, zoom, byWheel));

    private static Box Times(Box box, double factor) =>
        new(box.CentreX - (box.Width * factor / 2), box.CentreY - (box.Height * factor / 2), box.Width * factor, box.Height * factor);

    /// <summary>What every mark of the plane stands at now, after the plane has been given the world again.</summary>
    private Dictionary<string, (double X, double Y)> Standing(IRenderedComponent<SkinPlane> cut)
    {
        cut.Render(p => p.Add(x => x.World, _world));
        return Stable.Places(cut.Instance.Layout);
    }

    [Fact(Skip = "plane_stable_layout_plan step F1 (after B, D, E): today closing the stepped-out task's fan moves 20 marks, first 'other' by 2.00 (its region shrank), worst r/L05 by 469.80")]
    public async Task A_wheel_zoom_out_that_steps_the_selection_out_of_a_task_moves_no_mark_that_stood_before()
    {
        var cut = Draw(Task);
        var before = Standing(cut);
        var around = cut.Instance.Layout.Reach(_world, Task)!.Value;
        Assert.Contains(before.Keys, id => id.StartsWith(Task + "/", StringComparison.Ordinal));
        await Rest(cut, around, 1);

        await Rest(cut, Times(around, 2.5), 0.4);
        var after = Standing(cut);

        Assert.Equal(Repo, Session.Selected);
        Assert.DoesNotContain(after.Keys, id => id.StartsWith(Task + "/", StringComparison.Ordinal));
        var moved = Stable.Moved(before, after, [.. before.Keys.Where(id => !after.ContainsKey(id))]);
        Assert.True(moved is null, $"zooming out moved: {moved}");
    }

    [Fact]
    public async Task A_wheel_zoom_out_with_nothing_selected_moves_no_mark()
    {
        var cut = Draw(null);
        var before = Standing(cut);
        var region = cut.Instance.Layout.RegionOf(Repo)!.Box;
        await Rest(cut, region, 1);

        await Rest(cut, Times(region, 4), 0.2);
        var after = Standing(cut);

        Assert.Null(Session.Selected);
        Assert.Null(Stable.Moved(before, after, []));
    }
}
