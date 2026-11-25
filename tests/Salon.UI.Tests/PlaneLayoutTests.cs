using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class PlaneLayoutTests
{
    private static readonly DateTimeOffset Clock = new(2031, 3, 4, 5, 6, 7, TimeSpan.Zero);

    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    private static MockWorld Load(string name) => Scenes.Load(name)!;

    private static double Apart(Mark a, Mark b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    private static Dictionary<string, Mark> Places(PlaneLayout layout, IEnumerable<WorldNode> nodes) =>
        nodes.Where(n => layout.Find(n.Id) is not null).ToDictionary(n => n.Id, n => layout.Find(n.Id)!);

    private static IEnumerable<WorldNode> Tasks(WorldView world) => world.Nodes.Where(n => n.Kind == NodeKind.Task);

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void The_same_world_gives_the_same_layout(string name)
    {
        var one = PlaneLayout.Of(Load(name).World);
        var other = PlaneLayout.Of(Load(name).World);

        Assert.NotEmpty(one.Marks);
        Assert.Equal(one.Marks.OrderBy(m => m.Id, StringComparer.Ordinal), other.Marks.OrderBy(m => m.Id, StringComparer.Ordinal));
        Assert.Equal(one.Regions, other.Regions);
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Regions_are_one_size_in_the_lists_order_and_do_not_overlap(string name)
    {
        var world = Load(name);
        var layout = PlaneLayout.Of(world.World);

        Assert.Equal(world.Repositories.Select(r => r.Key), layout.Regions.Select(r => r.Repository));
        Assert.All(layout.Regions, r => Assert.Equal((PlaneLayout.RegionSize, PlaneLayout.RegionSize), (r.Box.Width, r.Box.Height)));
        Assert.All(layout.Regions.Skip(1).Zip(layout.Regions), pair => Assert.True(pair.First.Box.X > pair.Second.Box.X || pair.First.Box.Y > pair.Second.Box.Y));
        foreach (var a in layout.Regions)
        {
            foreach (var b in layout.Regions.Where(b => b != a))
            {
                Assert.True(a.Box.X + a.Box.Width <= b.Box.X || b.Box.X + b.Box.Width <= a.Box.X || a.Box.Y + a.Box.Height <= b.Box.Y || b.Box.Y + b.Box.Height <= a.Box.Y);
            }

            Assert.Same(a, layout.RegionAt(a.Box.CentreX, a.Box.CentreY));
            Assert.Same(a, layout.RegionOf(a.Repository));
        }
    }

    [Fact]
    public void A_fifth_repository_begins_a_second_row()
    {
        var world = new WorldView(Enumerable.Range(1, 6).Select(n => new WorldNode { Id = $"r{n}", Kind = NodeKind.Repository }), []);

        var regions = PlaneLayout.Of(world).Regions;

        Assert.Equal(regions[0].Box.Y, regions[3].Box.Y);
        Assert.Equal((regions[0].Box.X, true), (regions[4].Box.X, regions[4].Box.Y > regions[0].Box.Y));
        Assert.Equal("r6", PlaneLayout.Of(world).RegionAt(regions[5].Box.CentreX, regions[5].Box.Y + 9000)!.Repository);
        Assert.Null(PlaneLayout.Empty.RegionAt(0, 0));
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void A_desk_or_the_repositorys_mark_is_at_each_centre(string name)
    {
        var world = Load(name).World;
        var layout = PlaneLayout.Of(world);

        Assert.All(layout.Regions, region =>
        {
            var centre = layout.Find(region.Repository)!;
            Assert.Equal((region.Box.CentreX, region.Box.CentreY), (centre.X, centre.Y));
            if (world.Find(WorldView.DeskNodeId(region.Repository)) is { } desk)
            {
                Assert.Equal(centre with { Id = desk.Id }, layout.Find(desk.Id));
            }
        });
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Nothing_overlaps_and_every_part_of_a_task_is_inside_its_slot(string name)
    {
        var world = Load(name).World;
        var layout = PlaneLayout.Of(world);

        foreach (var region in layout.Regions)
        {
            // What shares the region's own level: its centre, its boards, its tasks' marks and the two marks for the rest.
            List<Mark> level =
            [
                layout.Find(region.Repository)!,
                region.More,
                region.Earlier,
                .. world.Children(region.Repository).Where(n => n.Kind != NodeKind.Desk).Select(n => layout.Find(n.Id)).OfType<Mark>(),
            ];
            Assert.All(level, m => Assert.False(m.Over));
            Assert.All(level, m => Assert.True(
                m.X - m.R >= region.Box.X && m.X + m.R <= region.Box.X + region.Box.Width && m.Y - m.R >= region.Box.Y && m.Y + m.R <= region.Box.Y + region.Box.Height,
                $"{m.Id} leaves its region"));
            for (var i = 0; i < level.Count; i++)
            {
                for (var j = i + 1; j < level.Count; j++)
                {
                    Assert.True(Apart(level[i], level[j]) >= level[i].R + level[j].R, $"{level[i].Id} overlaps {level[j].Id}");
                }
            }
        }

        foreach (var task in Tasks(world).Where(t => t.Live && layout.Find(t.Id) is not null))
        {
            var slot = layout.Find(task.Id)!;
            var parts = world.Children(task.Id).Select(p => layout.Find(p.Id)!).ToList();
            Assert.Equal(PlaneLayout.SlotRadius, slot.R);
            Assert.All(parts, p => Assert.True(!p.Over && Apart(p, slot) + p.R <= slot.R, $"{p.Id} leaves its slot"));
            for (var i = 0; i < parts.Count; i++)
            {
                for (var j = i + 1; j < parts.Count; j++)
                {
                    Assert.True(Apart(parts[i], parts[j]) >= parts[i].R + parts[j].R, $"{parts[i].Id} overlaps {parts[j].Id}");
                }
            }
        }
    }

    [Fact]
    public void A_task_with_more_parts_draws_them_smaller()
    {
        var world = Load("thirty-live").World;
        var layout = PlaneLayout.Of(world);
        double Part(int parts) => layout.Find(world.Children(Tasks(world).First(t => t.Live && world.Children(t.Id).Count() == parts).Id).First().Id)!.R;

        Assert.True(Part(9) < Part(4));
        Assert.Equal(Part(2), Part(4));
    }

    [Fact]
    public void Attempts_and_the_parts_of_a_finished_task_are_drawn_over_the_picture()
    {
        var world = Load("review-loop").World;
        var layout = PlaneLayout.Of(world);

        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Attempt), n => Assert.True(layout.Find(n.Id)!.Over));
        var finished = Tasks(world).Single(t => !t.Live);
        Assert.False(layout.Find(finished.Id)!.Over);
        Assert.All(world.Children(finished.Id), n => Assert.True(layout.Find(n.Id)!.Over));
    }

    [Fact]
    public async Task When_a_task_starts_no_other_tasks_place_changes()
    {
        var world = Load("thirty-live");
        var before = PlaneLayout.Of(world.World);
        var places = Places(before, world.World.Nodes);

        var started = await world.StartAsync("demo", "One more", "light", null);
        var after = PlaneLayout.Of(world.World, before);

        Assert.All(places, p => Assert.Equal(p.Value, after.Find(p.Key)));
        var slot = after.SlotOf($"demo/{started.TaskId}");
        Assert.Equal(30, slot);
        Assert.Equal(Enumerable.Range(0, 30), Tasks(world.World).Select(t => before.SlotOf(t.Id)).OfType<int>().Order());
    }

    [Fact]
    public async Task When_a_task_finishes_it_alone_moves_and_its_slot_is_the_next_to_be_taken()
    {
        var world = Load("thirty-live");
        var before = PlaneLayout.Of(world.World);
        var gate = world.Tasks.First(t => t.Outcome == TaskOutcome.AwaitingGate);
        var id = $"demo/{gate.TaskId}";
        var freed = before.SlotOf(id)!.Value;
        var places = Places(before, world.World.Nodes.Where(n => n.TaskId != gate.TaskId));

        await world.DecideAsync("demo", gate.TaskId, true, "");
        var after = PlaneLayout.Of(world.World, before);

        Assert.All(places, p => Assert.Equal(p.Value, after.Find(p.Key)));
        Assert.Null(after.SlotOf(id));
        Assert.NotEqual(before.Find(id), after.Find(id));
        Assert.True(after.Find(id)!.R < PlaneLayout.SlotRadius);

        var started = await world.StartAsync("demo", "Takes the free slot", "direct", null);
        Assert.Equal(freed, PlaneLayout.Of(world.World, after).SlotOf($"demo/{started.TaskId}"));
    }

    [Fact]
    public async Task A_task_that_finishes_into_a_full_band_takes_the_oldest_marks_place_and_that_one_folds_into_earlier()
    {
        var world = Load("sixty-finished");
        world.Advance(Clock);
        world.Advance(Clock.AddMinutes(5));
        var before = PlaneLayout.Of(world.World);
        var finished = Tasks(world.World).Where(t => !t.Live).ToList();
        var band = finished.Where(t => before.Find(t.Id) is not null).ToList();
        var oldest = band.MinBy(t => t.ChangedAt)!;
        var gate = world.Tasks.Single(t => t.Outcome == TaskOutcome.AwaitingGate);

        Assert.Equal((PlaneLayout.BandPlaces, 40, 0), (band.Count, before.Regions[0].EarlierCount, before.Regions[0].MoreCount));
        Assert.Equal(band.Select(t => t.Id).Order(), finished.OrderByDescending(t => t.ChangedAt).Take(20).Select(t => t.Id).Order());

        await world.DecideAsync("demo", gate.TaskId, false, "no");
        var after = PlaneLayout.Of(world.World, before);

        Assert.Equal(before.Find(oldest.Id)! with { Id = $"demo/{gate.TaskId}" }, after.Find($"demo/{gate.TaskId}"));
        Assert.Null(after.Find(oldest.Id));
        Assert.All(band.Where(t => t != oldest), t => Assert.Equal(before.Find(t.Id), after.Find(t.Id)));
        Assert.Equal(41, after.Regions[0].EarlierCount);
    }

    [Fact]
    public async Task Past_forty_eight_live_tasks_the_rest_are_behind_more_and_a_region_never_grows()
    {
        var world = Load("thirty-live");
        var empty = PlaneLayout.Of(new WorldView([new WorldNode { Id = "demo", Kind = NodeKind.Repository }], []));
        for (var n = 0; n < 20; n++)
        {
            await world.StartAsync("demo", $"Extra {n}", "direct", null);
        }

        var layout = PlaneLayout.Of(world.World);
        var live = Tasks(world.World).Where(t => t.Live).ToList();

        Assert.Equal(50, live.Count);
        Assert.Equal(2, layout.Regions[0].MoreCount);
        Assert.Equal(48, live.Count(t => layout.Find(t.Id) is not null));
        Assert.Equal(Enumerable.Range(0, PlaneLayout.Slots), live.Select(t => layout.SlotOf(t.Id)).OfType<int>().Order());
        Assert.All(live.Where(t => layout.Find(t.Id) is null), t => Assert.All(world.World.Children(t.Id), p => Assert.Null(layout.Find(p.Id))));
        Assert.Equal(empty.Regions[0].Box, layout.Regions[0].Box);
        Assert.Equal(empty.Regions[0].Box, PlaneLayout.Of(Load("sixty-finished").World).Regions[0].Box);
        Assert.Equal(empty.Bounds, layout.Bounds);
    }

    [Theory]
    [InlineData(0.05, ZoomBand.Far)]
    [InlineData(0.149, ZoomBand.Far)]
    [InlineData(0.15, ZoomBand.Middle)]
    [InlineData(0.699, ZoomBand.Middle)]
    [InlineData(0.7, ZoomBand.Near)]
    [InlineData(3, ZoomBand.Near)]
    public void The_zoom_at_which_each_band_begins_is_stated(double zoom, ZoomBand band)
    {
        Assert.Equal(band, PlaneLayout.Band(zoom));
        Assert.Equal((0.15, 0.7), (PlaneLayout.MiddleFrom, PlaneLayout.NearFrom));
    }
}
