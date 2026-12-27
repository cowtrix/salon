using Bunit;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

/// <summary>
/// The invariants of a stable plane (plane_stable_layout_plan, as plane_scenes_plan keeps it): the same world and
/// the same scope are always drawn the same, and going into a scene and out of it moves no mark of the top.
/// </summary>
internal static class Stable
{
    /// <summary>Every place of a layout, the Archive controls too, in the plane's units rounded as the layout rounds them.</summary>
    public static Dictionary<string, (double X, double Y)> Places(PlaneLayout layout) =>
        layout.Marks.Concat(layout.Regions.Select(r => r.Archive)).ToDictionary(m => m.Id, m => (m.X, m.Y));

    /// <summary>Every place of a layout measured from the centre of its own region, which a region that grows moves.</summary>
    public static Dictionary<string, (double X, double Y)> FromCentres(PlaneLayout layout) => Places(layout).ToDictionary(p => p.Key, p =>
    {
        var centre = layout.Find(Made.RepositoryOf(p.Key))!;
        return (p.Value.X - centre.X, p.Value.Y - centre.Y);
    });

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

/// <summary>What arrives takes a place of its own, and what stood at the top stays where it was.</summary>
public class PlaneArrivalTests
{
    public static TheoryData<int, int, int> Standing()
    {
        var data = new TheoryData<int, int, int>();
        foreach (var live in new[] { 0, 1, 4, 10, 30 })
        {
            foreach (var plans in new[] { 0, 1, 14 })
            {
                foreach (var specialists in new[] { 0, 1, 12 })
                {
                    data.Add(live, plans, specialists);
                }
            }
        }

        return data;
    }

    private static Dictionary<string, (double X, double Y)> Places(int live, int plans, int specialists) =>
        Stable.FromCentres(PlaneLayout.Of(Made.World(new Shape("r", live, 25, Boards: 2, Plans: plans, Specialists: specialists), new Shape("s", 1, 0))));

    [Theory]
    [MemberData(nameof(Standing))]
    public void A_new_task_moves_no_Desk_Specialist_board_plan_or_other_live_task(int live, int plans, int specialists)
    {
        // The Archive control stands outward of the tasks, and may step out when their fan opens an arc.
        var moved = Stable.Moved(Places(live, plans, specialists), Places(live + 1, plans, specialists), ["r/@archive", Made.TaskId("r", $"L{live:00}")]);

        Assert.True(moved is null, moved);
    }

    [Theory]
    [MemberData(nameof(Standing))]
    public void A_new_plan_moves_no_task_nor_anything_else(int live, int plans, int specialists)
    {
        var moved = Stable.Moved(Places(live, plans, specialists), Places(live, plans + 1, specialists), [Made.PlanId("r", plans + 1)]);

        Assert.True(moved is null, moved);
    }
}

public class PlaneStableLayoutTests : PlaneContext
{
    public static TheoryData<string> SceneNames() => ["thirty-live", "sixty-finished", "three-repositories", "plans"];

    private static string Live(int live, string which) => Made.TaskId("r", which switch
    {
        "first" => "L00",
        "middle" => $"L{live / 2:00}",
        _ => $"L{live - 1:00}",
    });

    private IRenderedComponent<SkinPlane> Draw(WorldView world)
    {
        Open("quiet-task", show: false);
        Session.Show(world);
        return Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
    }

    private static Dictionary<string, (double X, double Y)> Standing(IRenderedComponent<SkinPlane> cut, WorldView world)
    {
        cut.Render(p => p.Add(x => x.World, world));
        return Stable.Places(cut.Instance.Layout);
    }

    /// <summary>
    /// Each thing selected in turn, then every scene left: a scene holds what its scope holds and nothing of the
    /// top, and the top comes back with every mark and region where it was.
    /// </summary>
    private void AssertNothingMoves(WorldView world, string what, params string[] selected)
    {
        var cut = Draw(world);
        var before = Standing(cut, world);
        var regions = cut.Instance.Layout.Regions.ToList();
        var bounds = cut.Instance.Layout.Bounds;
        Assert.NotEmpty(regions);

        foreach (var id in selected)
        {
            Session.Select(id);
            var scope = Session.Scope;
            Assert.True(scope is not null, $"{what}: {id} is in no scene");
            var scene = Standing(cut, world);
            Assert.Equal(world.Children(scope).Select(n => n.Id).Order(StringComparer.Ordinal), scene.Keys.Order(StringComparer.Ordinal));
            Assert.Empty(cut.Instance.Layout.Regions);
            Assert.Equal(PlaneLayout.Of(world, scope).Marks.OrderBy(m => m.Id, StringComparer.Ordinal), cut.Instance.Layout.Marks.OrderBy(m => m.Id, StringComparer.Ordinal));
        }

        for (var left = 0; Session.Scope is not null; left++)
        {
            Assert.True(left < 4, $"{what}: the top is not come to");
            Session.Leave();
        }

        var moved = Stable.Moved(before, Standing(cut, world), []);
        Assert.True(moved is null, $"{what}: {moved}");
        Assert.Equal(regions, cut.Instance.Layout.Regions);
        Assert.Equal(bounds, cut.Instance.Layout.Bounds);
    }

    private static WorldView Made2(int live, int finished, int parts = 4, int attempts = 2) =>
        Made.World(new Shape("r", live, finished, Parts: parts, Attempts: attempts), new Shape("s", 5, 2, Parts: 2), new Shape("t", 1, 0));

    [Theory]
    [InlineData(1, 0, "first")]
    [InlineData(9, 5, "middle")]
    [InlineData(30, 5, "first")]
    [InlineData(30, 25, "middle")]
    [InlineData(50, 0, "last")]
    public void Going_into_a_live_tasks_scene_and_coming_out_leaves_every_mark_of_the_top_where_it_was(int live, int finished, string which) =>
        AssertNothingMoves(Made2(live, finished), $"{live} live, {finished} finished, {which}", Live(live, which));

    [Theory]
    [InlineData(9, 5, "F02")]
    [InlineData(30, 25, "F00")]
    [InlineData(30, 25, "F19")]
    [InlineData(1, 3, "F01")]
    public void Going_into_a_finished_tasks_scene_and_coming_out_leaves_every_mark_of_the_top_where_it_was(int live, int finished, string which) =>
        AssertNothingMoves(Made2(live, finished), $"{live} live, {finished} finished, {which}", Made.TaskId("r", which));

    [Theory]
    [InlineData(30, 1)]
    [InlineData(9, 0)]
    [InlineData(9, 3)]
    [InlineData(30, 3)]
    public void Selecting_an_agent_and_then_an_attempt_of_it_stays_in_the_tasks_scene_and_coming_out_leaves_the_top_where_it_was(int live, int part)
    {
        var world = Made2(live, 5, parts: 4, attempts: 4);
        var task = Live(live, "middle");

        AssertNothingMoves(world, $"{live} live, agent {part}", task, $"{task}/p{part}", $"{task}/p{part}/a2");
    }

    [Theory]
    [InlineData(9, 5, "L03,L04")]
    [InlineData(30, 25, "L00,L29,F03")]
    [InlineData(50, 8, "L03,L20,L41")]
    public void Going_from_one_tasks_scene_to_anothers_and_coming_out_leaves_every_mark_of_the_top_where_it_was(int live, int finished, string set) =>
        AssertNothingMoves(Made2(live, finished, parts: 6), set, [.. set.Split(',').Select(n => Made.TaskId("r", n))]);

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Going_into_the_scene_of_a_live_task_of_a_mock_scene_and_coming_out_leaves_every_mark_of_the_top_where_it_was(string name)
    {
        var world = Scenes.Load(name)!.World;
        var live = world.Nodes.Where(n => n is { Kind: NodeKind.Task, Live: true }).ToList();
        Assert.NotEmpty(live);

        AssertNothingMoves(world, name, live[live.Count / 2].Id);
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Going_into_the_scene_of_a_finished_task_of_a_mock_scene_and_coming_out_leaves_every_mark_of_the_top_where_it_was(string name)
    {
        var world = Scenes.Load(name)!.World;
        var task = world.Nodes.First(n => n is { Kind: NodeKind.Task, Live: false } && world.Children(n.Id).Any()).Id;

        AssertNothingMoves(world, name, task);
    }

    [Theory]
    [InlineData("sixty-finished")]
    [InlineData("three-repositories")]
    [InlineData("thirty-live")]
    public void Selecting_an_agent_of_a_mock_scene_shows_its_tasks_scene_and_coming_out_leaves_the_top_where_it_was(string name)
    {
        var world = Scenes.Load(name)!.World;
        var task = world.Nodes.First(n => n is { Kind: NodeKind.Task, Live: true } && world.Children(n.Id).Any(c => c.Kind == NodeKind.Agent));
        var agent = world.Children(task.Id).First(c => c.Kind == NodeKind.Agent).Id;

        AssertNothingMoves(world, name, agent);
    }

    [Fact]
    public void Going_down_through_a_plan_a_step_and_a_task_and_coming_out_leaves_every_mark_of_the_top_where_it_was()
    {
        var world = Scenes.Load("plans")!.World;
        var plan = world.Nodes.First(n => n is { Kind: NodeKind.Plan, Live: true });
        var step = world.Children(plan.Id).First(s => world.Children(s.Id).Any());
        var task = world.Children(step.Id).First(t => world.Children(t.Id).Any());

        AssertNothingMoves(world, "plans", plan.Id, step.Id, task.Id);
    }
}

/// <summary>A wheel zoom-out on the plane as a component (as <see cref="PlaneStepOutTests"/> does).</summary>
public class PlaneStableZoomTests : PlaneContext
{
    private const string Repo = "r";

    private static readonly string Task = Made.TaskId(Repo, "L04");

    private WorldView _world = null!;

    private IRenderedComponent<SkinPlane> Draw()
    {
        Open("quiet-task", show: false);
        _world = Made.World(new Shape(Repo, 9, 5, Parts: 3, Attempts: 1), new Shape("other", 2, 0));
        Session.Show(_world);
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

    [Fact]
    public async Task A_wheel_zoom_out_that_leaves_a_tasks_scene_gives_the_top_with_every_mark_where_it_stood()
    {
        var cut = Draw();
        var before = Standing(cut);
        Session.Select(Task);
        var scene = Standing(cut);
        Assert.Equal(_world.Children(Task).Select(n => n.Id), scene.Keys);
        var bound = cut.Instance.Layout.Bound!.Box;
        await Rest(cut, bound, 1);

        await Rest(cut, Times(bound, 2.5), 0.4);
        var after = Standing(cut);

        Assert.Null(Session.Scope);
        Assert.Null(Session.Selected);
        Assert.Equal(Task, Session.Focus);
        Assert.DoesNotContain(after.Keys, id => id.StartsWith(Task + "/", StringComparison.Ordinal));
        var moved = Stable.Moved(before, after, []);
        Assert.True(moved is null, $"zooming out moved: {moved}");
    }
}
