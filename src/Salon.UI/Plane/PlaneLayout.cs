using Salon.Core;

namespace Salon.UI.Plane;

/// <summary>A rectangle of the plane, in the plane's own units.</summary>
public readonly record struct Box(double X, double Y, double Width, double Height)
{
    public double CentreX => X + (Width / 2);

    public double CentreY => Y + (Height / 2);

    public bool Holds(double x, double y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
}

/// <summary>
/// Where a node is drawn: a circle. One that is <see cref="Over"/> is drawn above the picture and may cover
/// its neighbours.
/// </summary>
public sealed record Mark(string Id, double X, double Y, double R, bool Over = false);

/// <summary>
/// A repository's cell, drawn as the circle that fits it and holds every mark of the repository, and its mark
/// for the finished tasks that have none of their own.
/// </summary>
public sealed record Region(string Repository, Box Box, Mark? Earlier, int EarlierCount);

/// <summary>
/// Where everything in a world is drawn on the plane: each repository a tree about its centre, as large as what
/// is in it. Worked out, never simulated: the same world with the same things opened is always drawn the same.
/// </summary>
public sealed class PlaneLayout
{
    public const double RegionGap = 200;
    public const int RegionsAcross = 4;
    public const int FinishedShown = 20;
    public const double CentreRadius = 100;
    public const double TaskRadius = 80;
    public const double FinishedRadius = 28;
    public const double PartRadius = 38;
    public const double AttemptRadius = 20;
    public const double FirstRing = 380;
    public const double RingStep = 240;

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
    private const double FanReach = 260;
    private const double WidestFan = 2.6;
    private const double AttemptReach = 110;

    /// <summary>The clear angle kept each side of the finished tasks' share of the circle.</summary>
    private const double WedgeMargin = 0.35;

    private readonly Dictionary<string, Mark> _marks = [];
    private readonly List<Region> _regions = [];

    private PlaneLayout()
    {
    }

    public static PlaneLayout Empty { get; } = new();

    public IReadOnlyList<Region> Regions => _regions;

    public IReadOnlyCollection<Mark> Marks => _marks.Values;

    /// <summary>The whole picture, for the furthest the view may zoom out.</summary>
    public Box Bounds => _regions.Count == 0
        ? new Box(0, 0, SmallestRegion, SmallestRegion)
        : new Box(0, -NameHeader, _regions.Max(r => r.Box.X + r.Box.Width), NameHeader + _regions.Max(r => r.Box.Y + r.Box.Height));

    /// <summary>
    /// Null for a node that has no place of its own: a finished task behind "earlier", a part of a task that is
    /// not opened, an attempt of an agent that is not.
    /// </summary>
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

    /// <param name="opened">Whether a task's parts, or an agent's attempts, are to be drawn. None are when not given.</param>
    public static PlaneLayout Of(WorldView world, Func<string, bool>? opened = null)
    {
        opened ??= _ => false;
        var layout = new PlaneLayout();
        var (x, y, rowHeight, index) = (0d, 0d, 0d, 0);
        foreach (var repository in world.Children(null).Where(n => n.Kind == NodeKind.Repository))
        {
            if (index > 0 && index % RegionsAcross == 0)
            {
                (x, y, rowHeight) = (0, y + rowHeight + RegionGap, 0);
            }

            var local = Place(world, repository, opened);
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

    /// <summary>One repository, drawn about (0, 0).</summary>
    private sealed record Local(List<Mark> Marks, Mark? Earlier, int EarlierCount, double Half);

    /// <summary>
    /// A share of the circle that one opened task and its parts have to themselves. <see cref="Index"/> is the
    /// task's place among the live ones, or -1 for a finished task.
    /// </summary>
    private sealed record Cone(WorldNode Task, int Index, List<Mark> Marks, double Width);

    private static Local Place(WorldView world, WorldNode repository, Func<string, bool> opened)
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

        // The world gives the newest first; the oldest live task comes first round the circle.
        var tasks = inside.Where(n => n.Kind == NodeKind.Task).ToList();
        var live = tasks.Where(t => t.Live).Reverse().ToList();
        var finished = tasks.Where(t => !t.Live)
            .OrderByDescending(t => t.ChangedAt ?? DateTimeOffset.MinValue).ThenBy(t => t.Id, StringComparer.Ordinal)
            .ToList();
        var shown = finished.Take(FinishedShown).ToList();
        var earlierCount = finished.Count - shown.Count;
        var small = shown.Where(t => !opened(t.Id)).ToList();
        var smallCount = small.Count + (earlierCount > 0 ? 1 : 0);

        // Which ring a live task stands on, and how far round it, is settled as if none were opened, so that
        // opening one changes no other's ring.
        var whole = Rings(live.Count, (2 * Math.PI) - Wedge(smallCount, FirstRing), FirstRing);
        var stands = new List<(int Ring, double Along)>();
        for (var ring = 0; ring < whole.Count; ring++)
        {
            stands.AddRange(Enumerable.Range(0, whole[ring]).Select(place => (ring, (place + 0.5) / whole[ring])));
        }

        // An opened task has a share of the circle to itself, and the rest close up. When that leaves a ring
        // too tight for the tasks on it, every ring stands further out.
        var first = FirstRing;
        List<Cone> cones;
        double wedge, free;
        for (var tries = 0; ; tries++)
        {
            cones = [];
            for (var i = 0; i < live.Count; i++)
            {
                if (opened(live[i].Id))
                {
                    cones.Add(Fan(world, live[i], i, first, opened));
                }
            }

            cones.AddRange(shown.Where(t => opened(t.Id)).Select(task => Fan(world, task, -1, first, opened)));
            wedge = Wedge(smallCount, first);
            free = (2 * Math.PI) - wedge - cones.Sum(c => c.Width);
            var radius = first;
            var fits = free >= 0 && Enumerable.Range(0, live.Count)
                .Where(i => !opened(live[i].Id))
                .All(i => free * (radius + (stands[i].Ring * RingStep)) / whole[stands[i].Ring] >= TaskPitch - 0.001);
            if (fits || cones.Count == 0 || tries == 40)
            {
                free = Math.Max(free, 0.01);
                break;
            }

            first *= 1.15;
        }

        // The finished tasks' share is at the bottom; the rest of the circle is gone round from its far edge.
        // An opened task's share is where the task stood closed; a finished one's is beside the finished tasks.
        var start = (Math.PI / 2) + (wedge / 2);
        var blocks = cones.Select(c => (At: free * (c.Index < 0 ? 1 : stands[c.Index].Along), Cone: c)).OrderBy(b => b.At).ToList();

        double Angle(double along) => start + along + blocks.Where(b => b.At <= along).Sum(b => b.Cone.Width);

        var passed = 0d;
        foreach (var (at, cone) in blocks)
        {
            var angle = start + at + passed + (cone.Width / 2);
            passed += cone.Width;
            marks.AddRange(cone.Marks.Select(m => Turned(m, angle)));
        }

        for (var i = 0; i < live.Count; i++)
        {
            if (!opened(live[i].Id))
            {
                var (x, y) = Polar(first + (stands[i].Ring * RingStep), Angle(free * stands[i].Along));
                marks.Add(new Mark(live[i].Id, x, y, TaskRadius));
            }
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
                    if (placed < small.Count)
                    {
                        marks.Add(new Mark(small[placed].Id, x, y, FinishedRadius));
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

    /// <summary>
    /// An opened task standing at (<paramref name="first"/>, 0) with its parts fanned out beyond it, and the
    /// angle about the centre that holds them all with room for a neighbour at either edge.
    /// </summary>
    private static Cone Fan(WorldView world, WorldNode task, int index, double first, Func<string, bool> opened)
    {
        var marks = new List<Mark> { new(task.Id, first, 0, TaskRadius) };
        var parts = world.Children(task.Id).ToList();
        var reach = Math.Max(FanReach, PartPitch * (parts.Count - 1) / WidestFan);
        var step = PartPitch / reach;
        for (var i = 0; i < parts.Count; i++)
        {
            var bearing = (i - ((parts.Count - 1) / 2d)) * step;
            var (px, py) = (first + (reach * Math.Cos(bearing)), reach * Math.Sin(bearing));
            marks.Add(new Mark(parts[i].Id, px, py, PartRadius));
            if (!opened(parts[i].Id))
            {
                continue;
            }

            var attempts = world.Children(parts[i].Id).ToList();
            var turn = attempts.Count > 1 ? Math.Min(0.58, 1.75 / (attempts.Count - 1)) : 0;
            for (var a = 0; a < attempts.Count; a++)
            {
                var way = bearing + ((a - ((attempts.Count - 1) / 2d)) * turn);
                marks.Add(new Mark(attempts[a].Id, px + (AttemptReach * Math.Cos(way)), py + (AttemptReach * Math.Sin(way)), AttemptRadius, Over: true));
            }
        }

        var half = marks.Max(m =>
        {
            var far = Math.Sqrt((m.X * m.X) + (m.Y * m.Y));
            return Math.Abs(Math.Atan2(m.Y, m.X)) + Math.Asin(Math.Min(1, m.R / far));
        });
        return new Cone(task, index, marks, 2 * (half + Math.Asin(Math.Min(1, (TaskRadius + 20) / first))));
    }

    private static Mark Turned(Mark mark, double angle)
    {
        var (cos, sin) = (Math.Cos(angle), Math.Sin(angle));
        return mark with { X = Math.Round((mark.X * cos) - (mark.Y * sin), 2), Y = Math.Round((mark.X * sin) + (mark.Y * cos), 2) };
    }

    private static (double X, double Y) Polar(double radius, double angle) =>
        (Math.Round(radius * Math.Cos(angle), 2), Math.Round(radius * Math.Sin(angle), 2));
}
