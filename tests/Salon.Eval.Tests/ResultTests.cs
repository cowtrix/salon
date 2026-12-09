namespace Salon.Eval.Tests;

public class ResultTests
{
    [Theory]
    [InlineData(true, 100, EvalOutcome.Pass)]
    [InlineData(true, 101, EvalOutcome.OverBudget)]
    [InlineData(false, 1, EvalOutcome.Fail)]
    [InlineData(false, 101, EvalOutcome.Fail)]
    [InlineData(null, 1, EvalOutcome.Blocked)]
    [InlineData(null, 101, EvalOutcome.Blocked)]
    public void A_result_is_one_of_four_by_the_answer_and_what_it_cost(bool? right, long tokens, EvalOutcome outcome) =>
        Assert.Equal(outcome, Outcomes.Of(right, tokens, limit: 100));

    [Fact]
    public void Over_budget_is_an_answer_that_did_not_pass_and_blocked_is_left_out_of_a_pass_rate()
    {
        var tally = Tally.Of(Made.Case("a", "pofbb"));

        Assert.Equal(new Tally(1, 1, 1, 2), tally);
        Assert.Equal(1.0 / 3, tally.PassRate!.Value, 9);
        Assert.Null(Tally.Of(Made.Case("a", "bb")).PassRate);
    }

    [Fact]
    public void A_mark_is_a_shortened_sha_256_that_line_endings_do_not_change()
    {
        Assert.Equal("BA7816BF8F01CFEA", Marks.Of("abc"));
        Assert.Equal(Marks.Of("a\nb"), Marks.Of("a\r\nb"));
        Assert.NotEqual(Marks.Of("a\nb"), Marks.Of("a\nc"));
    }

    [Fact]
    public void A_texts_mark_does_not_change_with_the_working_folders_it_names()
    {
        static string Mark(string worktree) => Marks.OfText(
            $"Write in {worktree}\\src, as {worktree.Replace('\\', '/')}/docs says. Keep notes in {worktree}-scratch.",
            new Dictionary<string, string> { [worktree] = "{worktree}", [worktree + "-scratch"] = "{scratch}" });

        Assert.Equal(Mark(@"C:\temp\one"), Mark(@"C:\temp\another-9f"));
        Assert.Equal(Marks.Of("Write in {worktree}\\src, as {worktree}/docs says. Keep notes in {scratch}."), Mark(@"C:\temp\one"));
    }
}
