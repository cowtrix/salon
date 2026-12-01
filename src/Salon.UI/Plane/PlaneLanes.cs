using Salon.Core;

namespace Salon.UI.Plane;

/// <summary>The way a link is drawn in a lane outside a task's ring of parts, and how far from the ring's centre its lane is.</summary>
public sealed record Route(string Path, double Lane);

/// <summary>
/// Where the send-backs and reviews between the parts of a task's ring are drawn: each out from the part it leaves,
/// round the outside of the ring in a lane, and in to the part it reaches. A lane is outside every mark, and the
/// parts' names stand inside the ring, so none runs under either. Each end at a part has a way in of its own, and
/// two links share a lane only where no part lies between both, so no two lie on one another. They cross where
/// their parts do.
/// </summary>
public static class PlaneLanes
{
    /// <summary>How far outside a part's circle all that is drawn of the part ends: the ring of what it holds and its signs.</summary>
    public const double Clear = 13;

    /// <summary>How far outside a part's circle an arrow ends at a part with no ring about it.</summary>
    public const double Near = 3;

    /// <summary>The room between the furthest a part reaches and the first lane, for a corner and an arrow's head.</summary>
    private const double Lead = 26;

    public const double Spacing = 18;

    private const double Corner = 10;

    /// <summary>The widest step between two ways into one part, and how far to a side of its middle the furthest may be.</summary>
    private const double PortStep = 20;
    private const double PortSpread = 0.85;

    public static bool InLanes(LinkKind kind) => kind is LinkKind.SendsBack or LinkKind.Reviews;

    /// <summary>
    /// The circles of the signs on a part's mark, from its centre, as <c>PlaneMark</c> draws them: its state at the
    /// upper right, that it waits on the human at the lower right, and that it has stalled at the upper left.
    /// </summary>
    public static IEnumerable<(double X, double Y, double R)> Signs(WorldNode part, double r)
    {
        var (at, size) = (r * 0.72, 8 * Math.Clamp(r / 28, 0.45, 2.2));
        yield return (at, -at, size);
        if (part.WaitsOnHuman && part.State != NodeState.AwaitingHuman)
        {
            yield return (at, at, size);
        }

        if (part.Stalled)
        {
            yield return (-at, -at, size);
        }
    }

    /// <param name="ring">The parts of the ring in order clockwise from the left, all about (0, 0) at one distance.</param>
    /// <param name="parts">For each of the ring, whether a ring of what it holds is drawn about it, and the signs on it.</param>
    /// <param name="links">The links to draw, each between two different parts of the ring by their places in it.</param>
    internal static Dictionary<string, Route> Of(IReadOnlyList<Mark> ring, IReadOnlyList<(bool Held, List<(double X, double Y, double R)> Signs)> parts, IReadOnlyList<(string Id, int From, int To)> links)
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
        var first = radius + ring.Max(m => m.R) + Clear + Lead;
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
            var (near, clear) = (At(part, aside, ring[part].R), At(part, aside, ring[part].R + Clear));
            var covered = Enumerable.Range(0, 9).Select(n => near.Out + ((clear.Out - near.Out) * n / 8)).Any(out_ => OnSign(part, near.Angle, out_, 1.5));
            return covered ? clear : near;
        }

        // An arrow ends just off the part's circle, and further off where a ring or a sign would cover its head.
        (double Angle, double Out) Arrival(int part, double aside)
        {
            var near = At(part, aside, ring[part].R + Near);
            return parts[part].Held || OnSign(part, near.Angle, near.Out, 3) ? At(part, aside, ring[part].R + Clear) : near;
        }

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
            return parts[part].Signs.Any(s => Math.Sqrt(Math.Pow(x - s.X, 2) + Math.Pow(y - s.Y, 2)) < s.R + room);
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
