namespace Salon.UI.Plane;

/// <summary>Where a step of a plan stands in its tree: across from the middle, and in which row from the top.</summary>
internal readonly record struct TreePlace(double X, int Row);

/// <summary>
/// The steps of one row that come after the same steps, and those steps. For each of those, <see cref="Lanes"/> has
/// where its lane to this bundle is in each row it passes, from the top.
/// </summary>
internal sealed record TreeBundle(int Row, IReadOnlyList<string> From, IReadOnlyList<string> To, IReadOnlyList<IReadOnlyList<double>> Lanes);

/// <summary>
/// The tree of a plan's steps: rows from the top down by how many steps lead to each, each row in the order that
/// makes the fewest links cross with its gates last, and each step, or the steps that share it, under the middle of
/// what it comes after as far as the row leaves room. A link past a row keeps a lane clear through it.
/// </summary>
internal static class PlaneTree
{
    /// <summary>The least distance between the centres of two steps of a row.</summary>
    public const double ColumnPitch = (2 * PlaneLayout.TaskRadius) + 150;

    /// <summary>The distance between two rows, which leaves room under a step's name for links to run across.</summary>
    public const double RowPitch = (2 * PlaneLayout.TaskRadius) + 200;

    /// <summary>The least distance from a step's centre to a lane beside it.</summary>
    private const double LaneRoom = 200;

    private const double LanePitch = 60;
    private const int Sweeps = 8;

    /// <summary>A step in its row, or with no id the lane of a link where it passes a row.</summary>
    private sealed class Spot(string? id, int row, bool gate)
    {
        public string? Id { get; } = id;

        public int Row { get; } = row;

        public bool Gate { get; } = gate;

        public double X { get; set; }

        public int At { get; set; }

        public List<Spot> Up { get; } = [];

        public List<Spot> Down { get; } = [];

        public List<Spot> After { get; } = [];
    }

    /// <summary>
    /// The place of each step, the number of rows, the distance from the leftmost step or lane to the rightmost, which
    /// are as far from the middle, and the bundles of the links.
    /// </summary>
    /// <param name="steps">The steps in the order of the document.</param>
    /// <param name="before">What each step comes after, among the steps.</param>
    /// <param name="late">
    /// Those of the steps, such as a mend, that come after nothing and stand in the row just above what comes after them.
    /// </param>
    public static (Dictionary<string, TreePlace> Places, int Rows, double Spread, List<TreeBundle> Bundles) Of(IReadOnlyList<string> steps, ILookup<string, string> before, IReadOnlySet<string> gates,
        IReadOnlySet<string> late)
    {
        var (spots, bundles) = Spots(steps, before, gates, late);
        var rows = Ordered(spots);
        foreach (var row in rows)
        {
            Settle(row, _ => 0);
        }

        Downward(rows);
        for (var r = rows.Count - 2; r >= 0; r--)
        {
            Settle(rows[r], s => Middle(s.Down) ?? s.X);
        }

        Downward(rows);

        var (left, right) = (spots.Select(s => s.X).DefaultIfEmpty(0).Min(), spots.Select(s => s.X).DefaultIfEmpty(0).Max());
        double Across(Spot s) => Math.Round(s.X - ((left + right) / 2), 2);
        var places = spots.Where(s => s.Id is not null)
            .ToDictionary(s => s.Id!, s => new TreePlace(Across(s), s.Row), StringComparer.Ordinal);
        return (places, rows.Count, right - left, [.. bundles.Select(b => new TreeBundle(
            b.To[0].Row,
            [.. b.From.Select(f => f.From.Id!)],
            [.. b.To.Select(t => t.Id!)],
            [.. b.From.Select(f => (IReadOnlyList<double>)[.. f.Lanes.Select(Across)])]))]);

        static void Downward(List<List<Spot>> rows)
        {
            // Steps wanted under one middle move there together, as far apart as the rows below have set them.
            foreach (var row in rows.Skip(1))
            {
                var wanted = row.GroupBy(s => Middle(s.Id is null ? s.Up : s.After))
                    .SelectMany(under => under.Select(s => (Spot: s, At: under.Key is { } middle ? s.X + middle - Middle([.. under])!.Value : s.X)))
                    .ToDictionary(w => w.Spot, w => w.At);
                Settle(row, s => wanted[s]);
            }
        }

        static double? Middle(List<Spot> of) => of.Count == 0 ? null : (of.Min(s => s.X) + of.Max(s => s.X)) / 2;
    }

    /// <summary>The steps of one row that come after the same steps, each of those with the lanes of its links to them.</summary>
    private sealed record Bundle(List<(Spot From, List<Spot> Lanes)> From, List<Spot> To);

    /// <summary>
    /// The steps in the order of the document, and after them the lanes; and the bundles. Links from one step into
    /// one bundle share its lanes.
    /// </summary>
    private static (List<Spot> Spots, List<Bundle> Bundles) Spots(IReadOnlyList<string> steps, ILookup<string, string> before, IReadOnlySet<string> gates, IReadOnlySet<string> late)
    {
        var depth = steps.ToDictionary(s => s, _ => 0, StringComparer.Ordinal);

        // As many passes as there are steps: a circle, which a plan may not have, then ends too.
        for (var pass = 1; pass < steps.Count; pass++)
        {
            foreach (var step in steps)
            {
                depth[step] = Math.Min(steps.Count - 1, before[step].Select(b => depth[b] + 1).DefaultIfEmpty(0).Max());
            }
        }

        foreach (var step in late)
        {
            depth[step] = steps.Where(s => before[s].Contains(step)).Min(s => depth[s]) - 1;
        }

        var spots = steps.Select(s => new Spot(s, depth[s], gates.Contains(s))).ToList();
        var of = spots.ToDictionary(s => s.Id!, StringComparer.Ordinal);
        var bundles = new List<Bundle>();
        var known = new Dictionary<string, Bundle>(StringComparer.Ordinal);
        foreach (var step in steps)
        {
            var to = of[step];
            to.After.AddRange(before[step].Distinct(StringComparer.Ordinal).Select(b => of[b]).Where(from => from.Row < to.Row));
            if (to.After.Count == 0)
            {
                continue;
            }

            var key = string.Join('\n', to.After.Select(from => from.Id).Order(StringComparer.Ordinal));
            if (!known.TryGetValue(key, out var bundle))
            {
                known[key] = bundle = new Bundle([.. to.After.Select(from => (from, new List<Spot>()))], []);
                bundles.Add(bundle);
                foreach (var (from, lanes) in bundle.From)
                {
                    for (var row = from.Row + 1; row < to.Row; row++)
                    {
                        var lane = new Spot(null, row, gate: false);
                        spots.Add(lane);
                        Join(lanes.Count == 0 ? from : lanes[^1], lane);
                        lanes.Add(lane);
                    }
                }
            }

            bundle.To.Add(to);
            foreach (var (from, lanes) in bundle.From)
            {
                Join(lanes.Count == 0 ? from : lanes[^1], to);
            }
        }

        return (spots, bundles);

        static void Join(Spot upper, Spot lower)
        {
            upper.Down.Add(lower);
            lower.Up.Add(upper);
        }
    }

    /// <summary>
    /// The rows, each in order. From the order of a walk down the links, and from that of the document, each row is
    /// sorted by the middle of its neighbours, down and up in turn, and neighbours that cross less the other way
    /// round change places. The order with the fewest crossings seen is kept.
    /// </summary>
    private static List<List<Spot>> Ordered(List<Spot> spots)
    {
        var count = spots.Count == 0 ? 0 : spots.Max(s => s.Row) + 1;
        var walked = new List<Spot>();
        var seen = new HashSet<Spot>();
        foreach (var spot in spots.OrderBy(s => s.Row))
        {
            Walk(spot);
        }

        List<List<Spot>> best = [];
        var fewest = int.MaxValue;
        foreach (var start in new[] { walked, spots })
        {
            var rows = Enumerable.Range(0, count).Select(r => start.Where(s => s.Row == r).OrderBy(s => s.Gate).ToList()).ToList();
            rows.ForEach(Number);
            Keep(rows);
            for (var sweep = 0; sweep < Sweeps && fewest > 0; sweep++)
            {
                var down = sweep % 2 == 0;
                for (var i = 1; i < count; i++)
                {
                    var r = down ? i : count - 1 - i;
                    rows[r] = [.. rows[r].OrderBy(s => s.Gate).ThenBy(s => Weight(s, down ? s.Up : s.Down, rows))];
                    Number(rows[r]);
                }

                Exchange(rows);
                Keep(rows);
            }
        }

        best.ForEach(Number);
        return best;

        void Walk(Spot spot)
        {
            if (seen.Add(spot))
            {
                walked.Add(spot);
                spot.Down.ForEach(Walk);
            }
        }

        void Keep(List<List<Spot>> rows)
        {
            var crossings = rows.Sum(row => row.Select((s, i) => row.Skip(i + 1).Sum(other => Crossings(s.Up, other.Up))).Sum());
            if (crossings < fewest)
            {
                (best, fewest) = ([.. rows.Select(row => row.ToList())], crossings);
            }
        }
    }

    private static void Number(List<Spot> row)
    {
        for (var i = 0; i < row.Count; i++)
        {
            row[i].At = i;
        }
    }

    /// <summary>Where a spot would stand in its row, from the middle: that of its neighbours, and where it is when it has none.</summary>
    private static double Weight(Spot spot, List<Spot> neighbours, List<List<Spot>> rows)
    {
        double From(Spot s) => s.At - ((rows[s.Row].Count - 1) / 2d);
        return neighbours.Count == 0 ? From(spot) : neighbours.Average(From);
    }

    private static void Exchange(List<List<Spot>> rows)
    {
        // Each exchange leaves fewer crossings, so this ends.
        for (var changed = true; changed;)
        {
            changed = false;
            foreach (var row in rows)
            {
                for (var i = 0; i + 1 < row.Count; i++)
                {
                    var (left, right) = (row[i], row[i + 1]);
                    if (left.Gate == right.Gate && Crossings(right.Up, left.Up) + Crossings(right.Down, left.Down) < Crossings(left.Up, right.Up) + Crossings(left.Down, right.Down))
                    {
                        (row[i], row[i + 1]) = (right, left);
                        (right.At, left.At) = (i, i + 1);
                        changed = true;
                    }
                }
            }
        }
    }

    /// <summary>How many pairs of links cross, of those from a spot to <paramref name="left"/> and from one to its right to <paramref name="right"/>.</summary>
    private static int Crossings(List<Spot> left, List<Spot> right) => left.Sum(a => right.Count(b => a.At > b.At));

    /// <summary>Sets a row's spots, in their order and no nearer than they may be, as near as can be to where each is wanted, by least squares.</summary>
    private static void Settle(List<Spot> row, Func<Spot, double> wanted)
    {
        // Spots that would be too near are pooled, and a pool stands at the mean of what its spots want.
        var offsets = new double[row.Count];
        var pools = new List<(double Sum, int Count)>();
        for (var i = 0; i < row.Count; i++)
        {
            offsets[i] = i == 0 ? 0 : offsets[i - 1] + Apart(row[i - 1], row[i]);
            pools.Add((wanted(row[i]) - offsets[i], 1));
            while (pools.Count > 1 && pools[^2].Sum / pools[^2].Count >= pools[^1].Sum / pools[^1].Count)
            {
                pools[^2] = (pools[^2].Sum + pools[^1].Sum, pools[^2].Count + pools[^1].Count);
                pools.RemoveAt(pools.Count - 1);
            }
        }

        var at = 0;
        foreach (var (sum, count) in pools)
        {
            for (var i = 0; i < count; i++, at++)
            {
                row[at].X = (sum / count) + offsets[at];
            }
        }

        static double Apart(Spot a, Spot b) => (a.Id, b.Id) switch
        {
            (null, null) => LanePitch,
            (null, _) or (_, null) => LaneRoom,
            _ => ColumnPitch,
        };
    }
}
