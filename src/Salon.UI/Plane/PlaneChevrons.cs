using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Salon.UI.Plane;

/// <summary>
/// The small arrowheads repeated along a link at an even spacing, which show its direction where the end marker is
/// hidden behind the mark it reaches. They are one path of open heads, not moving, drawn over a path of any shape
/// the plane writes: moves, lines, quadratic and cubic bends and circular arcs.
/// </summary>
internal static partial class PlaneChevrons
{
    /// <summary>The distance along a link between two heads, about.</summary>
    internal const double Spacing = 34;

    /// <summary>How far back from its tip each arm of a head reaches, and how far it spreads to the side.</summary>
    internal const double Reach = 6, Spread = 4.5;

    /// <summary>The path of the heads along <paramref name="path"/>; empty where it has no length.</summary>
    internal static string Along(string path)
    {
        var points = Flatten(path);
        var length = 0d;
        for (var i = 1; i < points.Count; i++)
        {
            length += Apart(points[i - 1], points[i]);
        }

        if (length < 1)
        {
            return "";
        }

        // Heads at the middles of equal parts: one part where the link is short.
        var count = Math.Max(1, (int)Math.Round(length / Spacing));
        var written = new StringBuilder();
        var (segment, before) = (1, 0d);
        for (var n = 0; n < count; n++)
        {
            var at = (n + 0.5) * length / count;
            while (segment < points.Count - 1 && before + Apart(points[segment - 1], points[segment]) < at)
            {
                before += Apart(points[segment - 1], points[segment]);
                segment++;
            }

            var (a, b) = (points[segment - 1], points[segment]);
            var run = Math.Max(1e-9, Apart(a, b));
            var along = Math.Clamp((at - before) / run, 0, 1);
            var (ux, uy) = ((b.X - a.X) / run, (b.Y - a.Y) / run);
            var (tx, ty) = (a.X + ((b.X - a.X) * along), a.Y + ((b.Y - a.Y) * along));
            // The tip leads: the head sits across the path with its point forward.
            var (bx, by) = (tx - (ux * Reach), ty - (uy * Reach));
            written.Append(CultureInfo.InvariantCulture, $"{(n == 0 ? "" : " ")}M{PlaneIcons.N(bx - (uy * Spread))} {PlaneIcons.N(by + (ux * Spread))} L{PlaneIcons.N(tx)} {PlaneIcons.N(ty)} L{PlaneIcons.N(bx + (uy * Spread))} {PlaneIcons.N(by - (ux * Spread))}");
        }

        return written.ToString();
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
