using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using Bunit;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class TaskGraphGeometryTests : BunitContext
{
    private const double Epsilon = 0.01;

    private readonly record struct P(double X, double Y);

    private readonly record struct Seg(P A, P B);

    private sealed record Box(string Id, double X, double Y, double Width, double Height)
    {
        public double Right => X + Width;

        public double Bottom => Y + Height;
    }

    private sealed record Way(string From, string To, List<P> Corners, List<Seg> Segments, P LabelAnchor, P Start, P End);

    private static readonly Dictionary<string, (int From, int To)[]> Sets = new()
    {
        ["none"] = [],
        ["one"] = [(1, 0)],
        ["nested"] = [(2, 1), (3, 0)],
        ["chained"] = [(1, 0), (2, 1), (3, 2)],
        ["same target"] = [(1, 0), (2, 0), (3, 0)],
        ["overlapping"] = [(2, 0), (3, 1)],
    };

    private static readonly Dictionary<string, (int Steps, (int From, int To)[] Loops)> Crowded = new()
    {
        ["five to one"] = (7, [(1, 0), (2, 0), (3, 0), (4, 0), (5, 0)]),
        ["six to one"] = (8, [(1, 0), (2, 0), (3, 0), (4, 0), (5, 0), (6, 0)]),
        ["twelve to one"] = (14, [.. Enumerable.Range(1, 12).Select(i => (i, 0))]),
        ["five to one in the middle"] = (9, [(3, 2), (4, 2), (5, 2), (6, 2), (7, 2)]),
        ["last to first with three inside"] = (6, [(5, 0), (2, 1), (3, 2), (4, 3)]),
        ["last to first with three nested inside"] = (6, [(5, 0), (4, 1), (3, 1), (2, 1)]),
        ["two interleaving"] = (5, [(3, 0), (4, 2)]),
        ["three interleaving"] = (6, [(3, 0), (4, 1), (5, 2)]),
        ["interleaving and to one target"] = (7, [(3, 0), (4, 0), (5, 2), (6, 2)]),
    };

    public static TheoryData<string> CrowdedNames() => [.. Crowded.Keys];

    private static TaskView CrowdedView(string name, bool reversed)
    {
        var (steps, pairs) = Crowded[name];
        var ids = Enumerable.Range(0, steps).Select(i => $"s{i}").ToList();
        var loops = pairs.Select(l => new LoopView(ids[l.From], ids[l.To], 2, l.From % 2)).ToList();
        if (reversed)
        {
            loops.Reverse();
        }

        return new TaskView
        {
            TaskId = "t",
            Steps = [.. ids.Select((id, i) => new StepView { Step = new Step { Id = id, Kind = i % 2 == 0 ? StepKind.Author : StepKind.Check, Model = "strong", Checks = ["build"] } })],
            Loops = loops,
        };
    }

    private static bool Interleave((int From, int To) a, (int From, int To) b) =>
        (a.To < b.To && b.To < a.From && a.From < b.From) || (b.To < a.To && a.To < b.From && b.From < a.From);

    public static TheoryData<int, string, int, bool> Cases()
    {
        var data = new TheoryData<int, string, int, bool>();
        foreach (var steps in new[] { 1, 2, 4, 8 })
        {
            foreach (var (name, loops) in Sets)
            {
                var most = loops.Length == 0 ? 0 : loops.Max(l => l.From);
                foreach (var offset in steps == 8 ? new[] { 0, 2, 4 } : [0])
                {
                    if (most + offset >= steps && loops.Length > 0)
                    {
                        continue;
                    }

                    foreach (var reversed in new[] { false, true })
                    {
                        data.Add(steps, name, offset, reversed);
                    }
                }
            }
        }

        return data;
    }

    private static TaskView ViewOf(int steps, string set, int offset, bool reversed)
    {
        var ids = Enumerable.Range(0, steps).Select(i => $"s{i}").ToList();
        var loops = Sets[set].Select(l => new LoopView(ids[l.From + offset], ids[l.To + offset], 2, l.From % 2)).ToList();
        if (reversed)
        {
            loops.Reverse();
        }

        return new TaskView
        {
            TaskId = "t",
            Steps = [.. ids.Select((id, i) => new StepView
            {
                Step = i == steps - 1 && steps > 1 ? new Step { Id = id, Kind = StepKind.HumanGate } : new Step { Id = id, Kind = i % 2 == 0 ? StepKind.Author : StepKind.Check, Model = "strong", Checks = ["build"] },
            })],
            Loops = loops,
        };
    }

    private IRenderedComponent<TaskGraph> Draw(TaskView view) => Render<TaskGraph>(p => p.Add(x => x.Task, view));

    private static double Num(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    private static double Attr(IElement element, string name) => Num(element.GetAttribute(name)!);

    private static List<Box> Boxes(IRenderedComponent<TaskGraph> cut) =>
        [.. cut.FindAll("g.node").Select(g =>
        {
            var rect = g.QuerySelector("rect.box")!;
            return new Box(g.QuerySelector("text.id")!.TextContent, Attr(rect, "x"), Attr(rect, "y"), Attr(rect, "width"), Attr(rect, "height"));
        })];

    private static P At(P from, P control, P to, double t) =>
        new(((1 - t) * (1 - t) * from.X) + (2 * (1 - t) * t * control.X) + (t * t * to.X), ((1 - t) * (1 - t) * from.Y) + (2 * (1 - t) * t * control.Y) + (t * t * to.Y));

    private static List<Way> Ways(IRenderedComponent<TaskGraph> cut) =>
        [.. cut.FindAll("g.loop").Select(g =>
        {
            var title = g.QuerySelector("text title")!.TextContent;
            var match = Regex.Match(title, @"When (\S+) fails the task goes back to (\S+),");
            var tokens = Regex.Split(g.QuerySelector("path")!.GetAttribute("d")!.Trim(), @"\s+");
            var corners = new List<P>();
            var segments = new List<Seg>();
            var current = default(P);
            for (var i = 0; i < tokens.Length;)
            {
                switch (tokens[i])
                {
                    case "M":
                        current = new P(Num(tokens[i + 1]), Num(tokens[i + 2]));
                        corners.Add(current);
                        i += 3;
                        break;
                    case "L":
                        var line = new P(Num(tokens[i + 1]), Num(tokens[i + 2]));
                        segments.Add(new Seg(current, line));
                        corners.Add(line);
                        current = line;
                        i += 3;
                        break;
                    case "Q":
                        var control = new P(Num(tokens[i + 1]), Num(tokens[i + 2]));
                        var end = new P(Num(tokens[i + 3]), Num(tokens[i + 4]));
                        var previous = current;
                        for (var step = 1; step <= 6; step++)
                        {
                            var next = At(previous, control, end, step / 6d);
                            segments.Add(new Seg(current, next));
                            current = next;
                        }

                        corners.Add(end);
                        current = end;
                        i += 5;
                        break;
                    default:
                        throw new InvalidOperationException($"unknown path command {tokens[i]}");
                }
            }

            var text = g.QuerySelector("text")!;
            return new Way(match.Groups[1].Value, match.Groups[2].Value, corners, segments, new P(Attr(text, "x"), Attr(text, "y")), corners[0], corners[^1]);
        })];

    private static double Cross(P o, P a, P b) => ((a.X - o.X) * (b.Y - o.Y)) - ((a.Y - o.Y) * (b.X - o.X));

    private static bool Collinear(Seg a, Seg b)
    {
        if (Math.Abs(Cross(a.A, a.B, b.A)) > Epsilon || Math.Abs(Cross(a.A, a.B, b.B)) > Epsilon)
        {
            return false;
        }

        var axis = Math.Abs(a.B.X - a.A.X) >= Math.Abs(a.B.Y - a.A.Y);
        double Along(P p) => axis ? p.X : p.Y;
        var lowA = Math.Min(Along(a.A), Along(a.B));
        var highA = Math.Max(Along(a.A), Along(a.B));
        var lowB = Math.Min(Along(b.A), Along(b.B));
        var highB = Math.Max(Along(b.A), Along(b.B));
        return Math.Min(highA, highB) - Math.Max(lowA, lowB) > Epsilon;
    }

    private static IEnumerable<P> Crossings(Seg a, Seg b)
    {
        var d1 = Cross(a.A, a.B, b.A);
        var d2 = Cross(a.A, a.B, b.B);
        var d3 = Cross(b.A, b.B, a.A);
        var d4 = Cross(b.A, b.B, a.B);
        if (((d1 > Epsilon && d2 < -Epsilon) || (d1 < -Epsilon && d2 > Epsilon)) && ((d3 > Epsilon && d4 < -Epsilon) || (d3 < -Epsilon && d4 > Epsilon)))
        {
            var t = d3 / (d3 - d4);
            yield return new P(Math.Round(a.A.X + (t * (a.B.X - a.A.X)), 1), Math.Round(a.A.Y + (t * (a.B.Y - a.A.Y)), 1));
        }
    }

    private static int CrossingCount(Way one, Way other) =>
        one.Segments.SelectMany(a => other.Segments.SelectMany(b => Crossings(a, b))).Distinct().Count();

    [Theory]
    [MemberData(nameof(Cases))]
    public void No_two_ways_back_share_any_part_of_a_line(int steps, string set, int offset, bool reversed)
    {
        var ways = Ways(Draw(ViewOf(steps, set, offset, reversed)));

        Assert.Equal(Sets[set].Length, ways.Count);
        for (var i = 0; i < ways.Count; i++)
        {
            for (var j = i + 1; j < ways.Count; j++)
            {
                var shared = ways[i].Segments.SelectMany(a => ways[j].Segments.Where(b => Collinear(a, b)).Select(b => (a, b))).ToList();
                Assert.True(shared.Count == 0, $"{ways[i].From}->{ways[i].To} and {ways[j].From}->{ways[j].To} share {shared.Count} segments, first {shared.FirstOrDefault()}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Ways_back_that_are_nested_chained_or_to_the_same_step_never_cross_and_overlapping_ones_cross_once(int steps, string set, int offset, bool reversed)
    {
        var ways = Ways(Draw(ViewOf(steps, set, offset, reversed)));

        for (var i = 0; i < ways.Count; i++)
        {
            for (var j = i + 1; j < ways.Count; j++)
            {
                var crossings = CrossingCount(ways[i], ways[j]);
                var expected = set == "overlapping" ? 1 : 0;
                Assert.True(crossings == expected, $"{set}: {ways[i].From}->{ways[i].To} and {ways[j].From}->{ways[j].To} cross {crossings} times, expected {expected}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void No_way_back_goes_through_a_step(int steps, string set, int offset, bool reversed)
    {
        var cut = Draw(ViewOf(steps, set, offset, reversed));
        var boxes = Boxes(cut);

        foreach (var way in Ways(cut))
        {
            foreach (var segment in way.Segments)
            {
                for (var t = 0; t <= 10; t++)
                {
                    var p = new P(segment.A.X + ((segment.B.X - segment.A.X) * t / 10), segment.A.Y + ((segment.B.Y - segment.A.Y) * t / 10));
                    var inside = boxes.FirstOrDefault(b => p.X > b.X + Epsilon && p.X < b.Right - Epsilon && p.Y > b.Y + Epsilon && p.Y < b.Bottom - Epsilon);
                    Assert.True(inside is null, $"{way.From}->{way.To} enters step {inside?.Id} at {p}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void A_way_back_leaves_the_right_edge_of_its_step_and_ends_just_right_of_the_one_it_goes_to_within_its_height(int steps, string set, int offset, bool reversed)
    {
        var cut = Draw(ViewOf(steps, set, offset, reversed));
        var boxes = Boxes(cut).ToDictionary(b => b.Id);

        foreach (var way in Ways(cut))
        {
            var from = boxes[way.From];
            var to = boxes[way.To];
            Assert.Equal(from.Right, way.Start.X, Epsilon);
            Assert.InRange(way.Start.Y, from.Y, from.Bottom);
            Assert.True(way.Start.Y < from.Y + (from.Height / 2), "a way back leaves the upper half of its step");
            Assert.InRange(way.End.X, to.Right, to.Right + 10);
            Assert.True(way.End.X > to.Right, "the arrow stops short of the edge so that its head can be seen");
            Assert.InRange(way.End.Y, to.Y, to.Bottom);
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void The_drawing_is_big_enough_for_every_box_line_arrow_and_label(int steps, string set, int offset, bool reversed)
    {
        var cut = Draw(ViewOf(steps, set, offset, reversed));
        var svg = cut.Find("svg.graph");
        var (width, height) = (Attr(svg, "width"), Attr(svg, "height"));

        Assert.Equal($"0 0 {width.ToString(CultureInfo.InvariantCulture)} {height.ToString(CultureInfo.InvariantCulture)}", svg.GetAttribute("viewBox"));
        foreach (var box in Boxes(cut))
        {
            Assert.True(box.X >= 0 && box.Y >= 0 && box.Right <= width && box.Bottom <= height, $"box {box.Id} outside {width}x{height}");
        }

        Assert.True(height - Boxes(cut).Max(b => b.Bottom) >= 2, "the last box has room for its outline below it");

        foreach (var way in Ways(cut))
        {
            foreach (var p in way.Corners.Concat(way.Segments.SelectMany(s => new[] { s.A, s.B })).Append(way.LabelAnchor))
            {
                Assert.True(p.X >= 0 && p.Y >= 0 && p.X <= width && p.Y <= height, $"{way.From}->{way.To} has {p} outside {width}x{height}");
            }
        }

        foreach (var edge in cut.FindAll("line.edge"))
        {
            Assert.True(Attr(edge, "y1") <= height && Attr(edge, "y2") <= height && Attr(edge, "x1") <= width);
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Boxes_do_not_overlap_and_each_edge_runs_from_the_bottom_of_one_to_the_top_of_the_next(int steps, string set, int offset, bool reversed)
    {
        var cut = Draw(ViewOf(steps, set, offset, reversed));
        var boxes = Boxes(cut);

        Assert.Equal(steps, boxes.Count);
        for (var i = 1; i < boxes.Count; i++)
        {
            Assert.True(boxes[i].Y >= boxes[i - 1].Bottom, $"{boxes[i].Id} overlaps {boxes[i - 1].Id}");
            Assert.Equal(boxes[i - 1].X, boxes[i].X);
            Assert.Equal(boxes[i - 1].Width, boxes[i].Width);
        }

        var edges = cut.FindAll("line.edge");
        Assert.Equal(steps - 1, edges.Count);
        for (var i = 0; i < edges.Count; i++)
        {
            var (above, below) = (boxes[i], boxes[i + 1]);
            Assert.Equal(Attr(edges[i], "x1"), Attr(edges[i], "x2"));
            Assert.InRange(Attr(edges[i], "x1"), above.X, above.Right);
            Assert.Equal(above.Bottom, Attr(edges[i], "y1"), Epsilon);
            Assert.InRange(Attr(edges[i], "y2"), below.Y - 3, below.Y);
            Assert.True(Attr(edges[i], "y2") > Attr(edges[i], "y1"), "an edge points down");
        }
    }

    [Theory]
    [MemberData(nameof(CrowdedNames))]
    public void However_many_ways_back_there_are_no_two_share_any_part_of_a_line_and_none_goes_through_a_step(string name)
    {
        foreach (var reversed in new[] { false, true })
        {
            var cut = Draw(CrowdedView(name, reversed));
            var ways = Ways(cut);
            var boxes = Boxes(cut);

            Assert.Equal(Crowded[name].Loops.Length, ways.Count);
            for (var i = 0; i < ways.Count; i++)
            {
                for (var j = i + 1; j < ways.Count; j++)
                {
                    var shared = ways[i].Segments.SelectMany(a => ways[j].Segments.Where(b => Collinear(a, b)).Select(b => (a, b))).ToList();
                    Assert.True(shared.Count == 0, $"{name}: {ways[i].From}->{ways[i].To} and {ways[j].From}->{ways[j].To} share {shared.Count} segments, first {shared.FirstOrDefault()}");
                }
            }

            foreach (var way in ways)
            {
                foreach (var p in way.Segments.SelectMany(s => new[] { s.A, s.B }))
                {
                    var inside = boxes.FirstOrDefault(b => p.X > b.X + Epsilon && p.X < b.Right - Epsilon && p.Y > b.Y + Epsilon && p.Y < b.Bottom - Epsilon);
                    Assert.True(inside is null, $"{name}: {way.From}->{way.To} enters step {inside?.Id} at {p}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(CrowdedNames))]
    public void Ways_back_cross_only_where_their_spans_interleave_and_then_once(string name)
    {
        var ways = Ways(Draw(CrowdedView(name, reversed: false)));
        var loops = Crowded[name].Loops;
        var index = (string id) => int.Parse(id[1..], CultureInfo.InvariantCulture);

        for (var i = 0; i < ways.Count; i++)
        {
            for (var j = i + 1; j < ways.Count; j++)
            {
                var a = (index(ways[i].From), index(ways[i].To));
                var b = (index(ways[j].From), index(ways[j].To));
                Assert.Contains(a, loops);
                var expected = Interleave(a, b) ? 1 : 0;
                Assert.True(CrossingCount(ways[i], ways[j]) == expected, $"{name}: {ways[i].From}->{ways[i].To} and {ways[j].From}->{ways[j].To} cross {CrossingCount(ways[i], ways[j])} times, expected {expected}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(CrowdedNames))]
    public void Ways_back_to_one_step_all_arrive_on_it_each_on_a_line_of_its_own_and_the_longer_the_higher(string name)
    {
        var cut = Draw(CrowdedView(name, reversed: false));
        var boxes = Boxes(cut).ToDictionary(b => b.Id);

        foreach (var group in Ways(cut).GroupBy(w => w.To))
        {
            var arrivals = group.OrderBy(w => int.Parse(w.From[1..], CultureInfo.InvariantCulture)).Select(w => w.End.Y).ToList();
            Assert.Equal(arrivals.Count, arrivals.Select(y => Math.Round(y, 2)).Distinct().Count());
            Assert.All(group, w => Assert.InRange(w.End.Y, boxes[group.Key].Y, boxes[group.Key].Bottom));
            Assert.Equal(arrivals.OrderDescending(), arrivals);
            var leaving = boxes[group.Key].Y + 17;
            Assert.All(arrivals, y => Assert.True(y > leaving + 2, "an arrival is clear of where a way back leaves the same step"));
        }
    }

    [Fact]
    public void Overlapping_ways_do_cross_which_the_other_sets_do_not()
    {
        var overlapping = Ways(Draw(ViewOf(4, "overlapping", 0, false)));

        Assert.Equal(1, CrossingCount(overlapping[0], overlapping[1]));
    }

    [Fact]
    public void Ways_back_to_the_same_step_arrive_one_above_another_the_longer_the_higher()
    {
        var ways = Ways(Draw(ViewOf(4, "same target", 0, false)));

        var arrivals = ways.OrderBy(w => w.From).Select(w => w.End.Y).ToList();
        Assert.Equal(arrivals.OrderDescending(), arrivals);
        Assert.Equal(3, arrivals.Distinct().Count());
    }

    [Fact]
    public void The_longer_of_two_nested_ways_runs_outside_the_shorter()
    {
        var ways = Ways(Draw(ViewOf(4, "nested", 0, false)));

        var shorter = ways.Single(w => w.From == "s2");
        var longer = ways.Single(w => w.From == "s3");
        Assert.True(longer.Corners.Max(p => p.X) > shorter.Corners.Max(p => p.X));
    }

    [Fact]
    public void A_loop_to_or_from_a_step_that_is_not_there_is_not_drawn()
    {
        var view = ViewOf(2, "one", 0, false) with { Loops = [new LoopView("s1", "s0", 2, 0), new LoopView("s1", "nowhere", 2, 0), new LoopView("nowhere", "s0", 2, 0)] };

        var cut = Draw(view);

        Assert.Single(cut.FindAll("g.loop"));
    }
}
