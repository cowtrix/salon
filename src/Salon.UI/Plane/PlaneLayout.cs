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

/// <summary>
/// The outline of a scene: the thing whose inside is drawn, as a circle within the box or, where
/// <paramref name="Square"/> says it is not round, for a plan, the box itself, as wide and as high as its tree needs.
/// </summary>
public sealed record Bound(string Id, Box Box, bool Square);

/// <summary>
/// A mark outside a scene's bound for a thing that is not in the scene. <see cref="Key"/> is the thing's id, but
/// for the second proxy of one thing, and is the id of <see cref="Mark"/>.
/// </summary>
public sealed record Proxy(string Key, string Of, Mark Mark);

/// <summary>
/// A repository's cell, drawn as the circle that fits it and holds every mark of the repository, its Archive
/// control, which stands for the finished work that has no mark, and the control of its follow-ups, which is the mark
/// of that node and stands over the circle, outside it.
/// </summary>
public sealed record Region(string Repository, Box Box, Mark Archive, Mark FollowUps);

/// <summary>
/// A part of the doughnut round a Desk, about (<paramref name="X"/>, <paramref name="Y"/>): a Specialist's, or that of
/// a fixture of the repository. Angles are radians clockwise from the right. A press is taken from
/// <paramref name="Inner"/> to <paramref name="Outer"/>; what is drawn begins at <paramref name="Edge"/>, further out
/// than <paramref name="Inner"/> for a fixture, which is thinner.
/// </summary>
public sealed record Segment(string Id, double X, double Y, double From, double To, double Inner, double Edge, double Outer)
{
    /// <summary>From the outer edge to the words along it.</summary>
    internal const double LabelGap = 14;

    /// <summary>How far a tail, as of a p or a g, hangs below the line of the letters, as a share of their size.</summary>
    private const double Tail = 0.25;

    public bool Fixture => Edge > Inner;

    public double Middle => (From + To) / 2;

    public double Sweep => To - From;

    /// <summary>Whether the words are turned to read from left to right below the Desk. Exactly left or right counts as above.</summary>
    public bool Under => Math.Sin(Middle) > 1e-6;

    public (double X, double Y) At(double radius, double angle) => (X + (radius * Math.Cos(angle)), Y + (radius * Math.Sin(angle)));

    /// <summary>The outline between two radii, as a path about (<paramref name="ox"/>, <paramref name="oy"/>).</summary>
    public string Band(double inner, double outer, double ox, double oy)
    {
        var large = Sweep > Math.PI ? 1 : 0;
        return $"M{Point(outer, From)} A{PlaneIcons.N(outer)} {PlaneIcons.N(outer)} 0 {large} 1 {Point(outer, To)} L{Point(inner, To)} A{PlaneIcons.N(inner)} {PlaneIcons.N(inner)} 0 {large} 0 {Point(inner, From)} Z";

        string Point(double radius, double angle)
        {
            var (x, y) = At(radius, angle);
            return $"{PlaneIcons.N(x - ox)} {PlaneIcons.N(y - oy)}";
        }
    }

    /// <summary>The line the words are set along, just outside the outer edge, from their first letter to their last.</summary>
    public string LabelArc(double size, double ox, double oy)
    {
        // Above, the tails hang towards the edge from the line. Below, the words hang inwards from it, which is so set a letter further out.
        var radius = Outer + LabelGap + ((Under ? 0.8 : Tail) * size);
        var (x1, y1) = At(radius, Under ? To : From);
        var (x2, y2) = At(radius, Under ? From : To);
        return $"M{PlaneIcons.N(x1 - ox)} {PlaneIcons.N(y1 - oy)} A{PlaneIcons.N(radius)} {PlaneIcons.N(radius)} 0 {(Sweep > Math.PI ? 1 : 0)} {(Under ? 0 : 1)} {PlaneIcons.N(x2 - ox)} {PlaneIcons.N(y2 - oy)}";
    }

    /// <summary>The most letters of this size the words may run to, short of the ends, where links arrive.</summary>
    public int Letters(double size) => (int)(0.8 * Sweep * (Outer + LabelGap) / (0.6 * size));

    /// <summary>The room words take along the edge, a box to a letter.</summary>
    public IEnumerable<Box> LabelRoom(string text, double size)
    {
        var radius = Outer + LabelGap + (size / 2);
        var letter = 0.6 * size;
        for (var i = 0; i < text.Length; i++)
        {
            var angle = Middle + ((i + 0.5 - (text.Length / 2d)) * letter / radius);
            var (x, y) = At(radius, angle);
            var (sin, cos) = (Math.Abs(Math.Sin(angle)), Math.Abs(Math.Cos(angle)));
            var (width, height) = ((letter * sin) + (size * cos), (letter * cos) + (size * sin));
            yield return new Box(x - (width / 2), y - (height / 2), width, height);
        }
    }

    /// <summary>Boxes that together cover what is drawn, short arc by short arc.</summary>
    public IEnumerable<Box> Cover()
    {
        var pieces = (int)Math.Ceiling(Sweep / 0.12);
        for (var i = 0; i < pieces; i++)
        {
            var (a, b) = (From + (Sweep * i / pieces), From + (Sweep * (i + 1) / pieces));
            (double X, double Y)[] corners = [At(Edge, a), At(Edge, b), At(Outer, a), At(Outer, b)];
            var (left, top) = (corners.Min(c => c.X), corners.Min(c => c.Y));
            yield return new Box(left, top, corners.Max(c => c.X) - left, corners.Max(c => c.Y) - top);
        }
    }
}

/// <summary>
/// Where a scene of a world is drawn on the plane. With no scope it is the top: each repository concentric circles
/// round its Desk, as large as what is in it. With a scope it is the inside of that one thing, within its bound, and nothing
/// else. Worked out, never simulated: the same world and the same scope are always drawn the same.
/// </summary>
public sealed class PlaneLayout
{
    public const double RegionGap = 200;
    public const int RegionsAcross = 4;
    public const double CentreRadius = 100;
    public const double TaskRadius = 80;
    public const double PartRadius = 38;

    /// <summary>A step of a task's flow in the task's scene: large enough for its name inside it.</summary>
    public const double StepRadius = 68;

    /// <summary>
    /// The thickness of the doughnut round a Desk: 24 screen pixels in a region up to 5,800 units wide fitted to a window
    /// 390 wide. Every segment is at least as wide as this across its middle.
    /// </summary>
    public const double DoughnutThickness = 360;

    /// <summary>The least radius of the doughnut's inner edge, clear of the Desk and its signs.</summary>
    private const double LeastHole = 200;
    private const double FixtureThickness = 160;

    /// <summary>The angle between two segments, and the wider one that parts the fixtures from the Specialists.</summary>
    private const double SegmentGap = 0.04;
    private const double FixtureGap = 0.14;

    /// <summary>How far the words along the doughnut reach beyond it, and the room from there to the first outer circle.</summary>
    private const double SegmentLabelRoom = 70;
    private const double FirstStep = 180;
    private const double MostClearance = 130;

    /// <summary>The height of the plane in a window 1280 x 720.</summary>
    private const double FittedHeight = 606;

    /// <summary>The room kept between a scene's bound and the edge of the picture.</summary>
    public const double BoundMargin = 150;

    /// <summary>The room kept above the top row of regions, for the names written over their circles.</summary>
    public const double NameHeader = 100;

    private const double SmallestRegion = 1200;
    private const double RegionMargin = 200;
    private const double BoardRadius = 26;

    /// <summary>
    /// From one outer circle to the next, and the least distance round a circle from one mark to the next: room for a
    /// link between them, and under each mark for its address at 12 pixels.
    /// </summary>
    internal const double CircleStep = 420;
    internal const double CirclePitch = 440;

    /// <summary>
    /// The most the centres of two plans joined by a line stand apart where their group's shape allows, and the least a
    /// mark outside a group stands from each of its marks, which is the greater so that the group is seen as one.
    /// </summary>
    public const double JoinedApart = 560;
    public const double GroupRoom = 600;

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
    // Each repository's centre, its radius the reach of the doughnut and its words.
    private readonly Dictionary<string, Mark> _inner = [];
    private readonly Dictionary<string, Segment> _segments = [];
    private readonly Dictionary<(string, string, double, string), (string, double)> _around = [];
    private readonly List<Proxy> _proxies = [];
    private readonly Dictionary<string, Proxy> _flowOut = [];
    private readonly HashSet<string> _steps = [];
    private readonly Dictionary<string, Way> _ways = [];
    private readonly List<(string Path, IReadOnlyList<string> Links)> _shared = [];
    private Dictionary<string, Route> _routes = [];
    private readonly HashSet<string> _named = [];
    // The proxies above or below a step's or task's circle that share their row with another.
    private readonly HashSet<string> _abreast = [];
    private readonly List<(string Link, string Path)> _joins = [];
    private readonly Dictionary<string, string> _across = [];
    // In a plan's scene: where each step's letter may stand, whether or not it stands there now.
    private readonly List<Mark> _letters = [];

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
    /// In the scene of a plan that runs: where its owner stands, within the top of the background. It is not among
    /// <see cref="Marks"/>: it is no node, and no link ends on it.
    /// </summary>
    public Mark? Owner { get; private set; }

    /// <summary>The room kept for an owner's mark with its label under it, and a gap at each side that no line is to enter.</summary>
    public static Box OwnerBox(Mark owner) => new(owner.X - OwnerHalfWidth, owner.Y - owner.R, 2 * OwnerHalfWidth, (2 * owner.R) + OwnerLabelRoom);

    /// <summary>The name written over a scene's bound, cut to the letters its width gives, a plan's to no fewer than 40; empty at the top.</summary>
    public string Title { get; private set; } = "";

    /// <summary>The size of a plan's name, as salon.css sets it: it does not grow as the view zooms out.</summary>
    private const double TitleSize = 34;

    /// <summary>The baseline of a scene's name: over its bound, and over the proxies that stand above the bound.</summary>
    public double NameLine => Bound is not { Box: var box } ? 0 : _proxies.Select(p => p.Mark)
        .Where(m => m.Y + m.R <= box.Y && Math.Abs(m.X - box.CentreX) < NameHalf + m.R)
        .Select(m => m.Y - m.R)
        .Append(box.Y)
        .Min() - 30;

    /// <summary>
    /// The room of a scene's name, by the estimate of <see cref="PlaneLabels"/>; a plan's background may be narrower.
    /// Null at the top, which has no name.
    /// </summary>
    public Box? TitleBox => Bound is { Box: var box }
        ? PlaneLabels.BoxOf(new Mark(Bound.Id, box.CentreX, NameLine, 0), Title, TitleSize, -TitleSize)
        : null;

    /// <summary>Half the width that what is written over a bound takes: the bound's, or a plan's name's where that is wider.</summary>
    private double NameHalf => Math.Max(Bound!.Box.Width, Bound.Square ? PlaneLabels.BoxOf(new Mark("", 0, 0, 0), Title, TitleSize, 0).Width : 0) / 2;

    private static string TitleOf(WorldNode within, Bound bound)
    {
        var limit = Math.Max(bound.Square ? 40 : 12, (int)(bound.Box.Width / 20));
        if (within.Kind == NodeKind.Plan && WorldSession.StateName(within) == WorldSession.StateName(NodeState.Quiet))
        {
            return WaitingTitle(within, limit);
        }

        var name = within.Kind == NodeKind.PlanStep ? $"{within.Address} {StepTitles.Of(within.Text ?? "")}" : Format.Title(within);
        return Format.Cut(name, limit);
    }

    /// <summary>
    /// A waiting plan's name: the title is shortened to keep the state and its cause whole, as long as the plan's address
    /// stays, if need be without the icon. Where it cannot, the cause is left out whole.
    /// </summary>
    private static string WaitingTitle(WorldNode plan, int limit)
    {
        var said = $" ({WorldSession.StateWithCause(plan)})";
        var room = limit - said.Length;
        var address = plan.Address ?? "";
        foreach (var title in new[] { Format.Title(plan), plan.Label })
        {
            // The address and the sign of the cut after it.
            if (Math.Min(title.Length, title.IndexOf(address, StringComparison.Ordinal) + address.Length + 1) <= room)
            {
                return Format.Cut(title, room) + said;
            }
        }

        said = $" ({WorldSession.StateName(plan)})";
        return Format.Cut(Format.Title(plan), limit - said.Length) + said;
    }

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
    public static double Corner(Box box) => Math.Min(120, 0.15 * Math.Min(box.Width, box.Height));

    /// <summary>
    /// A scene's bound, the proxies outside it with their names, and the width of a plan's name where that is wider;
    /// the bounds at the top.
    /// </summary>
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

            // The name's height is in the header the view keeps over a scene; only a plan's width is taken here, as a
            // circle's name keeps to about the circle's.
            if (Bound.Square && TitleBox is { } title)
            {
                (left, right) = (Math.Min(left, title.X), Math.Max(right, title.X + title.Width));
            }

            return new Box(left, top, right - left, bottom - top);
        }
    }

    /// <summary>The whole picture, for the furthest the view may zoom out.</summary>
    public Box Bounds => Bound is not null && Picture is var box
        ? new Box(box.X - BoundMargin, box.Y - BoundMargin - NameHeader, box.Width + (2 * BoundMargin), box.Height + (2 * BoundMargin) + NameHeader)
        : _regions.Count == 0
        ? new Box(0, 0, SmallestRegion, SmallestRegion)
        : Headed(_regions.Max(r => r.Box.X + r.Box.Width), _regions.Max(r => r.Box.Y + r.Box.Height), _regions.Max(r => r.Box.Width));

    /// <summary>The names over the circles are larger the wider the picture that must be fitted, and the room kept for them with it.</summary>
    internal static double Headroom(double width) => Math.Ceiling(width / 24);

    /// <summary>The clear room below the control of the follow-ups, and above it up to the repository's name.</summary>
    internal const double ControlGap = 24;

    /// <summary>At least 24 screen pixels where a region of this width is fitted to a window 390 wide.</summary>
    internal static double ControlSize(double width) => Math.Max(160, Math.Ceiling(width / 14));

    /// <summary>What the control of the follow-ups takes between a region's circle and its name.</summary>
    internal static double ControlRoom(double width) => ControlSize(width) + (2 * ControlGap);

    private static Box Headed(double width, double height, double region)
    {
        var header = Math.Max(NameHeader, Headroom(width)) + ControlRoom(region);
        return new Box(0, -header, width, header + height);
    }

    /// <summary>Null for a node that is not in the scene, and at the top for a task or plan that does not <see cref="WorldView.Stays">stay</see>.</summary>
    public Mark? Find(string id) => _marks.GetValueOrDefault(id);

    public Region? RegionOf(string repository) => _regions.FirstOrDefault(r => r.Repository == repository);

    /// <summary>The segment of a Specialist, a Board or an Archive control at the top, by the id of its mark; null for any other.</summary>
    public Segment? SegmentOf(string id) => _segments.GetValueOrDefault(id);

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
            layout.Title = TitleOf(within, layout.Bound);
            layout.PlaceProxies(world, within);
            return layout;
        }

        var rows = world.Children(null).Where(n => n.Kind == NodeKind.Repository)
            .Select(repository => (repository.Id, Local: Place(world, repository)))
            .Chunk(RegionsAcross)
            .ToList();
        // With every repository in view the names are as large as the widest row makes them, over a lower row too.
        var widest = rows.Select(row => row.Sum(cell => 2 * cell.Local.Half) + (RegionGap * (row.Length - 1))).DefaultIfEmpty().Max();
        var gap = Math.Max(RegionGap, Headroom(widest)) + ControlRoom(rows.SelectMany(row => row).Select(cell => 2 * cell.Local.Half).DefaultIfEmpty().Max());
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

                var control = new Mark(WorldView.FollowUpsNodeId(repository), cx, y - ControlGap - (ControlSize(size) / 2), ControlSize(size) / 2);
                layout._regions.Add(new Region(repository, new Box(x, y, size, size), Moved(local.Archive, cx, cy), control));
                layout._inner[repository] = new Mark(repository, cx, cy, local.Segments[0].Outer + Clearance(local.Half));
                foreach (var segment in local.Segments)
                {
                    layout._segments[segment.Id] = segment with { X = cx, Y = cy };
                }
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
        // A mend that holds up a step stands in the tree, before it.
        var holding = world.Links.Where(l => IsWait(l.Kind) && ids.Contains(l.To)).Select(l => l.From).ToHashSet(StringComparer.Ordinal);
        var mends = inside.Except(steps).Where(n => holding.Contains(n.Id)).ToList();
        var late = mends.Select(m => m.Id).ToHashSet(StringComparer.Ordinal);
        ids.UnionWith(late);
        var waits = world.Links.Where(l => IsWait(l.Kind) && ids.Contains(l.From) && ids.Contains(l.To)).ToList();
        var written = waits.Where(l => l.Kind == LinkKind.ComesBefore).ToLookup(l => l.To, l => l.From);
        // A split step may be held by a gate that comes after a done part of it. That hold places nothing, or the tree would go round.
        var before = waits.Where(l => l.Kind == LinkKind.ComesBefore || !ComesAfter(written, l.From, l.To)).ToLookup(l => l.To, l => l.From);
        var gates = steps.Where(s => s.Marks.Contains("gate")).Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        var (places, rows, spread, bundles) = PlaneTree.Of([.. steps.Concat(mends).Select(n => n.Id)], before, gates, late);
        var routed = PlaneRouter.Of(places, rows, bundles);
        var high = ((rows == 0 ? 0 : routed.Rows[^1] - routed.Rows[0]) + PlaneTree.RowPitch) / 2;
        foreach (var (id, place) in places)
        {
            marks[id] = new Mark(id, place.X, routed.Rows[place.Row], TaskRadius);
            if (!late.Contains(id))
            {
                _letters.Add(PlaneShape.LetterCircle(marks[id]));
            }
        }

        var between = new Dictionary<(string, string), string>();
        foreach (var link in waits.Where(l => routed.Ways.ContainsKey((l.From, l.To))))
        {
            _ways[link.Id] = routed.Ways[(link.From, link.To)];
            between[(link.From, link.To)] = link.Id;
        }

        _shared.AddRange(routed.Shared.Select(s => (s.Path, (IReadOnlyList<string>)[.. s.Links.Select(l => between[l])])));

        // Anything else a plan holds, such as a mend that has ended, stands in a row beneath its steps, at a size that is named.
        // It goes right and left of the middle in turn, clear of the line that leads out of the steps.
        var rest = inside.Except(steps).Except(mends).ToList();
        var low = high + TaskRadius;
        for (var i = 0; i < rest.Count; i++)
        {
            var x = ((i / 2) + 0.5) * (i % 2 == 0 ? 1 : -1) * TaskPitch;
            marks[rest[i].Id] = new Mark(rest[i].Id, Math.Round(x, 2), Math.Round(low, 2), TaskRadius);
        }

        var halfWide = Math.Max((spread + PlaneTree.ColumnPitch) / 2, ((rest.Count + 1) / 2 * TaskPitch) + BoundPad);
        var halfHigh = high + (rest.Count > 0 ? TaskPitch : 0) + (plan.Owned ? OwnerRoom : 0);
        var (across, down) = (halfWide + CornerRoom, halfHigh + CornerRoom);
        return new Bound(plan.Id, new Box(-across, -down, 2 * across, 2 * down), Square: true);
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

    /// <summary>The room a plan's background keeps about its steps so that none reaches into a rounded corner.</summary>
    private const double CornerRoom = 40;

    public const double OwnerRadius = PartRadius;

    /// <summary>The room a background with an owner keeps above and below its tree, so that the owner clears the top steps.</summary>
    private const double OwnerRoom = 60;
    private const double OwnerTop = 24;
    /// <summary>Half the width of the ring or the label, whichever is wider, which is about 44, and a gap to be seen beside it.</summary>
    private const double OwnerHalfWidth = 64;
    private const double OwnerLabelRoom = LabelRoom;

    /// <summary>How far to a side of the middle the owner may stand to be clear of the lines.</summary>
    private const double OwnerAside = 240;

    /// <summary>
    /// The owner stands at the top of the background: in the middle, or as little to a side as keeps the most lines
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

    /// <summary>The lines between what holds a plan, outside its background, and its steps.</summary>
    private List<(Mark From, Mark To)> FlowLines(WorldView world)
    {
        var lines = new List<(Mark From, Mark To)>();
        if (FlowIn is { Mark: var holder })
        {
            var within = world.Links.Where(l => IsWait(l.Kind) && Find(l.From) is not null).Select(l => l.To).ToHashSet(StringComparer.Ordinal);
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
            var (sideways, upright) = ((box.Width / 2) + ProxyGap + PartRadius, (box.Height / 2) + ProxyGap + PartRadius);
            var (x, y) = within.Kind == NodeKind.Plan ? (box.CentreX, box.CentreY - upright) : (box.CentreX - sideways, box.CentreY);
            FlowIn = new Proxy(holder, holder, new Mark(holder, x, y, PartRadius));
            _proxies.Add(FlowIn);
            var gates = inside.Where(n => within.Kind == NodeKind.Plan && n.Kind == NodeKind.PlanStep && n.Marks.Contains("gate"))
                .Select(n => Find(n.Id)).OfType<Mark>().ToList();
            var leading = gates.Where(g => world.Links.Any(l => IsWait(l.Kind) && l.From == g.Id && Find(l.To) is not null)).ToList();
            foreach (var at in gates)
            {
                var beneath = new Mark($"{holder}@out", box.CentreX, box.CentreY + upright, PartRadius);
                var right = new Mark("", box.CentreX + sideways, at.Y, PartRadius);
                var left = right with { X = box.CentreX - sideways };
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
            if (within.Owned)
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
                var underName = y - PartRadius < box.Y && Math.Abs(x - box.CentreX) < NameHalf + PartRadius;
                // For one whole turn, a place whose line would run through the owner is passed over.
                var overOwner = attempt < turns && Owner is not null && Crosses(new Mark(of, x, y, PartRadius), source, OwnerBox(Owner));
                var overLetter = attempt < turns && !ClearOfLetters(new Mark(of, x, y, PartRadius), source);
                if (!underName && !overOwner && !overLetter && _proxies.All(p => Math.Sqrt(Math.Pow(p.Mark.X - x, 2) + Math.Pow(p.Mark.Y - y, 2)) >= ProxyPitch))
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
                if (row.Count > 1)
                {
                    _abreast.Add(key);
                }

                var middle = new Mark(Bound.Id, box.CentreX, box.CentreY, box.Width / 2);
                var underName = mark with { Y = NameOf(mark).Y + NameOf(mark).Height, R = 0 };
                _joins.Add((link, before ? Straight(underName, middle with { R = middle.R + 3 }) : Straight(middle, mark with { R = mark.R + 3 })));
            }
        }
    }

    /// <summary>The room under the mark of a proxy of a step that is waited on or waits, which its name is written in.</summary>
    internal static Box NameOf(Mark proxy) => new(proxy.X - (NamedPitch / 2), proxy.Y + proxy.R, NamedPitch, LabelRoom);

    /// <summary>
    /// The place whose sides a proxy's name is not to pass, where it shares a row above or below the bound with
    /// others; null for any other proxy.
    /// </summary>
    internal Box? PlaceInRow(Proxy proxy) => _abreast.Contains(proxy.Key) ? NameOf(proxy.Mark) : null;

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
                .OrderBy(place => waiting.Count(w => !Clear(place, w) || !ClearOfLetters(place, w) || _proxies.Any(p => Through(place, w, p.Mark)) || (Owner is not null && Crosses(place, w, OwnerBox(Owner))))
                    + lines.Count(l => Through(l.From, l.To, place)))
                .ThenBy(place => Math.Sqrt(Math.Pow(place.X - highest.X, 2) + Math.Pow(place.Y - highest.Y, 2)) + (2 * Math.Max(0, place.Y - highest.Y)))
                .First();
            _proxies.Add(new Proxy(group.Key, group.Key, chosen));
            _named.Add(group.Key);
            foreach (var link in group)
            {
                var to = Find(link.To)!;
                _across[link.Id] = Bent(chosen, to with { R = to.R + 3 }, [.. _marks.Values, .. _letters, .. _proxies.Select(p => p.Mark)], ExternalBow);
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
        return Clear(from, to) && ClearOfLetters(from, to) && _ways.Values.All(way =>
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

    /// <summary>
    /// Whether a straight line between two marks runs through no step's letter circle, that of the mark it ends at
    /// among them. The one it starts at is left out: <see cref="Leaving"/> draws a gate's line clear of its own.
    /// </summary>
    private bool ClearOfLetters(Mark from, Mark to) =>
        _letters.All(c => c.Id == PlaneShape.LetterCircle(from).Id || !Through(from, to, c with { R = c.R + 3 }));

    /// <summary>
    /// The line from a gate to a mark beyond it: straight, unless that runs through the gate's letter circle, when it
    /// leaves from the foot of the gate and curves to the mark.
    /// </summary>
    internal static string Leaving(Mark gate, Mark beyond)
    {
        var circle = PlaneShape.LetterCircle(gate);
        if (!Through(gate, beyond, circle with { R = circle.R + 3 }))
        {
            return Straight(gate, beyond);
        }

        var down = gate.Y + ((beyond.Y - gate.Y) * 0.6);
        var (dx, dy) = (gate.X - beyond.X, down - beyond.Y);
        var length = Math.Max(1, Math.Sqrt((dx * dx) + (dy * dy)));
        return $"M{PlaneIcons.N(gate.X)} {PlaneIcons.N(gate.Y + gate.R)} Q{PlaneIcons.N(gate.X)} {PlaneIcons.N(down)} "
            + $"{PlaneIcons.N(beyond.X + (dx / length * beyond.R))} {PlaneIcons.N(beyond.Y + (dy / length * beyond.R))}";
    }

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

    /// <summary>
    /// A link at the top: a cubic bent no more than it needs to pass every other mark, to go round the doughnut
    /// and, where that is cheap, to keep off the names of plans and tasks. Where no bend takes it clear and out of the
    /// doughnut, it may instead go round it (see <see cref="Skirt"/>). It ends <paramref name="arrival"/> from the
    /// middle of <paramref name="to"/>. A link of a segment ends at its edge (see <see cref="Docked"/>).
    /// <paramref name="taken"/> is how far the other links between the same two are pushed, so that none lies on
    /// another. A positive push is along (-uy, ux), u being the way from one mark to the other.
    /// </summary>
    internal (string Path, double Push) Around(Mark from, Mark to, double arrival, IReadOnlyList<double> taken)
    {
        var key = (from.Id, to.Id, arrival, string.Join(' ', taken));
        if (_around.TryGetValue(key, out var drawn))
        {
            return drawn;
        }

        if (_segments.ContainsKey(from.Id) || _segments.ContainsKey(to.Id))
        {
            return _around[key] = Docked(from, to, arrival, taken.Count);
        }

        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        var length = Math.Max(1, Math.Sqrt((dx * dx) + (dy * dy)));
        var (ux, uy) = (dx / length, dy / length);
        var region = RegionAt(from.X, from.Y);

        // The disc the doughnut and its words take. A link of the Desk, which is inside it, must cross it, and then
        // passes the segments as it can.
        var disc = region is not null && _inner.TryGetValue(region.Repository, out var inner) ? inner : null;
        if (disc is not null && (Within(from.X, from.Y, disc, disc.R) || Within(to.X, to.Y, disc, disc.R)))
        {
            disc = null;
        }

        var marks = _marks.Values.Concat(_regions.SelectMany(r => new[] { r.Archive, r.FollowUps }))
            .Where(m => m.Id != from.Id && m.Id != to.Id && (disc is null || !_segments.ContainsKey(m.Id))).ToList();
        var words = Words(from.Id, to.Id);
        var least = Math.Min(length * 0.1, BowMost);
        var best = default((double X1, double Y1, double Ax, double Ay, double Bx, double By, double X2, double Y2, double Push, (double X, double Y)[] Points));
        var cost = (Hit: int.MaxValue, Crossed: int.MaxValue, Named: int.MaxValue, Push: double.MaxValue);
        // The best of the bends that stay out of the doughnut.
        var (clear, clearCost) = (best, cost);
        // Past the first clear way, a few more bends are tried for one that keeps off the names too.
        for (var far = 0; far <= 60 && (cost.Hit > 0 || cost.Crossed > 0 || (cost.Named > 0 && far <= 8)); far++)
        {
            foreach (var push in (double[])[least + (far * 40), -least - (far * 40)])
            {
                if (taken.Any(one => Math.Abs(push - one) < 2 * BowMost))
                {
                    continue;
                }

                var (nx, ny) = (-uy * push, ux * push);
                var (ax, ay) = (from.X + (dx / 3) + nx, from.Y + (dy / 3) + ny);
                var (bx, by) = (from.X + (2 * dx / 3) + nx, from.Y + (2 * dy / 3) + ny);
                var (x1, y1) = Toward(from, ax, ay, from.R);
                var (x2, y2) = Toward(to, bx, by, arrival);
                var points = Enumerable.Range(1, 95).Select(i =>
                {
                    var t = i / 96d;
                    var (a, b, c, d) = (Math.Pow(1 - t, 3), 3 * t * (1 - t) * (1 - t), 3 * t * t * (1 - t), t * t * t);
                    return (X: (a * x1) + (b * ax) + (c * bx) + (d * x2), Y: (a * y1) + (b * ay) + (c * by) + (d * y2));
                }).ToArray();
                // Through the doughnut is worse than out of the region.
                var crossed = disc is not null && points.Any(p => Within(p.X, p.Y, disc, disc.R)) ? 2 : points.Any(p => region?.Box.Holds(p.X, p.Y) == false) ? 1 : 0;
                var named = words.Count(box => points.Any(p => box.Holds(p.X, p.Y)));
                var price = (Hit: marks.Count(m => points.Any(p => Within(p.X, p.Y, m, (m.R * 1.2) + BendClearance))), Crossed: crossed, Named: named, Push: Math.Abs(push));
                if (price.CompareTo(cost) < 0)
                {
                    (best, cost) = ((x1, y1, ax, ay, bx, by, x2, y2, push, points), price);
                }

                if (price.Crossed < 2 && price.CompareTo(clearCost) < 0)
                {
                    (clear, clearCost) = ((x1, y1, ax, ay, bx, by, x2, y2, push, points), price);
                }
            }
        }

        // A link that has the doughnut between its ends and meets a mark, or whose best bend crosses it, may go round
        // instead. Whichever way round meets less is drawn.
        if (disc is not null && (cost.Crossed == 2 || (cost.Hit > 0 && Between(from, to, disc))))
        {
            var obstacles = new Obstacles(marks, words);
            var (path, met) = Skirt(from, to, disc, arrival, taken.Count, obstacles);
            if (clear.Points is null || met.CompareTo(obstacles.Price(obstacles.Met(clear.Points))) <= 0)
            {
                return _around[key] = (path, taken.Count);
            }

            best = clear;
        }

        return _around[key] = ($"M{PlaneIcons.N(best.X1)} {PlaneIcons.N(best.Y1)} C{PlaneIcons.N(best.Ax)} {PlaneIcons.N(best.Ay)} {PlaneIcons.N(best.Bx)} {PlaneIcons.N(best.By)} {PlaneIcons.N(best.X2)} {PlaneIcons.N(best.Y2)}", best.Push);

        static bool Between(Mark from, Mark to, Mark disc)
        {
            var (x, y) = (to.X - from.X, to.Y - from.Y);
            var t = Math.Clamp((((disc.X - from.X) * x) + ((disc.Y - from.Y) * y)) / Math.Max(1, (x * x) + (y * y)), 0, 1);
            return Within(from.X + (x * t), from.Y + (y * t), disc, disc.R);
        }

        static bool Within(double x, double y, Mark mark, double r) => Math.Pow(x - mark.X, 2) + Math.Pow(y - mark.Y, 2) < r * r;

        static (double X, double Y) Toward(Mark mark, double x, double y, double by)
        {
            var (tx, ty) = (x - mark.X, y - mark.Y);
            var apart = Math.Max(1, Math.Sqrt((tx * tx) + (ty * ty)));
            return (mark.X + (tx / apart * by), mark.Y + (ty / apart * by));
        }
    }

    /// <summary>
    /// What a way between two marks can meet, by number: first every mark, for a way that passes under it; then every
    /// mark again, for one that passes close, as by the corner of a plan's square; then every name under a mark.
    /// </summary>
    private sealed record Obstacles(IReadOnlyList<Mark> Marks, IReadOnlyList<Box> Names)
    {
        public int Count => (2 * Marks.Count) + Names.Count;

        /// <summary>0 for a mark passed under, 1 for one passed close and 2 for a name.</summary>
        public int Kind(int i) => i < Marks.Count ? 0 : i < 2 * Marks.Count ? 1 : 2;

        public bool Meets(int i, (double X, double Y) p)
        {
            if (Kind(i) == 2)
            {
                return Names[i - (2 * Marks.Count)].Holds(p.X, p.Y);
            }

            var mark = Marks[i % Marks.Count];
            var r = (Kind(i) == 0 ? mark.R : mark.R * 1.2) + BendClearance;
            return Math.Pow(p.X - mark.X, 2) + Math.Pow(p.Y - mark.Y, 2) < r * r;
        }

        public int[] Met(IReadOnlyCollection<(double X, double Y)> line) => [.. Enumerable.Range(0, Count).Where(i => line.Any(p => Meets(i, p)))];

        public (int Hit, int Near, int Named) Price(int[] met) => (met.Count(i => Kind(i) == 0), met.Count(i => Kind(i) == 1), met.Count(i => Kind(i) == 2));
    }

    /// <summary>The straight part of a way round, from a mark to the circle it goes round on, which it reaches at <paramref name="Angle"/>.</summary>
    private sealed record Run(double Angle, (double X, double Y) Start, int[] Met, int Dips, double Length);

    /// <summary>
    /// A link between two things outside the doughnut, round it: straight in to a circle just beyond it, along that,
    /// and straight out. Both ways round are tried, and for each end the angle at which its straight run reaches the
    /// circle. The way that meets the fewest marks is taken, then the fewest names, then one whose runs stay outside
    /// the circle, then the shortest.
    /// </summary>
    private static (string Path, (int Hit, int Near, int Named) Met) Skirt(Mark from, Mark to, Mark disc, double arrival, int nth, Obstacles obstacles)
    {
        var round = disc.R + 20 + (nth * 30);
        (double X, double Y) At(double angle) => (disc.X + (round * Math.Cos(angle)), disc.Y + (round * Math.Sin(angle)));
        var (ins, outs) = (Runs(from, from.R), Runs(to, arrival));
        // What the whole circle meets, and at which angles.
        var circle = Enumerable.Range(0, 126).Select(i => i * Math.Tau / 126).ToList();
        var along = Enumerable.Range(0, obstacles.Count)
            .Select(i => (Item: i, Angles: circle.Where(a => obstacles.Meets(i, At(a))).ToArray()))
            .Where(one => one.Angles.Length > 0).ToList();

        // Each thing met counts once for a way, however many of its three parts meet it.
        var (seen, met, way) = (new int[obstacles.Count], new int[3], 0);
        var best = (In: ins[0], Out: outs[0], Sweep: 0d);
        var cost = (Hit: int.MaxValue, Near: int.MaxValue, Named: int.MaxValue, Dips: int.MaxValue, Length: double.MaxValue);
        foreach (var a in ins)
        {
            foreach (var b in outs)
            {
                var ahead = Turned(b.Angle - a.Angle);
                foreach (var sweep in (double[])[ahead, ahead - Math.Tau])
                {
                    way++;
                    Array.Clear(met);
                    foreach (var i in a.Met)
                    {
                        Count(i);
                    }

                    foreach (var i in b.Met)
                    {
                        Count(i);
                    }

                    foreach (var (i, angles) in along)
                    {
                        if (angles.Any(angle => Turned(sweep < 0 ? a.Angle - angle : angle - a.Angle) <= Math.Abs(sweep)))
                        {
                            Count(i);
                        }
                    }

                    var price = (Hit: met[0], Near: met[1], Named: met[2], Dips: a.Dips + b.Dips, Length: a.Length + b.Length + (round * Math.Abs(sweep)));
                    if (price.CompareTo(cost) < 0)
                    {
                        (best, cost) = ((a, b, sweep), price);
                    }
                }
            }
        }

        var path = new System.Text.StringBuilder($"M{Point(best.In.Start)} L{Point(At(best.In.Angle))}");
        foreach (var (c1, c2, end) in Arc(disc.X, disc.Y, round, best.In.Angle, best.Sweep))
        {
            path.Append($" C{Point(c1)} {Point(c2)} {Point(end)}");
        }

        return (path.Append($" L{Point(best.Out.Start)}").ToString(), (cost.Hit, cost.Near, cost.Named));

        static double Turned(double angle) => ((angle % Math.Tau) + Math.Tau) % Math.Tau;

        void Count(int i)
        {
            if (seen[i] != way)
            {
                seen[i] = way;
                met[obstacles.Kind(i)]++;
            }
        }

        // The runs from a mark, each starting <paramref name="by"/> from its middle. The one along the radius is always among them.
        List<Run> Runs(Mark mark, double by)
        {
            var runs = new List<Run>();
            var own = Math.Atan2(mark.Y - disc.Y, mark.X - disc.X);
            for (var step = -63; step <= 63; step++)
            {
                var angle = own + (step * 0.05);
                var q = At(angle);
                var length = Math.Max(1, Math.Sqrt(Math.Pow(q.X - mark.X, 2) + Math.Pow(q.Y - mark.Y, 2)));
                var start = (X: mark.X + ((q.X - mark.X) / length * by), Y: mark.Y + ((q.Y - mark.Y) / length * by));
                var line = Enumerable.Range(0, 61).Select(i => (X: start.X + ((q.X - start.X) * i / 60d), Y: start.Y + ((q.Y - start.Y) * i / 60d))).ToList();
                var (nearest, begins) = (line.Min(Out), Out(start));
                // A run may cut inside the circle it goes to, but not into the doughnut and its words.
                if (nearest >= Math.Min(disc.R, begins) - 1)
                {
                    runs.Add(new Run(angle, start, obstacles.Met(line), nearest < Math.Min(round, begins) - 1 ? 1 : 0, length - by));
                }
            }

            return runs;
        }

        double Out((double X, double Y) p) => Math.Sqrt(Math.Pow(p.X - disc.X, 2) + Math.Pow(p.Y - disc.Y, 2));
    }

    /// <summary>The cubics that follow a circle from the angle <paramref name="start"/> through <paramref name="sweep"/>.</summary>
    private static IEnumerable<((double X, double Y) C1, (double X, double Y) C2, (double X, double Y) End)> Arc(double cx, double cy, double radius, double start, double sweep)
    {
        var parts = (int)Math.Ceiling(Math.Abs(sweep) / (Math.PI / 4));
        for (var i = 0; i < parts; i++)
        {
            var (a, b) = (start + (sweep * i / parts), start + (sweep * (i + 1) / parts));
            var handle = 4d / 3 * Math.Tan((b - a) / 4) * radius;
            var (p, q) = ((X: cx + (radius * Math.Cos(a)), Y: cy + (radius * Math.Sin(a))), (X: cx + (radius * Math.Cos(b)), Y: cy + (radius * Math.Sin(b))));
            yield return ((p.X - (handle * Math.Sin(a)), p.Y + (handle * Math.Cos(a))), (q.X + (handle * Math.Sin(b)), q.Y - (handle * Math.Cos(b))), q);
        }
    }

    private static string Point((double X, double Y) p) => $"{PlaneIcons.N(p.X)} {PlaneIcons.N(p.Y)}";

    /// <summary>About where the addresses of the plans and tasks are written, under their marks.</summary>
    private List<Box> Words(params string[] but) => [.. _marks.Values
        .Where(m => m.R == TaskRadius && !but.Contains(m.Id))
        .Select(m => new Box(m.X - 100, m.Y + m.R + 8, 200, 40))];

    /// <summary>
    /// A link with a segment at an end. From the Desk it runs straight to the segment's inner side. From outside it
    /// reaches the outer edge near an end of the segment, clear of the words, and goes round the doughnut and its words
    /// as far as it must before it runs straight to the other end. <paramref name="nth"/> links between the two are
    /// already drawn, and this one keeps further out.
    /// </summary>
    private (string Path, double Push) Docked(Mark from, Mark to, double arrival, int nth)
    {
        var back = !_segments.ContainsKey(from.Id);
        var (near, far) = back ? (to, from) : (from, to);
        var segment = _segments[near.Id];
        var other = _segments.GetValueOrDefault(far.Id);
        var (cx, cy) = (segment.X, segment.Y);
        var reach = _inner.Values.First(m => m.X == cx && m.Y == cy).R;

        if (other is null && Math.Sqrt(Math.Pow(far.X - cx, 2) + Math.Pow(far.Y - cy, 2)) < segment.Inner)
        {
            var side = segment.Middle + (nth * 0.05);
            var (ex, ey) = segment.At(segment.Edge - 3, side);
            var end = back ? far.R : arrival;
            var (fx, fy) = (far.X + (end * Math.Cos(side)), far.Y + (end * Math.Sin(side)));
            var (a, b) = back ? ((fx, fy), (ex, ey)) : ((ex, ey), (fx, fy));
            return ($"M{PlaneIcons.N(a.Item1)} {PlaneIcons.N(a.Item2)} L{PlaneIcons.N(b.Item1)} {PlaneIcons.N(b.Item2)}", nth);
        }

        var round = reach + 20 + (nth * 30);
        // The end of a segment a link arrives at is the one that faces where the link comes from.
        double Dock(Segment of, double x, double y) => new[] { of.Middle - (0.45 * of.Sweep), of.Middle + (0.45 * of.Sweep) }
            .MinBy(a => Math.Pow(of.At(of.Outer, a).X - x, 2) + Math.Pow(of.At(of.Outer, a).Y - y, 2));
        var start = Dock(segment, far.X, far.Y);
        var target = other is null ? (far.X, far.Y) : other.At(round, Dock(other, near.X, near.Y));
        var goal = Math.Atan2(target.Item2 - cy, target.Item1 - cx);
        var turn = Math.IEEERemainder(goal - start, Math.Tau);

        var stop = turn;
        if (other is null)
        {
            var marks = _marks.Values.Concat(_regions.SelectMany(r => new[] { r.Archive, r.FollowUps })).Where(m => m.Id != near.Id && m.Id != far.Id && !_segments.ContainsKey(m.Id)).ToList();
            var words = Words(near.Id, far.Id);
            var cost = (Hit: int.MaxValue, Named: int.MaxValue, Turn: double.MaxValue);
            for (var step = -63; step <= 63; step++)
            {
                var swept = step * 0.05;
                var (qx, qy) = segment.At(round, start + swept);
                var line = Enumerable.Range(0, 61).Select(i => (X: qx + ((far.X - qx) * i / 60d), Y: qy + ((far.Y - qy) * i / 60d))).ToList();
                if (line.Any(p => Math.Pow(p.X - cx, 2) + Math.Pow(p.Y - cy, 2) < reach * reach))
                {
                    continue;
                }

                var price = (Hit: marks.Count(m => line.Any(p => Math.Pow(p.X - m.X, 2) + Math.Pow(p.Y - m.Y, 2) < Math.Pow(m.R + BendClearance, 2))),
                    Named: words.Count(box => line.Any(p => box.Holds(p.X, p.Y))), Turn: Math.Abs(swept));
                if (price.CompareTo(cost) < 0)
                {
                    (cost, stop) = (price, swept);
                }
            }
        }

        var first = segment.At(segment.Outer + 3, start);
        var pieces = new List<((double X, double Y)? C1, (double X, double Y)? C2, (double X, double Y) End)> { (null, null, segment.At(round, start)) };
        foreach (var (c1, c2, end) in Arc(cx, cy, round, start, stop))
        {
            pieces.Add((c1, c2, end));
        }

        if (other is null)
        {
            var (qx, qy) = segment.At(round, start + stop);
            var apart = Math.Max(1, Math.Sqrt(Math.Pow(qx - far.X, 2) + Math.Pow(qy - far.Y, 2)));
            var end = back ? far.R : arrival;
            pieces.Add((null, null, (far.X + ((qx - far.X) / apart * end), far.Y + ((qy - far.Y) / apart * end))));
        }
        else
        {
            pieces.Add((null, null, other.At(other.Outer + 3, start + stop)));
        }

        // Written from the end the link leaves.
        if (back)
        {
            var ends = pieces.Select(p => p.End).Prepend(first).ToList();
            first = ends[^1];
            pieces = [.. pieces.Select((p, i) => (p.C2, p.C1, ends[i])).Reverse()];
        }

        var path = new System.Text.StringBuilder($"M{Point(first)}");
        foreach (var (c1, c2, end) in pieces)
        {
            path.Append(c1 is { } one && c2 is { } two ? $" C{Point(one)} {Point(two)} {Point(end)}" : $" L{Point(end)}");
        }

        return (path.ToString(), nth);
    }

    /// <summary>
    /// How far beyond the doughnut a link keeps: past the words as large as they are where a region of this half width is
    /// fitted to the plane of a 1280 x 720 window, and no further than leaves links a way inside the first outer circle.
    /// </summary>
    private static double Clearance(double half)
    {
        var words = Math.Max(Plane.SegmentText, Math.Ceiling(PlaneLabels.Legible * (Headroom(2 * half) + (2 * half)) / FittedHeight));
        // The room of a letter set on a slant reaches further than the letter is high.
        return Math.Clamp(Segment.LabelGap + (1.3 * words) + 8, SegmentLabelRoom, MostClearance);
    }

    /// <summary>One repository, drawn about (0, 0).</summary>
    private sealed record Local(List<Mark> Marks, Mark Archive, IReadOnlyList<Segment> Segments, double Half);

    /// <summary>
    /// The doughnut round a Desk, its size from the number of segments alone. With a Specialist the boards and the
    /// Archive control stand side by side at the bottom, the control on the right, and the Specialists fill the rest
    /// from the left round over the top. With none the fixtures are spread evenly, the control at the bottom.
    /// </summary>
    private static List<Segment> Doughnut(IReadOnlyList<string> specialists, IReadOnlyList<string> boards, string archive)
    {
        List<string> fixtures = [.. boards, archive];
        var count = specialists.Count + fixtures.Count;
        var sweep = specialists.Count == 0
            ? Math.Min(Math.PI, Math.Tau / count) - FixtureGap
            : (Math.Tau - ((count - 2) * SegmentGap) - (2 * FixtureGap)) / count;
        var middle = Math.Max(LeastHole + (DoughnutThickness / 2), DoughnutThickness / 2 / Math.Sin(sweep / 2));
        var (inner, outer) = (middle - (DoughnutThickness / 2), middle + (DoughnutThickness / 2));
        Segment At(string id, double from, bool fixture) => new(id, 0, 0, from, from + sweep, inner, fixture ? outer - FixtureThickness : inner, outer);

        if (specialists.Count == 0)
        {
            return [.. fixtures.Select((id, i) => At(id, (Math.PI / 2) + (Math.Tau * ((i + 1) % count) / count) - (sweep / 2), fixture: true))];
        }

        // Angles grow clockwise, so the left end of the fixtures at the bottom is their greatest.
        var left = (Math.PI / 2) + (((fixtures.Count * sweep) + ((fixtures.Count - 1) * SegmentGap)) / 2);
        return
        [
            .. fixtures.Select((id, i) => At(id, left - sweep - (i * (sweep + SegmentGap)), fixture: true)),
            .. specialists.Select((id, i) => At(id, left + FixtureGap + (i * (sweep + SegmentGap)), fixture: false)),
        ];
    }

    private static Local Place(WorldView world, WorldNode repository)
    {
        var inside = world.Children(repository.Id).ToList();
        var marks = new List<Mark> { new(repository.Id, 0, 0, CentreRadius) };
        marks.AddRange(inside.Where(n => n.Kind == NodeKind.Desk).Select(desk => new Mark(desk.Id, 0, 0, CentreRadius)));
        var held = inside.Where(n => n.Kind == NodeKind.Desk).SelectMany(desk => world.Children(desk.Id)).ToList();

        var control = $"{repository.Id}/@archive";
        var segments = Doughnut(
            [.. held.Where(n => n.Kind == NodeKind.Specialist).Select(n => n.Id)],
            [.. inside.Where(n => n.Kind == NodeKind.Board).Select(n => n.Id)],
            control);
        // A segment's mark is the circle in the middle of what is drawn of it, for what asks where it is.
        var standing = segments.Select(s =>
        {
            var (x, y) = Polar((s.Edge + s.Outer) / 2, s.Middle);
            return new Mark(s.Id, x, y, (s.Outer - s.Edge) / 2);
        }).ToList();
        var archive = standing.Single(m => m.Id == control);
        marks.AddRange(standing.Where(m => m.Id != control));
        var reach = segments[0].Outer + SegmentLabelRoom;

        var placed = InOrder(world, repository.Id, [.. held.Where(n => n.Kind == NodeKind.Plan && world.Stays(n)), .. inside.Where(n => n.Kind == NodeKind.Task && world.Stays(n))]);
        if (placed.All(unit => unit.Members.Count == 1))
        {
            Circles([.. placed.Select(unit => unit.Members[0])], reach + FirstStep, marks);
        }
        else
        {
            marks.AddRange(PlaneGroups.Of(placed, reach + FirstStep).Select(one =>
            {
                var (x, y) = Polar(one.Radius, one.Angle);
                return new Mark(one.Id, x, y, TaskRadius);
            }));
        }

        var extent = marks.Max(m => Math.Sqrt((m.X * m.X) + (m.Y * m.Y)) + m.R);
        var half = Math.Ceiling(Math.Max(extent + RegionMargin, reach + (RegionMargin / 2)));
        return new Local(marks, archive, segments, Math.Max(SmallestRegion / 2, half));
    }

    /// <summary>
    /// The plans and the tasks of no plan in the order they take their places. The order of age is total, so that one
    /// world gives one picture: by the date and time a task's id begins with, a plan taking the earliest among the tasks
    /// inside it and one with none yet counting as the newest; then by the number of the address; then by id. Plans that
    /// wait on one another, directly or through others, are one group, which comes where the oldest of them would, each
    /// after those it waits on. In a cycle of waits the oldest of it goes first. Every other mark is a group of one.
    /// </summary>
    private static List<PlaneGroups.Unit> InOrder(WorldView world, string repository, List<WorldNode> nodes)
    {
        var age = nodes.ToDictionary(n => n.Id, n => (Made: Made(world, n), Number: Addresses.Parse(n.Address)?.Number ?? 0, n.Id));
        var oldestFirst = nodes.OrderBy(n => age[n.Id].Made, StringComparer.Ordinal).ThenBy(n => age[n.Id].Number).ThenBy(n => n.Id, StringComparer.Ordinal).ToList();

        // The waits the drawn lines are chosen from, so that a group and its links agree.
        var waitsOn = oldestFirst.ToDictionary(n => n.Id, _ => new HashSet<string>(StringComparer.Ordinal));
        var waitedOnBy = oldestFirst.ToDictionary(n => n.Id, _ => new HashSet<string>(StringComparer.Ordinal));
        foreach (var link in world.Links.Where(l => l.State != LinkState.Done && BetweenSteps(world, l)))
        {
            var (from, to) = (world.Find(link.From)!.Parent, world.Find(link.To)!.Parent);
            if (from is not null && to is not null && from != to && waitsOn.ContainsKey(from) && waitsOn.ContainsKey(to))
            {
                waitsOn[to].Add(from);
                waitedOnBy[from].Add(to);
            }
        }

        static HashSet<string> Reached(string start, Dictionary<string, HashSet<string>> next, HashSet<string> among)
        {
            var reached = new HashSet<string>(StringComparer.Ordinal) { start };
            var pending = new Stack<string>([start]);
            while (pending.TryPop(out var id))
            {
                foreach (var to in next[id].Where(to => among.Contains(to) && reached.Add(to)))
                {
                    pending.Push(to);
                }
            }

            return reached;
        }

        var both = oldestFirst.ToDictionary(n => n.Id, n => waitsOn[n.Id].Union(waitedOnBy[n.Id]).ToHashSet(StringComparer.Ordinal));
        var all = both.Keys.ToHashSet(StringComparer.Ordinal);
        var units = new List<PlaneGroups.Unit>();
        var done = new HashSet<string>(StringComparer.Ordinal);
        foreach (var oldest in oldestFirst.Where(n => !done.Contains(n.Id)))
        {
            var group = Reached(oldest.Id, both, all);
            done.UnionWith(group);
            var members = new List<string>();
            while (group.Count > 0)
            {
                // The oldest of those that wait on nothing left which does not also wait on them.
                var next = oldestFirst.First(n => group.Contains(n.Id) && Reached(n.Id, waitsOn, group).IsSubsetOf(Reached(n.Id, waitedOnBy, group)));
                members.Add(next.Id);
                group.Remove(next.Id);
            }

            var waits = members.SelectMany((to, i) => members.Select((from, j) => (From: j, To: i)).Where(w => waitsOn[to].Contains(members[w.From])));
            units.Add(new PlaneGroups.Unit(members, [.. waits]));
        }

        return units;

        static string Made(WorldView world, WorldNode node)
        {
            static string Stamp(string taskId) => taskId.Length > 13 ? taskId[..13] : taskId;
            if (node.Kind == NodeKind.Task)
            {
                return Stamp(node.TaskId ?? "");
            }

            var inside = world.Children(node.Id).SelectMany(child => world.Children(child.Id).Prepend(child));
            return inside.Where(n => n is { Kind: NodeKind.Task, TaskId: not null }).Select(n => Stamp(n.TaskId!)).Min(StringComparer.Ordinal) ?? "~";
        }
    }

    /// <summary>
    /// Marks none of which is in a group, on as few circles round the doughnut as hold them, the first innermost, of radius
    /// <paramref name="nearest"/>, each circle filled in proportion to what it holds and spread evenly. A circle begins at
    /// the place nearest the last of the one inside it, the first at the top, and goes round clockwise, so that neighbours
    /// in the order are neighbours on the picture.
    /// </summary>
    private static void Circles(List<string> nodes, double nearest, List<Mark> marks)
    {
        var capacities = new List<int>();
        while (capacities.Sum() < nodes.Count)
        {
            capacities.Add((int)Math.Floor(Math.Tau * (nearest + (capacities.Count * CircleStep)) / CirclePitch));
        }

        var total = capacities.Sum();
        var (placed, room, last) = (0, 0, -Math.PI / 2);
        for (var circle = 0; circle < capacities.Count; circle++)
        {
            room += capacities[circle];
            var here = (int)Math.Round((double)nodes.Count * room / total, MidpointRounding.AwayFromZero) - placed;
            var step = Math.Tau / Math.Max(1, here);
            var start = circle == 0 ? -Math.PI / 2 : last;
            for (var place = 0; place < here; place++)
            {
                last = start + (step * place);
                var (x, y) = Polar(nearest + (circle * CircleStep), last);
                marks.Add(new Mark(nodes[placed++], x, y, TaskRadius));
            }
        }
    }

    private static (double X, double Y) Polar(double radius, double angle) =>
        (Math.Round(radius * Math.Cos(angle), 2), Math.Round(radius * Math.Sin(angle), 2));
}
