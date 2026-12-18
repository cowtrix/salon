using Salon.Core;

namespace Salon.UI.Plane;

/// <summary>Whose words are given room first: the lower, the sooner.</summary>
internal enum LabelRank
{
    Selected,
    WaitsOnYou,
    UnderWay,
    Desk,
    NotFinished,
    Finished,
}

/// <summary>
/// The words a mark would have under it: <paramref name="Size"/> as the stylesheet sets them and
/// <paramref name="Below"/> the distance from the mark's middle to their top, both in the plane's units.
/// </summary>
internal sealed record Wanted(string Key, Mark Mark, string Text, LabelRank Rank, double Size, double Below)
{
    /// <summary>What is written where there is no room for the text even cut short; nothing when null.</summary>
    public string? Least { get; init; }
}

/// <summary>
/// How a mark's words differ from how the stylesheet would draw them: none where there is no room for them,
/// a size where they would be too small to read, and the distance to their top where they stand over the mark.
/// </summary>
internal sealed record Placed(string? Text, double? Size = null, double? Y = null);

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

    /// <summary>The room, in pixels, of the view switch at the top right and of the key at the bottom left.</summary>
    private const double SwitchWidth = 100, SwitchHeight = 48, KeyWidth = 80, KeyHeight = 48;

    internal static LabelRank Rank(WorldNode node, bool selected) =>
        selected ? LabelRank.Selected
        : node.WaitsOnHuman || node.WaitsInside || node.State is NodeState.AwaitingHuman or NodeState.Escalated ? LabelRank.WaitsOnYou
        : node.State == NodeState.Running || node.Checking ? LabelRank.UnderWay
        : node.Kind is NodeKind.Desk or NodeKind.Repository ? LabelRank.Desk
        : node.Live || node.State == NodeState.Waiting ? LabelRank.NotFinished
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
    /// The words that differ, by key. In order of rank each is tried under its mark, then over it, then cut short, then as its least;
    /// what lies on a thing taken, or on words placed before it, in every one of those is left out.
    /// </summary>
    /// <param name="taken">What no words may lie on, each with the key of the mark it is, which its own words are not tried against.</param>
    internal static Dictionary<string, Placed> Of(IEnumerable<Wanted> wanted, IReadOnlyList<(string? Key, Box Box)> taken, double zoom)
    {
        var differ = new Dictionary<string, Placed>(StringComparer.Ordinal);
        var placed = new List<Box>();
        foreach (var label in wanted.OrderBy(w => w.Rank))
        {
            // Far out, finished work keeps no words and no room.
            if (zoom < Far && label.Rank == LabelRank.Finished)
            {
                continue;
            }

            var size = Math.Max(label.Size, Math.Ceiling(Legible / zoom));
            var found = false;
            foreach (var text in new[] { label.Text, Format.Cut(label.Text, ShortCut), label.Least }.OfType<string>().Distinct())
            {
                foreach (var y in new[] { label.Below, -label.Below - (LineHeight * size) })
                {
                    var box = BoxOf(label.Mark, text, size, y);
                    if (taken.Any(t => t.Key != label.Key && Overlap(t.Box, box)) || placed.Any(p => Overlap(p, box)))
                    {
                        continue;
                    }

                    placed.Add(box);
                    found = true;
                    var moved = y != label.Below;
                    if (size > label.Size || moved || text != label.Text)
                    {
                        differ[label.Key] = new Placed(text, size > label.Size ? size : null, moved ? Math.Round(y, 2) : null);
                    }

                    break;
                }

                if (found)
                {
                    break;
                }
            }

            if (!found)
            {
                differ[label.Key] = new Placed(null);
            }
        }

        return differ;
    }

    internal static bool Overlap(Box a, Box b) => a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;
}
