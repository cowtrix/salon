namespace Salon.Eval.Tests;

public class ComparisonTests
{
    private static Baseline Pinned(params IEnumerable<EvalResult>[] cases) => new() { Results = [.. cases.SelectMany(c => c)] };

    private static Comparison Compare(Baseline? baseline, params IEnumerable<EvalResult>[] cases) =>
        Assert.Single(Comparison.Of(baseline, cases.SelectMany(c => c)));

    [Theory]
    [InlineData("fff")]
    [InlineData("ppp")]
    public void A_difference_of_no_more_than_one_case_is_noise_however_steady_the_baseline(string last)
    {
        var baseline = Pinned(Made.Case("a", "ppp"), Made.Case("b", "ppp"), Made.Case("c", "ppp"), Made.Case("d", "fff"));

        var comparison = Compare(baseline, Made.Case("a", "ppp"), Made.Case("b", "ppp"), Made.Case("c", "ppp"), Made.Case("d", last));

        Assert.Equal(0.25, comparison.Floor!.Value, 9);
        Assert.Equal(Verdict.Noise, comparison.Verdict);
    }

    [Theory]
    [InlineData("fff", "fff", Verdict.Worse)]
    [InlineData("ppp", "fff", Verdict.Noise)]
    public void A_difference_beyond_the_floor_is_better_or_worse(string c, string d, Verdict verdict)
    {
        var baseline = Pinned(Made.Case("a", "ppp"), Made.Case("b", "ppp"), Made.Case("c", "ppp"), Made.Case("d", "ppp"));
        var now = new[] { Made.Case("a", "ppp"), Made.Case("b", "ppp"), Made.Case("c", c), Made.Case("d", d) };

        Assert.Equal(verdict, Compare(baseline, now).Verdict);
        if (verdict == Verdict.Worse)
        {
            Assert.Equal(Verdict.Better, Compare(Pinned(now), [.. baseline.Results]).Verdict);
        }
    }

    [Fact]
    public void The_floor_is_the_difference_between_the_baselines_best_and_worst_repeat()
    {
        // The repeats pass 4, 2 and 3 of the four cases.
        var baseline = Pinned(Made.Case("a", "ppp"), Made.Case("b", "ppp"), Made.Case("c", "pfp"), Made.Case("d", "pff"));

        var comparison = Compare(baseline, Made.Case("a", "ppp"), Made.Case("b", "fff"), Made.Case("c", "fff"), Made.Case("d", "fff"));

        Assert.Equal(0.5, comparison.Floor!.Value, 9);
        Assert.Equal(0.75, comparison.PinnedRate!.Value, 9);
        Assert.Equal(0.25, comparison.Rate!.Value, 9);
        Assert.Equal(Verdict.Noise, comparison.Verdict);
    }

    [Fact]
    public void A_blocked_result_counts_neither_way()
    {
        var baseline = Pinned(Made.Case("a", "pbpp"), Made.Case("b", "ppp"));

        var comparison = Compare(baseline, Made.Case("a", "pbb"), Made.Case("b", "bpb"));

        Assert.Equal((1.0, 1.0), (comparison.PinnedRate, comparison.Rate));
        Assert.Equal(0.5, comparison.Floor!.Value, 9);
        Assert.Equal(Verdict.Noise, comparison.Verdict);
        Assert.Equal(new Tally(1, 0, 0, 2), comparison.Cases[0].Now);
    }

    [Fact]
    public void A_case_with_only_blocked_results_is_left_out_and_named()
    {
        var baseline = Pinned(Made.Case("a", "ppp"), Made.Case("b", "ppp"));

        var comparison = Compare(baseline, Made.Case("a", "ppp"), Made.Case("b", "bbb"));

        Assert.Equal(["b"], comparison.Unanswered);
        Assert.Equal(["a"], comparison.Cases.Select(c => c.Case));
        Assert.Equal(1.0, comparison.Rate);
    }

    [Fact]
    public void Over_budget_lowers_the_rate()
    {
        var comparison = Compare(Pinned(Made.Case("a", "ppp")), Made.Case("a", "ooo"));

        Assert.Equal(0.0, comparison.Rate);
        Assert.Equal(Verdict.Noise, comparison.Verdict);
        Assert.Equal(3, comparison.Cases[0].Now.OverBudget);
    }

    [Fact]
    public void Only_the_same_case_in_both_is_compared()
    {
        var baseline = Pinned(Made.Case("a", "ppp"), Made.Case("changed", "ppp"), Made.Case("gone", "ppp"));

        var comparison = Compare(baseline, Made.Case("a", "ppp", Made.Source("another text")),
            Made.Case("changed", "fff", Made.Source(caseMark: "another")), Made.Case("new", "fff"));

        Assert.Equal(["a"], comparison.Cases.Select(c => c.Case));
        Assert.Equal(["changed"], comparison.Changed);
        Assert.Equal(["gone"], comparison.NotRun);
        Assert.Equal(["new"], comparison.NotPinned);
    }

    [Fact]
    public void Each_model_is_compared_with_its_own_baseline()
    {
        var other = Made.Source(model: "other");

        var comparisons = Comparison.Of(Pinned(Made.Case("a", "ppp")), Made.Case("a", "ppp").Concat(Made.Case("a", "fff", other)));

        Assert.Equal([("model", Verdict.Noise), ("other", Verdict.NothingToCompare)], comparisons.Select(c => (c.Model, c.Verdict)));
        Assert.Null(comparisons[1].Floor);
    }

    [Fact]
    public void A_run_at_an_effort_is_not_set_beside_a_baseline_of_none()
    {
        var comparison = Assert.Single(Comparison.Of(Pinned(Made.Case("a", "ppp")), Made.Case("a", "ppp", Made.Source(effort: "high"))));

        Assert.Equal("high", comparison.Effort);
        Assert.Equal(Verdict.NothingToCompare, comparison.Verdict);
        Assert.Empty(comparison.Cases);
        Assert.Equal(["a"], comparison.NotPinned);
    }

    [Fact]
    public void With_no_baseline_there_is_nothing_to_compare() =>
        Assert.Equal(Verdict.NothingToCompare, Compare(null, Made.Case("a", "ppp")).Verdict);
}
