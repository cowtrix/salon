namespace Salon.UI.Plane;

/// <summary>
/// The outer circles of a repository where plans wait on one another. A group of such plans is a rigid patch of places on
/// one circle or on neighbouring ones, and each other plan or task is a patch of one place. The patches are packed from
/// the inside in the order given, round as few circles as hold them, and the room left is shared between them. It is
/// worked out from the arguments alone, so that one world gives one picture.
/// </summary>
internal sealed class PlaneGroups
{
    /// <summary>A group in the order of its waits, each wait from the member waited on to the one that waits.</summary>
    internal sealed record Unit(IReadOnlyList<string> Members, IReadOnlyList<(int From, int To)> Waits);

    /// <summary>The largest group every order of whose members is tried.</summary>
    private const int EveryOrder = 6;

    /// <summary>The largest group whose order is bettered by exchanging two members at a time.</summary>
    private const int Bettered = 24;

    /// <summary>More than rounding a mark's place can take from a distance.</summary>
    private const double Slip = 0.1;

    private const double Top = -Math.PI / 2;

    private readonly double _nearest;
    private readonly IReadOnlyList<Unit> _units;
    private readonly Dictionary<(int Unit, int Circle), List<Patch>> _patches = [];

    private PlaneGroups(IReadOnlyList<Unit> units, double nearest) => (_units, _nearest) = (units, nearest);

    /// <summary>
    /// How patches take their places. In order: none before the one ahead of it. Filled: the groups so, and another mark
    /// in the first room there is. Packed: every patch in the first room, the narrowest arrangement of it first.
    /// </summary>
    private enum Way
    {
        InOrder,
        Filled,
        Packed,
    }

    /// <summary>A place of a patch: so many circles out from its innermost, and turned from its middle.</summary>
    private readonly record struct Spot(int Row, double Angle);

    /// <summary>Which arrangement of a group is the better, the least first.</summary>
    private readonly record struct Cost(int TooFar, int Through, long Total, long Longest, int Backwards, string Order) : IComparable<Cost>
    {
        public int CompareTo(Cost other) =>
            (TooFar, Through, Total, Longest, Backwards).CompareTo((other.TooFar, other.Through, other.Total, other.Longest, other.Backwards)) is var by && by != 0
                ? by
                : string.CompareOrdinal(Order, other.Order);
    }

    /// <summary>An arrangement of a unit: its member i stands at <c>At[i]</c>.</summary>
    private sealed record Patch(Spot[] At, int Rows, Cost Cost)
    {
        public double Span => At.Max(s => s.Angle) - At.Min(s => s.Angle);
    }

    /// <summary>A unit in its place; <see cref="Rank"/> is how many of its arrangements on that circle are better.</summary>
    private sealed class Placed(int circle, int rank, Patch patch, double turn)
    {
        public int Circle { get; } = circle;

        public int Rank { get; } = rank;

        public Patch Patch { get; } = patch;

        public double Turn { get; set; } = turn;
    }

    /// <summary>Where each member of the units stands, the first circle of radius <paramref name="nearest"/>.</summary>
    public static IEnumerable<(string Id, double Radius, double Angle)> Of(IReadOnlyList<Unit> units, double nearest)
    {
        var groups = new PlaneGroups(units, nearest);
        var placed = groups.Placing();
        groups.Share(placed);
        return placed.SelectMany((one, u) => one.Patch.At.Select((spot, i) => (units[u].Members[i], groups.Radius(one.Circle + spot.Row), one.Turn + spot.Angle)));
    }

    private double Radius(int circle) => _nearest + (circle * PlaneLayout.CircleStep);

    private int Capacity(int circle) => (int)Math.Floor(Math.Tau * Radius(circle) / PlaneLayout.CirclePitch);

    /// <summary>
    /// The units on as few circles as hold them, and on those with the most room between them along the circles, which
    /// fills the circles about alike.
    /// </summary>
    private List<Placed> Placing()
    {
        var marks = _units.Sum(u => u.Members.Count);
        var circles = 1;
        while (Enumerable.Range(0, circles).Sum(Capacity) < marks)
        {
            circles++;
        }

        for (; ; circles++)
        {
            // Age gives way before a group is spread, and a group is spread before a circle is added.
            foreach (var (close, way) in from close in (bool[])[true, false] from way in (Way[])[Way.InOrder, Way.Filled, Way.Packed] select (close, way))
            {
                if (Pack(circles, 0, way, close, null) is not { } tight)
                {
                    continue;
                }

                var best = tight;
                var (least, most) = (0d, Math.Tau * Radius(circles - 1));
                while (most - least > 1)
                {
                    var extra = (least + most) / 2;
                    // Room is never made by seating a group worse.
                    if (Pack(circles, extra, way, close, tight) is { } wider)
                    {
                        (best, least) = (wider, extra);
                    }
                    else
                    {
                        most = extra;
                    }
                }

                return best;
            }
        }
    }

    /// <summary>
    /// Each unit in turn in the first room for it, from the innermost circle and clockwise, the first at the top; null
    /// where one finds none. <paramref name="extra"/> is kept between neighbours on a circle beyond what they need.
    /// Where <paramref name="close"/>, a group takes only the arrangements that put the fewest joined marks too far apart,
    /// and no unit one ranked below that it has in <paramref name="tight"/>.
    /// </summary>
    private List<Placed>? Pack(int circles, double extra, Way way, bool close, List<Placed>? tight)
    {
        var placed = new List<Placed>();
        var taken = new List<(int Circle, double Angle, bool Grouped)>();
        var origins = new double?[circles];
        origins[0] = Top;
        var (at, swept, last) = (0, 0d, Top);
        for (var u = 0; u < _units.Count; u++)
        {
            var grouped = _units[u].Members.Count > 1;
            var bound = way == Way.InOrder || (way == Way.Filled && grouped);
            var tooFar = Enumerable.Range(0, circles).SelectMany(c => Patches(u, c).Where(p => c + p.Rows <= circles))
                .Select(p => p.Cost.TooFar).DefaultIfEmpty(0).Min();
            Placed? found = null;
            for (var circle = bound ? at : 0; circle < circles && found is null; circle++)
            {
                var origin = origins[circle] ??= last;
                var from = origin + (bound && circle == at ? swept : 0);
                var patches = Patches(u, circle)
                    .Where(p => circle + p.Rows <= circles && (!close || p.Cost.TooFar == tooFar))
                    .Select((patch, rank) => (Patch: patch, Rank: rank))
                    .Where(one => tight is null || one.Rank <= tight[u].Rank);
                foreach (var (patch, rank) in way == Way.Packed ? patches.OrderBy(one => one.Patch.Span) : patches)
                {
                    if (Free(patch, circle, grouped, taken, extra, from, origin + Math.Tau) is { } turn)
                    {
                        found = new Placed(circle, rank, patch, turn);
                        break;
                    }
                }
            }

            if (found is null)
            {
                return null;
            }

            placed.Add(found);
            taken.AddRange(found.Patch.At.Select(s => (found.Circle + s.Row, found.Turn + s.Angle, grouped)));
            last = found.Turn;
            if (bound)
            {
                (at, swept) = (found.Circle, found.Turn - origins[found.Circle]!.Value);
            }
        }

        return placed;
    }

    /// <summary>The least angle between two marks of different units, of which one at least is in a group where <paramref name="grouped"/>.</summary>
    private double Angle(int circle, int other, bool grouped, double extra)
    {
        var (a, b) = (Radius(circle), Radius(other));
        if (circle == other)
        {
            return grouped
                ? (2 * Math.Asin(Math.Min(1, (PlaneLayout.GroupRoom + Slip) / (2 * a)))) + (extra / a)
                : (PlaneLayout.CirclePitch + extra) / a;
        }

        // Two circles are far enough apart for marks that no group holds.
        var cos = ((a * a) + (b * b) - Math.Pow(PlaneLayout.GroupRoom + Slip, 2)) / (2 * a * b);
        return grouped && cos < 1 ? Math.Acos(Math.Max(-1, cos)) : 0;
    }

    /// <summary>The first turn from <paramref name="from"/> short of <paramref name="to"/> that leaves a patch its room; null for none.</summary>
    private double? Free(Patch patch, int circle, bool grouped, List<(int Circle, double Angle, bool Grouped)> taken, double extra, double from, double to)
    {
        var barred = new List<(double From, double To)>();
        foreach (var spot in patch.At)
        {
            foreach (var mark in taken)
            {
                var apart = Angle(circle + spot.Row, mark.Circle, grouped || mark.Grouped, extra);
                if (apart <= 0)
                {
                    continue;
                }

                var start = from + Turned(mark.Angle - spot.Angle - apart - from);
                barred.Add((start, start + (2 * apart)));
                barred.Add((start - Math.Tau, start - Math.Tau + (2 * apart)));
            }
        }

        var turn = from;
        foreach (var (start, end) in barred.OrderBy(b => b.From))
        {
            if (start >= turn)
            {
                break;
            }

            turn = Math.Max(turn, end);
        }

        return turn < to ? turn : null;
    }

    /// <summary>
    /// Turns each patch but the first, which stays at the top, until it has as much room to spare on one side as on the
    /// other. No patch passes another, and none comes nearer than it may.
    /// </summary>
    private void Share(List<Placed> placed)
    {
        for (var round = 0; round < 1000; round++)
        {
            var most = 0d;
            for (var u = 1; u < placed.Count; u++)
            {
                var (ahead, behind) = (double.MaxValue, double.MaxValue);
                foreach (var spot in placed[u].Patch.At)
                {
                    for (var v = 0; v < placed.Count; v++)
                    {
                        if (v == u)
                        {
                            continue;
                        }

                        var grouped = _units[u].Members.Count > 1 || _units[v].Members.Count > 1;
                        foreach (var other in placed[v].Patch.At)
                        {
                            var apart = Angle(placed[u].Circle + spot.Row, placed[v].Circle + other.Row, grouped, 0);
                            if (apart <= 0)
                            {
                                continue;
                            }

                            var clockwise = Turned(placed[v].Turn + other.Angle - placed[u].Turn - spot.Angle);
                            (ahead, behind) = (Math.Min(ahead, clockwise - apart), Math.Min(behind, Math.Tau - clockwise - apart));
                        }
                    }
                }

                if (ahead < double.MaxValue)
                {
                    var by = (ahead - behind) / 2;
                    placed[u].Turn += by;
                    most = Math.Max(most, Math.Abs(by));
                }
            }

            if (most < 1e-5)
            {
                break;
            }
        }
    }

    private static double Turned(double angle) => ((angle % Math.Tau) + Math.Tau) % Math.Tau;

    /// <summary>The arrangements of a unit whose innermost places are on a circle, the best first.</summary>
    private List<Patch> Patches(int unit, int circle)
    {
        if (_patches.TryGetValue((unit, circle), out var patches))
        {
            return patches;
        }

        var group = _units[unit];
        patches = group.Members.Count == 1
            ? [new Patch([new Spot(0, 0)], 1, new Cost(0, 0, 0, 0, 0, ""))]
            : [.. Outlines(group.Members.Count, circle).Select(rows => Seated(group, circle, rows)).OfType<Patch>().OrderBy(p => p.Cost)];
        return _patches[(unit, circle)] = patches;
    }

    /// <summary>
    /// The shapes a group may take from a circle outward, each a row of places for each circle: one row, two rows set
    /// centred or with either end of them level, and more rows for a group too large for two circles.
    /// </summary>
    private IEnumerable<Spot[][]> Outlines(int count, int circle)
    {
        double Width(int row, int places) => (places - 1) * PlaneLayout.CirclePitch / Radius(circle + row);
        Spot[] Row(int row, int places, double shift) =>
            [.. Enumerable.Range(0, places).Select(i => new Spot(row, (i * PlaneLayout.CirclePitch / Radius(circle + row)) - (Width(row, places) / 2) + shift))];

        if (count <= Capacity(circle))
        {
            yield return [Row(0, count, 0)];
        }

        var even = (int)Math.Round(count * Radius(circle) / (Radius(circle) + Radius(circle + 1)));
        for (var inner = 1; inner < count; inner++)
        {
            var outer = count - inner;
            if (inner > Capacity(circle) || outer > Capacity(circle + 1) || (count > EveryOrder && Math.Abs(inner - even) > 1))
            {
                continue;
            }

            var level = (Width(1, outer) - Width(0, inner)) / 2;
            foreach (var shift in new[] { 0, level, -level }.Distinct())
            {
                yield return [Row(0, inner, 0), Row(1, outer, shift)];
            }
        }

        if (count <= Capacity(circle) + Capacity(circle + 1))
        {
            yield break;
        }

        var rows = 3;
        while (Enumerable.Range(circle, rows).Sum(Capacity) < count)
        {
            rows++;
        }

        // Each row takes its share of what the rows hold, which is never more than the row holds.
        var (held, whole) = (0, Enumerable.Range(circle, rows).Sum(Capacity));
        var (before, shaped) = (0, new Spot[rows][]);
        for (var row = 0; row < rows; row++)
        {
            held += Capacity(circle + row);
            var upTo = count * held / whole;
            shaped[row] = Row(row, upTo - before, 0);
            before = upTo;
        }

        yield return shaped;
    }

    /// <summary>A group seated in a shape as well as can be found; null where the shape would not keep the group whole.</summary>
    private Patch? Seated(Unit group, int circle, Spot[][] rows)
    {
        Spot[] spots = [.. rows.SelectMany(r => r)];
        var count = spots.Length;
        var points = spots.Select(s => (X: Radius(circle + s.Row) * Math.Cos(s.Angle), Y: Radius(circle + s.Row) * Math.Sin(s.Angle))).ToArray();
        // Each made once: the table below looks at them as often as the cube of their number.
        Mark[] marks = [.. points.Select((p, k) => new Mark($"{k}", p.X, p.Y, PlaneLayout.TaskRadius))];
        var far = new double[count, count];
        var through = new int[count, count];
        for (var i = 0; i < count; i++)
        {
            for (var j = 0; j < count; j++)
            {
                far[i, j] = Math.Sqrt(Math.Pow(points[i].X - points[j].X, 2) + Math.Pow(points[i].Y - points[j].Y, 2));
                through[i, j] = i == j ? 0 : marks.Count(mark => PlaneLayout.Through(marks[i], marks[j], mark));
            }
        }

        // Whole: each place is reached from each other by steps of no more than joined marks may stand apart.
        var reached = new HashSet<int> { 0 };
        var pending = new Stack<int>([0]);
        while (pending.TryPop(out var from))
        {
            foreach (var to in Enumerable.Range(0, count).Where(to => far[from, to] <= PlaneLayout.JoinedApart && reached.Add(to)))
            {
                pending.Push(to);
            }
        }

        if (reached.Count < count)
        {
            return null;
        }

        // The places clockwise, and among those at one angle the inner first.
        var clockwise = Enumerable.Range(0, count).OrderBy(i => spots[i].Angle).ThenBy(i => spots[i].Row).ToArray();

        Cost Price(int[] seat)
        {
            var (tooFar, passed, total, longest, backwards) = (0, 0, 0d, 0d, 0);
            foreach (var (from, to) in group.Waits)
            {
                var (a, b) = (seat[from], seat[to]);
                tooFar += far[a, b] > PlaneLayout.JoinedApart ? 1 : 0;
                passed += through[a, b];
                total += far[a, b];
                longest = Math.Max(longest, far[a, b]);
                backwards += spots[b].Angle - spots[a].Angle > 1e-9 ? 0 : 1;
            }

            var order = new char[count];
            for (var member = 0; member < count; member++)
            {
                order[Array.IndexOf(clockwise, seat[member])] = (char)('0' + member);
            }

            return new Cost(tooFar, passed, (long)Math.Round(total), (long)Math.Round(longest), backwards, new string(order));
        }

        int[]? best = null;
        var cost = default(Cost);

        void Try(int[] seat)
        {
            var price = Price(seat);
            if (best is null || price.CompareTo(cost) < 0)
            {
                (best, cost) = ([.. seat], price);
            }
        }

        if (count <= EveryOrder)
        {
            var seat = new int[count];
            var used = new bool[count];
            void Seat(int member)
            {
                if (member == count)
                {
                    Try(seat);
                    return;
                }

                for (var spot = 0; spot < count; spot++)
                {
                    if (!used[spot])
                    {
                        (seat[member], used[spot]) = (spot, true);
                        Seat(member + 1);
                        used[spot] = false;
                    }
                }
            }

            Seat(0);
        }
        else
        {
            // Too many orders to try: the order of the waits, clockwise or to and fro row by row, then bettered.
            Try(clockwise);
            var (start, toAndFro) = (0, new List<int>(count));
            for (var row = 0; row < rows.Length; row++)
            {
                var places = Enumerable.Range(start, rows[row].Length);
                toAndFro.AddRange(row % 2 == 0 ? places : places.Reverse());
                start += rows[row].Length;
            }

            Try([.. toAndFro]);
            for (var better = count <= Bettered; better;)
            {
                better = false;
                for (var i = 0; i < count; i++)
                {
                    for (var j = i + 1; j < count; j++)
                    {
                        var seat = (int[])best!.Clone();
                        (seat[i], seat[j]) = (seat[j], seat[i]);
                        var before = cost;
                        Try(seat);
                        better |= cost.CompareTo(before) < 0;
                    }
                }
            }
        }

        return new Patch([.. best!.Select(i => spots[i])], rows.Length, cost);
    }
}
