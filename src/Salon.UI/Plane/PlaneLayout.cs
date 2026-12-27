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
/// A repository's cell, drawn as the circle that fits it and holds every mark of the repository, and its Archive
/// control, which stands for the finished work that has no mark.
/// </summary>
public sealed record Region(string Repository, Box Box, Mark Archive);

/// <summary>
/// Where a scene of a world is drawn on the plane. With no scope it is the top: each repository a tree about its
/// centre, as large as what is in it. With a scope it is the inside of that one thing, within its bound, and nothing
/// else. Worked out, never simulated: the same world and the same scope are always drawn the same.
/// </summary>
public sealed class PlaneLayout
{
    public const double RegionGap = 200;
    public const int RegionsAcross = 4;
    public const double CentreRadius = 100;
    public const double TaskRadius = 80;
    public const double PartRadius = 38;

    /// <summary>The Archive control's circle. Its press is taken by a circle as large as a Specialist's, <see cref="SpecialistTarget"/>.</summary>
    public const double ArchiveRadius = 40;

    /// <summary>A step of a task's flow in the task's scene: large enough for its name inside it.</summary>
    public const double StepRadius = 68;
    /// <summary>
    /// From a region's centre down to the first row of the tasks' fan, and from one row of a fan to the next. Between two
    /// rows no mark stands, so there is a clear line under every mark for a name of 12 pixels, wherever a region up to
    /// 3,300 units wide is fitted to a window 390 wide.
    /// </summary>
    public const double FirstRow = 450;
    public const double RowStep = 320;

    /// <summary>A Specialist at the top, near the size of a board.</summary>
    public const double SpecialistRadius = 34;

    /// <summary>
    /// The radius of the unseen circle that takes a Specialist's press at the top: 24 screen pixels across wherever a
    /// region up to 3,250 units wide is fitted to a window 390 wide. Specialists stand so that no two of these meet.
    /// </summary>
    public const double SpecialistTarget = 100;

    /// <summary>The room kept between a scene's bound and the edge of the picture.</summary>
    public const double BoundMargin = 150;

    /// <summary>The room kept above the top row of regions, for the names written over their circles.</summary>
    public const double NameHeader = 100;

    private const double SmallestRegion = 1200;
    private const double RegionMargin = 200;
    private const double BoardRadius = 26;

    /// <summary>
    /// How far a row of a fan reaches to each side of the middle: as far as it is from the centre, which keeps the first
    /// rows within 45 degrees of up or down, and further out by less, so that a full region does not grow wide. The room
    /// between two marks of a row holds their rings. A side rises from the level by about 28 degrees. The clear angle
    /// between a fan and a side keeps their marks and press targets apart.
    /// </summary>
    private const double RowBase = 400;
    private const double RowSpread = 0.4;
    private const double FanPitch = (2 * TaskRadius) + 40;
    private const double SideSlope = 0.52;

    /// <summary>The first row of plans, further out than that of tasks so that it clears the press target of the inner Specialist.</summary>
    private const double PlanRow = 500;

    /// <summary>
    /// The inner column of a side, the room to the next, and from one row to the next. The inner column's two marks are
    /// within the fans' first row; a row holds a press target and, under its mark, a name as a phone's fitted view draws it.
    /// </summary>
    private const double SideColumn = 400;
    private const double SideColumnStep = 420;
    private const double SideRow = 200;

    /// <summary>From the tasks' last row to the Archive control, clear of the names under that row.</summary>
    private const double ArchiveGap = 270;

    /// <summary>The least distance between the centres of two tasks on one ring.</summary>
    private const double TaskPitch = (2 * TaskRadius) + 60;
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

    private readonly Dictionary<string, Mark> _marks = [];
    private readonly List<Region> _regions = [];
    private readonly List<Proxy> _proxies = [];
    private readonly Dictionary<string, Proxy> _flowOut = [];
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

    /// <summary>
    /// The proxy of what holds a plan that the flow from one of its gates runs to; null for a gate that has no
    /// straight way out clear of the steps and the links.
    /// </summary>
    public Proxy? FlowOut(string gate) => _flowOut.GetValueOrDefault(gate);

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
        : Headed(_regions.Max(r => r.Box.X + r.Box.Width), _regions.Max(r => r.Box.Y + r.Box.Height));

    /// <summary>The names over the circles are larger the wider the picture that must be fitted, and the room kept for them with it.</summary>
    internal static double Headroom(double width) => Math.Ceiling(width / 24);

    private static Box Headed(double width, double height)
    {
        var header = Math.Max(NameHeader, Headroom(width));
        return new Box(0, -header, width, header + height);
    }

    /// <summary>Null for a node that is not in the scene, and at the top for a task or plan that does not <see cref="WorldView.Stays">stay</see>.</summary>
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

        var rows = world.Children(null).Where(n => n.Kind == NodeKind.Repository)
            .Select(repository => (repository.Id, Local: Place(world, repository)))
            .Chunk(RegionsAcross)
            .ToList();
        // With every repository in view the names are as large as the widest row makes them, over a lower row too.
        var widest = rows.Select(row => row.Sum(cell => 2 * cell.Local.Half) + (RegionGap * (row.Length - 1))).DefaultIfEmpty().Max();
        var gap = Math.Max(RegionGap, Headroom(widest));
        var y = 0d;
        foreach (var row in rows)
        {
            var x = 0d;
            foreach (var (repository, local) in row)
            {
                var size = 2 * local.Half;
                var (cx, cy) = (x + local.Half, y + local.Half);
                foreach (var mark in local.Marks)
                {
                    layout._marks[mark.Id] = Moved(mark, cx, cy);
                }

                layout._regions.Add(new Region(repository, new Box(x, y, size, size), Moved(local.Archive, cx, cy)));
                x += size + RegionGap;
            }

            y += row.Max(cell => 2 * cell.Local.Half) + gap;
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
    /// For a plan's gates it stands again beneath, or beside a gate that leads on or has no clear way down; a gate
    /// with neither way clear has no line out. Steps waited on and waiting stand as <see cref="PlaceBeforeAndAfter"/> and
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
                var under = !leading.Contains(at) && Open(at, beneath);
                var place = under ? beneath
                    : Open(at, right) ? right with { Id = $"{holder}@out:{at.Id}" }
                    : Open(at, left) ? left with { Id = $"{holder}@out:{at.Id}" }
                    : null;
                if (place is null)
                {
                    continue;
                }

                if (_proxies.FirstOrDefault(p => p.Key == place.Id) is not { } proxy)
                {
                    proxy = new Proxy(place.Id, holder, place);
                    _proxies.Add(proxy);
                }

                _flowOut[at.Id] = proxy;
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

    /// <summary>Whether a straight line between two marks runs through no other mark and across no link between steps.</summary>
    private bool Open(Mark from, Mark to)
    {
        return Clear(from, to) && _ways.Values.All(way =>
        {
            var points = PlaneChevrons.Flatten(way.Path);
            return points.Zip(points.Skip(1)).All(leg => !Cross(leg.First, leg.Second));
        });

        bool Cross((double X, double Y) a, (double X, double Y) b)
        {
            static double Side((double X, double Y) p, (double X, double Y) q, (double X, double Y) r) =>
                Math.Sign(((q.X - p.X) * (r.Y - p.Y)) - ((q.Y - p.Y) * (r.X - p.X)));
            var (c, d) = ((from.X, from.Y), (to.X, to.Y));
            return Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0;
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
    private sealed record Local(List<Mark> Marks, Mark Archive, double Half);

    private static Local Place(WorldView world, WorldNode repository)
    {
        var inside = world.Children(repository.Id).ToList();
        var marks = new List<Mark> { new(repository.Id, 0, 0, CentreRadius) };
        marks.AddRange(inside.Where(n => n.Kind == NodeKind.Desk).Select(desk => new Mark(desk.Id, 0, 0, CentreRadius)));

        // Each kind has its own sector, so that none makes way for another: Specialists left, boards right, plans above, tasks below.
        var held = inside.Where(n => n.Kind == NodeKind.Desk).SelectMany(desk => world.Children(desk.Id)).ToList();
        Side([.. held.Where(n => n.Kind == NodeKind.Specialist)], -1, SpecialistRadius, marks);
        Side([.. inside.Where(n => n.Kind == NodeKind.Board)], 1, BoardRadius, marks);

        var sides = marks.Max(m => m.Y + m.R);
        var plans = held.Where(n => n.Kind == NodeKind.Plan && world.Stays(n)).OrderBy(p => Addresses.Parse(p.Address)?.Number ?? 0).ToList();
        Fan(plans, -1, PlanRow, marks);

        // The world gives the newest first; the oldest task takes the first slot.
        var tasks = inside.Where(n => n.Kind == NodeKind.Task && world.Stays(n)).Reverse().ToList();
        var outermost = Fan(tasks, 1, FirstRow, marks);

        // The control is the lowest thing: under the tasks' last row, however full the fan is, and under the sides.
        // With no task it stands where a region of the least size holds it.
        var under = outermost == 0 ? (SmallestRegion / 2) - RegionMargin - ArchiveRadius : outermost + ArchiveGap;
        var archive = new Mark($"{repository.Id}/@archive", 0, Math.Max(under, sides + ArchiveRadius), ArchiveRadius);

        var extent = marks.Append(archive).Max(m => Math.Sqrt((m.X * m.X) + (m.Y * m.Y)) + m.R);

        return new Local(marks, archive, Math.Max(SmallestRegion / 2, Math.Ceiling(extent + RegionMargin)));
    }

    /// <summary>
    /// Marks in the slots of a fan above (<paramref name="way"/> -1) or below (1) the centre: level row after row
    /// outward, each from left to right. A slot's place follows from its number alone, so one more mark moves none. Gives
    /// how far the last row used is from the centre, or nothing.
    /// </summary>
    private static double Fan(List<WorldNode> nodes, int way, double first, List<Mark> marks)
    {
        var outermost = 0d;
        for (var (row, placed) = (0, 0); placed < nodes.Count; row++)
        {
            outermost = first + (row * RowStep);
            var half = Math.Min(outermost, RowBase + (RowSpread * outermost));
            var slots = (int)Math.Floor(2 * half / FanPitch);
            for (var slot = 0; slot < slots && placed < nodes.Count; slot++, placed++)
            {
                var x = (2 * half * (slot + 0.5) / slots) - half;
                marks.Add(new Mark(nodes[placed].Id, Math.Round(x, 2), way * outermost, TaskRadius));
            }
        }

        return outermost;
    }

    /// <summary>
    /// Marks to the left (<paramref name="way"/> -1) or the right (1) of the centre, in columns: the inner column first,
    /// each from its middle out. More than a column holds step outward. Every other column stands half a row off, so
    /// that a name runs beside no name of the next column.
    /// </summary>
    private static void Side(List<WorldNode> nodes, int way, double r, List<Mark> marks)
    {
        for (var (column, placed) = (0, 0); placed < nodes.Count; column++)
        {
            var x = SideColumn + (column * SideColumnStep);
            var offset = column % 2 == 0 ? 0 : SideRow / 2;
            var most = (int)(x * SideSlope / SideRow) + 1;
            // The rows reach less far down than up: a name stands under its mark, and the tasks' fan begins below.
            var rows = Enumerable.Range(-most - 1, (2 * most) + 2).Select(row => offset + (row * SideRow))
                .Where(y => y >= -x * SideSlope && y <= (x * SideSlope) - (SideRow / 2)).OrderBy(Math.Abs).ThenBy(y => y);
            foreach (var y in rows.Take(nodes.Count - placed))
            {
                marks.Add(new Mark(nodes[placed++].Id, way * x, y, r));
            }
        }
    }

    private static (double X, double Y) Polar(double radius, double angle) =>
        (Math.Round(radius * Math.Cos(angle), 2), Math.Round(radius * Math.Sin(angle), 2));
}
