using System.Globalization;
using System.Text;
using Salon.Core;

namespace Salon.UI.Plane;

/// <summary>The signs a mark may carry about its circle.</summary>
public enum SignKind
{
    State,
    Waits,
    Stalled,
    Count,
}

/// <summary>A sign of a mark: its centre from the mark's centre, and how many times over its shape is drawn.</summary>
public readonly record struct PlacedSign(SignKind Kind, double X, double Y, double Scale)
{
    /// <summary>The circle that holds all of the sign, its edge included.</summary>
    public double R => PlaneShape.SignReach * Scale;
}

/// <summary>
/// The sizes of what <c>PlaneMark</c> draws about a mark, in one place for the mark that draws it and for the lines
/// that must stop short of it. A step is a mark of a task's flow in the task's own scene: its name is inside its
/// circle along the lower edge, and its signs are all in the upper half.
/// </summary>
public static class PlaneShape
{
    /// <summary>A sign's circle, and what it reaches with half its edge.</summary>
    public const double SignRadius = 8;
    public const double SignReach = SignRadius + 0.75;

    /// <summary>The marker of an arrow's head: as long and as wide as this, its tip this much beyond the line's end.</summary>
    public const double HeadSize = 9;
    public const double HeadBeyond = HeadSize / 10;

    /// <summary>The clear distance kept between the tip of an arrow's head and the mark it points at.</summary>
    public const double HeadGap = 2;

    /// <summary>How far below its circle the name written under a mark reaches, about, at the zooms that fit a plan.</summary>
    public const double NameDrop = 45;

    public static double HeldWidth(double r) => Math.Max(4, r * 0.11);

    /// <summary>The radius of the middle of the ring of what a mark holds.</summary>
    public static double HeldRadius(double r) => r + 6 + (HeldWidth(r) / 2);

    /// <summary>How far from a mark's centre the ring of what it holds ends.</summary>
    public static double HeldReach(double r) => r + 6 + HeldWidth(r);

    /// <summary>
    /// The small circle on a step's edge that its letter stands in where the middle holds something else: at the bottom
    /// left, where no sign stands, as far out as a sign is. Its id is its own, so that a line's ends do not excuse it.
    /// </summary>
    public static Mark LetterCircle(Mark step) => new($"{step.Id}@letter", step.X - (step.R * 0.72), step.Y + (step.R * 0.72), step.R * 0.3);

    public static double LetterSize(double r) => Math.Round(r * 0.42, 2);

    /// <summary>Whether a step's middle holds its gate's diamond or its tasks' icons, and its letter so stands in the small circle.</summary>
    public static bool LetterAside(WorldNode node, int icons) =>
        node is { Kind: NodeKind.PlanStep, Letter.Length: > 0 } && (icons > 0 || PlaneIcons.Kind(node).Length > 0);

    /// <summary>
    /// Where a step draws each of its tasks' icons from its middle, and their size: within a circle that the signs and
    /// the letter's circle stay out of. Two stand side by side; of three, two above and one beneath.
    /// </summary>
    public static IReadOnlyList<(double X, double Y, double Size)> IconPlaces(double r, int count) => count switch
    {
        0 => [],
        1 => [(0, 0, r * 0.8)],
        2 => [(-r * 0.34, 0, r * 0.58), (r * 0.34, 0, r * 0.58)],
        _ => [(-r * 0.29, -r * 0.24, r * 0.5), (r * 0.29, -r * 0.24, r * 0.5), (0, r * 0.32, r * 0.5)],
    };

    public static IEnumerable<PlacedSign> Signs(WorldNode node, double r, bool step, int count = 0)
    {
        var scale = step ? r / 40 : Math.Clamp(r / 28, 0.45, 2.2);

        // A step's signs stand in its upper half, each as far out as the ring of what it holds and no further.
        var far = HeldReach(r) - (SignReach * scale);
        var (aslant, top) = step ? (far * Math.Sqrt(0.5), far) : (r * 0.72, r * 0.72);
        var counted = node.Kind == NodeKind.Repository || (node.Kind == NodeKind.Desk && count > 0);
        // A stalled mark carries its own sign in place of its state's, which would say it is running.
        if ((!counted || node.State == NodeState.Failed) && !node.Stalled)
        {
            yield return new PlacedSign(SignKind.State, aslant, -aslant, scale);
        }

        if ((node.WaitsOnHuman || node.WaitsInside) && node.State != NodeState.AwaitingHuman)
        {
            yield return step ? new PlacedSign(SignKind.Waits, 0, -top, scale) : new PlacedSign(SignKind.Waits, aslant, aslant, scale);
        }

        if (node.Stalled)
        {
            yield return new PlacedSign(SignKind.Stalled, -aslant, -aslant, scale);
        }

        if (count > 0)
        {
            yield return new PlacedSign(SignKind.Count, aslant, -aslant, scale * 1.6);
        }
    }

    /// <summary>
    /// How far from its centre the furthest of what a mark draws reaches, its name aside: its circle with the widest
    /// edge it is given, the ring of what it holds or of its progress, and its signs. For a step it is the ring's
    /// outer edge whether or not one is drawn, so that every arrow stops as far from one step as from another.
    /// </summary>
    public static double Reach(WorldNode node, double r, bool step, bool held)
    {
        var reach = r + 3;
        if (step || held)
        {
            reach = Math.Max(reach, HeldReach(r));
        }

        if (!held && (node is { Kind: NodeKind.Task, Progress.Total: > 0 } || node is { Kind: NodeKind.Agent, State: NodeState.Running, Stalled: false }))
        {
            reach = Math.Max(reach, r + 7.5);
        }

        return Signs(node, r, step).Select(s => Math.Sqrt((s.X * s.X) + (s.Y * s.Y)) + s.R).Append(reach).Max();
    }

    /// <summary>
    /// How far from a mark's centre a line with an arrow's head ends, coming toward the centre: the head's tip is
    /// then clear of all the mark draws, and the rest of the head is further out than its tip.
    /// </summary>
    public static double Arrival(double reach) => reach + HeadBeyond + HeadGap;

    // A step's glyph, raised from the middle to leave the lower edge to its name.

    public static double GlyphRaise(double r) => r * 0.1;

    /// <summary>How many times over a step draws the shape of its kind.</summary>
    public static double GlyphScale(double r) => r / 24;

    /// <summary>The radius of the line a step's name is written on: the lower half of a circle inside its own.</summary>
    public static double NameLine(double r) => r * 0.84;

    public static double NameSize(double r) => Math.Round(r * 0.36, 2);

    /// <summary>The lower half of a circle about (0, 0), left to right, so that words along it are the right way up.</summary>
    public static string NameArc(double r)
    {
        var at = NameLine(r);
        return $"M{PlaneIcons.N(-at)} 0 A{PlaneIcons.N(at)} {PlaneIcons.N(at)} 0 0 0 {PlaneIcons.N(at)} 0";
    }

    /// <summary>
    /// A name as much of it as a step's arc holds, ending in "…" where it is cut. How wide a word is drawn only a
    /// browser knows, so each letter is taken for its usual share of the letters' size.
    /// </summary>
    public static string Fit(string name, double r)
    {
        // A little of each end is left, where the words would turn up past the middle of the step.
        var room = Math.PI * NameLine(r) * 0.86 / NameSize(r);
        if (Wide(name) <= room)
        {
            return name;
        }

        for (var limit = name.Length - 1; limit > 2; limit--)
        {
            var cut = Format.Cut(name, limit);
            if (Wide(cut) <= room)
            {
                return cut;
            }
        }

        return Format.Cut(name, 2);

        static double Wide(string text) => text.EnumerateRunes().Sum(Letter);

        static double Letter(Rune rune) => rune.Value switch
        {
            >= 0x2E80 => 1.05,
            'm' or 'w' or 'M' or 'W' or '@' or '…' => 0.92,
            'i' or 'j' or 'l' or 'I' or 'f' or 't' or 'r' or ' ' or '.' or ',' or ':' or ';' or '\'' or '|' or '!' or '(' or ')' => 0.38,
            _ => Rune.GetUnicodeCategory(rune) == UnicodeCategory.UppercaseLetter ? 0.74 : 0.62,
        };
    }
}
