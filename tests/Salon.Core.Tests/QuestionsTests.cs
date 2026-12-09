using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class QuestionsTests
{
    private static string Options(int count) =>
        JsonSerializer.Serialize(Enumerable.Range(1, count).Select(i => new { label = $"Option {i}", leadsTo = "somewhere", costToUndo = "little" }));

    private static readonly Workflow Planning = new() { Id = Plans.Workflow, Steps = [] };

    [Fact]
    public void Only_the_author_of_a_planning_task_is_offered_questions()
    {
        var author = new Step { Id = "plan", Kind = StepKind.Author };
        var review = new Step { Id = "review", Kind = StepKind.Verify };

        Assert.True(Questions.OfferedTo(author, Planning));
        Assert.False(Questions.OfferedTo(review, Planning));
        Assert.False(Questions.OfferedTo(author, Planning with { Id = "docs" }));
    }

    [Fact]
    public void A_right_to_ask_offers_both_tools_after_the_others_and_only_to_an_author()
    {
        var author = new Step { Id = "plan", Kind = StepKind.Author, WriteScope = ["docs/salon/plans/**"] };

        var tools = Rights.ToolsOf(new SalonConfig(), author, checks: false, naming: false, asking: true);

        Assert.Equal([DeleteFiles.Tool, CannotDo.Tool, DescribeChange.Tool, PlanNotes.Tool, Questions.Ask, Questions.Choose, ReportFriction.Tool], tools);
        Assert.DoesNotContain(Questions.Ask, Rights.ToolsOf(new SalonConfig(), author, checks: false, naming: false));
        Assert.Contains(Rights.All, r => r.Name == Rights.Question);
    }

    [Theory]
    [InlineData("", "", "Step c", "Give the question")]
    [InlineData("Why?", "", "", "what the question blocks")]
    [InlineData("Why?\u0007", "", "Step c", "control character")]
    public void A_question_without_its_parts_is_refused(string question, string background, string blocks, string said)
    {
        Assert.Contains(said, Questions.AskRefusal(question, background, blocks), StringComparison.Ordinal);
    }

    [Fact]
    public void A_question_whose_background_is_too_long_is_refused_and_one_with_none_is_taken()
    {
        Assert.Contains("at most 2000", Questions.AskRefusal("Why?", new string('x', Questions.Longest + 1), "Step c"), StringComparison.Ordinal);
        Assert.Null(Questions.AskRefusal("Why?", "", "Step c"));
    }

    [Fact]
    public void A_forks_options_are_lettered_in_order_and_trimmed()
    {
        var given = """[{"label":" One ","leadsTo":"here","costToUndo":"little"},{"label":"Two","leadsTo":"there","costToUndo":"much"}]""";

        var (options, refusal) = Questions.Fork("Which", given, "a", "It is smaller.", "", meanwhile: true);

        Assert.Null(refusal);
        Assert.Equal([new ForkOption("a", "One", "here", "little"), new ForkOption("b", "Two", "there", "much")], options);
    }

    [Theory]
    [InlineData(1, "Give 2 to 6 options")]
    [InlineData(7, "Give 2 to 6 options")]
    public void A_fork_with_too_few_or_too_many_options_is_refused(int count, string said)
    {
        Assert.Contains(said, Questions.Fork("Which", Options(count), null, "", "", false).Refusal, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", null, "", false, "Give the fork")]
    [InlineData("Which", "z", "why", false, "'z' is not an option")]
    [InlineData("Which", "a", "", false, "Say why the elevated option")]
    [InlineData("Which", null, "a reason", false, "no option is elevated")]
    [InlineData("Which", null, "", true, "only on an elevated option")]
    public void A_fork_whose_elevation_does_not_hold_together_is_refused(string fork, string? elevated, string why, bool meanwhile, string said)
    {
        Assert.Contains(said, Questions.Fork(fork, Options(2), elevated, why, "", meanwhile).Refusal, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{}", "as an array")]
    [InlineData("[1, 2]", "as an array")]
    [InlineData("""[{"label":"One","leadsTo":"here"},{"label":"Two","leadsTo":"there","costToUndo":"much"}]""", "Option a needs")]
    [InlineData("""[{"label":"One","leadsTo":"here","costToUndo":"x"},{"label":"one","leadsTo":"there","costToUndo":"much"}]""", "same label")]
    public void Options_that_are_not_well_formed_are_refused(string given, string said)
    {
        Assert.Contains(said, Questions.Fork("Which", given, null, "", "", false).Refusal, StringComparison.Ordinal);
    }

    [Fact]
    public void A_fork_with_no_option_elevated_is_taken()
    {
        Assert.NotNull(Questions.Fork("Which", Options(3), null, "", "I wrote option 2.", false).Options);
    }

    [Fact]
    public void Questions_put_are_folded_in_order_and_kept_through_a_log_read_again()
    {
        TaskEvent[] events =
        [
            new QuestionAsked { Seq = 4, StepId = "plan", Attempt = 1, Question = "Why?", Blocks = "Step c" },
            new ChoicesOffered { Seq = 7, StepId = "plan", Attempt = 1, Fork = "Which", Options = [new ForkOption("a", "One", "here", "little")], Elevated = "a", Why = "smaller" },
        ];
        var read = events.Select(e => JsonSerializer.Deserialize<TaskEvent>(JsonSerializer.Serialize(e)))!;

        var state = TaskState.Fold(read!);

        Assert.Equal([4L, 7L], state.Questions.Select(q => q.Seq));
        var offered = Assert.IsType<ChoicesOffered>(state.Questions[1]);
        Assert.Equal("One", offered.Options[0].Label);
        Assert.Equal("a", offered.Elevated);
    }
}
