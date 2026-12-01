using System.Text.RegularExpressions;
using Bunit;
using Salon.Core;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneFlowTests : PlaneContext
{
    private const string Repo = "r";
    private static readonly string Task = WorldView.TaskNodeId(Repo, "t");

    private static string Step(int i) => $"{Task}/s{i}";

    private static string MergeId => $"{Task}/@merge";

    /// <summary>One repository with one live task of <paramref name="steps"/> agents, a merge after them, and boards if asked.</summary>
    private static WorldView Build(int steps, bool merge = true, bool board = false, bool attempts = false)
    {
        var nodes = new List<WorldNode>
        {
            new() { Id = Repo, Kind = NodeKind.Repository, Label = Repo, Repository = Repo },
            new() { Id = Task, Kind = NodeKind.Task, Label = "Task t", Parent = Repo, Repository = Repo, TaskId = "t", Live = true, State = NodeState.Running },
        };
        for (var i = 0; i < steps; i++)
        {
            nodes.Add(new WorldNode { Id = Step(i), Kind = NodeKind.Agent, Label = $"s{i}", Parent = Task, Repository = Repo, TaskId = "t", State = NodeState.Running });
            if (attempts && i == 0)
            {
                nodes.Add(new WorldNode { Id = $"{Step(0)}/a0", Kind = NodeKind.Attempt, Label = "a0", Parent = Step(0), Repository = Repo, TaskId = "t", Attempt = 1 });
                nodes.Add(new WorldNode { Id = $"{Step(0)}/a1", Kind = NodeKind.Attempt, Label = "a1", Parent = Step(0), Repository = Repo, TaskId = "t", Attempt = 2 });
            }
        }

        if (merge)
        {
            nodes.Add(new WorldNode { Id = MergeId, Kind = NodeKind.Merge, Label = "merge", Parent = Task, Repository = Repo, TaskId = "t", State = NodeState.Waiting });
        }

        if (board)
        {
            nodes.Add(new WorldNode { Id = $"{Task}/@board/b", Kind = NodeKind.Board, Label = "b", Parent = Task, Repository = Repo, State = NodeState.Running });
        }

        return new WorldView(nodes, []);
    }

    private IRenderedComponent<SkinPlane> Draw(WorldView world, string? selected = null)
    {
        Open("quiet-task", show: false);
        Session.Show(world);
        Session.Select(selected);
        return Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
    }

    private static List<string> Of(IRenderedComponent<SkinPlane> cut, string selector) =>
        [.. cut.FindAll(selector).Select(s => s.GetAttribute("data-of") ?? "")];

    [Fact]
    public void A_tasks_scene_of_five_steps_has_one_arrow_in_to_the_first_step_and_one_out_from_the_merge()
    {
        var cut = Draw(Build(5), Task);

        var steps = Enumerable.Range(0, 5).Select(Step).Append(MergeId).ToList();
        var flow = cut.FindAll("path.spoke").Where(s => steps.Contains(s.GetAttribute("data-of") ?? "")).ToList();

        Assert.Equal(steps.Order(), Marks(cut).Keys.Order());
        Assert.Equal([Repo], Proxies(cut).Keys);
        Assert.Equal(2, flow.Count);
        Assert.Equal(2, cut.FindAll("path.spoke").Count);
        var (way, back) = (Assert.Single(cut.FindAll("path.spoke.out")), Assert.Single(cut.FindAll("path.spoke.back")));
        Assert.Equal(Step(0), way.GetAttribute("data-of"));
        Assert.Equal(MergeId, back.GetAttribute("data-of"));
        Assert.Equal("url(#plane-arrow)", way.GetAttribute("marker-end"));
        Assert.Equal("url(#plane-arrow)", back.GetAttribute("marker-end"));
        Assert.NotNull(cut.Find("marker#plane-arrow"));
        Assert.Equal("true", way.GetAttribute("aria-hidden"));
        Assert.Equal("true", back.GetAttribute("aria-hidden"));
        Assert.DoesNotContain(Of(cut, "path.spoke"), id => id is "" || Enumerable.Range(1, 4).Select(Step).Contains(id));
    }

    [Fact]
    public void The_arrow_in_runs_from_the_proxy_of_what_holds_the_task_to_the_edge_of_the_first_step_and_the_arrow_back_from_the_last_to_the_proxy()
    {
        var cut = Draw(Build(5), Task);
        var layout = cut.Instance.Layout;
        var bound = layout.Bound!;
        var centre = new Mark("", bound.Box.CentreX, bound.Box.CentreY, 0);
        var holder = layout.FlowIn!.Mark;
        var way = Assert.Single(cut.FindAll("path.spoke.out")).GetAttribute("d")!;
        var back = Assert.Single(cut.FindAll("path.spoke.back")).GetAttribute("d")!;

        Assert.False(bound.Square);
        Assert.Equal(Repo, layout.FlowIn.Of);
        Assert.True(Made.Apart(holder, centre) - holder.R > bound.Box.Width / 2, "the proxy is not outside the bound");
        Assert.Equal(holder.R, DistanceAt(way, first: true, holder), 0.1);
        Assert.Equal(Into(cut, layout.Find(Step(0))!), DistanceAt(way, first: false, layout.Find(Step(0))!), 0.1);
        Assert.Equal(layout.Find(MergeId)!.R, DistanceAt(back, first: true, layout.Find(MergeId)!), 0.1);
        Assert.Equal(Into(cut, holder), DistanceAt(back, first: false, holder), 0.1);
        Assert.Matches(@"^M-?[\d.]+ -?[\d.]+ L-?[\d.]+ -?[\d.]+$", way);
        Assert.Matches(@"^M-?[\d.]+ -?[\d.]+ L-?[\d.]+ -?[\d.]+$", back);

        // The first step stands over the gap at the left and the last under it: the flow goes round clockwise.
        Assert.True(layout.Find(Step(0))!.Y < 0 && layout.Find(MergeId)!.Y > 0);
        Assert.True(holder.X < layout.Find(Step(0))!.X && holder.X < layout.Find(MergeId)!.X);
    }

    private static double DistanceAt(string d, bool first, Mark mark)
    {
        var numbers = Regex.Matches(d, @"-?\d+(\.\d+)?").Select(m => double.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture)).ToList();
        var (x, y) = first ? (numbers[0], numbers[1]) : (numbers[^2], numbers[^1]);
        return Math.Sqrt(Math.Pow(x - mark.X, 2) + Math.Pow(y - mark.Y, 2));
    }

    [Fact]
    public void A_task_of_one_part_has_two_different_lines_to_it()
    {
        var cut = Draw(Build(1, merge: false), Task);

        var way = Assert.Single(cut.FindAll("path.spoke.out"));
        var back = Assert.Single(cut.FindAll("path.spoke.back"));
        var (holder, part) = (cut.Instance.Layout.FlowIn!.Mark, cut.Instance.Layout.Find(Step(0))!);
        Assert.Equal(holder.R, DistanceAt(way.GetAttribute("d")!, first: true, holder), 0.1);
        Assert.Equal(Into(cut, part), DistanceAt(way.GetAttribute("d")!, first: false, part), 0.1);
        Assert.Equal(part.R, DistanceAt(back.GetAttribute("d")!, first: true, part), 0.1);
        Assert.Equal(Into(cut, holder), DistanceAt(back.GetAttribute("d")!, first: false, holder), 0.1);

        Assert.Equal(Step(0), way.GetAttribute("data-of"));
        Assert.Equal(Step(0), back.GetAttribute("data-of"));
        Assert.NotEqual(way.GetAttribute("d"), back.GetAttribute("d"));
    }

    [Fact]
    public void A_board_of_a_task_stands_in_the_tasks_scene_and_has_no_line()
    {
        var cut = Draw(Build(3, board: true), Task);
        var board = $"{Task}/@board/b";

        Assert.Contains(board, Marks(cut).Keys);
        Assert.DoesNotContain(cut.FindAll("path.spoke"), s => s.GetAttribute("data-of") == board);
        Assert.Equal([Step(0)], Of(cut, "path.spoke.out"));
        Assert.Equal([MergeId], Of(cut, "path.spoke.back"));
    }

    [Fact]
    public void The_top_has_no_flow_lines()
    {
        var cut = Draw(Build(5));

        Assert.NotEmpty(Marks(cut));
        Assert.Empty(Proxies(cut));
        Assert.Empty(cut.FindAll("path.spoke.out"));
        Assert.Empty(cut.FindAll("path.spoke.back"));
        Assert.DoesNotContain(cut.FindAll("path.spoke"), s => (s.GetAttribute("data-of") ?? "").StartsWith(Task + "/", StringComparison.Ordinal));
    }

    [Fact]
    public void The_attempts_of_a_selected_agent_have_neither_marks_nor_lines_and_the_agent_has_a_piece_of_its_ring_for_each()
    {
        var cut = Draw(Build(3, attempts: true), Step(0));

        Assert.Equal(Task, cut.Instance.Layout.Scope);
        foreach (var attempt in new[] { $"{Step(0)}/a0", $"{Step(0)}/a1" })
        {
            Assert.DoesNotContain(attempt, Marks(cut).Keys);
            Assert.DoesNotContain(cut.FindAll("path.spoke"), s => s.GetAttribute("data-of") == attempt);
        }

        Assert.Equal(2, Marks(cut)[Step(0)].QuerySelectorAll("circle.held").Length);
        Assert.Empty(Marks(cut)[Step(1)].QuerySelectorAll("circle.held"));
        Assert.Contains("selected", Marks(cut)[Step(0)].ClassList);
    }

    [Fact]
    public void Each_repository_name_is_set_along_its_own_arc_in_a_smaller_size()
    {
        var world = Made.World(new Shape("one", 1, 0), new Shape("a repo:odd chars", 1, 0), new Shape("a-repo_with_odd-chars", 1, 0));
        var cut = Draw(world);

        var arcs = cut.FindAll("path.region-arc").Select(a => a.GetAttribute("id")!).ToList();

        Assert.Equal(3, arcs.Count);
        Assert.Equal(3, arcs.Distinct().Count());
        Assert.All(arcs, id => Assert.Matches(@"^[A-Za-z][A-Za-z0-9_-]*$", id));
        foreach (var region in cut.Instance.Layout.Regions)
        {
            var group = cut.Find($"g.region[data-repository='{region.Repository}']");
            var path = group.QuerySelector("textPath")!;
            var arc = group.QuerySelector("path.region-arc")!;
            Assert.Equal("#" + arc.GetAttribute("id"), path.GetAttribute("href"));
            Assert.Equal("50%", path.GetAttribute("startoffset") ?? path.GetAttribute("startOffset"));
            Assert.Equal("middle", path.GetAttribute("text-anchor"));
            Assert.Equal("true", group.QuerySelector("text.region-name")!.GetAttribute("aria-hidden"));
            Assert.Equal(Format.Cut(region.Repository, 16), path.TextContent);

            // A half circle from the left to the right, over the circle and a little larger than it.
            var radius = region.Box.Width / 2;
            Assert.Matches($@"^M{Regex.Escape(PlaneIcons.N(region.Box.CentreX - radius - SkinPlane.NameGap))} {Regex.Escape(PlaneIcons.N(region.Box.CentreY))} A", arc.GetAttribute("d")!);
            Assert.Contains($"A{PlaneIcons.N(radius + SkinPlane.NameGap)} {PlaneIcons.N(radius + SkinPlane.NameGap)} 0 0 1 {PlaneIcons.N(region.Box.CentreX + radius + SkinPlane.NameGap)}", arc.GetAttribute("d")!);
        }

        var size = Regex.Match(Sources.Wwwroot("salon.css"), @"\.region-name\s*\{[^}]*font-size:\s*(\d+)px");
        Assert.True(size.Success);
        Assert.InRange(int.Parse(size.Groups[1].Value), 1, 63);
    }

    [Fact]
    public void The_bounds_hold_the_names_above_the_top_row_and_no_mark_has_moved()
    {
        var world = Made.World(new Shape("r", 1, 0), new Shape("s", 3, 2));
        var layout = PlaneLayout.Of(world);
        var bounds = layout.Bounds;

        Assert.All(layout.Regions, region =>
        {
            var top = region.Box.Y - SkinPlane.NameGap - 40;
            Assert.True(bounds.Y <= top, $"{region.Repository}: the name starts at {top}, above the bounds at {bounds.Y}");
        });
        Assert.Equal(PlaneLayout.NameHeader, -bounds.Y);
        Assert.Equal(layout.Regions.Max(r => r.Box.Y + r.Box.Height), bounds.Y + bounds.Height);
        Assert.Equal(layout.Regions.Max(r => r.Box.X + r.Box.Width), bounds.X + bounds.Width);

        // Regions and marks stand where the layout has always put them.
        var (first, second) = (layout.Regions[0], layout.Regions[1]);
        Assert.Equal((0d, 0d), (first.Box.X, first.Box.Y));
        Assert.Equal(first.Box.Width + PlaneLayout.RegionGap, second.Box.X);
        Assert.Equal(0, second.Box.Y);
        Assert.Equal((first.Box.CentreX, first.Box.CentreY), (layout.Find("r")!.X, layout.Find("r")!.Y));
        Assert.Equal(PlaneLayout.FirstRing, Made.Apart(layout.Find("r")!, layout.Find(Made.TaskId("r", "L00"))!), 0.1);
    }

    [Fact]
    public void The_first_view_and_moves_still_frame_the_region_itself()
    {
        var world = Build(2);
        var cut = Draw(world);

        var region = cut.Instance.Layout.RegionOf(Repo)!;

        Assert.True(cut.Instance.Layout.Bounds.Holds(region.Box.X, region.Box.Y));
        Assert.True(cut.Instance.Layout.Bounds.Holds(region.Box.CentreX, region.Box.Y - SkinPlane.NameGap - 40));
    }
}
