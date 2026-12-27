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
        return [.. items.Where(i => i.Value is not null).Select(i => (i.Name, i.Value!, i.Field, i.Without))];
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
