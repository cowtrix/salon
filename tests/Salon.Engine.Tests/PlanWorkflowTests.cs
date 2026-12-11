using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class PlanWorkflowTests
{
    private static readonly Workflow Plan = Templates.Load(Plans.Workflow);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";

    private const string Good = "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [ ] [[a]] Do a thing.\n- [ ] [[b]] {after a; gate} It lands.\n";

    private const string NoGate = "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [ ] [[a]] Do a thing.\n";

    private static FakeAttempt Writes(string text) => new() { Files = { [Document] = text } };

    [Fact]
    public void The_plan_workflow_writes_plans_and_concepts_and_checks_them_before_its_review()
    {
        Assert.Equal(Plans.Workflow, Plan.Id);
        Assert.Equal(["docs/salon/plans/**", "docs/salon/concepts/**"], Plan.FindStep("plan")!.WriteScope);
        Assert.Equal([Plans.CheckName], Plan.FindStep("check")!.Checks);
        Assert.Equal(StepLibrary.Find("review-plan")!.Role, Plan.FindStep("review")!.Role);
        Assert.Null(Plan.FindStep("plan")!.Limit);
    }

    [Fact]
    public async Task A_plan_the_check_passes_is_reviewed_and_reaches_the_gate()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(new FakeScript { Steps = { ["plan"] = [Writes(Good)] } });

        var result = await repo.DriverWithChecks(provider).StartAsync(Plan, new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var check = Assert.Single(repo.Events("t").OfType<CheckResult>());
        Assert.Equal((Plans.CheckName, 0, "1 plan read, nothing refused."), (check.Name, check.ExitCode, check.Output));
        Assert.Equal([DeleteFiles.Tool, "name_task", "cannot_do", "describe_change", "plan_note", Questions.Ask, Questions.Choose, ReportFriction.Tool], provider.Requests.Single(r => r.StepId == "plan").Tools!.Names);
        var review = provider.Requests.Single(r => r.StepId == "review").Prompt;
<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
        Assert.Contains("`plans`", review, StringComparison.Ordinal);
        Assert.Contains("## How you work\n\n", review, StringComparison.Ordinal);
        Assert.Contains(Plan.FindStep("review")!.Role, review, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_plan_with_sized_steps_and_no_budget_passes_and_reaches_the_gate()
=======
        Assert.StartsWith("You are the agent of one step of a task in salon", review, StringComparison.Ordinal);
        Assert.Contains("- `check`: salon runs the check `plans`, salon's own check of the plans\n", review, StringComparison.Ordinal);
        Assert.Contains("If `review` fails, the task goes back to `plan`, at most 2 times.\n\n## How you work\n\nYou work in a worktree", review, StringComparison.Ordinal);
        Assert.Contains("\n\n" + Texts.Template("review-plan"), review, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_plan_with_sized_steps_and_no_budget_passes()
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
    {
        using var repo = new SimulatedTestRepo();
        var sized = Good.Replace("[[a]] Do", "[[a]] {small} Do", StringComparison.Ordinal);
        var provider = new FakeProvider(new FakeScript { Steps = { ["plan"] = [Writes(sized)] } });

        var result = await repo.DriverWithChecks(provider).StartAsync(Plan, new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
        // The two marks `Plans.Read` takes for a step's size.
        var planner = provider.Requests.Single(r => r.StepId == "plan").Prompt;
        Assert.Contains("`small`", planner, StringComparison.Ordinal);
        Assert.Contains("`large`", planner, StringComparison.Ordinal);
=======
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
    }

    [Fact]
    public async Task A_plan_the_check_refuses_goes_back_to_the_planner_with_what_was_refused()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(new FakeScript { Steps = { ["plan"] = [Writes(NoGate), Writes(Good)] } });

        var result = await repo.DriverWithChecks(provider).StartAsync(Plan, new TaskOptions { TaskId = "t" });

        var checks = repo.Events("t").OfType<CheckResult>().ToList();
        Assert.Equal([1, 0], checks.Select(c => c.ExitCode));
        Assert.StartsWith("TST-PL-1: The last step of the plan that is not the person's must be a gate", checks[0].Output, StringComparison.Ordinal);
        var again = provider.Requests.Where(r => r.StepId == "plan").ToList()[1].Prompt;
        Assert.Contains("Check `plans` exited with 1", again, StringComparison.Ordinal);
        Assert.Contains(checks[0].Output.ReplaceLineEndings("\n").Trim(), again.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task A_planner_that_writes_no_plan_is_sent_back_by_the_check()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(new FakeScript { Steps = { ["plan"] = [new FakeAttempt { Files = { ["docs/salon/concepts/TST-CN-1.md"] = "# A concept\n" } }, Writes(Good)] } });

        await repo.DriverWithChecks(provider).StartAsync(Plan, new TaskOptions { TaskId = "t" });

        Assert.Contains("TST-PL-1 has no document.", repo.Events("t").OfType<CheckResult>().First().Output, StringComparison.Ordinal);
    }
}
