using Salon.Core;

namespace Salon.UI;

/// <summary>A recorded place in words, as the dialog lists it before sending and the list of feedback after.</summary>
internal static class FeedbackRecorded
{
    /// <summary>
    /// Each item of the place that holds something, and the place without it. <c>Field</c> is what the item is called
    /// in the place as <c>feedback.js</c> holds it.
    /// </summary>
    public static List<(string Name, string Value, string Field, Func<FeedbackPlace, FeedbackPlace> Without)> Recorded(FeedbackPlace place)
    {
        (string Name, string? Value, string Field, Func<FeedbackPlace, FeedbackPlace> Without)[] items =
        [
            ("Address", place.Address, "address", p => p with { Address = null }),
            ("Selected node", place.Node, "node", p => p with { Node = null }),
            ("Selected text", place.Selection, "selection", p => p with { Selection = null }),
            ("Focus", Said(place.Focus), "focus", p => p with { Focus = null }),
            ("Under pointer", Said(place.Pointer), "pointer", p => p with { Pointer = null }),
            ("Tip", place.Tip, "tip", p => p with { Tip = null }),
            ("Pointer and tip", place.ByButton == true ? "Not taken by the button" : null, "byButton", p => p with { ByButton = null }),
            ("Bar panel", Opened(place.BarPanel), "barPanel", p => p with { BarPanel = null }),
            ("Machine panel", Opened(place.MachinePanel), "machinePanel", p => p with { MachinePanel = null }),
            ("Drawer", Opened(place.Drawer), "drawer", p => p with { Drawer = null }),
            ("Dialog", Said(place.Dialog), "dialog", p => p with { Dialog = null }),
            ("Plane", place.Plane is { } plane ? FormattableString.Invariant($"{plane.Scene ?? "Top"}, at {plane.X:0}, {plane.Y:0}, scale {plane.Scale:0.##}") : null, "plane", p => p with { Plane = null }),
            ("Column scroll", place.ColumnScroll is { } scrolled ? FormattableString.Invariant($"{scrolled} px") : null, "columnScroll", p => p with { ColumnScroll = null }),
            ("Window", place.Window is { } window ? FormattableString.Invariant($"{window.Width} × {window.Height}") : null, "window", p => p with { Window = null }),
            ("Colours", place.Scheme, "scheme", p => p with { Scheme = null }),
        ];
        return [.. items.Where(i => i.Value is not null).Select(i => (i.Name, i.Value!, i.Field, i.Without)), .. Marked(place)];
    }

    /// <summary>How many elements of the marked area the bounds left out, in words; null where none.</summary>
    public static string? LeftOut(FeedbackPlace place) => place.Area is { LeftOut: > 0 } area
        ? FormattableString.Invariant($"{area.LeftOut} more element{(area.LeftOut == 1 ? "" : "s")} left out")
        : null;

    private static IEnumerable<(string, string, string, Func<FeedbackPlace, FeedbackPlace>)> Marked(FeedbackPlace place) =>
        (place.Area?.Elements ?? []).OfType<FeedbackElement>().Select((element, i) =>
        {
            var key = element.Key;
            // A control's label is often the text it shows, which is said once.
            var said = Said(element.Label == element.Text ? element with { Label = null } : element);
            var text = element.Text is { } shown ? $"“{shown}”" : null;
            return (
                FormattableString.Invariant($"Element {i + 1}"),
                string.Join(' ', new[] { element.Shortcode, text, said }.Where(part => !string.IsNullOrEmpty(part))),
                "area:" + key,
                (Func<FeedbackPlace, FeedbackPlace>)(p => WithoutElement(p, key)));
        });

    // With its last element removed, there is no area.
    private static FeedbackPlace WithoutElement(FeedbackPlace place, string? key)
    {
        if (place.Area is not { } area)
        {
            return place;
        }

        var elements = (area.Elements ?? []).Where(e => e?.Key != key).ToList();
        return place with { Area = elements.Count > 0 ? area with { Elements = elements } : null };
    }

    private static string? Opened(bool? open) => open == true ? "Open" : null;

    private static string? Said(FeedbackElement? element)
    {
        if (element is null)
        {
            return null;
        }

        var tag = element.Tag
            + (element.Id is { } id ? "#" + id : "")
            + string.Concat((element.Classes ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(c => "." + c));
        var role = element.Role is { } r ? $" role={r}" : "";
        var label = element.Label is { } l ? $" “{l}”" : "";
        return tag + role + label;
    }
}
