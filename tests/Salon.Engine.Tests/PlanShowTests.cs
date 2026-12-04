using Salon.Cli;
using Salon.Core;

namespace Salon.Engine.Tests;

public sealed class PlanShowTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";

    private static SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        return repo;
    }

    /// <summary>Puts the plan's branch at a commit with its document as given; null deletes it.</summary>
    private static void OnBranch(SimulatedTestRepo repo, string? text) =>
        repo.MoveBranch("tst/pl-1", repo.MakeCommit("tst/pl-1", new Dictionary<string, string?> { [Document] = text }, "The document"));

    private static string[] Shown(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, PlanCheck.Show(repo.Root, "TST-PL-1", output, repo.Source));
        return output.ToString().ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
    }

    [Fact]
    public void A_plan_whose_document_reads_with_no_problems_is_shown_with_its_count_and_nothing_of_its_lines()
    {
        using var repo = Approved();

        Assert.Equal(["TST-PL-1 on tst/pl-1, landing in main: 0 of 2 steps done.", "Budget: 0 of 1000 weighted tokens used."], Shown(repo));
    }

    [Fact]
    public void A_step_line_in_the_bold_form_on_the_plans_branch_is_shown_as_an_error()
    {
        using var repo = Approved();
        OnBranch(repo, "# A plan\n\n- [x] **a** One.\n- [ ] **b** Land.\n");

        Assert.Equal(
            [
                "TST-PL-1 on tst/pl-1, landing in main: 0 of 0 steps done.",
                "Errors in TST-PL-1 on tst/pl-1:",
                "  Line 3 is a checkbox that is not a step: its label is in bold. A step is written `- [ ] [[a]] {after b; human} text`.",
                "  Line 4 is a checkbox that is not a step: its label is in bold. A step is written `- [ ] [[a]] {after b; human} text`.",
                "Budget: 0 of 1000 weighted tokens used.",
            ],
            Shown(repo));
    }

    [Fact]
    public void A_plan_whose_document_is_not_on_its_branch_says_so_in_place_of_the_count()
    {
        using var repo = Approved();
        OnBranch(repo, null);

        Assert.Equal(["TST-PL-1 on tst/pl-1, landing in main: docs/salon/plans/TST-PL-1-a-plan.md is not on tst/pl-1.", "Budget: 0 of 1000 weighted tokens used."], Shown(repo));
    }
}
