using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class PlaneDoughnutTests : PlaneContext
{
    [Theory]
    [InlineData("three-repositories")]
    [InlineData("specialists")]
    [InlineData("concept")]
    [InlineData("crowded-repository")]
    public async Task Words_on_the_doughnut_read_left_to_right_clear_of_its_outline_at_any_zoom(string scene)
    {
        // salon.css draws the outline of a selected or focused segment 16 wide, half of it outside the edge. A tail
        // hangs a quarter of the letter size below the line of the letters, and their tops stand three quarters above it.
        const double outline = 8, tail = 0.25, top = 0.75;
        Open(scene);
        var cut = RenderPlane();
        var layout = cut.Instance.Layout;
        var region = layout.Regions[0];

        foreach (var zoom in new[] { 0.08, 0.2, 0.6 })
        {
            var box = region.Box;
            await cut.InvokeAsync(() => cut.Instance.ViewSettled(box.X, box.Y, box.Width, box.Height, zoom));

            var segments = World.World.Nodes.Select(n => (Segment: layout.SegmentOf(n.Id), Element: PlaneMark.ElementId(n.Id)))
                .Append((Segment: layout.SegmentOf(region.Archive.Id), Element: Salon.UI.Plane.Plane.ArchiveId(region.Repository)))
                .Where(one => one.Segment is not null).ToList();
            foreach (var (segment, element) in segments)
            {
                if (cut.FindAll($"[id='{element}'] > path.name-arc").SingleOrDefault() is not { } arc)
                {
                    continue;
                }

                // The path is a start, two radii, three flags and an end.
                var n = arc.GetAttribute("d")!.Split([' ', 'M', 'A'], StringSplitOptions.RemoveEmptyEntries)
                    .Select(part => double.Parse(part, CultureInfo.InvariantCulture)).ToArray();
                Assert.True(n[0] < n[7], $"{scene} at {zoom}: the words of {segment!.Id} read from right to left");
                if (cut.FindAll($"[id='{element}'] .label").SingleOrDefault() is { } words)
                {
                    var size = double.Parse(words.GetAttribute("style")!.Split(':', 'p')[1], CultureInfo.InvariantCulture);
                    // Below the Desk the letters hang inwards, so it is their tops that face the outline, and above it their tails.
                    var nearest = n[2] - ((Math.Sin(segment.Middle) > 0.01 ? top : tail) * size);
                    Assert.True(nearest > segment.Outer + outline, $"{scene} at {zoom}: the words of {segment.Id} meet its outline");
                }

                // Below the Desk the path turns the other way round, whatever the zoom.
                Assert.Equal(Math.Sin(segment.Middle) > 0.01 ? 0 : 1, n[6]);
            }
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Math.PI)]
    [InlineData(-Math.PI)]
    public void A_segment_whose_middle_is_exactly_left_or_right_reads_as_the_upper_half(double middle) =>
        Assert.False(new Segment("s", 0, 0, middle - 0.3, middle + 0.3, 100, 100, 200).Under);

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 1)]
    [InlineData(10, 1)]
    [InlineData(10, 0)]
    [InlineData(0, 1)]
    public void No_link_runs_through_the_doughnut_or_the_words_along_it(int specialists, int boards)
    {
        var world = Made.World(new Shape("r", 9, 0, Boards: boards, Specialists: specialists));
        var layout = PlaneLayout.Of(world);
        var segments = world.Nodes.Select(n => layout.SegmentOf(n.Id)).Append(layout.SegmentOf(layout.Regions[0].Archive.Id)).OfType<Segment>().ToList();
        var outside = Enumerable.Range(0, 9).Select(i => layout.Find(Made.TaskId("r", $"L{i:00}"))!).ToList();
        var agents = segments.Where(s => !s.Fixture).Select(s => layout.Find(s.Id)!).ToList();
        var centre = layout.Find("r")!;
        double Out((double X, double Y) p) => Math.Sqrt(Math.Pow(p.X - centre.X, 2) + Math.Pow(p.Y - centre.Y, 2));
        // The most the words take, as large as they are in the region fitted to the plane of a 1280 x 720 window.
        var box = layout.Regions[0].Box;
        var size = Math.Max(Salon.UI.Plane.Plane.SegmentText, Math.Ceiling(PlaneLabels.Legible / Math.Min(1280 / box.Width, 606 / box.Height)));
        var words = segments.SelectMany(s => s.LabelRoom(new string('m', s.Letters(size)), size)).ToList();

        // Every pair, both ways: the tasks stand all round, so many of these have the doughnut between their ends.
        foreach (var a in outside.Concat(agents))
        {
            foreach (var b in outside.Concat(agents).Where(m => m.Id != a.Id))
            {
                var points = PlaneChevrons.Flatten(layout.Around(a, b, b.R + 3, []).Path);

                Assert.True(points.All(p => Out(p) > segments[0].Outer + 2), $"{a.Id} to {b.Id} runs into the doughnut");
                Assert.True(points.All(p => !words.Any(word => word.Holds(p.X, p.Y))), $"{a.Id} to {b.Id} runs through the words");
            }
        }

        var desk = layout.Find(WorldView.DeskNodeId("r"))!;
        foreach (var one in agents)
        {
            var points = PlaneChevrons.Flatten(layout.Around(desk, one, one.R + 3, []).Path);

            // From the Desk a link stays inside the doughnut and ends at the segment's edge.
            Assert.All(points, p => Assert.True(Out(p) <= layout.SegmentOf(one.Id)!.Edge));
        }
    }

    [Fact]
    public void A_link_from_an_outer_circle_goes_round_the_doughnut_under_no_mark_of_the_first()
    {
        // Tasks enough to start a fourth circle, so that no wide bend outside the first three is clear either.
        const int count = 60;
        var world = Made.World(new Shape("r", count, 0, Boards: 1, Specialists: 3));
        var layout = PlaneLayout.Of(world);
        var outer = layout.SegmentOf(layout.Regions[0].Archive.Id)!.Outer;
        var tasks = Enumerable.Range(0, count).Select(i => layout.Find(Made.TaskId("r", $"L{i:00}"))!).ToList();
        var centre = layout.Find("r")!;
        double Apart(double x, double y, Mark from) => Math.Sqrt(Math.Pow(x - from.X, 2) + Math.Pow(y - from.Y, 2));
        var first = tasks.Min(t => Apart(t.X, t.Y, centre));
        var inner = tasks.Where(t => Apart(t.X, t.Y, centre) < first + 100).ToList();
        var second = tasks.Except(inner).Where(t => Apart(t.X, t.Y, centre) < first + 500).ToList();
        var third = tasks.Except(inner).Except(second).Where(t => Apart(t.X, t.Y, centre) < first + 900).ToList();
        Assert.NotEmpty(third);

        // Not to a task further out than the third circle: from there may be no straight way in that is clear.
        foreach (var (a, b) in second.SelectMany(a => third.Select(b => (a, b))))
        {
            // Only the links that have the doughnut between their ends.
            if (!Enumerable.Range(0, 101).Any(i => Apart(a.X + ((b.X - a.X) * i / 100d), a.Y + ((b.Y - a.Y) * i / 100d), centre) < outer))
            {
                continue;
            }

            var points = PlaneChevrons.Flatten(layout.Around(a, b, b.R + 3, []).Path);

            Assert.True(points.All(p => Apart(p.X, p.Y, centre) > outer + 2), $"{a.Id} to {b.Id} runs into the doughnut");
            foreach (var mark in inner)
            {
                Assert.True(points.All(p => Apart(p.X, p.Y, mark) > mark.R), $"{a.Id} to {b.Id} runs under {mark.Id}");
            }
        }
    }

    [Fact]
    public async Task The_arrows_reach_every_segment_and_Enter_on_the_Archive_control_opens_it()
    {
        Open("specialists");
        var cut = RenderPlane();
        var plane = cut.Find(".plane");
        var region = cut.Instance.Layout.Regions[0];
        var desk = WorldView.DeskNodeId(region.Repository);
        var things = World.World.Nodes.Where(n => n.Repository == region.Repository).ToList();
        string Standing() => cut.Find(".plane").GetAttribute("aria-activedescendant")!;
        Task Press(string key) => cut.InvokeAsync(() => cut.Find(".plane").KeyDown(new KeyboardEventArgs { Key = key }));

        var board = things.Single(n => n.Kind == NodeKind.Board);
        var control = Salon.UI.Plane.Plane.ArchiveId(region.Repository);

        await cut.InvokeAsync(() => Session.FocusOn(desk));
        await Press("ArrowRight");
        Assert.Equal(PlaneMark.ElementId(board.Id), Standing());
        await Press("ArrowRight");
        Assert.Equal(control, Standing());
        await Press("ArrowLeft");
        Assert.Equal(PlaneMark.ElementId(board.Id), Standing());
        await Press("ArrowRight");
        await Press("Enter");
        Assert.NotEmpty(cut.FindAll(".archive-modal"));

        var specialists = things.Where(n => n.Kind == NodeKind.Specialist).Select(n => PlaneMark.ElementId(n.Id)).ToList();
        await cut.InvokeAsync(() => Session.FocusOn(desk));
        await Press("Enter");
        var stood = new HashSet<string> { Standing() };
        for (var i = 0; i < things.Count; i++)
        {
            await Press("ArrowRight");
            stood.Add(Standing());
        }

        Assert.Subset(stood, specialists.ToHashSet());
    }
}