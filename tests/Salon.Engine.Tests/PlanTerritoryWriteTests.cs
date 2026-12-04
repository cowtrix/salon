using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanTerritoryWriteTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[c]] {after a; gate} Land.\n";
    private const string Design = "docs/salon/design.md";

    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static SimulatedTestRepo Approved(params string[] territory)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new("TST", "PL", 1), 100_000, territory, TimeProvider.System);
        return repo;
    }

    private static FakeAttempt Changing(string path) => Passing with { Files = new() { ["src/ok.txt"] = "pass", [path] = "changed" } };

    private static Task<TaskResult> Start(SimulatedTestRepo repo, FakeProvider provider) =>
        repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

    [Fact]
    public async Task A_plans_task_may_change_a_document_in_the_territory_that_its_workflow_does_not_name()
    {
        using var repo = Approved("src/**", "tests/**", Design);
        var provider = new FakeProvider(Script(Changing(Design)));

        var result = await Start(repo, provider);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Empty(repo.Events("t").OfType<ScopeViolation>());
        Assert.Equal("changed", repo.Show(result.TaskBranch, Design));

        var author = provider.Requests.First(r => r.StepId == "implement");
        Assert.Equal(["src/**", "tests/**", Design], author.WriteScope);
        Assert.Contains($"You may create or change files only within the plan's territory, where these patterns match: `src/**`, `tests/**`, `{Design}`.", author.Prompt, StringComparison.Ordinal);
        Assert.Empty(provider.Requests.First(r => r.StepId == "review").WriteScope);
    }

    [Theory]
    [InlineData("README.md", new[] { "src/**", Design })]
    [InlineData("tests/a.txt", new[] { "src/**" })]
    [InlineData("docs/salon/workflows/mine.json", new[] { "src/**", "docs/**" })]
    public void A_path_outside_the_territory_or_protected_in_it_is_refused(string path, string[] territory)
    {
        var author = Reviewed.FindStep("implement")!;

        Assert.Equal([path], Driver.OutsideScope(author, Policy.BuiltInProtectedPaths, [path, "src/fine.cs"], territory));
    }

    [Fact]
    public async Task A_path_the_workflow_names_outside_the_territory_is_put_back()
    {
        using var repo = Approved("src/**");

        var result = await Start(repo, new FakeProvider(Script(Changing("tests/a.txt"))));

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal(["tests/a.txt"], Assert.Single(repo.Events("t").OfType<FilesPutBack>()).Paths);
        Assert.False(repo.BranchHas(result.TaskBranch, "tests/a.txt"));
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
    }

    [Fact]
    public async Task A_reviewer_of_a_plans_task_writes_nothing()
    {
        using var repo = Approved("src/**");
        var script = Script(Passing);
        script.Steps["review"] = [Writes("src/sneaky.txt", "x")];

        var result = await Start(repo, new FakeProvider(script));

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        var violations = repo.Events("t").OfType<ScopeViolation>().ToList();
        Assert.NotEmpty(violations);
        Assert.All(violations, violation => Assert.Equal("review", violation.StepId));
        Assert.False(repo.BranchHas(result.TaskBranch, "src/sneaky.txt"));
    }

    [Fact]
    public async Task A_task_of_no_plan_is_held_to_its_workflows_scope()
    {
        using var repo = new SimulatedTestRepo();

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Changing(Design)))).StartAsync(Reviewed, new TaskOptions { TaskId = "t" });

        Assert.Equal([Design], Assert.Single(repo.Events("t").OfType<FilesPutBack>()).Paths);
        Assert.False(repo.BranchHas(result.TaskBranch, Design));
    }
}
