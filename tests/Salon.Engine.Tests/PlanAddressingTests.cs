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
    [InlineData("# Stub\n")]
    [InlineData("- [ ] [[a]] No gate last.\n")]
    public void A_draft_the_plans_check_would_refuse_is_given_an_address_and_renamed(string text)
    {
        _repo.Write("docs/salon/plans/ideas_plan.md", text);

        var given = PlanAddressing.Give(_repo.Root, "docs/salon/plans/ideas_plan.md", _repo.Source);

        Assert.Equal("docs/salon/plans/TST-PL-1-ideas.md", given.Document);
        Assert.Equal(["TST-PL-1-ideas.md"], Names());
        Assert.True(PlanNumberUsed());
    }

    private (int Exit, string Said) Check()
    {
        var said = new StringWriter();
        return (TestEngine.PlanCheck(_repo.Root, said, _repo.Source).Run(), said.ToString());
    }

    [Fact]
    public void The_plan_check_refuses_a_new_document_with_a_step_line_and_no_address_until_it_is_given_one()
    {
        _repo.Write("docs/salon/plans/ideas_plan.md", Steps);

        var (exit, said) = Check();

        Assert.Equal(Program.Invalid, exit);
        Assert.Contains("docs/salon/plans/ideas_plan.md has no address in its file name. Give it one: salon plan address docs/salon/plans/ideas_plan.md", said);

        PlanAddressing.Give(_repo.Root, "docs/salon/plans/ideas_plan.md", _repo.Source);

        Assert.Equal(Program.Ok, Check().Exit);
    }

    [Fact]
    public void The_plan_check_passes_an_unaddressed_document_already_on_the_main_branch()
    {
        _repo.Write("docs/salon/plans/ideas_plan.md", Steps);
        _repo.Commit("An old plan");

        Assert.Equal(Program.Ok, Check().Exit);
    }

    [Fact]
    public void The_plan_check_does_not_read_an_unaddressed_document_with_no_step_line()
    {
        _repo.Write("docs/salon/plans/notes.md", "# Notes\n\nNo steps here.\n");

        Assert.Equal(Program.Ok, Check().Exit);
    }

    [Fact]
    public void A_step_of_another_plan_may_wait_on_a_drafted_plan_by_its_address_and_a_missing_one_is_still_refused()
    {
        _repo.Write("docs/salon/plans/ideas_plan.md", "# Stub\n");
        // The address stays spent with no document under it, as a draft's does until its document is written.
        File.Delete(Plans(PlanAddressing.Give(_repo.Root, "docs/salon/plans/ideas_plan.md", _repo.Source).Document!["docs/salon/plans/".Length..]));
        _repo.Write("docs/salon/plans/TST-PL-2-waits.md", "- [ ] [[a]] {after TST-PL-1a} Waits on the draft.\n- [ ] [[b]] {after TST-PL-3; gate} Land.\n");
        var said = new StringWriter();

        TestEngine.PlanCheck(_repo.Root, said, _repo.Source).Run();

        Assert.Contains("the plan TST-PL-1 is a draft", said.ToString());
        Assert.Contains("there is no plan TST-PL-3", said.ToString());
        Assert.DoesNotContain("there is no plan TST-PL-1", said.ToString());
    }
}
