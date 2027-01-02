using Bunit;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

/// <summary>One repository of a made-up world: its live and finished tasks, and what each task holds.</summary>
internal sealed record Shape(string Key, int Live, int Finished, int Parts = 3, int Attempts = 0, int Boards = 0, bool Desk = true, int Plans = 0, int Specialists = 0);

public class PlaneRegionCircleTests
{
    private const double Rounding = 0.05;

    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    public static TheoryData<int, int, int, string> Shapes()
    {
        var data = new TheoryData<int, int, int, string>();
        foreach (var live in new[] { 0, 1, 7, 30, 50 })
        {
            foreach (var finished in new[] { 0, 4, 25 })
            {
                foreach (var parts in new[] { 0, 3 })
                {
                    foreach (var scenes in new[] { "none", "first", "all" })
                    {
                        data.Add(live, finished, parts, scenes);
                    }
                }
            }
        }

        return data;
    }

    private static List<Mark> Drawn(WorldView world, PlaneLayout layout, Region region)
    {
        var marks = layout.Marks.Where(m => Made.RepositoryOf(m.Id) == region.Repository).ToList();
        if (world.Find(WorldView.DeskNodeId(region.Repository)) is not null)
        {
            marks.RemoveAll(m => m.Id == region.Repository);
        }

        marks.Add(region.Archive);
        marks.Add(region.FollowUps);
        return marks;
    }

    private static void AssertCircle(WorldView world, PlaneLayout layout, string what)
    {
        foreach (var region in layout.Regions)
        {
            var (cx, cy, radius) = (region.Box.CentreX, region.Box.CentreY, region.Box.Width / 2);
            // The follow-ups' control alone stands outside the circle.
            var marks = Drawn(world, layout, region).Where(m => m.Id != region.FollowUps.Id).ToList();
            Assert.NotEmpty(marks);
            Assert.All(marks, m => Assert.True(
                Math.Sqrt(Math.Pow(m.X - cx, 2) + Math.Pow(m.Y - cy, 2)) + m.R <= radius + Rounding,
                $"{what}: {m.Id} leaves the circle of {region.Repository}"));

            // The name is set along an arc outside the circle, so no mark inside the circle can lie under it.
        }
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Every_mark_of_a_mock_scene_lies_in_the_circle_of_its_repository_at_the_top(string scene)
    {
        var world = Scenes.Load(scene)!.World;

        AssertCircle(world, PlaneLayout.Of(world), $"{scene}, the top");
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Every_mark_of_a_made_up_repository_lies_in_its_circle_and_every_mark_of_a_scene_in_its_bound(int live, int finished, int parts, string scenes)
    {
        var world = Made.World(new Shape("r", live, finished, parts, Attempts: parts > 0 ? 2 : 0), new Shape("s", 3, 2, parts), new Shape("t", 1, 0, parts, Desk: false), new Shape("a-repository-with-a-long-name", 2, 1, parts));
        var holders = InScene.Holders(world);
        var into = scenes switch
        {
            "first" => holders.Where(id => id == Made.TaskId("r", live > 0 ? "L00" : "F00")).ToList(),
            "all" => holders,
            _ => [],
        };

        AssertCircle(world, PlaneLayout.Of(world), $"{live}/{finished}/{parts}");
        Assert.Equal(parts == 0 ? 0 : live + finished + 5 + 1 + 3, holders.Count);
        Assert.Equal(scenes == "none" || parts == 0 ? 0 : scenes == "all" ? holders.Count : live + finished > 0 ? 1 : 0, into.Count);
        Assert.All(into, id => InScene.AssertSound(world, id, $"{live}/{finished}/{parts}, {id}"));
    }

    [Fact]
    public void A_plan_does_not_move_when_it_starts_to_wait()
    {
        var running = Made.World(new Shape("r", 3, 2, Plans: 3));
        var waiting = new WorldView(
            [.. running.Nodes.Select(n => n.Kind == NodeKind.Plan ? n with { State = NodeState.Quiet } : n)], running.Links);

        Assert.Equal(
            PlaneLayout.Of(running).Marks.Select(m => (m.Id, m.X, m.Y, m.R)),
            PlaneLayout.Of(waiting).Marks.Select(m => (m.Id, m.X, m.Y, m.R)));
    }

    [Theory]
    [InlineData("SAL", "Cache", null, WaitCause.Resources, "SAL-PL-1 Cache (waiting: resources)")]
    [InlineData("SAL", "Webhooks are kept and sent again", null, WaitCause.Resources, "SAL-PL-1 Webhooks … (waiting: resources)")]
    [InlineData("SAL", "Webhooks are kept and sent again", null, WaitCause.OwnerBrief, "SAL-PL-1 W… (waiting: the owner's brief)")]
    // The icon goes before the cause does.
    [InlineData("SAL", "Webhooks are kept and sent again", "🪝", WaitCause.OwnerBrief, "SAL-PL-1 W… (waiting: the owner's brief)")]
    // The address and the longest cause only just fit, and then do not.
    [InlineData("SALON", "Webhooks are kept and sent again", null, WaitCause.OwnerBrief, "SALON-PL-1… (waiting: the owner's brief)")]
    [InlineData("SALONS", "Webhooks are kept and sent again", null, WaitCause.OwnerBrief, "SALONS-PL-1 Webhooks are kept… (waiting)")]
    public void The_name_of_an_entered_plan_that_waits_shortens_the_title_and_never_cuts_the_cause(string key, string title, string? icon, WaitCause cause, string name)
    {
        var plan = new PlanView
        {
            Address = new Address(key, Addresses.Plan, 1),
            Title = title,
            Icon = icon,
            Runs = true,
            Steps = [new PlanStepView { Letter = "a", Text = "x", State = PlanStepState.Waiting }],
        };
        var world = WorldView.Of([new("demo")], [], [new RepositoryPlan("demo", plan)]);
        var waiting = new WorldView(world.Nodes.Select(n => n.Kind == NodeKind.Plan ? n with { State = NodeState.Quiet, Cause = cause } : n), world.Links);

        Assert.Equal(name, PlaneLayout.Of(waiting, WorldView.PlanNodeId("demo", plan.Address)).Title);
    }

    [Fact]
    public void A_repository_with_a_single_task_of_many_parts_fits_its_circle_and_the_tasks_scene_its_bound()
    {
        var world = Made.World(new Shape("r", 1, 0, Parts: 12, Attempts: 6));

        AssertCircle(world, PlaneLayout.Of(world), "twelve parts, the top");
        Assert.Equal(12, InScene.AssertSound(world, Made.TaskId("r", "L00")).Marks.Count);
    }
}

/// <summary>The top on a phone: a window 390 by 844, its plane fitted to one repository's region.</summary>
public class PlanePhoneTests : PlaneContext
{
    private const double Wide = 390, High = 647;

    /// <summary>The plane's room in a window 390 by 844, and in one 1280 by 720 with the right column open.</summary>
    [Theory]
    [InlineData(Wide, High)]
    [InlineData(678, 606)]
    public async Task What_waits_on_the_person_and_the_Desk_are_named_in_a_full_repository(double wide, double high)
    {
        Open("crowded-repository");
        var cut = RenderPlane();
        var region = cut.Instance.Layout.Regions.Single();

        await Fit(cut, region, wide, high);

        var waiting = World.World.Nodes
            .Where(n => n.Kind is NodeKind.Task or NodeKind.Plan && cut.Instance.Layout.Find(n.Id) is not null && PlaneLabels.Rank(n, false) == LabelRank.WaitsOnYou)
            .ToList();
        Assert.NotEmpty(waiting);
        var desk = World.World.Nodes.Single(n => n.Kind == NodeKind.Desk);
        Assert.All(waiting.Append(desk), n =>
            Assert.False(string.IsNullOrWhiteSpace(cut.Find($"[id='{PlaneMark.ElementId(n.Id)}']").QuerySelector("text.label")?.TextContent), $"{n.Id} has no name at {wide}"));
    }

    /// <summary>The names along the doughnut reach the first outer circle, where this task stands, and give way to it.</summary>
    [Fact]
    public async Task A_waiting_task_beside_the_doughnut_keeps_its_name_on_a_small_phone()
    {
        Open("crowded-repository");
        const string id = "demo/20261125-0846-direct";
        var world = new WorldView(World.World.Nodes.Select(n => n.Id == id ? n with { WaitsOnHuman = true } : n), World.World.Links);
        Session.Show(world);
        var cut = Render<Salon.UI.Plane.Plane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));

        await Fit(cut, cut.Instance.Layout.Regions.Single(), 320, 480);

        Assert.Equal("TK-13", cut.Find($"[id='{PlaneMark.ElementId(id)}'] > text.label").TextContent.Trim());
    }

    /// <summary>A segment's name has one place and a task's two: the task's goes over its mark to leave the segment its own.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_waiting_task_over_the_doughnut_and_the_Board_under_it_are_both_named(bool selected)
    {
        Open("three-repositories");
        var board = World.World.Nodes.Single(n => n is { Kind: NodeKind.Board, Repository: "demo" });
        var task = World.World.Nodes.Single(n => n is { Kind: NodeKind.Task, Repository: "demo" } && PlaneLabels.Rank(n, false) == LabelRank.WaitsOnYou);
        if (selected)
        {
            Session.Select(board.Id);
        }

        var cut = RenderPlane();

        await Fit(cut, cut.Instance.Layout.Regions.Single(r => r.Repository == "demo"), Wide, High);

        Assert.Equal("Board", NameOf(cut, board.Id));
        Assert.NotEqual("", NameOf(cut, task.Id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_segment_that_gives_way_to_waiting_tasks_has_its_name_when_selected_or_waiting_itself(bool selected)
    {
        Open("crowded-repository");
        var tasks = World.World.Nodes.Where(n => n.Kind is NodeKind.Task or NodeKind.Plan).Select(n => n.Id).ToArray();
        WorldView Waiting(params string?[] nodes) => new(
            World.World.Nodes.Select(n => nodes.Contains(n.Id) ? n with { WaitsOnHuman = true } : n), World.World.Links);
        var cut = Render<Salon.UI.Plane.Plane>(p => p.Add(x => x.World, World.World).Add(x => x.Session, Session));
        var region = cut.Instance.Layout.Regions.Single();
        var segments = World.World.Nodes.Where(n => n.Kind is NodeKind.Specialist or NodeKind.Board).Select(n => n.Id).ToList();

        async Task<List<string>> Named(WorldView world)
        {
            Session.Show(world);
            cut.Render(p => p.Add(x => x.World, world));
            await Fit(cut, region, 320, 480);
            return segments.Where(segment => NameOf(cut, segment) != "").ToList();
        }

        var before = await Named(World.World);
        var lost = before.Except(await Named(Waiting(tasks))).ToList();
        Assert.NotEmpty(lost);

        foreach (var segment in lost)
        {
            Session.Select(selected ? segment : null);

            Assert.Contains(segment, await Named(Waiting([.. tasks, selected ? null : segment])));
        }
    }

    private static string NameOf(IRenderedComponent<Salon.UI.Plane.Plane> cut, string node) =>
        cut.Find($"[id='{PlaneMark.ElementId(node)}']").QuerySelector("text.label")?.TextContent.Trim() ?? "";

    [Theory]
    [InlineData("crowded-repository", Wide, High)]
    [InlineData("crowded-repository", 678, 606)]
    [InlineData("three-repositories", Wide, High)]
    [InlineData("three-repositories", 678, 606)]
    [InlineData("fifty-live", Wide, High)]
    [InlineData("fifty-live", 678, 606)]
    [InlineData("plan-waits-on-you", Wide, High)]
    [InlineData("plan-waits-on-you", 678, 606)]
    public async Task A_repository_name_is_12_pixels_or_more_in_view_and_on_no_mark_or_control(string scene, double wide, double high)
    {
        Open(scene);
        var cut = RenderPlane();

        foreach (var region in cut.Instance.Layout.Regions.ToList())
        {
            var (view, zoom) = await Fit(cut, region, wide, high);

            var name = cut.Find($"g.region[data-repository='{region.Repository}'] text.region-name");
            var size = Pixels(name);
            Assert.True(size * zoom >= 12, $"{region.Repository}: the name is {size * zoom:0.0} pixels");
            Assert.All(Salon.UI.Plane.Plane.NameRoom(region.Box, name.TextContent.Trim(), size), letter =>
                Assert.True(letter.Y >= view.Y, $"{region.Repository}: the name is above the view"));
            // The control above the circle takes nothing off the name, and the view holds them both.
            Assert.Equal(Format.Cut(region.Repository, 16), name.TextContent.Trim());
            Assert.True(region.FollowUps.Y - region.FollowUps.R >= view.Y, $"{region.Repository}: the follow-ups control is above the view");
            AssertRepositoryNamesAreClear(cut, view, zoom);
        }
    }

    /// <summary>Two long names side by side, from the view on one of them out to where there is no room for both whole.</summary>
    [Fact]
    public async Task Repository_names_that_compete_are_cut_and_lie_on_nothing()
    {
        Open("long-names");
        var cut = RenderPlane();
        var region = cut.Instance.Layout.Regions[0];
        var (_, fitted) = await Fit(cut, region, Wide, High);
        var (all, cutShort) = (cut.Instance.Layout.Bounds, false);

        for (var zoom = fitted; zoom > fitted / 8; zoom *= 0.9)
        {
            var view = new Box(all.CentreX - (Wide / zoom / 2), all.CentreY - (High / zoom / 2), Wide / zoom, High / zoom);
            await cut.InvokeAsync(() => cut.Instance.ViewSettled(view.X, view.Y, view.Width, view.Height, zoom));

            AssertRepositoryNamesAreClear(cut, view, zoom);
            cutShort |= cut.Instance.Layout.Regions.Any(r => DrawnName(cut, r) is { } drawn && drawn != Format.Cut(r.Repository, 16));
        }

        Assert.True(cutShort, "no name was cut at any zoom, so the names never competed");
    }

    [Fact]
    public async Task A_repository_name_that_would_reach_the_view_switch_is_cut_short_of_it()
    {
        Open("long-names");
        var cut = RenderPlane();
        var region = cut.Instance.Layout.Regions[0];
        var (fitted, zoom) = await Fit(cut, region, Wide, High);

        // The switch is 100 pixels wide: its left edge comes 30 pixels past the middle of the name.
        var view = fitted with { X = region.Box.CentreX + (130 / zoom) - fitted.Width, Y = Salon.UI.Plane.Plane.Headed(region.Box).Y };
        await cut.InvokeAsync(() => cut.Instance.ViewSettled(view.X, view.Y, view.Width, view.Height, zoom));

        AssertRepositoryNamesAreClear(cut, view, zoom);
        var drawn = DrawnName(cut, region);
        Assert.NotNull(drawn);
        Assert.NotEqual(Format.Cut(region.Repository, 16), drawn);
    }

    private static string? DrawnName(IRenderedComponent<Salon.UI.Plane.Plane> cut, Region region) =>
        cut.FindAll($"g.region[data-repository='{region.Repository}'] text.region-name").SingleOrDefault()?.TextContent.Trim();

    private static double Pixels(AngleSharp.Dom.IElement text) =>
        double.Parse(text.GetAttribute("style")!.Replace("font-size:", "").Replace("px", ""), System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>No drawn repository name lies on another, on a mark or its name, or on a control.</summary>
    private void AssertRepositoryNamesAreClear(IRenderedComponent<Salon.UI.Plane.Plane> cut, Box view, double zoom)
    {
        var layout = cut.Instance.Layout;
        var things = layout.Marks.Concat(layout.Regions.SelectMany(r => new[] { r.Archive, r.FollowUps }))
            .Select(m => new Box(m.X - m.R, m.Y - m.R, 2 * m.R, 2 * m.R))
            .Concat(PlaneLabels.Controls(view, zoom))
            .Concat(layout.Marks.Select(m => layout.SegmentOf(m.Id)).OfType<Segment>().SelectMany(s => s.Cover()))
            .ToList();
        foreach (var node in World.World.Nodes.Where(n => layout.Find(n.Id) is not null && layout.SegmentOf(n.Id) is null))
        {
            var label = cut.FindAll($"[id='{PlaneMark.ElementId(node.Id)}'] > text.label").SingleOrDefault();
            // Far out the stylesheet hides a name that has no size of its own.
            if (label is null || (zoom < PlaneLabels.Far && !label.ClassList.Contains("sized")))
            {
                continue;
            }

            var size = label.ClassList.Contains("sized") ? Pixels(label) : PlaneLabels.SizeOf(node.Kind, zoom);
            things.Add(Words(label, layout.Find(node.Id)!, size));
        }

        foreach (var region in layout.Regions)
        {
            if (DrawnName(cut, region) is not { } name)
            {
                continue;
            }

            var room = Salon.UI.Plane.Plane.NameRoom(region.Box, name, Pixels(cut.Find($"g.region[data-repository='{region.Repository}'] text.region-name"))).ToList();
            Assert.All(room, letter => Assert.False(things.Any(thing => PlaneLabels.Overlap(thing, letter)), $"{name} lies on something at zoom {zoom:0.000}"));
            things.AddRange(room);
        }
    }

    /// <summary>The box a mark's drawn words take.</summary>
    private static Box Words(AngleSharp.Dom.IElement label, Mark mark, double size) =>
        PlaneLabels.BoxOf(mark, label.TextContent.Trim(), size, double.Parse(label.GetAttribute("y")!, System.Globalization.CultureInfo.InvariantCulture));

    [Theory]
    [InlineData(Wide, High)]
    [InlineData(678, 606)]
    public async Task A_plan_or_task_is_named_by_its_whole_address_without_the_projects_tag(double wide, double high)
    {
        var made = Made.World(new Shape("r", 9, 0, Plans: 5, Specialists: 3));
        var world = new WorldView(made.Nodes.Select(n => n.Kind switch
        {
            // As long as the address of a repository past its thousandth task.
            NodeKind.Task => n with { Address = $"SAL-TK-10{n.TaskId![1..]}", WaitsOnHuman = true },
            NodeKind.Plan => n with { Address = $"SAL-PL-{Addresses.Parse(n.Address)?.Number ?? 96}", WaitsOnHuman = true },
            _ => n,
        }), []);
        var (cut, region) = Draw(world);

        var (view, zoom) = await Fit(cut, region, wide, high);

        var named = world.Nodes.Where(n => n.Kind is NodeKind.Plan or NodeKind.Task)
            .Select(n => (Node: n, Label: cut.FindAll($"[id='{PlaneMark.ElementId(n.Id)}'] > text.label").SingleOrDefault()))
            .Where(one => one.Label is not null).ToList();
        Assert.NotEmpty(named);
        Assert.All(named, one => Assert.Equal(one.Node.Address!["SAL-".Length..], one.Label!.TextContent.Trim()));
        AssertKeepTheirNames(cut, world);
        AssertNamesAreClear(cut, world, view, zoom);
    }

    [Theory]
    [InlineData("connected-work", 1280, 606)]
    [InlineData("connected-work", Wide, High)]
    [InlineData("waiting-plans", 1280, 606)]
    [InlineData("waiting-plans", Wide, High)]
    public async Task No_name_lies_on_another_among_plans_that_wait_on_one_another(string scene, double wide, double high)
    {
        Open(scene);
        var cut = RenderPlane();

        var (view, zoom) = await Fit(cut, cut.Instance.Layout.Regions.Single(), wide, high);

        AssertNamesAreClear(cut, World.World, view, zoom);
    }

    [Theory]
    [InlineData("connected-work")]
    [InlineData("waiting-plans")]
    public void No_link_runs_under_a_mark_among_plans_that_wait_on_one_another(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        var layout = cut.Instance.Layout;
        var links = cut.FindAll("path.link").Select(p => p.GetAttribute("d")!).ToList();

        Assert.Equal(6, links.Count);
        var marks = layout.Marks.Concat(layout.Regions.Select(r => r.Archive)).ToList();
        var segments = marks.Select(m => layout.SegmentOf(m.Id)).OfType<Segment>().ToList();
        Assert.NotEmpty(segments);
        var words = segments.SelectMany(s => s.LabelRoom(new string('m', s.Letters(Salon.UI.Plane.Plane.SegmentText)), Salon.UI.Plane.Plane.SegmentText)).ToList();
        Assert.All(links, d => Assert.All(PlaneChevrons.Flatten(d), p =>
        {
            Assert.All(segments, s => Assert.True(Math.Sqrt(Math.Pow(p.X - s.X, 2) + Math.Pow(p.Y - s.Y, 2)) > s.Outer, $"a link runs into the doughnut at {p.X:0}, {p.Y:0}"));
            Assert.False(words.Any(word => word.Holds(p.X, p.Y)), $"a link runs through the words at {p.X:0}, {p.Y:0}");
        }));
        Assert.All(links, d =>
        {
            var points = PlaneChevrons.Flatten(d);
            var (start, end) = (points[0], points[^1]);
            var own = marks.Where(m => new[] { start, end }.Any(p => Math.Sqrt(Math.Pow(p.X - m.X, 2) + Math.Pow(p.Y - m.Y, 2)) < m.R + 4)).ToList();
            Assert.All(marks.Except(own), m => Assert.DoesNotContain(points, p => Math.Sqrt(Math.Pow(p.X - m.X, 2) + Math.Pow(p.Y - m.Y, 2)) < m.R));
        });
    }

    [Theory]
    [MemberData(nameof(PlaneRegionCircleTests.SceneNames), MemberType = typeof(PlaneRegionCircleTests))]
    public void No_link_runs_under_a_follow_ups_control(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        var controls = cut.Instance.Layout.Regions.Select(r => r.FollowUps).ToList();

        Assert.All(cut.FindAll("path.link").Select(p => p.GetAttribute("d")!), d => Assert.All(PlaneChevrons.Flatten(d), p =>
            Assert.All(controls, c => Assert.False(
                Math.Sqrt(Math.Pow(p.X - c.X, 2) + Math.Pow(p.Y - c.Y, 2)) < c.R, $"a link runs under {c.Id} at {p.X:0}, {p.Y:0}"))));
    }

    private (IRenderedComponent<Salon.UI.Plane.Plane> Cut, Region Region) Draw(WorldView world)
    {
        Open("quiet-task", show: false);
        Session.Show(world);
        var cut = Render<Salon.UI.Plane.Plane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        return (cut, cut.Instance.Layout.Regions.Single());
    }

    private static void AssertKeepTheirNames(IRenderedComponent<Salon.UI.Plane.Plane> cut, WorldView world) =>
        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Desk), n =>
            Assert.Equal(n.Label, cut.Find($"[id='{PlaneMark.ElementId(n.Id)}'] > text.label").TextContent.Trim()));

    /// <summary>No name of a mark lies on another, or on any mark.</summary>
    private static void AssertNamesAreClear(IRenderedComponent<Salon.UI.Plane.Plane> cut, WorldView world, Box view, double zoom)
    {
        var layout = cut.Instance.Layout;
        var things = layout.Marks.Concat(layout.Regions.SelectMany(r => new[] { r.Archive, r.FollowUps }))
            .Select(m => (Of: m.Id, Box: new Box(m.X - m.R, m.Y - m.R, 2 * m.R, 2 * m.R)))
            .Concat(PlaneLabels.Controls(view, zoom).Select(box => (Of: "a control", Box: box)))
            .Concat(layout.Marks.Select(m => layout.SegmentOf(m.Id)).Append(layout.SegmentOf(layout.Regions[0].Archive.Id))
                .OfType<Segment>().SelectMany(s => s.Cover().Select(box => (Of: s.Id, Box: box))))
            .ToList();
        // What stands along the doughnut has its words on its segment, which no straight name may lie on.
        foreach (var node in world.Nodes.Where(n => layout.Find(n.Id) is not null && layout.SegmentOf(n.Id) is null))
        {
            if (cut.FindAll($"[id='{PlaneMark.ElementId(node.Id)}'] > text.label.sized").SingleOrDefault() is not { } label)
            {
                continue;
            }

            var mark = layout.Find(node.Id)!;
            var words = Words(label, mark, Pixels(label));
            Assert.All(things.Where(t => t.Of != mark.Id), t => Assert.False(PlaneLabels.Overlap(t.Box, words), $"'{label.TextContent}' lies on {t.Of}"));
            things.Add((label.TextContent, words));
        }
    }

    /// <summary>The view the page has when it is put on a region.</summary>
    private static async Task<(Box View, double Zoom)> Fit(IRenderedComponent<Salon.UI.Plane.Plane> cut, Region region, double wide, double high)
    {
        var box = Salon.UI.Plane.Plane.Headed(region.Box);
        var zoom = Math.Min(wide / box.Width, high / box.Height);
        var view = new Box(box.CentreX - (wide / zoom / 2), box.CentreY - (high / zoom / 2), wide / zoom, high / zoom);
        await cut.InvokeAsync(() => cut.Instance.ViewSettled(view.X, view.Y, view.Width, view.Height, zoom));
        return (view, zoom);
    }

    [Theory]
    [InlineData("three-repositories")]
    [InlineData("thirty-live")]
    [InlineData("fifty-live")]
    [InlineData("specialist-states")]
    [InlineData("crowded-repository")]
    public async Task Every_segment_is_drawn_with_a_press_of_24_pixels_every_way_on_a_phone(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        var layout = cut.Instance.Layout;

        foreach (var region in layout.Regions.ToList())
        {
            var (box, zoom) = (region.Box, Wide / region.Box.Width);
            await cut.InvokeAsync(() => cut.Instance.ViewSettled(box.X, box.CentreY - (High / zoom / 2), box.Width, High / zoom, zoom));

            var things = World.World.Nodes.Where(n => n.Kind is NodeKind.Specialist or NodeKind.Board && n.Repository == region.Repository)
                .Select(n => (Id: n.Id, Element: PlaneMark.ElementId(n.Id)))
                .Append((Id: region.Archive.Id, Element: Salon.UI.Plane.Plane.ArchiveId(region.Repository)));
            Assert.True(2 * region.FollowUps.R * zoom >= 24, $"{scene}: the follow-ups control of {region.Repository} is {2 * region.FollowUps.R * zoom:0.0} pixels across");
            Assert.All(things, thing =>
            {
                var segment = layout.SegmentOf(thing.Id)!;
                Assert.NotNull(cut.Find($"[id='{thing.Element}'] > path.target"));
                // The widest circle that fits in the segment at the middle of its thickness.
                var middle = (segment.Inner + segment.Outer) / 2;
                var across = 2 * Math.Min((segment.Outer - segment.Inner) / 2, middle * Math.Sin(segment.Sweep / 2)) * zoom;
                Assert.True(across >= 24, $"{scene}: the press of {thing.Id} is {across:0.0} pixels across");
            });
        }
    }
}

internal static class Made
{
    public static readonly DateTimeOffset Clock = new(2031, 3, 4, 5, 6, 7, TimeSpan.Zero);

    /// <summary>
    /// Live tasks are <c>key/L00</c> (oldest) and on; finished ones are <c>key/F00</c> (newest) and on. The world
    /// lists each repository's tasks newest first, as the real one does.
    /// </summary>
    public static WorldView World(params Shape[] shapes)
    {
        var nodes = new List<WorldNode>();
        foreach (var shape in shapes)
        {
            var key = shape.Key;
            nodes.Add(new WorldNode { Id = key, Kind = NodeKind.Repository, Label = key, Repository = key });
            if (shape.Desk)
            {
                nodes.Add(new WorldNode { Id = WorldView.DeskNodeId(key), Kind = NodeKind.Desk, Label = "Desk", Parent = key, Repository = key });
            }

            for (var b = 0; b < shape.Boards; b++)
            {
                nodes.Add(new WorldNode { Id = WorldView.BoardNodeId(key, $"b{b}"), Kind = NodeKind.Board, Label = $"b{b}", Parent = key, Repository = key });
            }

            for (var s = 0; s < shape.Specialists; s++)
            {
                nodes.Add(new WorldNode { Id = WorldView.SpecialistNodeId(key, $"s{s:00}"), Kind = NodeKind.Specialist, Label = $"s{s:00}", Parent = WorldView.DeskNodeId(key), Repository = key, Live = true, State = NodeState.Waiting });
            }

            // Listed newest first, so that it is the layout that puts them in order.
            for (var p = shape.Plans; p > 0; p--)
            {
                nodes.Add(new WorldNode { Id = PlanId(key, p), Kind = NodeKind.Plan, Label = $"Plan {p}", Address = $"REP-PL-{p}", Parent = WorldView.DeskNodeId(key), Repository = key, Live = true, Owned = true, State = NodeState.Running });
            }

            var tasks = Enumerable.Range(0, shape.Live).Select(i => ($"L{i:00}", true, Clock.AddMinutes(i)))
                .Concat(Enumerable.Range(0, shape.Finished).Select(i => ($"F{i:00}", false, Clock.AddHours(-1 - i))))
                .OrderByDescending(t => t.Item3);
            foreach (var (name, live, at) in tasks)
            {
                var id = WorldView.TaskNodeId(key, name);
                nodes.Add(new WorldNode { Id = id, Kind = NodeKind.Task, Label = $"Task {name}", Parent = key, Repository = key, TaskId = name, Live = live, ChangedAt = at, State = live ? NodeState.Running : NodeState.Passed });
                for (var p = 0; p < shape.Parts; p++)
                {
                    var part = $"{id}/p{p}";
                    nodes.Add(new WorldNode { Id = part, Kind = NodeKind.Agent, Label = $"p{p}", Parent = id, Repository = key, TaskId = name, State = NodeState.Running });
                    for (var a = 0; a < shape.Attempts; a++)
                    {
                        nodes.Add(new WorldNode { Id = $"{part}/a{a}", Kind = NodeKind.Attempt, Label = $"a{a}", Parent = part, Repository = key, TaskId = name, Attempt = a + 1 });
                    }
                }
            }
        }

        return new WorldView(nodes, []);
    }

    public static string TaskId(string repository, string name) => WorldView.TaskNodeId(repository, name);

    public static string PlanId(string repository, int number) => WorldView.PlanNodeId(repository, Addresses.Parse($"REP-PL-{number}")!.Value);

    public static double Apart(Mark a, Mark b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    public static string RepositoryOf(string markId) => markId.Split('/')[0];
}

public class PlaneLayoutTests
{
    /// <summary>Marks are rounded to hundredths, so touching circles may differ from the sum of their radii by that much.</summary>
    private const double Rounding = 0.05;

    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    private static MockWorld Load(string name) => Scenes.Load(name)!;

    private static double Apart(Mark a, Mark b) => Made.Apart(a, b);

    private static IEnumerable<WorldNode> Tasks(WorldView world) => world.Nodes.Where(n => n.Kind == NodeKind.Task);

    private static string Named(int live, string which) => Made.TaskId("r", which switch
    {
        "first" => "L00",
        "middle" => $"L{live / 2:00}",
        _ => $"L{live - 1:00}",
    });

    /// <summary>Every mark a region draws, and its two controls; the repository's own mark left out where a Desk stands in its place.</summary>
    private static List<Mark> Drawn(WorldView world, PlaneLayout layout, Region region)
    {
        var marks = layout.Marks.Where(m => Made.RepositoryOf(m.Id) == region.Repository).ToList();
        if (world.Find(WorldView.DeskNodeId(region.Repository)) is not null)
        {
            marks.RemoveAll(m => m.Id == region.Repository);
        }

        marks.Add(region.Archive);
        marks.Add(region.FollowUps);
        return marks;
    }

    private static bool Inside(Box box, Mark m) =>
        m.X - m.R >= box.X && m.X + m.R <= box.X + box.Width && m.Y - m.R >= box.Y && m.Y + m.R <= box.Y + box.Height;

    private static bool Meets(Box a, Box b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    /// <summary>
    /// A mark as far as it takes room: a plan is a square of half side R and any other a circle of radius R. A plan or
    /// task of the fans reaches to the ring of what it holds, and what is a segment is taken as the circle in its middle.
    /// </summary>
    private static (Mark Mark, bool Square) Taking(WorldView world, PlaneLayout layout, Mark m)
    {
        var kind = world.Find(m.Id)?.Kind;
        var r = kind is NodeKind.Plan or NodeKind.Task && m.R == PlaneLayout.TaskRadius ? PlaneShape.HeldReach(m.R) : m.R;
        return (m with { R = r }, kind == NodeKind.Plan);
    }

    private static bool Overlap((Mark Mark, bool Square) one, (Mark Mark, bool Square) other)
    {
        var (a, b) = (one.Mark, other.Mark);
        var (across, down) = (Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
        if (one.Square == other.Square)
        {
            return one.Square
                ? Math.Max(across, down) < a.R + b.R - Rounding
                : Apart(a, b) < a.R + b.R - Rounding;
        }

        var (side, round) = one.Square ? (a.R, b.R) : (b.R, a.R);
        return Math.Sqrt(Math.Pow(Math.Max(0, across - side), 2) + Math.Pow(Math.Max(0, down - side), 2)) < round - Rounding;
    }

    /// <summary>
    /// The top: no two marks or press targets of a region overlap, every one lies in its region's box, and no region
    /// meets another.
    /// </summary>
    private static void AssertSeparate(WorldView world, PlaneLayout layout, string what)
    {
        Assert.Null(layout.Bound);
        foreach (var region in layout.Regions)
        {
            var taking = Drawn(world, layout, region).Select(m => Taking(world, layout, m)).ToList();
            var marks = taking.Select(t => t.Mark).ToList();
            // The follow-ups' control stands above the circle; all else of a region lies inside its box.
            var control = region.FollowUps;
            Assert.True(control.Y + control.R <= region.Box.Y, $"{what}: the follow-ups control of {region.Repository} is not above its circle");
            Assert.All(marks.Where(m => m.Id != control.Id), m => Assert.True(Inside(region.Box, m), $"{what}: {m.Id} leaves its region"));
            for (var i = 0; i < taking.Count; i++)
            {
                for (var j = i + 1; j < taking.Count; j++)
                {
                    var (a, b) = (marks[i], marks[j]);
                    Assert.False(Overlap(taking[i], taking[j]), $"{what}: {a.Id} (r {a.R}) and {b.Id} (r {b.R}) overlap, {b.X - a.X:0} across and {b.Y - a.Y:0} down");
                }
            }

            foreach (var other in layout.Regions.Where(r => r != region))
            {
                Assert.False(Meets(region.Box, other.Box), $"{what}: the regions of {region.Repository} and {other.Repository} overlap");
                Assert.All(marks, m => Assert.False(Meets(other.Box, new Box(m.X - m.R, m.Y - m.R, 2 * m.R, 2 * m.R)), $"{what}: {m.Id} lies in the region of {other.Repository}"));
            }
        }
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Regions_follow_the_lists_order_and_do_not_overlap(string name)
    {
        var world = Load(name);
        var layout = PlaneLayout.Of(world.World);

        Assert.Equal(world.Repositories.Select(r => r.Key), layout.Regions.Select(r => r.Repository));
        foreach (var a in layout.Regions)
        {
            Assert.All(layout.Regions.Where(b => b != a), b => Assert.False(Meets(a.Box, b.Box)));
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
        Assert.Equal(regions[0].Box.X, regions[4].Box.X);
        Assert.True(regions[4].Box.Y >= regions[0].Box.Y + regions[0].Box.Height);
        Assert.Equal("r6", PlaneLayout.Of(world).RegionAt(regions[5].Box.CentreX, regions[5].Box.Y + 9000)!.Repository);
        Assert.Null(PlaneLayout.Empty.RegionAt(0, 0));
    }

    [Fact]
    public void A_region_is_as_large_as_what_is_in_it_and_a_row_is_as_high_as_its_largest()
    {
        var world = Made.World(new Shape("small", 1, 0), new Shape("big", 120, 0), new Shape("mid", 30, 0), new Shape("also", 1, 0), new Shape("next", 1, 0));

        var regions = PlaneLayout.Of(world).Regions;

        var widths = string.Join(", ", regions.Select(r => r.Box.Width));
        Assert.True(regions[1].Box.Width > regions[2].Box.Width, widths);
        Assert.True(regions[2].Box.Width > regions[0].Box.Width, widths);
        Assert.Equal(regions[0].Box.Width, regions[3].Box.Width);
        Assert.Equal(regions[0].Box.Y, regions[1].Box.Y);
        Assert.True(regions[4].Box.Y >= regions[1].Box.Y + regions[1].Box.Height);
        Assert.True(regions[1].Box.X > regions[0].Box.X + regions[0].Box.Width, "two regions of a row touch");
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
    [InlineData(0, 0)]
    [InlineData(30, 25)]
    [InlineData(1, 1)]
    public void Every_live_task_has_a_place_and_no_finished_one_does(int live, int finished)
    {
        var world = Made.World(new Shape("r", live, finished, Boards: 1, Specialists: 12));

        var layout = PlaneLayout.Of(world);

        Assert.All(Enumerable.Range(0, live), i => Assert.Equal(PlaneLayout.TaskRadius, layout.Find(Made.TaskId("r", $"L{i:00}"))!.R));
        Assert.All(Enumerable.Range(0, finished), i => Assert.Null(layout.Find(Made.TaskId("r", $"F{i:00}"))));
        AssertSeparate(world, layout, $"{live} live, {finished} finished");
    }

    [Theory]
    [InlineData(48)]
    [InlineData(49)]
    [InlineData(80)]
    public void No_live_task_is_left_without_a_mark_for_want_of_room(int live)
    {
        var world = Made.World(new Shape("r", live, 0));

        var layout = PlaneLayout.Of(world);

        Assert.Equal(live, Tasks(world).Count(t => layout.Find(t.Id) is not null));
        AssertSeparate(world, layout, $"{live} live");
    }

    public static TheoryData<int, int, int, int> Kinds()
    {
        var data = new TheoryData<int, int, int, int>();
        foreach (var specialists in new[] { 0, 1, 3, 10 })
        {
            // A repository has one Board, or none where its folder is missing.
            foreach (var boards in new[] { 0, 1 })
            {
                foreach (var plans in new[] { 0, 1, 14 })
                {
                    foreach (var live in new[] { 0, 1, 30 })
                    {
                        data.Add(specialists, boards, plans, live);
                    }
                }
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void The_doughnut_has_equal_parted_segments_clear_of_the_Desk_and_every_plan_and_task_stands_outside_it(int specialists, int boards, int plans, int live)
    {
        var world = Made.World(new Shape("r", live, 25, Boards: boards, Plans: plans, Specialists: specialists), new Shape("s", 3, 0, Boards: 1, Plans: 2, Specialists: 2));
        var what = $"{specialists} Specialists, {boards} boards, {plans} plans, {live} live";

        var layout = PlaneLayout.Of(world);

        Assert.Equal(specialists + boards + plans + live, world.Nodes.Count(n => n.Repository == "r" && n.Kind is NodeKind.Specialist or NodeKind.Board or NodeKind.Plan or NodeKind.Task && n.State != NodeState.Passed && layout.Find(n.Id) is not null));
        AssertSeparate(world, layout, what);

        foreach (var region in layout.Regions)
        {
            var centre = layout.Find(region.Repository)!;
            var own = world.Nodes.Where(n => n.Repository == region.Repository).ToList();
            var fixed_ = own.Where(n => n.Kind == NodeKind.Board).Select(n => layout.SegmentOf(n.Id)!).ToList();
            var door = layout.SegmentOf(region.Archive.Id)!;
            var agents = own.Where(n => n.Kind == NodeKind.Specialist).Select(n => layout.SegmentOf(n.Id)!).ToList();
            var all = agents.Concat(fixed_).Append(door).ToList();

            Assert.All(agents, s => Assert.False(s.Fixture, $"{what}: {s.Id} is drawn as a fixture"));
            Assert.All(fixed_.Append(door), s => Assert.True(s.Fixture, $"{what}: {s.Id} is drawn as a Specialist"));
            Assert.All(all, s => Assert.Equal(all[0].Sweep, s.Sweep, 6));
            Assert.All(all, s => Assert.True(s.Inner >= PlaneLayout.CentreRadius + 40, $"{what}: {s.Id} is against the Desk"));
            var turned = all.OrderBy(s => (s.From + (4 * Math.Tau)) % Math.Tau).ToList();
            Assert.All(turned.Select((s, i) => (s, next: turned[(i + 1) % turned.Count])), pair =>
            {
                var gap = (pair.next.From - pair.s.To + (4 * Math.Tau)) % Math.Tau;
                Assert.InRange(gap, 0.02, Math.Tau);
            });
            Assert.All(own.Where(n => n.Kind is NodeKind.Plan or NodeKind.Task && layout.Find(n.Id) is not null),
                n => Assert.True(Apart(centre, layout.Find(n.Id)!) - PlaneLayout.TaskRadius > door.Outer + 60, $"{what}: {n.Id} is not outside the doughnut and its words"));

            (double X, double Y) Place(Segment s) => (Math.Cos(s.Middle), Math.Sin(s.Middle));
            if (agents.Count == 0 && fixed_.Count == 1)
            {
                // Two half rings, the Board above the Desk and the Archive control below.
                Assert.Equal((0, -1), (Math.Round(Place(fixed_[0]).X, 6), Math.Round(Place(fixed_[0]).Y, 6)));
                Assert.Equal((0, 1), (Math.Round(Place(door).X, 6), Math.Round(Place(door).Y, 6)));
                Assert.InRange(door.Sweep, 2.8, Math.PI);
            }
            else if (fixed_.Count == 1)
            {
                var board = fixed_[0];
                Assert.True(Place(board).X < 0 && Place(door).X > 0 && Place(board).Y > 0, $"{what}: the Board and the Archive control are out of their places");
                Assert.Equal(Place(board).Y, Place(door).Y, 6);
                Assert.All(agents, s => Assert.True(Place(s).Y < Place(door).Y, $"{what}: {s.Id} is as low as the fixtures"));
                var between = board.From - door.To;
                Assert.All(agents, s => Assert.All(new[] { s.From - board.To, door.From - s.To }.Select(g => (g + (4 * Math.Tau)) % Math.Tau),
                    gap => Assert.True(gap > between + 0.05, $"{what}: {s.Id} is as near a fixture as the fixtures are to each other")));
            }
            else if (fixed_.Count == 0)
            {
                Assert.True(Math.Abs(Place(door).X) < 1e-6 && Place(door).Y > 0, $"{what}: the Archive control is not at the bottom");
            }
        }
    }

    [Theory]
    [InlineData(9)]
    [InlineData(50)]
    public void Plans_and_tasks_share_the_outer_circles_oldest_innermost(int count)
    {
        var world = Made.World(new Shape("r", count, 5, Plans: count));
        var layout = PlaneLayout.Of(world);
        var centre = layout.Find("r")!;

        // Tasks have their age from their ids; a plan with no task yet is newer than any of them, by its address.
        var byAge = Enumerable.Range(0, count).Select(i => Made.TaskId("r", $"L{i:00}"))
            .Concat(Enumerable.Range(1, count).Select(n => Made.PlanId("r", n))).ToList();

        var out_ = byAge.Select(id => Math.Round(Apart(centre, layout.Find(id)!))).ToList();
        Assert.Equal(out_.Order(), out_);
        Assert.Equal(byAge, InPlaces(layout, byAge));
        // With no waits each circle is spread evenly.
        Assert.All(byAge.Select(id => layout.Find(id)!).GroupBy(m => Math.Round(Apart(centre, m))), circle =>
        {
            var angles = circle.Select(m => Math.Atan2(m.Y - centre.Y, m.X - centre.X)).Order().ToList();
            Assert.All(angles.Zip(angles.Skip(1)), pair => Assert.Equal(Math.Tau / angles.Count, pair.Second - pair.First, 3));
        });

        // The two newest plans wait on one another, and then count by the older of them: still behind every task.
        var grouped = Waiting(world, $"{count}>{count - 1}");
        var after = PlaneLayout.Of(grouped);
        var middle = after.Find("r")!;
        var ages = byAge.Select(id => Math.Round(Apart(middle, after.Find(id)!))).Take(byAge.Count - 2).ToList();
        Assert.Equal(ages.Order(), ages);
        Assert.All(new[] { count - 1, count }, n => Assert.True(Apart(middle, after.Find(Made.PlanId("r", n))!) >= ages[^1] - Rounding));

        // A task inside the newest plan, older than every other, makes its group the first, though the other has no task.
        var mend = new WorldNode { Id = "r/mend", Kind = NodeKind.Task, TaskId = "0", Label = "Mend", Parent = Made.PlanId("r", count), Repository = "r", Live = true };
        var led = PlaneLayout.Of(Waiting(new WorldView(world.Nodes.Append(mend), world.Links), $"{count}>{count - 1}"));
        var heart = led.Find("r")!;
        double Out(Mark m) => Math.Round(Apart(heart, m));
        var joined = new[] { count - 1, count }.Select(n => led.Find(Made.PlanId("r", n))!).ToList();
        var rest = byAge.Select(id => led.Find(id)!).Except(joined).Select(Out).ToList();
        Assert.Equal(rest.Order(), rest);
        // It is at the top of the innermost circle, where one of the two may stand straight outward of the other.
        Assert.Equal(rest[0], joined.Min(Out));
        Assert.All(joined, m => Assert.True(Out(m) <= rest[0] + PlaneLayout.CircleStep && m.Y < heart.Y));
        Assert.Equal(heart.X, joined.Average(m => m.X), 1.0);
    }

    [Theory]
    [InlineData("3>1,5>3")]
    [InlineData("5>1,5>3")]
    [InlineData("3>1,5>1")]
    [InlineData("3>1,1>3,5>3")]
    public void Plans_that_wait_on_one_another_stand_together_each_after_what_it_waits_on(string waits)
    {
        var world = Waiting(Made.World(new Shape("r", 3, 0, Plans: 7)), waits);

        var layout = PlaneLayout.Of(world);

        var all = Enumerable.Range(1, 7).Select(n => Made.PlanId("r", n)).Concat(Tasks(world).Select(t => t.Id)).ToList();
        var pairs = Pairs(world);
        var group = pairs.SelectMany(p => new[] { p.From, p.To }).Distinct().ToList();
        AssertGrouped(layout, all, pairs);
        // The plan in the middle of its waits has both the others nearer it than they are to one another.
        var middle = group.Single(id => pairs.All(p => p.From == id || p.To == id));
        var ends = group.Where(id => id != middle).ToList();
        Assert.All(ends, end => Assert.True(Apart(layout.Find(middle)!, layout.Find(end)!) < Apart(layout.Find(ends[0])!, layout.Find(ends[1])!)));
        AssertSeparate(world, layout, waits);

        var turned = PlaneLayout.Of(new WorldView(world.Nodes.Where(n => n.Kind is NodeKind.Repository or NodeKind.Desk or NodeKind.PlanStep)
            .Concat(world.Nodes.Where(n => n.Kind is NodeKind.Plan or NodeKind.Task).Reverse()), world.Links.Reverse()));
        Assert.All(all, id => Assert.Equal(layout.Find(id), turned.Find(id)));
    }

    /// <summary>One plan several wait on stands among them, not at an end of a row of them.</summary>
    [Fact]
    public void A_plan_that_three_wait_on_has_each_of_them_beside_it()
    {
        var world = Waiting(Made.World(new Shape("r", 6, 0, Plans: 14)), "2>4,5>4,11>4");

        var layout = PlaneLayout.Of(world);

        var all = Enumerable.Range(1, 14).Select(n => Made.PlanId("r", n)).Concat(Tasks(world).Select(t => t.Id)).ToList();
        AssertGrouped(layout, all, Pairs(world));
        Assert.All(Pairs(world), p => Assert.True(Apart(layout.Find(p.From)!, layout.Find(p.To)!) <= PlaneLayout.JoinedApart));
    }

    /// <summary>Two chains that meet in one plan leave it between them, each on its own side.</summary>
    [Fact]
    public void Two_chains_that_meet_in_one_plan_do_not_interleave()
    {
        var world = Waiting(Made.World(new Shape("r", 6, 0, Plans: 9)), "3>1,9>3,4>2,9>4");

        var layout = PlaneLayout.Of(world);

        var all = Enumerable.Range(1, 9).Select(n => Made.PlanId("r", n)).Concat(Tasks(world).Select(t => t.Id)).ToList();
        AssertGrouped(layout, all, Pairs(world));
        Mark Plan(int n) => layout.Find(Made.PlanId("r", n))!;
        // No line of one chain crosses a line of the other, and each plan is nearer its own chain's than the other's.
        foreach (var (one, other) in new[] { ((1, 3), (2, 4)), ((3, 9), (2, 4)), ((1, 3), (4, 9)) })
        {
            Assert.False(Cross(Plan(one.Item1), Plan(one.Item2), Plan(other.Item1), Plan(other.Item2)), $"{one} crosses {other}");
        }

        Assert.All(new[] { (1, 3, 2, 4), (2, 4, 1, 3) }, c =>
            Assert.True(Apart(Plan(c.Item1), Plan(c.Item2)) < Math.Min(Apart(Plan(c.Item1), Plan(c.Item3)), Apart(Plan(c.Item1), Plan(c.Item4))), $"{c.Item1} is nearer the other chain"));

        static bool Cross(Mark a, Mark b, Mark c, Mark d)
        {
            static double Side(Mark p, Mark q, Mark r) => Math.Sign(((q.X - p.X) * (r.Y - p.Y)) - ((q.Y - p.Y) * (r.X - p.X)));
            return Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0;
        }
    }

    [Theory]
    [InlineData("connected-work")]
    [InlineData("waiting-plans")]
    public void In_the_made_up_worlds_of_waiting_plans_groups_are_close_and_apart_from_the_rest_on_two_circles(string scene)
    {
        var world = Load(scene).World;

        var layout = PlaneLayout.Of(world);

        var marks = world.Nodes.Where(n => n.Kind is NodeKind.Plan or NodeKind.Task && layout.Find(n.Id) is not null).Select(n => n.Id).ToList();
        var pairs = Pairs(world);
        Assert.NotEmpty(pairs);
        AssertGrouped(layout, marks, pairs);
        Assert.All(pairs, p => Assert.True(Apart(layout.Find(p.From)!, layout.Find(p.To)!) <= PlaneLayout.JoinedApart, $"{p.From} and {p.To} are far apart"));
        var centre = layout.Find("demo")!;
        Assert.Equal(2, marks.Select(id => Math.Round(Apart(centre, layout.Find(id)!))).Distinct().Count());
        AssertSeparate(world, layout, scene);
    }

    [Fact]
    public void A_group_too_long_for_what_is_left_of_a_circle_goes_on_at_the_nearest_places_of_the_next()
    {
        const int plans = 14;
        var made = Waiting(Made.World(new Shape("r", 20, 0, Plans: plans)), string.Join(',', Enumerable.Range(2, plans - 1).Select(n => $"{n}>{n - 1}")));
        // A task inside the first plan, older than every other, makes the group the oldest.
        var mend = new WorldNode { Id = "r/mend", Kind = NodeKind.Task, TaskId = "0", Label = "Mend", Parent = Made.PlanId("r", 1), Repository = "r", Live = true };
        var world = new WorldView(made.Nodes.Append(mend), made.Links);

        var layout = PlaneLayout.Of(world);

        // Too long for the first circle, which holds 11, the chain stands across it and the next, and is still whole.
        var group = Enumerable.Range(1, plans).Select(n => Made.PlanId("r", n)).ToList();
        var all = group.Concat(Enumerable.Range(0, 20).Select(i => Made.TaskId("r", $"L{i:00}"))).ToList();
        AssertGrouped(layout, all, Pairs(world));
        var centre = layout.Find("r")!;
        Assert.Equal([810, 1230], group.Select(id => Math.Round(Apart(centre, layout.Find(id)!))).Distinct().Order());
        Assert.All(Pairs(world), p => Assert.True(Apart(layout.Find(p.From)!, layout.Find(p.To)!) <= PlaneLayout.JoinedApart));

        // A group that fits on one circle, after marks that leave it too little of the first, is not cut in two.
        var short_ = Waiting(Made.World(new Shape("r", 9, 0, Plans: 5)), "2>1,3>2,4>3,5>4");
        var fitted = PlaneLayout.Of(short_);
        var chain = Enumerable.Range(1, 5).Select(n => Made.PlanId("r", n)).ToList();
        AssertGrouped(fitted, [.. chain, .. Tasks(short_).Select(t => t.Id)], Pairs(short_));
        Assert.All(Pairs(short_), p => Assert.True(Apart(fitted.Find(p.From)!, fitted.Find(p.To)!) <= PlaneLayout.JoinedApart));
    }

    /// <summary>The plans a line joins, by the plans of the two steps.</summary>
    private static List<(string From, string To)> Pairs(WorldView world) => [.. world.Links
        .Where(l => l.State != LinkState.Done && PlaneLayout.BetweenSteps(world, l))
        .Select(l => (From: world.Find(l.From)!.Parent!, To: world.Find(l.To)!.Parent!))
        .Where(p => p.From != p.To).Distinct()];

    /// <summary>
    /// Each group is whole, reached from each of its marks to each other by steps no longer than joined marks may stand
    /// apart, and every other mark stands at least the room round a group from all of its marks.
    /// </summary>
    private static void AssertGrouped(PlaneLayout layout, IReadOnlyList<string> marks, IReadOnlyList<(string From, string To)> pairs)
    {
        var group = marks.ToDictionary(id => id, id => new HashSet<string> { id });
        foreach (var (from, to) in pairs)
        {
            var joined = group[from];
            joined.UnionWith(group[to]);
            foreach (var member in joined)
            {
                group[member] = joined;
            }
        }

        foreach (var members in group.Values.Distinct().Where(g => g.Count > 1))
        {
            var reached = new List<string> { members.First() };
            for (var i = 0; i < reached.Count; i++)
            {
                reached.AddRange(members.Where(m => !reached.Contains(m) && Apart(layout.Find(reached[i])!, layout.Find(m)!) <= PlaneLayout.JoinedApart).ToList());
            }

            Assert.True(reached.Count == members.Count, $"the group of {members.First()} is not whole");
            Assert.All(members, m => Assert.All(marks.Where(o => !members.Contains(o)), o =>
                Assert.True(Apart(layout.Find(m)!, layout.Find(o)!) >= PlaneLayout.GroupRoom - Rounding, $"{o} stands {Apart(layout.Find(m)!, layout.Find(o)!):0} from {m}")));
        }
    }

    /// <summary>The plans given a step each, and the waits between them, written "waiting&gt;waited" by number.</summary>
    private static WorldView Waiting(WorldView world, string waits)
    {
        static string Step(string plan) => $"{plan}/a";
        var steps = world.Nodes.Where(n => n.Kind == NodeKind.Plan)
            .Select(n => new WorldNode { Id = Step(n.Id), Kind = NodeKind.PlanStep, Label = "a", Letter = "a", Parent = n.Id, Repository = n.Repository, State = NodeState.Waiting });
        var links = waits.Split(',').Select(wait => wait.Split('>').Select(n => Step(Made.PlanId("r", int.Parse(n, System.Globalization.CultureInfo.InvariantCulture)))).ToList())
            .Select(ends => new WorldLink(ends[1], ends[0], LinkKind.ComesBefore, LinkState.Waiting));
        return new WorldView(world.Nodes.Concat(steps), links);
    }

    /// <summary>The marks of the outer circles place by place: each circle clockwise from where the one inside it ended, the first from the top.</summary>
    private static List<string> InPlaces(PlaneLayout layout, IEnumerable<string> ids)
    {
        var centre = layout.Find("r")!;
        double Angle(Mark m) => Math.Atan2(m.Y - centre.Y, m.X - centre.X);
        var (places, start) = (new List<string>(), -Math.PI / 2);
        foreach (var circle in ids.Select(id => layout.Find(id)!).GroupBy(m => Math.Round(Apart(centre, m))).OrderBy(g => g.Key))
        {
            var round = circle.OrderBy(m => (Angle(m) - start + (2 * Math.Tau) + 0.001) % Math.Tau).ToList();
            places.AddRange(round.Select(m => m.Id));
            start = Angle(round[^1]);
        }

        return places;
    }

    [Fact]
    public async Task A_task_that_starts_is_given_a_mark_and_one_that_finishes_leaves_the_plane()
    {
        var world = Load("thirty-live");
        var before = PlaneLayout.Of(world.World);
        var gate = world.Tasks.First(t => t.Outcome == TaskOutcome.AwaitingGate);
        var id = $"demo/{gate.TaskId}";
        var started = await world.StartAsync("demo", "One more", "light", null);
        var grown = PlaneLayout.Of(world.World);

        Assert.Null(before.Find($"demo/{started.TaskId}"));
        Assert.Equal(PlaneLayout.TaskRadius, grown.Find($"demo/{started.TaskId}")!.R);
        Assert.Equal(PlaneLayout.TaskRadius, grown.Find(id)!.R);

        await world.DecideAsync("demo", gate.TaskId, true, "");

        Assert.Null(PlaneLayout.Of(world.World).Find(id));
    }

    public static TheoryData<int, int> Counts()
    {
        var data = new TheoryData<int, int>();
        foreach (var live in new[] { 1, 9, 30, 50 })
        {
            foreach (var finished in new[] { 0, 5, 25 })
            {
                data.Add(live, finished);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Counts))]
    public void No_two_marks_of_a_region_or_of_a_tasks_scene_in_it_overlap_and_none_lies_outside_it(int live, int finished)
    {
        var world = Made.World(new Shape("r", live, finished, Parts: 5), new Shape("s", 9, 3, Parts: 2), new Shape("t", 1, 0));

        AssertSeparate(world, PlaneLayout.Of(world), $"{live} live, {finished} finished");
        foreach (var which in new[] { "first", "middle", "last" })
        {
            var layout = InScene.AssertSound(world, Named(live, which), $"{live} live, {finished} finished, {which}");
            Assert.Equal(5, layout.Marks.Count);
        }
    }

    [Fact]
    public void Parts_have_marks_only_in_their_tasks_scene_and_attempts_in_none()
    {
        var world = Made.World(new Shape("r", 9, 2, Parts: 3, Attempts: 2));
        var task = Made.TaskId("r", "L04");

        var top = PlaneLayout.Of(world);
        var scene = PlaneLayout.Of(world, task);

        Assert.All(world.Nodes.Where(n => n.Kind is NodeKind.Agent or NodeKind.Attempt), n => Assert.Null(top.Find(n.Id)));
        Assert.Equal(world.Children(task).Select(n => n.Id), scene.Marks.Select(m => m.Id));
        Assert.Equal(3, scene.Marks.Count);
        Assert.All(scene.Marks, m => Assert.Equal(PlaneLayout.StepRadius, m.R));
        Assert.All(InScene.Holders(world), id => Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Attempt), n => Assert.Null(PlaneLayout.Of(world, id).Find(n.Id))));
    }

    [Fact]
    public void A_finished_tasks_scene_holds_its_parts_and_at_the_top_it_has_no_mark()
    {
        var world = Made.World(new Shape("r", 3, 4, Parts: 2));
        var task = Made.TaskId("r", "F01");

        var layout = InScene.AssertSound(world, task);

        Assert.All(world.Children(task), n => Assert.Equal(PlaneLayout.StepRadius, layout.Find(n.Id)!.R));
        Assert.Null(PlaneLayout.Of(world).Find(task));
    }

    [Theory]
    [InlineData(9, "middle")]
    [InlineData(30, "first")]
    [InlineData(30, "middle")]
    [InlineData(50, "last")]
    public void A_tasks_scene_holds_its_parts_at_part_size_and_no_other_task_and_the_top_holds_every_task_and_no_part(int live, string which)
    {
        var world = Made.World(new Shape("r", live, 25, Parts: 6));
        var task = Named(live, which);
        var top = PlaneLayout.Of(world);
        var layout = InScene.AssertSound(world, task);
        var parts = world.Children(task).Select(p => layout.Find(p.Id)!).ToList();

        Assert.Equal(6, parts.Count);
        Assert.All(parts, p => Assert.Equal(PlaneLayout.StepRadius, p.R));
        Assert.All(Tasks(world), n => Assert.Null(layout.Find(n.Id)));
        Assert.Null(layout.Find("r"));

        Assert.Equal(live, Tasks(world).Count(n => top.Find(n.Id) is not null));
        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Agent), n => Assert.Null(top.Find(n.Id)));
    }

    [Fact]
    public void Reach_boxes_a_nodes_mark_or_in_its_scene_what_it_holds_and_gives_nothing_for_what_has_no_mark()
    {
        var world = Made.World(new Shape("r", 9, 25, Parts: 3));
        var task = Made.TaskId("r", "L03");
        var top = PlaneLayout.Of(world);
        var layout = PlaneLayout.Of(world, task);

        var reach = layout.Reach(world, task, 50)!.Value;
        var own = top.Reach(world, task, 50)!.Value;
        var marks = world.Children(task).Select(c => layout.Find(c.Id)!).ToList();

        Assert.Equal(3, marks.Count);
        Assert.Equal(marks.Min(m => m.X - m.R) - 50, reach.X, 1);
        Assert.Equal(marks.Max(m => m.X + m.R) + 50, reach.X + reach.Width, 1);
        Assert.Equal(marks.Min(m => m.Y - m.R) - 50, reach.Y, 1);
        Assert.Equal(marks.Max(m => m.Y + m.R) + 50, reach.Y + reach.Height, 1);
        Assert.Equal(2 * (PlaneLayout.TaskRadius + 50), own.Width, 1);
        Assert.Equal(top.Find(task)!.X - PlaneLayout.TaskRadius - 50, own.X, 1);
        Assert.Null(top.Reach(world, Made.TaskId("r", "F24"), 50));
        Assert.Null(layout.Reach(world, Made.TaskId("r", "L04"), 50));
        Assert.Null(top.Reach(world, "no/such", 50));
    }

    public static TheoryData<int, int, string> ManyParts()
    {
        var data = new TheoryData<int, int, string>();
        foreach (var parts in new[] { 12, 15 })
        {
            foreach (var which in new[] { "first", "middle", "last" })
            {
                data.Add(30, parts, which);
                data.Add(9, parts, which);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ManyParts))]
    public void A_tasks_scene_of_many_parts_holds_them_apart_and_inside_its_bound(int live, int parts, string which)
    {
        var world = Made.World(new Shape("r", live, 5, Parts: parts));

        var layout = InScene.AssertSound(world, Named(live, which), $"{parts} parts, {which}");

        Assert.Equal(parts, layout.Marks.Count);
        AssertSeparate(world, PlaneLayout.Of(world), $"{parts} parts, the top");
    }

    [Theory]
    [InlineData(5)]
    [InlineData(12)]
    public void The_scene_of_a_task_of_many_parts_each_of_several_attempts_is_sound_and_holds_no_attempt(int parts)
    {
        var world = Made.World(new Shape("r", 30, 5, Parts: parts, Attempts: 6));
        var task = Made.TaskId("r", "L12");

        var layout = InScene.AssertSound(world, task);

        Assert.Equal(parts, layout.Marks.Count);
        Assert.All(Enumerable.Range(0, 6), a => Assert.Null(layout.Find($"{task}/p0/a{a}")));
        AssertSeparate(world, PlaneLayout.Of(world), "the top");
    }

    public static TheoryData<string, int> SeveralTasks() => new()
    {
        { "L10,L11", 30 },
        { "L00,L29", 30 },
        { "L03,L10,L17,L24", 30 },
        { "F03", 30 },
        { "F00,F19", 30 },
        { "F03,L07", 30 },
        { "F03,L07,L08,F10", 30 },
        { "L03,L04", 9 },
        { "L00,L08", 9 },
        { "F02,L04", 9 },
    };

    [Theory]
    [MemberData(nameof(SeveralTasks))]
    public void The_scene_of_each_of_several_tasks_live_and_finished_holds_its_parts_apart_and_inside_its_bound(string set, int live)
    {
        var world = Made.World(new Shape("r", live, 25, Parts: 6), new Shape("s", 9, 4, Parts: 3));

        foreach (var id in set.Split(',').Select(n => Made.TaskId("r", n)))
        {
            var layout = InScene.AssertSound(world, id);
            Assert.All(world.Children(id), p => Assert.NotNull(layout.Find(p.Id)));
        }

        AssertSeparate(world, PlaneLayout.Of(world), set);
    }
}
