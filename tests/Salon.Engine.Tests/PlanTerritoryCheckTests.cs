using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanTerritoryCheckTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[c]] {after a; gate} Land.\n";
    private const string Concepts = "docs/salon/concepts/**";
    private const string Concept = "docs/salon/concepts/a.md";

    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Workflow Docs = Templates.Load("docs");

    private static SimulatedTestRepo Approved(string[] territory, SalonConfig? config = null)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, territory, TimeProvider.System);
        return repo;
    }

    private static FakeProvider Writing(params FakeAttempt[] attempts) => new(new FakeScript { Steps = { ["write"] = [.. attempts] } });

    private static Task<TaskResult> Start(SimulatedTestRepo repo, Workflow workflow, FakeProvider provider) =>
        repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

    private static async Task Refused(SimulatedTestRepo repo, Func<Task<TaskResult>> start)
    {
        var refused = await Assert.ThrowsAsync<SalonSetupException>(start);

        Assert.Equal(SetupError.WorkflowInvalid, refused.Error);
        Assert.Equal(Validator.UncheckedInTerritory, Assert.Single(refused.Violations).Code);
        Assert.Contains("No Check step runs between 'write' and the Verify step 'review', and in this task 'write' may write the plan's territory, which reaches past documentation.", refused.Message, StringComparison.Ordinal);
        Assert.Contains("Put a check step between the author and its review, or use a workflow that has one, such as 'reviewed'.", refused.Message, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "t")));
        Assert.False(File.Exists(Path.Combine(repo.Root, "docs", "salon", "catalogue.json")));
        Assert.Empty(new PlanLog(repo.Root, One).State().Tasks);
    }

    [Fact]
    public async Task Docs_on_a_step_of_a_plan_whose_territory_reaches_code_is_refused_and_leaves_nothing()
    {
        using var repo = Approved(["src/**", Concepts]);

        await Refused(repo, () => Start(repo, Docs, Writing(Writes(Concept, "# A concept\n"))));
    }

    [Fact]
    public async Task A_mend_of_a_plan_whose_territory_reaches_code_is_refused_docs_too()
    {
        using var repo = Approved(["src/**"]);
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        repo.Write("src/existing.txt", "the plan's\n");
        repo.CommitPath("src/existing.txt", "The plan's change");
        repo.CheckOutBranch(main);
        repo.Write("src/existing.txt", "the repository's\n");
        repo.CommitPath("src/existing.txt", "The repository's change");
        Assert.True(Assert.Single(new PlanScheduler(repo.Root, repo.Source).Next(DateTimeOffset.UtcNow)).Mend);

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() =>
            repo.DriverWithChecks(Writing()).StartAsync(Docs, new TaskOptions { TaskId = "t", Mend = "TST-PL-1" }));

        Assert.Equal(Validator.UncheckedInTerritory, Assert.Single(refused.Violations).Code);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "t")));
    }

    [Fact]
    public async Task Reviewed_starts_on_a_step_of_a_plan_whose_territory_reaches_code()
    {
        using var repo = Approved(["src/**", Concepts]);

        var result = await Start(repo, Templates.Load("reviewed"), new FakeProvider(Script(Passing)));

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
    }

    [Fact]
    public async Task Docs_starts_on_a_step_of_a_plan_of_documents_only()
    {
        using var repo = Approved([Concepts]);

        var result = await Start(repo, Docs, Writing(Writes(Concept, "# A concept\n")));

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
    }

    [Fact]
    public async Task A_task_of_no_plan_is_not_judged_by_any_plans_territory()
    {
        using var repo = Approved(["src/**"]);

        var result = await repo.DriverWithChecks(Writing(Writes(Concept, "# A concept\n"))).StartAsync(Docs, new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task An_assembled_workflow_without_a_check_is_refused_on_a_plan_whose_territory_reaches_code()
    {
        var config = DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = [Concepts] } } };
        var assembled = Assembly.Build(
            """
            {
              "id": "w",
              "steps": [
                { "id": "write", "step": "write", "model": "strong", "territories": ["concepts"] },
                { "id": "review", "step": "review-docs", "model": "verifier", "verifies": ["write"] },
                { "id": "approve", "step": "approve" }
              ]
            }
            """,
            config,
            Assembly.Id).Workflow!;
        using var repo = Approved(["src/**"], config);

        await Refused(repo, () => Start(repo, assembled, Writing()));
    }

    [Fact]
    public async Task A_task_already_started_is_not_refused_when_it_goes_on()
    {
        using var repo = Approved([Concepts]);
        var nothing = new FakeAttempt();
        Assert.Equal(TaskOutcome.Escalated, (await Start(repo, Docs, Writing(nothing, nothing, nothing))).Outcome);

        // As a task is left that started on a territory reaching code before such a start was refused.
        var log = Path.Combine(repo.TasksDirectory, "t", "events.jsonl");
        File.WriteAllText(log, File.ReadAllText(log).Replace(Concepts, "src/**", StringComparison.Ordinal));

        var result = await repo.DriverWithChecks(Writing(Writes("src/ok.txt", "pass"))).RetryAsync("t");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal("pass", repo.Show("tst/pl-1", "src/ok.txt"));
    }
}
