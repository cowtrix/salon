using Salon.Cli;
using Salon.Core;

namespace Salon.Engine.Tests;

public sealed class PlanAddressingTests : IDisposable
{
    private const string Steps = "# Ideas\n\n- [x] [[f2a]] Built long ago.\n- [ ] [[f2c]] {after f2a} Next.\n  - [x] [[f2c.1]] A part.\n  - [ ] [[f2c.2]] Another.\n- [ ] [[f2d]] {after f2c; gate} Land.\n";

    private readonly SimulatedTestRepo _repo = new();

    public void Dispose() => _repo.Dispose();

    private string Plans(string name) => Path.Combine(_repo.Root, "docs", "salon", "plans", name);

    private string[] Names() => [.. Directory.EnumerateFiles(Path.Combine(_repo.Root, "docs", "salon", "plans")).Select(Path.GetFileName).Order(StringComparer.Ordinal)!];

    private bool PlanNumberUsed() =>
        File.Exists(Path.Combine(_repo.Root, Catalogue.RelativePath)) && File.ReadAllText(Path.Combine(_repo.Root, Catalogue.RelativePath)).Contains("\"PL\"", StringComparison.Ordinal);

    [Fact]
    public void A_plan_written_without_an_address_is_given_the_next_and_renamed_after_it()
    {
        _repo.Write("docs/salon/plans/TST-PL-3-earlier.md", "- [ ] [[a]] {gate} Land.\n");
        _repo.Write("docs/salon/plans/ideation_and_suggestions_plan.md", Steps);
        var said = new StringWriter();

        Assert.Equal(Program.Ok, TestEngine.PlanCheck(Path.Combine(_repo.Root, "docs"), said, _repo.Source).GiveAddress("salon/plans/ideation_and_suggestions_plan.md"));

        Assert.Equal("TST-PL-4 given to docs/salon/plans/TST-PL-4-ideation-and-suggestions.md.", said.ToString().Trim());
        Assert.Equal(["TST-PL-3-earlier.md", "TST-PL-4-ideation-and-suggestions.md"], Names());
        Assert.Equal(Steps, File.ReadAllText(Plans("TST-PL-4-ideation-and-suggestions.md")));
        Assert.Contains("\"PL\": 5", File.ReadAllText(Path.Combine(_repo.Root, Catalogue.RelativePath)));
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(_repo.Root, new StringWriter(), _repo.Source).Run());
    }

    [Theory]
    [InlineData("plan.md", "TST-PL-1-plan.md")]
    [InlineData("__.md", "TST-PL-1.md")]
    [InlineData("Look Plan.md", "TST-PL-1-look.md")]
    [InlineData("a-b.md", "TST-PL-1-a-b.md")]
    public void A_documents_name_is_kept_in_small_words_without_plan_at_its_end(string name, string renamed)
    {
        _repo.Write($"docs/salon/plans/{name}", Steps);

        Assert.Equal($"docs/salon/plans/{renamed}", PlanAddressing.Give(_repo.Root, $"docs/salon/plans/{name}", _repo.Source).Document);
        Assert.Equal([renamed], Names());
    }

    [Theory]
    [InlineData("docs/salon/plans/TST-PL-2-had.md", "TST-PL-2-had.md has an address already: TST-PL-2.")]
    [InlineData("docs/salon/plans/OTH-PL-1-theirs.md", "OTH-PL-1-theirs.md has an address already: OTH-PL-1.")]
    [InlineData("docs/salon/plans/done/old_plan.md", "is not a plan's document")]
    [InlineData("docs/salon/concepts/idea.md", "is not a plan's document")]
    [InlineData("docs/salon/plans/notes.txt", "is not a plan's document")]
    [InlineData("docs/salon/plans/missing.md", "is not a plan's document")]
    public void A_document_that_has_an_address_or_is_not_a_plans_is_given_none(string path, string said)
    {
        foreach (var file in new[] { "docs/salon/plans/TST-PL-2-had.md", "docs/salon/plans/OTH-PL-1-theirs.md","docs/salon/plans/done/old_plan.md", "docs/salon/concepts/idea.md", "docs/salon/plans/notes.txt" })
        {
            _repo.Write(file, Steps);
        }

        var given = PlanAddressing.Give(_repo.Root, path, _repo.Source);

        Assert.Null(given.Plan);
        Assert.Contains(said, Assert.Single(given.Refusals));
        Assert.False(PlanNumberUsed());
    }

    [Theory]
    [InlineData("- [ ] [[f2c.]] Not salon's form.\n- [ ] [[b]] {gate} Land.\n", "which is not a step's")]
    [InlineData("- [ ] [[a]] No gate last.\n", "must be a gate")]
    [InlineData("- [ ] [[a]] {after TST-PL-9b} Another plan's.\n- [ ] [[b]] {gate} Land.\n", "there is no plan TST-PL-9")]
    [InlineData("- [x] [[a]] {by TST-TK-1} Built.\n- [ ] [[b]] {by TST-TK-1; gate} Land.\n", "is not ticked")]
    public void A_document_the_plans_check_would_refuse_is_given_no_address_and_told_why(string text, string said)
    {
        _repo.Write("docs/salon/plans/ideas_plan.md", text);
        var output = new StringWriter();

        Assert.Equal(Program.Invalid, TestEngine.PlanCheck(_repo.Root, output, _repo.Source).GiveAddress("docs/salon/plans/ideas_plan.md"));

        Assert.Contains(said, output.ToString());
        Assert.Equal(["ideas_plan.md"], Names());
        Assert.False(PlanNumberUsed());
    }
}
