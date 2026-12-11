using Bunit;
using Salon.Core;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneStepOutTests : PlaneContext
{
    private const string Repo = "r";

    private static readonly string Task = Made.TaskId(Repo, "L01");

    private static readonly string Part = Task + "/p0";

    private static readonly string Desk = WorldView.DeskNodeId(Repo);

    /// <summary>A task that holds nothing, and so has no scene.</summary>
    private static readonly string Bare = Made.TaskId("bare", "L01");

    private WorldView _world = null!;

    private IRenderedComponent<SkinPlane> Draw(params WorldLink[] links)
    {
        Open("quiet-task", show: false);
        var made = Made.World(new Shape(Repo, 3, 0, Parts: 2, Attempts: 1), new Shape("other", 2, 0), new Shape("bare", 3, 0, Parts: 0));
        _world = new WorldView(made.Nodes, links);
        Session.Show(_world);
        return Render<SkinPlane>(p => p.Add(x => x.World, _world).Add(x => x.Session, Session));
    }

    private static Task Rest(IRenderedComponent<SkinPlane> cut, Box view, double zoom, bool byWheel = true) =>
        cut.InvokeAsync(() => cut.Instance.ViewSettled(view.X, view.Y, view.Width, view.Height, zoom, byWheel));

    private static Box Times(Box box, double factor) =>
        new(box.CentreX - (box.Width * factor / 2), box.CentreY - (box.Height * factor / 2), box.Width * factor, box.Height * factor);

    private Box Around(IRenderedComponent<SkinPlane> cut, string id) => cut.Instance.Layout.Reach(_world, id)!.Value;

    private static Box Region(IRenderedComponent<SkinPlane> cut, string repository = Repo) => cut.Instance.Layout.RegionOf(repository)!.Box;

    /// <summary>The thing is selected, the scene it is in drawn, and the box of that scene's bound given.</summary>
    private Box Into(IRenderedComponent<SkinPlane> cut, string id)
    {
        Enter(cut, id);
        Assert.Equal(Task, cut.Instance.Layout.Scope);
        return cut.Instance.Layout.Bound!.Box;
    }

    private void AssertLeft()
    {
        Assert.Null(Session.Scope);
        Assert.Null(Session.Selected);
        Assert.Equal(Task, Session.Focus);
    }

    /// <summary>The task is selected, its scene drawn, and the view come to rest on the scene's bound.</summary>
    private async Task<(IRenderedComponent<SkinPlane> Cut, Box Out)> TaskAtItsFit()
    {
        var cut = Draw();
        Enter(cut, Task);
        var bound = cut.Instance.Layout.Bound!.Box;
        await Rest(cut, bound, 1, false);
        return (cut, Times(bound, 2.5));
    }

    [Fact]
    public async Task A_tasks_scene_is_left_for_the_top_when_the_view_is_zoomed_out_to_hold_its_bound_twice_over()
    {
        var cut = Draw();
        var bound = Into(cut, Task);

        await Rest(cut, bound, 1);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, Times(bound, 2.5), 0.4);

        AssertLeft();
    }

    [Fact]
    public async Task A_selected_task_that_holds_nothing_steps_out_to_its_repository_when_the_view_is_zoomed_out_to_hold_it_twice_over()
    {
        var cut = Draw();
        var around = Around(cut, Bare);
        Assert.True(2.5 * Math.Max(around.Width, around.Height) < 2 * Math.Min(Region(cut, "bare").Width, Region(cut, "bare").Height), "the repository must be the bigger thing");
        await Rest(cut, around, 1);
        Enter(cut, Bare);
        Assert.Null(cut.Instance.Layout.Scope);

        await Rest(cut, around, 1);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, Times(around, 2.5), 0.4);

        Assert.Equal("bare", Session.Selected);
    }

    [Fact]
    public async Task A_tasks_scene_whose_bound_is_seen_less_than_twice_over_is_not_left_when_zoomed_out()
    {
        var cut = Draw();
        var bound = Into(cut, Task);
        await Rest(cut, bound, 1);

        await Rest(cut, Times(bound, 1.9), 0.5);

        Assert.Equal(Task, Session.Selected);
        Assert.Equal(Task, Session.Scope);
    }

    [Fact]
    public async Task A_selected_task_that_holds_nothing_seen_less_than_twice_over_stays_selected_when_zoomed_out()
    {
        var cut = Draw();
        var around = Around(cut, Bare);
        await Rest(cut, around, 1);
        Enter(cut, Bare);

        await Rest(cut, Times(around, 1.9), 0.5);

        Assert.Equal(Bare, Session.Selected);
    }

    [Fact]
    public async Task With_a_part_selected_zooming_out_leaves_its_tasks_scene_for_the_top()
    {
        var cut = Draw();
        var bound = Into(cut, Part);
        Assert.NotNull(cut.Instance.Layout.Find(Part));
        await Rest(cut, bound, 1);

        await Rest(cut, Times(bound, 2.5), 0.4);

        AssertLeft();
    }

    [Fact]
    public async Task With_an_attempt_selected_zooming_out_leaves_the_scene_the_same_way()
    {
        var cut = Draw();
        var bound = Into(cut, Part + "/a0");
        await Rest(cut, bound, 1);

        await Rest(cut, Times(bound, 2.5), 0.4);

        AssertLeft();
    }

    [Fact]
    public async Task With_a_link_selected_zooming_out_leaves_the_scene_it_starts_in()
    {
        var link = new WorldLink(Part, Task + "/p1", LinkKind.HandsOverTo, LinkState.Done);
        var cut = Draw(link);
        var bound = Into(cut, link.Id);
        await Rest(cut, bound, 1);

        await Rest(cut, Times(bound, 2.5), 0.4);

        AssertLeft();
    }

    [Fact]
    public async Task A_selected_repository_zoomed_far_out_selects_nothing()
    {
        var cut = Draw();
        var region = Region(cut);
        await Rest(cut, region, 1);
        Enter(cut, Repo);

        await Rest(cut, region, 1);
        Assert.Equal(Repo, Session.Selected);

        await Rest(cut, Times(region, 2.5), 0.4);

        Assert.Null(Session.Selected);
    }

    [Fact]
    public async Task A_repository_not_yet_zoomed_far_out_enough_stays_selected()
    {
        var cut = Draw();
        var region = Region(cut);
        await Rest(cut, region, 1);
        Enter(cut, Repo);

        await Rest(cut, Times(region, 1.5), 0.6);

        Assert.Equal(Repo, Session.Selected);
    }

    [Fact]
    public async Task Zooming_in_or_staying_at_the_same_zoom_never_leaves_a_scene()
    {
        var cut = Draw();
        var wide = Times(Into(cut, Task), 5);
        await Rest(cut, wide, 0.4);

        await Rest(cut, wide, 0.4);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 0.4 - 0.00005);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 1.0);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 2.0);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 0.3);
        AssertLeft();
    }

    [Fact]
    public async Task Zooming_in_or_staying_at_the_same_zoom_never_changes_the_selection_at_the_top()
    {
        var cut = Draw();
        var wide = Times(Around(cut, Bare), 4);
        await Rest(cut, wide, 0.4);
        Enter(cut, Bare);

        await Rest(cut, wide, 0.4);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, wide, 0.4 - 0.00005);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, wide, 1.0);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, wide, 2.0);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, wide, 0.3);
        Assert.Equal("bare", Session.Selected);
    }

    [Fact]
    public async Task A_view_already_nearly_at_the_furthest_zoom_in_does_not_take_a_scene_for_small()
    {
        var cut = Draw();
        var wide = Times(Into(cut, Task), 5);
        await Rest(cut, wide, 2.0);

        await Rest(cut, wide, 1.9);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 1.2);
        Assert.Equal(Task, Session.Selected);

        await Rest(cut, wide, 1.0);
        AssertLeft();
    }

    [Fact]
    public async Task A_view_already_nearly_at_the_furthest_zoom_in_does_not_take_a_thing_at_the_top_for_small()
    {
        var cut = Draw();
        var wide = Times(Around(cut, Bare), 4);
        await Rest(cut, wide, 2.0);
        Enter(cut, Bare);

        await Rest(cut, wide, 1.9);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, wide, 1.2);
        Assert.Equal(Bare, Session.Selected);

        await Rest(cut, wide, 1.0);
        Assert.Equal("bare", Session.Selected);
    }

    [Fact]
    public async Task With_nothing_selected_zooming_out_selects_nothing_and_asks_nothing_of_the_script()
    {
        var cut = Draw();
        var region = Region(cut);
        await Rest(cut, region, 1);

        await Rest(cut, Times(region, 4), 0.2);

        Assert.Null(Session.Selected);
        Assert.Empty(Script.Of("moveTo"));
        Assert.Equal(0, Passage(cut).Number);
    }

    [Fact]
    public async Task After_a_step_out_of_a_scene_a_passage_to_the_top_is_written_and_the_script_is_not_asked_to_move_and_focus_is_on_what_was_left()
    {
        Open("three-repositories");
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        var plane = page.FindComponent<SkinPlane>().Instance;
        var task = World.World.Nodes.First(n => n is { Kind: NodeKind.Task, Live: true, Repository: "demo" } && World.World.Children(n.Id).Any());
        await page.InvokeAsync(() => Session.Select(task.Id));
        page.WaitForAssertion(() => Assert.Equal(1, Passage(page).Number));
        var bound = plane.Layout.Bound!.Box;
        await page.InvokeAsync(() => plane.ViewSettled(bound.X, bound.Y, bound.Width, bound.Height, 1));

        var out_ = Times(bound, 2.5);
        await page.InvokeAsync(() => plane.ViewSettled(out_.X, out_.Y, out_.Width, out_.Height, 0.4, true));
        await page.InvokeAsync(() => { });

        page.WaitForAssertion(() => Assert.Equal(2, Passage(page).Number));
        Assert.Null(Session.Selected);
        Assert.Equal(task.Id, Session.Focus);
        Assert.Null(plane.Layout.Scope);
        AssertSame(bound, Passage(page).Was);
        AssertSame(Square(plane.Layout.Find(task.Id)!), Passage(page).Now);
        Assert.Empty(Script.Of("moveTo"));
    }

    [Fact]
    public async Task A_step_out_of_a_tasks_scene_puts_the_view_back_on_the_top_as_it_was_left_and_asks_for_no_move()
    {
        var cut = Draw();
        var top = Region(cut);
        await Rest(cut, top, 1);
        var bound = Into(cut, Task);
        await Rest(cut, bound, 1);
        var calls = Script.Calls.Count;

        await Rest(cut, Times(bound, 2.5), 0.4);
        cut.Render(p => p.Add(x => x.World, _world));

        cut.WaitForAssertion(() => Assert.Equal(2, Passage(cut).Number));
        Assert.DoesNotContain(Script.Calls.Skip(calls), c => c.Name is "moveTo" or "fit" or "start" or "show");
        AssertSame(top, Passage(cut).To);
    }

    [Fact]
    public async Task A_step_out_of_a_task_at_the_top_to_its_repository_is_followed_by_the_view_remaining_where_it_is()
    {
        var cut = Draw();
        var around = Around(cut, Bare);
        await Rest(cut, around, 1);
        Enter(cut, Bare);
        var calls = Script.Calls.Count;

        await Rest(cut, Times(around, 2.5), 0.4);
        cut.Render(p => p.Add(x => x.World, _world));

        Assert.Equal("bare", Session.Selected);
        Assert.DoesNotContain(Script.Calls.Skip(calls), c => c.Name is "moveTo" or "fit" or "start" or "show");
        Assert.Equal(0, Passage(cut).Number);
    }

    [Fact]
    public async Task A_glide_to_a_part_from_outside_the_plane_changes_nothing_however_far_it_zooms_out()
    {
        var (cut, wide) = await TaskAtItsFit();

        await cut.InvokeAsync(() => Session.GoTo(Part));
        await Rest(cut, wide, 0.4, false);

        Assert.Equal(Task, Session.Selected);
        Assert.Equal(Task, Session.Scope);
    }

    [Fact]
    public async Task Going_to_another_repository_from_the_sidebar_leaves_the_scene_for_the_top_and_puts_the_view_on_that_repository()
    {
        var (cut, wide) = await TaskAtItsFit();
        var passages = Passage(cut).Number;

        await cut.InvokeAsync(() => Session.GoTo("other"));
        cut.Render(p => p.Add(x => x.World, _world));

        Assert.Null(Session.Selected);
        Assert.Equal("other", Session.Focus);
        Assert.Null(cut.Instance.Layout.Scope);
        cut.WaitForAssertion(() => Assert.Equal(passages + 1, Passage(cut).Number));
        AssertSame(cut.Instance.Layout.RegionOf("other")!.Box, Passage(cut).To);

        await Rest(cut, wide, 0.4, false);

        Assert.Null(Session.Selected);
        Assert.Equal("other", Session.Focus);
    }

    [Fact]
    public async Task A_glide_that_follows_the_focus_to_the_desk_changes_nothing()
    {
        var (cut, wide) = await TaskAtItsFit();
        for (var i = 0; i < 6 && Session.Focus != Desk; i++)
        {
            await cut.InvokeAsync(() => Session.Press("ArrowLeft"));
        }

        Assert.Equal(Desk, Session.Focus);

        await Rest(cut, wide, 0.4, false);

        Assert.Equal((Task, Desk), (Session.Selected, Session.Focus));
    }

    [Fact]
    public async Task The_same_settle_with_the_wheel_turned_leaves_the_scene_and_a_settle_not_by_wheel_after_it_does_nothing_more()
    {
        var (cut, wide) = await TaskAtItsFit();
        for (var i = 0; i < 6 && Session.Focus != Desk; i++)
        {
            await cut.InvokeAsync(() => Session.Press("ArrowLeft"));
        }

        await Rest(cut, wide, 0.4, true);
        cut.Render(p => p.Add(x => x.World, _world));

        Assert.Null(Session.Selected);
        Assert.Equal(Task, Session.Focus);
        Assert.Null(cut.Instance.Layout.Scope);

        await Rest(cut, Times(wide, 2), 0.1, false);

        Assert.Null(Session.Selected);
        Assert.Equal(Task, Session.Focus);
    }

    [Fact]
    public async Task A_part_selected_and_zoomed_out_until_its_tasks_bound_fits_twice_over_selects_nothing_and_leaves_the_tasks_scene()
    {
        var cut = Draw();
        var region = cut.Instance.Layout.RegionOf(Repo)!.Box;
        await Rest(cut, region, 1, false);
        Enter(cut, Part);
        Assert.True(Session.IsOpened(Task));
        Assert.Equal(Task, cut.Instance.Layout.Scope);
        var moves = Script.Of("moveTo").Count();

        await Rest(cut, Times(region, 2.5), 0.2, true);
        cut.Render(p => p.Add(x => x.World, _world));

        Assert.Null(Session.Selected);
        Assert.Equal(Task, Session.Focus);
        Assert.Null(cut.Instance.Layout.Scope);
        Assert.False(Session.IsOpened(Task));
        Assert.Equal(moves, Script.Of("moveTo").Count());
    }
}
