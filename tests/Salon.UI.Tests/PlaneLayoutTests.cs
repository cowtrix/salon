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
        return marks;
    }

    private static void AssertCircle(WorldView world, PlaneLayout layout, string what)
    {
        foreach (var region in layout.Regions)
        {
            var (cx, cy, radius) = (region.Box.CentreX, region.Box.CentreY, region.Box.Width / 2);
            var marks = Drawn(world, layout, region);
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

    [Theory]
    [InlineData("crowded-repository", Wide, High)]
    [InlineData("crowded-repository", 678, 606)]
    [InlineData("three-repositories", Wide, High)]
    [InlineData("three-repositories", 678, 606)]
    [InlineData("fifty-live", Wide, High)]
    [InlineData("fifty-live", 678, 606)]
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
        var things = layout.Marks.Concat(layout.Regions.Select(r => r.Archive))
            .Select(m => new Box(m.X - m.R, m.Y - m.R, 2 * m.R, 2 * m.R))
            .Concat(PlaneLabels.Controls(view, zoom))
            .ToList();
        foreach (var node in World.World.Nodes.Where(n => layout.Find(n.Id) is not null))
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

    /// <summary>The box a mark's drawn words take: about their x, or from it to the side they are anchored on.</summary>
    private static Box Words(AngleSharp.Dom.IElement label, Mark mark, double size)
    {
        double Number(string name) => double.Parse(label.GetAttribute(name) ?? "0", System.Globalization.CultureInfo.InvariantCulture);
        var box = PlaneLabels.BoxOf(mark, label.TextContent.Trim(), size, Number("y"));
        var left = label.ClassList.Contains("ends") ? mark.X + Number("x") - box.Width
            : label.ClassList.Contains("starts") ? mark.X + Number("x")
            : box.X + Number("x");
        return box with { X = left };
    }

    /// <summary>
    /// Three rows of tasks hold four, seven and eight: where each run of three neighbours of them begins, at the
    /// plane's room in a window 390 by 844 and in one 1280 by 720.
    /// </summary>
    public static TheoryData<int, double, double> Neighbours()
    {
        var data = new TheoryData<int, double, double>();
        foreach (var first in new[] { 0, 1, 4, 5, 6, 7, 8, 11, 12, 13, 14, 15, 16 })
        {
            data.Add(first, Wide, High);
            data.Add(first, 678, 606);
        }

        return data;
    }

    private static readonly string[] SpecialistNames = ["Billing", "Exports", "Imports", "Reports", "Search", "Alerts", "Ledger", "Mailer", "Backups", "Audits"];

    [Theory]
    [MemberData(nameof(Neighbours))]
    public async Task Three_waiting_neighbours_in_a_row_are_each_named_wherever_in_the_rows_they_stand(int first, double wide, double high)
    {
        var made = Made.World(new Shape("r", 19, 0, Specialists: 10));
        var waiting = Enumerable.Range(first, 3).Select(i => Made.TaskId("r", $"L{i:00}")).ToList();
        var world = new WorldView(made.Nodes.Select(n => n.Kind switch
        {
            // An address of 11 letters, as a repository past its thousandth task has.
            NodeKind.Task => n with { Address = $"SAL-TK-10{n.TaskId![1..]}", Label = $"A long name for {n.TaskId}", WaitsOnHuman = waiting.Contains(n.Id) },
            // Names as long as a Specialist's usually are.
            NodeKind.Specialist => n with { Label = SpecialistNames[int.Parse(n.Label[1..], System.Globalization.CultureInfo.InvariantCulture)] },
            _ => n,
        }), []);
        var (cut, region) = Draw(world);
        var layout = cut.Instance.Layout;
        var marks = waiting.Select(id => layout.Find(id)!).ToList();
        Assert.Single(marks.Select(m => m.Y).Distinct());
        Assert.True(marks[2].X - marks[0].X < 500, "the three are not neighbours");

        var (view, zoom) = await Fit(cut, region, wide, high);
        Assert.All(waiting.Zip(marks), one =>
        {
            var node = world.Find(one.First)!;
            var label = cut.Find($"[id='{PlaneMark.ElementId(node.Id)}'] > text.label");
            Assert.Contains(label.TextContent, new[] { node.Label, Format.Cut(node.Label, 14), node.Address });
            var words = Words(label, one.Second, Pixels(label));
            Assert.True(words.X < one.Second.X + one.Second.R && words.X + words.Width > one.Second.X - one.Second.R, $"{node.Address}: the name is beside its mark");
            Assert.True(words.X >= view.X && words.X + words.Width <= view.X + view.Width, $"{node.Address}: the name leaves the view");
        });
        AssertKeepTheirNames(cut, world);
        AssertNamesAreClear(cut, world, view, zoom);
    }

    [Fact]
    public async Task Three_waiting_plans_side_by_side_are_each_named_on_a_phone()
    {
        var made = Made.World(new Shape("r", 1, 0, Plans: 5));
        var waiting = Enumerable.Range(2, 3).Select(n => Made.PlanId("r", n)).ToList();
        var world = new WorldView(made.Nodes.Select(n => n.Kind == NodeKind.Plan ? n with { Label = $"A long title of {n.Address}", WaitsOnHuman = waiting.Contains(n.Id) } : n), []);
        var (cut, region) = Draw(world);

        var (view, zoom) = await Fit(cut, region, Wide, High);

        Assert.All(waiting, id => Assert.NotEmpty(cut.Find($"[id='{PlaneMark.ElementId(id)}'] > text.label").TextContent));
        AssertNamesAreClear(cut, world, view, zoom);
    }

    private (IRenderedComponent<Salon.UI.Plane.Plane> Cut, Region Region) Draw(WorldView world)
    {
        Open("quiet-task", show: false);
        Session.Show(world);
        var cut = Render<Salon.UI.Plane.Plane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        return (cut, cut.Instance.Layout.Regions.Single());
    }

    private static void AssertKeepTheirNames(IRenderedComponent<Salon.UI.Plane.Plane> cut, WorldView world) =>
        Assert.All(world.Nodes.Where(n => n.Kind is NodeKind.Desk or NodeKind.Specialist), n =>
            Assert.Equal(n.Label, cut.Find($"[id='{PlaneMark.ElementId(n.Id)}'] > text.label").TextContent.Trim()));

    /// <summary>No name of a mark lies on another, or on any mark.</summary>
    private static void AssertNamesAreClear(IRenderedComponent<Salon.UI.Plane.Plane> cut, WorldView world, Box view, double zoom)
    {
        var layout = cut.Instance.Layout;
        var things = layout.Marks.Concat(layout.Regions.Select(r => r.Archive))
            .Select(m => (Of: m.Id, Box: new Box(m.X - m.R, m.Y - m.R, 2 * m.R, 2 * m.R)))
            .Concat(PlaneLabels.Controls(view, zoom).Select(box => (Of: "a control", Box: box)))
            .ToList();
        foreach (var node in world.Nodes.Where(n => layout.Find(n.Id) is not null))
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
    public async Task Every_Specialist_keeps_its_name_and_a_press_target_of_24_pixels(string scene)
    {
        Open(scene);
        var cut = RenderPlane();

        foreach (var region in cut.Instance.Layout.Regions.ToList())
        {
            var specialists = World.World.Nodes.Where(n => n.Kind == NodeKind.Specialist && n.Repository == region.Repository).ToList();
            var (box, zoom) = (region.Box, Wide / region.Box.Width);
            await cut.InvokeAsync(() => cut.Instance.ViewSettled(box.X, box.CentreY - (High / zoom / 2), box.Width, High / zoom, zoom));

            Assert.All(specialists, s =>
            {
                var mark = cut.Find($"[id='{PlaneMark.ElementId(s.Id)}']");
                Assert.Equal(s.Label, mark.QuerySelector("text.label")?.TextContent.Trim());
                var across = 2 * double.Parse(mark.QuerySelector("circle.target")!.GetAttribute("r")!, System.Globalization.CultureInfo.InvariantCulture) * zoom;
                Assert.True(across >= 24, $"{scene}: the target of {s.Label} is {across:0.0} pixels across");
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
                nodes.Add(new WorldNode { Id = PlanId(key, p), Kind = NodeKind.Plan, Label = $"Plan {p}", Address = $"REP-PL-{p}", Parent = WorldView.DeskNodeId(key), Repository = key, Live = true, State = NodeState.Running });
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

    /// <summary>Every mark a region draws, and its Archive control; the repository's own mark left out where a Desk stands in its place.</summary>
    private static List<Mark> Drawn(WorldView world, PlaneLayout layout, Region region)
    {
        var marks = layout.Marks.Where(m => Made.RepositoryOf(m.Id) == region.Repository).ToList();
        if (world.Find(WorldView.DeskNodeId(region.Repository)) is not null)
        {
            marks.RemoveAll(m => m.Id == region.Repository);
        }

        marks.Add(region.Archive);
        return marks;
    }

    private static bool Inside(Box box, Mark m) =>
        m.X - m.R >= box.X && m.X + m.R <= box.X + box.Width && m.Y - m.R >= box.Y && m.Y + m.R <= box.Y + box.Height;

    private static bool Meets(Box a, Box b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    /// <summary>
    /// A mark as far as it takes room: a plan is a square of half side R and any other a circle of radius R. A plan or
    /// task of the fans reaches to the ring of what it holds, and a Specialist to the circle that takes its press.
    /// </summary>
    private static (Mark Mark, bool Square) Taking(WorldView world, Mark m)
    {
        var kind = world.Find(m.Id)?.Kind;
        var r = kind == NodeKind.Specialist || m.Id.EndsWith("/@archive", StringComparison.Ordinal) ? PlaneLayout.SpecialistTarget
            : kind is NodeKind.Plan or NodeKind.Task && m.R == PlaneLayout.TaskRadius ? PlaneShape.HeldReach(m.R)
            : m.R;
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
            var taking = Drawn(world, layout, region).Select(m => Taking(world, m)).ToList();
            var marks = taking.Select(t => t.Mark).ToList();
            Assert.All(marks, m => Assert.True(Inside(region.Box, m), $"{what}: {m.Id} leaves its region"));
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
    public void Every_live_task_has_a_place_no_finished_one_does_and_the_Archive_control_is_the_lowest_thing(int live, int finished)
    {
        var world = Made.World(new Shape("r", live, finished, Boards: 2, Specialists: 12));

        var layout = PlaneLayout.Of(world);

        var archive = Assert.Single(layout.Regions).Archive;
        Assert.All(Enumerable.Range(0, live), i => Assert.Equal(PlaneLayout.TaskRadius, layout.Find(Made.TaskId("r", $"L{i:00}"))!.R));
        Assert.All(Enumerable.Range(0, finished), i => Assert.Null(layout.Find(Made.TaskId("r", $"F{i:00}"))));
        Assert.All(layout.Marks, m => Assert.True(m.Y + m.R < archive.Y + archive.R, $"{m.Id} reaches below the control"));
        AssertSeparate(world, layout, $"{live} live, {finished} finished");
    }

    [Fact]
    public void The_Archive_control_steps_out_only_when_the_tasks_fan_opens_an_arc()
    {
        static double Down(int live) => Assert.Single(PlaneLayout.Of(Made.World(new Shape("r", live, 0))).Regions).Archive.Y;

        // The first row holds four.
        Assert.Equal(Down(1), Down(4));
        Assert.True(Down(5) > Down(4));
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

    [Fact]
    public void Tasks_step_out_over_more_rows_when_one_row_is_too_tight_for_all()
    {
        var few = Made.World(new Shape("r", 4, 0));
        var many = Made.World(new Shape("r", 50, 0));

        int Rings(WorldView world)
        {
            var layout = PlaneLayout.Of(world);
            var centre = layout.Find("r")!;
            return Tasks(world).Select(t => layout.Find(t.Id)!.Y - centre.Y).Distinct().Count();
        }

        Assert.Equal(1, Rings(few));
        Assert.True(Rings(many) > 1);
    }

    /// <summary>The marks as a fan fills: the innermost arc first, each from left to right.</summary>
    private static List<string> Filled(PlaneLayout layout, IEnumerable<string> ids)
    {
        var centre = layout.Find("r")!;
        return [.. ids.OrderBy(id => Math.Abs(layout.Find(id)!.Y - centre.Y)).ThenBy(id => layout.Find(id)!.X)];
    }

    /// <summary>The directions of the sectors, in degrees clockwise from the right as the screen has them.</summary>
    private const double Right = 0, Below = 90, Left = 180, Above = 270;

    /// <summary>How far a side's sector and a fan's reach to each side of their direction, in degrees: they never meet.</summary>
    private const double SideReach = 30, FanReach = 55;

    private static double Off(Mark centre, Mark m, double facing) =>
        Math.Abs(Math.IEEERemainder((Math.Atan2(m.Y - centre.Y, m.X - centre.X) * 180 / Math.PI) - facing, 360));

    private static void AssertSectors(WorldView world, PlaneLayout layout, string what)
    {
        foreach (var region in layout.Regions)
        {
            var centre = layout.Find(region.Repository)!;
            var live = Tasks(world).Where(t => t.Live && t.Parent == region.Repository).Select(t => layout.Find(t.Id)!.Y - centre.Y).DefaultIfEmpty(0).Max();
            foreach (var m in Drawn(world, layout, region))
            {
                var node = world.Find(m.Id);
                var finished = node is null || node is { Kind: NodeKind.Task, Live: false };
                var (facing, reach) = node?.Kind switch
                {
                    NodeKind.Desk or NodeKind.Repository => (Right, 360d),
                    NodeKind.Specialist => (Left, SideReach),
                    NodeKind.Board => (Right, SideReach),
                    NodeKind.Plan => (Above, FanReach),
                    _ => (Below, FanReach),
                };

                Assert.True(Off(centre, m, facing) <= reach, $"{what}: {m.Id} is out of its sector at {m.X - centre.X:0}, {m.Y - centre.Y:0}");
                Assert.True(!finished || live == 0 || m.Y - centre.Y > live, $"{what}: {m.Id}, finished, is among the live tasks");
            }
        }
    }

    public static TheoryData<int, int, int, int> Kinds()
    {
        var data = new TheoryData<int, int, int, int>();
        foreach (var specialists in new[] { 0, 1, 12 })
        {
            foreach (var boards in new[] { 0, 1, 7 })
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
    public void Each_kind_keeps_its_own_sector_round_the_Desk_and_nothing_overlaps(int specialists, int boards, int plans, int live)
    {
        var world = Made.World(new Shape("r", live, 25, Boards: boards, Plans: plans, Specialists: specialists), new Shape("s", 3, 0, Boards: 1, Plans: 2, Specialists: 2));
        var what = $"{specialists} Specialists, {boards} boards, {plans} plans, {live} live";

        var layout = PlaneLayout.Of(world);

        Assert.Equal(specialists + boards + plans + live, world.Nodes.Count(n => n.Repository == "r" && n.Kind is NodeKind.Specialist or NodeKind.Board or NodeKind.Plan or NodeKind.Task && n.State != NodeState.Passed && layout.Find(n.Id) is not null));
        AssertSectors(world, layout, what);
        AssertSeparate(world, layout, what);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(30)]
    [InlineData(50)]
    public void Plans_and_tasks_fill_their_fans_row_by_row_oldest_innermost_and_a_plan_that_ended_over_a_live_task_keeps_its_turn(int count)
    {
        var made = Made.World(new Shape("r", count, 5, Plans: count));
        var first = Made.PlanId("r", 1);
        var mend = new WorldNode { Id = $"{first}/mend", Kind = NodeKind.Task, Label = "Mend", Parent = first, Repository = "r", Live = true, State = NodeState.Running };
        var world = new WorldView(made.Nodes.Select(n => n.Id == first ? n with { Live = false, State = NodeState.Passed } : n).Append(mend), []);
        var layout = PlaneLayout.Of(world);
        var plans = Enumerable.Range(1, count).Select(n => Made.PlanId("r", n)).ToList();
        var live = Enumerable.Range(0, count).Select(i => Made.TaskId("r", $"L{i:00}")).ToList();

        Assert.Equal(plans, Filled(layout, plans));
        Assert.Equal(live, Filled(layout, live));
        AssertSectors(world, layout, $"{count} of each");
    }

    [Fact]
    public void A_board_stands_to_the_right_of_the_Desk_nearer_than_the_fans_and_overlaps_nothing()
    {
        var world = Made.World(new Shape("r", 9, 3, Boards: 2));
        var layout = PlaneLayout.Of(world);
        var centre = layout.Find("r")!;

        var boards = world.Nodes.Where(n => n.Kind == NodeKind.Board).Select(n => layout.Find(n.Id)!).ToList();

        Assert.Equal(2, boards.Count);
        Assert.All(boards, b => Assert.True(Apart(centre, b) > centre.R + b.R));
        Assert.All(boards, b => Assert.True(Apart(centre, b) < PlaneLayout.FirstRow && Off(centre, b, Right) <= SideReach));
        AssertSeparate(world, layout, "boards");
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
