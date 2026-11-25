using Bunit;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneStateTests : PlaneContext
{
    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    private static AngleSharp.Dom.IElement StateSign(AngleSharp.Dom.IElement mark) =>
        mark.Children.First(c => c.ClassList.Contains("sign") && !c.ClassList.Contains("sign-stalled") && !c.ClassList.Contains("waiting-count"));

    [Fact]
    public void Every_state_has_a_sign_of_its_own_name_and_its_own_shape()
    {
        var signs = Enum.GetValues<NodeState>().Select(PlaneIcons.Sign).ToList();

        Assert.Equal(signs.Count, signs.Select(s => s.Name).Distinct().Count());
        Assert.Equal(signs.Count, signs.Select(s => s.Path).Distinct().Count());
        Assert.DoesNotContain(PlaneIcons.Stalled, signs.Select(s => s.Path));
        Assert.All(signs, s => Assert.NotEmpty(s.Path));
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public async Task A_mark_shows_its_state_by_a_colour_class_and_by_the_sign_of_that_state(string scene)
    {
        var mock = Open(scene);
        var cut = RenderPlane();
        await Settle(cut, 1, mock.Repositories[0].Key);

        var shown = Marks(cut).Where(m => Kind(m.Value) != "repository" || mock.World.Find(m.Key)!.State == NodeState.Failed).ToList();

        Assert.NotEmpty(shown);
        Assert.All(shown, pair =>
        {
            var sign = PlaneIcons.Sign(mock.World.Find(pair.Key)!.State);
            Assert.Contains(sign.Name, pair.Value.ClassList);
            Assert.Contains($"sign-{sign.Name}", StateSign(pair.Value).ClassList);
            Assert.Equal(sign.Path, StateSign(pair.Value).QuerySelector("path")!.GetAttribute("d"));
        });
        var shapes = shown.GroupBy(p => mock.World.Find(p.Key)!.State, p => StateSign(p.Value).QuerySelector("path")!.GetAttribute("d")).ToList();
        Assert.All(shapes, g => Assert.Single(g.Distinct()));
        Assert.Equal(shapes.Count, shapes.Select(g => g.First()).Distinct().Count());
    }

    [Fact]
    public async Task A_tasks_mark_has_a_ring_whose_dash_is_the_share_of_its_steps_done()
    {
        var mock = Open("three-repositories");
        var cut = RenderPlane();
        await Settle(cut, 0.4, "demo");

        var tasks = Marks(cut).Where(m => Kind(m.Value) == "task").ToList();
        var dashes = tasks.Select(t =>
        {
            var progress = mock.World.Find(t.Key)!.Progress!;
            var dash = $"{PlaneIcons.N(100d * progress.Done / progress.Total)} 100";
            Assert.Equal(dash, t.Value.Children.Single(c => c.ClassList.Contains("progress")).GetAttribute("stroke-dasharray"));
            return dash;
        }).ToList();

        Assert.NotEmpty(tasks);
        Assert.True(dashes.Distinct().Count() > 1);
    }

    [Fact]
    public async Task A_running_agent_has_a_turning_ring_and_no_other_agent_has_one()
    {
        var mock = Open("swarm");
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");

        var agents = Marks(cut).Where(m => Kind(m.Value) == "agent").ToList();

        Assert.Contains(agents, a => mock.World.Find(a.Key)!.State == NodeState.Running);
        Assert.Contains(agents, a => mock.World.Find(a.Key)!.State != NodeState.Running);
        Assert.All(agents, a => Assert.Equal(mock.World.Find(a.Key)!.State == NodeState.Running, a.Value.Children.Any(c => c.ClassList.Contains("turning"))));
    }

    [Fact]
    public async Task A_stalled_node_carries_the_stalled_sign_and_no_other_does()
    {
        var mock = Open("three-repositories");
        var cut = RenderPlane();
        await Settle(cut, 0.4, "demo");

        var marks = Marks(cut);

        Assert.Contains(marks, m => mock.World.Find(m.Key)!.Stalled);
        Assert.All(marks, pair =>
        {
            var stalled = pair.Value.Children.Where(c => c.ClassList.Contains("sign-stalled")).ToList();
            Assert.Equal(mock.World.Find(pair.Key)!.Stalled, stalled.Count == 1);
            Assert.Equal(mock.World.Find(pair.Key)!.Stalled, pair.Value.ClassList.Contains("stalled"));
            Assert.All(stalled, s => Assert.Equal(PlaneIcons.Stalled, s.QuerySelector("path")!.GetAttribute("d")));
        });
    }
}

public class PlaneMarkTextTests
{
    [Fact]
    public void A_label_is_wrapped_at_about_fifteen_characters()
    {
        Assert.Equal(["Fix the", "importer's date", "parsing"], PlaneMark.Lines("Fix the importer's date parsing"));
        Assert.Equal(["Short"], PlaneMark.Lines("Short"));
        Assert.Equal(["a b c d e f g h"], PlaneMark.Lines("a b c d e f g h"));
        Assert.Empty(PlaneMark.Lines("   "));
    }

    [Fact]
    public void A_label_of_more_than_three_lines_is_cut_with_an_ellipsis_on_the_third()
    {
        var lines = PlaneMark.Lines("one two three four five six seven eight nine ten eleven twelve");

        Assert.Equal(["one two three", "four five six", "seven eight…"], lines);
    }

    [Fact]
    public void A_word_longer_than_a_line_is_cut_with_an_ellipsis()
    {
        var lines = PlaneMark.Lines("Supercalifragilisticexpialidocious");

        var line = Assert.Single(lines);
        Assert.True(line.Length <= 16);
        Assert.EndsWith("…", line);
    }

    [Fact]
    public void No_label_is_ever_more_than_three_lines_of_sixteen_characters()
    {
        foreach (var label in new[] { "x", "a very long label with many many short words in it and then some more", new string('w', 80), "tiny tiny tiny tiny tiny tiny tiny tiny tiny" })
        {
            var lines = PlaneMark.Lines(label);

            Assert.InRange(lines.Count, 1, 3);
            Assert.All(lines, l => Assert.InRange(l.Length, 1, 16));
        }
    }
}

public class PlaneBandTests : PlaneContext
{
    private static HashSet<string> Kinds(IRenderedComponent<SkinPlane> cut) => [.. cut.FindAll(".mark").Select(Kind)];

    [Fact]
    public async Task The_far_band_draws_only_a_mark_for_each_repository_with_what_waits_on_the_human()
    {
        var mock = Open("three-repositories");
        var cut = RenderPlane();
        await Settle(cut, 0.05, "demo");

        var marks = Marks(cut);

        Assert.Equal(mock.Repositories.Select(r => r.Key).Order(StringComparer.Ordinal), marks.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(["repository"], Kinds(cut));
        Assert.Equal(3, cut.FindAll(".region").Count);
        Assert.Empty(cut.FindAll("path.link"));
        var waiting = marks.ToDictionary(m => m.Key, m => mock.World.Children(m.Key).Count(n => n.WaitsOnHuman));
        Assert.Contains(waiting, w => w.Value > 0);
        Assert.All(marks, pair =>
        {
            var count = pair.Value.QuerySelector(".waiting-count text");
            Assert.Equal(waiting[pair.Key] > 0 ? waiting[pair.Key].ToString(System.Globalization.CultureInfo.InvariantCulture) : null, count?.TextContent);
        });
    }

    [Fact]
    public async Task The_far_band_draws_no_earlier_mark()
    {
        Open("sixty-finished");
        var cut = RenderPlane();
        await Settle(cut, 0.05, "demo");

        Assert.Empty(cut.FindAll(".rest"));
    }

    [Fact]
    public async Task The_middle_band_draws_desks_and_a_mark_for_each_task_and_nothing_inside_them()
    {
        var mock = Open("three-repositories");
        var cut = RenderPlane();
        await Settle(cut, 0.4, "demo");

        var layout = cut.Instance.Layout;
        var tasks = mock.World.Nodes.Where(n => n.Kind == NodeKind.Task && layout.Find(n.Id) is not null).Select(n => n.Id);

        Assert.Equal(["desk", "task"], Kinds(cut).Order());
        Assert.Equal(tasks.Order(StringComparer.Ordinal), Marks(cut).Where(m => Kind(m.Value) == "task").Select(m => m.Key).Order(StringComparer.Ordinal));
        Assert.Equal(3, cut.FindAll(".mark.desk").Count);
        Assert.Empty(cut.FindAll("path.link"));
    }

    [Fact]
    public async Task The_middle_band_draws_the_finished_band_and_a_mark_for_those_that_come_earlier()
    {
        var mock = Open("sixty-finished");
        var cut = RenderPlane();
        await Settle(cut, 0.4, "demo");

        var region = cut.Instance.Layout.Regions.Single();
        var earlier = cut.Find(".rest.earlier");

        Assert.True(region.EarlierCount > 0);
        Assert.Equal($"+{region.EarlierCount}", earlier.QuerySelector("text")!.TextContent);
        Assert.Contains(At(region.Earlier), earlier.GetAttribute("style"));
        Assert.Equal(PlaneLayout.BandPlaces, cut.FindAll(".mark.task").Count(t => !mock.World.Find(NodeId(t))!.Live));
        Assert.Empty(cut.FindAll(".rest.more"));
    }

    [Fact]
    public async Task The_middle_band_draws_a_mark_for_the_live_tasks_that_do_not_fit()
    {
        var mock = Open("thirty-live");
        for (var n = 0; n < 20; n++)
        {
            await mock.StartAsync("demo", $"Extra {n}", "direct", null);
        }

        Session.Show(mock.World);
        var cut = RenderPlane();
        await Settle(cut, 0.4, "demo");

        var region = cut.Instance.Layout.Regions.Single();

        Assert.Equal(2, region.MoreCount);
        var more = cut.Find(".rest.more");
        Assert.Equal("+2", more.QuerySelector("text")!.TextContent);
        Assert.Contains(At(region.More), more.GetAttribute("style"));
        Assert.Equal(PlaneLayout.Slots, cut.FindAll(".mark.task").Count(t => mock.World.Find(NodeId(t))!.Live));
        Assert.Empty(cut.FindAll(".mark.agent"));
    }

    [Theory]
    [InlineData(0.05)]
    [InlineData(0.4)]
    [InlineData(1)]
    public async Task A_repository_without_a_desk_has_its_own_mark_in_every_band(double zoom)
    {
        Open("quiet-task");
        var cut = RenderPlane();
        await Settle(cut, zoom, "demo");

        Assert.Single(cut.FindAll(".mark.repository"));
        Assert.Empty(cut.FindAll(".mark.desk"));
    }

    [Theory]
    [InlineData(0.4)]
    [InlineData(1)]
    public async Task A_repository_with_a_desk_has_no_mark_of_its_own_beyond_the_far_band(double zoom)
    {
        Open("swarm");
        var cut = RenderPlane();
        await Settle(cut, zoom, "demo");

        Assert.Empty(cut.FindAll(".mark.repository"));
        Assert.Single(cut.FindAll(".mark.desk"));
    }

    [Fact]
    public async Task The_near_band_adds_agents_checks_gates_boards_and_links_with_labels()
    {
        var mock = Open("swarm");
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");

        var kinds = Kinds(cut);

        Assert.Subset(new HashSet<string> { "desk", "task", "agent", "check", "gate", "board" }, kinds);
        Assert.Superset(new HashSet<string> { "desk", "task", "agent", "check", "gate", "board" }, kinds);
        Assert.NotEmpty(cut.FindAll("path.link"));
        var agents = Marks(cut).Where(m => Kind(m.Value) == "agent").ToList();
        Assert.All(agents, a => Assert.Equal(Format.Cut(mock.World.Find(a.Key)!.Label, 14), a.Value.Children.Single(c => c.ClassList.Contains("label")).TextContent));
        Assert.All(cut.FindAll(".mark.desk, .mark.repository"), m => Assert.DoesNotContain(m.Children, c => c.ClassList.Contains("label")));
    }

    [Fact]
    public async Task The_middle_band_draws_nothing_inside_a_task()
    {
        Open("swarm");
        var cut = RenderPlane();
        await Settle(cut, 0.4, "demo");

        Assert.Empty(cut.FindAll(".mark.agent"));
        Assert.Empty(cut.FindAll(".mark.board"));
        Assert.Empty(cut.FindAll(".mark.check"));
        Assert.Empty(cut.FindAll(".mark.gate"));
        Assert.Empty(cut.FindAll(".mark.attempt"));
    }

    [Theory]
    [InlineData(0.05, ZoomBand.Far)]
    [InlineData(0.149, ZoomBand.Far)]
    [InlineData(0.15, ZoomBand.Middle)]
    [InlineData(0.699, ZoomBand.Middle)]
    [InlineData(0.7, ZoomBand.Near)]
    [InlineData(2, ZoomBand.Near)]
    public async Task The_band_follows_the_zoom_the_module_reports(double zoom, ZoomBand band)
    {
        Open("three-repositories");
        var cut = RenderPlane();

        await Settle(cut, zoom, "demo");

        Assert.Equal(band, cut.Instance.Band);
        Assert.Equal(band == ZoomBand.Far, cut.FindAll(".mark.repository").Count > 0);
        Assert.Equal(band == ZoomBand.Near, cut.FindAll(".mark.agent").Count > 0);
    }

    [Fact]
    public async Task The_current_repository_is_the_one_whose_region_is_under_the_middle_of_the_reported_view()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        Assert.Equal("demo", Session.Repository);

        await Settle(cut, 0.4, "atlas");
        Assert.Equal("atlas", Session.Repository);

        await Settle(cut, 0.4, "garden");
        Assert.Equal("garden", Session.Repository);

        var first = cut.Instance.Layout.RegionOf("demo")!.Box;
        await Settle(cut, 0.4, first.X + first.Width + (PlaneLayout.RegionGap * 0.25), first.CentreY);
        Assert.Equal("demo", Session.Repository);
    }

    [Fact]
    public async Task A_report_that_changes_nothing_draws_nothing_again()
    {
        Open("three-repositories");
        var drawn = new List<string>();
        var cut = RenderPlane(drawn.Add);
        await Settle(cut, 0.4, "demo");
        drawn.Clear();

        await Settle(cut, 0.4, "demo");
        await Settle(cut, 0.5, "demo");

        Assert.Empty(drawn);
    }
}
