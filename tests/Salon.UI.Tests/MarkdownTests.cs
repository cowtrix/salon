using System.Diagnostics;
using System.Net;
using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.World;
using Xunit;

namespace Salon.UI.Tests;

public class MarkdownTests : BunitContext
{
    private IRenderedComponent<MarkdownText> Draw(string? text) => Render<MarkdownText>(p => p.Add(x => x.Text, text!));

    private string Html(string? text) => Draw(text).Find("div.markdown").InnerHtml;

    private IElement Root(string? text) => Draw(text).Find("div.markdown");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\n \t \r\n")]
    public void Nothing_or_only_space_draws_an_empty_container(string? text)
    {
        var root = Root(text);

        Assert.Empty(root.Children);
        Assert.Equal("", root.TextContent);
    }

    [Theory]
    [InlineData("# a", "h4")]
    [InlineData("## a", "h4")]
    [InlineData("### a", "h5")]
    [InlineData("#### a", "h6")]
    [InlineData("##### a", "h6")]
    [InlineData("###### a", "h6")]
    public void A_heading_is_h4_h5_or_h6(string text, string tag) => Assert.Equal($"<{tag}>a</{tag}>", Html(text));

    [Theory]
    [InlineData("####### seven")]
    [InlineData("#no space")]
    [InlineData("#hashtag and more")]
    public void Hashes_that_are_not_a_heading_are_text(string text)
    {
        var root = Root(text);

        Assert.Equal("P", Assert.Single(root.Children).TagName);
        Assert.Equal(text, root.TextContent);
    }

    [Fact]
    public void A_heading_title_is_read_for_marks_and_the_heading_ends_a_paragraph()
    {
        Assert.Equal("<p>before</p><h4>a <strong>b</strong> <code>c</code></h4><p>after</p>", Html("before\n## a **b** `c`\nafter"));
    }

    [Fact]
    public void A_blank_line_ends_a_paragraph_and_a_single_newline_is_a_br()
    {
        Assert.Equal("<p>one<br>two</p><p>three</p>", Html("one\ntwo\n\n\nthree"));
        Assert.Equal("<p>a<br>b</p>", Html("a\r\nb"));
        Assert.Equal("<p>a<br>b</p>", Html("a\rb"));
    }

    [Theory]
    [InlineData("-")]
    [InlineData("*")]
    [InlineData("+")]
    public void A_bulleted_list_has_an_item_for_each_marked_line(string mark)
    {
        Assert.Equal("<ul><li>one</li><li>two</li><li>three</li></ul>", Html($"{mark} one\n{mark} two\n{mark} three"));
    }

    [Theory]
    [InlineData(".")]
    [InlineData(")")]
    public void A_numbered_list_takes_either_punctuation(string punctuation)
    {
        Assert.Equal("<ol><li>one</li><li>two</li></ol>", Html($"1{punctuation} one\n2{punctuation} two"));
    }

    [Fact]
    public void A_list_item_goes_on_over_indented_lines()
    {
        Assert.Equal("<ul><li>one<br>more<br>words</li><li>two</li></ul>", Html("- one\n  more\n  words\n- two"));
    }

    [Fact]
    public void A_list_ends_at_a_blank_line_and_a_line_that_is_not_indented_goes_on_with_the_item()
    {
        Assert.Equal("<ul><li>a</li><li>b</li></ul><p>after</p>", Html("- a\n- b\n\nafter"));
        Assert.Equal("<ul><li>a</li><li>b<br>after</li></ul>", Html("- a\n- b\nafter"));
    }

    [Fact]
    public void A_numbered_list_after_a_bulleted_one_is_a_list_of_its_own()
    {
        Assert.Equal("<ul><li>a</li><li>b</li></ul><ol><li>c</li><li>d</li></ol>", Html("- a\n- b\n1. c\n2. d"));
        Assert.Equal("<ol><li>c</li></ol><ul><li>a</li></ul>", Html("1. c\n- a"));
    }

    [Fact]
    public void A_list_after_a_paragraph_line_ends_the_paragraph()
    {
        Assert.Equal("<p>intro</p><ul><li>a</li></ul>", Html("intro\n- a"));
    }

    [Theory]
    [InlineData("-5 is negative")]
    [InlineData("**bold** start")]
    [InlineData("1.5 is a number")]
    [InlineData("2024.no")]
    public void A_line_that_only_looks_like_a_list_is_a_paragraph(string text)
    {
        var root = Root(text);

        Assert.Equal("P", Assert.Single(root.Children).TagName);
        Assert.Empty(root.QuerySelectorAll("ul, ol, li"));
    }

    [Fact]
    public void Fenced_code_is_kept_verbatim_and_its_marks_are_not_read()
    {
        const string Code = "var a = **b** * c;\n# not a heading\n- not a list\n  indented <script>\n[x](https://y) `z`";

        var root = Root($"before\n```csharp\n{Code}\n```\nafter");

        Assert.Equal(["P", "PRE", "P"], root.Children.Select(c => c.TagName));
        Assert.Equal(Code, root.QuerySelector("pre > code")!.TextContent);
        Assert.Empty(root.QuerySelector("code")!.Children);
    }

    [Fact]
    public void Fenced_code_keeps_blank_lines_and_an_unclosed_fence_runs_to_the_end()
    {
        Assert.Equal("a\n\nb", Root("```\na\n\nb\n```").QuerySelector("pre > code")!.TextContent);
        var open = Root("x\n```\na\n**b**\n\nc");
        Assert.Equal(["P", "PRE"], open.Children.Select(c => c.TagName));
        Assert.Equal("a\n**b**\n\nc", open.QuerySelector("pre > code")!.TextContent);
        Assert.Equal("", Root("```").QuerySelector("pre > code")!.TextContent);
        Assert.Equal("", Root("```\n```").QuerySelector("pre > code")!.TextContent);
    }

    [Fact]
    public void Text_after_a_closed_fence_is_read_again_as_blocks()
    {
        Assert.Equal(["PRE", "H4", "UL"], Root("```\na\n```\n# t\n- x").Children.Select(c => c.TagName));
    }

    [Fact]
    public void Inline_code_holds_its_text_unread()
    {
        Assert.Equal("<p>use <code>a **b** _c_ [d](https://e)</code> now</p>", Html("use `a **b** _c_ [d](https://e)` now"));
    }

    [Fact]
    public void Bold_takes_stars_and_italic_either_mark_and_doubled_underscores_stay_as_written()
    {
        Assert.Equal("<p><strong>a</strong> __b__ <em>c</em> <em>d</em></p>", Html("**a** __b__ *c* _d_"));
    }

    [Fact]
    public void Bold_holds_italic_and_code_and_italic_holds_bold()
    {
        Assert.Equal("<p><strong>one <em>two</em> <code>three</code> four</strong></p>", Html("**one *two* `three` four**"));
        Assert.Equal("<p><em>one <strong>two</strong></em></p>", Html("_one **two**_"));
        Assert.Equal("go", Root("[**go**](https://x.test)").QuerySelector("a > strong")!.TextContent);
    }

    [Theory]
    [InlineData("**open")]
    [InlineData("close**")]
    [InlineData("*open")]
    [InlineData("_open")]
    [InlineData("open_")]
    [InlineData("`open")]
    [InlineData("[open")]
    [InlineData("[open](")]
    [InlineData("**")]
    [InlineData("]( )")]
    public void A_mark_with_no_partner_is_left_as_text(string text)
    {
        var root = Root(text);

        Assert.Equal(text, root.TextContent);
        Assert.Empty(root.QuerySelectorAll("strong, em, code, a"));
    }

    [Theory]
    [InlineData("snake_case_name")]
    [InlineData("a snake_case_name here")]
    [InlineData("2 * 3 * 4")]
    [InlineData("** not **")]
    [InlineData("_ not _")]
    [InlineData("my__var__name")]
    [InlineData("a * b * c")]
    [InlineData("x *not * y")]
    public void Marks_that_are_not_emphasis_are_left_as_text(string text)
    {
        var root = Root(text);

        Assert.Empty(root.QuerySelectorAll("strong, em"));
        Assert.Equal(text, root.TextContent);
    }

    [Theory]
    [InlineData("__init__.py")]
    [InlineData("run __init__.py and my__var__name")]
    [InlineData("see __main__.py")]
    public void A_dunder_file_name_is_not_bold(string text)
    {
        var root = Root(text);

        Assert.Empty(root.QuerySelectorAll("strong, em"));
        Assert.Equal(text, root.TextContent);
    }

    [Fact]
    public void A_star_and_a_space_starts_a_list_item()
    {
        Assert.Equal("<ul><li>not *</li></ul>", Html("* not *"));
    }

    [Theory]
    [InlineData("a [b c")]
    [InlineData("[")]
    [InlineData("[[a]]")]
    [InlineData("x [ y ] z")]
    [InlineData("a ![b c")]
    public void An_unmatched_bracket_is_kept_as_text(string text)
    {
        Assert.Equal(text, Root(text).TextContent);
    }

    [Fact]
    public void An_unmatched_mark_before_a_matched_one_keeps_its_own_text()
    {
        Assert.Equal("<p>a * b <em>c</em></p>", Html("a * b *c*"));
        Assert.Equal("<p>**x <em>y</em></p>", Html("**x *y*"));
    }

    [Theory]
    [InlineData("[t](https://x.test/)", "https://x.test/")]
    [InlineData("[t](http://x.test/a?b=c&d=e#f)", "http://x.test/a?b=c&d=e#f")]
    [InlineData("[t]( https://x.test/ )", "https://x.test/")]
    public void A_web_link_is_a_link_that_opens_elsewhere(string text, string address)
    {
        var a = Assert.Single(Root(text).QuerySelectorAll("a"));

        Assert.Equal("t", a.TextContent);
        Assert.Equal(address, a.GetAttribute("href"));
        Assert.Equal("_blank", a.GetAttribute("target"));
        Assert.Equal("noopener noreferrer", a.GetAttribute("rel"));
    }

    [Fact]
    public void Text_beside_a_link_is_kept()
    {
        Assert.Equal("see this, then that.", Root("see [this](https://x.test), then `that`.").TextContent);
    }

    [Fact]
    public void Square_brackets_before_a_link_are_text_and_the_link_is_one_link()
    {
        var root = Root("[Salon] The task finished, see [docs](https://x.test)");

        var a = Assert.Single(root.QuerySelectorAll("a"));
        Assert.Equal("docs", a.TextContent);
        Assert.Equal("[Salon] The task finished, see ", root.QuerySelector("p")!.FirstChild!.TextContent);
        Assert.Equal("[Salon] The task finished, see docs", root.TextContent);
    }

    [Fact]
    public void A_bracketed_word_that_is_not_a_link_stays_beside_a_link()
    {
        var root = Root("see [a] and [b](https://x.test)");

        Assert.Equal("b", Assert.Single(root.QuerySelectorAll("a")).TextContent);
        Assert.Equal("see [a] and b", root.TextContent);
    }

    [Fact]
    public void A_loose_numbered_list_is_one_ol_of_three_items()
    {
        var root = Root("1. a\n\n2. b\n\n3. c");

        var ol = Assert.Single(root.Children);
        Assert.Equal("OL", ol.TagName);
        Assert.Equal(["a", "b", "c"], ol.Children.Select(l => l.TextContent));
        Assert.All(ol.Children, li => Assert.Equal("P", Assert.Single(li.Children).TagName));
    }

    [Fact]
    public void A_tight_list_does_not_wrap_its_items_in_paragraphs()
    {
        var root = Root("- a\n- b\n1. c\n2. d");

        Assert.Empty(root.QuerySelectorAll("li p"));
        Assert.Equal("<ul><li>a</li><li>b</li></ul><ol><li>c</li><li>d</li></ol>", root.InnerHtml);
    }

    [Fact]
    public void A_numbered_list_that_starts_at_three_says_so()
    {
        var ol = Root("3. three\n4. four").QuerySelector("ol")!;

        Assert.Equal("3", ol.GetAttribute("start"));
        Assert.Equal(["three", "four"], ol.Children.Select(l => l.TextContent));
    }

    [Fact]
    public void A_numbered_list_that_starts_at_one_has_no_start()
    {
        Assert.False(Root("1. a\n2. b").QuerySelector("ol")!.HasAttribute("start"));
    }

    [Fact]
    public void A_loose_bulleted_list_is_one_ul()
    {
        var root = Root("- a\n\n- b");

        var ul = Assert.Single(root.Children);
        Assert.Equal("UL", ul.TagName);
        Assert.Equal(["a", "b"], ul.Children.Select(l => l.TextContent));
    }

    [Fact]
    public void A_fenced_code_block_in_a_list_item_is_a_pre_inside_that_item_with_its_lines_intact()
    {
        var root = Root("- one\n  ```\n  a\n    b\n\n  c\n  ```\n- two");

        var items = root.QuerySelectorAll("ul > li");
        Assert.Equal(2, items.Length);
        Assert.Equal("a\n  b\n\nc", items[0].QuerySelector("pre > code")!.TextContent);
        Assert.Empty(items[1].QuerySelectorAll("pre"));
        Assert.Single(root.QuerySelectorAll("pre"));
    }

    [Fact]
    public void Nested_lists_nest_three_levels_deep()
    {
        var root = Root("- a\n  - b\n    - c\n  - d\n- e");

        Assert.Equal("<ul><li>a<ul><li>b<ul><li>c</li></ul></li><li>d</li></ul></li><li>e</li></ul>", root.InnerHtml);
    }

    [Fact]
    public void A_bulleted_list_in_a_numbered_item_nests_and_the_numbering_goes_on_after_it()
    {
        var root = Root("1. a\n   - x\n   - y\n2. b\n3. c");

        var ol = Assert.Single(root.Children);
        Assert.Equal("OL", ol.TagName);
        Assert.Equal(3, ol.Children.Length);
        Assert.Equal(["x", "y"], ol.Children[0].QuerySelectorAll("ul > li").Select(l => l.TextContent));
        Assert.Equal("b", ol.Children[1].TextContent);
        Assert.Equal("c", ol.Children[2].TextContent);
        Assert.False(ol.HasAttribute("start"));
    }

    [Fact]
    public void A_double_backtick_span_holds_a_backtick()
    {
        Assert.Equal("a`b", Assert.Single(Root("``a`b``").QuerySelectorAll("code")).TextContent);
    }

    [Fact]
    public void A_four_backtick_fence_holds_a_three_backtick_line()
    {
        var root = Root("````\n```\nx\n```\n````\nafter");

        Assert.Equal("```\nx\n```", Assert.Single(root.QuerySelectorAll("pre > code")).TextContent);
        Assert.Equal("after", root.QuerySelector("p")!.TextContent);
    }

    [Fact]
    public void Three_stars_are_strong_and_em_with_no_stray_stars()
    {
        var root = Root("***both***");

        Assert.Equal("both", root.QuerySelector("strong")!.TextContent);
        Assert.Equal("both", root.QuerySelector("em")!.TextContent);
        Assert.NotNull(root.QuerySelector("strong em, em strong"));
        Assert.Equal("both", root.TextContent);
    }

    [Fact]
    public void Bold_can_hold_a_code_span_with_stars_in_it()
    {
        var root = Root("**bold `a**b` x**");

        Assert.Equal("a**b", root.QuerySelector("strong > code")!.TextContent);
        Assert.Equal("bold a**b x", root.QuerySelector("strong")!.TextContent);
        Assert.Equal("bold a**b x", root.TextContent);
    }

    [Fact]
    public void A_link_address_with_parentheses_is_whole()
    {
        var a = Assert.Single(Root("[x](https://en.wikipedia.org/wiki/Foo_(bar)) after").QuerySelectorAll("a"));

        Assert.Equal("https://en.wikipedia.org/wiki/Foo_(bar)", a.GetAttribute("href"));
        Assert.Equal("x", a.TextContent);
        Assert.Equal("x after", a.ParentElement!.TextContent);
    }

    [Fact]
    public void A_pipe_table_is_a_table_of_th_and_td_with_no_rule_text()
    {
        var root = Root("| a | b |\n|---|---|\n| 1 | **2** |\n| 3 | 4 |");

        var table = Assert.Single(root.Children);
        Assert.Equal("TABLE", table.TagName);
        Assert.Equal(["a", "b"], table.QuerySelectorAll("th").Select(c => c.TextContent));
        Assert.Equal(["1", "2", "3", "4"], table.QuerySelectorAll("td").Select(c => c.TextContent));
        Assert.Equal(3, table.QuerySelectorAll("tr").Length);
        Assert.Equal(2, table.QuerySelectorAll("tr:first-child > th").Length);
        Assert.Empty(table.QuerySelectorAll("tr:not(:first-child) > th"));
        Assert.Equal("2", table.QuerySelector("td > strong")!.TextContent);
        Assert.DoesNotContain("|", root.TextContent);
        Assert.DoesNotContain("---", root.TextContent);
    }

    [Fact]
    public void A_block_quote_is_a_blockquote()
    {
        var root = Root("> quoted **x**\n> more\n\nafter");

        Assert.Equal(["BLOCKQUOTE", "P"], root.Children.Select(c => c.TagName));
        Assert.Equal("quoted xmore", root.QuerySelector("blockquote > p")!.TextContent);
        Assert.Equal("x", root.QuerySelector("blockquote strong")!.TextContent);
    }

    [Fact]
    public void A_rule_is_an_hr()
    {
        Assert.Equal("<p>a</p><hr><p>b</p>", Html("a\n\n---\n\nb"));
        Assert.Equal("<hr>", Html("***"));
    }

    [Fact]
    public void Tildes_strike_through_as_del()
    {
        var root = Root("~~strike~~ kept");

        Assert.Equal("strike", Assert.Single(root.QuerySelectorAll("del")).TextContent);
        Assert.Equal("strike kept", root.TextContent);
    }

    [Fact]
    public void A_backslash_escape_gives_the_literal_mark()
    {
        var root = Root(@"\*not emphasis\*");

        Assert.Equal("*not emphasis*", root.TextContent);
        Assert.Empty(root.QuerySelectorAll("em, strong"));
    }

    [Fact]
    public void An_autolink_and_a_bare_address_are_links()
    {
        var a = Assert.Single(Root("<https://x.test>").QuerySelectorAll("a"));
        Assert.Equal("https://x.test", a.GetAttribute("href")!.TrimEnd('/'));
        Assert.Equal("https://x.test", a.TextContent);

        var bare = Root("go to https://x.test/p now");
        Assert.Equal("https://x.test/p", Assert.Single(bare.QuerySelectorAll("a")).GetAttribute("href"));
        Assert.Equal("go to https://x.test/p now", bare.TextContent);
    }

    // The HTML parser files table rows under a tbody of its own; the component draws none.
    private static readonly string[] Allowed = ["DIV", "P", "BR", "H4", "H5", "H6", "UL", "OL", "LI", "PRE", "CODE", "STRONG", "EM", "DEL", "A", "TABLE", "TR", "TH", "TD", "BLOCKQUOTE", "HR", "TBODY"];

    private static void AssertSafe(IElement root)
    {
        Assert.Equal(["class"], root.Attributes.Select(a => a.Name));
        foreach (var e in root.QuerySelectorAll("*"))
        {
            Assert.Contains(e.TagName, Allowed);
            foreach (var attribute in e.Attributes)
            {
                var permitted = (e.TagName, attribute.Name) switch
                {
                    ("OL", "start") => int.TryParse(attribute.Value, out _),
                    ("A", "href") => attribute.Value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || attribute.Value.StartsWith("https://", StringComparison.OrdinalIgnoreCase),
                    ("A", "target") => attribute.Value == "_blank",
                    ("A", "rel") => attribute.Value == "noopener noreferrer",
                    _ => false,
                };
                Assert.True(permitted, $"<{e.TagName.ToLowerInvariant()} {attribute.Name}=\"{attribute.Value}\">");
            }
        }
    }

    private static readonly string[] Hostile =
    [
        Samples.Markup,
        "<img src=x onerror=alert(1)>",
        "<a href=\"javascript:alert(1)\">x</a>",
        "<iframe src=//evil.test></iframe>",
        "<svg onload=alert(1)>",
        "<style>a{display:none}</style>",
        "<script>alert(1)</script>",
        "<!-- comment -->",
        "<b>bold</b> and <i>it</i>",
        "&lt;script&gt;alert(1)&lt;/script&gt;",
        "&#60;script&#62;alert(1)&#60;/script&#62;",
        "&#x3C;img src=x onerror=alert(1)&#x3E;",
        "\"><svg onload=alert(1)>",
        "</div></section><b>x</b>",
        "<div onclick=alert(1)>x</div>",
        "&lt;b&gt;&amp;lt;",
    ];

    private static readonly string[] Templates =
    [
        "{0}", "para {0} end", "# {0}", "### {0}", "###### {0}", "- {0}", "1. {0}", "- a\n  {0}", "- a\n  - {0}", "```\n{0}\n```", "````\n{0}\n````", "    {0}",
        "`{0}`", "``{0}``", "**{0}**", "*{0}*", "~~{0}~~", "[{0}](https://ok.test)", "[**{0}**](https://ok.test)", "{0}\n{0}", "> {0}", "> > {0}", "> - {0}",
        "| a | b |\n|---|---|\n| {0} | x |", "| {0} | b |\n|---|---|\n| 1 | 2 |", "text\n\n{0}\n\ntext", "***\n{0}", "![{0}](https://x.test/a.png)",
    ];

    public static TheoryData<string, string> Positions()
    {
        var data = new TheoryData<string, string>();
        foreach (var bad in Hostile)
        {
            foreach (var template in Templates)
            {
                data.Add(template, bad);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Positions))]
    public void Nothing_an_agent_writes_is_markup_in_any_position(string template, string bad)
    {
        var root = Root(template.Replace("{0}", bad));

        AssertSafe(root);
        var text = root.TextContent;
        Assert.True(text.Contains(bad) || text.Contains(WebUtility.HtmlDecode(bad)), $"text lost: {text}");
    }

    public static TheoryData<string> HtmlBlocks() =>
    [
        "<script>\nalert(1)\n</script>",
        "<script>\nalert(1)\n\nmore();\n</script>\n\nafter **x**",
        "<div>\n<b>bold</b>\n<img src=x onerror=alert(1)>\n</div>",
        "<div onclick=\"alert(1)\">\n\ntext\n\n</div>",
        "<!--\nmultiline\n<script>alert(1)</script>\n-->",
        "<!-- only -->\nafter",
        "<style>\na{display:none}\n</style>",
        "<iframe src=\"//evil.test\">\n</iframe>",
        "<svg onload=alert(1)>\n<script>alert(2)</script>\n</svg>",
        "<?php echo 1; ?>",
        "<![CDATA[ <script>alert(1)</script> ]]>",
        "<!DOCTYPE html>\n<html><body onload=alert(1)>",
        "<table><tr><td onclick=x>cell</td></tr></table>",
        "<details open ontoggle=alert(1)><summary>s</summary>x</details>",
        "<pre>\n<script>x</script>\n</pre>",
        "- <script>\n  alert(1)\n  </script>",
        "> <script>\n> alert(1)\n> </script>",
        "text <b>mid</b> sentence <img src=x onerror=alert(1)> end",
        "text <a href=\"javascript:alert(1)\">x</a> end",
        "<a href=\"javascript:alert(1)\">x</a>",
        "a<br/>b<br>c",
        "<<script>script>alert(1)<</script>/script>",
        "<scr<script>ipt>alert(1)</scr</script>ipt>",
        "<img src=x onerror=alert(1)//",
        "<a href='x' \n onclick=alert(1)>t</a>",
        "x <script",
        "<script",
        "1 < 2 and <img src=x onerror=alert(1)",
        "a <b c=\"d\" onclick=alert(1) e",
        "<script>alert(1)",
        "<img/src=x onerror=alert(1)>",
    ];

    [Theory]
    [MemberData(nameof(HtmlBlocks))]
    public void Html_blocks_and_inline_html_are_only_text(string text)
    {
        var cut = Draw(text);
        var root = cut.Find("div.markdown");

        AssertSafe(root);
        Assert.DoesNotContain("<script", cut.Markup, StringComparison.OrdinalIgnoreCase);
        foreach (var word in new[] { "alert(1)", "onerror", "onclick", "onload" }.Where(text.Contains))
        {
            Assert.Contains(word, root.TextContent);
        }
    }

    [Fact]
    public void A_multiline_script_block_shows_its_lines_in_a_pre()
    {
        var root = Root("<script>\nalert(1)\n</script>");

        Assert.Equal("<script>\nalert(1)\n</script>", root.QuerySelector("pre > code")!.TextContent);
        Assert.Empty(root.QuerySelectorAll("script"));
    }

    [Fact]
    public void The_markup_sample_is_text_in_the_rendered_html_in_every_position()
    {
        foreach (var text in new[] { Samples.Markup, "# " + Samples.Markup, "- " + Samples.Markup, "> " + Samples.Markup, "[" + Samples.Markup + "](https://ok.test)", "| " + Samples.Markup + " | b |\n|---|---|\n| 1 | 2 |" })
        {
            var cut = Draw(text);

            Assert.DoesNotContain("<script", cut.Markup, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("<b>", cut.Markup, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("&lt;script&gt;", cut.Markup);
            Assert.Contains(Samples.Markup, cut.Find("div.markdown").TextContent);
        }
    }

    public static TheoryData<string> Addresses() =>
    [
        "[x](javascript:alert(1))",
        "[x](JaVaScRiPt:alert(1))",
        "[x](  javascript:alert(1))",
        "[x](<javascript:alert(1)>)",
        "[x](java&#115;cript:alert(1))",
        "[x](&#106;avascript:alert(1))",
        "[x](jav&#x09;ascript:alert(1))",
        "[x](data:text/html,<script>alert(1)</script>)",
        "[x](data:text/html;base64,PHNjcmlwdD5hbGVydCgxKTwvc2NyaXB0Pg==)",
        "[x](vbscript:msgbox(1))",
        "[x](file:///c:/x)",
        "[x](//evil.test)",
        "[x](/relative/path)",
        "[x](relative.html)",
        "[x](#anchor)",
        "[x]()",
        "[x](ftp://x.test)",
        "[x](mailto:a@b.test)",
        "[x](tel:123)",
        "[x](blob:https://x.test/1)",
        "[x](about:blank)",
        "[x](\\\\evil.test\\share)",
        "[x](https:///x)",
        "[x](https:evil.test)",
        "[x](https://ok.test \"title\")",
        "[x](https://ok.test 'title')",
        "[x](https://ok.test \" onmouseover=\"alert(1)\")",
        "[x](https://a.test/\"><script>alert(1)</script>)",
        "[x](<https://a.test/\" onmouseover=\"alert(1)>)",
        "[x](https://a.test/<img src=x onerror=alert(1)>)",
        "[x](<https://a.test/a b>)",
        "[x][1]\n\n[1]: javascript:alert(1)",
        "[x][1]\n\n[1]: https://ok.test",
        "[x][1]\n\n[1]: https://ok.test \"t\"",
        "[x]\n\n[x]: javascript:alert(1)",
        "[x]\n\n[x]: https://ok.test",
        "[x][]\n\n[x]: data:text/html,hi",
        "![alt](https://x.test/a.png)",
        "![alt](javascript:alert(1))",
        "![alt](data:image/png;base64,AAAA)",
        "![alt][1]\n\n[1]: https://x.test/a.png",
        "![a **b** c](https://x.test/a.png \"title\")",
        "[![alt](https://x.test/a.png)](https://ok.test)",
        "[![alt](https://x.test/a.png)](javascript:alert(1))",
        "<javascript:alert(1)>",
        "<JAVASCRIPT:alert(1)>",
        "<mailto:a@b.test>",
        "<a@b.test>",
        "<file:///c:/x>",
        "<data:text/html,hi>",
        "<ftp://x.test>",
        "<https://ok.test>",
        "javascript:alert(1)",
        "www.example.test",
        "mailto:a@b.test",
        "a@b.test",
        "ftp://x.test/a",
        "http://[::1]/x",
        "[x](https://ok.test)[y](javascript:alert(1))[z](https://ok.test)",
        "[[x](javascript:alert(1))](https://ok.test)",
        "[**x**](javascript:alert(1))",
        "[x](https://ok.test\"onmouseover=\"x)",
        "[x](https://a.test/' onmouseover='alert(1))",
        "[x](https://a.test/?q=&lt;script&gt;)",
    ];

    [Theory]
    [MemberData(nameof(Addresses))]
    public void No_link_ever_has_an_address_that_is_not_http_or_https_and_nothing_else_is_an_element(string text)
    {
        var cut = Draw(text);

        AssertSafe(cut.Find("div.markdown"));
        Assert.Empty(cut.FindAll("img, [src], [title], [style]"));
    }

    [Theory]
    [InlineData("[x](javascript:alert(1))", "x (javascript:alert(1))")]
    [InlineData("[x](JaVaScRiPt:alert(1))", "x (JaVaScRiPt:alert(1))")]
    [InlineData("[x](file:///c:/x)", "x (file:///c:/x)")]
    [InlineData("[x](//evil.test)", "x (//evil.test)")]
    [InlineData("[x](/relative/path)", "x (/relative/path)")]
    [InlineData("[x][1]\n\n[1]: javascript:alert(1)", "x (javascript:alert(1))")]
    [InlineData("![alt](https://x.test/a.png)", "alt (https://x.test/a.png)")]
    [InlineData("<javascript:alert(1)>", "javascript:alert(1)")]
    [InlineData("<mailto:a@b.test>", "mailto:a@b.test")]
    public void A_picture_or_a_non_web_link_shows_its_words_and_where_it_pointed_as_text(string text, string shown)
    {
        var cut = Draw(text);

        Assert.Empty(cut.FindAll("a, img"));
        Assert.Equal(shown, cut.Find("div.markdown").TextContent);
    }

    [Theory]
    [InlineData("[x](data:text/html,<script>alert(1)</script>)")]
    [InlineData("[x](vbscript:msgbox(1))")]
    public void A_non_web_link_is_not_an_a(string text) => Assert.Empty(Draw(text).FindAll("a"));

    [Theory]
    [InlineData("[x][1]\n\n[1]: https://ok.test")]
    [InlineData("[x](https://ok.test \"title\")")]
    [InlineData("[x](https://ok.test 'title')")]
    public void A_web_link_with_a_title_or_by_reference_is_one_plain_link(string text)
    {
        var a = Assert.Single(Draw(text).FindAll("a"));

        Assert.Equal(["href", "target", "rel"], a.Attributes.Select(x => x.Name));
        Assert.Equal("https://ok.test", a.GetAttribute("href")!.TrimEnd('/'));
        Assert.Equal("x", a.TextContent);
    }

    [Fact]
    public void It_draws_again_when_the_text_changes_and_keeps_the_new_blocks_in_order()
    {
        var cut = Draw("- a\n- b\n\npara");

        cut.Render(p => p.Add(x => x.Text, "para\n\n# h\n- z"));

        Assert.Equal(["P", "H4", "UL"], cut.Find("div.markdown").Children.Select(c => c.TagName));
        Assert.Equal("z", cut.Find("li").TextContent);

        cut.Render(p => p.Add(x => x.Text, "```\nonly\n```"));

        Assert.Equal(["PRE"], cut.Find("div.markdown").Children.Select(c => c.TagName));
    }

    [Fact]
    public void A_realistic_long_answer_draws_without_losing_a_line()
    {
        var text = string.Join("\n\n", Enumerable.Range(0, 200).Select(i => $"## Part {i}\n\nSome **bold** and `code` {i}.\n\n- one\n- two\n\n```\nraw {i}\n```"));

        var cut = Draw(text);

        Assert.Equal(200, cut.FindAll("h4").Count);
        Assert.Equal(200, cut.FindAll("pre").Count);
        Assert.Equal(400, cut.FindAll("li").Count);
        Assert.Contains("raw 199", cut.Find("div.markdown").TextContent);
    }

    [Fact]
    public void The_scan_for_markup_covers_the_markdown_files_and_finds_neither_marker_in_them()
    {
        var files = Source.Files(".cs", ".razor").Select(f => f.Replace('\\', '/')).ToList();

        Assert.Contains(files, f => f.EndsWith("/Components/MarkdownText.cs", StringComparison.Ordinal));
        foreach (var file in files.Where(f => f.Contains("Markdown", StringComparison.Ordinal)))
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("MarkupString", text);
            Assert.DoesNotContain("AddMarkupContent", text);
            Assert.DoesNotContain("RenderFragment", text);
        }
    }

    private static readonly (string Unit, int Times)[] Pathological =
    [
        ("*", 40_000), ("_", 40_000), ("](", 40_000), ("[](", 20_000), ("[a](", 20_000), ("`", 40_000), (">", 40_000), ("> ", 20_000),
        ("|", 40_000), ("| a ", 10_000), ("- ", 20_000), ("1. ", 20_000), ("* ", 20_000), ("#", 40_000), ("```", 20_000), ("*a ", 20_000), ("_a ", 20_000),
        ("**a ", 20_000), ("[a](https://x.test ", 10_000), (")", 40_000), ("<", 40_000), ("<a ", 20_000), ("&", 40_000), ("&#", 20_000), ("\\", 40_000),
        ("~~", 20_000), ("<http://", 10_000), ("http://", 10_000), ("www.", 20_000), ("a@", 20_000), (":", 40_000),
    ];

    public static TheoryData<string, int> PathologicalCases()
    {
        var data = new TheoryData<string, int>();
        foreach (var (unit, times) in Pathological)
        {
            data.Add(unit, times);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(PathologicalCases))]
    public void Pathological_input_neither_throws_nor_hangs(string unit, int times)
    {
        foreach (var text in new[] { string.Concat(Enumerable.Repeat(unit, times)), string.Join("\n", Enumerable.Repeat(unit, times)), string.Join(" ", Enumerable.Repeat(unit, times)) })
        {
            var watch = Stopwatch.StartNew();
            var cut = Draw(text);

            Assert.NotNull(cut.Find("div.markdown"));
            Assert.True(watch.Elapsed < Hang, $"'{unit}' x {times} took {watch.Elapsed}");
        }
    }

    public static TheoryData<int> Heavy() => [0, 1, 2, 3, 4, 5];

    private static string HeavyInput(int which) => which switch
    {
        0 => string.Concat(Enumerable.Repeat("**a *b* _c_ [d](https://x.test) `e` ", 10_000)),
        1 => string.Concat(Enumerable.Repeat("[**__*_", 5000)) + "x" + string.Concat(Enumerable.Repeat("_*__**](https://x.test)", 5000)),
        2 => string.Concat(Enumerable.Repeat("*a", 30_000)),
        3 => string.Concat(Enumerable.Repeat("[a](b", 20_000)),
        4 => string.Concat(Enumerable.Repeat("`a", 30_000)),
        _ => string.Join("\n", Enumerable.Range(0, 20_000).Select(i => $"- item {i} with **bold** and `code` and [a](https://x.test/{i})")),
    };

    [Theory]
    [MemberData(nameof(Heavy))]
    public void Large_inputs_do_not_hang(int which) => DrawsWithin(HeavyInput(which));

    [Theory]
    [InlineData("[", 2_200, "")]
    [InlineData("![", 2_200, "")]
    [InlineData("[[", 1_100, "")]
    [InlineData("[a", 2_200, " ")]
    [InlineData("[", 40_000, "")]
    public void A_long_run_of_open_brackets_does_not_overflow_the_stack(string unit, int times, string joiner) =>
        DrawsWithin(string.Join(joiner, Enumerable.Repeat(unit, times)));

    [Theory]
    [InlineData(1_000)]
    [InlineData(10_000)]
    public void Deeply_nested_block_quotes_do_not_overflow_the_stack(int depth) => DrawsWithin(string.Concat(Enumerable.Repeat("> ", depth)) + "x");

    [Theory]
    [InlineData(1_000)]
    [InlineData(10_000)]
    public void Deeply_nested_list_markers_do_not_overflow_the_stack(int depth) => DrawsWithin(string.Concat(Enumerable.Repeat("- ", depth)) + "x");

    [Theory]
    [InlineData(1_000)]
    [InlineData(2_000)]
    public void Deeply_indented_nested_lists_do_not_overflow_the_stack(int depth) =>
        DrawsWithin(string.Join("\n", Enumerable.Range(0, depth).Select(i => new string(' ', i * 2) + "- item")));

    [Theory]
    [InlineData(1_000)]
    [InlineData(10_000)]
    public void Deeply_nested_emphasis_and_brackets_do_not_overflow_the_stack(int depth)
    {
        DrawsWithin(string.Concat(Enumerable.Repeat("*a ", depth)) + "x" + string.Concat(Enumerable.Repeat("* ", depth)));
        DrawsWithin(string.Concat(Enumerable.Repeat("[", depth)) + "x" + string.Concat(Enumerable.Repeat("](https://x.test)", depth)));
        DrawsWithin(string.Concat(Enumerable.Repeat("> - ", depth)) + "x");
        DrawsWithin(string.Concat(Enumerable.Repeat("**_", depth)) + "x" + string.Concat(Enumerable.Repeat("_**", depth)));
    }

    [Fact]
    public void A_message_of_the_longest_length_is_drawn_as_markdown_and_one_character_more_as_plain_text()
    {
        var body = "**x** ";
        var at = string.Concat(Enumerable.Repeat(body, 5_000));
        var over = at + "y";
        Assert.Equal(30_000, at.Length);

        var drawn = Draw(at);
        var plain = Draw(over);

        Assert.NotEmpty(drawn.FindAll("div.markdown strong"));
        Assert.Empty(drawn.FindAll("p.plain"));
        var p = plain.Find("div.markdown > p.plain");
        Assert.Equal(over, p.TextContent);
        Assert.Empty(plain.FindAll("strong"));
    }

    [Theory]
    [InlineData("[a](b")]
    [InlineData("[](")]
    [InlineData("www.a.b ")]
    public void The_worst_known_inputs_at_the_limit_are_drawn_as_markdown_without_hanging(string unit)
    {
        var text = string.Concat(Enumerable.Repeat(unit, 30_000 / unit.Length + 1))[..30_000];

        var watch = Stopwatch.StartNew();
        var cut = Draw(text);
        watch.Stop();

        Assert.NotNull(cut.Find("div.markdown"));
        Assert.Empty(cut.FindAll("p.plain"));
        Assert.True(watch.Elapsed < Hang, $"'{unit}' to the limit took {watch.Elapsed}");
    }

    [Theory]
    [InlineData("[a](b")]
    [InlineData("[](")]
    [InlineData("www.a.b ")]
    public void The_worst_known_inputs_over_the_limit_are_drawn_plain(string unit)
    {
        var text = string.Concat(Enumerable.Repeat(unit, 200_000 / unit.Length + 1))[..199_000];

        var watch = Stopwatch.StartNew();
        var cut = Draw(text);
        watch.Stop();

        Assert.Equal(text, cut.Find("p.plain").TextContent);
        Assert.True(watch.Elapsed < Hang, $"'{unit}' over the limit took {watch.Elapsed}");
    }

    /// <summary>A bound on a hang, not on speed: many times what a busy machine takes.</summary>
    private static readonly TimeSpan Hang = TimeSpan.FromSeconds(30);

    private void DrawsWithin(string text)
    {
        var watch = Stopwatch.StartNew();
        var cut = Draw(text);

        Assert.NotNull(cut);
        Assert.True(watch.Elapsed < Hang, $"took {watch.Elapsed}");
    }

    [Fact]
    public void Nested_quotes_a_person_could_write_draw_to_the_depth_they_wrote()
    {
        var root = Root(string.Concat(Enumerable.Repeat("> ", 20)) + "x");

        Assert.Equal(20, root.QuerySelectorAll("blockquote").Length);
        Assert.Equal("x", root.TextContent);
    }

    [Fact]
    public void A_realistic_long_answer_is_drawn_structurally()
    {
        const string Answer = """
            ## Summary

            The Desk found **two** problems in `src/Foo.cs` and one in ``a`b``:

            1. The *first* is a race, see [docs](https://docs.test/x).
               - it shows in `Run()`
               - it needs a lock:

                 ```csharp
                 lock (gate)
                 {
                     // **not bold** <b>x</b>
                 }
                 ```
               - and a test
            2. The second is [documented](https://en.wikipedia.org/wiki/Foo_(bar)).
            3. The third is ~~fixed~~ open.

            | File | Line | Note |
            |------|------|------|
            | `a.cs` | 12 | **hot** |
            | `b.cs` | 40 | cold |

            > Remember: [Salon] only reports, it never edits.

            ---

            ### Next

            - run `dotnet test`
            - tell <https://x.test>

            Last line one.
            Last line two.
            """;

        var root = Root(Answer);

        AssertSafe(root);
        Assert.Equal(["H4", "P", "OL", "TABLE", "BLOCKQUOTE", "HR", "H5", "UL", "P"], root.Children.Select(c => c.TagName));
        Assert.Equal("Summary", root.Children[0].TextContent);
        Assert.Equal(["two"], root.Children[1].QuerySelectorAll("strong").Select(e => e.TextContent));
        Assert.Equal(["src/Foo.cs", "a`b"], root.Children[1].QuerySelectorAll("code").Select(e => e.TextContent));

        var ol = root.Children[2];
        Assert.Equal(3, ol.Children.Length);
        Assert.False(ol.HasAttribute("start"));
        Assert.Equal("first", ol.Children[0].QuerySelector("em")!.TextContent);
        Assert.Equal(["https://docs.test/x"], ol.Children[0].QuerySelectorAll("a").Select(a => a.GetAttribute("href")));
        var inner = ol.Children[0].QuerySelector("ul")!;
        Assert.Equal(3, inner.Children.Length);
        Assert.Equal("lock (gate)\n{\n    // **not bold** <b>x</b>\n}", inner.Children[1].QuerySelector("pre > code")!.TextContent);
        Assert.Empty(inner.QuerySelectorAll("pre strong, pre b"));
        Assert.Equal("and a test", inner.Children[2].TextContent.Trim());
        Assert.Equal("https://en.wikipedia.org/wiki/Foo_(bar)", ol.Children[1].QuerySelector("a")!.GetAttribute("href"));
        Assert.Equal("fixed", ol.Children[2].QuerySelector("del")!.TextContent);

        var table = root.Children[3];
        Assert.Equal(["File", "Line", "Note"], table.QuerySelectorAll("th").Select(c => c.TextContent));
        Assert.Equal(["a.cs", "12", "hot", "b.cs", "40", "cold"], table.QuerySelectorAll("td").Select(c => c.TextContent));
        Assert.Equal("hot", table.QuerySelector("td > strong")!.TextContent);
        Assert.Equal(2, table.QuerySelectorAll("td > code").Length);

        Assert.Equal("Remember: [Salon] only reports, it never edits.", root.Children[4].TextContent);
        Assert.Equal("Next", root.Children[6].TextContent);
        Assert.Equal(["run dotnet test", "tell https://x.test"], root.Children[7].Children.Select(c => c.TextContent));
        Assert.Equal(["https://x.test"], root.Children[7].QuerySelectorAll("a").Select(a => a.TextContent));
        Assert.Equal("Last line one.Last line two.", root.Children[8].TextContent);
        Assert.Single(root.Children[8].QuerySelectorAll("br"));
        Assert.DoesNotContain("|", root.TextContent);
        Assert.DoesNotContain("##", root.TextContent);
    }
}

public class MarkdownInConversationTests : PlaneContext
{
    private static readonly DateTimeOffset Stamp = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private const string Body = "Found:\n\n- one **bold**\n- two `code`\n\n```\nraw <b>x</b>\n```\n\n## Next";

    private IRenderedComponent<ConversationView> View(Conversation conversation, ITaskCommands? commands = null, WorldNode? node = null)
    {
        Services.AddSingleton<IWorldFeed>(new OneConversationFeed(conversation));
        node ??= new WorldNode { Id = "r/@desk", Kind = NodeKind.Desk, Label = "Desk", Repository = "r", MayBeTalkedTo = true };
        return Render<ConversationView>(p =>
        {
            p.Add(x => x.Id, node.Id).Add(x => x.Node, node);
            if (commands is not null)
            {
                p.Add(x => x.Commands, commands);
            }
        });
    }

    [Fact]
    public void An_agents_message_with_a_list_and_code_is_drawn_as_elements()
    {
        var cut = View(new Conversation([new ConversationItem("m1", new WorldMessage("Desk", Body, Stamp, false))]));

        var li = cut.Find("ol.said > li");
        Assert.Equal(["one bold", "two code"], li.QuerySelectorAll("ul > li").Select(l => l.TextContent));
        Assert.Equal("bold", li.QuerySelector("ul strong")!.TextContent);
        Assert.Equal("raw <b>x</b>", li.QuerySelector("pre > code")!.TextContent);
        Assert.Equal("Next", li.QuerySelector("h4")!.TextContent);
        Assert.Empty(li.QuerySelectorAll("b"));
        Assert.NotNull(li.QuerySelector("div.markdown"));
    }

    [Fact]
    public void Messages_from_salon_and_agents_are_drawn_and_the_persons_are_the_literal_text()
    {
        var cut = View(new Conversation([
            new ConversationItem("m1", new WorldMessage("you", Body, Stamp, true)),
            new ConversationItem("m2", new WorldMessage("Desk", "- theirs", Stamp, false)),
            new ConversationItem("m3", new WorldMessage("salon", "- note", Stamp, false)),
        ]));

        var items = cut.FindAll("ol.said > li");
        Assert.Empty(items[2].QuerySelectorAll("ul, ol, pre, strong, code, h4, div.markdown"));
        Assert.Equal(Body, items[2].QuerySelector("p")!.TextContent);
        Assert.Equal("theirs", items[1].QuerySelector("ul > li")!.TextContent);
        Assert.Equal("note", items[0].QuerySelector("ul > li")!.TextContent);
    }

    [Fact]
    public void Markup_in_either_kind_of_message_is_text()
    {
        var cut = View(new Conversation([
            new ConversationItem("m1", new WorldMessage("you", Samples.Markup, Stamp, true)),
            new ConversationItem("m2", new WorldMessage("Desk", Samples.Markup, Stamp, false)),
            new ConversationItem("m3", new WorldMessage("Desk", "# " + Samples.Markup + "\n- " + Samples.Markup + "\n[" + Samples.Markup + "](https://ok.test)", Stamp, false)),
        ]));

        Assert.Empty(cut.FindAll("script, b"));
        Assert.Equal(Samples.Markup, cut.FindAll("ol.said > li")[2].QuerySelector("p")!.TextContent);
        Assert.Equal(Samples.Markup, cut.FindAll("ol.said > li")[1].QuerySelector("pre > code")!.TextContent);
    }

    [Fact]
    public void A_proposals_location_justification_is_drawn_as_markdown_once_opened()
    {
        var widget = new ProposalWidget("Desk", Stamp, "n", "d", "direct", 0, "main", "- near **x**\n- `y.cs`\n<script>alert(1)</script>", ProposalState.Open, null, "");
        var cut = View(new Conversation([new ConversationItem("P1", Widget: widget)]));

        cut.Find(".why .long-open").Click();

        var dialog = cut.Find("[role=dialog]");
        Assert.NotEmpty(dialog.QuerySelector("h2")!.TextContent);
        Assert.Equal(["near x", "y.cs"], dialog.QuerySelectorAll("ul > li").Select(l => l.TextContent));
        Assert.Equal("<script>alert(1)</script>", dialog.QuerySelector("pre > code")!.TextContent);
        Assert.Empty(cut.FindAll("script"));
    }
}
