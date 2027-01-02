using Salon.Core;

namespace Salon.UI.Plane;

/// <summary>Whose words are given room first: the lower, the sooner.</summary>
internal enum LabelRank
{
    Selected,
    WaitsOnYou,
    /// <summary>A Specialist: its whole name must have room before the addresses take theirs.</summary>
    Specialist,
    /// <summary>The Desk, running or not: a neighbour's name must not take its room.</summary>
    Desk,
    UnderWay,
    NotFinished,
    Finished,
}

/// <summary>
/// The words a mark would have under it: <paramref name="Size"/> as the stylesheet sets them and
/// <paramref name="Below"/> the distance from the mark's middle to their top, both in the plane's units.
/// </summary>
internal sealed record Wanted(string Key, Mark Mark, string Text, LabelRank Rank, double Size, double Below)
{
    /// <summary>For a step's name, which may be cut short where there is no room for the whole of it.</summary>
    public bool Cuts { get; init; }

    /// <summary>
    /// For a name that may be cut: the room past whose sides the words do not reach, a step's in its plan's scene the
    /// plan's background. The name is cut to the letters it holds about the mark, and one with no room for a few is
    /// left out.
    /// </summary>
    public Box? Within { get; init; }

    /// <summary>
    /// For a name in a row, whose <see cref="Within"/> is its own place: it is cut to all the letters that holds, and
    /// not first to a short length.
    /// </summary>
    public bool Fills { get; init; }
}

/// <summary>
/// How a mark's words differ from how the stylesheet would draw them: none where there is no room for them,
/// a size where they would be too small to read, and the distance to their top where they stand over the mark.
/// </summary>
internal sealed record Placed(string? Text, double? Size = null, double? Y = null);

/// <summary>Which words of marks are drawn at a zoom, how large, and under or over, so that none lies on another thing.</summary>
internal static class PlaneLabels
{
    /// <summary>The least size of words on the screen, in pixels.</summary>
    internal const double Legible = 12;

    /// <summary>The zoom below which the stylesheet hides words that have no size of their own, as plane.js marks it.</summary>
    internal const double Far = 0.3;

    /// <summary>The width of a letter and the height of a line, as shares of the size. Both err on the wide side.</summary>
    private const double LetterWidth = 0.6, LineHeight = 1.25;

    private const int ShortCut = 14, LeastCut = 6;

    /// <summary>One place a mark's words may take.</summary>
    private sealed record Seat(string Text, double Y, Box Box);

    /// <summary>The room, in pixels, of the view switch at the top right and of the key at the bottom left.</summary>
    private const double SwitchWidth = 100, SwitchHeight = 48, KeyWidth = 80, KeyHeight = 48;

    internal static LabelRank Rank(WorldNode node, bool selected) =>
        selected ? LabelRank.Selected
        : node.WaitsOnHuman || node.WaitsInside || node.State is NodeState.AwaitingHuman or NodeState.Escalated ? LabelRank.WaitsOnYou
        : node.Kind == NodeKind.Specialist ? LabelRank.Specialist
        : node.Kind is NodeKind.Desk or NodeKind.Repository ? LabelRank.Desk
        : node.State == NodeState.Running || node.Checking ? LabelRank.UnderWay
        : node.Live || node.Unread || node.State is NodeState.Waiting or NodeState.Quiet ? LabelRank.NotFinished
        : LabelRank.Finished;

    /// <summary>The size of a mark's words in salon.css.</summary>
    internal static double SizeOf(NodeKind kind, double zoom) => kind switch
    {
        NodeKind.Desk or NodeKind.Repository => zoom < Far ? 60 : 30,
        NodeKind.Task or NodeKind.Plan or NodeKind.PlanStep => 21,
        _ => 13,
    };

    /// <summary>The page's own controls, which lie over the corners of the view.</summary>
    internal static IEnumerable<Box> Controls(Box view, double zoom) =>
    [
        new(view.X + view.Width - (SwitchWidth / zoom), view.Y, SwitchWidth / zoom, SwitchHeight / zoom),
        new(view.X, view.Y + view.Height - (KeyHeight / zoom), KeyWidth / zoom, KeyHeight / zoom),
    ];

    /// <summary>The box the words take up with their top at <paramref name="y"/> from the mark's middle.</summary>
    internal static Box BoxOf(Mark mark, string text, double size, double y)
    {
        var width = text.Length * LetterWidth * size;
        return new Box(mark.X - (width / 2), mark.Y + y, width, LineHeight * size);
    }

    /// <summary>
    /// The words that differ, by key. In order of rank each is tried under its mark, then over it, then, where it may be,
    /// cut short; what lies on a thing taken, or on words placed before it, in every one of those is left out.
    /// </summary>
    /// <param name="taken">
    /// What no words may lie on, each with the key of the mark it is, which its own words are not tried against. The room
    /// of the words placed is added to it.
    /// </param>
    /// <param name="spare">
    /// Room that words keep off where another place for the same text does, such as that of names still to be placed.
    /// </param>
    internal static Dictionary<string, Placed> Of(
        IEnumerable<Wanted> wanted, List<(string? Key, Box Box)> taken, double zoom, IReadOnlyList<Box>? spare = null)
    {
        var differ = new Dictionary<string, Placed>(StringComparer.Ordinal);
        // Far out, finished work keeps no words and no room.
        foreach (var label in wanted.Where(w => zoom >= Far || w.Rank != LabelRank.Finished).OrderBy(w => w.Rank))
        {
            var size = Math.Max(label.Size, Math.Ceiling(Legible / zoom));
            var free = Seats(label, size).Where(s => !taken.Any(t => t.Key != label.Key && Overlap(t.Box, s.Box))).ToList();
            var seat = free.FirstOrDefault(s => s.Text == free[0].Text && spare?.Any(box => Overlap(box, s.Box)) != true)
                ?? free.FirstOrDefault();
            if (seat is null)
            {
                differ[label.Key] = new Placed(null);
                continue;
            }

            taken.Add((null, seat.Box));
            var moved = seat.Y != label.Below;
            if (size > label.Size || moved || seat.Text != label.Text)
            {
                differ[label.Key] = new Placed(seat.Text, size > label.Size ? size : null, moved ? Math.Round(seat.Y, 2) : null);
            }
        }

        return differ;
    }

    /// <summary>The places a mark's words may take, the best first: longer words before shorter.</summary>
    private static IEnumerable<Seat> Seats(Wanted label, double size)
    {
        double[] lines = [label.Below, -label.Below - (LineHeight * size)];
        // The letters that stand about the mark's middle without passing a side of what they keep within.
        var room = label.Within is { } box ? (int)(2 * Math.Min(label.Mark.X - box.X, box.X + box.Width - label.Mark.X) / (LetterWidth * size)) : int.MaxValue;
        string?[] texts =
        [
            label.Text,
            label.Cuts && !label.Fills ? Format.Cut(label.Text, ShortCut) : null,
            label.Cuts && room >= LeastCut && (label.Fills || room < ShortCut) ? Format.Cut(label.Text, room) : null,
        ];
        foreach (var text in texts.OfType<string>().Where(t => t.Length <= room).Distinct())
        {
            foreach (var y in lines)
            {
                yield return new Seat(text, y, BoxOf(label.Mark, text, size, y));
            }
        }
    }

    internal static bool Overlap(Box a, Box b) => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
}
