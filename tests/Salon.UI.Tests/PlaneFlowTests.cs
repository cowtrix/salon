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
    private static WorldView Build(int steps, bool merge = true, bool board = false)
    {
        var nodes = new List<WorldNode>
        {
            new() { Id = Repo, Kind = NodeKind.Repository, Label = Repo, Repository = Repo },
            new() { Id = Task, Kind = NodeKind.Task, Label = "Task t", Parent = Repo, Repository = Repo, TaskId = "t", Live = true, State = NodeState.Running },
        };
        for (var i = 0; i < steps; i++)
        {
            nodes.Add(new WorldNode { Id = Step(i), Kind = NodeKind.Agent, Label = $"s{i}", Parent = Task, Repository = Repo, TaskId = "t", State = NodeState.Running });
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
        Assert.Equal(2, cut.FindAll("path.spoke-head").Count);
        Assert.Equal("true", way.GetAttribute("aria-hidden"));
        Assert.Equal("true", back.GetAttribute("aria-hidden"));
        Assert.DoesNotContain(Of(cut, "path.spoke"), id => id is "" || Enumerable.Range(1, 4).Select(Step).Contains(id));

        // The arrow in runs from the proxy of what holds the task to the first step, and the one out from the last back to it.
        var layout = cut.Instance.Layout;
        var bound = layout.Bound!;
        var centre = new Mark("", bound.Box.CentreX, bound.Box.CentreY, 0);
        var holder = layout.FlowIn!.Mark;
        var (into, outOf) = (way.GetAttribute("d")!, back.GetAttribute("d")!);

        Assert.False(bound.Square);
        Assert.Equal(Repo, layout.FlowIn.Of);
        Assert.True(Made.Apart(holder, centre) - holder.R > bound.Box.Width / 2, "the proxy is not outside the bound");
        Assert.Equal(holder.R, DistanceAt(into, first: true, holder), 0.1);
        Assert.Equal(Into(cut, layout.Find(Step(0))!), DistanceAt(into, first: false, layout.Find(Step(0))!), 0.1);
        Assert.Equal(layout.Find(MergeId)!.R, DistanceAt(outOf, first: true, layout.Find(MergeId)!), 0.1);
        Assert.Equal(Into(cut, holder), DistanceAt(outOf, first: false, holder), 0.1);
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
    }

    [Fact]
    public void Each_repository_name_is_set_along_an_arc_of_its_own_outside_its_region()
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
            Assert.Equal("true", group.QuerySelector("text.region-name")!.GetAttribute("aria-hidden"));
            Assert.Equal(Format.Cut(region.Repository, 16), path.TextContent);

            // The arc starts left of the region's circle, so the name does not lie over what is in it.
            var start = double.Parse(Regex.Match(arc.GetAttribute("d")!, @"-?\d+(\.\d+)?").Value, System.Globalization.CultureInfo.InvariantCulture);
            Assert.True(start < region.Box.CentreX - (region.Box.Width / 2), $"{region.Repository}: the arc starts at {start}");
        }
    }

    [Fact]
    public void The_bounds_hold_the_names_above_the_top_row()
    {
        var world = Made.World(new Shape("r", 1, 0), new Shape("s", 3, 2));
        var layout = PlaneLayout.Of(world);
        var bounds = layout.Bounds;

        // Every repository in view on a phone, where their names are largest.
        var size = SkinPlane.NameSize(Math.Min(390 / bounds.Width, 647 / bounds.Height));
        Assert.All(layout.Regions, region =>
        {
            var top = SkinPlane.NameRoom(region.Box, "repository", size).Min(letter => letter.Y);
            Assert.True(bounds.Y <= top, $"{region.Repository}: the name starts at {top}, above the bounds at {bounds.Y}");
        });
        Assert.True(-bounds.Y >= PlaneLayout.NameHeader);
        Assert.Equal(layout.Regions.Max(r => r.Box.Y + r.Box.Height), bounds.Y + bounds.Height);
        Assert.Equal(layout.Regions.Max(r => r.Box.X + r.Box.Width), bounds.X + bounds.Width);
    }

    [Theory]
    [InlineData(390, 647)]
    [InlineData(678, 606)]
    public void The_names_over_a_lower_row_wider_than_the_one_above_reach_into_no_circle_above(double wide, double high)
    {
        // Four repositories of the smallest size, and under them three with three rows of tasks each.
        var world = Made.World([.. Enumerable.Range(0, 4).Select(i => new Shape($"small{i}", 0, 0)), .. Enumerable.Range(0, 3).Select(i => new Shape($"large{i}", 13, 0))]);
        var layout = PlaneLayout.Of(world);
        var (above, below) = (layout.Regions.Take(4).ToList(), layout.Regions.Skip(4).ToList());
        var size = SkinPlane.NameSize(Math.Min(wide / layout.Bounds.Width, high / layout.Bounds.Height));

        Assert.All(below, region => Assert.All(SkinPlane.NameRoom(region.Box, "a-sixteen-letter", size), letter => Assert.All(above, over =>
        {
            var (dx, dy) = (Math.Clamp(over.Box.CentreX, letter.X, letter.X + letter.Width) - over.Box.CentreX,
                Math.Clamp(over.Box.CentreY, letter.Y, letter.Y + letter.Height) - over.Box.CentreY);
            Assert.True(Math.Sqrt((dx * dx) + (dy * dy)) >= over.Box.Width / 2, $"the name of {region.Repository} reaches into the circle of {over.Repository}");
        })));
    }
}
