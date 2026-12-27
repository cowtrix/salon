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
    public async Task A_tasks_label_is_its_name_under_its_mark()
    {
        var cut = await Drawn("sixty-finished");
        var layout = cut.Instance.Layout;

        var tasks = Marks(cut).Where(m => Kind(m.Value) == "task").ToList();

        Assert.NotEmpty(tasks);
        Assert.All(tasks, t =>
        {
            var node = World.World.Find(t.Key)!;
            var mark = layout.Find(t.Key)!;
            var label = t.Value.QuerySelector(":scope > text.label");

            // Under a ring the label stands clear of it.
            var ring = World.World.Children(t.Key).Any(PlaneLayout.IsFlow);
            Assert.Equal(ring, t.Value.QuerySelector(".held") is not null);
            Assert.Equal(Format.Cut(node.Label, 20), label!.TextContent);
            Assert.True(double.Parse(label.GetAttribute("y")!, CultureInfo.InvariantCulture) > OuterEdge(t.Value, mark.R), $"{t.Key}: the label is on its mark");
            Assert.Null(label.GetAttribute("x"));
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
    public async Task A_plan_shows_its_icon_in_its_square_or_else_the_document_sign_and_its_label_holds_no_icon()
    {
        var cut = await Drawn("busy-desk");

        var plans = cut.FindAll(".mark.plan");

        Assert.Contains(plans, p => World.World.Find(NodeId(p))!.Icon is { Length: > 0 });
        Assert.Contains(plans, p => World.World.Find(NodeId(p))!.Icon is null or { Length: 0 });
        Assert.All(plans, p =>
        {
            var node = World.World.Find(NodeId(p))!;
            var glyph = p.QuerySelector(":scope > path.glyph");
            var icon = p.QuerySelector(":scope > text.icon");
            if (string.IsNullOrEmpty(node.Icon))
            {
                Assert.Equal(PlaneIcons.Kind(node), glyph!.GetAttribute("d"));
                Assert.Null(icon);
            }
            else
            {
                Assert.Null(glyph);
                Assert.Equal(node.Icon, icon!.TextContent);
                Assert.DoesNotContain(node.Icon, p.QuerySelector(":scope > text.label")?.TextContent ?? "");
            }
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

public class PlaneLabelRoomTests : PlaneContext
{
    private static Wanted Words(string key, Mark mark, LabelRank rank) => new(key, mark, $"Words of the {key} mark", rank, 21, 38);

    [Theory]
    [InlineData(0.4)]
    [InlineData(0.25)]
    public async Task The_one_plan_that_runs_among_twenty_finished_tasks_has_its_short_title_in_letters_one_can_read(double zoom)
    {
        Open("plan-among-finished");
        var cut = RenderPlane();

        await Settle(cut, zoom, World.Repositories[0].Key);

        var plan = World.World.Nodes.Single(n => n.Kind == NodeKind.Plan);
        var label = Marks(cut)[plan.Id].QuerySelector(":scope > text.label.sized")!;
        Assert.Equal("DEM-PL-1 Resumable exports", label.TextContent);
        var size = double.Parse(label.GetAttribute("style")!["font-size: ".Length..^2], CultureInfo.InvariantCulture);
        Assert.True(size * zoom >= PlaneLabels.Legible, $"{size * zoom} pixels");
    }

    [Fact]
    public void Where_there_is_not_room_for_all_what_waits_and_what_runs_are_named_before_finished_work()
    {
        var mark = new Mark("m", 0, 0, 30);

        var placed = PlaneLabels.Of(
            [Words("finished", mark, LabelRank.Finished), Words("running", mark, LabelRank.UnderWay), Words("waiting", mark, LabelRank.WaitsOnYou)],
            [],
            1);

        // Under the mark is the first place, over it the second, and there is no third.
        Assert.False(placed.ContainsKey("waiting"));
        Assert.True(placed["running"].Y < 0);
        Assert.Null(placed["finished"].Text);
    }

    [Fact]
    public void Where_waiting_neighbours_fall_back_to_addresses_a_waiting_thing_with_room_keeps_its_whole_name()
    {
        // Three as close as neighbours of a row stand, in a room too narrow for long names aside, and one far off.
        static Wanted Waiting(int n, double x) => new($"{n}", new Mark($"{n}", x, 0, 80), $"Waiting task {n}", LabelRank.WaitsOnYou, 100, 90)
        {
            Least = $"SAL-TK-106{n}",
            Shares = new Box(x < 1000 ? -800 : x - 800, -800, 1600, 1600),
        };

        var placed = PlaneLabels.Of([Waiting(1, -200), Waiting(2, 0), Waiting(3, 200), Waiting(4, 3000)], [], 0.12);

        string[] near = ["1", "2", "3"];
        Assert.All(near, key => Assert.True(!placed.TryGetValue(key, out var one) || one.Text is not null, $"{key} has no name"));
        Assert.Contains(near, key => placed.TryGetValue(key, out var one) && one.Text!.StartsWith("SAL-TK-", StringComparison.Ordinal));
        // Nothing differs: its whole name is written under it, as the stylesheet draws it.
        Assert.False(placed.ContainsKey("4"));
    }

    [Fact]
    public void A_name_does_not_lie_on_another_mark_or_on_the_view_switch()
    {
        // The view switch is over the top right corner, just under the mark.
        var mark = new Mark("m", 960, 20, 10);
        var view = new Box(0, 0, 1000, 1000);

        var placed = PlaneLabels.Of(
            [new("m", mark, "Ship", LabelRank.UnderWay, 21, 18)],
            [("m", new Box(950, -10, 20, 20)), .. PlaneLabels.Controls(view, 1).Select(box => ((string?)null, box))],
            1);

        Assert.Null(placed["m"].Text);

        var between = PlaneLabels.Of(
            [new("m", new Mark("m", 500, 500, 10), "Ship", LabelRank.UnderWay, 21, 18)],
            [("other", new Box(480, 520, 40, 40))],
            1);

        Assert.True(between["m"].Y < 0);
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
