using System.Globalization;
using System.Text.RegularExpressions;

namespace Salon.UI.Tests;

/// <summary>A drawn path as points close together along it, so that a test can ask where it goes.</summary>
internal static class PlanePath
{
    private const double Step = 1;

    /// <summary>The points of a path of moves, lines, quadratic bends and circular arcs, from its start to its end.</summary>
    public static List<(double X, double Y)> Of(string d)
    {
        var points = new List<(double X, double Y)>();
        var read = 0;
        foreach (Match command in Regex.Matches(d, @"([MLQCA])([^MLQCA]*)"))
        {
            var n = Regex.Matches(command.Groups[2].Value, @"-?\d+(\.\d+)?").Select(m => double.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();
            read += command.Length;
            switch (command.Groups[1].Value)
            {
                case "M":
                    points.Add((n[0], n[1]));
                    break;
                case "L":
                {
                    var (x, y) = points[^1];
                    Along(Math.Max(Math.Abs(n[0] - x), Math.Abs(n[1] - y)), t => (x + ((n[0] - x) * t), y + ((n[1] - y) * t)));
                    break;
                }

                case "Q":
                {
                    var (x, y) = points[^1];
                    var length = Apart((x, y), (n[0], n[1])) + Apart((n[0], n[1]), (n[2], n[3]));
                    Along(length, t => (
                        ((1 - t) * (1 - t) * x) + (2 * t * (1 - t) * n[0]) + (t * t * n[2]),
                        ((1 - t) * (1 - t) * y) + (2 * t * (1 - t) * n[1]) + (t * t * n[3])));
                    break;
                }

                case "C":
                {
                    var (x, y) = points[^1];
                    var length = Apart((x, y), (n[0], n[1])) + Apart((n[0], n[1]), (n[2], n[3])) + Apart((n[2], n[3]), (n[4], n[5]));
                    Along(length, t =>
                    {
                        var (a, b, c, e) = ((1 - t) * (1 - t) * (1 - t), 3 * t * (1 - t) * (1 - t), 3 * t * t * (1 - t), t * t * t);
                        return ((a * x) + (b * n[0]) + (c * n[2]) + (e * n[4]), (a * y) + (b * n[1]) + (c * n[3]) + (e * n[5]));
                    });
                    break;
                }

                default:
                    Arc(n[0], n[3] != 0, n[4] != 0, (n[5], n[6]));
                    break;
            }
        }

        Assert.True(read == d.Length && points.Count > 1, $"not a path this reads: {d}");
        return points;

        void Along(double length, Func<double, (double, double)> at)
        {
            var steps = Math.Max(1, (int)Math.Ceiling(length / Step));
            for (var i = 1; i <= steps; i++)
            {
                points.Add(at((double)i / steps));
            }
        }

        // The centre of a circle's arc from its ends, radius and flags, as SVG defines it.
        void Arc(double r, bool large, bool clockwise, (double X, double Y) to)
        {
            var from = points[^1];
            var (mx, my) = ((from.X + to.X) / 2, (from.Y + to.Y) / 2);
            var chord = Apart(from, to);
            var rise = Math.Sqrt(Math.Max(0, (r * r) - (chord * chord / 4)));
            var side = large == clockwise ? -1 : 1;
            var (cx, cy) = (mx - (side * rise * (to.Y - from.Y) / chord), my + (side * rise * (to.X - from.X) / chord));
            var start = Math.Atan2(from.Y - cy, from.X - cx);
            var turn = Math.Atan2(to.Y - cy, to.X - cx) - start;
            turn = clockwise ? (turn + (4 * Math.PI)) % (2 * Math.PI) : -((-turn + (4 * Math.PI)) % (2 * Math.PI));
            Along(Math.Abs(turn) * r, t => (cx + (r * Math.Cos(start + (turn * t))), cy + (r * Math.Sin(start + (turn * t)))));
        }
    }

    public static double Apart((double X, double Y) a, (double X, double Y) b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    /// <summary>
    /// How far the first path goes on lying along the second: close to it and heading the same way or the opposite.
    /// Where two only cross, or one turns off the other, this is next to nothing.
    /// </summary>
    public static double Together(List<(double X, double Y)> first, List<(double X, double Y)> second, double near = 4)
    {
        var shared = 0d;
        for (var i = 1; i < first.Count; i++)
        {
            var (ax, ay) = (first[i].X - first[i - 1].X, first[i].Y - first[i - 1].Y);
            var a = Math.Sqrt((ax * ax) + (ay * ay));
            for (var j = 1; a > 1e-6 && j < second.Count; j++)
            {
                var (bx, by) = (second[j].X - second[j - 1].X, second[j].Y - second[j - 1].Y);
                var b = Math.Sqrt((bx * bx) + (by * by));
                if (b > 1e-6 && Apart(first[i], second[j]) < near && Math.Abs((ax * by) - (ay * bx)) / (a * b) < 0.25)
                {
                    shared += a;
                    break;
                }
            }
        }

        return shared;
    }
}
