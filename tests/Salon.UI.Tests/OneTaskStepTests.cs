using System.Web;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Layout;
using Salon.UI.Plane;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class OneTaskStepSessionTests
{
    private const string Desk = "demo/@desk";
    private const string Plan = "demo/@plan/TST-PL-1";
    private const string One = Plan + "/a";
    private const string Two = Plan + "/b";
    private const string None = Plan + "/c";
    private const string Bare = Plan + "/d";
    private const string Only = "demo/only";
    private const string Agent = Only + "/implement";
    private const string First = "demo/first";
    private const string Second = "demo/second";
    private const string Empty = "demo/empty";
    private const string Late = "demo/late";

    private static WorldNode Node(string id, NodeKind kind, string? parent) =>
        new() { Id = id, Kind = kind, Label = id[(id.LastIndexOf('/') + 1)..], Parent = parent, Repository = "demo" };

    /// <summary>A plan of a step with one task, one with two, one with none and one whose only task holds nothing.</summary>
    private static WorldView World(params WorldNode[] more) => new(
        [
            Node("demo", NodeKind.Repository, null),
            Node(Desk, NodeKind.Desk, "demo"),
            Node(Plan, NodeKind.Plan, Desk),
            Node(One, NodeKind.PlanStep, Plan),
            Node(Two, NodeKind.PlanStep, Plan),
            Node(None, NodeKind.PlanStep, Plan),
            Node(Bare, NodeKind.PlanStep, Plan),
            Node(Only, NodeKind.Task, One),
            Node(Agent, NodeKind.Agent, Only),
            Node(First, NodeKind.Task, Two),
            Node(Second, NodeKind.Task, Two),
            Node(Empty, NodeKind.Task, Bare),
            .. more,
        ],
        []);

    private static WorldSession Session(WorldView? world = null)
    {
        var session = new WorldSession();
        session.Show(world ?? World());
        return session;
    }

    private static (string?, string?, string?) Stands(WorldSession session) => (session.Selected, session.Focus, session.Scope);

    [Fact]
    public void Choosing_a_step_with_one_task_selects_the_task_and_shows_its_inside()
    {
        var session = Session();

        session.Select(One);

        Assert.Equal((Only, Only, Only), Stands(session));
        Assert.False(session.HoldsScene(One));
    }

    [Theory]
    [InlineData(" ")]
    [InlineData("Enter")]
    public void A_key_on_a_step_with_one_task_chooses_the_task(string key)
    {
        var session = Session();
        session.ClearTo(One);

        session.Press(key);

        Assert.Equal(Only, session.Selected);
    }

    [Fact]
    public void Choosing_a_step_with_one_task_that_holds_nothing_selects_the_task_in_the_plans_scene_with_focus_on_the_step()
    {
        var session = Session();

        session.Select(Bare);

        Assert.Equal((Empty, Bare, Plan), Stands(session));

        session.Leave();

        Assert.Equal((Plan, Bare, Plan), Stands(session));
    }

    [Theory]
    [InlineData(Only)]
    [InlineData(Agent)]
    public void Leaving_a_steps_only_task_or_what_is_in_it_goes_to_the_plan_with_focus_on_the_step(string selected)
    {
        var session = Session();
        session.Select(selected);

        session.Leave();

        Assert.Equal((Plan, One, Plan), Stands(session));
    }

    [Theory]
    [InlineData(Two, Two)]
    [InlineData(None, Plan)]
    public void A_step_with_several_tasks_or_none_is_chosen_itself(string step, string scope)
    {
        var session = Session();

        session.Select(step);

        Assert.Equal((step, step, scope), Stands(session));
    }

    [Fact]
    public void Leaving_a_task_of_a_step_with_several_goes_to_the_step()
    {
        var session = Session(World(Node(First + "/implement", NodeKind.Agent, First)));
        session.Select(First);

        session.Leave();

        Assert.Equal((Two, First), (session.Selected, session.Focus));
    }

    [Fact]
    public void A_selected_task_stays_selected_when_its_step_gains_a_second_and_leaving_then_goes_to_the_step()
    {
        var session = Session();
        session.Select(One);

        session.Show(World(Node(Late, NodeKind.Task, One)));

        Assert.Equal((Only, Only, Only), Stands(session));
        Assert.Null(session.StepOfOnly(Only));
        session.Leave();
        Assert.Equal((One, Only, One), Stands(session));
    }

    [Fact]
    public void A_selected_step_with_no_task_stays_selected_when_it_gains_its_first()
    {
        var session = Session();
        session.Select(None);

        session.Show(World(Node(Late, NodeKind.Task, None), Node(Late + "/implement", NodeKind.Agent, Late)));

        Assert.Equal((None, None, Plan), Stands(session));
    }

    [Fact]
    public void A_focus_on_a_task_that_becomes_its_steps_only_one_goes_to_the_step()
    {
        var session = Session();
        session.Select(Two);
        session.Move(FocusMove.In);
        Assert.Equal(First, session.Focus);

        var world = World();
        session.Show(new WorldView([.. world.Nodes.Where(n => n.Id != Second)], []));

        Assert.Equal((Two, Two, Plan), Stands(session));
    }
}

public class OneTaskStepPageTests : PlaneContext
{
    private static readonly Address Planned = new("DEM", Addresses.Plan, 1);

    private BunitNavigationManager Navigation => (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();

    private static string PlanId => WorldView.PlanNodeId("demo", Planned);

    private static string StepId(string letter) => WorldView.PlanStepNodeId("demo", Planned, letter);

    private string TaskOf(string letter) => World.World.Children(StepId(letter)).Single().Id;

    private static string? At(string uri) => HttpUtility.ParseQueryString(new Uri(uri).Query)["at"];

    private IRenderedComponent<WorldFrame> Frame(string? at) =>
        Render<WorldFrame>(p => p.Add(x => x.Skin, "outline").Add(x => x.ChildContent, (RenderFragment)(_ => { })).Add(x => x.At, at));

    [Fact]
    public void An_address_naming_a_step_with_one_task_opens_the_task_and_comes_to_name_it()
    {
        Open("plan-tree");
        var task = TaskOf("c");
        Navigation.NavigateTo($"/list?at={Uri.EscapeDataString(StepId("c"))}");

        var frame = Frame(StepId("c"));

        Assert.Equal(task, Session.Selected);
        frame.WaitForAssertion(() => Assert.Equal(task, At(Navigation.Uri)));
        Assert.Equal(Format.Title(Session.World.Find(task)!), frame.Find("aside.column .column-head h2").TextContent);
    }

    [Fact]
    public async Task A_new_address_naming_a_step_with_one_task_opens_the_task_even_where_it_was_open()
    {
        Open("plan-tree");
        var task = TaskOf("c");
        var frame = Frame(PlanId);
        await frame.InvokeAsync(() => Session.Select(task));
        frame.WaitForAssertion(() => Assert.Equal(task, At(Navigation.Uri)));
        Navigation.NavigateTo($"/list?at={Uri.EscapeDataString(StepId("c"))}");

        frame.Render(p => p.Add(x => x.At, StepId("c")));

        Assert.Equal(task, Session.Selected);
        frame.WaitForAssertion(() => Assert.Equal(task, At(Navigation.Uri)));
    }

    [Fact]
    public async Task The_crumbs_of_a_steps_only_task_open_the_steps_whole_text_and_a_task_of_several_has_none_to_open()
    {
        Open("plan-tree");
        Session.Select(StepId("c"));
        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        cut.Find(".column-crumbs .long-open").Click();
        Assert.Contains("Broken exports resume", cut.Find(".text-modal-body").TextContent);
        Assert.Contains("A broken export is taken up where it stopped.", cut.Find(".text-modal-body").TextContent);

        await cut.InvokeAsync(() => Session.Select(World.World.Children(StepId("d")).First().Id));
        cut.Render();

        Assert.Empty(cut.FindAll(".column-crumbs .long-open"));
    }

    [Fact]
    public async Task The_crumb_of_a_step_with_one_task_is_pressed_only_from_inside_the_task()
    {
        Open("plan-tree");
        var task = TaskOf("c");
        var step = Session.World.Find(StepId("c"))!;
        Session.Select(step.Id);
        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        var named = $".column-crumbs button[aria-label='{Session.SpokenNameOf(step)}']";
        Assert.Empty(cut.FindAll(named));

        await cut.InvokeAsync(() => Session.Select(World.World.Children(task).First().Id));
        cut.Render();
        cut.Find(named).Click();

        Assert.Equal(task, Session.Selected);
    }

    private IRenderedComponent<Pages.PlanePage> Page()
    {
        Open("plan-tree");
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        return page;
    }

    private static void Press(IRenderedComponent<Pages.PlanePage> page, string key) =>
        page.Find(".plane").KeyDown(new KeyboardEventArgs { Key = key });

    private static string? BoundOf(IRenderedComponent<Pages.PlanePage> page) => page.FindAll(".bound").SingleOrDefault()?.GetAttribute("data-of");

    [Fact]
    public async Task On_the_plane_a_step_with_one_task_is_entered_and_left_by_its_mark()
    {
        var page = Page();
        var step = StepId("c");
        var task = TaskOf("c");
        await page.InvokeAsync(() => Session.Select(PlanId));
        await page.InvokeAsync(() => Session.Select(step));
        page.WaitForAssertion(() => Assert.Equal(task, BoundOf(page)));

        Press(page, "Escape");

        Assert.Equal((PlanId, step), (Session.Selected, Session.Focus));
        page.WaitForAssertion(() => Assert.Equal(PlanId, BoundOf(page)));
        Assert.Equal(PlaneMark.ElementId(step), page.Find(".plane").GetAttribute("aria-activedescendant"));

        Press(page, "Enter");

        Assert.Equal(task, Session.Selected);
        page.WaitForAssertion(() => Assert.Equal(task, BoundOf(page)));
    }

    [Fact]
    public async Task Zooming_out_of_a_steps_only_task_goes_to_the_plan()
    {
        var page = Page();
        var task = TaskOf("c");
        await page.InvokeAsync(() => Session.Select(task));
        page.WaitForAssertion(() => Assert.Equal(task, BoundOf(page)));
        var plane = page.FindComponent<Plane.Plane>();
        var bound = plane.Instance.Layout.Bound!.Box;
        Task Settled(double zoom) => plane.InvokeAsync(() => plane.Instance.ViewSettled(
            bound.CentreX - (2 * bound.Width), bound.CentreY - (2 * bound.Height), 4 * bound.Width, 4 * bound.Height, zoom, byWheel: true));

        await Settled(0.5);
        await Settled(0.25);

        Assert.Equal((PlanId, StepId("c")), (Session.Selected, Session.Focus));
    }

    [Fact]
    public async Task The_scene_of_a_steps_only_task_is_held_by_the_plan_and_not_the_step()
    {
        var page = Page();
        await page.InvokeAsync(() => Session.Select(StepId("c")));
        page.WaitForAssertion(() => Assert.Equal(TaskOf("c"), BoundOf(page)));

        var layout = page.FindComponent<Plane.Plane>().Instance.Layout;

        Assert.Equal(PlanId, layout.FlowIn!.Of);
        Assert.DoesNotContain(layout.Proxies, p => p.Of == StepId("c"));
    }
}
