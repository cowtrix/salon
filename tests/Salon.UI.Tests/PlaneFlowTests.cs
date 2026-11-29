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

    private IRenderedComponent<SkinPlane> Draw(WorldView world, params string[] opened)
    {
        Open("quiet-task", show: false);
        Session.Show(world);
        foreach (var id in opened)
        {
            Session.Open(id);
        }

        return Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
    }

    private static List<string> Of(IRenderedComponent<SkinPlane> cut, string selector) =>
        [.. cut.FindAll(selector).Select(s => s.GetAttribute("data-of") ?? "")];

    [Fact]
    public void An_opened_task_of_five_steps_has_one_arrow_out_to_the_first_step_and_one_back_from_the_merge()
    {
        var cut = Draw(Build(5), Task);

        var steps = Enumerable.Range(0, 5).Select(Step).Append(MergeId).ToList();
        var flow = cut.FindAll("path.spoke").Where(s => steps.Contains(s.GetAttribute("data-of") ?? "")).ToList();

        Assert.Equal(2, flow.Count);
        var (way, back) = (Assert.Single(cut.FindAll("path.spoke.out")), Assert.Single(cut.FindAll("path.spoke.back")));
        Assert.Equal(Step(0), way.GetAttribute("data-of"));
        Assert.Equal(MergeId, back.GetAttribute("data-of"));
        Assert.Equal("url(#plane-arrow)", way.GetAttribute("marker-start"));
        Assert.Equal("url(#plane-arrow)", back.GetAttribute("marker-start"));
        Assert.NotNull(cut.Find("marker#plane-arrow"));
        Assert.Equal("true", way.GetAttribute("aria-hidden"));
        Assert.Equal("true", back.GetAttribute("aria-hidden"));
        Assert.DoesNotContain(Of(cut, "path.spoke"), id => id is "" || Enumerable.Range(1, 4).Select(Step).Contains(id));
    }

    [Fact]
    public void An_arrow_starts_and_ends_at_the_edges_of_the_marks_it_joins()
    {
        var cut = Draw(Build(5), Task);
        var layout = cut.Instance.Layout;
        var way = Assert.Single(cut.FindAll("path.spoke.out")).GetAttribute("d")!;
        var back = Assert.Single(cut.FindAll("path.spoke.back")).GetAttribute("d")!;

        // The out arrow is drawn from the step to the task; the back arrow from the task to the merge.
        Assert.Equal(layout.Find(Step(0))!.R, DistanceAt(way, first: true, layout.Find(Step(0))!), 0.1);
        Assert.Equal(layout.Find(Task)!.R, DistanceAt(back, first: true, layout.Find(Task)!), 0.1);
        Assert.Contains(" Q", way);
        Assert.Contains(" Q", back);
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

        Assert.Equal(Step(0), way.GetAttribute("data-of"));
        Assert.Equal(Step(0), back.GetAttribute("data-of"));
        Assert.NotEqual(way.GetAttribute("d"), back.GetAttribute("d"));
    }

    [Fact]
    public void A_board_of_a_task_keeps_its_straight_line()
    {
        var cut = Draw(Build(3, board: true), Task);
        var board = $"{Task}/@board/b";

        var line = Assert.Single(cut.FindAll("path.spoke"), s => s.GetAttribute("data-of") == board);

        Assert.DoesNotContain("out", line.ClassList);
        Assert.DoesNotContain("back", line.ClassList);
        Assert.Matches(@"^M-?[\d.]+ -?[\d.]+ L-?[\d.]+ -?[\d.]+$", line.GetAttribute("d")!);
    }

    [Fact]
    public void A_task_that_is_not_opened_has_no_flow_lines()
    {
        var cut = Draw(Build(5));

        Assert.Empty(cut.FindAll("path.spoke.out"));
        Assert.Empty(cut.FindAll("path.spoke.back"));
        Assert.DoesNotContain(cut.FindAll("path.spoke"), s => (s.GetAttribute("data-of") ?? "").StartsWith(Task + "/", StringComparison.Ordinal));
    }

    [Fact]
    public void The_attempts_of_an_opened_agent_keep_their_straight_lines()
    {
        var cut = Draw(Build(3, attempts: true), Task, Step(0));
        var layout = cut.Instance.Layout;

        foreach (var attempt in new[] { $"{Step(0)}/a0", $"{Step(0)}/a1" })
        {
            var line = Assert.Single(cut.FindAll("path.spoke"), s => s.GetAttribute("data-of") == attempt);
            Assert.Matches(@"^M-?[\d.]+ -?[\d.]+ L-?[\d.]+ -?[\d.]+$", line.GetAttribute("d")!);
            Assert.DoesNotContain("out", line.ClassList);
            Assert.Equal(layout.Find(Step(0))!.R, DistanceAt(line.GetAttribute("d")!, first: true, layout.Find(Step(0))!), 0.1);
        }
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
