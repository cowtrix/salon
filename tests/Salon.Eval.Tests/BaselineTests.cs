using System.Text.Json;

namespace Salon.Eval.Tests;

public sealed class BaselineTests : IDisposable
{
    private readonly TempFolder _repository = new();

    public void Dispose() => _repository.Dispose();

    private string BaselineFile => Path.Combine(_repository.Path, "evals", "baseline.json");

    [Fact]
    public void Pinned_results_are_written_to_evals_baseline_json_and_read_back()
    {
        Assert.Null(Baseline.Read(_repository.Path));

        var pinned = Baseline.Pin(_repository.Path, Made.Case("a", "pof"));

        Assert.True(File.Exists(BaselineFile));
        Assert.Equal(pinned.Results, Baseline.Read(_repository.Path)!.Results);
    }

    [Theory]
    [InlineData("pp")]
    [InlineData("ppb")]
    public void Pinning_is_refused_where_a_case_has_fewer_than_three_answered_repeats(string outcomes)
    {
        var refused = Assert.Throws<InvalidOperationException>(
            () => Baseline.Pin(_repository.Path, Made.Case("a", "ppp").Concat(Made.Case("b", outcomes))));

        Assert.Contains("b on model has 2", refused.Message);
        Assert.False(File.Exists(BaselineFile));
    }

    [Theory]
    [InlineData("high", "b on model at high has 2")]
    [InlineData(null, "b on model has 2")]
    public void A_refused_pin_names_the_effort_that_is_short_where_one_is_set(string? effort, string expected)
    {
        var refused = Assert.Throws<InvalidOperationException>(
            () => Baseline.Pin(_repository.Path, Made.Case("b", "pp", Made.Source(effort: effort))));

        Assert.Contains(expected, refused.Message);
    }

    [Fact]
    public void A_run_with_no_results_pins_nothing() =>
        Assert.Throws<InvalidOperationException>(() => Baseline.Pin(_repository.Path, []));

    [Fact]
    public void Pinning_replaces_the_cases_of_the_run_and_keeps_the_others()
    {
        Baseline.Pin(_repository.Path, Made.Case("a", "pppp").Concat(Made.Case("b", "ppp")));

        var pinned = Baseline.Pin(_repository.Path, Made.Case("a", "fff").Concat(Made.Case("a", "ppp", Made.Source(model: "other"))));

        Assert.Equal(new Tally(0, 0, 3, 0), Tally.Of(pinned.Results.Where(r => r.Case == "a" && r.Source.Model == "model")));
        Assert.Equal(3, pinned.Results.Count(r => r.Source.Model == "other"));
        Assert.Equal(3, pinned.Results.Count(r => r.Case == "b"));
    }

    [Fact]
    public void A_baseline_file_holding_a_case_with_too_few_repeats_is_not_used()
    {
        Baseline.Pin(_repository.Path, Made.Case("a", "ppp"));
        File.WriteAllText(BaselineFile, File.ReadAllText(BaselineFile).Replace("\"pass\"", "\"blocked\""));

        Assert.Throws<JsonException>(() => Baseline.Read(_repository.Path));
    }
}
