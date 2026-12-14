using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using Salon.Core;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

/// <summary>
/// What a task's scene draws, read back from the page: every arrow's head against every mark, and what stands where on
/// a step. How wide a word is drawn only a picture shows, so a name is held to its arc and not to its letters.
/// </summary>
public class PlaneShapeTests : PlaneContext
{
    /// <summary>How far above and below its baseline a line of letters reaches, as a share of their size.</summary>
    private const double Ascent = 0.8;
    private const double Descent = 0.25;

    private static double Number(string? text) => double.Parse(text!, CultureInfo.InvariantCulture);

    private static double[] Numbers(string text) => [.. Regex.Matches(text, @"-?\d+(\.\d+)?").Select(m => Number(m.Value))];

    private static (double X, double Y) Centre(IElement mark)
    {
        var at = Numbers(mark.GetAttribute("style")!);
        return (at[0], at[1]);
    }

    /// <summary>The radius of a mark's body, or for a plan's square half its side.</summary>
    private static double BodyRadius(IElement mark) => mark.QuerySelector(":scope > circle.body") is { } round
        ? Number(round.GetAttribute("r"))
        : Number(mark.QuerySelector(":scope > rect.body")!.GetAttribute("width")) / 2;

    /// <summary>The signs drawn on a mark: each centre from the mark's, and the radius of its circle with half its edge.</summary>
    private static List<(string Class, double X, double Y, double R)> Signs(IElement mark) =>
        [.. mark.QuerySelectorAll(":scope > g.sign").Select(sign =>
        {
            var at = Numbers(sign.GetAttribute("transform")!);
            var r = Number(sign.QuerySelector(":scope > circle")!.GetAttribute("r"));
            return (sign.GetAttribute("class")!, at[0], at[1], (r + 0.75) * at[2]);
        })];

    /// <summary>How far from a mark's centre the outermost edge of anything drawn about it is, its name aside.</summary>
    internal static double Edge(IElement mark)
    {
        // The widest edge a stylesheet gives a body is 6, and progress is 5.
        var edges = new List<double> { BodyRadius(mark) + 3 };
        edges.AddRange(mark.QuerySelectorAll(":scope > circle.held").Select(h => Number(h.GetAttribute("r")) + (Number(h.GetAttribute("stroke-width")) / 2)));
        edges.AddRange(mark.QuerySelectorAll(":scope > circle.progress").Select(p => Number(p.GetAttribute("r")) + 2.5));
        edges.AddRange(Signs(mark).Select(s => Math.Sqrt((s.X * s.X) + (s.Y * s.Y)) + s.R));
        return edges.Max();
    }

    /// <summary>The three corners of the head at a path's end, from the sizes of the marker: its tip first.</summary>
    private static (double X, double Y)[] Head(IElement marker, string d)
    {
        var box = Numbers(marker.GetAttribute("viewBox") ?? marker.GetAttribute("viewbox")!)[2];
        double Of(string name) => Number(marker.GetAttribute(name) ?? marker.GetAttribute(name.ToLowerInvariant()));
        var scale = Of("markerWidth") / box;
        var (length, half, back) = (box * scale, box * scale / 2, Of("refX") * scale);

        // The line comes in from the last point written before its end: a straight run's start or a bend's control.
        var n = Numbers(d);
        var (x, y) = (n[^2], n[^1]);
        var (dx, dy) = (x - n[^4], y - n[^3]);
        var run = Math.Sqrt((dx * dx) + (dy * dy));
        var (ux, uy) = (dx / run, dy / run);
        var (bx, by) = (x - (ux * back), y - (uy * back));
        return [(bx + (ux * length), by + (uy * length)), (bx - (uy * half), by + (ux * half)), (bx + (uy * half), by - (ux * half))];
    }

    private static double FromSegment((double X, double Y) point, (double X, double Y) a, (double X, double Y) b)
    {
        var (dx, dy) = (b.X - a.X, b.Y - a.Y);
        var t = Math.Clamp((((point.X - a.X) * dx) + ((point.Y - a.Y) * dy)) / ((dx * dx) + (dy * dy)), 0, 1);
        return PlanePath.Apart(point, (a.X + (t * dx), a.Y + (t * dy)));
    }

    private static void AssertHeadsOutsideEveryMark(IRenderedComponent<SkinPlane> cut, string what)
    {
        var marker = cut.Find("marker#plane-arrow");
        var marks = cut.FindAll(".mark").ToList();
        var lines = cut.FindAll("path[marker-end]").ToList();
        Assert.NotEmpty(lines);
        foreach (var line in lines)
        {
            var d = line.GetAttribute("d")!;
            var head = Head(marker, d);
            foreach (var mark in marks)
            {
                var (centre, edge) = (Centre(mark), Edge(mark));
                var nearest = Enumerable.Range(0, 3).Min(i => FromSegment(centre, head[i], head[(i + 1) % 3]));
                Assert.True(nearest > edge, $"{what}: {mark.GetAttribute("id")}, which reaches {edge:0.0}, covers the head of '{line.GetAttribute("aria-label") ?? line.GetAttribute("data-of")}', {nearest:0.0} from it");
            }
        }
    }

    /// <summary>
    /// How far from a step's centre a glyph reaches, drawn at a scale and raised: the furthest of its corners, its
    /// bends' controls and, for an arc, the points round its whole circle.
    /// </summary>
    private static double Reaches(string d, double scale, double raise)
    {
        var (x, y) = (0d, 0d);
        var points = new List<(double X, double Y)>();
        foreach (Match command in Regex.Matches(d, @"([MLHVQaZ])([^MLHVQaZ]*)"))
        {
            var n = Numbers(command.Groups[2].Value);
            switch (command.Groups[1].Value)
            {
                case "H":
                    x = n[0];
                    break;
                case "V":
                    y = n[0];
                    break;
                case "Q":
                    points.Add((n[0], n[1]));
                    (x, y) = (n[2], n[3]);
                    break;
                case "a":
                    // A whole circle, drawn from its top, or a half circle over the way to its end.
                    var r = n[0];
                    var whole = Math.Abs(n[5]) < 0.1;
                    var (cx, cy) = whole ? (x, y + r) : (x + (n[5] / 2), y);
                    points.AddRange(Enumerable.Range(0, 72)
                        .Select(i => (X: cx + (r * Math.Cos(i * Math.PI / 36)), Y: cy + (r * Math.Sin(i * Math.PI / 36))))
                        .Where(p => whole || p.Y <= cy));
                    (x, y) = (x + n[5], y + n[6]);
                    break;
                case "Z":
                    break;
                default:
                    (x, y) = (n[0], n[1]);
                    break;
            }

            points.Add((x, y));
        }

        return points.Max(p => PlanePath.Apart((p.X * scale, (p.Y * scale) + raise), (0, 0)));
    }

    private static void AssertSteps(IRenderedComponent<SkinPlane> cut, WorldView world, string task, string what)
    {
        var steps = world.Children(task).Where(PlaneLayout.IsFlow).ToList();
        Assert.NotEmpty(steps);
        Assert.All(steps, step =>
        {
            var mark = cut.Find($"[id='{PlaneMark.ElementId(step.Id)}']");
            var r = BodyRadius(mark);
            var signs = Signs(mark);

            // No sign in the lower half; its state at the upper right, waiting at the top and stalled at the upper left.
            Assert.NotEmpty(signs);
            Assert.All(signs, s => Assert.True(s.Y + s.R < 0, $"{what}: the {s.Class} of {step.Id} reaches into its lower half"));
            Assert.All(signs, s => Assert.True(s.Class.Contains("waits") ? s.X == 0 : s.Class.Contains("sign-stalled") ? s.X < 0 : s.X > 0, $"{what}: the {s.Class} of {step.Id} stands at {s.X}"));
            foreach (var (one, i) in signs.Select((s, i) => (s, i)))
            {
                Assert.All(signs.Skip(i + 1), other => Assert.True(PlanePath.Apart((one.X, one.Y), (other.X, other.Y)) > one.R + other.R, $"{what}: two signs of {step.Id} lie on one another"));
            }

            // The name's arc: the lower half of a circle, from left to right, its letters within the step's circle.
            var path = mark.QuerySelector(":scope > path.name-arc")!;
            var arc = Regex.Match(path.GetAttribute("d")!, @"^M-(?<a>[\d.]+) 0 A(?<b>[\d.]+) (?<c>[\d.]+) 0 0 0 (?<e>[\d.]+) 0$");
            Assert.True(arc.Success, $"{what}: {path.GetAttribute("d")} is not a lower half circle from the left");
            var at = Number(arc.Groups["a"].Value);
            Assert.All(new[] { "b", "c", "e" }, g => Assert.Equal(at, Number(arc.Groups[g].Value)));
            var name = mark.QuerySelector(":scope > text.label")!;
            Assert.Null(name.GetAttribute("x"));
            Assert.Null(name.GetAttribute("y"));
            var along = name.QuerySelector("textPath")!;
            Assert.Equal($"#{path.GetAttribute("id")}", along.GetAttribute("href"));
            Assert.Equal("50%", along.GetAttribute("startOffset") ?? along.GetAttribute("startoffset"));
            Assert.Single(cut.FindAll($"[id='{path.GetAttribute("id")}']"));
            var size = Numbers(name.GetAttribute("style")!)[0];
            Assert.True(at + (Descent * size) < r - 3, $"{what}: the name of {step.Id} reaches out of its circle");

            // And clear of the glyph.
            var glyph = mark.QuerySelector(":scope > path.glyph")!;
            var placed = Numbers(glyph.GetAttribute("transform")!);
            var (raise, scale) = (placed[1], placed[2]);
            var furthest = Reaches(glyph.GetAttribute("d")!, scale, raise);
            Assert.True(furthest < at - (Ascent * size), $"{what}: the glyph of {step.Id} reaches {furthest:0.0}, into its name at {at - (Ascent * size):0.0}");

            // The name is what the step is called, whole or cut, and the whole of it is spoken and in the tip.
            var written = name.TextContent;
            var whole = step.WaitingFor is null ? step.Label : $"{step.Label} (waiting)";
            Assert.True(written == whole || (written.EndsWith('…') && whole.StartsWith(written[..^1], StringComparison.Ordinal)), $"{what}: '{written}' is not the start of '{whole}'");
            // The merge's spoken name begins with the word, written with a capital.
            Assert.Contains(step.Label, mark.GetAttribute("aria-label"), StringComparison.OrdinalIgnoreCase);
            Assert.Contains(step.Label, mark.QuerySelector(":scope > title")!.TextContent, StringComparison.OrdinalIgnoreCase);
        });

        // No step draws on another.
        var marks = steps.Select(s => cut.Find($"[id='{PlaneMark.ElementId(s.Id)}']")).ToList();
        foreach (var (one, i) in marks.Select((m, i) => (m, i)))
        {
            Assert.All(marks.Skip(i + 1), other => Assert.True(PlanePath.Apart(Centre(one), Centre(other)) > Edge(one) + Edge(other), $"{what}: two steps lie on one another"));
        }
    }

    private IRenderedComponent<SkinPlane> Draw(WorldView world, string task)
    {
        Session.Show(world);
        Session.Select(task);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        cut.InvokeAsync(() => cut.Instance.ViewSettled(0, 0, 1000, 1000, 1)).GetAwaiter().GetResult();
        cut.WaitForState(() => cut.FindAll("path.name-arc").Count > 0);
        return cut;
    }

    [Theory]
    [InlineData("loops")]
    [InlineData("swarm")]
    [InlineData("review-loop")]
    public void In_the_tasks_scenes_of_a_made_up_world_every_arrow_head_is_clear_of_every_mark_and_every_step_holds_its_name(string scene)
    {
        Open(scene);
        var world = World.World;
        var tasks = world.Nodes.Where(n => n.Kind == NodeKind.Task && world.Children(n.Id).Any(PlaneLayout.IsFlow)).ToList();
        Assert.NotEmpty(tasks);

        var cut = Draw(world, tasks[0].Id);
        foreach (var task in tasks)
        {
            Session.Select(task.Id);
            cut.Render(p => p.Add(x => x.World, world));

            AssertHeadsOutsideEveryMark(cut, $"{scene}, {task.Id}");
            AssertSteps(cut, world, task.Id, $"{scene}, {task.Id}");
        }
    }

    /// <summary>
    /// Tasks of other shapes: each step hands over to the next, reviews the one some places back and every few send
    /// work back; the Desk talks to some, a board stands within, and some steps wait, have stalled or hold attempts.
    /// </summary>
    [Theory]
    [InlineData(1, 1, 1, 0, 0)]
    [InlineData(1, 1, 1, 1, 2)]
    [InlineData(2, 1, 1, 0, 0)]
    [InlineData(2, 1, 1, 1, 2)]
    [InlineData(3, 1, 1, 2, 0)]
    [InlineData(5, 2, 2, 1, 0)]
    [InlineData(8, 1, 3, 0, 2)]
    [InlineData(12, 5, 2, 3, 0)]
    [InlineData(24, 7, 4, 1, 3)]
    public void The_same_holds_for_tasks_of_other_shapes(int count, int back, int every, int boards, int attempts)
    {
        Open("quiet-task");
        var made = Made.World(new Shape("r", 1, 0, Parts: count, Attempts: attempts));
        var task = Made.TaskId("r", "L00");
        var desk = WorldView.DeskNodeId("r");
        string Part(int i) => $"{task}/p{i}";
        string Board(int i) => $"{task}/@board/b{i}";
        List<WorldNode> nodes =
        [
            .. made.Nodes.Select(n => n.Id == Part(0) ? n with { WaitsOnHuman = true, Stalled = true, Label = "a step whose name is far too long to go round the lower edge of any step" }
                : n.Id == Part(count - 1) ? n with { WaitsOnHuman = true, State = NodeState.Waiting }
                : n),
            .. Enumerable.Range(0, boards).Select(b => new WorldNode { Id = Board(b), Kind = NodeKind.Board, Label = $"b{b}", Parent = task, Repository = "r" }),
        ];
        List<WorldLink> links =
        [
            .. Enumerable.Range(1, count - 1).Select(i => new WorldLink(Part(i - 1), Part(i), LinkKind.HandsOverTo, LinkState.Done)),
            .. Enumerable.Range(back, Math.Max(0, count - back)).Select(i => new WorldLink(Part(i), Part(i - back), LinkKind.Reviews, LinkState.Done)),
            .. Enumerable.Range(1, count - 1).Where(i => i % every == 0).Select(i => new WorldLink(Part(i), Part(Math.Max(0, i - every - 1)), LinkKind.SendsBack, LinkState.Done)),
            .. count > 1 ? [new WorldLink(Part(count - 1), Part(0), LinkKind.SendsBack, LinkState.Done)] : Array.Empty<WorldLink>(),
            .. Enumerable.Range(0, count).SelectMany(i => new[] { new WorldLink(desk, Part(i), LinkKind.Spawned, LinkState.Done), new WorldLink(Part(i), desk, LinkKind.TalksTo, LinkState.Live) }),
            .. Enumerable.Range(2, Math.Max(0, count - 2)).Select(i => new WorldLink(Part(0), Part(i), LinkKind.Spawned, LinkState.Done)),
            .. Enumerable.Range(0, boards).SelectMany(b => Enumerable.Range(0, count).Select(i => new WorldLink(Part(i), Board(b), LinkKind.TalksTo, LinkState.Done))),
        ];
        var world = new WorldView(nodes, links.DistinctBy(l => l.Id).ToList());

        var cut = Draw(world, task);

        AssertHeadsOutsideEveryMark(cut, $"{count} steps");
        AssertSteps(cut, world, task, $"{count} steps");
        Assert.EndsWith("…", cut.Find($"[id='{PlaneMark.ElementId(Part(0))}'] > text.label").TextContent);
        // Waiting on the person, and stalled in place of its state.
        Assert.Equal(2, Signs(cut.Find($"[id='{PlaneMark.ElementId(Part(0))}']")).Count);
    }

    [Fact]
    public void Every_glyph_a_step_may_show_stays_clear_of_its_name()
    {
        var kinds = new[]
        {
            new WorldNode { Id = "a", Kind = NodeKind.Agent },
            new WorldNode { Id = "b", Kind = NodeKind.Agent, Role = "verify" },
            new WorldNode { Id = "c", Kind = NodeKind.Check },
            new WorldNode { Id = "d", Kind = NodeKind.Gate },
            new WorldNode { Id = "e", Kind = NodeKind.Merge },
        };
        var r = PlaneLayout.StepRadius;

        Assert.All(kinds, node =>
        {
            var furthest = Reaches(PlaneIcons.Kind(node), PlaneShape.GlyphScale(r), -PlaneShape.GlyphRaise(r));
            Assert.True(furthest < PlaneShape.NameLine(r) - (Ascent * PlaneShape.NameSize(r)), $"{node.Kind} {node.Role} reaches {furthest:0.0}");
        });
    }

    [Fact]
    public void A_name_that_fits_a_steps_arc_is_whole_and_a_longer_one_is_cut()
    {
        var r = PlaneLayout.StepRadius;

        Assert.All(new[] { "implement", "document", "approve", "work-4" }, name => Assert.Equal(name, PlaneShape.Fit(name, r)));
        var cut = PlaneShape.Fit(new string('m', 60), r);
        Assert.EndsWith("…", cut);
        Assert.InRange(cut.Length, 4, 20);
        Assert.True(PlaneShape.Fit(new string('i', 60), r).Length > cut.Length);
    }
}
