using Salon.Core;

namespace Salon.UI.Plane;

public enum ZoomBand
{
    Far,
    Middle,
    Near,
}

/// <summary>A rectangle of the plane, in the plane's own units.</summary>
public readonly record struct Box(double X, double Y, double Width, double Height)
{
    public double CentreX => X + (Width / 2);

    public double CentreY => Y + (Height / 2);

    public bool Holds(double x, double y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
}

/// <summary>
/// Where a node is drawn: a circle. One that is <see cref="Over"/> is drawn only while the thing it sits inside is
/// opened out, above the picture, and may cover its neighbours.
/// </summary>
public sealed record Mark(string Id, double X, double Y, double R, bool Over = false);

/// <summary>A repository's cell: its marks for what does not fit, and how many things each stands for.</summary>
public sealed record Region(string Repository, Box Box, Mark More, int MoreCount, Mark Earlier, int EarlierCount);

/// <summary>
/// Where everything in a world is drawn on the plane. Worked out, never simulated: a fresh layout of the same
/// world is always the same, and a layout made from the one before keeps every live task in its slot.
/// </summary>
public sealed class PlaneLayout
{
    public const double RegionSize = 2400;
    public const double RegionGap = 200;
    public const int RegionsAcross = 4;
    public const int Slots = 48;
    public const int BandPlaces = 20;
    public const double SlotRadius = 110;
    public const double CentreRadius = 100;

    /// <summary>The zoom at which the middle band begins, and the one at which the near band does.</summary>
    public const double MiddleFrom = 0.15;
    public const double NearFrom = 0.7;

    private const double BandRadius = 1060;
    private const double BandMarkRadius = 24;
    private const double BoardRing = 160;
    private const double BoardRadius = 26;
    private const double PartRing = 64;
    private const double PartRadius = 24;

    private static readonly (int Count, double Radius)[] Rings = [(8, 330), (16, 600), (24, 870)];

    private readonly Dictionary<string, Mark> _marks = [];
    private readonly Dictionary<string, int> _slots = [];
    private readonly Dictionary<string, int> _band = [];
    private readonly List<Region> _regions = [];

    private PlaneLayout()
    {
    }

    public static PlaneLayout Empty { get; } = new();

    public IReadOnlyList<Region> Regions => _regions;

    public IReadOnlyCollection<Mark> Marks => _marks.Values;

    /// <summary>The whole picture, for the furthest the view may zoom out.</summary>
    public Box Bounds => _regions.Count == 0
        ? new Box(0, 0, RegionSize, RegionSize)
        : new Box(0, 0, _regions.Max(r => r.Box.X + r.Box.Width), _regions.Max(r => r.Box.Y + r.Box.Height));

    /// <summary>Null for a node that has no place of its own: a task behind "more" or "earlier", or a part of one.</summary>
    public Mark? Find(string id) => _marks.GetValueOrDefault(id);

    public Region? RegionOf(string repository) => _regions.FirstOrDefault(r => r.Repository == repository);

    /// <summary>The region a point of the plane is in, or the nearest when it is in none.</summary>
    public Region? RegionAt(double x, double y) =>
        _regions.FirstOrDefault(r => r.Box.Holds(x, y)) ?? _regions.MinBy(r => Math.Pow(r.Box.CentreX - x, 2) + Math.Pow(r.Box.CentreY - y, 2));

    /// <summary>The slot a live task holds, counted from the innermost ring; null when it has none.</summary>
    public int? SlotOf(string taskNodeId) => _slots.TryGetValue(taskNodeId, out var slot) ? slot : null;

    public static ZoomBand Band(double zoom) => zoom < MiddleFrom ? ZoomBand.Far : zoom < NearFrom ? ZoomBand.Middle : ZoomBand.Near;

    public static PlaneLayout Of(WorldView world, PlaneLayout? before = null)
    {
        var layout = new PlaneLayout();
        var index = 0;
        foreach (var repository in world.Children(null).Where(n => n.Kind == NodeKind.Repository))
        {
            var box = new Box(
                index % RegionsAcross * (RegionSize + RegionGap),
                index / RegionsAcross * (RegionSize + RegionGap),
                RegionSize,
                RegionSize);
            index++;
            layout.Place(world, repository, box, before);
        }

        return layout;
    }

    private void Place(WorldView world, WorldNode repository, Box box, PlaneLayout? before)
    {
        var (cx, cy) = (box.CentreX, box.CentreY);
        var inside = world.Children(repository.Id).ToList();
        _marks[repository.Id] = new Mark(repository.Id, cx, cy, CentreRadius);
        foreach (var desk in inside.Where(n => n.Kind == NodeKind.Desk))
        {
            _marks[desk.Id] = new Mark(desk.Id, cx, cy, CentreRadius);
        }

        var boards = inside.Where(n => n.Kind == NodeKind.Board).ToList();
        for (var i = 0; i < boards.Count; i++)
        {
            var (x, y) = Around(cx, cy, BoardRing, i, Math.Max(boards.Count, 6));
            _marks[boards[i].Id] = new Mark(boards[i].Id, x, y, BoardRadius);
        }

        var tasks = inside.Where(n => n.Kind == NodeKind.Task).ToList();
        var more = PlaceLive(world, [.. tasks.Where(t => t.Live)], cx, cy, before);
        var earlier = PlaceFinished(world, [.. tasks.Where(t => !t.Live)], cx, cy, before);
        var (mx, my) = Polar(cx, cy, BandRadius, 20);
        var (ex, ey) = Polar(cx, cy, BandRadius, 160);
        _regions.Add(new Region(
            repository.Id,
            box,
            new Mark($"{repository.Id}/@more", mx, my, 34),
            more,
            new Mark($"{repository.Id}/@earlier", ex, ey, 34),
            earlier));
    }

    /// <summary>Gives each live task a slot and answers how many were left without one.</summary>
    private int PlaceLive(WorldView world, List<WorldNode> live, double cx, double cy, PlaneLayout? before)
    {
        var free = new SortedSet<int>(Enumerable.Range(0, Slots));
        var unplaced = new List<WorldNode>();
        foreach (var task in live)
        {
            if (before is not null && before._slots.TryGetValue(task.Id, out var kept) && free.Remove(kept))
            {
                _slots[task.Id] = kept;
            }
            else
            {
                unplaced.Add(task);
            }
        }

        // The world gives the newest first; the oldest takes the lowest slot, as it would have when it arrived.
        unplaced.Reverse();
        var left = 0;
        foreach (var task in unplaced)
        {
            if (free.Count == 0)
            {
                left++;
                continue;
            }

            _slots[task.Id] = free.Min;
            free.Remove(free.Min);
        }

        foreach (var task in live)
        {
            if (_slots.TryGetValue(task.Id, out var slot))
            {
                var (x, y) = SlotCentre(cx, cy, slot);
                _marks[task.Id] = new Mark(task.Id, x, y, SlotRadius);
                PlaceParts(world, task.Id, x, y, PartRing, PartRadius, over: false);
            }
        }

        return left;
    }

    /// <summary>Gives the newest finished tasks a place in the band and answers how many are behind "earlier".</summary>
    private int PlaceFinished(WorldView world, List<WorldNode> finished, double cx, double cy, PlaneLayout? before)
    {
        var byId = finished.ToDictionary(t => t.Id);
        var places = new string?[BandPlaces];
        if (before is not null)
        {
            foreach (var (id, place) in before._band)
            {
                if (byId.ContainsKey(id))
                {
                    places[place] = id;
                }
            }
        }

        var placed = places.OfType<string>().ToHashSet();
        foreach (var task in finished.Where(t => !placed.Contains(t.Id)).OrderByDescending(When).ThenBy(t => t.Id, StringComparer.Ordinal))
        {
            var at = Array.IndexOf(places, null);
            if (at < 0)
            {
                // The band is full: the task takes the place of the oldest mark, if it is newer than that one.
                at = Enumerable.Range(0, BandPlaces).MinBy(i => When(byId[places[i]!]));
                if (When(task) <= When(byId[places[at]!]))
                {
                    continue;
                }
            }

            places[at] = task.Id;
        }

        for (var place = 0; place < BandPlaces; place++)
        {
            if (places[place] is not { } id)
            {
                continue;
            }

            _band[id] = place;
            var (x, y) = Polar(cx, cy, BandRadius, 30 + (place * 120d / (BandPlaces - 1)));
            _marks[id] = new Mark(id, x, y, BandMarkRadius);
            PlaceParts(world, id, x, y, 80, 18, over: true);
        }

        return finished.Count - _band.Keys.Count(byId.ContainsKey);

        static DateTimeOffset When(WorldNode task) => task.ChangedAt ?? DateTimeOffset.MinValue;
    }

    /// <summary>A task's parts on a circle inside it, in the order given, and each agent's attempts around the agent.</summary>
    private void PlaceParts(WorldView world, string taskId, double cx, double cy, double ring, double radius, bool over)
    {
        var parts = world.Children(taskId).ToList();
        var r = Math.Min(radius, 0.8 * Math.PI * ring / Math.Max(parts.Count, 1));
        for (var i = 0; i < parts.Count; i++)
        {
            var (x, y) = Around(cx, cy, ring, i, parts.Count);
            _marks[parts[i].Id] = new Mark(parts[i].Id, x, y, r, over);
            var attempts = world.Children(parts[i].Id).ToList();
            for (var a = 0; a < attempts.Count; a++)
            {
                var (ax, ay) = Around(x, y, r * 2.4, a, Math.Max(attempts.Count, 6));
                _marks[attempts[a].Id] = new Mark(attempts[a].Id, ax, ay, r * 0.55, Over: true);
            }
        }
    }

    private static (double X, double Y) SlotCentre(double cx, double cy, int slot)
    {
        var first = 0;
        for (var ring = 0; ring < Rings.Length; ring++)
        {
            var (count, radius) = Rings[ring];
            if (slot < first + count)
            {
                // Each ring is turned half a step from the one inside it, so slots do not line up along a spoke.
                return Polar(cx, cy, radius, -90 + ((slot - first + (ring * 0.5)) * 360d / count));
            }

            first += count;
        }

        throw new ArgumentOutOfRangeException(nameof(slot));
    }

    private static (double X, double Y) Around(double cx, double cy, double radius, int index, int of) =>
        Polar(cx, cy, radius, -90 + (index * 360d / of));

    private static (double X, double Y) Polar(double cx, double cy, double radius, double degrees)
    {
        var angle = degrees * Math.PI / 180;
        return (Math.Round(cx + (radius * Math.Cos(angle)), 2), Math.Round(cy + (radius * Math.Sin(angle)), 2));
    }
}
