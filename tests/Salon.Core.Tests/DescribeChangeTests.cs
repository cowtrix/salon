using Salon.SourceControl;

namespace Salon.Core.Tests;

public class DescribeChangeTests
{
    private static string Words(int count) => string.Join(' ', Enumerable.Repeat("word", count));

    private static string? Judged(string given) => DescribeChange.Refusal(DescribeChange.Text(given));

    private static CommitMessage Commit(string body) => new(CommitKind.Implement, "Say what changed") { Attempt = 1, Body = body };

    public static TheoryData<string> Taken() => new()
    {
        "Adds a button.",
        Words(100),
        Words(50) + "\r" + Words(50),
        Words(50) + "\r\n\r\n" + Words(50) + "\r\n",
        "\n\nAfter blank lines.\n  Salon-Task: indented, so it is not a trailer",
        "salon-task is in lower case\nand Salon- is within this line: Salon-Task",
        "A\ttab",
    };

    [Theory]
    [MemberData(nameof(Taken))]
    public void A_text_the_tool_takes_passes_the_check_of_a_commits_body(string given)
    {
        Assert.Null(Judged(given));
        Commit(DescribeChange.Text(given)).Check(CommitBy.Salon);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \r\n\t\n ")]
    public void An_empty_text_is_refused(string given) => Assert.Contains("empty", Judged(given));

    [Theory]
    [InlineData(" ")]
    [InlineData("\r")]
    [InlineData("\r\n")]
    [InlineData(" ")]
    public void A_text_of_a_hundred_and_one_words_is_refused_as_the_commit_would_refuse_it(string between)
    {
        var given = Words(100) + between + "more";

        Assert.Contains("101 words", Judged(given));
        Assert.Throws<CommitMessageException>(() => Commit(given).Check(CommitBy.Salon));
    }

    [Theory]
    [InlineData("Salon-Task: TST-TK-1")]
    [InlineData("First.\nSalon-Kind: merge")]
    [InlineData("First.\rSalon-Kind: merge")]
    [InlineData("First.\r\n\r\nSalon-")]
    [InlineData("\r\nSalon-Step: first after a blank line")]
    public void A_line_beginning_as_a_trailer_does_is_refused_as_the_commit_would_refuse_it(string given)
    {
        Assert.Contains("`Salon-`", Judged(given));
        Assert.Throws<CommitMessageException>(() => Commit(given).Check(CommitBy.Salon));
    }

    [Fact]
    public void What_a_command_line_cannot_carry_is_refused()
    {
        Assert.Contains("control character", Judged("a\0b"));
        Assert.Null(Judged(new string('a', DescribeChange.Longest)));
        Assert.Contains("2001 characters", Judged(new string('a', DescribeChange.Longest + 1)));
    }

    // The two limits are written apart, and a description over the body's would be lost from its commit.
    [Fact]
    public void The_most_words_are_the_most_a_commits_body_may_have() => Assert.Equal(CommitMessage.BodyWordLimit, DescribeChange.MostWords);

    [Fact]
    public void Only_what_the_attempt_said_is_its_change_and_a_later_saying_replaces_an_earlier()
    {
        var state = TaskState.Fold(
        [
            new ChangeDescribed { StepId = "implement", Attempt = 1, Text = "First." },
            new ChangeDescribed { StepId = "implement", Attempt = 1, Text = "Second." },
        ]);

        Assert.Equal("Second.", state.ChangeOf("implement", 1));
        Assert.Null(state.ChangeOf("implement", 2));
        Assert.Null(state.ChangeOf("write", 1));
    }

    [Fact]
    public void The_event_is_read_back_as_it_was_written()
    {
        var said = new ChangeDescribed { StepId = "implement", Attempt = 2, Text = "One.\nTwo.", Seq = 4 };

        Assert.Equal(said, SalonJson.ParseEvent(SalonJson.SerializeEvent(said)));
    }

    [Fact]
    public void A_step_offered_the_tool_is_told_to_call_it_before_it_ends()
    {
        var step = new Step { Id = "implement", Kind = StepKind.Author, Model = "strong", WriteScope = ["src/**"] };

        var prompt = PromptBuilder.Build(step, 1, TaskState.Initial, [], tools: [DescribeChange.Tool]);

        Assert.Contains("## Saying what you changed", prompt);
        Assert.Contains("`describe_change`", prompt);
        Assert.DoesNotContain("- `describe_change`", prompt);
        Assert.DoesNotContain("describe_change", PromptBuilder.Build(step, 1, TaskState.Initial, [], tools: []));
    }
}
