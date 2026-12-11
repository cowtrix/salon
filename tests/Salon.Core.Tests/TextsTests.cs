using System.Text.RegularExpressions;

namespace Salon.Core.Tests;

public class TextsTests
{
    private static readonly TextLibrary Fixture = new(typeof(TextsTests).Assembly, "Salon.Core.Tests.TextsFixture.");

    private static Dictionary<string, string> Values(params (string Name, string Value)[] pairs) =>
        pairs.ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);

    [Fact]
    public void Templates_are_the_md_resources_under_the_prefix_named_without_it()
    {
        Assert.Equal(["greeting", "plain"], Fixture.Names);
    }

    [Fact]
    public void A_template_is_its_file_less_the_last_line_break()
    {
        Assert.Equal("# Plain\n\nNo values here.\n", Fixture.Template("plain"));
        Assert.Equal("Hello {{name}}, of {{place}}.\n\nGoodbye, {{name}}.", Fixture.Template("greeting"));
    }

    [Fact]
    public void Each_placeholder_is_given_its_value_everywhere_it_is_written()
    {
        var text = Fixture.Fill("greeting", Values(("name", "Ada"), ("place", "Lovelace")));

        Assert.Equal("Hello Ada, of Lovelace.\n\nGoodbye, Ada.", text);
    }

    [Fact]
    public void A_template_with_no_placeholders_is_filled_with_no_values()
    {
        Assert.Equal(Fixture.Template("plain"), Fixture.Fill("plain", Values()));
    }

    [Fact]
    public void A_value_is_put_in_as_it_is_and_not_read_for_placeholders()
    {
        var text = TextLibrary.Fill("t", "a {{x}} b {{y}}", Values(("x", "{{y}}"), ("y", "$1 \\n")));

        Assert.Equal("a {{y}} b $1 \\n", text);
    }

    [Fact]
    public void A_placeholder_given_no_value_is_refused_by_name()
    {
        var e = Assert.Throws<TextException>(() => Fixture.Fill("greeting", Values(("name", "Ada"))));

        Assert.Contains("'greeting'", e.Message, StringComparison.Ordinal);
        Assert.Contains("no value for place", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_null_value_is_no_value()
    {
        var values = new Dictionary<string, string> { ["name"] = "Ada", ["place"] = null! };

        var e = Assert.Throws<TextException>(() => Fixture.Fill("greeting", values));

        Assert.Contains("no value for place", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_value_with_no_placeholder_is_refused_by_name()
    {
        var e = Assert.Throws<TextException>(() => Fixture.Fill("greeting", Values(("name", "Ada"), ("place", "x"), ("zone", "y"), ("age", "z"))));

        Assert.Contains("no placeholder for age, zone", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_template_that_does_not_exist_is_refused_with_those_that_do()
    {
        var e = Assert.Throws<TextException>(() => Fixture.Fill("absent", Values()));

        Assert.Contains("no template 'absent'", e.Message, StringComparison.Ordinal);
        Assert.Contains("greeting, plain", e.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a {{ name }} b")]
    [InlineData("a {{1st}} b")]
    [InlineData("a {{name} b")]
    [InlineData("a {name}} b")]
    [InlineData("a {{} b")]
    [InlineData("{{")]
    [InlineData("a }}")]
    [InlineData("{{name}}}}")]
    public void Braces_that_are_not_a_placeholder_are_refused(string template)
    {
        var e = Assert.Throws<TextException>(() => TextLibrary.Fill("t", template, Values(("name", "x"))));

        Assert.Contains("not a placeholder", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Placeholders_are_named_once_each_in_the_order_first_written()
    {
        Assert.Equal(["b", "a"], TextLibrary.Placeholders("t", "{{b}} {{a}} {{b}}"));
    }

    [Theory]
    [InlineData("﻿a\r\nb\r\n", "a\nb")]
    [InlineData("a\n\n", "a\n")]
    [InlineData("a", "a")]
    [InlineData("", "")]
    public void A_file_loses_its_mark_of_order_its_carriage_returns_and_its_last_line_break(string file, string text)
    {
        Assert.Equal(text, TextLibrary.Normalise(file));
    }

    [Fact]
    public void Each_of_salons_templates_is_read_and_its_placeholders_are_well_formed()
    {
        Assert.All(Texts.Names, name => TextLibrary.Placeholders(name, Texts.Template(name)));
    }

    // Plans.Read parses the territory line and the braces of a step as the planner is told to write them.
    [Fact]
<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
    public void The_planners_example_territory_line_and_marks_are_read_by_the_parser()
    {
        var template = Texts.Template("plan");
        var territory = Regex.Match(template, @"`(Territory: [^`]+)`").Groups[1].Value;
        var step = Regex.Match(template, @"`(- \[ \] \[\[a\]\] \{[^}]*\} [^`]+)`").Groups[1].Value;
        var sized = Regex.Match(template, @"`(\{after b; small\})`").Groups[1].Value;

        var plan = Plans.Read(Addresses.Parse("SAL-PL-1")!.Value, $"{territory}\n\n## Steps\n\n{step}\n- [ ] [[d]] {sized} Small.\n");

        Assert.NotEmpty(plan.Territory!);
        Assert.True(plan.Find("a")!.Gate);
        Assert.Equal(2, plan.Find("a")!.After.Count);
        Assert.Single(plan.Find("d")!.After);
        Assert.DoesNotContain("small", plan.Find("d")!.Text, StringComparison.Ordinal);
    }

    // PlanQuestions finds an entry only under a heading of one of these two names.
    [Fact]
    public void The_planner_is_told_the_sections_a_questions_entry_is_read_from()
    {
        var template = Texts.Template("plan");

        Assert.All(["Open", "Decided"], section =>
        {
            Assert.Contains($"\"{section}\"", template, StringComparison.Ordinal);
            Assert.Single(PlanQuestions.Read($"## {section}\n\n- **Question 3 of SAL-TK-9: Which way.** Said.\n"));
        });
    }

    [Fact]
=======
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
    public void The_planners_example_step_has_a_title_salon_reads()
    {
        var example = Regex.Match(Texts.Template("plan"), @"`- \[ \] \[\[a\]\] \{[^}]*\} ([^`]+)`");

        var title = StepTitles.Written(example.Groups[1].Value);

        Assert.NotNull(title);
        Assert.True(title.Length <= StepTitles.Longest);
    }

    // PlanQuestions.Read parses the headings the planner is told to write and WrittenOn the line it is told to put after one.
    [Theory]
    [InlineData("Choice")]
    [InlineData("Question")]
    public void The_planners_example_question_heading_and_written_on_line_are_read_by_the_parser(string kind)
    {
        var template = Texts.Template("plan");
        var heading = Regex.Matches(template, @"`(\*\*(?:Choice|Question) N of <task>: <title>\.\*\*)`").Single(m => m.Groups[1].Value.StartsWith($"**{kind} ", StringComparison.Ordinal)).Groups[1].Value
            .Replace("N of <task>: <title>", "3 of SAL-TK-9: Which way");
        var writtenOn = Regex.Match(template, @"`(Written on option a\.)`").Groups[1].Value;

        var entry = Assert.Single(PlanQuestions.Read($"## Open\n\n- {heading} {writtenOn} It holds up step b.\n"));

        Assert.Equal(QuestionSection.Open, entry.Section);
        Assert.Equal(3, entry.Number);
        Assert.Equal(Addresses.Parse("SAL-TK-9"), entry.Task);
        Assert.Equal("Which way", entry.Title);
        Assert.True(entry.WrittenOn("a"));
    }
}
