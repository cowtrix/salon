using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Salon.UI.Plane;

/// <summary>An SVG text element. Razor takes a text tag for its own, so the element is built here.</summary>
public sealed class PlaneText : ComponentBase
{
    [Parameter]
    public string? Class { get; set; }

    [Parameter]
    public string? X { get; set; }

    [Parameter]
    public string? Y { get; set; }

    [Parameter]
    public string? Style { get; set; }

    [Parameter, EditorRequired]
    public string Text { get; set; } = "";

    /// <summary>The id of a path, in the same svg, that the text is set along, centred on it. The text is then given in a textPath.</summary>
    [Parameter]
    public string? Along { get; set; }

    /// <summary>Whether the text is left out of the spoken page.</summary>
    [Parameter]
    public bool Hidden { get; set; }

    /// <summary>An id for a path that words are set along: letters, digits and hyphens kept, every other character written as its code.</summary>
    internal static string IdOf(string prefix, string of)
    {
        var id = new System.Text.StringBuilder(prefix);
        foreach (var c in of)
        {
            if (c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z') or (>= '0' and <= '9') or '-')
            {
                id.Append(c);
            }
            else
            {
                id.Append('_').Append(((int)c).ToString("x", System.Globalization.CultureInfo.InvariantCulture)).Append('_');
            }
        }

        return id.ToString();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "text");
        builder.AddAttribute(1, "class", Class);
        builder.AddAttribute(2, "x", X);
        builder.AddAttribute(3, "y", Y);
        builder.AddAttribute(4, "style", Style);
        if (Hidden)
        {
            builder.AddAttribute(5, "aria-hidden", "true");
        }

        if (Along is null)
        {
            builder.AddContent(6, Text);
        }
        else
        {
            builder.OpenElement(7, "textPath");
            builder.AddAttribute(8, "href", $"#{Along}");
            builder.AddAttribute(9, "startOffset", "50%");
            builder.AddAttribute(10, "text-anchor", "middle");
            builder.AddContent(11, Text);
            builder.CloseElement();
        }

        builder.CloseElement();
    }
}
