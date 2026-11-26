using System.Diagnostics;
using Xunit;

namespace Salon.UI.Tests;

public class MarkdownTests
{
    internal static string Show(Inline run) => run switch
    {
        Plain p => p.Text,
        CodeSpan c => $"{{{c.Text}}}",
        Strong s => $"<b>{Show(s.Inside)}</b>",
        Emphasis e => $"<i>{Show(e.Inside)}</i>",
        Link l => $"<a {l.Address}>{Show(l.Inside)}</a>",
        LineBreak => "<br>",
        _ => throw new InvalidOperationException(run.GetType().Name),
    };

    internal static string Show(IEnumerable<Inline> runs) => string.Concat(runs.Select(Show));

    internal static string Show(Block block) => block switch
    {
        Heading h => $"h{h.Level}({Show(h.Inside)})",
        Paragraph p => $"p({Show(p.Inside)})",
        CodeBlock c => $"pre({c.Text})",
        ListBlock l => $"{(l.Numbered ? "ol" : "ul")}({string.Join("|", l.Items.Select(Show))})",
        _ => throw new InvalidOperationException(block.GetType().Name),
    };

    private static string[] Blocks(string? text) => [.. Markdown.Parse(text).Select(Show)];

    private static string Line(string text) => Show(Markdown.Inlines(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\n \t \r\n")]
    public void Nothing_or_only_space_gives_no_blocks(string? text) => Assert.Empty(Markdown.Parse(text));

    [Theory]
    [InlineData("# a", 1)]
    [InlineData("## a", 2)]
    [InlineData("### a", 3)]
    [InlineData("#### a", 4)]
    [InlineData("##### a", 5)]
    [InlineData("###### a", 6)]
    public void A_heading_has_its_level_and_its_title(string text, int level) => Assert.Equal([$"h{level}(a)"], Blocks(text));

    [Theory]
    [InlineData("####### seven")]
    [InlineData("#no space")]
    [InlineData("#")]
    [InlineData("#hashtag and more")]
    public void Hashes_that_are_not_a_heading_are_text(string text)
    {
        var block = Assert.IsType<Paragraph>(Assert.Single(Markdown.Parse(text)));
        Assert.Equal(text, Show(block.Inside));
    }

    [Fact]
    public void A_heading_title_is_read_for_marks_and_the_heading_ends_a_paragraph()
    {
        Assert.Equal(["p(before)", "h2(a <b>b</b> {c})", "p(after)"], Blocks("before\n## a **b** `c`\nafter"));
    }

    [Fact]
    public void A_blank_line_ends_a_paragraph_and_a_single_newline_is_a_line_break()
    {
        Assert.Equal(["p(one<br>two)", "p(three)"], Blocks("one\ntwo\n\n\nthree"));
        Assert.Equal(["p(a<br>b)"], Blocks("a\r\nb"));
        Assert.Equal(["p(a<br>b)"], Blocks("a\rb"));
    }

    [Theory]
    [InlineData("-")]
    [InlineData("*")]
    [InlineData("+")]
    public void A_bulleted_list_has_an_item_for_each_marked_line(string mark)
    {
        Assert.Equal(["ul(one|two|three)"], Blocks($"{mark} one\n{mark} two\n{mark} three"));
    }

    [Theory]
    [InlineData(".")]
    [InlineData(")")]
    public void A_numbered_list_takes_either_punctuation(string punctuation)
    {
        Assert.Equal(["ol(one|two)"], Blocks($"1{punctuation} one\n2{punctuation} two"));
    }

    [Fact]
    public void A_list_item_goes_on_over_indented_lines()
    {
        Assert.Equal(["ul(one more words|two)"], Blocks("- one\n  more\n\twords\n- two"));
    }

    [Fact]
    public void A_list_ends_at_a_blank_line_or_at_a_line_that_is_not_indented()
    {
        Assert.Equal(["ul(a|b)", "p(after)"], Blocks("- a\n- b\n\nafter"));
        Assert.Equal(["ul(a|b)", "p(after)"], Blocks("- a\n- b\nafter"));
    }

    [Fact]
    public void A_numbered_list_after_a_bulleted_one_is_a_list_of_its_own()
    {
        Assert.Equal(["ul(a|b)", "ol(c|d)"], Blocks("- a\n- b\n1. c\n2. d"));
        Assert.Equal(["ol(c)", "ul(a)"], Blocks("1. c\n- a"));
    }

    [Fact]
    public void A_list_after_a_paragraph_line_ends_the_paragraph()
    {
        Assert.Equal(["p(intro)", "ul(a)"], Blocks("intro\n- a"));
    }

    [Theory]
    [InlineData("-5 is negative")]
    [InlineData("**bold** start")]
    [InlineData("-")]
    [InlineData("1.5 is a number")]
    [InlineData("2024.no")]
    [InlineData("--- ")]
    public void A_line_that_only_looks_like_a_list_is_a_paragraph(string text) => Assert.IsType<Paragraph>(Assert.Single(Markdown.Parse(text)));

    [Fact]
    public void Fenced_code_is_kept_verbatim_and_its_marks_are_not_read()
    {
        const string Code = "var a = **b** * c;\n# not a heading\n- not a list\n  indented <script>\n[x](https://y) `z`";

        Assert.Equal([$"p(before)", $"pre({Code})", "p(after)"], Blocks($"before\n```csharp\n{Code}\n```\nafter"));
    }

    [Fact]
    public void Fenced_code_keeps_blank_lines_and_an_unclosed_fence_runs_to_the_end()
    {
        Assert.Equal(["pre(a\n\nb)"], Blocks("```\na\n\nb\n```"));
        Assert.Equal(["p(x)", "pre(a\n**b**\n\nc)"], Blocks("x\n```\na\n**b**\n\nc"));
        Assert.Equal(["pre()"], Blocks("```"));
        Assert.Equal(["pre()"], Blocks("```\n```"));
    }

    [Fact]
    public void Code_after_a_closed_fence_is_read_again_as_blocks()
    {
        Assert.Equal(["pre(a)", "h1(t)", "ul(x)"], Blocks("```\na\n```\n# t\n- x"));
    }

    [Fact]
    public void A_code_span_holds_its_text_unread()
    {
        Assert.Equal("use {a **b** _c_ [d](https://e)} now", Line("use `a **b** _c_ [d](https://e)` now"));
    }

    [Fact]
    public void Bold_and_italic_take_either_mark()
    {
        Assert.Equal("<b>a</b> <b>b</b> <i>c</i> <i>d</i>", Line("**a** __b__ *c* _d_"));
    }

    [Fact]
    public void Bold_holds_italic_and_code()
    {
        Assert.Equal("<b>one <i>two</i> {three} four</b>", Line("**one *two* `three` four**"));
        Assert.Equal("<i>one <b>two</b></i>", Line("_one **two**_"));
        Assert.Equal("<a https://x.test><b>go</b></a>", Line("[**go**](https://x.test)"));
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
    [InlineData("*")]
    [InlineData("]( )")]
    public void A_mark_with_no_partner_is_left_as_text(string text) => Assert.Equal(text, Line(text));

    [Theory]
    [InlineData("snake_case_name")]
    [InlineData("a snake_case_name here")]
    [InlineData("2 * 3 * 4")]
    [InlineData("* not *")]
    [InlineData("** not **")]
    [InlineData("_ not _")]
    [InlineData("x *not * y")]
    [InlineData("x * not* y")]
    public void Marks_that_are_not_emphasis_are_left_as_text(string text) => Assert.Equal(text, Line(text));

    [Fact]
    public void An_unmatched_mark_before_a_matched_one_keeps_its_own_text()
    {
        Assert.Equal("a * b <i>c</i>", Line("a * b *c*"));
        Assert.Equal("**x <i>y</i>", Line("**x *y*"));
    }

    [Theory]
    [InlineData("[t](https://x)", "https://x")]
    [InlineData("[t](http://x.test/a?b=c&d=e#f)", "http://x.test/a?b=c&d=e#f")]
    [InlineData("[t]( https://x )", "https://x")]
    [InlineData("[t](HTTPS://X)", "HTTPS://X")]
    public void A_web_link_is_a_link(string text, string address) => Assert.Equal($"<a {address}>t</a>", Line(text));

    [Theory]
    [InlineData("[text](javascript:alert(1))")]
    [InlineData("[text](JavaScript:alert(1))")]
    [InlineData("[text](file:///c:/x)")]
    [InlineData("[text](data:text/html,<script>alert(1)</script>)")]
    [InlineData("[text](vbscript:x)")]
    [InlineData("[text](ftp://x.test)")]
    [InlineData("[text](mailto:a@b.test)")]
    [InlineData("[text](//x.test/a)")]
    [InlineData("[text](/relative/path)")]
    [InlineData("[text](relative.html)")]
    [InlineData("[text](#anchor)")]
    [InlineData("[text]()")]
    [InlineData("[text]( )")]
    [InlineData("[](https://x)")]
    [InlineData("[text](https://)")]
    [InlineData("[text](  javascript:alert(1)  )")]
    [InlineData("[text](\tjavascript:alert(1))")]
    public void Anything_else_written_as_a_link_is_the_literal_text(string text)
    {
        var runs = Markdown.Inlines(text);

        Assert.DoesNotContain(runs, r => r is Link);
        Assert.Equal(text, Show(runs));
    }

    [Theory]
    [InlineData("[a](javascript:alert(1)) [b](https://ok.test)")]
    [InlineData("[**a**](javascript:alert(1))")]
    [InlineData("[[a](javascript:x)](https://ok.test)")]
    [InlineData("[a](https://ok.test)[b](javascript:x)")]
    [InlineData("[a](https://ok.test\"onmouseover=\"x)")]
    public void No_link_it_does_make_has_an_address_that_is_not_a_web_address(string text)
    {
        foreach (var link in AllLinks(Markdown.Inlines(text)))
        {
            Assert.True(Uri.TryCreate(link.Address, UriKind.Absolute, out var uri));
            Assert.Contains(uri!.Scheme, new[] { "http", "https" });
        }
    }

    private static IEnumerable<Link> AllLinks(IEnumerable<Inline> runs)
    {
        foreach (var run in runs)
        {
            switch (run)
            {
                case Link link:
                    yield return link;
                    foreach (var inner in AllLinks(link.Inside))
                    {
                        yield return inner;
                    }

                    break;
                case Strong s:
                    foreach (var inner in AllLinks(s.Inside))
                    {
                        yield return inner;
                    }

                    break;
                case Emphasis e:
                    foreach (var inner in AllLinks(e.Inside))
                    {
                        yield return inner;
                    }

                    break;
            }
        }
    }

    [Fact]
    public void Text_beside_a_link_is_kept()
    {
        Assert.Equal("see <a https://x.test>this</a>, then {that}.", Line("see [this](https://x.test), then `that`."));
    }

    [Fact]
    public void Markup_is_only_ever_text()
    {
        var all = Markdown.Parse(Samples.Markup + "\n\n# " + Samples.Markup + "\n- " + Samples.Markup + "\n```\n" + Samples.Markup + "\n```\n[" + Samples.Markup + "](https://x.test)");

        Assert.Equal(5, all.Count);
        Assert.Contains(Samples.Markup, Show(all[0]));
        Assert.Contains(Samples.Markup, Show(all[1]));
        Assert.Contains(Samples.Markup, Show(all[2]));
        Assert.Contains(Samples.Markup, Show(all[3]));
        Assert.Contains(Samples.Markup, Show(all[4]));
    }

    [Fact]
    public void A_realistic_answer_is_read_as_a_person_would_expect()
    {
        const string Answer = """
            ## Summary

            The Desk found **two** problems in `src/Foo.cs`:

            1. The *first* is a race.
            2. The second is [documented](https://docs.test/x).

            ```bash
            dotnet test --filter "Speed!=slow"
            ```

            - done
            - not done
              yet

            Last line.
            """;

        Assert.Equal(
            [
                "h2(Summary)",
                "p(The Desk found <b>two</b> problems in {src/Foo.cs}:)",
                "ol(The <i>first</i> is a race.|The second is <a https://docs.test/x>documented</a>.)",
                "pre(dotnet test --filter \"Speed!=slow\")",
                "ul(done|not done yet)",
                "p(Last line.)",
            ],
            Blocks(Answer));
    }

    [Fact]
    public void Plain_text_loses_nothing_in_any_block_of_a_mixed_message()
    {
        const string Text = "# Title with a_b and 2 * 3\nWords & <tags> &lt;x&gt; here\n- item \"quoted\" 'single'\n1) numbered {braces} @code\n```\nraw <b>\n```\n";

        var shown = string.Join("\n", Markdown.Parse(Text).Select(Show));

        foreach (var piece in new[] { "Title with a_b and 2 * 3", "Words & <tags> &lt;x&gt; here", "item \"quoted\" 'single'", "numbered {braces} @code", "raw <b>" })
        {
            Assert.Contains(piece, shown);
        }
    }

    [Fact]
    public void Long_input_is_read_quickly()
    {
        var text = string.Join("\n", Enumerable.Range(0, 20_000).Select(i => $"- item {i} with **bold** and `code` and [a](https://x.test/{i})"));

        var watch = Stopwatch.StartNew();
        var blocks = Markdown.Parse(text);

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"took {watch.Elapsed}");
        Assert.Equal(20_000, Assert.IsType<ListBlock>(Assert.Single(blocks)).Items.Count);
    }

    [Theory]
    [InlineData("*", 5000)]
    [InlineData("**", 5000)]
    [InlineData("_", 5000)]
    [InlineData("__", 5000)]
    [InlineData("[", 5000)]
    [InlineData("](", 5000)]
    [InlineData("[](", 5000)]
    [InlineData("[a](", 5000)]
    [InlineData("`", 5000)]
    [InlineData("```", 3000)]
    [InlineData("#", 5000)]
    [InlineData("# ", 3000)]
    [InlineData("- ", 3000)]
    [InlineData("1. ", 3000)]
    [InlineData("* ", 3000)]
    [InlineData("*a ", 3000)]
    [InlineData("_a ", 3000)]
    [InlineData("**a ", 3000)]
    [InlineData("[a](https://x.test ", 3000)]
    [InlineData(")", 5000)]
    public void Pathological_input_neither_throws_nor_hangs(string unit, int times)
    {
        foreach (var text in new[] { string.Concat(Enumerable.Repeat(unit, times)), string.Join("\n", Enumerable.Repeat(unit, times)), string.Join(" ", Enumerable.Repeat(unit, times)) })
        {
            var watch = Stopwatch.StartNew();
            var blocks = Markdown.Parse(text);

            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"'{unit}' x {times} took {watch.Elapsed}");
            Assert.NotNull(blocks);
        }
    }

    [Fact]
    public void One_enormous_line_of_marks_is_read_without_overflowing_the_stack()
    {
        var text = string.Concat(Enumerable.Repeat("**a *b* _c_ [d](https://x.test) `e` ", 20_000));

        var watch = Stopwatch.StartNew();
        var blocks = Markdown.Parse(text);

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"took {watch.Elapsed}");
        Assert.Single(blocks);
    }

    [Fact]
    public void Deeply_nested_looking_input_does_not_overflow_the_stack()
    {
        var text = string.Concat(Enumerable.Repeat("[**__*_", 5000)) + "x" + string.Concat(Enumerable.Repeat("_*__**](https://x.test)", 5000));

        var watch = Stopwatch.StartNew();
        Assert.NotNull(Markdown.Parse(text));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), $"took {watch.Elapsed}");
    }
}
