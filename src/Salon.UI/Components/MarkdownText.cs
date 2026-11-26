using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Salon.UI.Components;

/// <summary>
/// Draws an agent's message as the Markdown it was written in. Every element is built here and every piece of
/// the message is added as text, so nothing an agent writes is ever taken as markup.
/// </summary>
public sealed class MarkdownText : ComponentBase
{
    [Parameter, EditorRequired]
    public string Text { get; set; } = "";

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "markdown");
        foreach (var block in Markdown.Parse(Text))
        {
            builder.OpenRegion(2);
            switch (block)
            {
                case Heading heading:
                    builder.OpenElement(0, heading.Level <= 2 ? "h4" : heading.Level == 3 ? "h5" : "h6");
                    Draw(builder, heading.Inside);
                    builder.CloseElement();
                    break;
                case CodeBlock code:
                    builder.OpenElement(0, "pre");
                    builder.OpenElement(1, "code");
                    builder.AddContent(2, code.Text);
                    builder.CloseElement();
                    builder.CloseElement();
                    break;
                case ListBlock list:
                    builder.OpenElement(0, list.Numbered ? "ol" : "ul");
                    foreach (var inside in list.Items)
                    {
                        builder.OpenRegion(1);
                        builder.OpenElement(0, "li");
                        Draw(builder, inside);
                        builder.CloseElement();
                        builder.CloseRegion();
                    }

                    builder.CloseElement();
                    break;
                case Paragraph paragraph:
                    builder.OpenElement(0, "p");
                    Draw(builder, paragraph.Inside);
                    builder.CloseElement();
                    break;
            }

            builder.CloseRegion();
        }

        builder.CloseElement();
    }

    private static void Draw(RenderTreeBuilder builder, IReadOnlyList<Inline> runs)
    {
        foreach (var run in runs)
        {
            builder.OpenRegion(10);
            switch (run)
            {
                case Plain plain:
                    builder.AddContent(0, plain.Text);
                    break;
                case LineBreak:
                    builder.OpenElement(0, "br");
                    builder.CloseElement();
                    break;
                case CodeSpan code:
                    builder.OpenElement(0, "code");
                    builder.AddContent(1, code.Text);
                    builder.CloseElement();
                    break;
                case Strong strong:
                    builder.OpenElement(0, "strong");
                    Draw(builder, strong.Inside);
                    builder.CloseElement();
                    break;
                case Emphasis emphasis:
                    builder.OpenElement(0, "em");
                    Draw(builder, emphasis.Inside);
                    builder.CloseElement();
                    break;
                case Link link:
                    builder.OpenElement(0, "a");
                    builder.AddAttribute(1, "href", link.Address);
                    builder.AddAttribute(2, "target", "_blank");
                    builder.AddAttribute(3, "rel", "noopener noreferrer");
                    Draw(builder, link.Inside);
                    builder.CloseElement();
                    break;
            }

            builder.CloseRegion();
        }
    }
}
