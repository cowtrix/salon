using Salon.Core;

namespace Salon.UI.Plane;

/// <summary>A rectangle of the plane, in the plane's own units.</summary>
public readonly record struct Box(double X, double Y, double Width, double Height)
{
    public double CentreX => X + (Width / 2);

    public double CentreY => Y + (Height / 2);

    public bool Holds(double x, double y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
}

/// <summary>Where a node is drawn: a circle, or for a plan the square about it.</summary>
public sealed record Mark(string Id, double X, double Y, double R);

/// <summary>The outline of a scene: the thing whose inside is drawn, as a circle within the box or, for a plan, the box itself.</summary>
public sealed record Bound(string Id, Box Box, bool Square);

/// <summary>
/// A repository's cell, drawn as the circle that fits it and holds every mark of the repository, and its mark
/// for the finished tasks that have none of their own.
/// </summary>
public sealed record Region(string Repository, Box Box, Mark? Earlier, int EarlierCount);

/// <summary>
/// Where a scene of a world is drawn on the plane. With no scope it is the top: each repository a tree about its
/// centre, as large as what is in it. With a scope it is the inside of that one thing, within its bound, and nothing
/// else. Worked out, never simulated: the same world and the same scope are always drawn the same.
/// </summary>
public sealed class PlaneLayout
{
    public const double RegionGap = 200;
    public const int RegionsAcross = 4;
    public const int FinishedShown = 20;
    public const int EndedPlansShown = 6;
    public const double CentreRadius = 100;
    public const double TaskRadius = 80;
    public const double FinishedRadius = 28;
    public const double PartRadius = 38;
    public const double FirstRing = 380;
    public const double RingStep = 240;

    /// <summary>The room kept between a scene's bound and the edge of the picture.</summary>
    public const double BoundMargin = 150;

    /// <summary>The room kept above the top row of regions, for the names written over their circles.</summary>
    public const double NameHeader = 100;

    private const double SmallestRegion = 1200;
    private const double RegionMargin = 200;
    private const double BoardRing = 190;
    private const double BoardRadius = 26;
    private const double RestRadius = 34;

    /// <summary>The least distance between the centres of two tasks on one ring.</summary>
    private const double TaskPitch = (2 * TaskRadius) + 60;
    private const double FinishedPitch = (2 * FinishedRadius) + 20;
    private const double FinishedArcStep = 80;
    private const double PartPitch = (2 * PartRadius) + 70;
    private const double ColumnPitch = (2 * TaskRadius) + 150;
    private const double RowPitch = (2 * TaskRadius) + 110;
    private const double WidestBand = 2200;
    private const double SmallestBound = 300;

    /// <summary>The room a scene keeps between its outermost marks and its bound, for the words under them.</summary>
    private const double BoundPad = 110;

    /// <summary>The angle left clear at the top of a task's ring of parts, where its flow comes in and goes out.</summary>
    private const double FlowGap = 0.9;

    /// <summary>The clear angle kept each side of the finished tasks' share of the circle.</summary>
    private const double WedgeMargin = 0.35;

    private readonly Dictionary<string, Mark> _marks = [];
    private readonly List<Region> _regions = [];

    private PlaneLayout()
    {
    }

    public static PlaneLayout Empty { get; } = new();

    public IReadOnlyList<Region> Regions => _regions;

    /// <summary>The thing whose inside this is a picture of; null at the top.</summary>
    public string? Scope => Bound?.Id;

    public Bound? Bound { get; private set; }

    public IReadOnlyCollection<Mark> Marks => _marks.Values;

    /// <summary>The whole picture, for the furthest the view may zoom out.</summary>
    public Box Bounds => Bound is { Box: var box }
        ? new Box(box.X - BoundMargin, box.Y - BoundMargin - NameHeader, box.Width + (2 * BoundMargin), box.Height + (2 * BoundMargin) + NameHeader)
        : _regions.Count == 0
        ? new Box(0, 0, SmallestRegion, SmallestRegion)
        : new Box(0, -NameHeader, _regions.Max(r => r.Box.X + r.Box.Width), NameHeader + _regions.Max(r => r.Box.Y + r.Box.Height));

    /// <summary>Null for a node that is not in the scene, and for a finished task behind "earlier".</summary>
    public Mark? Find(string id) => _marks.GetValueOrDefault(id);

    public Region? RegionOf(string repository) => _regions.FirstOrDefault(r => r.Repository == repository);

    /// <summary>The region a point of the plane is in, or the nearest when it is in none.</summary>
    public Region? RegionAt(double x, double y) =>
        _regions.FirstOrDefault(r => r.Box.Holds(x, y)) ?? _regions.MinBy(r => Math.Pow(r.Box.CentreX - x, 2) + Math.Pow(r.Box.CentreY - y, 2));

    /// <summary>The rectangle that holds a node's mark and those of everything inside it, with room about it.</summary>
    public Box? Reach(WorldView world, string id, double margin = 200)
    {
        var (left, top, right, bottom) = (double.MaxValue, double.MaxValue, double.MinValue, double.MinValue);
        var pending = new Stack<string>([id]);
        while (pending.TryPop(out var next))
        {
            if (Find(next) is { } mark)
            {
                (left, top) = (Math.Min(left, mark.X - mark.R), Math.Min(top, mark.Y - mark.R));
                (right, bottom) = (Math.Max(right, mark.X + mark.R), Math.Max(bottom, mark.Y + mark.R));
            }

            foreach (var child in world.Children(next))
            {
                pending.Push(child.Id);
            }
        }

        return left > right ? null : new Box(left - margin, top - margin, right - left + (2 * margin), bottom - top + (2 * margin));
    }

    /// <param name="scope">The thing whose inside is to be drawn. The top is drawn when not given, when it holds nothing, and when it is no plan, plan step or task.</param>
    public static PlaneLayout Of(WorldView world, string? scope = null)
    {
        var layout = new PlaneLayout();
        if (scope is not null && world.Find(scope) is { Kind: NodeKind.Plan or NodeKind.PlanStep or NodeKind.Task } within && world.Children(scope).Any())
        {
            layout.Bound = Scene(world, within, layout._marks);
            return layout;
        }

        var (x, y, rowHeight, index) = (0d, 0d, 0d, 0);
        foreach (var repository in world.Children(null).Where(n => n.Kind == NodeKind.Repository))
        {
            if (index > 0 && index % RegionsAcross == 0)
            {
                (x, y, rowHeight) = (0, y + rowHeight + RegionGap, 0);
            }

            var local = Place(world, repository);
            var size = 2 * local.Half;
            var (cx, cy) = (x + local.Half, y + local.Half);
            foreach (var mark in local.Marks)
            {
                layout._marks[mark.Id] = Moved(mark, cx, cy);
            }

            layout._regions.Add(new Region(repository.Id, new Box(x, y, size, size), local.Earlier is null ? null : Moved(local.Earlier, cx, cy), local.EarlierCount));
            (x, rowHeight) = (x + size + RegionGap, Math.Max(rowHeight, size));
            index++;
        }

        return layout;

        static Mark Moved(Mark mark, double dx, double dy) => mark with { X = Math.Round(mark.X + dx, 2), Y = Math.Round(mark.Y + dy, 2) };
    }

    /// <summary>The inside of one thing, drawn about (0, 0), and the bound that holds it.</summary>
    private static Bound Scene(WorldView world, WorldNode within, Dictionary<string, Mark> marks)
    {
        var inside = world.Children(within.Id).ToList();
        switch (within.Kind)
        {
            case NodeKind.Plan:
                return PlanScene(world, within, inside, marks);
            case NodeKind.Task:
            {
                var flow = inside.Where(IsFlow).ToList();
                var rest = inside.Except(flow).ToList();
                for (var i = 0; i < rest.Count; i++)
                {
                    marks[rest[i].Id] = new Mark(rest[i].Id, Math.Round((i - ((rest.Count - 1) / 2d)) * ((2 * BoardRadius) + 50), 2), 0, BoardRadius);
                }

                var least = rest.Count == 0 ? 0 : ((rest.Count - 1) * (BoardRadius + 25)) + BoardRadius + PartRadius + 60;
                return Round(within, Ring(flow, PartRadius, PartPitch, FlowGap, least, alone: rest.Count == 0, marks));
            }

            default:
                return Round(within, Ring(inside, TaskRadius, TaskPitch + 40, 0, 0, alone: true, marks));
        }

        static Bound Round(WorldNode within, double reach)
        {
            var half = Math.Max(SmallestBound, Math.Ceiling(reach + BoundPad));
            return new Bound(within.Id, new Box(-half, -half, 2 * half, 2 * half), Square: false);
        }
    }

    /// <summary>A part of a task that is a step of its flow, or its merge, as against a board or the like.</summary>
    public static bool IsFlow(WorldNode node) => node.Kind is NodeKind.Agent or NodeKind.Check or NodeKind.Gate or NodeKind.Merge;

    /// <summary>
    /// Marks in order clockwise round a ring about (0, 0), with <paramref name="gap"/> of the circle left clear at the
    /// top, and how far the furthest reaches. One <paramref name="alone"/> stands at the centre.
    /// </summary>
    private static double Ring(List<WorldNode> nodes, double r, double pitch, double gap, double least, bool alone, Dictionary<string, Mark> marks)
    {
        if (nodes.Count == 0)
        {
            return least;
        }

        if (nodes.Count == 1 && alone)
        {
            marks[nodes[0].Id] = new Mark(nodes[0].Id, 0, 0, r);
            return r;
        }

        var around = (2 * Math.PI) - gap;
        var radius = Math.Max(Math.Max(least, pitch * 1.1), pitch * nodes.Count / around);
        for (var i = 0; i < nodes.Count; i++)
        {
            var (x, y) = Polar(radius, (-Math.PI / 2) + (gap / 2) + (around * (i + (gap > 0 ? 0.5 : 0)) / nodes.Count));
            marks[nodes[i].Id] = new Mark(nodes[i].Id, x, y, r);
        }

        return radius + r;
    }

    /// <summary>
    /// A plan's steps in columns by what they come after, a step with nothing before it in the first, and a gate
    /// last in its column. More columns than fit a band go on in a band beneath, as lines of text do.
    /// </summary>
    private static Bound PlanScene(WorldView world, WorldNode plan, List<WorldNode> inside, Dictionary<string, Mark> marks)
    {
        var steps = inside.Where(n => n.Kind == NodeKind.PlanStep).ToList();
        var ids = steps.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        var before = world.Links.Where(l => l.Kind == LinkKind.ComesBefore && ids.Contains(l.From) && ids.Contains(l.To)).ToLookup(l => l.To, l => l.From);
        var depth = steps.ToDictionary(s => s.Id, _ => 0, StringComparer.Ordinal);

        // As many passes as there are steps: a circle, which a plan may not have, then ends too.
        for (var pass = 1; pass < steps.Count; pass++)
        {
            foreach (var step in steps)
            {
                depth[step.Id] = Math.Min(steps.Count - 1, before[step.Id].Select(b => depth[b] + 1).DefaultIfEmpty(0).Max());
            }
        }

        var columns = steps.GroupBy(s => depth[s.Id]).OrderBy(g => g.Key)
            .Select(g => g.OrderBy(s => s.Marks.Contains("gate")).ToList()).ToList();
        var tallest = columns.Count == 0 ? 1 : columns.Max(c => c.Count);
        var across = columns.Count;
        if (columns.Count * ColumnPitch > WidestBand)
        {
            across = Enumerable.Range(1, columns.Count)
                .First(k => k * ColumnPitch >= Math.Ceiling((double)columns.Count / k) * tallest * RowPitch || k == columns.Count);
        }

        var bands = Math.Max(1, (int)Math.Ceiling((double)columns.Count / Math.Max(1, across)));
        var bandHeight = tallest * RowPitch;
        for (var c = 0; c < columns.Count; c++)
        {
            var x = ((c % across) - ((Math.Min(across, columns.Count) - 1) / 2d)) * ColumnPitch;
            var top = ((c / across) - ((bands - 1) / 2d)) * bandHeight;
            for (var row = 0; row < columns[c].Count; row++)
            {
                var y = top + ((row - ((columns[c].Count - 1) / 2d)) * RowPitch);
                marks[columns[c][row].Id] = new Mark(columns[c][row].Id, Math.Round(x, 2), Math.Round(y, 2), TaskRadius);
            }
        }

        // Anything else a plan holds stands in a row beneath its steps.
        var rest = inside.Except(steps).ToList();
        var low = (bands * bandHeight / 2) + PartRadius;
        for (var i = 0; i < rest.Count; i++)
        {
            marks[rest[i].Id] = new Mark(rest[i].Id, Math.Round((i - ((rest.Count - 1) / 2d)) * PartPitch, 2), Math.Round(low, 2), PartRadius);
        }

        var halfWide = Math.Max(Math.Max(1, Math.Min(across, columns.Count)) * ColumnPitch / 2, (rest.Count * PartPitch / 2) + BoundPad);
        var halfHigh = (bands * bandHeight / 2) + (rest.Count > 0 ? PartPitch : 0);
        return new Bound(plan.Id, new Box(-halfWide, -halfHigh, 2 * halfWide, 2 * halfHigh), Square: true);
    }

    /// <summary>One repository, drawn about (0, 0).</summary>
    private sealed record Local(List<Mark> Marks, Mark? Earlier, int EarlierCount, double Half);

    private static Local Place(WorldView world, WorldNode repository)
    {
        var inside = world.Children(repository.Id).ToList();
        var marks = new List<Mark> { new(repository.Id, 0, 0, CentreRadius) };
        marks.AddRange(inside.Where(n => n.Kind == NodeKind.Desk).Select(desk => new Mark(desk.Id, 0, 0, CentreRadius)));

        var boards = inside.Where(n => n.Kind == NodeKind.Board).ToList();
        for (var i = 0; i < boards.Count; i++)
        {
            var (x, y) = Polar(BoardRing, (-Math.PI / 2) + (i * 2 * Math.PI / Math.Max(boards.Count, 6)));
            marks.Add(new Mark(boards[i].Id, x, y, BoardRadius));
        }

        // A plan sits inside the Desk. One that runs takes a place on a ring as a live task does; of those that have ended only the last few are drawn, small, before the finished tasks. The list has them all.
        var plans = inside.Where(n => n.Kind == NodeKind.Desk).SelectMany(desk => world.Children(desk.Id)).Where(n => n.Kind == NodeKind.Plan).ToList();
        // A plan that has ended with a task of it still live stands with those that run, so that the task can be reached.
        var running = plans.Where(p => p.Live || world.Children(p.Id).SelectMany(step => world.Children(step.Id)).Any(n => n is { Kind: NodeKind.Task, Live: true })).ToList();
        var ended = plans.Except(running).OrderBy(p => Addresses.Parse(p.Address)?.Number ?? 0).TakeLast(EndedPlansShown).ToList();

        // The world gives the newest first; the oldest live task comes first round the circle, after the plans.
        var tasks = inside.Where(n => n.Kind == NodeKind.Task).ToList();
        List<WorldNode> live = [.. running, .. tasks.Where(t => t.Live).Reverse()];
        var finished = tasks.Where(t => !t.Live)
            .OrderByDescending(t => t.ChangedAt ?? DateTimeOffset.MinValue).ThenBy(t => t.Id, StringComparer.Ordinal)
            .ToList();
        List<WorldNode> shown = [.. ended, .. finished.Take(FinishedShown)];
        var earlierCount = finished.Count - (shown.Count - ended.Count);
        var smallCount = shown.Count + (earlierCount > 0 ? 1 : 0);

        var first = FirstRing;
        var wedge = Wedge(smallCount, first);
        var free = (2 * Math.PI) - wedge;
        var whole = Rings(live.Count, free, first);
        var start = (Math.PI / 2) + (wedge / 2);
        var ringOf = 0;
        var inRing = 0;
        for (var i = 0; i < live.Count; i++)
        {
            while (inRing == whole[ringOf])
            {
                (ringOf, inRing) = (ringOf + 1, 0);
            }

            var (x, y) = Polar(first + (ringOf * RingStep), start + (free * (inRing + 0.5) / whole[ringOf]));
            marks.Add(new Mark(live[i].Id, x, y, TaskRadius));
            inRing++;
        }

        Mark? earlier = null;
        if (smallCount > 0)
        {
            var inner = WedgeInner(smallCount, first);
            var from = (Math.PI / 2) - (wedge / 2) + WedgeMargin;
            var arcs = WedgeArcs(smallCount);
            var placed = 0;
            for (var arc = 0; arc < arcs && placed < smallCount; arc++)
            {
                var radius = WedgeRadius(first, arc);
                var holds = Math.Min(smallCount - placed, Math.Max(1, (int)Math.Floor(inner * radius / FinishedPitch)));
                for (var place = 0; place < holds; place++, placed++)
                {
                    var (x, y) = Polar(radius, from + (inner * (place + 0.5) / holds));
                    if (placed < shown.Count)
                    {
                        marks.Add(new Mark(shown[placed].Id, x, y, FinishedRadius));
                    }
                    else
                    {
                        earlier = new Mark($"{repository.Id}/@earlier", x, y, RestRadius);
                    }
                }
            }
        }

        var extent = marks.Append(earlier).OfType<Mark>().Max(m => Math.Sqrt((m.X * m.X) + (m.Y * m.Y)) + m.R);

        return new Local(marks, earlier, earlierCount, Math.Max(SmallestRegion / 2, Math.Ceiling(extent + RegionMargin)));
    }

    /// <summary>How many live tasks stand on each ring, the oldest innermost: as few rings as hold them, filled evenly.</summary>
    private static List<int> Rings(int count, double free, double first)
    {
        var holds = new List<int>();
        for (var total = 0; total < count;)
        {
            var room = Math.Max(holds.Count == 0 ? 1 : 0, (int)Math.Floor(free * (first + (holds.Count * RingStep)) / TaskPitch));
            holds.Add(room);
            total += room;
        }

        var all = holds.Sum();
        var left = count;
        for (var ring = 0; ring < holds.Count; ring++)
        {
            var take = Math.Min(left, Math.Min(holds[ring], (int)Math.Ceiling((double)count * holds[ring] / all)));
            holds[ring] = take;
            left -= take;
        }

        return holds;
    }

    /// <summary>The whole angle of the finished tasks' share, with the clear angle at each side; nothing when there are none.</summary>
    private static double Wedge(int count, double first) => count == 0 ? 0 : WedgeInner(count, first) + (2 * WedgeMargin);

    private static int WedgeArcs(int count) => count <= 4 ? 1 : count <= 10 ? 2 : 3;

    private static double WedgeRadius(double first, int arc) => first - 20 + (arc * FinishedArcStep);

    /// <summary>The angle the finished tasks' marks are spread over: enough for all of them on their arcs.</summary>
    private static double WedgeInner(int count, double first)
    {
        var arcs = WedgeArcs(count);
        var length = Enumerable.Range(0, arcs).Sum(arc => WedgeRadius(first, arc));
        return Math.Max(0.25, FinishedPitch * (count + arcs) / length);
    }

    private static (double X, double Y) Polar(double radius, double angle) =>
        (Math.Round(radius * Math.Cos(angle), 2), Math.Round(radius * Math.Sin(angle), 2));
}
