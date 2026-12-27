using Salon.Core;

namespace Salon.UI.Plane;

/// <summary>Whose words are given room first: the lower, the sooner.</summary>
internal enum LabelRank
{
    Selected,
    WaitsOnYou,
    /// <summary>A control's word, which says what a press does.</summary>
    Control,
    /// <summary>A Specialist: no placing of marks clears it of a plan's long name on a phone, and it must keep its own.</summary>
    Specialist,
    /// <summary>The Desk, running or not: a neighbour's name must not take its room.</summary>
    Desk,
    UnderWay,
    NotFinished,
    Finished,
}

/// <summary>
/// Which way a mark's words run from it: about its middle, or to one side, ending or starting at its far edge, so that
/// they still stand over or under their own mark.
/// </summary>
public enum Aside
{
    None,
    Left,
    Right,
}

/// <summary>
/// The words a mark would have under it: <paramref name="Size"/> as the stylesheet sets them and
/// <paramref name="Below"/> the distance from the mark's middle to their top, both in the plane's units.
/// </summary>
internal sealed record Wanted(string Key, Mark Mark, string Text, LabelRank Rank, double Size, double Below)
{
    /// <summary>What is written where there is no room for the text even cut short; nothing when null.</summary>
    public string? Least { get; init; }

    /// <summary>
    /// For words that share room with their like, being of what waits on the person: the box they may not leave when
    /// they stand to one side. Null for words that only stand about their mark's middle and give way to none.
    /// </summary>
    public Box? Shares { get; init; }
}

/// <summary>
/// How a mark's words differ from how the stylesheet would draw them: none where there is no room for them,
/// a size where they would be too small to read, the distance to their top where they stand over the mark, and
/// the side they run to where they do not stand about its middle.
/// </summary>
internal sealed record Placed(string? Text, double? Size = null, double? Y = null, Aside Aside = Aside.None);

/// <summary>Which words of marks are drawn at a zoom, how large and on which side, so that none lies on another thing.</summary>
internal static class PlaneLabels
{
    /// <summary>The least size of words on the screen, in pixels.</summary>
    internal const double Legible = 12;

    /// <summary>The zoom below which the stylesheet hides words that have no size of their own, as plane.js marks it.</summary>
    internal const double Far = 0.3;

    /// <summary>The width of a letter and the height of a line, as shares of the size. Both err on the wide side.</summary>
    private const double LetterWidth = 0.6, LineHeight = 1.25;

    private const int ShortCut = 14;

    /// <summary>How many names in one another's way are moved to make room for one more.</summary>
    private const int Moves = 2;

    /// <summary>One place a mark's words may take.</summary>
    private sealed record Seat(string Text, double Y, Aside Aside, Box Box);

    /// <summary>The room, in pixels, of the view switch at the top right and of the key at the bottom left.</summary>
    private const double SwitchWidth = 100, SwitchHeight = 48, KeyWidth = 80, KeyHeight = 48;

    internal static LabelRank Rank(WorldNode node, bool selected) =>
        selected ? LabelRank.Selected
        : node.WaitsOnHuman || node.WaitsInside || node.State is NodeState.AwaitingHuman or NodeState.Escalated ? LabelRank.WaitsOnYou
        : node.Kind == NodeKind.Specialist ? LabelRank.Specialist
        : node.Kind is NodeKind.Desk or NodeKind.Repository ? LabelRank.Desk
        : node.State == NodeState.Running || node.Checking ? LabelRank.UnderWay
        : node.Live || node.Unread || node.State == NodeState.Waiting ? LabelRank.NotFinished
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
    internal static Box BoxOf(Mark mark, string text, double size, double y, Aside aside = Aside.None)
    {
        var width = text.Length * LetterWidth * size;
        var left = aside switch
        {
            Aside.Left => mark.X + mark.R - width,
            Aside.Right => mark.X - mark.R,
            _ => mark.X - (width / 2),
        };
        return new Box(left, mark.Y + y, width, LineHeight * size);
    }

    /// <summary>
    /// The words that differ, by key. In order of rank each is tried under its mark, then over it, then cut short, then as its least;
    /// what lies on a thing taken, or on words placed before it, in every one of those is left out. Words that
    /// <see cref="Wanted.Shares">share</see> are also tried to each side, and those in the way of one that would be left out
    /// move or are cut shorter.
    /// </summary>
    /// <param name="taken">What no words may lie on, each with the key of the mark it is, which its own words are not tried against.</param>
    internal static Dictionary<string, Placed> Of(IEnumerable<Wanted> wanted, IReadOnlyList<(string? Key, Box Box)> taken, double zoom)
    {
        // Far out, finished work keeps no words and no room.
        var labels = wanted.Where(w => zoom >= Far || w.Rank != LabelRank.Finished)
            .OrderBy(w => w.Rank).ThenBy(w => w.Shares is not null)
            .Select(w =>
            {
                var size = Math.Max(w.Size, Math.Ceiling(Legible / zoom));
                var seats = Seats(w, size).Where(s => !taken.Any(t => t.Key != w.Key && Overlap(t.Box, s.Box))).ToList();
                return (Words: w, Size: size, Seats: seats);
            })
            .ToList();
        var seated = new Dictionary<string, Seat>(StringComparer.Ordinal);
        var sharing = new Dictionary<string, List<Seat>>(StringComparer.Ordinal);
        foreach (var (words, _, seats) in labels.Where(l => l.Words.Rank <= LabelRank.WaitsOnYou))
        {
            if (words.Shares is null)
            {
                TakeFree(seated, words.Key, seats);
            }
            else
            {
                sharing[words.Key] = seats;
                MakeRoom(words.Key, sharing, seated, new HashSet<string>(StringComparer.Ordinal), Moves);
            }
        }

        // Once all that share are in, each takes a place again, as a later move may have opened a better one. Of those
        // left to its longest words it takes the first that costs the fewest of those ranking next their names.
        var next = labels.Where(l => l.Words.Rank is > LabelRank.WaitsOnYou and < LabelRank.UnderWay).ToList();
        foreach (var (words, _, seats) in labels.Where(l => sharing.ContainsKey(l.Words.Key)))
        {
            var free = seats.Where(s => IsFree(seated, words.Key, s)).ToList();
            if (free.Count > 0)
            {
                var within = words.Shares!.Value;
                var near = next.Where(l => l.Words.Mark.X >= within.X && l.Words.Mark.X <= within.X + within.Width
                    && l.Words.Mark.Y >= within.Y && l.Words.Mark.Y <= within.Y + within.Height).ToList();
                seated[words.Key] = free.Where(s => s.Text == free[0].Text).MinBy(s =>
                {
                    var trial = new Dictionary<string, Seat>(seated, StringComparer.Ordinal) { [words.Key] = s };
                    return near.Count(l => !TakeFree(trial, l.Words.Key, l.Seats));
                })!;
            }
        }

        foreach (var (words, _, seats) in labels.Where(l => l.Words.Rank > LabelRank.WaitsOnYou))
        {
            TakeFree(seated, words.Key, seats);
        }

        var differ = new Dictionary<string, Placed>(StringComparer.Ordinal);
        foreach (var (label, size, _) in labels)
        {
            if (!seated.TryGetValue(label.Key, out var seat))
            {
                differ[label.Key] = new Placed(null);
                continue;
            }

            var moved = seat.Y != label.Below;
            if (size > label.Size || moved || seat.Text != label.Text || seat.Aside != Aside.None)
            {
                differ[label.Key] = new Placed(seat.Text, size > label.Size ? size : null, moved ? Math.Round(seat.Y, 2) : null, seat.Aside);
            }
        }

        return differ;

        static bool IsFree(Dictionary<string, Seat> among, string key, Seat seat) =>
            !among.Any(o => o.Key != key && Overlap(o.Value.Box, seat.Box));

        static bool TakeFree(Dictionary<string, Seat> among, string key, List<Seat> seats)
        {
            if (seats.FirstOrDefault(s => IsFree(among, key, s)) is not { } free)
            {
                return false;
            }

            among[key] = free;
            return true;
        }
    }

    /// <summary>The places a mark's words may take, the best first: longer words before shorter, and about the middle before aside.</summary>
    private static IEnumerable<Seat> Seats(Wanted label, double size)
    {
        double[] lines = [label.Below, -label.Below - (LineHeight * size)];
        foreach (var text in new[] { label.Text, Format.Cut(label.Text, ShortCut), label.Least }.OfType<string>().Distinct())
        {
            foreach (var y in lines)
            {
                yield return new Seat(text, y, Aside.None, BoxOf(label.Mark, text, size, y));
            }

            if (label.Shares is not { } within)
            {
                continue;
            }

            foreach (var y in lines)
            {
                foreach (var aside in new[] { Aside.Left, Aside.Right })
                {
                    // Words narrower than their mark gain nothing aside.
                    var box = BoxOf(label.Mark, text, size, y, aside);
                    if (box.Width > 2 * label.Mark.R && box.X >= within.X && box.X + box.Width <= within.X + within.Width)
                    {
                        yield return new Seat(text, y, aside, box);
                    }
                }
            }
        }
    }

    /// <summary>
    /// Seats words that share room: in a free place, or in one whose holders can each be seated again elsewhere,
    /// <paramref name="moves"/> deep. Words that do not share, and those <paramref name="moving"/> others, stay.
    /// </summary>
    private static bool MakeRoom(string key, Dictionary<string, List<Seat>> sharing, Dictionary<string, Seat> seated, HashSet<string> moving, int moves)
    {
        if (sharing[key].FirstOrDefault(s => InWay(s).Count == 0) is { } free)
        {
            seated[key] = free;
            return true;
        }

        if (moves == 0)
        {
            return false;
        }

        moving.Add(key);
        var found = false;
        // The shortest words first: they are in the fewest others' way.
        foreach (var seat in sharing[key].OrderBy(s => s.Text.Length))
        {
            var inWay = InWay(seat);
            if (!inWay.All(other => sharing.ContainsKey(other) && !moving.Contains(other)))
            {
                continue;
            }

            var before = seated.ToList();
            inWay.ForEach(other => seated.Remove(other));
            seated[key] = seat;
            found = inWay.All(other => MakeRoom(other, sharing, seated, moving, moves - 1));
            if (found)
            {
                break;
            }

            seated.Clear();
            before.ForEach(held => seated.Add(held.Key, held.Value));
        }

        moving.Remove(key);
        return found;

        List<string> InWay(Seat seat) => [.. seated.Where(s => s.Key != key && Overlap(s.Value.Box, seat.Box)).Select(s => s.Key)];
    }

    internal static bool Overlap(Box a, Box b) => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
}
