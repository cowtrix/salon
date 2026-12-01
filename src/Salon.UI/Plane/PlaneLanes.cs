using Salon.Core;

namespace Salon.UI.Plane;

/// <summary>The way a link is drawn in a lane outside a task's ring of parts, and how far from the ring's centre its lane is.</summary>
public sealed record Route(string Path, double Lane);

/// <summary>
/// Where the send-backs and reviews between the steps of a task's ring are drawn: each out from the step it leaves,
/// round the outside of the ring in a lane, and in to the step it reaches. A lane is outside every mark, so none
/// runs under one. Each end at a step has a way in of its own, and two links share a lane only where no step lies
/// between both, so no two lie on one another. They cross where their steps do.
/// </summary>
public static class PlaneLanes
{
    /// <summary>The room between where the furthest arrow ends and the first lane, for a corner and the arrow's head.</summary>
    private const double Lead = 24;

    public const double Spacing = 18;

    private const double Corner = 10;

    /// <summary>The widest step between two ways into one part, and how far to a side of its middle the furthest may be.</summary>
    private const double PortStep = 20;
    private const double PortSpread = 0.85;

    public static bool InLanes(LinkKind kind) => kind is LinkKind.SendsBack or LinkKind.Reviews;

    /// <param name="ring">The steps of the ring in order clockwise from the left, all about (0, 0) at one distance.</param>
    /// <param name="signs">For each of the ring, the signs on it.</param>
    /// <param name="links">The links to draw, each between two different steps of the ring by their places in it.</param>
    internal static Dictionary<string, Route> Of(IReadOnlyList<Mark> ring, IReadOnlyList<List<PlacedSign>> signs, IReadOnlyList<(string Id, int From, int To)> links)
    {
        var routes = new Dictionary<string, Route>(StringComparer.Ordinal);
        if (links.Count == 0)
        {
            return routes;
        }

        // The shortest innermost; each above every one already laid that it meets.
        var lane = new int[links.Count];
        var laid = new List<int>();
        foreach (var i in Enumerable.Range(0, links.Count).OrderBy(i => Math.Abs(links[i].To - links[i].From))
            .ThenBy(i => Low(i)).ThenBy(i => links[i].Id, StringComparer.Ordinal))
        {
            lane[i] = laid.Where(o => Low(o) <= High(i) && Low(i) <= High(o)).Select(o => lane[o] + 1).DefaultIfEmpty(0).Max();
            laid.Add(i);
        }

        // At each part, those toward the start of the ring come in on that side of it, and of those on one side the
        // further out is the further from the way it goes, so that it crosses none of the others there.
        var port = new Dictionary<(int Link, int Part), double>();
        for (var part = 0; part < ring.Count; part++)
        {
            var here = Enumerable.Range(0, links.Count).Where(i => links[i].From == part || links[i].To == part)
                .Select(i => (Link: i, Back: links[i].From + links[i].To - part < part))
                .OrderByDescending(e => e.Back).ThenBy(e => e.Back ? lane[e.Link] : -lane[e.Link]).ToList();
            var step = here.Count < 2 ? 0 : Math.Min(PortStep, 2 * PortSpread * ring[part].R / (here.Count - 1));
            for (var n = 0; n < here.Count; n++)
            {
                port[(here[n].Link, part)] = (n - ((here.Count - 1) / 2d)) * step;
            }
        }

        var radius = Math.Sqrt((ring[0].X * ring[0].X) + (ring[0].Y * ring[0].Y));
        var first = radius + ring.Max(m => PlaneShape.Arrival(PlaneShape.HeldReach(m.R))) + Lead;
        for (var i = 0; i < links.Count; i++)
        {
            var (id, from, to) = links[i];
            var far = Math.Round(first + (lane[i] * Spacing), 2);
            routes[id] = new Route(Path(Start(from, port[(i, from)]), Arrival(to, port[(i, to)]), far), far);
        }

        return routes;

        int Low(int i) => Math.Min(links[i].From, links[i].To);
        int High(int i) => Math.Max(links[i].From, links[i].To);

        // A link leaves from the part's own circle, as every link does, unless a sign of the part lies on its way out.
        (double Angle, double Out) Start(int part, double aside)
        {
            var (near, clear) = (At(part, aside, ring[part].R), At(part, aside, PlaneShape.HeldReach(ring[part].R) + 1));
            var covered = Enumerable.Range(0, 17).Select(n => near.Out + ((clear.Out - near.Out) * n / 16)).Any(out_ => OnSign(part, near.Angle, out_, 1.5));
            return covered ? clear : near;
        }

        // An arrow ends just past all that is drawn about the part, so that the whole of its head is seen.
        (double Angle, double Out) Arrival(int part, double aside) =>
            At(part, aside, PlaneShape.Arrival(PlaneShape.HeldReach(ring[part].R)));

        // The point of a way into a part that is a distance from the part's centre: its angle from the ring's centre,
        // and its distance from that.
        (double Angle, double Out) At(int part, double aside, double distance)
        {
            var turn = Math.Asin(aside / radius);
            return (Math.Atan2(ring[part].Y, ring[part].X) + turn, (radius * Math.Cos(turn)) + Math.Sqrt((distance * distance) - (aside * aside)));
        }

        bool OnSign(int part, double angle, double out_, double room)
        {
            var (x, y) = ((out_ * Math.Cos(angle)) - ring[part].X, (out_ * Math.Sin(angle)) - ring[part].Y);
            return signs[part].Any(s => Math.Sqrt(Math.Pow(x - s.X, 2) + Math.Pow(y - s.Y, 2)) < s.R + room);
        }
    }

    private static string Path((double Angle, double Out) from, (double Angle, double Out) to, double lane)
    {
        // Angles counted from straight left, so that no way round passes the gap the flow comes in by.
        var (a, b) = (FromLeft(from.Angle), FromLeft(to.Angle));
        var way = b > a ? 1 : -1;
        var corner = Math.Min(Corner, Math.Abs(b - a) * lane / 3);
        var turn = corner / lane;
        var large = Math.Abs(b - a) - (2 * turn) > Math.PI ? 1 : 0;
        return $"M{At(from.Out, from.Angle)} L{At(lane - corner, from.Angle)} Q{At(lane, from.Angle)} {At(lane, from.Angle + (way * turn))} "
            + $"A{PlaneIcons.N(lane)} {PlaneIcons.N(lane)} 0 {large} {(way > 0 ? 1 : 0)} {At(lane, to.Angle - (way * turn))} "
            + $"Q{At(lane, to.Angle)} {At(lane - corner, to.Angle)} L{At(to.Out, to.Angle)}";

        static double FromLeft(double angle) => (angle + (3 * Math.PI)) % (2 * Math.PI);

        static string At(double r, double angle) => $"{PlaneIcons.N(r * Math.Cos(angle))} {PlaneIcons.N(r * Math.Sin(angle))}";
    }
}
