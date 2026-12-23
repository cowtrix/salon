namespace Salon.Eval.Tests;

public sealed class ResumeTests : IDisposable
{
    private readonly TempFolder _repository = new();

    public void Dispose() => _repository.Dispose();

    [Fact]
    public void A_case_is_skipped_only_when_its_saved_results_hold_every_repeat_asked_for()
    {
        var run = new RunResults(_repository.Path, "run");
        foreach (var result in Made.Case("a", "pf").Concat(Made.Case("b", "ppo")))
        {
            run.Save(result);
        }

        var saved = run.Read();

        Assert.False(Results.Holds(saved, "a", Made.Source(), 3));
        Assert.True(Results.Holds(saved, "a", Made.Source(), 2));
        Assert.True(Results.Holds(saved, "b", Made.Source(commit: "later"), 3));
        Assert.False(Results.Holds(saved, "c", Made.Source(), 1));
    }

    [Fact]
    public void A_result_saved_before_efforts_were_recorded_reads_as_no_effort_and_holds_a_run_with_none()
    {
        var run = new RunResults(_repository.Path, "run");
        run.Save(Made.Result("a", 1, EvalOutcome.Pass));
        Assert.DoesNotContain("effort", File.ReadAllText(run.FilePath));

        var saved = run.Read();

        Assert.Null(Assert.Single(saved).Source.Effort);
        Assert.True(Results.Holds(saved, "a", Made.Source(), 1));
        Assert.False(Results.Holds(saved, "a", Made.Source(effort: "high"), 1));
    }

    [Fact]
    public void A_result_keeps_the_effort_it_was_saved_with()
    {
        var run = new RunResults(_repository.Path, "run");
        run.Save(Made.Result("a", 1, EvalOutcome.Pass, Made.Source(effort: "high")));

        var saved = run.Read();

        Assert.Equal("high", Assert.Single(saved).Source.Effort);
        Assert.True(Results.Holds(saved, "a", Made.Source(effort: "high"), 1));
        Assert.False(Results.Holds(saved, "a", Made.Source(), 1));
    }

    [Fact]
    public void A_repeat_saved_twice_is_one_repeat()
    {
        EvalResult[] saved = [Made.Result("a", 1, EvalOutcome.Pass), Made.Result("a", 1, EvalOutcome.Pass)];

        Assert.False(Results.Holds(saved, "a", Made.Source(), 2));
    }

    [Fact]
    public void A_blocked_result_holds_no_repeat() =>
        Assert.False(Results.Holds([.. Made.Case("a", "ppb")], "a", Made.Source(), 3));

    [Theory]
    [InlineData("other", "case", "model")]
    [InlineData("text", "other", "model")]
    [InlineData("text", "case", "other")]
    public void Results_of_another_text_case_or_model_hold_no_repeat(string text, string caseMark, string model) =>
        Assert.False(Results.Holds([.. Made.Case("a", "ppp")], "a", Made.Source(text, caseMark, model), 3));

    [Fact]
    public void What_stands_is_the_last_answer_of_each_repeat_given_as_the_last_result_was()
    {
        var old = Made.Source("old");
        EvalResult[] saved =
        [
            .. Made.Case("a", "ffff", old),
            Made.Result("a", 1, EvalOutcome.Blocked),
            Made.Result("a", 1, EvalOutcome.Pass),
            Made.Result("a", 2, EvalOutcome.OverBudget),
            Made.Result("a", 2, EvalOutcome.Blocked),
            Made.Result("a", 3, EvalOutcome.Blocked),
        ];

        Assert.Equal([EvalOutcome.Pass, EvalOutcome.OverBudget, EvalOutcome.Blocked], Results.Standing(saved).Select(r => r.Outcome));
    }
}
