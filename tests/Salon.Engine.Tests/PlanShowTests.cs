using Salon.Cli;
using Salon.Core;
using Salon.Engine;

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

    /// <summary>A task of the plan for step a, with a log of its own that has these events after its start.</summary>
    private static void Dispatched(SimulatedTestRepo repo, params TaskEvent[] events)
    {
        new PlanLog(repo.Root, new Address("TST", "PL", 1)).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "t", Address = "TST-TK-1", Steps = ["a"] });
        var folder = Path.Combine(repo.TasksDirectory, "t");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        log.Append(new TaskStarted { TaskId = "t", WorkflowId = "reviewed", BaseCommit = "1111111111", TaskBranch = "salon/t", Seq = 1 });
        var seq = 1;
        foreach (var e in events)
        {
            log.Append(e with { Seq = ++seq });
        }
    }

    private static Escalated Stopped => new() { StepId = "implement", Reason = "It failed." };

    private static string TaskLine(SimulatedTestRepo repo) => Assert.Single(Shown(repo), line => line.Contains("TST-TK-1, for step a."));

    [Fact]
    public void A_task_that_runs_is_shown_as_under_way()
    {
        using var repo = Approved();
        Dispatched(repo);

        Assert.Equal("Under way: TST-TK-1, for step a.", TaskLine(repo));
    }

    [Fact]
    public void An_escalated_task_is_shown_as_escalated_and_not_as_under_way()
    {
        using var repo = Approved();
        Dispatched(repo, Stopped);

        Assert.Equal("Escalated: TST-TK-1, for step a.", TaskLine(repo));
    }

    [Fact]
    public void A_task_over_budget_is_shown_as_over_budget()
    {
        using var repo = Approved();
        Dispatched(repo, new BudgetExceeded { Used = 10, Budget = 5 });

        Assert.Equal("Over budget: TST-TK-1, for step a.", TaskLine(repo));
    }

    [Fact]
    public void A_task_at_its_providers_limit_is_shown_as_at_the_provider_limit()
    {
        using var repo = Approved();
        Dispatched(repo, new ProviderLimitReached { StepId = "implement", Attempt = 1 });

        Assert.Equal("Provider limit: TST-TK-1, for step a.", TaskLine(repo));
    }

    [Fact]
    public void A_task_the_person_ended_is_shown_as_under_way_until_the_plan_drops_it()
    {
        using var repo = Approved();
        Dispatched(repo, Stopped, new GivenUp { By = "test" });

        Assert.Equal("Under way: TST-TK-1, for step a.", TaskLine(repo));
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
