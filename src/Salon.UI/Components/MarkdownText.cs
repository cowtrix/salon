using System.Text;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Helpers;
using Markdig.Parsers;
using Markdig.Parsers.Inlines;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Salon.Core;

namespace Salon.UI.Components;

/// <summary>
/// Draws an agent's message as the Markdown it was written in. The text is read into a tree by a Markdown
/// parser and every element is built here from that tree, with each piece of the message added as text, so
/// nothing an agent writes is ever taken as markup: HTML in a message is shown as the characters it is.
/// Given the repository the text is of, an address written in it is a link to what it names, except in a code
/// block or a web link.
/// </summary>
public sealed partial class MarkdownText : ComponentBase
{
    private static readonly MarkdownPipeline Pipeline = BuildPipeline();

    private static MarkdownPipeline BuildPipeline()
    {
        var builder = new MarkdownPipelineBuilder()
            .UsePipeTables()
            .UseEmphasisExtras(Markdig.Extensions.EmphasisExtras.EmphasisExtraOptions.Strikethrough)
            .UseAutoLinks()
            .UseSoftlineBreakAsHardlineBreak();
        builder.InlineParsers.InsertBefore<EmphasisInlineParser>(new PathStars());
        return builder.Build();
    }

    /// <summary>A message longer than this is drawn as plain text. Reading Markdown can take time that grows with the square of its length, and this keeps the worst message to a fraction of a second.</summary>
    internal const int Longest = 30_000;

    /// <summary>How deep things may sit inside one another and still be drawn as what they are. Deeper is drawn as its text.</summary>
    internal const int Deepest = 48;

    private string? _prefix;

    [Parameter, EditorRequired]
    public string Text { get; set; } = "";

    /// <summary>The repository whose addresses the text writes; null where the text links nothing.</summary>
    [Parameter]
    public string? Repository { get; set; }

    [Inject]
    private OptionalParts Parts { get; set; } = null!;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        _prefix = Repository is null ? null : Parts.Tasks?.Repositories.FirstOrDefault(r => r.Key == Repository)?.Prefix;
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "markdown");
        if (Read(Text ?? "") is { } document)
        {
            Blocks(builder, document, tight: false, depth: 0);
        }
        else
        {
            builder.OpenElement(2, "p");
            builder.AddAttribute(3, "class", "plain");
            builder.AddContent(4, Text);
            builder.CloseElement();
        }

        builder.CloseElement();
    }

    /// <summary>The message as a tree, or null when it is too long or too deeply nested to be read as one: it is then drawn as it was written.</summary>
    private static MarkdownDocument? Read(string text)
    {
        if (text.Length > Longest)
        {
            return null;
        }

        try
        {
            return Markdig.Markdown.Parse(text, Pipeline);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <param name="tight">Inside a list whose items are not set apart, a paragraph is drawn as its text alone.</param>
    private void Blocks(RenderTreeBuilder builder, ContainerBlock blocks, bool tight, int depth)
    {
        if (depth > Deepest)
        {
            builder.AddContent(19, string.Concat(blocks.Descendants<LeafBlock>().Select(leaf => leaf.Inline is { } inline ? Flat(inline) : leaf.Lines.ToString())));
            return;
        }

        foreach (var block in blocks)
        {
            builder.OpenRegion(2);
            switch (block)
            {
                case HeadingBlock heading:
                    builder.OpenElement(0, heading.Level <= 2 ? "h4" : heading.Level == 3 ? "h5" : "h6");
                    Inlines(builder, heading.Inline, 0);
                    builder.CloseElement();
                    break;
                case ParagraphBlock paragraph when tight:
                    Inlines(builder, paragraph.Inline, 0);
                    break;
                case ParagraphBlock paragraph:
                    builder.OpenElement(1, "p");
                    Inlines(builder, paragraph.Inline, 0);
                    builder.CloseElement();
                    break;
                case ListBlock list:
                    builder.OpenElement(2, list.IsOrdered ? "ol" : "ul");
                    if (list.IsOrdered && int.TryParse(list.OrderedStart, out var start) && start != 1)
                    {
                        builder.AddAttribute(3, "start", start);
                    }

                    foreach (var item in list.OfType<ListItemBlock>())
                    {
                        builder.OpenRegion(4);
                        builder.OpenElement(0, "li");
                        Blocks(builder, item, tight: !list.IsLoose, depth + 1);
                        builder.CloseElement();
                        builder.CloseRegion();
                    }

                    builder.CloseElement();
                    break;
                case Table table:
                    Table(builder, table, depth + 1);
                    break;
                case QuoteBlock quote:
                    builder.OpenElement(5, "blockquote");
                    Blocks(builder, quote, tight: false, depth + 1);
                    builder.CloseElement();
                    break;
                case ThematicBreakBlock:
                    builder.OpenElement(6, "hr");
                    builder.CloseElement();
                    break;
                case LeafBlock leaf when leaf is CodeBlock or HtmlBlock:
                    builder.OpenElement(7, "pre");
                    builder.OpenElement(8, "code");
                    builder.AddContent(9, leaf.Lines.ToString());
                    builder.CloseElement();
                    builder.CloseElement();
                    break;
                case ContainerBlock container:
                    Blocks(builder, container, tight, depth + 1);
                    break;
                case LeafBlock { Inline: not null } other:
                    Inlines(builder, other.Inline, 0);
                    break;
            }

            builder.CloseRegion();
        }
    }

    private void Table(RenderTreeBuilder builder, Table table, int depth)
    {
        builder.OpenElement(10, "table");
        foreach (var row in table.OfType<TableRow>())
        {
            builder.OpenRegion(11);
            builder.OpenElement(0, "tr");
            foreach (var cell in row.OfType<TableCell>())
            {
                builder.OpenRegion(1);
                builder.OpenElement(0, row.IsHeader ? "th" : "td");
                Blocks(builder, cell, tight: true, depth);
                builder.CloseElement();
                builder.CloseRegion();
            }

            builder.CloseElement();
            builder.CloseRegion();
        }

        builder.CloseElement();
    }

    /// <summary>The words of a run and everything in it, with none of its marks. It walks without calling itself, so no depth is too much for it.</summary>
    private static string Flat(ContainerInline runs) =>
        string.Concat(runs.Descendants().Select(run => run switch
        {
            LiteralInline literal => literal.Content.ToString(),
            CodeInline code => code.Content,
            LineBreakInline => "\n",
            HtmlInline html => html.Tag,
            HtmlEntityInline entity => entity.Transcoded.ToString(),
            AutolinkInline auto => auto.Url,
            DelimiterInline delimiter => delimiter.ToLiteral(),
            _ => "",
        }));

    /// <param name="linked">Inside a web link, where no address is a link of its own.</param>
    private void Inlines(RenderTreeBuilder builder, ContainerInline? runs, int depth, bool linked = false)
    {
        var prefix = linked ? null : _prefix;
        if (runs is null)
        {
            return;
        }

        if (depth > Deepest)
        {
            builder.AddContent(19, Flat(runs));
            return;
        }

        foreach (var run in runs)
        {
            builder.OpenRegion(20);
            switch (run)
            {
                case LiteralInline literal when prefix is null:
                    builder.AddContent(0, literal.Content.ToString());
                    break;
                // The parser may cut a run of words into pieces, which are read for addresses as one.
                case LiteralInline { PreviousSibling: LiteralInline }:
                    break;
                case LiteralInline literal:
                    Words(builder, Run(literal), prefix);
                    break;
                case LineBreakInline:
                    builder.OpenElement(1, "br");
                    builder.CloseElement();
                    break;
                case CodeInline code when prefix is not null && Addresses.In(code.Content, prefix) is [{ Start: 0 } one] && one.Length == code.Content.Length:
                    Link(builder, one.Address, code.Content, code: true);
                    break;
                case CodeInline code:
                    builder.OpenElement(2, "code");
                    builder.AddContent(3, code.Content);
                    builder.CloseElement();
                    break;
                // Two underscores each side are how a file such as __init__.py is written far more often than bold is.
                case EmphasisInline { DelimiterChar: '_', DelimiterCount: >= 2 } dunder:
                    builder.AddContent(21, new string('_', dunder.DelimiterCount));
                    Inlines(builder, dunder, depth + 1, linked);
                    builder.AddContent(22, new string('_', dunder.DelimiterCount));
                    break;
                case EmphasisInline emphasis:
                    builder.OpenElement(4, emphasis.DelimiterChar == '~' ? "del" : emphasis.DelimiterCount >= 2 ? "strong" : "em");
                    Inlines(builder, emphasis, depth + 1, linked);
                    builder.CloseElement();
                    break;
                case LinkInline { IsImage: false, Url: { } address } link when Web(address):
                    builder.OpenElement(5, "a");
                    builder.AddAttribute(6, "href", address);
                    builder.AddAttribute(7, "target", "_blank");
                    builder.AddAttribute(8, "rel", "noopener noreferrer");
                    Inlines(builder, link, depth + 1, linked: true);
                    builder.CloseElement();
                    break;

                // A picture, or a link to anything but a web address, is drawn as its words and where it pointed.
                case LinkInline link:
                    Inlines(builder, link, depth + 1, linked);
                    if (link.Url is { Length: > 0 } pointed)
                    {
                        builder.AddContent(9, $" ({pointed})");
                    }

                    break;
                case AutolinkInline { IsEmail: false } auto when Web(auto.Url):
                    builder.OpenElement(10, "a");
                    builder.AddAttribute(11, "href", auto.Url);
                    builder.AddAttribute(12, "target", "_blank");
                    builder.AddAttribute(13, "rel", "noopener noreferrer");
                    builder.AddContent(14, auto.Url);
                    builder.CloseElement();
                    break;
                case AutolinkInline auto:
                    builder.AddContent(15, auto.Url);
                    break;
                case HtmlInline html:
                    builder.AddContent(16, html.Tag);
                    break;
                case HtmlEntityInline entity:
                    builder.AddContent(17, entity.Transcoded.ToString());
                    break;
                // A bracket or a mark that found no partner is the character it was.
                case DelimiterInline delimiter:
                    builder.AddContent(23, delimiter.ToLiteral());
                    Inlines(builder, delimiter, depth + 1, linked);
                    break;
                case ContainerInline container:
                    Inlines(builder, container, depth + 1, linked);
                    break;
                default:
                    builder.AddContent(18, run.ToString());
                    break;
            }

            builder.CloseRegion();
        }
    }

    private static string Run(LiteralInline first)
    {
        if (first.NextSibling is not LiteralInline)
        {
            return first.Content.ToString();
        }

        var words = new StringBuilder();
        for (var piece = first; piece is not null; piece = piece.NextSibling as LiteralInline)
        {
            words.Append(piece.Content.AsSpan());
        }

        return words.ToString();
    }

    private void Words(RenderTreeBuilder builder, string text, string prefix)
    {
        var drawn = 0;
        foreach (var mention in Addresses.In(text, prefix))
        {
            builder.OpenRegion(24);
            builder.AddContent(0, text[drawn..mention.Start]);
            builder.OpenRegion(1);
            Link(builder, mention.Address, text.Substring(mention.Start, mention.Length), code: false);
            builder.CloseRegion();
            builder.CloseRegion();
            drawn = mention.Start + mention.Length;
        }

        builder.AddContent(25, drawn == 0 ? text : text[drawn..]);
    }

    private void Link(RenderTreeBuilder builder, string address, string written, bool code)
    {
        builder.OpenComponent<WorkLink>(26);
        builder.AddComponentParameter(27, nameof(WorkLink.Repository), Repository);
        builder.AddComponentParameter(28, nameof(WorkLink.Address), address);
        builder.AddComponentParameter(29, nameof(WorkLink.Written), written);
        builder.AddComponentParameter(30, nameof(WorkLink.Code), code);
        builder.CloseComponent();
    }

    private static bool Web(string address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https";

    /// <summary>
    /// Takes the stars of a path, such as src/**/*.cs, as the characters they are, before they can be read as
    /// marks: the stars of two such paths pair as bold or italic and are lost, so that a plan's territory reads
    /// as other paths than it says. It sees no code, whose text is read before it.
    /// </summary>
    private sealed partial class PathStars : InlineParser
    {
        public PathStars() => OpeningCharacters = ['*'];

        public override bool Match(InlineProcessor processor, ref StringSlice slice)
        {
            var text = slice.Text;
            var start = slice.Start;
            var end = start;
            while (end <= slice.End && text[end] == '*')
            {
                end++;
            }

            var before = slice.PeekCharExtra(-1);
            var path = before == '/'
                // **/*.cs and **/Program.cs, but not the bold of **/clear**.
                || GlobTail().IsMatch(text, end)
                // Salon.*, SAL-PL-9-*.md and Foo*Tests in a path.
                || (end - start == 1
                    && (char.IsPunctuation(before) || char.IsLetterOrDigit(slice.PeekCharExtra(1)))
                    && text.AsSpan(0, start).LastIndexOf('/') > text.AsSpan(0, start).LastIndexOfAny(' ', '\n', '\t'));
            if (!path)
            {
                return false;
            }

            processor.Inline = new LiteralInline(new string('*', end - start));
            slice.Start = end;
            return true;
        }

        [GeneratedRegex(@"\G/(\*|[^\s*]*[./])")]
        private static partial Regex GlobTail();
    }
}
