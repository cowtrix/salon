using Bunit;
using Salon.Core;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

public class ColumnCrumbsTests : PlaneContext
{
    private IRenderedComponent<TasksPage> List(string scene = "three-repositories")
    {
        Open(scene);
        WithCommands();
        return RenderList();
    }

    private async Task Select(IRenderedComponent<TasksPage> cut, string id)
    {
        await cut.InvokeAsync(() => Session.Select(id));
        cut.WaitForAssertion(() => Assert.Equal(id, Session.Selected));
    }

    private static AngleSharp.Dom.IElement Column(IRenderedComponent<TasksPage> cut) => cut.Find("aside.column");

    private static string[] Crumbs(IRenderedComponent<TasksPage> cut) =>
        [.. Column(cut).QuerySelectorAll("nav.column-crumbs li").Select(li => li.TextContent.Trim())];

    private static string[] Buttons(IRenderedComponent<TasksPage> cut) =>
        [.. Column(cut).QuerySelectorAll("nav.column-crumbs li button").Select(b => b.TextContent.Trim())];

    private WorldNode Of(NodeKind kind, Func<WorldNode, bool>? where = null) =>
        World.World.Nodes.First(n => n.Kind == kind && n.Repository == "demo" && (where?.Invoke(n) ?? true));

    private static string Label(WorldNode node) => node.Label.Length > 0 ? node.Label : node.Id;

    [Fact]
    public async Task A_task_shows_its_repository_as_a_button_and_does_not_name_itself()
    {
        var cut = List();
        var task = Of(NodeKind.Task, n => n.Live);

        await Select(cut, task.Id);

        Assert.Equal(["demo"], Crumbs(cut));
        Assert.Equal(["demo"], Buttons(cut));
    }

    [Fact]
    public async Task A_part_shows_the_way_down_to_it_and_each_step_above_it_selects_that_step()
    {
        var cut = List();
        var agent = Of(NodeKind.Agent, n => World.World.Find(n.Parent!)!.Live);
        var task = World.World.Find(agent.Parent!)!;
        await Select(cut, agent.Id);

        Assert.Equal(["demo", Format.Cut(Label(task), 28)], Crumbs(cut));
        Assert.Equal(2, Buttons(cut).Length);

        Column(cut).QuerySelectorAll("nav.column-crumbs li button")[1].Click();
        Assert.Equal(task.Id, Session.Selected);

        await Select(cut, agent.Id);
        Column(cut).QuerySelectorAll("nav.column-crumbs li button")[0].Click();
        Assert.Equal("demo", Session.Selected);
    }

    [Fact]
    public async Task An_attempt_shows_the_three_steps_above_it_all_as_buttons()
    {
        var cut = List("review-loop");
        var attempt = World.World.Nodes.First(n => n.Kind == NodeKind.Attempt);
        await Select(cut, attempt.Id);

        var path = Session.PathTo(attempt.Id);

        Assert.Equal(4, path.Count);
        Assert.Equal(path.SkipLast(1).Select(n => Format.Cut(Label(n), 28)), Crumbs(cut));
        Assert.Equal(3, Buttons(cut).Length);
    }

    [Fact]
    public async Task A_selected_link_shows_the_way_to_where_it_starts_all_as_buttons()
    {
        var cut = List("review-loop");
        var link = World.World.Links.First();
        await Select(cut, link.Id);

        var path = Session.PathTo(link.From);

        Assert.Equal(path.Select(n => Format.Cut(Label(n), 28)), Crumbs(cut));
        Assert.Equal(path.Count, Buttons(cut).Length);
        Assert.DoesNotContain("link", Crumbs(cut));
    }

    [Fact]
    public async Task Nothing_in_the_crumbs_is_marked_current()
    {
        var cut = List("review-loop");
        var attempt = World.World.Nodes.First(n => n.Kind == NodeKind.Attempt);
        await Select(cut, attempt.Id);

        Assert.NotEmpty(Crumbs(cut));
        Assert.Empty(Column(cut).QuerySelectorAll("nav.column-crumbs [aria-current]"));
    }

    [Fact]
    public async Task A_selected_repository_has_nothing_above_it_so_there_is_no_nav()
    {
        var cut = List();
        await Select(cut, "demo");

        Assert.Empty(Column(cut).QuerySelectorAll("nav.column-crumbs"));
    }

    [Fact]
    public async Task A_long_label_above_the_selection_is_cut()
    {
        var cut = List("review-loop");
        var deep = World.World.Nodes.First(n => n.Kind == NodeKind.Attempt);
        await Select(cut, deep.Id);

        Assert.NotEmpty(Crumbs(cut));
        Assert.All(Crumbs(cut), c => Assert.True(c.Length <= 29));
    }

    [Fact]
    public async Task The_selected_node_is_not_among_the_crumbs()
    {
        var cut = List();
        var task = Of(NodeKind.Task, n => n.Live);
        await Select(cut, task.Id);

        Assert.DoesNotContain(Format.Cut(Label(task), 28), Crumbs(cut));
    }

    [Fact]
    public async Task Selecting_a_crumb_goes_up_the_world_without_leaving_the_selection_behind()
    {
        var cut = List("review-loop");
        var attempt = World.World.Nodes.First(n => n.Kind == NodeKind.Attempt);
        await Select(cut, attempt.Id);

        var parents = Session.PathTo(attempt.Id).SkipLast(1).Select(n => n.Id).ToList();
        for (var i = parents.Count - 1; i >= 0; i--)
        {
            await Select(cut, attempt.Id);
            Column(cut).QuerySelectorAll("nav.column-crumbs li button")[i].Click();
            Assert.Equal(parents[i], Session.Selected);
        }
    }

    [Fact]
    public async Task Close_is_there_only_while_something_is_selected_and_selects_nothing()
    {
        var cut = List();
        Assert.Empty(Column(cut).QuerySelectorAll("button.close"));

        await Select(cut, Of(NodeKind.Task, n => n.Live).Id);
        var close = Column(cut).QuerySelector("button.close")!;
        Assert.Equal("Close", close.GetAttribute("aria-label"));

        close.Click();

        Assert.Null(Session.Selected);
        cut.WaitForAssertion(() => Assert.Empty(Column(cut).QuerySelectorAll("button.close")));
    }

    [Fact]
    public async Task Close_is_there_for_a_selected_link_too()
    {
        var cut = List("review-loop");
        await Select(cut, World.World.Links.First().Id);

        Column(cut).QuerySelector("button.close")!.Click();

        Assert.Null(Session.Selected);
    }

    [Fact]
    public void With_nothing_selected_the_column_shows_the_repository_above_the_desk()
    {
        var cut = List();

        Assert.Equal(["demo"], Crumbs(cut));
        Assert.Null(Session.Selected);
    }
}
