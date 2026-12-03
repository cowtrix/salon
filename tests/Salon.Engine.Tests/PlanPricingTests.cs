using Salon.Cli;
using Salon.Core;

namespace Salon.Engine.Tests;

public class PlanPricingTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Steps = "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private static readonly Address One = new("TST", "PL", 1);

    private static SimulatedTestRepo Written(string text)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        Commit(repo, Document, text);
        return repo;
    }

    private static void Commit(SimulatedTestRepo repo, string path, string text)
    {
        repo.Write(path, text);
        repo.CommitPath(path, "Write " + path);
    }

    private static string Summary(long tokens, string workflow = "reviewed", string? steps = null) =>
        $"---\ntask: t\nworkflow: {workflow}\n{(steps is null ? "" : $"steps: {steps}\n")}ended: 2026-12-01T10:00:00Z\ntokens: {tokens}\n---\n\n# Task t\n";

    private static string SummaryOf(string id) => $"docs/salon/tasks/{id}/summary.md";

    /// <summary>Four past reviewed tasks, of 100 to 400 tokens: a step with no size is 200, and the owner's share 34.</summary>
    private static SimulatedTestRepo WithPast(string text)
    {
        var repo = Written(text);
        foreach (var tokens in new[] { 100, 200, 300, 400 })
        {
            Commit(repo, SummaryOf($"t{tokens}"), Summary(tokens));
        }

        return repo;
    }

    private static PlanState State(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State();

    private static string Approve(SimulatedTestRepo repo, params string[] flags)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, PlanCheck.Approve(repo.Root, "TST-PL-1", flags, output, repo.Source));
        return output.ToString().ReplaceLineEndings("\n");
    }

    private static string Check(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, PlanCheck.Run(repo.Root, output, repo.Source));
        return output.ToString().ReplaceLineEndings("\n");
    }

    [Fact]
    public void A_plan_given_no_budget_and_naming_none_is_approved_with_the_one_worked_out_which_is_said()
    {
        using var repo = WithPast("Territory: src/**\n\n" + Steps);

        var said = Approve(repo);

        Assert.Equal(234, State(repo).Budget);
        Assert.Contains("TST-PL-1 approved: 2 steps, 234 tokens", said);
        Assert.Contains("The budget is the one worked out from the steps:\n  Small step: 100 tokens, which a quarter of 4 past `reviewed` tasks used or less.\n", said);
        Assert.Contains("  Budget: 234 tokens.\n", said);
    }

    [Theory]
    [InlineData("", "70", 70, "The budget is the one given at the approval.")]
    [InlineData("Budget: 900\n", "70", 70, "The budget is the one given at the approval.")]
    [InlineData("Budget: 900\n", null, 900, "The budget is the one the document's `Budget:` line names.")]
    public void A_budget_given_or_named_is_used_in_place_of_the_worked_out_one_which_is_said_beside_it(string line, string? given, long used, string whose)
    {
        using var repo = WithPast("Territory: src/**\n" + line + "\n" + Steps);

        var said = Approve(repo, given is null ? [] : ["--budget", given]);

        Assert.Equal(used, State(repo).Budget);
        Assert.Contains($"{used} tokens, on branch", said);
        Assert.Contains(whose, said);
        Assert.Contains("  Budget: 234 tokens.\n", said);
    }

    [Fact]
    public void A_budget_named_where_none_can_be_worked_out_is_used_and_why_there_is_none_is_said()
    {
        using var repo = Written("Territory: src/**\nBudget: 900\n\n" + Steps);

        var said = Approve(repo);

        Assert.Equal(900, State(repo).Budget);
        Assert.Contains("  No budget is worked out. There is no figure for unmarked steps", said);
    }

    [Fact]
    public void A_plan_with_none_of_the_three_budgets_is_refused_saying_why_none_was_worked_out_and_how_to_give_one()
    {
        using var repo = Written("Territory: src/**\n\n" + Steps);

        var refused = Assert.Throws<SalonSetupException>(() => Approve(repo)).Message;

        Assert.Contains("TST-PL-1 has no budget", refused);
        Assert.Contains("No budget is worked out. There is no figure for unmarked steps", refused);
        Assert.Contains("--budget <tokens>", refused);
        Assert.Contains("`Budget: 2,000,000`", refused);
        Assert.False(State(repo).Approved);
    }

    [Fact]
    public void The_past_tasks_are_those_whose_committed_summaries_give_what_is_needed()
    {
        using var repo = WithPast("Territory: src/**\n\n" + Steps);
        Commit(repo, SummaryOf("built"), Summary(500, "fix", "TST-PL-9a, TST-PL-9b.1"));
        Commit(repo, SummaryOf("no-head"), "# Task\n\ntokens: 5\n");
        Commit(repo, SummaryOf("no-tokens"), "---\nworkflow: reviewed\nended: 2026-12-01T10:00:00Z\n---\n");
        Commit(repo, SummaryOf("no-end"), "---\nworkflow: reviewed\nended: \ntokens: 5\n---\n");
        Commit(repo, SummaryOf("bad-step"), Summary(5, steps: "nonsense"));
        repo.Write(SummaryOf("not-committed"), Summary(5));

        var past = PlanPricing.Read(repo.Root, repo.Source).Past;

        Assert.Equal([500, 100, 200, 300, 400], past.Select(t => t.Tokens));
        Assert.Equal(["TST-PL-9a", "TST-PL-9b.1"], past[0].Steps.Select(s => s.ToString()));
        Assert.Equal(("fix", new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero)), (past[0].Workflow, past[0].Ended));
    }

    [Fact]
    public void A_finished_plan_moved_to_done_still_says_what_size_its_tasks_steps_were()
    {
        using var repo = Written("Territory: src/**\n\n- [ ] [[a]] {small} One.\n- [ ] [[b]] {after a; gate} Land.\n");
        var letters = Enumerable.Range(1, PlanBudget.SizedTasksWeighed).Select(StepLetters.At).ToList();
        Commit(repo, "docs/salon/plans/done/TST-PL-2-finished.md", string.Concat(letters.Select(l => $"- [x] [[{l}]] {{small}} Done.\n")));
        foreach (var letter in letters)
        {
            Commit(repo, SummaryOf($"t-{letter}"), Summary(800, "fix", $"TST-PL-2{letter}"));
        }

        var said = Approve(repo);

        // 800 and a quarter more, and a sixth of that for the owner.
        Assert.Equal(1167, State(repo).Budget);
        Assert.Contains("Small step: 1,000 tokens, a quarter more than what three quarters of the last 10 tasks", said);
    }

    [Fact]
    public void The_check_says_the_worked_out_budget_of_each_plan_not_approved()
    {
        using var repo = WithPast("Territory: src/**\n\n" + Steps);
        Commit(repo, "docs/salon/plans/TST-PL-2-another.md", "Territory: src/**\n\n" + Steps);

        var before = Check(repo);
        Approve(repo);
        var after = Check(repo);

        Assert.Contains("TST-PL-1, budget worked out from its steps:\n  Small step:", before);
        Assert.Contains("TST-PL-2, budget worked out from its steps:\n", before);
        Assert.Contains("  Budget: 234 tokens.\n", before);
        Assert.DoesNotContain("TST-PL-1, budget", after);
        Assert.Contains("TST-PL-2, budget worked out from its steps:\n", after);
    }

    [Fact]
    public void The_check_says_why_no_budget_is_worked_out_and_counts_it_as_no_problem()
    {
        using var repo = Written("Territory: src/**\n\n" + Steps);

        var said = Check(repo);

        Assert.Contains("  No budget is worked out. There is no figure for unmarked steps", said);
        Assert.Contains("1 plan read, nothing refused.", said);
    }
}
