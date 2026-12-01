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
/// A mark outside a scene's bound for a thing that is not in the scene. <see cref="Key"/> is the thing's id, but
/// for the second proxy of one thing, and is the id of <see cref="Mark"/>.
/// </summary>
public sealed record Proxy(string Key, string Of, Mark Mark);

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

    /// <summary>The angle left clear at the left of a task's ring of parts, where its flow comes in and goes out.</summary>
    private const double FlowGap = 0.9;

    /// <summary>The clear distance between a bound and a proxy outside it.</summary>
    public const double ProxyGap = 90;

    /// <summary>The least distance between the centres of two proxies, for the names under them.</summary>
    private const double ProxyPitch = 170;
    private const double ProxyTurn = 0.3;
    private const double LabelRoom = 40;

    /// <summary>The least distance between the centres of two parts of a task's ring, for the names inside it.</summary>
    private const double RingPitch = 170;

    /// <summary>The room a task's ring leaves between its parts' names and the boards within it.</summary>
    private const double NameRoom = 110;

    /// <summary>The room kept between a scene's bound and the furthest lane of a link.</summary>
    private const double LanePad = 40;

    /// <summary>A part's name inside its ring, as wide as each of its letters and as high as a line of it.</summary>
    private const double LetterWide = 7.2;
    private const double LineHigh = 16;

    /// <summary>The clear angle kept each side of the finished tasks' share of the circle.</summary>
    private const double WedgeMargin = 0.35;

    private readonly Dictionary<string, Mark> _marks = [];
    private readonly List<Region> _regions = [];
    private readonly List<Proxy> _proxies = [];
    private readonly Dictionary<string, Proxy> _flowOut = [];
    private readonly HashSet<string> _ringed = [];
    private Dictionary<string, Route> _routes = [];

    private PlaneLayout()
    {
    }

    public static PlaneLayout Empty { get; } = new();

    public IReadOnlyList<Region> Regions => _regions;

    /// <summary>The thing whose inside this is a picture of; null at the top.</summary>
    public string? Scope => Bound?.Id;

    public Bound? Bound { get; private set; }

    public IReadOnlyCollection<Mark> Marks => _marks.Values;

    public IReadOnlyList<Proxy> Proxies => _proxies;

    /// <summary>The proxy of what holds the scene, where its flow comes from.</summary>
    public Proxy? FlowIn { get; private set; }

    /// <summary>The proxy of what holds a plan that the flow from one of its gates runs to.</summary>
    public Proxy? FlowOut(string gate) => _flowOut.GetValueOrDefault(gate);

    /// <summary>The proxy that stands for a thing outside the scene; null at the top and for a thing in the scene.</summary>
    public Proxy? ProxyFor(WorldView world, string id) =>
        Scope is { } scope && Outside(world, scope, id) is { } of ? _proxies.FirstOrDefault(p => p.Key == of) : null;

    /// <summary>The lane a link is drawn in; null for a link drawn straight from the one mark to the other.</summary>
    public Route? RouteOf(string link) => _routes.GetValueOrDefault(link);

    /// <summary>
    /// Where the name of a part of a task's ring stands, from the part's centre to the middle of the top of its
    /// words: inside the ring, clear of the part, so that nothing outside the ring runs through it. Null for any
    /// other mark, whose name is under it.
    /// </summary>
    public (double X, double Y)? NameAt(string id, string name)
    {
        if (!_ringed.Contains(id) || Find(id) is not { } mark)
        {
            return null;
        }

        var far = Math.Max(1, Math.Sqrt((mark.X * mark.X) + (mark.Y * mark.Y)));
        var (ux, uy) = (-mark.X / far, -mark.Y / far);
        var out_ = mark.R + PlaneLanes.Clear + (Math.Abs(ux) * name.Length * LetterWide / 2) + (Math.Abs(uy) * LineHigh / 2);
        return (Math.Round(ux * out_, 2), Math.Round((uy * out_) - (LineHigh / 2), 2));
    }

    /// <summary>How round the corners of a plan's bound are: as a plan's mark, to a limit.</summary>
    public static double Corner(Box box) => Math.Min(120, 0.15 * box.Width);

    /// <summary>A scene's bound and the proxies outside it with their names; the bounds at the top.</summary>
    public Box Picture
    {
        get
        {
            if (Bound is not { Box: var box })
            {
                return Bounds;
            }

            var (left, top, right, bottom) = (box.X, box.Y, box.X + box.Width, box.Y + box.Height);
            foreach (var mark in _proxies.Select(p => p.Mark))
            {
                (left, top) = (Math.Min(left, mark.X - mark.R - LabelRoom), Math.Min(top, mark.Y - mark.R));
                (right, bottom) = (Math.Max(right, mark.X + mark.R + LabelRoom), Math.Max(bottom, mark.Y + mark.R + LabelRoom));
            }

            return new Box(left, top, right - left, bottom - top);
        }
    }

    /// <summary>The whole picture, for the furthest the view may zoom out.</summary>
    public Box Bounds => Bound is not null && Picture is var box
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
            layout.Bound = layout.Scene(world, within);
            layout.PlaceProxies(world, within);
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
    private Bound Scene(WorldView world, WorldNode within)
    {
        var marks = _marks;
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
                if (rest.Count > 0 && flow.Count > 1)
                {
                    least += NameRoom;
                }

                var reach = Ring(flow, PartRadius, flow.Count > 1 ? RingPitch : PartPitch, FlowGap, Math.PI, least, alone: rest.Count == 0, marks);
                if (flow.Count > 1)
                {
                    _ringed.UnionWith(flow.Select(n => n.Id));
                    _routes = Lanes(world, [.. flow.Select(n => marks[n.Id])]);
                    reach = Math.Max(reach, _routes.Values.Select(r => r.Lane + LanePad - BoundPad).DefaultIfEmpty(0).Max());
                }

                return Round(within, reach);
            }

            default:
                return Round(within, Ring(inside, TaskRadius, TaskPitch + 40, 0, -Math.PI / 2, 0, alone: true, marks));
        }

        static Bound Round(WorldNode within, double reach)
        {
            var half = Math.Max(SmallestBound, Math.Ceiling(reach + BoundPad));
            return new Bound(within.Id, new Box(-half, -half, 2 * half, 2 * half), Square: false);
        }
    }

    /// <summary>The lanes of the send-backs and reviews between two parts of a ring, an end inside a part being the part's.</summary>
    private static Dictionary<string, Route> Lanes(WorldView world, List<Mark> ring)
    {
        var places = ring.Select((mark, place) => (mark.Id, place)).ToDictionary(p => p.Id, p => p.place, StringComparer.Ordinal);
        var links = new List<(string Id, int From, int To)>();
        foreach (var link in world.Links.Where(l => PlaneLanes.InLanes(l.Kind)))
        {
            if (Place(link.From) is { } from && Place(link.To) is { } to && from != to)
            {
                links.Add((link.Id, from, to));
            }
        }

        // A part that holds something has a ring of it drawn about its mark.
        return PlaneLanes.Of(ring, [.. ring.Select(m => (world.Children(m.Id).Any(), PlaneLanes.Signs(world.Find(m.Id)!, m.R).ToList()))], links);

        int? Place(string id)
        {
            for (var steps = 0; steps <= world.Nodes.Count && world.Find(id) is { } node; steps++)
            {
                if (places.TryGetValue(id, out var place))
                {
                    return place;
                }

                if (node.Parent is not { } parent)
                {
                    break;
                }

                id = parent;
            }

            return null;
        }
    }

    /// <summary>A part of a task that is a step of its flow, or its merge, as against a board or the like.</summary>
    public static bool IsFlow(WorldNode node) => node.Kind is NodeKind.Agent or NodeKind.Check or NodeKind.Gate or NodeKind.Merge;

    /// <summary>
    /// Marks in order clockwise round a ring about (0, 0), with <paramref name="gap"/> of the circle left clear about
    /// the angle <paramref name="from"/>, and how far the furthest reaches. One <paramref name="alone"/> stands at the
    /// centre, and one that is not stands in the gap.
    /// </summary>
    private static double Ring(List<WorldNode> nodes, double r, double pitch, double gap, double from, double least, bool alone, Dictionary<string, Mark> marks)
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
            var (x, y) = Polar(radius, nodes.Count == 1 ? from : from + (gap / 2) + (around * (i + (gap > 0 ? 0.5 : 0)) / nodes.Count));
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
        var half = Math.Max(halfWide, halfHigh) + CornerRoom;
        return new Bound(plan.Id, new Box(-half, -half, 2 * half, 2 * half), Square: true);
    }

    /// <summary>The room a plan's square keeps about its steps so that none reaches into a rounded corner.</summary>
    private const double CornerRoom = 40;

    /// <summary>
    /// The thing that stands for <paramref name="id"/> outside a scene: itself where it holds the scene, else the
    /// thing that holds it beside the scene's own line, and a repository's Desk for the repository. Null for a
    /// thing in the scene.
    /// </summary>
    private static string? Outside(WorldView world, string scope, string id)
    {
        var line = new HashSet<string>(StringComparer.Ordinal);
        for (var at = world.Find(scope); at is not null && line.Add(at.Id); at = at.Parent is { } parent ? world.Find(parent) : null)
        {
        }

        var node = world.Find(id);
        for (var steps = 0; node is not null && !line.Contains(node.Id) && steps <= world.Nodes.Count; steps++)
        {
            if (node.Parent is not { } parent || world.Find(parent) is not { } holder)
            {
                break;
            }

            if (holder.Id == scope)
            {
                return null;
            }

            if (line.Contains(holder.Id))
            {
                break;
            }

            node = holder;
        }

        return node is null || node.Id == scope ? null
            : node.Kind == NodeKind.Repository && world.Find(WorldView.DeskNodeId(node.Id)) is { } desk ? desk.Id
            : node.Id;
    }

    /// <summary>The mark of the scene that is a thing or holds it.</summary>
    private Mark? Stand(WorldView world, string id)
    {
        for (var steps = 0; steps <= world.Nodes.Count && world.Find(id) is { } node; steps++)
        {
            if (Find(id) is { } mark)
            {
                return mark;
            }

            if (node.Parent is not { } parent)
            {
                break;
            }

            id = parent;
        }

        return null;
    }

    /// <summary>
    /// The proxies of a scene. What holds it stands at the left where the scene has flow. For a plan's gate it stands
    /// again at the right, and for a gate with a step to its right, beneath the gate. The outside end of each link
    /// stands straight out from its end in the scene, turned aside, and then further out, until it is clear of
    /// the others and of the scene's name over the bound.
    /// </summary>
    private void PlaceProxies(WorldView world, WorldNode within)
    {
        var box = Bound!.Box;
        var inside = world.Children(within.Id).ToList();
        var flows = within.Kind == NodeKind.Plan ? inside.Any(n => n.Kind == NodeKind.PlanStep) : within.Kind == NodeKind.Task && inside.Any(IsFlow);
        if (flows && within.Parent is { } parent && Outside(world, within.Id, parent) is { } holder)
        {
            var away = (box.Width / 2) + ProxyGap + PartRadius;
            FlowIn = new Proxy(holder, holder, new Mark(holder, box.CentreX - away, box.CentreY, PartRadius));
            _proxies.Add(FlowIn);
            var steps = within.Kind == NodeKind.Plan ? inside.Where(n => n.Kind == NodeKind.PlanStep).Select(n => Find(n.Id)).OfType<Mark>().ToList() : [];
            foreach (var gate in inside.Where(n => within.Kind == NodeKind.Plan && n.Kind == NodeKind.PlanStep && n.Marks.Contains("gate")))
            {
                if (Find(gate.Id) is not { } at)
                {
                    continue;
                }

                var beside = steps.Any(other => other.X > at.X && Math.Abs(other.Y - at.Y) < 2 * at.R);
                var key = beside ? $"{holder}@out:{gate.Id}" : $"{holder}@out";
                if (_proxies.FirstOrDefault(p => p.Key == key) is not { } proxy)
                {
                    var place = beside
                        ? new Mark(key, at.X, box.Y + box.Height + ProxyGap + PartRadius, PartRadius)
                        : new Mark(key, box.CentreX + away, box.CentreY, PartRadius);

                    // Two gates of one column: the second's stands beside the first's, off the first's line.
                    while (_proxies.Any(p => Math.Abs(p.Mark.X - place.X) < ProxyPitch && Math.Abs(p.Mark.Y - place.Y) < ProxyPitch))
                    {
                        place = place with { X = place.X + ProxyPitch };
                    }

                    proxy = new Proxy(key, holder, place);
                    _proxies.Add(proxy);
                }

                _flowOut[gate.Id] = proxy;
            }
        }

        foreach (var link in world.Links)
        {
            var (from, to) = (Stand(world, link.From), Stand(world, link.To));
            if ((from is null) == (to is null) || Outside(world, within.Id, from is null ? link.From : link.To) is not { } of || _proxies.Any(p => p.Key == of))
            {
                continue;
            }

            var source = (from ?? to)!;
            var (dx, dy) = (source.X - box.CentreX, source.Y - box.CentreY);
            var straight = Math.Abs(dx) + Math.Abs(dy) < 1 ? Math.PI / 4 : Math.Atan2(dy, dx);
            // Where a whole turn about the bound is taken, the next stands further out.
            var turns = (int)(2 * Math.PI / ProxyTurn);
            for (var attempt = 0; attempt < turns * (world.Links.Count + 1); attempt++)
            {
                var (turn, further) = (attempt % turns, attempt / turns * ProxyPitch);
                var angle = straight + (ProxyTurn * ((turn + 1) / 2) * (turn % 2 == 0 ? -1 : 1));
                var (ux, uy) = (Math.Cos(angle), Math.Sin(angle));
                var reach = Bound.Square
                    ? Math.Min(Math.Abs(ux) < 1e-9 ? double.MaxValue : box.Width / 2 / Math.Abs(ux), Math.Abs(uy) < 1e-9 ? double.MaxValue : box.Height / 2 / Math.Abs(uy))
                    : box.Width / 2;
                var far = reach + ProxyGap + PartRadius + further;
                var (x, y) = (Math.Round(box.CentreX + (ux * far), 2), Math.Round(box.CentreY + (uy * far), 2));
                var underName = y - PartRadius < box.Y && Math.Abs(x - box.CentreX) < (box.Width / 2) + PartRadius;
                if (!underName && _proxies.All(p => Math.Sqrt(Math.Pow(p.Mark.X - x, 2) + Math.Pow(p.Mark.Y - y, 2)) >= ProxyPitch))
                {
                    _proxies.Add(new Proxy(of, of, new Mark(of, x, y, PartRadius)));
                    break;
                }
            }
        }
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
