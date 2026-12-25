using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Salon.Engine;

/// <summary>
/// The text a reader of an HTML page sees: the title, then each heading, paragraph, list item, table row and code
/// block on lines of its own, with a link's address beside its words except in a <c>pre</c> block. Scripts, styles
/// and what is hidden are left out. Any input gives text: broken markup is never an error.
/// </summary>
internal sealed class HtmlText
{
    // Nesting past this is not followed, so that a page of unclosed tags costs no more for each tag than this.
    private const int Deepest = 256;

    private static readonly HashSet<string> Empty =
        ["area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "param", "source", "track", "wbr"];

    // Code, which is never shown. One string, as the second name quoted alone reads as the fake provider's option.
    private static readonly HashSet<string> CodeElements = [.. "style script".Split(' ')];

    // Their content is not markup: it runs to their own end tag.
    private static readonly HashSet<string> Unparsed =
        [.. CodeElements, "noscript", "iframe", "noembed", "noframes", "textarea", "title"];

    private static readonly HashSet<string> NeverShown = ["svg", "template", "datalist", "canvas", "video", "audio"];

    // A blank line stands around these, and a line break around the others.
    private static readonly HashSet<string> Spaced = ["p", "h1", "h2", "h3", "h4", "h5", "h6", "ul", "ol", "dl", "table", "pre", "blockquote"];

    private static readonly HashSet<string> Lined =
    [
        "address", "article", "aside", "body", "caption", "center", "dd", "details", "div", "dt", "fieldset", "figcaption",
        "figure", "footer", "form", "header", "hr", "legend", "li", "main", "menu", "nav", "option", "section", "summary", "tr",
    ];

    private static readonly string[] Headings = ["h1", "h2", "h3", "h4", "h5", "h6"];

    // The HTML5 names a page of documentation is likely to use and WebUtility does not know.
    private static readonly Dictionary<string, int> Entities = new(StringComparer.Ordinal)
    {
        ["excl"] = '!', ["num"] = '#', ["dollar"] = '$', ["percnt"] = '%', ["lpar"] = '(', ["rpar"] = ')', ["ast"] = '*',
        ["plus"] = '+', ["comma"] = ',', ["period"] = '.', ["sol"] = '/', ["colon"] = ':', ["semi"] = ';', ["equals"] = '=',
        ["quest"] = '?', ["commat"] = '@', ["lsqb"] = '[', ["lbrack"] = '[', ["bsol"] = '\\', ["rsqb"] = ']', ["rbrack"] = ']',
        ["Hat"] = '^', ["lowbar"] = '_', ["grave"] = '`', ["lbrace"] = '{', ["lcub"] = '{', ["verbar"] = '|', ["vert"] = '|',
        ["rbrace"] = '}', ["rcub"] = '}', ["check"] = '✓',
    };

    private static readonly Regex Named = new("&([a-zA-Z]+);", RegexOptions.CultureInvariant);

    private static readonly Regex CharsetParameter =
        new("""(?:^|[;\s])charset\s*=\s*["']?([^"';\s]+)""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // How far into a page its own declaration of a character set is looked for.
    private const int Declaring = 4096;

    private sealed class Element(string name, bool unseen, int start)
    {
        public string Name { get; } = name;
        public bool Unseen { get; } = unseen;

        /// <summary>The length of the text when the element opened.</summary>
        public int Start { get; } = start;
        public string? Address { get; init; }
        public bool Linked { get; set; }
        public int Cells { get; set; }
    }

    private readonly StringBuilder _text = new();
    private readonly List<Element> _open = [];
    private readonly HashSet<string> _unclosed = [];
    private readonly Uri _page;
    private Uri _base;
    private string? _title;
    private string? _lead;
    private Element? _link;
    private int _breaks;
    private int _unseen;
    private int _lists;
    private int _pre;
    private bool _space;
    private bool _cellStart;
    private bool _fenced;

    // Full addresses are given only while there is room, so that a long base address cannot make the text many
    // times the size of the page.
    private long _room;

    private HtmlText(Uri page, int length)
    {
        _page = _base = page;
        _room = 4L * length + 10_000;
    }

    /// <param name="page">The page's address, which a relative link is read against.</param>
    /// <param name="xml">The page is XHTML, where a tag that closes itself is closed.</param>
    public static string Of(string html, Uri page, bool xml)
    {
        var reader = new HtmlText(page, html.Length);
        reader.Read(html.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Replace("\0", "", StringComparison.Ordinal), xml);
        var body = reader._text.ToString();
        return reader._title is not { Length: > 0 } title ? body : body.Length == 0 ? title : $"{title}\n\n{body}";
    }

    /// <summary>The character set a <c>Content-Type</c> names, as written, or null where it names none.</summary>
    public static string? CharsetOf(string? contentType) =>
        CharsetParameter.Match(contentType ?? "") is { Success: true } match ? match.Groups[1].Value : null;

    /// <summary>The character set a <c>meta</c> tag near the beginning of the page names, or null where none does.</summary>
    public static string? DeclaredCharset(string html)
    {
        var head = html.Length > Declaring ? html[..Declaring] : html;
        for (var at = 0; (at = head.IndexOf('<', at)) >= 0;)
        {
            if (string.CompareOrdinal(head, at, "<!--", 0, 4) == 0)
            {
                at = head.IndexOf("-->", at + 2, StringComparison.Ordinal);
            }
            else if (at + 1 >= head.Length || !char.IsAsciiLetter(head[at + 1]))
            {
                at++;
            }
            else
            {
                var (name, attributes, after, _) = Tag(head, at + 1);
                if (name == "meta" && after >= 0)
                {
                    var charset = attributes.GetValueOrDefault("charset")?.Trim();
                    if (string.IsNullOrEmpty(charset)
                        && string.Equals(attributes.GetValueOrDefault("http-equiv"), "content-type", StringComparison.OrdinalIgnoreCase))
                    {
                        charset = CharsetOf(attributes.GetValueOrDefault("content"));
                    }

                    if (!string.IsNullOrEmpty(charset))
                    {
                        return charset;
                    }
                }

                // What a script or the like holds is not markup.
                at = after >= 0 && Unparsed.Contains(name) ? head.IndexOf("</" + name, after, StringComparison.OrdinalIgnoreCase) : after;
            }

            if (at < 0)
            {
                break;
            }
        }

        return null;
    }

    private static string Decode(string raw) => WebUtility.HtmlDecode(Named.Replace(raw,
        // Given as a number, so that the one pass of HtmlDecode decodes it and nothing is decoded twice.
        match => Entities.TryGetValue(match.Groups[1].Value, out var code) ? $"&#{code};" : match.Value));

    private void Read(string html, bool xml)
    {
        var at = 0;
        while (at < html.Length)
        {
            var open = html.IndexOf('<', at);
            if (open < 0)
            {
                Text(html[at..]);
                break;
            }

            var next = open + 1 < html.Length ? html[open + 1] : ' ';
            if (next is '!' or '?')
            {
                Text(html[at..open]);
                var comment = string.CompareOrdinal(html, open, "<!--", 0, 4) == 0;
                var close = comment ? html.IndexOf("-->", open + 2, StringComparison.Ordinal) : html.IndexOf('>', open + 2);
                at = close < 0 ? html.Length : close + (comment ? 3 : 1);
                continue;
            }

            var end = next == '/';
            var letter = open + (end ? 2 : 1);
            if (letter >= html.Length || !char.IsAsciiLetter(html[letter]))
            {
                // No tag begins here, so the '<' is text.
                Text(html[at..(open + 1)]);
                at = open + 1;
                continue;
            }

            Text(html[at..open]);
            var (name, attributes, after, closed) = Tag(html, letter);
            if (after < 0)
            {
                break;
            }

            at = after;
            if (end)
            {
                End(name);
            }
            else if (!Unparsed.Contains(name))
            {
                Start(name, attributes, closed && (xml || name is "svg" or "math"));
            }
            else if (!(xml && closed))
            {
                var close = CloseOf(html, name, at);
                if (close < 0)
                {
                    // Code never closed is code to the end. Another is passed over, and what follows read.
                    if (CodeElements.Contains(name))
                    {
                        break;
                    }

                    continue;
                }

                if (name == "title" && _unseen == 0)
                {
                    _title ??= string.Join(' ', Decode(html[at..close]).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                }
                else if (name == "textarea")
                {
                    Text(html[at..close]);
                }

                var past = html.IndexOf('>', close);
                at = past < 0 ? html.Length : past + 1;
            }
        }

        while (_open.Count > 0)
        {
            Pop();
        }
    }

    private int CloseOf(string html, string name, int from)
    {
        // One not found has none further on either, so it is not looked for again.
        if (_unclosed.Contains(name))
        {
            return -1;
        }

        var tag = "</" + name;
        for (var at = from; (at = html.IndexOf(tag, at, StringComparison.OrdinalIgnoreCase)) >= 0; at += 2)
        {
            var after = at + tag.Length;
            if (after >= html.Length || char.IsWhiteSpace(html[after]) || html[after] is '/' or '>')
            {
                return at;
            }
        }

        _unclosed.Add(name);
        return -1;
    }

    /// <summary>The tag whose name begins at <paramref name="at"/>. <c>After</c> is -1 where the page ends inside it.</summary>
    private static (string Name, Dictionary<string, string> Attributes, int After, bool Closed) Tag(string html, int at)
    {
        int Until(int from, string stops)
        {
            while (from < html.Length && !char.IsWhiteSpace(html[from]) && !stops.Contains(html[from]))
            {
                from++;
            }

            return from;
        }

        int Past(int from)
        {
            while (from < html.Length && char.IsWhiteSpace(html[from]))
            {
                from++;
            }

            return from;
        }

        var start = at;
        at = Until(at, "/>");
        var name = html[start..at].ToLowerInvariant();
        var attributes = new Dictionary<string, string>(StringComparer.Ordinal);
        var closed = false;
        while ((at = Past(at)) < html.Length)
        {
            if (html[at] == '>')
            {
                return (name, attributes, at + 1, closed);
            }

            closed = html[at] == '/';
            if (closed)
            {
                at++;
                continue;
            }

            var from = at;
            at = Until(at + 1, "/>=");
            var key = html[from..at].ToLowerInvariant();
            at = Past(at);
            var value = "";
            if (at < html.Length && html[at] == '=')
            {
                at = Past(at + 1);
                var quoted = at < html.Length && html[at] is '"' or '\'';
                var close = quoted ? html.IndexOf(html[at], at + 1) : -1;
                if (close >= 0)
                {
                    value = html[(at + 1)..close];
                    at = close + 1;
                }
                else
                {
                    // A quote never closed is passed over, so that it does not take the rest of the page.
                    var first = quoted ? at + 1 : at;
                    at = Until(first, ">");
                    value = html[first..at];
                }
            }

            attributes.TryAdd(key, value);
        }

        return (name, attributes, -1, false);
    }

    private void Start(string name, Dictionary<string, string> attributes, bool closed)
    {
        CloseImplied(name);

        // Never the whole page, which some show only once their scripts have run.
        var unseen = name is not ("html" or "body")
            && (NeverShown.Contains(name)
                || (name == "dialog" && !attributes.ContainsKey("open"))
                || (attributes.TryGetValue("hidden", out var hidden) && hidden != "until-found")
                || (attributes.TryGetValue("style", out var style)
                    && style.Replace(" ", "", StringComparison.Ordinal).Contains("display:none", StringComparison.OrdinalIgnoreCase)));

        if (!unseen)
        {
            switch (name)
            {
                case "br":
                    LineBreak();
                    break;
                case "img" when attributes.TryGetValue("alt", out var alt):
                    _space = true;
                    Text(alt);
                    _space = true;
                    break;
                case "base" when attributes.TryGetValue("href", out var href) && Uri.TryCreate(_page, Decode(href).Trim(), out var to):
                    _base = to;
                    break;
                default:
                    Break(name, opening: true);
                    break;
            }
        }

        if (Empty.Contains(name) || closed || _open.Count >= Deepest)
        {
            return;
        }

        var link = name == "a" && !unseen && _unseen == 0 && _pre == 0 && attributes.TryGetValue("href", out var written) ? Address(written) : null;
        var element = new Element(name, unseen, _text.Length) { Address = link };
        if (name is "td" or "th")
        {
            Cell();
        }

        _open.Add(element);
        if (unseen)
        {
            _unseen++;
        }

        switch (name)
        {
            case "ul" or "ol":
                _lists++;
                break;
            case "pre":
                _pre++;
                break;
            case "li" when _unseen == 0:
                _lead = new string(' ', 2 * Math.Clamp(_lists - 1, 0, 8)) + "- ";
                break;
            case "h1" or "h2" or "h3" or "h4" or "h5" or "h6" when _unseen == 0:
                _lead = new string('#', name[1] - '0') + " ";
                break;
            case "a" when link is not null:
                _link = element;
                break;
        }
    }

    /// <summary>Closes what a tag ends without an end tag of its own.</summary>
    private void CloseImplied(string name)
    {
        switch (name)
        {
            case "li":
                Close(["li"], ["ul", "ol", "table"]);
                break;
            case "dt" or "dd":
                Close(["dt", "dd"], ["dl", "table"]);
                break;
            case "tr":
                Close(["tr"], ["table"]);
                break;
            case "td" or "th":
                Close(["td", "th"], ["tr", "table"]);
                break;
            case "option":
                Close(["option"], ["select", "optgroup", "datalist"]);
                break;
            case "a":
                Close(["a"], ["div", "li", "pre", "table", "td", "th"]);
                break;
        }

        if (Spaced.Contains(name) || Lined.Contains(name))
        {
            Close(["p"], ["table", "td", "th", "button"]);
        }
    }

    private void End(string name)
    {
        // A browser reads </br> as <br>.
        if (name == "br")
        {
            if (_unseen == 0)
            {
                LineBreak();
            }
        }
        else
        {
            Close(Headings.Contains(name) ? Headings : [name], []);
        }
    }

    private void Close(string[] names, string[] within)
    {
        for (var i = _open.Count - 1; i >= 0; i--)
        {
            if (names.Contains(_open[i].Name))
            {
                while (_open.Count > i)
                {
                    Pop();
                }

                return;
            }

            if (within.Contains(_open[i].Name))
            {
                return;
            }
        }
    }

    private void Pop()
    {
        var element = _open[^1];
        _open.RemoveAt(_open.Count - 1);
        if (element.Unseen)
        {
            _unseen--;
        }

        switch (element.Name)
        {
            case "ul" or "ol":
                _lists--;
                break;
            case "pre":
                if (--_pre == 0 && _fenced)
                {
                    while (_text.Length > 0 && _text[^1] == '\n')
                    {
                        _text.Length--;
                    }

                    _text.Append("\n```");
                    _fenced = false;
                }

                break;
            case "li" or "h1" or "h2" or "h3" or "h4" or "h5" or "h6":
                _lead = null;
                break;
            case "a" when element.Address is not null:
                _link = null;
                if (element.Linked)
                {
                    _text.Append("](").Append(element.Address).Append(')');
                }

                break;
        }

        if (!element.Unseen)
        {
            Break(element.Name, opening: false);
        }
    }

    private string? Address(string written)
    {
        var href = Decode(written).Trim();
        if (href.Length == 0 || href[0] == '#'
            || href.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) || href.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (_room > 0 && Uri.TryCreate(_base, href, out var full))
        {
            var address = full.AbsoluteUri;
            _room -= address.Length;
            return address;
        }

        return href.ReplaceLineEndings("");
    }

    private void Break(string name, bool opening)
    {
        if (_unseen > 0)
        {
            return;
        }

        if (_pre > 0)
        {
            // Some pages put each line of code in an element of its own.
            if (opening && _fenced && name is "div" or "li" or "p" or "tr" && _text[^1] != '\n')
            {
                _text.Append('\n');
            }

            return;
        }

        var lines = name is "ul" or "ol" && _lists > 0 ? 1 : Spaced.Contains(name) ? 2 : Lined.Contains(name) ? 1 : 0;
        if (lines == 0)
        {
            return;
        }

        if (name is "tr" or "table")
        {
            _cellStart = false;
        }

        // The first block of a cell stays on its row's line.
        if (!_cellStart)
        {
            _breaks = Math.Max(_breaks, lines);
        }
    }

    private void LineBreak()
    {
        if (_pre == 0)
        {
            _breaks = Math.Min(_breaks + 1, 2);
        }
        else if (_fenced)
        {
            _text.Append('\n');
        }
    }

    private void Cell()
    {
        var at = _open.FindLastIndex(e => e.Name is "tr" or "table");
        if (at < 0 || _open[at].Name != "tr" || _unseen > 0 || _pre > 0)
        {
            return;
        }

        var row = _open[at];
        if (row.Cells++ > 0)
        {
            if (_text.Length == row.Start)
            {
                // The cells so far were empty, so the row's line is still to begin.
                Begin();
                _text.Append("| ");
            }
            else
            {
                _text.Append(" |");
                _space = true;
                _breaks = 0;
            }
        }

        _cellStart = true;
    }

    private void Text(string raw)
    {
        if (raw.Length == 0 || _unseen > 0)
        {
            return;
        }

        var text = Decode(raw);
        if (_pre > 0)
        {
            Code(text);
            return;
        }

        foreach (var c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                _space = true;
            }
            else
            {
                Begin();
                _text.Append(c);
            }
        }
    }

    private void Code(string code)
    {
        if (!_fenced)
        {
            // The line break right after <pre> is not part of the code.
            if (code.StartsWith('\n'))
            {
                code = code[1..];
            }

            if (code.Length == 0)
            {
                return;
            }

            Begin();
            _text.Append("```\n");
            _fenced = true;
        }

        _text.Append(code);
    }

    /// <summary>Writes what stands before the next character: line breaks, a list's or a heading's mark, a space, a link's opening.</summary>
    private void Begin()
    {
        if (_breaks > 0 && _text.Length > 0)
        {
            _text.Append('\n', _breaks);
        }

        if (_lead is not null)
        {
            _text.Append(_lead);
            _space = false;
        }

        if (_space && _text.Length > 0 && _text[^1] is not ('\n' or ' '))
        {
            _text.Append(' ');
        }

        if (_link is { } link)
        {
            _text.Append('[');
            link.Linked = true;
        }

        (_breaks, _lead, _link, _space, _cellStart) = (0, null, null, false, false);
    }
}
