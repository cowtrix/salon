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

    /// <summary>A step of a task's flow in the task's scene: large enough for its name inside it.</summary>
    public const double StepRadius = 68;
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
    private const double SmallestBound = 300;

    /// <summary>The room a scene keeps between its outermost marks and its bound, for the words under them.</summary>
    private const double BoundPad = 110;

    /// <summary>The angle left clear at the left of a task's ring of parts, where its flow comes in and goes out.</summary>
    private const double FlowGap = 0.9;

    /// <summary>The clear distance between a bound and a proxy outside it.</summary>
    public const double ProxyGap = 90;

    /// <summary>The least distance between the centres of two proxies, for the names under them.</summary>
    private const double ProxyPitch = 170;

    /// <summary>How far under a row of gates the line they share runs: under their names, over the next row.</summary>
    private const double OutDrop = 180;
    private const double ProxyTurn = 0.3;
    private const double LabelRoom = 40;

    /// <summary>The least distance across between a proxy of a step that is waited on or waits, and its neighbour, for their long names.</summary>
    public const double NamedPitch = 340;

    /// <summary>How much further than another proxy one beside a plan's square stands, so that its name clears the square.</summary>
    private const double NamedAside = 60;

    /// <summary>The room between what two neighbouring steps of a task's ring draw, for the arrow from one to the next.</summary>
    private const double StepRoom = 30;

    /// <summary>The room between what a step draws and a board within the ring.</summary>
    private const double BoardRoom = 40;

    /// <summary>The room kept between a scene's bound and the furthest lane of a link.</summary>
    private const double LanePad = 40;

    /// <summary>The clear angle kept each side of the finished tasks' share of the circle.</summary>
    private const double WedgeMargin = 0.35;

    private readonly Dictionary<string, Mark> _marks = [];
    private readonly List<Region> _regions = [];
    private readonly List<Proxy> _proxies = [];
    private readonly Dictionary<string, Proxy> _flowOut = [];
    private readonly Dictionary<string, string> _outWays = [];
    private readonly HashSet<string> _steps = [];
    private readonly Dictionary<string, Way> _ways = [];
    private readonly List<(string Path, IReadOnlyList<string> Links)> _shared = [];
    private Dictionary<string, Route> _routes = [];
    private readonly HashSet<string> _named = [];
    private readonly List<(string Link, string Path)> _joins = [];
    private readonly Dictionary<string, string> _across = [];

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

    /// <summary>The line from a gate that has a <see cref="FlowOut"/> to it: straight, or along the gap under the gate's row.</summary>
    internal string FlowOutPath(string gate) =>
        _outWays.GetValueOrDefault(gate) ?? Straight(_marks[gate], _flowOut[gate].Mark with { R = _flowOut[gate].Mark.R + 3 });

    /// <summary>
    /// In the scene of a plan that runs: where its owner stands, within the top of the square. It is not among
    /// <see cref="Marks"/>: it is no node, and no link ends on it.
    /// </summary>
    public Mark? Owner { get; private set; }

    /// <summary>The room kept for an owner's mark with its label under it, and a gap at each side that no line is to enter.</summary>
    public static Box OwnerBox(Mark owner) => new(owner.X - OwnerHalfWidth, owner.Y - owner.R, 2 * OwnerHalfWidth, (2 * owner.R) + OwnerLabelRoom);

    /// <summary>The baseline of a scene's name: over its bound, and over the proxies that stand above the bound.</summary>
    public double NameLine => Bound is not { Box: var box } ? 0 : _proxies.Select(p => p.Mark)
        .Where(m => m.Y + m.R <= box.Y && Math.Abs(m.X - box.CentreX) < (box.Width / 2) + m.R)
        .Select(m => m.Y - m.R)
        .Append(box.Y)
        .Min() - 30;

    /// <summary>The proxy that stands for a thing outside the scene; null at the top and for a thing in the scene.</summary>
    public Proxy? ProxyFor(WorldView world, string id) =>
        Scope is not { } scope ? null
        : _proxies.FirstOrDefault(p => p.Key == id) ?? (Outside(world, scope, id) is { } of ? _proxies.FirstOrDefault(p => p.Key == of) : null);

    /// <summary>
    /// In a step's scene and the scene of a step's task: the lines between the bound and the proxies of the steps the
    /// step comes after and of those that come after it, each with the id of its link.
    /// </summary>
    internal IReadOnlyList<(string Link, string Path)> Joins => _joins;

    /// <summary>In a plan's scene, the line of a link from the proxy of another plan's step; null for any other link.</summary>
    internal string? AcrossOf(string link) => _across.GetValueOrDefault(link);

    /// <summary>The lane a link is drawn in; null for a link drawn straight from the one mark to the other.</summary>
    public Route? RouteOf(string link) => _routes.GetValueOrDefault(link);

    /// <summary>The way at right angles of a link between two steps of a plan's scene; null for any other link.</summary>
    internal Way? WayOf(string link) => _ways.GetValueOrDefault(link);

    /// <summary>The stretches that links between steps run along together, each with the ids of those links.</summary>
    internal IReadOnlyList<(string Path, IReadOnlyList<string> Links)> Shared => _shared;

    /// <summary>Whether a mark is a step of a task's flow in the task's scene, which <see cref="PlaneShape"/> draws as such.</summary>
    public bool IsStep(string id) => _steps.Contains(id);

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
                var aside = _named.Contains(mark.Id) ? NamedPitch / 2 : mark.R + LabelRoom;
                (left, top) = (Math.Min(left, mark.X - aside), Math.Min(top, mark.Y - mark.R));
                (right, bottom) = (Math.Max(right, mark.X + aside), Math.Max(bottom, mark.Y + mark.R + LabelRoom));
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

                var drawn = PlaneShape.HeldReach(StepRadius);
                var least = rest.Count == 0 ? 0 : ((rest.Count - 1) * (BoardRadius + 25)) + BoardRadius + drawn + BoardRoom;

                var reach = Ring(flow, StepRadius, (2 * drawn) + StepRoom, FlowGap, Math.PI, least, alone: rest.Count == 0, marks);
                _steps.UnionWith(flow.Select(n => n.Id));
                if (flow.Count > 1)
                {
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

        return PlaneLanes.Of(ring, [.. ring.Select(m => PlaneShape.Signs(world.Find(m.Id)!, m.R, step: true).ToList())], links);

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

    /// <summary>A plan's steps as a tree from the top down, as <see cref="PlaneTree"/> places them.</summary>
    private Bound PlanScene(WorldView world, WorldNode plan, List<WorldNode> inside, Dictionary<string, Mark> marks)
    {
        var steps = inside.Where(n => n.Kind == NodeKind.PlanStep).ToList();
        var ids = steps.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        var waits = world.Links.Where(l => IsWait(l.Kind) && ids.Contains(l.From) && ids.Contains(l.To)).ToList();
        var written = waits.Where(l => l.Kind == LinkKind.ComesBefore).ToLookup(l => l.To, l => l.From);
        // A split step may be held by a gate that comes after a done part of it. That hold places nothing, or the tree would go round.
        var before = waits.Where(l => l.Kind == LinkKind.ComesBefore || !ComesAfter(written, l.From, l.To)).ToLookup(l => l.To, l => l.From);
        var gates = steps.Where(s => s.Marks.Contains("gate")).Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        var (places, rows, spread, bundles) = PlaneTree.Of([.. steps.Select(s => s.Id)], before, gates);
        var routed = PlaneRouter.Of(places, rows, bundles);
        var high = ((rows == 0 ? 0 : routed.Rows[^1] - routed.Rows[0]) + PlaneTree.RowPitch) / 2;
        foreach (var (id, place) in places)
        {
            marks[id] = new Mark(id, place.X, routed.Rows[place.Row], TaskRadius);
        }

        var between = new Dictionary<(string, string), string>();
        foreach (var link in waits.Where(l => routed.Ways.ContainsKey((l.From, l.To))))
        {
            _ways[link.Id] = routed.Ways[(link.From, link.To)];
            between[(link.From, link.To)] = link.Id;
        }

        _shared.AddRange(routed.Shared.Select(s => (s.Path, (IReadOnlyList<string>)[.. s.Links.Select(l => between[l])])));

        // Anything else a plan holds, such as a mend of its branch, stands in a row beneath its steps, at a size that is named.
        // It goes right and left of the middle in turn, clear of the line that leads out of the steps.
        var rest = inside.Except(steps).ToList();
        var low = high + TaskRadius;
        for (var i = 0; i < rest.Count; i++)
        {
            var x = ((i / 2) + 0.5) * (i % 2 == 0 ? 1 : -1) * TaskPitch;
            marks[rest[i].Id] = new Mark(rest[i].Id, Math.Round(x, 2), Math.Round(low, 2), TaskRadius);
        }

        var halfWide = Math.Max((spread + PlaneTree.ColumnPitch) / 2, ((rest.Count + 1) / 2 * TaskPitch) + BoundPad);
        var halfHigh = high + (rest.Count > 0 ? TaskPitch : 0) + (plan.State == NodeState.Running ? OwnerRoom : 0);
        var half = Math.Max(halfWide, halfHigh) + CornerRoom;
        return new Bound(plan.Id, new Box(-half, -half, 2 * half, 2 * half), Square: true);
    }

    /// <summary>Whether <paramref name="step"/> comes after <paramref name="other"/>, directly or through others.</summary>
    private static bool ComesAfter(ILookup<string, string> before, string step, string other)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var left = new Stack<string>([step]);
        while (left.TryPop(out var next))
        {
            foreach (var earlier in before[next].Where(seen.Add))
            {
                left.Push(earlier);
            }
        }

        return seen.Contains(other);
    }

    /// <summary>The room a plan's square keeps about its steps so that none reaches into a rounded corner.</summary>
    private const double CornerRoom = 40;

    public const double OwnerRadius = PartRadius;

    /// <summary>The room a square with an owner keeps above and below its tree, so that the owner clears the top steps.</summary>
    private const double OwnerRoom = 60;
    private const double OwnerTop = 24;
    /// <summary>Half the width of the ring or the label, whichever is wider, which is about 44, and a gap to be seen beside it.</summary>
    private const double OwnerHalfWidth = 64;
    private const double OwnerLabelRoom = LabelRoom;

    /// <summary>How far to a side of the middle the owner may stand to be clear of the lines.</summary>
    private const double OwnerAside = 240;

    /// <summary>
    /// The owner stands at the top of the square: in the middle, or as little to a side as keeps the most lines
    /// from what holds the plan off it.
    /// </summary>
    private void PlaceOwner(WorldView world, string plan)
    {
        var box = Bound!.Box;
        var lines = FlowLines(world);
        var y = box.Y + OwnerTop + OwnerRadius;
        var most = Math.Max(0, Math.Min(OwnerAside, (box.Width / 2) - Corner(box) - OwnerHalfWidth));
        Owner = Enumerable.Range(0, (int)(most / 4) + 1)
            .SelectMany(i => i == 0 ? [0d] : new[] { i * 4d, i * -4d })
            .Select(aside => new Mark($"{plan}@owner", box.CentreX + aside, y, OwnerRadius))
            .MinBy(place => lines.Count(l => Crosses(l.From, l.To, OwnerBox(place))));
    }

    /// <summary>The lines between what holds a plan, outside its square, and its steps.</summary>
    private List<(Mark From, Mark To)> FlowLines(WorldView world)
    {
        var lines = new List<(Mark From, Mark To)>();
        if (FlowIn is { Mark: var holder })
        {
            var within = world.Links.Where(l => BetweenSteps(world, l) && Find(l.From) is not null).Select(l => l.To).ToHashSet(StringComparer.Ordinal);
            lines.AddRange(_marks.Values.Where(m => !within.Contains(m.Id) && world.Find(m.Id)?.Kind == NodeKind.PlanStep).Select(m => (holder, m)));
            lines.AddRange(_flowOut.Where(o => Find(o.Key) is not null).Select(o => (Find(o.Key)!, o.Value.Mark)));
        }

        return lines;
    }

    /// <summary>Whether the straight line between the centres of two marks enters a box.</summary>
    internal static bool Crosses(Mark from, Mark to, Box box)
    {
        var (enter, leave) = (0d, 1d);
        return Within(from.X, to.X - from.X, box.X, box.X + box.Width) && Within(from.Y, to.Y - from.Y, box.Y, box.Y + box.Height) && enter < leave;

        bool Within(double start, double run, double low, double high)
        {
            if (Math.Abs(run) < 1e-9)
            {
                return start > low && start < high;
            }

            var (a, b) = ((low - start) / run, (high - start) / run);
            (enter, leave) = (Math.Max(enter, Math.Min(a, b)), Math.Min(leave, Math.Max(a, b)));
            return true;
        }
    }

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
    /// The proxies of a scene. What holds it stands where the scene has flow: at the left of a task, above a plan.
    /// For a plan's gates it stands again beneath, and for a gate whose line down would run through a mark, beside
    /// the gate. Steps waited on and waiting stand as <see cref="PlaceBeforeAndAfter"/> and
    /// <see cref="PlaceWaitedOn"/> place them. The outside end of each other link stands straight out from its end in
    /// the scene, turned aside, and then further out, until it is clear of the others and of the scene's name over
    /// the bound.
    /// </summary>
    private void PlaceProxies(WorldView world, WorldNode within)
    {
        var box = Bound!.Box;
        var inside = world.Children(within.Id).ToList();
        var flows = within.Kind == NodeKind.Plan ? inside.Any(n => n.Kind == NodeKind.PlanStep) : within.Kind == NodeKind.Task && inside.Any(IsFlow);
        // A step whose only task this is leads back to it, so the plan stands for what holds the scene.
        var parent = within.Parent is { } over && WorldSession.OnlyTask(world, over) is not null ? world.Find(over)?.Parent : within.Parent;
        if (flows && parent is not null && Outside(world, within.Id, parent) is { } holder)
        {
            var away = (box.Width / 2) + ProxyGap + PartRadius;
            var (x, y) = within.Kind == NodeKind.Plan ? (box.CentreX, box.CentreY - away) : (box.CentreX - away, box.CentreY);
            FlowIn = new Proxy(holder, holder, new Mark(holder, x, y, PartRadius));
            _proxies.Add(FlowIn);
            var gates = inside.Where(n => within.Kind == NodeKind.Plan && n.Kind == NodeKind.PlanStep && n.Marks.Contains("gate"))
                .Select(n => Find(n.Id)).OfType<Mark>().ToList();
            var leading = gates.Where(g => world.Links.Any(l => IsWait(l.Kind) && l.From == g.Id && Find(l.To) is not null)).ToList();
            foreach (var at in gates)
            {
                var beneath = new Mark($"{holder}@out", box.CentreX, box.CentreY + away, PartRadius);
                var right = new Mark("", box.CentreX + away, at.Y, PartRadius);
                var left = right with { X = box.CentreX - away };
                // A line straight down from a gate that leads on would cross the tree beneath it.
                var leads = leading.Contains(at);
                var under = !leads && Clear(at, beneath);
                // A gate with others of its row at each side has no straight way out, and shares one with those like it.
                var shares = !under && !Clear(at, right) && !Clear(at, left);
                var key = under ? beneath.Id : $"{holder}@out:{(shares ? $"row:{PlaneIcons.N(at.Y)}" : at.Id)}";
                if (_proxies.FirstOrDefault(p => p.Key == key) is not { } proxy)
                {
                    var place = under ? beneath
                        : shares ? right with { Id = key, Y = at.Y + OutDrop }
                        : (!Clear(at, right) && Clear(at, left) ? left : right) with { Id = key };

                    // Two gates of one row with a mark on each side: the second's stands under the first's.
                    while (_proxies.Any(p => Math.Abs(p.Mark.X - place.X) < ProxyPitch && Math.Abs(p.Mark.Y - place.Y) < ProxyPitch))
                    {
                        place = place with { Y = place.Y + ProxyPitch };
                    }

                    proxy = new Proxy(key, holder, place);
                    _proxies.Add(proxy);
                }

                _flowOut[at.Id] = proxy;
                if (shares)
                {
                    // Down into the gap under the row, along it, and into the proxy.
                    var (end, bus) = (proxy.Mark, at.Y + OutDrop);
                    var into = end.Y == bus ? $"L{PlaneIcons.N(end.X - end.R - 3)} {PlaneIcons.N(bus)}"
                        : $"L{PlaneIcons.N(end.X)} {PlaneIcons.N(bus)} L{PlaneIcons.N(end.X)} {PlaneIcons.N(end.Y - end.R - 3)}";
                    _outWays[at.Id] = $"M{PlaneIcons.N(at.X)} {PlaneIcons.N(at.Y + at.R)} L{PlaneIcons.N(at.X)} {PlaneIcons.N(bus)} {into}";
                }
            }
        }

        if (within.Kind == NodeKind.Plan)
        {
            if (within.State == NodeState.Running)
            {
                PlaceOwner(world, within.Id);
            }

            PlaceWaitedOn(world);
        }
        else if (within.Kind == NodeKind.PlanStep)
        {
            PlaceBeforeAndAfter(world, within.Id);
        }
        else if (within.Parent is { } step && world.Find(step) is { Kind: NodeKind.PlanStep })
        {
            PlaceBeforeAndAfter(world, step);
        }

        foreach (var link in world.Links.Where(l => !BetweenSteps(world, l)))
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
                // For one whole turn, a place whose line would run through the owner is passed over.
                var overOwner = attempt < turns && Owner is not null && Crosses(new Mark(of, x, y, PartRadius), source, OwnerBox(Owner));
                if (!underName && !overOwner && _proxies.All(p => Math.Sqrt(Math.Pow(p.Mark.X - x, 2) + Math.Pow(p.Mark.Y - y, 2)) >= ProxyPitch))
                {
                    _proxies.Add(new Proxy(of, of, new Mark(of, x, y, PartRadius)));
                    break;
                }
            }
        }
    }

    /// <summary>Whether a link of that kind says that its end waits on its start, as a step's after or a gate's hold does.</summary>
    internal static bool IsWait(LinkKind kind) => kind is LinkKind.ComesBefore or LinkKind.Holds;

    /// <summary>Whether a link says that one step of a plan waits on another, of the same plan or not.</summary>
    internal static bool BetweenSteps(WorldView world, WorldLink link) =>
        IsWait(link.Kind) &&world.Find(link.From)?.Kind == NodeKind.PlanStep && world.Find(link.To)?.Kind == NodeKind.PlanStep;

    /// <summary>
    /// In the scene of a step or of its task: a row above the bound of the steps <paramref name="step"/> comes after,
    /// and a row below of those that come after it, each joined to the bound by a line that heads for its middle.
    /// The line of a proxy above starts under its name, so that it crosses none.
    /// </summary>
    private void PlaceBeforeAndAfter(WorldView world, string step)
    {
        var box = Bound!.Box;
        var waits = world.Links.Where(l => BetweenSteps(world, l)).ToList();
        Row([.. waits.Where(l => l.To == step).Select(l => (l.Id, l.From))], before: true);
        Row([.. waits.Where(l => l.From == step).Select(l => (l.Id, l.To))], before: false);

        void Row(List<(string Link, string Of)> row, bool before)
        {
            var away = (box.Height / 2) + ProxyGap + PartRadius;
            for (var i = 0; i < row.Count; i++)
            {
                var (link, of) = row[i];
                // Parts of two steps may wait on each other, which makes one step both.
                var key = _proxies.Any(p => p.Key == of) ? $"{of}@after" : of;
                var x = Math.Round(box.CentreX + ((i - ((row.Count - 1) / 2d)) * NamedPitch), 2);
                var mark = new Mark(key, x, box.CentreY + (before ? -away : away), PartRadius);
                _proxies.Add(new Proxy(key, of, mark));
                _named.Add(key);
                var middle = new Mark(Bound.Id, box.CentreX, box.CentreY, box.Width / 2);
                var underName = mark with { Y = NameOf(mark).Y + NameOf(mark).Height, R = 0 };
                _joins.Add((link, before ? Straight(underName, middle with { R = middle.R + 3 }) : Straight(middle, mark with { R = mark.R + 3 })));
            }
        }
    }

    /// <summary>The room under the mark of a proxy of a step that is waited on or waits, which its name is written in.</summary>
    internal static Box NameOf(Mark proxy) => new(proxy.X - (NamedPitch / 2), proxy.Y + proxy.R, NamedPitch, LabelRoom);

    /// <summary>
    /// In a plan's scene: a proxy for each step of another plan that a step here waits on, above the bound or beside
    /// it. Of the places clear of the other proxies it takes one whose lines run through the fewest marks, and of
    /// those the nearest to the highest step that waits, a place above that step before one below.
    /// </summary>
    private void PlaceWaitedOn(WorldView world)
    {
        var box = Bound!.Box;
        var waited = world.Links.Where(l => BetweenSteps(world, l) && Find(l.From) is null && Find(l.To) is not null).GroupBy(l => l.From).ToList();
        if (waited.Count == 0)
        {
            return;
        }

        // The lines of the flow, which no proxy is to stand on.
        var lines = FlowLines(world);
        foreach (var group in waited)
        {
            var waiting = group.Select(l => Find(l.To)!).ToList();
            var highest = waiting.MinBy(m => (m.Y, m.X))!;
            var places = new List<Mark>();
            for (var further = 0; further < 3 || places.Count == 0; further++)
            {
                places.AddRange(Around(group.Key, highest, further).Where(place =>
                    _proxies.All(p => Math.Abs(p.Mark.X - place.X) >= NamedPitch || Math.Abs(p.Mark.Y - place.Y) >= ProxyPitch)));
            }

            var chosen = places
                .OrderBy(place => waiting.Count(w => !Clear(place, w) || _proxies.Any(p => Through(place, w, p.Mark)) || (Owner is not null && Crosses(place, w, OwnerBox(Owner))))
                    + lines.Count(l => Through(l.From, l.To, place)))
                .ThenBy(place => Math.Sqrt(Math.Pow(place.X - highest.X, 2) + Math.Pow(place.Y - highest.Y, 2)) + (2 * Math.Max(0, place.Y - highest.Y)))
                .First();
            _proxies.Add(new Proxy(group.Key, group.Key, chosen));
            _named.Add(group.Key);
            foreach (var link in group)
            {
                var to = Find(link.To)!;
                _across[link.Id] = Bent(chosen, to with { R = to.R + 3 }, [.. _marks.Values, .. _proxies.Select(p => p.Mark)], ExternalBow);
                lines.Add((chosen, to));
            }
        }

        IEnumerable<Mark> Around(string id, Mark highest, int further)
        {
            var aside = (box.Width / 2) + ProxyGap + PartRadius + NamedAside + (further * NamedPitch);
            var (low, high) = (box.Y + PartRadius, box.Y + box.Height - PartRadius);
            var heights = Enumerable.Range(0, (int)((high - low) / (ProxyPitch / 2)) + 1).Select(i => low + (i * ProxyPitch / 2)).Append(highest.Y);
            foreach (var y in heights)
            {
                yield return new Mark(id, box.CentreX - aside, Math.Round(y, 2), PartRadius);
                yield return new Mark(id, box.CentreX + aside, Math.Round(y, 2), PartRadius);
            }

            var above = box.Y - ProxyGap - PartRadius - (further * ProxyPitch);
            var across = Enumerable.Range(0, (int)((box.Width - (2 * PartRadius)) / PartRadius) + 1).Select(i => box.X + PartRadius + (i * PartRadius)).Append(highest.X);
            foreach (var x in across)
            {
                yield return new Mark(id, Math.Round(x, 2), Math.Round(above, 2), PartRadius);
            }
        }
    }

    /// <summary>Whether a straight line between two marks runs through no other mark of the scene.</summary>
    internal bool Clear(Mark from, Mark to) => _marks.Values.All(m => !Through(from, to, m));

    /// <summary>Whether a straight line between two marks runs through a third.</summary>
    internal static bool Through(Mark from, Mark to, Mark mark)
    {
        if (mark.Id == from.Id || mark.Id == to.Id)
        {
            return false;
        }

        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        var squared = Math.Max(1, (dx * dx) + (dy * dy));
        var along = Math.Clamp((((mark.X - from.X) * dx) + ((mark.Y - from.Y) * dy)) / squared, 0, 1);
        return Math.Pow(from.X + (along * dx) - mark.X, 2) + Math.Pow(from.Y + (along * dy) - mark.Y, 2) < mark.R * mark.R;
    }

    /// <summary>A straight line from the edge of one mark to the edge of another.</summary>
    internal static string Straight(Mark from, Mark to)
    {
        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        var length = Math.Max(1, Math.Sqrt((dx * dx) + (dy * dy)));
        var (ux, uy) = (dx / length, dy / length);
        return $"M{PlaneIcons.N(from.X + (ux * from.R))} {PlaneIcons.N(from.Y + (uy * from.R))} L{PlaneIcons.N(to.X - (ux * to.R))} {PlaneIcons.N(to.Y - (uy * to.R))}";
    }

    /// <summary>How far clear of a mark's circle a link that must pass it keeps.</summary>
    internal const double BendClearance = 12;

    /// <summary>The share of its length an external link bows aside at least, and the least and most of that in pixels.</summary>
    internal const double ExternalBow = 0.2, BowLeast = 24, BowMost = 80;

    /// <summary>
    /// A cubic bezier from the edge of one mark to the edge of another, leaving and arriving on the straight line
    /// between them. Where no other mark is near that line the curve is the line; otherwise it bends to the side
    /// away from the nearest mark, just far enough to keep <see cref="BendClearance"/> from every mark on that side.
    /// A <paramref name="bow"/> above 0 is the share of the length it bends at least: a link with nothing in its way
    /// bows to one side, the other where a mark is there, and one that bends already bends further.
    /// </summary>
    internal static string Bent(Mark from, Mark to, IReadOnlyCollection<Mark> others, double bow = 0)
    {
        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        var length = Math.Max(1, Math.Sqrt((dx * dx) + (dy * dy)));
        var (ux, uy) = (dx / length, dy / length);
        var (x1, y1) = (from.X + (ux * from.R), from.Y + (uy * from.R));
        var (x2, y2) = (to.X - (ux * to.R), to.Y - (uy * to.R));
        var (cx, cy) = (x2 - x1, y2 - y1);

        // The offset of a cubic with both controls pushed by o is 3t(1-t)o at t along it.
        var (left, right) = (0d, 0d);
        foreach (var mark in others.Where(m => m.Id != from.Id && m.Id != to.Id))
        {
            var t = (((mark.X - x1) * cx) + ((mark.Y - y1) * cy)) / Math.Max(1, (cx * cx) + (cy * cy));
            if (t <= 0 || t >= 1)
            {
                continue;
            }

            var side = ((mark.X - x1) * cy) - ((mark.Y - y1) * cx);
            var apart = Math.Abs(side) / Math.Sqrt(Math.Max(1, (cx * cx) + (cy * cy)));
            var need = mark.R + BendClearance - apart;
            if (need <= 0)
            {
                continue;
            }

            var push = need / Math.Max(0.3, 3 * t * (1 - t));
            if (side > 0)
            {
                right = Math.Max(right, push);
            }
            else
            {
                left = Math.Max(left, push);
            }
        }

        // The bend goes the way of the larger need, away from the marks it would pass; a positive offset is along (-uy, ux).
        var offset = Math.Clamp(left >= right ? -left : right, -length * 0.8, length * 0.8);
        if (bow > 0 && Math.Abs(offset) < Math.Clamp(length * bow, BowLeast, BowMost))
        {
            var least = Math.Clamp(length * bow, BowLeast, BowMost);
            if (offset != 0)
            {
                offset = Math.Sign(offset) * least;
            }
            else
            {
                // The curve's distance from the line at t along it is 3t(1-t) of the offset.
                bool Free(double side) => others.Where(m => m.Id != from.Id && m.Id != to.Id).All(m =>
                    Enumerable.Range(1, 19).All(i =>
                    {
                        var t = i / 20d;
                        var (px, py) = (x1 + (cx * t) - (uy * side * 3 * t * (1 - t)), y1 + (cy * t) + (ux * side * 3 * t * (1 - t)));
                        return Math.Pow(px - m.X, 2) + Math.Pow(py - m.Y, 2) >= Math.Pow(m.R + (BendClearance / 2), 2);
                    }));
                offset = Free(-least) ? -least : Free(least) ? least : 0;
            }
        }

        var (nx, ny) = (-uy * offset, ux * offset);
        return $"M{PlaneIcons.N(x1)} {PlaneIcons.N(y1)} C{PlaneIcons.N(x1 + (cx / 3) + nx)} {PlaneIcons.N(y1 + (cy / 3) + ny)} {PlaneIcons.N(x1 + (2 * cx / 3) + nx)} {PlaneIcons.N(y1 + (2 * cy / 3) + ny)} {PlaneIcons.N(x2)} {PlaneIcons.N(y2)}";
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
        // Its tasks are in its steps, but for a mend, which is in the plan itself.
        var running = plans.Where(p => p.Live || world.Children(p.Id).SelectMany(inner => world.Children(inner.Id).Prepend(inner)).Any(n => n is { Kind: NodeKind.Task, Live: true })).ToList();
        var ended = plans.Except(running).OrderBy(p => Addresses.Parse(p.Address)?.Number ?? 0).TakeLast(EndedPlansShown).ToList();

        // The world gives the newest first; the oldest live task comes first round the circle, after the plans.
        var tasks = inside.Where(n => n.Kind == NodeKind.Task).ToList();
        // A Specialist is inside the Desk like a plan, and as lasting: it comes first on the rings, whatever state it is in.
        var specialists = inside.Where(n => n.Kind == NodeKind.Desk).SelectMany(desk => world.Children(desk.Id)).Where(n => n.Kind == NodeKind.Specialist).ToList();
        List<WorldNode> live = [.. specialists, .. running, .. tasks.Where(t => t.Live).Reverse()];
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
