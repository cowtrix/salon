namespace Salon.Core.Tests;

public class PlanDocumentSplitTests
{
    private static string Prose(int lines) => string.Concat(Enumerable.Repeat("Words of the plan.\n", lines));

    [Fact]
    public void A_document_one_character_over_the_limit_is_cut_before_its_last_heading()
    {
        var text = $"# A plan\n{Prose(5)}## Steps\n{Prose(3)}";

        Assert.Equal([text], Plans.Parts(text, text.Length));
        Assert.Equal([$"# A plan\n{Prose(5)}", $"## Steps\n{Prose(3)}"], Plans.Parts(text, text.Length - 1));
    }

    [Fact]
    public void A_step_keeps_the_lines_beneath_it()
    {
        const string first = "- [ ] [[a]] One.\n  Files: `src/**`.\n\n  Read: the page.\n";
        const string second = "- [x] [[b]] {after a} Two.\n  Files: `tests/**`.\n\n  Read: the plan.\n";

        Assert.Equal([first, second], Plans.Parts(first + second, second.Length + 10));
    }

    [Fact]
    public void A_heading_or_a_step_inside_a_fence_is_not_a_place_to_cut()
    {
        const string block = "```\n## Not a heading\n- [ ] [[a]] Not a step.\nmore\n```\n";
        var text = $"{Prose(3)}\n{block}After it.\n";

        var parts = Plans.Parts(text, block.Length + 5);

        Assert.Contains(parts, part => part.Contains(block, StringComparison.Ordinal));
        Assert.Equal(text, string.Concat(parts));
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void A_long_fence_is_closed_and_opened_again_with_its_own_opening_line(string end)
    {
        var code = Enumerable.Range(0, 20).Select(i => $"line {i:00}{end}").ToList();
        var text = $"- [ ] [[a]] One.{end}  ~~~~json{end}{string.Concat(code)}  ~~~~{end}After it.{end}";

        var parts = Plans.Parts(text, 80);

        Assert.All(parts, part => Assert.True(part.Length <= 80));
        var blocks = parts.Where(part => part.Contains("line ", StringComparison.Ordinal)).ToList();
        Assert.True(blocks.Count > 1);
        Assert.All(blocks, part => Assert.Contains($"  ~~~~json{end}", part, StringComparison.Ordinal));
        // Without the lines added where it was cut, the document is as it was.
        Assert.Equal(text, string.Concat(parts).Replace($"  ~~~~{end}  ~~~~json{end}", "", StringComparison.Ordinal));
    }

    [Fact]
    public void Only_a_line_longer_than_the_limit_makes_a_part_longer_than_it()
    {
        var line = new string('x', 100) + "\n";
        var text = Prose(4) + line + Prose(4);

        var parts = Plans.Parts(text, 40);

        Assert.Equal([line], parts.Where(part => part.Length > 40));
        Assert.Equal(text, string.Concat(parts));
    }
}
