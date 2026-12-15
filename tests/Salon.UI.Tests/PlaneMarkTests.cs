using System.Globalization;
using Bunit;
using Salon.Core;
using Salon.UI.Plane;
using Salon.UI.World;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneLabelTests : PlaneContext
{
    private async Task<IRenderedComponent<SkinPlane>> Drawn(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        await Settle(cut, 1, World.Repositories[0].Key);
        return cut;
    }

    private static string? LabelOf(AngleSharp.Dom.IElement mark) => mark.QuerySelector(":scope > text.label")?.TextContent;

    [Fact]
    public async Task A_desk_is_labelled_Desk_and_a_repository_with_a_desk_has_no_mark_of_its_own()
    {
        var cut = await Drawn("three-repositories");

        var desks = cut.FindAll(".mark.desk");

        Assert.Equal(3, desks.Count);
        Assert.All(desks, d => Assert.Equal("Desk", LabelOf(d)));
        Assert.Empty(cut.FindAll(".mark.repository"));
    }

    [Fact]
    public async Task A_repository_with_no_desk_of_the_scenes_making_has_the_plain_desk_and_no_mark_of_its_own()
    {
        var cut = await Drawn("quiet-task");

        var mark = Assert.Single(cut.FindAll(".mark.desk"));

        Assert.Equal("Desk", LabelOf(mark));
        Assert.Empty(cut.FindAll(".mark.repository"));
    }

    [Fact]
    public async Task Pressing_a_desk_that_may_be_talked_to_points_the_bar_at_it()
    {
        var cut = await Drawn("swarm");
        var desk = World.World.Nodes.Single(n => n.Kind == NodeKind.Desk);
        Assert.True(desk.MayBeTalkedTo);
        var asked = 0;
        Session.TalkAsked += () => asked++;

        cut.Find(".mark.desk").Click();

        Assert.Equal(desk.Id, Session.Selected);
        Assert.Equal(desk.Id, Session.Listener?.Id);
        Assert.Equal(1, asked);
    }

    [Fact]
    public async Task A_tasks_label_is_its_name_under_its_mark_and_a_small_finished_task_has_none()
    {
        var cut = await Drawn("sixty-finished");
        var layout = cut.Instance.Layout;

        var tasks = Marks(cut).Where(m => Kind(m.Value) == "task").ToList();

        Assert.Contains(tasks, t => World.World.Find(t.Key)!.Live);
        Assert.Contains(tasks, t => !World.World.Find(t.Key)!.Live);
        Assert.All(tasks, t =>
        {
            var node = World.World.Find(t.Key)!;
            var mark = layout.Find(t.Key)!;
            var label = t.Value.QuerySelector(":scope > text.label");
            if (node.Live)
            {
                // Under a ring the label stands clear of it.
                var ring = World.World.Children(t.Key).Any(PlaneLayout.IsFlow);
                Assert.Equal(ring, t.Value.QuerySelector(".held") is not null);
                Assert.Equal(Format.Cut(node.Label, 20), label!.TextContent);
                Assert.True(double.Parse(label.GetAttribute("y")!, CultureInfo.InvariantCulture) > OuterEdge(t.Value, mark.R), $"{t.Key}: the label is on its mark");
                Assert.Null(label.GetAttribute("x"));
            }
            else
            {
                Assert.Null(label);
            }
        });
    }

    [Fact]
    public async Task A_task_shows_its_icon_or_else_its_state_glyph_inside_and_no_label_inside()
    {
        var cut = await Drawn("three-repositories");

        var tasks = cut.FindAll(".mark.task");

        Assert.NotEmpty(tasks);
        Assert.All(tasks, t =>
        {
            var node = World.World.Find(NodeId(t))!;
            var glyph = t.QuerySelector(":scope > path.glyph.state");
            var icon = t.QuerySelector(":scope > text.icon");
            if (node.Icon is null)
            {
                Assert.Equal(PlaneIcons.Sign(node.State).Path, glyph!.GetAttribute("d"));
                Assert.Null(icon);
            }
            else
            {
                Assert.Null(glyph);
                Assert.Equal(node.Icon, icon!.TextContent);
            }

            Assert.All(t.QuerySelectorAll(":scope > text"), x => Assert.Contains(x.ClassName, new[] { "label", "icon" }));
        });
    }

    [Fact]
    public async Task The_count_of_what_waits_on_the_human_is_on_the_centre_mark()
    {
        var cut = await Drawn("three-repositories");

        var waiting = cut.FindAll(".mark.desk").ToDictionary(d => NodeId(d), d => d.QuerySelector(".waiting-count text")?.TextContent);

        Assert.Equal(
            World.World.Nodes.Where(n => n.Kind == NodeKind.Desk).ToDictionary(d => d.Id, d => World.World.Children(d.Repository).Count(n => n.WaitsOnHuman) is var c and > 0 ? c.ToString(CultureInfo.InvariantCulture) : null),
            waiting);
        Assert.Contains(waiting.Values, v => v is not null);
        Assert.All(cut.FindAll(".mark.task"), t => Assert.Null(t.QuerySelector(".waiting-count")));
    }
}

public class NamedTaskDrawingTests : PlaneContext
{
    private static readonly TaskView Named = Samples.AtGate() with { Name = "Fix the login", Icon = "\U0001F527" };
    private static readonly TaskView Plain = Samples.Running();

    private static WorldView WorldOf(params TaskView[] tasks) => WorldView.Of([new(FakeFeed.Demo)], tasks);

    private async Task<IRenderedComponent<SkinPlane>> Drawn(WorldView world)
    {
        Open("quiet-task", show: false);
        Session.Show(world);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        await Settle(cut, 1, FakeFeed.Demo);
        return cut;
    }

    private static string Id(TaskView task) => WorldView.TaskNodeId(task.Repository, task.TaskId);

    [Fact]
    public async Task A_named_tasks_mark_draws_its_icon_in_place_of_the_glyph_and_keeps_the_state_sign_at_the_corner()
    {
        var world = WorldOf(Named, Plain);
        var cut = await Drawn(world);

        var mark = cut.Find($".mark[id='{PlaneMarkId(world, Named)}']");
        var node = world.Find(Id(Named))!;

        Assert.Equal(node.Icon, mark.QuerySelector(":scope > text.icon")!.TextContent);
        Assert.Null(mark.QuerySelector(":scope > path.glyph.state"));
        var sign = mark.QuerySelector(":scope > g.sign")!;
        Assert.Equal(PlaneIcons.Sign(node.State).Path, sign.QuerySelector("path")!.GetAttribute("d"));
        Assert.Contains("translate(", sign.GetAttribute("transform"));
        Assert.DoesNotContain("translate(0", sign.GetAttribute("transform"));

        var plain = cut.Find($".mark[id='{PlaneMarkId(world, Plain)}']");
        Assert.NotNull(plain.QuerySelector(":scope > path.glyph.state"));
        Assert.Null(plain.QuerySelector(":scope > text.icon"));
    }

    [Fact]
    public async Task A_name_and_icon_that_look_like_markup_are_shown_as_text_in_the_mark_the_list_and_the_column()
    {
        var task = Named with { Name = Samples.Markup, Icon = "<b>" };
        var world = WorldOf(task);
        var cut = await Drawn(world);
        Assert.Empty(cut.FindAll("script"));
        Assert.Empty(cut.FindAll(".mark b"));

        var outline = Render<Outline>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        Assert.Empty(outline.FindAll("script"));
        Assert.Empty(outline.FindAll("b"));
        Assert.Contains(outline.FindAll("span.what"), w => w.TextContent == $"<b> {Samples.Markup}");

        await cut.InvokeAsync(() => Session.Select(Id(task)));
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        Assert.Equal($"<b> {Samples.Markup}", column.Find(".column-head h2").TextContent);
        Assert.Empty(column.FindAll(".column-head b"));
    }

    [Fact]
    public async Task The_list_and_the_column_show_the_icon_before_the_name_and_an_unnamed_task_its_description()
    {
        var world = WorldOf(Named, Plain);
        await Drawn(world);
        var outline = Render<Outline>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));

        var whats = outline.FindAll("span.what").Select(w => w.TextContent).ToList();
        Assert.Contains("\U0001F527 Fix the login", whats);
        Assert.Contains("Fix the importer", whats);

        Session.Select(Id(Named));
        Assert.Equal("\U0001F527 Fix the login", Render<WorldColumn>(p => p.Add(x => x.Session, Session)).Find(".column-head h2").TextContent);
        Session.Select(Id(Plain));
        Assert.Equal("Fix the importer", Render<WorldColumn>(p => p.Add(x => x.Session, Session)).Find(".column-head h2").TextContent);
    }

    private static string PlaneMarkId(WorldView world, TaskView task) => PlaneMark.ElementId(world.Find(Id(task))!.Id);
}
