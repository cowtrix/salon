namespace Salon.UI.Plane;

/// <summary>
/// The way a link between two steps of a plan is drawn, at right angles. <see cref="Phase"/> is how far along it its
/// group's trunk ends: dashes counted from there fall together where links of a group run over one another.
/// </summary>
internal sealed record Way(string Path, double Phase);

/// <summary>A stretch that two or more links share, and those links by the steps they join.</summary>
internal sealed record Shared(string Path, IReadOnlyList<(string From, string To)> Links);

/// <summary>The rows' heights from the top, and the ways of the links between steps.</summary>
internal sealed record Routed(IReadOnlyList<double> Rows, IReadOnlyDictionary<(string From, string To), Way> Ways, IReadOnlyList<Shared> Shared);

/// <summary>
/// Draws the links of a plan's tree at right angles. The links of a bundle, whose targets come after the same steps,
/// go down from those steps to one bar, down one trunk from it, and from a second bar down into each target. All that
/// runs across is in the gaps between rows, and all that passes a row is in a lane, so no line runs through a mark.
/// No two bundles have a line down one gap at nearly the same place, or a bar at one height where they would meet.
/// </summary>
internal static class PlaneRouter
{
    /// <summary>The least distance between two lines of different bundles that run down the same gap.</summary>
    public const double Apart = 18;

    /// <summary>
    /// How far below a row's centres the first line across may be: under the steps' names, which are large in the
    /// plane's units where the zoom is far out, as it is when a plan of some ten rows is fitted to the view.
    /// </summary>
    private const double NameDepth = 195;

    /// <summary>How far above a row's centres the last line across may be, over the heads of the arrows.</summary>
    private const double HeadRoom = 110;

    private const double LeastTrack = 26;
    private const double MostTrack = 50;

    /// <summary>The clear distance between two bars at one height.</summary>
    private const double BarGap = 40;

    private const double ExitStep = 36;
    private const double ExitSpread = 60;
    private const double ExitReach = 72;
    private const double LaneReach = 42;
    private const double Nudge = 6;
    private const double Same = 0.5;

    /// <summary>A line across a gap, at the level it is given among those of the gap.</summary>
    private sealed class Run(double one, double other)
    {
        public double Low { get; } = Math.Min(one, other);

        public double High { get; } = Math.Max(one, other);

        public int Level { get; set; }
    }

    /// <summary>What is laid in a gap as one: a lane's step aside, or the bars of a bundle, with the lines down into it and out of it.</summary>
    private sealed record Piece(List<Run> Runs, List<double> Above, List<double> Below)
    {
        public double Low => Runs.Min(r => r.Low);

        public double High => Runs.Max(r => r.High);
    }

    private sealed class Laid(TreeBundle bundle)
    {
        public TreeBundle Bundle { get; } = bundle;

        public Dictionary<string, double> Exits { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, double[]> Lanes { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, Run?[]> Asides { get; } = new(StringComparer.Ordinal);

        public double Trunk { get; set; }

        public Run? Join { get; set; }

        public Run? Split { get; set; }

        /// <summary>Where the line from a step comes down into the bundle's own gap.</summary>
        public double Top(string from) => Lanes[from] is [.., var last] ? last : Exits[from];
    }

    public static Routed Of(IReadOnlyDictionary<string, TreePlace> places, int rows, IReadOnlyList<TreeBundle> bundles)
    {
        var laid = bundles.Select(b => new Laid(b)).ToList();
        Down(places, rows, laid);
        var pieces = Across(places, rows, laid);
        var levels = pieces.Select(Level).ToList();

        var y = new double[rows];
        for (var r = 1; r < rows; r++)
        {
            y[r] = y[r - 1] + Math.Max(PlaneTree.RowPitch, NameDepth + HeadRoom + ((levels[r] - 1) * LeastTrack));
        }

        var middle = rows == 0 ? 0 : y[^1] / 2;
        for (var r = 0; r < rows; r++)
        {
            y[r] = Math.Round(y[r] - middle, 2);
        }

        // The levels of a gap stand about the middle of the room it has for them.
        double At(int gap, int level)
        {
            var room = y[gap] - y[gap - 1] - NameDepth - HeadRoom;
            var track = levels[gap] < 2 ? 0 : Math.Min(MostTrack, room / (levels[gap] - 1));
            return y[gap - 1] + NameDepth + ((room - (track * (levels[gap] - 1))) / 2) + (track * level);
        }

        var ways = new Dictionary<(string From, string To), Way>();
        var lines = new List<((string From, string To) Link, List<(double X, double Y)> Points)>();
        foreach (var one in laid)
        {
            var gap = one.Bundle.Row;
            foreach (var from in one.Bundle.From)
            {
                foreach (var to in one.Bundle.To)
                {
                    var (source, target) = (places[from], places[to]);
                    var x = one.Exits[from];
                    var off = x - source.X;
                    List<(double X, double Y)> points = [(x, y[source.Row] + Math.Sqrt(Math.Max(0, (PlaneLayout.TaskRadius * PlaneLayout.TaskRadius) - (off * off))))];
                    var asides = one.Asides[from];
                    for (var i = 0; i < asides.Length; i++)
                    {
                        var next = one.Lanes[from][i];
                        Turn(asides[i], source.Row + 1 + i, next);
                        x = next;
                    }

                    Turn(one.Join, gap, one.Trunk);
                    Turn(one.Split, gap, target.X);
                    var end = y[target.Row] - PlaneLayout.TaskRadius - 3;
                    points.Add((x, end));

                    var path = Straightened(points);
                    var trunkEnd = (one.Split ?? one.Join) is { } bar ? At(gap, bar.Level) : end;
                    var after = Math.Abs(target.X - one.Trunk) + (end - trunkEnd);
                    ways[(from, to)] = new Way(Written(path), Math.Round(Length(path) - after, 2));
                    lines.Add(((from, to), path));

                    void Turn(Run? run, int across, double toward)
                    {
                        if (run is not null)
                        {
                            var at = At(across, run.Level);
                            points.Add((x, at));
                            points.Add((toward, at));
                            x = toward;
                        }
                    }
                }
            }
        }

        return new Routed(y, ways, SharedBy(lines));
    }

    /// <summary>Gives every line down a gap its place across: into the targets, in the lanes, out of the sources and down the trunks.</summary>
    private static void Down(IReadOnlyDictionary<string, TreePlace> places, int rows, List<Laid> laid)
    {
        var taken = Enumerable.Range(0, rows + 1).Select(_ => new List<(double X, Laid Of)>()).ToArray();

        // The place nearest to what is wanted, between low and high, that is far enough from the lines of others.
        double Take(Laid of, double wanted, double low, double high, params int[] gaps)
        {
            double Room(double x) => gaps.SelectMany(g => taken[g]).Where(t => t.Of != of).Select(t => Math.Abs(t.X - x)).DefaultIfEmpty(double.MaxValue).Min();
            bool Allowed(double x) => x > low - 0.001 && x < high + 0.001;
            var best = wanted;
            for (var n = 0; (Allowed(wanted + (n * Nudge)) || Allowed(wanted - (n * Nudge))) && Room(best) < Apart; n++)
            {
                foreach (var x in new[] { wanted + (n * Nudge), wanted - (n * Nudge) })
                {
                    if (Allowed(x) && Room(x) > Room(best))
                    {
                        best = x;
                        if (Room(best) >= Apart)
                        {
                            break;
                        }
                    }
                }
            }

            best = Math.Round(best, 2);
            foreach (var g in gaps)
            {
                taken[g].Add((best, of));
            }

            return best;
        }

        foreach (var one in laid)
        {
            taken[one.Bundle.Row].AddRange(one.Bundle.To.Select(to => (places[to].X, one)));
        }

        foreach (var one in laid)
        {
            for (var i = 0; i < one.Bundle.From.Count; i++)
            {
                var from = one.Bundle.From[i];
                var first = places[from].Row + 1;
                one.Lanes[from] = [.. one.Bundle.Lanes[i].Select((x, n) => Take(one, x, x - LaneReach, x + LaneReach, first + n, first + n + 1))];
            }
        }

        // No way out runs through the letter's circle, or lays an arrow's head on it. Every step keeps clear alike, so
        // that no link moves when a task's icon arrives.
        var circle = PlaneShape.LetterCircle(new Mark("", 0, 0, PlaneLayout.TaskRadius));
        var leftmost = circle.X + circle.R + PlaneChevrons.Spread + 2;

        // A step that leads to several bundles has a way out of its own for each, in the order of their targets.
        foreach (var from in laid.SelectMany(one => one.Bundle.From.Select(from => (From: from, One: one))).GroupBy(e => e.From, e => e.One, StringComparer.Ordinal))
        {
            var out_ = from.OrderBy(one => one.Bundle.To.Average(to => places[to].X)).ThenBy(one => one.Bundle.Row).ToList();
            var step = out_.Count < 2 ? 0 : Math.Min(ExitStep, (ExitSpread - leftmost) / (out_.Count - 1));
            var start = Math.Max(leftmost, -(out_.Count - 1) / 2d * step);
            var source = places[from.Key];
            for (var i = 0; i < out_.Count; i++)
            {
                var wanted = source.X + start + (i * step);
                var x = Take(out_[i], wanted, source.X + leftmost, source.X + ExitReach, source.Row + 1);
                out_[i].Exits[from.Key] = x;
            }
        }

        foreach (var one in laid)
        {
            var targets = one.Bundle.To.Select(to => places[to].X).ToList();
            var wanted = targets.Count == 1 ? targets[0]
                : one.Bundle.From is [var only] ? one.Top(only)
                : (targets.Min() + targets.Max()) / 2;
            one.Trunk = Take(one, wanted, wanted - PlaneTree.ColumnPitch, wanted + PlaneTree.ColumnPitch, one.Bundle.Row);
        }
    }

    /// <summary>The pieces of each gap: the lanes' steps aside and the bundles' bars.</summary>
    private static List<List<Piece>> Across(IReadOnlyDictionary<string, TreePlace> places, int rows, List<Laid> laid)
    {
        var pieces = Enumerable.Range(0, rows).Select(_ => new List<Piece>()).ToList();
        foreach (var one in laid)
        {
            foreach (var from in one.Bundle.From)
            {
                var x = one.Exits[from];
                one.Asides[from] = [.. one.Lanes[from].Select((next, i) =>
                {
                    var run = Wide(x, next);
                    if (run is not null)
                    {
                        pieces[places[from].Row + 1 + i].Add(new Piece([run], [x], [next]));
                    }

                    x = next;
                    return run;
                })];
            }

            var tops = one.Bundle.From.Select(one.Top).ToList();
            var targets = one.Bundle.To.Select(to => places[to].X).ToList();
            one.Join = Wide([.. tops, one.Trunk]);
            one.Split = Wide([.. targets, one.Trunk]);
            List<Run> bars = [.. new[] { one.Join, one.Split }.OfType<Run>()];
            if (bars.Count > 0)
            {
                pieces[one.Bundle.Row].Add(new Piece(bars, tops, targets));
            }
        }

        return pieces;

        static Run? Wide(params double[] across) => across.Max() - across.Min() < Same ? null : new Run(across.Min(), across.Max());
    }

    /// <summary>
    /// Gives the runs of a gap their levels, from the top, and says how many there are. The pieces are put in the
    /// order that has the fewest lines down cross another piece's runs, taking one at a time; those that would meet
    /// stand one under another in that order, and those that would not may stand side by side.
    /// </summary>
    private static int Level(List<Piece> pieces)
    {
        var order = new List<Piece>();
        foreach (var piece in pieces)
        {
            var best = Enumerable.Range(0, order.Count + 1)
                .MinBy(at => order.Take(at).Sum(above => Crossed(above, piece)) + order.Skip(at).Sum(below => Crossed(piece, below)));
            order.Insert(best, piece);
        }

        var levels = 1;
        for (var i = 0; i < order.Count; i++)
        {
            var piece = order[i];
            var first = order.Take(i)
                .Where(above => above.Low < piece.High + BarGap && piece.Low < above.High + BarGap)
                .Select(above => above.Runs[^1].Level + 1)
                .DefaultIfEmpty(0).Max();
            for (var n = 0; n < piece.Runs.Count; n++)
            {
                piece.Runs[n].Level = first + n;
            }

            levels = Math.Max(levels, first + piece.Runs.Count);
        }

        return levels;

        static int Crossed(Piece above, Piece below) =>
            below.Above.Count(x => x > above.Low && x < above.High) + above.Below.Count(x => x > below.Low && x < below.High);
    }

    /// <summary>The stretches that more than one link runs along, each as long as the same links share it.</summary>
    private static List<Shared> SharedBy(List<((string From, string To) Link, List<(double X, double Y)> Points)> lines)
    {
        var along = lines.SelectMany(line => line.Points.Zip(line.Points.Skip(1), (a, b) => Math.Abs(a.X - b.X) < Same
            ? (Down: true, At: Math.Round(a.X, 1), From: Math.Min(a.Y, b.Y), To: Math.Max(a.Y, b.Y), line.Link)
            : (Down: false, At: Math.Round(a.Y, 1), From: Math.Min(a.X, b.X), To: Math.Max(a.X, b.X), line.Link)));
        var shared = new List<Shared>();
        foreach (var line in along.GroupBy(s => (s.Down, s.At)))
        {
            var ends = line.SelectMany(s => new[] { s.From, s.To }).Distinct().Order().ToList();
            var stretches = new List<(double From, double To, List<(string From, string To)> Links)>();
            for (var i = 0; i + 1 < ends.Count; i++)
            {
                var links = line.Where(s => s.From <= ends[i] && s.To >= ends[i + 1]).Select(s => s.Link).Distinct().ToList();
                if (links.Count < 2)
                {
                    continue;
                }

                if (stretches.Count > 0 && stretches[^1].To == ends[i] && stretches[^1].Links.SequenceEqual(links))
                {
                    stretches[^1] = (stretches[^1].From, ends[i + 1], links);
                }
                else
                {
                    stretches.Add((ends[i], ends[i + 1], links));
                }
            }

            shared.AddRange(stretches.Select(s => new Shared(
                Written(line.Key.Down ? [(line.Key.At, s.From), (line.Key.At, s.To)] : [(s.From, line.Key.At), (s.To, line.Key.At)]),
                s.Links)));
        }

        return shared;
    }

    /// <summary>The points of a way without those it passes straight through.</summary>
    private static List<(double X, double Y)> Straightened(List<(double X, double Y)> points)
    {
        var kept = new List<(double X, double Y)>();
        foreach (var point in points)
        {
            if (kept.Count > 1 && Math.Abs(kept[^2].X - kept[^1].X) < Same && Math.Abs(kept[^1].X - point.X) < Same)
            {
                kept.RemoveAt(kept.Count - 1);
            }

            kept.Add(point);
        }

        return kept;
    }

    private static double Length(List<(double X, double Y)> points) =>
        points.Zip(points.Skip(1), (a, b) => Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y)).Sum();

    private static string Written(List<(double X, double Y)> points) =>
        string.Join(' ', points.Select((p, i) => $"{(i == 0 ? 'M' : 'L')}{PlaneIcons.N(p.X)} {PlaneIcons.N(p.Y)}"));
}
