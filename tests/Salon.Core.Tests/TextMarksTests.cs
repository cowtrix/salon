using Salon.Core;

namespace Salon.Core.Tests;

public class TextMarksTests
{
    private static KeyValuePair<string, string> Template(string name, string text) => KeyValuePair.Create(name, text);

    [Fact]
    public void A_changed_instruction_gives_a_changed_mark()
    {
        var mark = TextMarks.OfRole("Review the change.");

        Assert.Equal(mark, TextMarks.OfRole("Review the change."));
        Assert.NotEqual(mark, TextMarks.OfRole("Review the change strictly."));
    }

    [Fact]
    public void Line_endings_do_not_change_a_mark()
    {
        Assert.Equal(TextMarks.OfRole("One.\nTwo.\n"), TextMarks.OfRole("One.\r\nTwo.\r\n"));
        Assert.Equal(TextMarks.OfTemplates([Template("a", "One.\nTwo.")]), TextMarks.OfTemplates([Template("a", "One.\r\nTwo.")]));
    }

    [Fact]
    public void The_order_templates_are_listed_in_does_not_change_their_mark() =>
        Assert.Equal(
            TextMarks.OfTemplates([Template("a", "One."), Template("b", "Two.")]),
            TextMarks.OfTemplates([Template("b", "Two."), Template("a", "One.")]));

    [Theory]
    [InlineData("a=One.", "added")]
    [InlineData("a=One.;b=Two.;c=Three.", "added to")]
    [InlineData("a=One.;c=Two.", "renamed")]
    [InlineData("a=One.;b=Other.", "changed")]
    [InlineData("a=Two.;b=One.", "exchanged")]
    public void A_changed_set_of_templates_gives_a_changed_mark(string other, string how)
    {
        var mark = TextMarks.OfTemplates([Template("a", "One."), Template("b", "Two.")]);
        var changed = TextMarks.OfTemplates(other.Split(';').Select(t => t.Split('=')).Select(t => Template(t[0], t[1])));

        Assert.True(mark != changed, how);
    }

    [Fact]
    public void The_mark_of_the_built_in_templates_is_of_every_one_of_them() =>
        Assert.Equal(TextMarks.OfTemplates(Texts.Names.Select(n => Template(n, Texts.Template(n)))), TextMarks.OfBuiltInTemplates);

    [Fact]
    public void The_marks_and_the_version_of_a_started_step_are_read_back_from_its_log_line()
    {
        var started = new StepStarted { Seq = 2, StepId = "review", Attempt = 1, BaseCommit = "1", RoleMark = "R", TextsMark = "T", BuildVersion = "dev 1" };

        var parsed = Assert.IsType<StepStarted>(SalonJson.ParseEvent(SalonJson.SerializeEvent(started)));

        Assert.Equal(("R", "T", "dev 1"), (parsed.RoleMark, parsed.TextsMark, parsed.BuildVersion));
    }

    [Fact]
    public void A_log_from_before_the_marks_reads_them_as_empty()
    {
        var parsed = Assert.IsType<StepStarted>(SalonJson.ParseEvent(
            """{"type":"stepStarted","seq":2,"at":"2026-12-04T09:00:00+00:00","stepId":"review","attempt":1,"baseCommit":"1","model":"m"}"""));

        Assert.Equal(("", "", ""), (parsed.RoleMark, parsed.TextsMark, parsed.BuildVersion));
        Assert.Equal("m", parsed.Model);
    }
}
