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
    public async Task A_task_shows_its_repository_as_a_button_and_itself_as_the_place_it_is()
    {
        var cut = List();
        var task = Of(NodeKind.Task, n => n.Live);

        await Select(cut, task.Id);

        Assert.Equal(["demo", Format.Cut(Label(task), 28)], Crumbs(cut));
        Assert.Equal(["demo"], Buttons(cut));
        var here = Column(cut).QuerySelector("nav.column-crumbs [aria-current=location]")!;
        Assert.Equal(Format.Cut(Label(task), 28), here.TextContent);
        Assert.Equal("span", here.TagName.ToLowerInvariant());
        Assert.Single(Column(cut).QuerySelectorAll("nav.column-crumbs [aria-current]"));
    }

    [Fact]
    public async Task A_part_shows_the_way_down_to_it_and_each_step_above_it_selects_that_step()
    {
        var cut = List();
        var agent = Of(NodeKind.Agent, n => World.World.Find(n.Parent!)!.Live);
        var task = World.World.Find(agent.Parent!)!;
        await Select(cut, agent.Id);

        Assert.Equal(["demo", Format.Cut(Label(task), 28), Format.Cut(Label(agent), 28)], Crumbs(cut));
        Assert.Equal(2, Buttons(cut).Length);

        Column(cut).QuerySelectorAll("nav.column-crumbs li button")[1].Click();
        Assert.Equal(task.Id, Session.Selected);

        await Select(cut, agent.Id);
        Column(cut).QuerySelectorAll("nav.column-crumbs li button")[0].Click();
        Assert.Equal("demo", Session.Selected);
    }

    [Fact]
    public async Task An_attempt_has_four_steps_and_the_last_is_not_a_button()
    {
        var cut = List("review-loop");
        var attempt = World.World.Nodes.First(n => n.Kind == NodeKind.Attempt);
        await Select(cut, attempt.Id);

        var path = Session.PathTo(attempt.Id);

        Assert.Equal(4, path.Count);
        Assert.Equal(path.Select(n => Format.Cut(Label(n), 28)), Crumbs(cut));
        Assert.Equal(3, Buttons(cut).Length);
    }

    [Fact]
    public async Task A_selected_link_shows_the_way_to_where_it_starts_and_then_the_word_link()
    {
        var cut = List("review-loop");
        var link = World.World.Links.First();
        await Select(cut, link.Id);

        var path = Session.PathTo(link.From);

        Assert.Equal([.. path.Select(n => Format.Cut(Label(n), 28)), "link"], Crumbs(cut));
        Assert.Equal(path.Count, Buttons(cut).Length);
        Assert.Equal("link", Column(cut).QuerySelector("nav.column-crumbs [aria-current=location]")!.TextContent);
    }

    [Fact]
    public async Task A_selected_repository_shows_just_itself_and_a_long_label_is_cut()
    {
        var cut = List();
        await Select(cut, "demo");

        Assert.Equal(["demo"], Crumbs(cut));
        Assert.Empty(Buttons(cut));
        Assert.All(Crumbs(cut), c => Assert.True(c.Length <= 29));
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
    public void With_nothing_selected_the_column_still_shows_where_the_subject_stands()
    {
        var cut = List();

        Assert.Equal(["demo", "Desk"], Crumbs(cut));
        Assert.Null(Session.Selected);
    }
}
