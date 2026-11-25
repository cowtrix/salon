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

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "text");
        builder.AddAttribute(1, "class", Class);
        builder.AddAttribute(2, "x", X);
        builder.AddAttribute(3, "y", Y);
        builder.AddAttribute(4, "style", Style);
        builder.AddContent(5, Text);
        builder.CloseElement();
    }
}
