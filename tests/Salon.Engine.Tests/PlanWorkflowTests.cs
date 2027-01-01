using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class PlanWorkflowTests
{
    private static readonly Workflow Plan = Templates.Load(Plans.Workflow);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";

    private const string Good = "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [ ] [[a]] {small} Do a thing.\n- [ ] [[b]] {after a; gate} It lands.\n";

    private const string NoGate = "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [ ] [[a]] Do a thing.\n";

    private static FakeAttempt Writes(string text) => new() { Files = { [Document] = text } };

    internal sealed class SecondProvider(FakeProvider provider) : IAgentProvider
    {
        public string Name => "second";
        public ProviderCapabilities Capabilities => provider.Capabilities;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) =>
            provider.RunStepAsync(request, cancellationToken);
    }

    [Fact]
    public async Task A_task_pinned_to_one_provider_refuses_another_before_the_planner_runs()
    {
        var config = SalonJson.ParseConfig("""
            {
              "provider": "fake", "models": { "strong": "writer" },
              "providers": { "second": { "models": { "deep": "reader" } } },
              "roleModels": { "review-plan": "second/deep" }
            }
            """);
        using var repo = new SimulatedTestRepo(config);
        var planner = new FakeProvider(new FakeScript());
        var driver = repo.DriverWithChecks(planner);
        var error = await Assert.ThrowsAsync<SalonSetupException>(() => driver.StartAsync(Plan, new TaskOptions { TaskId = "t" }));

        Assert.Equal(SetupError.UnmappedModel, error.Error);
        Assert.Empty(planner.Requests);
    }

    [Fact]
    public async Task A_plan_keeps_its_two_providers_through_a_limit_and_a_return_to_the_planner()
    {
        var config = SalonJson.ParseConfig("""
            {
              "prefix": "TST", "provider": "fake",
              "models": { "first": "writer" },
              "providers": { "second": { "models": { "deep": { "id": "reader", "weight": 4 } } } },
              "roleModels": { "plan": "first", "review-plan": "second/deep" }
            }
            """);
        using var repo = new SimulatedTestRepo(config);
        var planner = new FakeProvider(new FakeScript { Steps = { ["plan"] = [Writes(Good), Writes(Good + "\n")] } });
        var driver = repo.DriverWithChecks(planner);
        driver.RegisterProvider(new SecondProvider(new FakeProvider(new FakeScript
        {
            Steps = { ["review"] = [new FakeAttempt { Limit = new FakeLimit() }] },
        })));
        var stopped = await driver.StartAsync(Plan, new TaskOptions { TaskId = "t" });
        Assert.Equal(TaskOutcome.ProviderLimit, stopped.Outcome);
        Assert.Equal("second", Assert.Single(repo.Events("t").OfType<ProviderLimitReached>()).Provider);

        repo.WriteConfig(SimulatedTestRepo.DefaultConfig);
        var resumed = repo.DriverWithChecks(planner);
        var reviewer = new FakeProvider(new FakeScript { Steps = { ["review"] = [new FakeAttempt { InputTokens = 10 }] } });
        resumed.RegisterProvider(new SecondProvider(reviewer));
        Assert.Equal(TaskOutcome.AwaitingGate, (await resumed.ResumeAsync("t")).Outcome);
        Assert.Equal(TaskOutcome.AwaitingGate, (await resumed.SendBackAsync("t", "Revise the plan")).Outcome);

        Assert.Equal(["writer", "writer"], planner.Requests.Select(r => r.Model));
        Assert.Equal(["reader", "reader"], reviewer.Requests.Select(r => r.Model));
        var spent = Spending.Of(repo.Events("t"));
        Assert.All(spent, s => Assert.Equal("second", s.Provider));
        Assert.Equal(80, Spending.Weighted(spent, config));
    }

    [Fact]
    public void The_plan_workflow_writes_plans_and_concepts_and_checks_them_before_its_review()
    {
        Assert.Equal(Plans.Workflow, Plan.Id);
        Assert.Equal(["docs/salon/plans/**", "docs/salon/concepts/**"], Plan.FindStep("plan")!.WriteScope);
        Assert.Equal([Plans.CheckName], Plan.FindStep("check")!.Checks);
        Assert.Equal(StepLibrary.Find("review-plan")!.Role, Plan.FindStep("review")!.Role);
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
        Assert.Equal([DeleteFiles.Tool, CopyFiles.Copy, CopyFiles.Move, "name_task", "cannot_do", "describe_change", LeaveFollowUp.Tool, "plan_note", Questions.Ask, Questions.Choose, AgentReports.Tool, ReportFriction.Tool, .. BoardTools.All, AddressRequests.Tool], provider.Requests.Single(r => r.StepId == "plan").Tools!.Names);
        var review = provider.Requests.Single(r => r.StepId == "review").Prompt;
        Assert.Contains("`plans`", review, StringComparison.Ordinal);
        Assert.Contains("## How you work\n\n", review, StringComparison.Ordinal);
        Assert.Contains(Plan.FindStep("review")!.Role, review, StringComparison.Ordinal);
        // The two marks `Plans.Read` takes for a step's size.
        var planner = provider.Requests.Single(r => r.StepId == "plan").Prompt;
        Assert.Contains("`small`", planner, StringComparison.Ordinal);
        Assert.Contains("`large`", planner, StringComparison.Ordinal);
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
