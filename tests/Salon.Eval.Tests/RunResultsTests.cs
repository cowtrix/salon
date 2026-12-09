namespace Salon.Eval.Tests;

public sealed class RunResultsTests : IDisposable
{
    private readonly TempFolder _repository = new();

    public void Dispose() => _repository.Dispose();

    private RunResults Run => new(_repository.Path, "20261205-1200");

    [Fact]
    public void Each_result_is_on_disk_under_evals_results_as_soon_as_it_is_saved()
    {
        Assert.Empty(Run.Read());

        Run.Save(Made.Result("a", 1, EvalOutcome.Pass));

        var file = Path.Combine(_repository.Path, "evals", "results", "20261205-1200.jsonl");
        Assert.Single(File.ReadAllLines(file));
        Run.Save(Made.Result("a", 2, EvalOutcome.OverBudget));
        Assert.Equal(2, File.ReadAllLines(file).Length);
    }

    [Fact]
    public void A_record_keeps_what_gave_the_result()
    {
        var saved = Made.Result("owner/brief", 1, EvalOutcome.OverBudget, new EvalSource
        {
            Commit = "60a9968",
            Changed = true,
            TextMark = Marks.Of("text"),
            CaseMark = Marks.Of("case"),
            Model = "claude-sonnet-5-5",
            Provider = "claude-code",
        }) with { Detail = "two\nlines" };

        Run.Save(saved);

        Assert.Equal(saved, Assert.Single(Run.Read()));
        var line = File.ReadAllText(Run.FilePath);
        foreach (var written in new[] { "\"over budget\"", "\"commit\":\"60a9968\"", "\"changed\":true", "\"textMark\"", "\"caseMark\"", "\"model\"", "\"provider\"" })
        {
            Assert.Contains(written, line);
        }
    }

    [Fact]
    public void A_line_cut_off_as_it_was_written_loses_no_other_result()
    {
        Run.Save(Made.Result("a", 1, EvalOutcome.Pass));
        File.AppendAllText(Run.FilePath, "{\"case\":\"a\",\"rep");

        Assert.Single(Run.Read());
        Run.Save(Made.Result("a", 2, EvalOutcome.Fail));

        Assert.Equal([1, 2], Run.Read().Select(r => r.Repeat));
    }

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    public void A_runs_name_cannot_lead_out_of_the_results_folder(string run) =>
        Assert.Throws<ArgumentException>(() => new RunResults(_repository.Path, run));
}
