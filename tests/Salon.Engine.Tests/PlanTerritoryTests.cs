using Salon.Cli;
using Salon.Core;

namespace Salon.Engine.Tests;

public class PlanTerritoryTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Steps = "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private static readonly Address One = new("TST", "PL", 1);

    private static SimulatedTestRepo Written(string text)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
        return repo;
    }

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static PlanState State(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State();

    [Fact]
    public void A_plans_document_names_its_territory_and_may_name_its_budget()
    {
        var plan = Plans.Read(One, "# A plan\r\n\r\nTerritory: src/**, `tests/**` ,docs/a b/**.\r\nbudget: 2,000,000 tokens.\r\n\r\n" + Steps);

        Assert.Equal(["src/**", "tests/**", "docs/a b/**"], plan.Territory);
        Assert.Equal(["src/**"], Plans.Read(One, "- [ ] [[a]] One.\nTerritory: src/**\n- [ ] [[b]] {gate} Land.\n").Territory);
        Assert.Equal(["docs/**", "src/x"], PlanChanges.Paths("`docs/**`, src/x"));
        Assert.Equal(2_000_000, plan.Budget);
        Assert.Empty(plan.Problems);
        Assert.Equal(2, plan.Steps.Count);

        var none = Plans.Read(One, "# A plan\n\n  Territory: src/**\n```\nTerritory: src/**\nBudget: 5\n```\nThe Territory: src/**\n" + Steps);
        Assert.Null(none.Territory);
        Assert.Null(none.Budget);
        Assert.Empty(none.Problems);
    }

    [Theory]
    [InlineData("Territory: src/**\nTerritory: tests/**\n", "Line 2 gives the plan's territory a second time.")]
    [InlineData("Territory: , \n", "Line 1 gives a territory with no path in it.")]
    [InlineData("Budget: 5\nBudget: 6\n", "Line 2 gives the plan's budget a second time.")]
    [InlineData("Budget: plenty\n", "Line 1 gives a budget that is not a number of weighted tokens.")]
    [InlineData("Budget: 0\n", "Line 1 gives a budget that is not a number of weighted tokens.")]
    [InlineData("Icon: 🧭\nIcon: 🔧\n", "Line 2 gives the plan's icon a second time.")]
    [InlineData("Icon: compass\n", "Line 1 gives an icon that is not one emoji.")]
    [InlineData("Icon: 🧭🔧\n", "Line 1 gives an icon that is not one emoji.")]
    public void A_territory_budget_or_icon_written_twice_or_wrongly_is_a_problem_of_the_plan(string lines, string message)
    {
        var plan = Plans.Read(One, lines + Steps);

        var problem = Assert.Single(Plans.Check(plan));
        Assert.Equal(PlanProblemCode.BadAsking, problem.Code);
        Assert.Contains(message, problem.Message);
    }

    [Fact]
    public void The_territory_line_of_a_document_is_written_again_and_a_document_without_one_is_left()
    {
        Assert.Equal(
            "# A\r\n```\nTerritory: no\n```\nTerritory: docs/**, src/**\r\nTerritory: later\n",
            Plans.WithTerritory("# A\r\n```\nTerritory: no\n```\nTerritory: src/**\r\nTerritory: later\n", ["docs/**", "src/**"]));
        Assert.Equal("# A\n" + Steps, Plans.WithTerritory("# A\n" + Steps, ["src/**"]));
    }

    [Fact]
    public void A_plan_is_approved_with_the_territory_its_document_names()
    {
        using var repo = Written("# A plan\n\nTerritory: src/**, tests/**\nBudget: 300,000\n\n" + Steps);
        var output = new StringWriter();

        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Approve("TST-PL-1", []));

        Assert.Contains("TST-PL-1 approved: 2 steps, 300000 weighted tokens, on branch tst/pl-1 from main.", output.ToString());
        Assert.Contains("Its tasks may write: src/**, tests/**", output.ToString());
        repo.Write(Document, "# A plan\n\n" + Steps);
        var said = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, said, repo.Source).Run());
        Assert.DoesNotContain("names no territory", said.ToString());
        Assert.Equal(["src/**", "tests/**"], State(repo).Territory);
        Assert.Equal(300_000, State(repo).Budget);
    }

    [Fact]
    public void The_check_and_the_approval_say_what_runs_side_by_side_with_a_running_plan_as_its_branch_has_it()
    {
        using var repo = Written("Territory: src/**\nBudget: 5\n\n- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");
        const string Second = "docs/salon/plans/TST-PL-2-another.md";
        repo.Write(Second, "Territory: src/**\nBudget: 5\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {gate} Land.\n");
        repo.CommitPath(Second, "Another plan");
        TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).Approve("TST-PL-1", []);
        // The checkout's copy of the running plan says otherwise than its branch, which is what is read.
        repo.Write(Document, "Territory: src/**\nBudget: 5\n\n- [x] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");
        var said = new StringWriter();

        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, said, repo.Source).Run());

        Assert.Contains($"TST-PL-2, side by side:{Environment.NewLine}  a: b, TST-PL-1a{Environment.NewLine}  b: a, TST-PL-1a", said.ToString());
        Assert.DoesNotContain("TST-PL-1, side by side", said.ToString());

        var approved = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, approved, repo.Source).Approve("TST-PL-2", []));
        Assert.Contains($"TST-PL-2, side by side:{Environment.NewLine}  a: b, TST-PL-1a", approved.ToString());

        Source(repo).DeleteBranch("tst/pl-1", Source(repo).ResolveBranch("tst/pl-1"));
        repo.Write("docs/salon/plans/TST-PL-3-third.md", "- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");
        said = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, said, repo.Source).Run());
        Assert.Contains("TST-PL-1 is left out of what runs side by side", said.ToString());
        Assert.Contains($"TST-PL-3, side by side:{Environment.NewLine}  a: TST-PL-2a, TST-PL-2b", said.ToString());
    }

    [Fact]
    public void A_plan_whose_document_names_no_territory_or_no_budget_is_not_approved()
    {
        using var none = Written("# A plan\n\n" + Steps);
        Assert.Contains("TST-PL-1 names no territory", Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(none.Root, new StringWriter(), none.Source).Approve("TST-PL-1", ["--budget", "70"])).Message);
        Assert.False(State(none).Approved);
        Assert.False(Source(none).BranchExists("tst/pl-1"));

        var said = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(none.Root, said, none.Source).Run());
        Assert.Contains("TST-PL-1 names no territory, and cannot be approved until", said.ToString());
        Assert.Contains("1 plan read, nothing refused.", said.ToString());

        using var unpriced = Written("Territory: src/**\n\n" + Steps);
        Assert.Contains("TST-PL-1 has no budget", Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(unpriced.Root, new StringWriter(), unpriced.Source).Approve("TST-PL-1", [])).Message);
        Assert.False(State(unpriced).Approved);
        said = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(unpriced.Root, said, unpriced.Source).Run());
        Assert.DoesNotContain("names no territory", said.ToString());

        using var twice = Written("Territory: src/**\nTerritory: tests/**\nBudget: 5\n\n" + Steps);
        Assert.Contains("gives the plan's territory a second time", Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(twice.Root, new StringWriter(), twice.Source).Approve("TST-PL-1", [])).Message);
        Assert.False(State(twice).Approved);
        said = new StringWriter();
        Assert.Equal(Program.Invalid, TestEngine.PlanCheck(twice.Root, said, twice.Source).Run());
        Assert.Contains("1 plan read, 1 refused.", said.ToString());

        using var guarded = Written("Territory: docs/salon/salon.json\nBudget: 5\n\n" + Steps);
        Assert.Contains("is not approved", Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(guarded.Root, new StringWriter(), guarded.Source).Approve("TST-PL-1", [])).Message);
        Assert.False(State(guarded).Approved);
    }

    [Fact]
    public void The_territory_granted_is_the_committed_documents_and_not_one_only_on_disk()
    {
        using var repo = Written("Territory: src/**\nBudget: 5\n\n" + Steps);
        repo.Write(Document, "Territory: src/**, docs/**\nBudget: 5\n\n" + Steps);

        Assert.Contains("has changes that are not committed", Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).Approve("TST-PL-1", [])).Message);
        Assert.False(State(repo).Approved);
    }

    [Fact]
    public void A_territory_given_with_the_approval_is_refused_and_said_to_be_the_documents()
    {
        using var repo = Written("Territory: src/**\nBudget: 5\n\n" + Steps);
        var output = new StringWriter();

        Assert.Equal(Program.Invalid, TestEngine.PlanCheck(repo.Root, output, repo.Source).Approve("TST-PL-1", ["--budget", "10", "--territory", "docs/**"]));

        Assert.Contains("A plan's territory is written in its document, not given here", output.ToString());
        Assert.False(State(repo).Approved);
    }

    [Fact]
    public void An_approved_change_of_territory_is_written_into_the_documents_line()
    {
        using var repo = Written("# A plan\n\nTerritory: src/**\nBudget: 5,000\n\n" + Steps);
        TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).Approve("TST-PL-1", []);
        var (change, refusals) = PlanChanges.Propose(Source(repo), One, "- [ ] [[a]] One.\nFor: a", ["src/**", "tests/**"], 0, "Tests too.", TimeProvider.System);
        Assert.Empty(refusals);

        PlanChanges.Approve(Source(repo), One, change!.Number, TimeProvider.System);

        Assert.Equal(["src/**", "tests/**"], State(repo).Territory);
        var text = Source(repo).ReadFileAt(Source(repo).ResolveBranch("tst/pl-1"), Document)!;
        Assert.Contains("\nTerritory: src/**, tests/**\n", text);
        Assert.Equal(["src/**", "tests/**"], Plans.Read(One, text).Territory);
    }
}
