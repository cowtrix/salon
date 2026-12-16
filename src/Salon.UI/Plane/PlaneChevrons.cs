using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Salon.UI.Plane;

/// <summary>
/// The small arrowheads along a link, of one shape from its middle to its end, which show its direction. They are
/// one path of open heads, not moving, drawn over a path of any shape the plane writes: moves, lines, quadratic and
/// cubic bends and circular arcs.
/// </summary>
internal static partial class PlaneChevrons
{
    /// <summary>
    /// The least distance from one tip to the next, the last of which ends the link; twice this and more is never
    /// left between them. It is also the length under which a link has its end head alone. A step of a plan and the
    /// next below it are less than twice this apart, so that their link has two heads.
    /// </summary>
    internal const double Spacing = 100;

    /// <summary>How far back from its tip each arm of a head reaches, and how far it spreads to the side.</summary>
    internal const double Reach = 10, Spread = 7;

    /// <summary>The clear distance between the first head and what is drawn about the mark it leaves.</summary>
    private const double Clear = 2;

    /// <summary>The turn, in radians, within a head's reach above which no head stands there.</summary>
    internal const double SharpTurn = Math.PI * 40 / 180;

    /// <summary>
    /// The path of the heads along <paramref name="path"/>; empty where it has no length. One head ends the link, its
    /// tip at the end of the path. The first stands just beyond <paramref name="covered"/>, the length at the start
    /// that the mark there draws over, and any others at equal distances between the two; none but the last stands
    /// where the path turns sharply.
    /// </summary>
    internal static string Along(string path, double covered = 0) => Heads(path, covered + Clear + Reach);

    /// <summary>The one head that ends <paramref name="path"/>; empty where it has no length.</summary>
    internal static string Head(string path) => Heads(path, null);

    private static string Heads(string path, double? first)
    {
        var points = Flatten(path);
        var from = new List<double> { 0 };
        for (var i = 1; i < points.Count; i++)
        {
            from.Add(from[^1] + Apart(points[i - 1], points[i]));
        }

        var length = from[^1];
        if (length < 1)
        {
            return "";
        }

        var written = new StringBuilder();
        // A first head nearer the end than this would run into the end head.
        if (first is { } start && length >= Spacing && length - start >= 3 * Reach)
        {
            var count = Math.Max(1, (int)((length - start) / Spacing));
            for (var n = 0; n < count; n++)
            {
                var at = start + (n * (length - start) / count);
                var (before, there, after) = (At(at - Reach).Point, At(at).Point, At(at + Reach).Point);
                if (Turn((there.X - before.X, there.Y - before.Y), (after.X - there.X, after.Y - there.Y)) <= SharpTurn)
                {
                    Write(at);
                }
            }
        }

        Write(length);
        return written.ToString();

        void Write(double at)
        {
            var ((tx, ty), (ux, uy)) = At(at);
            // The tip leads: the head sits across the path with its point forward.
            var (bx, by) = (tx - (ux * Reach), ty - (uy * Reach));
            written.Append(CultureInfo.InvariantCulture, $"{(written.Length == 0 ? "" : " ")}M{PlaneIcons.N(bx - (uy * Spread))} {PlaneIcons.N(by + (ux * Spread))} L{PlaneIcons.N(tx)} {PlaneIcons.N(ty)} L{PlaneIcons.N(bx + (uy * Spread))} {PlaneIcons.N(by - (ux * Spread))}");
        }

        // The point at a distance along the path, and the direction of the piece it is on.
        ((double X, double Y) Point, (double X, double Y) Direction) At(double distance)
        {
            distance = Math.Clamp(distance, 0, length);
            var segment = 1;
            while (segment < points.Count - 1 && from[segment] < distance)
            {
                segment++;
            }

            var (a, b) = (points[segment - 1], points[segment]);
            var run = Math.Max(1e-9, Apart(a, b));
            var part = Math.Clamp((distance - from[segment - 1]) / run, 0, 1);
            return ((a.X + ((b.X - a.X) * part), a.Y + ((b.Y - a.Y) * part)),((b.X - a.X) / run, (b.Y - a.Y) / run));
        }
    }

    private static double Turn((double X, double Y) a, (double X, double Y) b)
    {
        if ((a.X == 0 && a.Y == 0) || (b.X == 0 && b.Y == 0))
        {
            return 0;
        }

        return Math.Abs(Math.Atan2((a.X * b.Y) - (a.Y * b.X), (a.X * b.X) + (a.Y * b.Y)));
    }

    /// <summary>The points of a path close together along it, from its start to its end.</summary>
    internal static List<(double X, double Y)> Flatten(string d)
    {
        var points = new List<(double X, double Y)>();
        foreach (Match command in Commands().Matches(d))
        {
            var n = Numbers().Matches(command.Groups[2].Value).Select(m => double.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();
            switch (command.Groups[1].Value)
            {
                case "M" when n.Length >= 2:
                    points.Add((n[0], n[1]));
                    break;
                case "L" when n.Length >= 2 && points.Count > 0:
                    points.Add((n[0], n[1]));
                    break;
                case "Q" when n.Length >= 4 && points.Count > 0:
                {
                    var (x, y) = points[^1];
                    Sample(Apart((x, y), (n[0], n[1])) + Apart((n[0], n[1]), (n[2], n[3])), t => (
                        ((1 - t) * (1 - t) * x) + (2 * t * (1 - t) * n[0]) + (t * t * n[2]),
                        ((1 - t) * (1 - t) * y) + (2 * t * (1 - t) * n[1]) + (t * t * n[3])));
                    break;
                }

                case "C" when n.Length >= 6 && points.Count > 0:
                {
                    var (x, y) = points[^1];
                    Sample(Apart((x, y), (n[0], n[1])) + Apart((n[0], n[1]), (n[2], n[3])) + Apart((n[2], n[3]), (n[4], n[5])), t =>
                    {
                        var (a, b, c, e) = ((1 - t) * (1 - t) * (1 - t), 3 * t * (1 - t) * (1 - t), 3 * t * t * (1 - t), t * t * t);
                        return ((a * x) + (b * n[0]) + (c * n[2]) + (e * n[4]), (a * y) + (b * n[1]) + (c * n[3]) + (e * n[5]));
                    });
                    break;
                }

                case "A" when n.Length >= 7 && points.Count > 0:
                    Arc(n[0], n[3] != 0, n[4] != 0, (n[5], n[6]));
                    break;
            }
        }

        return points;

        void Sample(double length, Func<double, (double, double)> at)
        {
            var steps = Math.Max(1, (int)Math.Ceiling(length / 2));
            for (var i = 1; i <= steps; i++)
            {
                points.Add(at((double)i / steps));
            }
        }

        // The centre of a circle's arc from its ends, radius and flags, as SVG defines it.
        void Arc(double r, bool large, bool clockwise, (double X, double Y) to)
        {
            var from = points[^1];
            var chord = Apart(from, to);
            if (chord < 1e-9)
            {
                return;
            }

            var (mx, my) = ((from.X + to.X) / 2, (from.Y + to.Y) / 2);
            var rise = Math.Sqrt(Math.Max(0, (r * r) - (chord * chord / 4)));
            var side = large == clockwise ? -1 : 1;
            var (cx, cy) = (mx - (side * rise * (to.Y - from.Y) / chord), my + (side * rise * (to.X - from.X) / chord));
            var start = Math.Atan2(from.Y - cy, from.X - cx);
            var turn = Math.Atan2(to.Y - cy, to.X - cx) - start;
            turn = clockwise ? (turn + (4 * Math.PI)) % (2 * Math.PI) : -((-turn + (4 * Math.PI)) % (2 * Math.PI));
            Sample(Math.Abs(turn) * r, t => (cx + (r * Math.Cos(start + (turn * t))), cy + (r * Math.Sin(start + (turn * t)))));
        }
    }

    private static double Apart((double X, double Y) a, (double X, double Y) b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    [GeneratedRegex(@"([MLQCA])([^MLQCA]*)")]
    private static partial Regex Commands();

    [GeneratedRegex(@"-?\d+(\.\d+)?")]
    private static partial Regex Numbers();
}
