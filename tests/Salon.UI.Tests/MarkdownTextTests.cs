using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class MarkdownTextTests : BunitContext
{
    private static readonly string[] Allowed = ["DIV", "H4", "H5", "H6", "P", "UL", "OL", "LI", "PRE", "CODE", "STRONG", "EM", "A", "BR"];

    private IRenderedComponent<MarkdownText> Draw(string text) => Render<MarkdownText>(p => p.Add(x => x.Text, text));

    private static IEnumerable<IElement> Elements(IRenderedComponent<MarkdownText> cut) => cut.Find("div.markdown").QuerySelectorAll("*");

    [Fact]
    public void Everything_is_in_one_div()
    {
        var cut = Draw("hello");

        Assert.Equal("markdown", cut.Find("div").ClassName);
        Assert.Equal("hello", cut.Find("div.markdown > p").TextContent);
    }

    [Fact]
    public void Nothing_draws_an_empty_div()
    {
        Assert.Empty(Draw("").Find("div.markdown").Children);
        Assert.Empty(Draw("  \n ").Find("div.markdown").Children);
    }

    [Theory]
    [InlineData("# a", "h4")]
    [InlineData("## a", "h4")]
    [InlineData("### a", "h5")]
    [InlineData("#### a", "h6")]
    [InlineData("##### a", "h6")]
    [InlineData("###### a", "h6")]
    public void A_heading_is_h4_h5_or_h6(string text, string tag)
    {
        var cut = Draw(text);

        Assert.Equal(tag, cut.Find("div.markdown > *").LocalName);
        Assert.Equal("a", cut.Find(tag).TextContent);
    }

    [Fact]
    public void A_paragraph_is_a_p_with_br_between_its_lines()
    {
        var cut = Draw("one\ntwo\n\nthree");

        var paragraphs = cut.FindAll("div.markdown > p");
        Assert.Equal(2, paragraphs.Count);
        Assert.Equal("onetwo", paragraphs[0].TextContent);
        Assert.Single(paragraphs[0].QuerySelectorAll("br"));
        Assert.Equal("three", paragraphs[1].TextContent);
    }

    [Fact]
    public void Lists_are_ul_and_ol_of_li()
    {
        var cut = Draw("- a\n- b\n1. c\n2. d\n3. e");

        Assert.Equal(["a", "b"], cut.FindAll("ul > li").Select(l => l.TextContent));
        Assert.Equal(["c", "d", "e"], cut.FindAll("ol > li").Select(l => l.TextContent));
        Assert.Equal(["UL", "OL"], cut.Find("div.markdown").Children.Select(c => c.TagName));
    }

    [Fact]
    public void Fenced_code_is_pre_holding_code_with_its_text_as_it_was()
    {
        var cut = Draw("```\nx  <b>y</b>\n  **z**\n```");

        var code = cut.Find("pre > code");
        Assert.Equal("x  <b>y</b>\n  **z**", code.TextContent);
        Assert.Empty(code.Children);
    }

    [Fact]
    public void Inline_marks_are_code_strong_em_and_a_link_that_opens_elsewhere()
    {
        var cut = Draw("`c` **s** *e* [t](https://x.test/a?b=1)");

        Assert.Equal("c", cut.Find("p > code").TextContent);
        Assert.Equal("s", cut.Find("p > strong").TextContent);
        Assert.Equal("e", cut.Find("p > em").TextContent);
        var link = cut.Find("a[href][target=_blank][rel~=noopener]");
        Assert.Equal("https://x.test/a?b=1", link.GetAttribute("href"));
        Assert.Equal("t", link.TextContent);
        Assert.Contains("noreferrer", link.GetAttribute("rel"));
    }

    [Fact]
    public void Nested_marks_nest_their_elements()
    {
        var cut = Draw("**a *b* `c`**");

        Assert.Equal("a b c", cut.Find("strong").TextContent);
        Assert.Equal("b", cut.Find("strong > em").TextContent);
        Assert.Equal("c", cut.Find("strong > code").TextContent);
    }

    [Theory]
    [InlineData("[t](javascript:alert(1))")]
    [InlineData("[t](JAVASCRIPT:alert(1))")]
    [InlineData("[t](file:///c:/x)")]
    [InlineData("[t](/rel)")]
    [InlineData("[t]()")]
    [InlineData("[t](data:text/html;base64,PHNjcmlwdD4=)")]
    [InlineData("[t](https://ok.test) [u](javascript:x) [**v**](vbscript:x)")]
    public void No_javascript_or_other_non_web_address_becomes_a_link(string text)
    {
        var cut = Draw(text);

        foreach (var a in cut.FindAll("a"))
        {
            Assert.Matches("^https?://", a.GetAttribute("href"));
        }

        Assert.DoesNotContain(cut.FindAll("[href]"), e => !(e.GetAttribute("href") ?? "").StartsWith("http", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(text.Split(' ')[0].Replace("[t](https://ok.test)", "t"), cut.Find("div.markdown").TextContent);
    }

    [Fact]
    public void A_link_that_is_refused_is_shown_as_the_text_it_was()
    {
        Assert.Equal("[t](javascript:alert(1))", Draw("[t](javascript:alert(1))").Find("p").TextContent);
    }

    private static readonly string[] HostileText =
    [
        Samples.Markup,
        "</div></section><b>x</b>",
        "<img src=x onerror=alert(1)>",
        "&lt;b&gt;&amp;lt;",
        "<style>a{display:none}</style><iframe src=//x></iframe>",
        "\"><svg onload=alert(1)>",
    ];

    public static TheoryData<string, string> Positions()
    {
        var data = new TheoryData<string, string>();
        foreach (var bad in HostileText)
        {
            foreach (var template in new[]
            {
                "{0}", "para {0} end", "# {0}", "### {0}", "###### {0}", "- {0}", "1. {0}", "- a\n  {0}", "```\n{0}\n```", "`{0}`",
                "**{0}**", "*{0}*", "[{0}](https://ok.test)", "[**{0}**](https://ok.test)", "{0}\n{0}", "> {0}", "| {0} | {0} |",
            })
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
        var cut = Draw(template.Replace("{0}", bad));

        Assert.All(Elements(cut), e => Assert.Contains(e.TagName, Allowed));
        Assert.Empty(cut.FindAll("script, img, style, iframe, svg, b, i"));
        Assert.Empty(cut.FindAll("[onerror], [onload], [style]"));
        Assert.Contains(bad, cut.Find("div.markdown").TextContent);
    }

    [Theory]
    [InlineData("https://a.test/\"><script>alert(1)</script>")]
    [InlineData("https://a.test/<img src=x onerror=alert(1)>")]
    [InlineData("https://a.test/?q=&lt;script&gt;")]
    [InlineData("https://a.test/' onmouseover='alert(1)")]
    [InlineData("https://a.test/\" onmouseover=\"alert(1)")]
    public void A_link_address_is_an_attribute_value_and_nothing_else(string address)
    {
        var cut = Draw($"[t]({address})");

        Assert.Empty(cut.FindAll("script, img"));
        foreach (var e in cut.Find("div.markdown").QuerySelectorAll("*"))
        {
            Assert.DoesNotContain(e.Attributes, a => a.Name.StartsWith("on", StringComparison.OrdinalIgnoreCase));
        }

        foreach (var a in cut.FindAll("a"))
        {
            Assert.Equal(["href", "target", "rel"], a.Attributes.Select(x => x.Name));
            Assert.Matches("^https?://", a.GetAttribute("href"));
        }
    }

    [Fact]
    public void The_markup_sample_is_text_in_the_rendered_html()
    {
        var cut = Draw(Samples.Markup);

        Assert.Contains("&lt;script&gt;", cut.Markup);
        Assert.DoesNotContain("<script", cut.Markup);
        Assert.Equal(Samples.Markup, cut.Find("p").TextContent);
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

        Assert.Contains(files, f => f.EndsWith("/Salon.UI/Markdown.cs", StringComparison.Ordinal));
        Assert.Contains(files, f => f.EndsWith("/Components/MarkdownText.cs", StringComparison.Ordinal));
        foreach (var file in files.Where(f => f.Contains("Markdown", StringComparison.Ordinal)))
        {
            var text = File.ReadAllText(file);
            Assert.DoesNotContain("MarkupString", text);
            Assert.DoesNotContain("AddMarkupContent", text);
            Assert.DoesNotContain("RenderFragment", text);
        }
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
    public void The_persons_own_message_with_the_same_text_is_the_literal_text()
    {
        var cut = View(new Conversation([new ConversationItem("m1", new WorldMessage("you", Body, Stamp, true))]));

        var li = cut.Find("ol.said > li.mine");
        Assert.Equal(Body, li.QuerySelector("p")!.TextContent);
        Assert.Empty(li.QuerySelectorAll("ul, ol, pre, strong, code, h4, div.markdown"));
    }

    [Fact]
    public void Messages_from_salon_and_agents_are_drawn_and_the_persons_are_not()
    {
        var cut = View(new Conversation([
            new ConversationItem("m1", new WorldMessage("you", "- mine", Stamp, true)),
            new ConversationItem("m2", new WorldMessage("Desk", "- theirs", Stamp, false)),
            new ConversationItem("m3", new WorldMessage("salon", "- note", Stamp, false)),
        ]));

        var items = cut.FindAll("ol.said > li");
        Assert.Empty(items[0].QuerySelectorAll("ul"));
        Assert.Equal("- mine", items[0].QuerySelector("p")!.TextContent);
        Assert.Equal("theirs", items[1].QuerySelector("ul > li")!.TextContent);
        Assert.Equal("note", items[2].QuerySelector("ul > li")!.TextContent);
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
        Assert.Equal(Samples.Markup, cut.FindAll("ol.said > li")[0].QuerySelector("p")!.TextContent);
        Assert.Equal(Samples.Markup, cut.FindAll("ol.said > li")[1].QuerySelector("p")!.TextContent);
    }

    [Fact]
    public void A_proposals_location_justification_is_drawn_as_markdown_inside_a_closed_details()
    {
        var widget = new ProposalWidget("Desk", Stamp, "n", "d", "direct", 0, "main", "- near **x**\n- `y.cs`\n<script>alert(1)</script>", ProposalState.Open, null, "");
        var cut = View(new Conversation([new ConversationItem("P1", Widget: widget)]));

        var details = cut.Find("details.why");
        Assert.False(details.HasAttribute("open"));
        Assert.Equal("Location justification", details.QuerySelector("summary")!.TextContent);
        Assert.Equal(["near x", "y.cs"], details.QuerySelectorAll("ul > li").Select(l => l.TextContent));
        Assert.Equal("<script>alert(1)</script>", details.QuerySelector("p")!.TextContent);
        Assert.Empty(cut.FindAll("script"));
    }
}
