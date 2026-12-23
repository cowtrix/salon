using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class TerritoryTakenTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[c]] {after a; gate} Land.\n";
    private const string Design = "docs/salon/design.md";

    private static readonly Workflow Reviewed = Templates.Load("reviewed");
    private static readonly Address One = new("TST", "PL", 1);

    private static SimulatedTestRepo Approved(params string[] territory)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, territory, TimeProvider.System);
        return repo;
    }

    private static async Task<SimulatedTestRepo> Escalated(params string[] territory)
    {
        var repo = Approved(territory);
        var result = await repo.DriverWithChecks(new FakeProvider(Script(new FakeAttempt { ToolCalls = [new() { Tool = "cannot_do", Select = ["not yet"] }] }))).StartAsync(Reviewed, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        return repo;
    }

    private static void Approve(SimulatedTestRepo repo, params string[] territory)
    {
        var source = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var (change, refusals) = PlanChanges.Propose(source, One, "- [ ] [[d]] {after a} Extra.\n", territory, 0, "It is needed.", TimeProvider.System);
        Assert.Empty(refusals);
        PlanChanges.Approve(source, One, change!.Number, TimeProvider.System);
    }

    private static Task<TaskResult> Retry(SimulatedTestRepo repo, string path) =>
        repo.DriverWithChecks(new FakeProvider(Script(Passing with { Files = new() { ["src/ok.txt"] = "pass", [path] = "changed" } }))).RetryAsync("t");

    [Fact]
    public async Task A_retry_writes_a_path_the_person_approved_after_the_task_started()
    {
        using var repo = await Escalated("src/**");
        Approve(repo, "src/**", Design);

        var result = await Retry(repo, Design);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Empty(repo.Events("t").OfType<FilesPutBack>());
        Assert.Equal("changed", repo.Show(result.TaskBranch, Design));
        var taken = Assert.Single(repo.Events("t").OfType<TerritoryTaken>());
        Assert.Equal(["src/**", Design], taken.Territory);
        Assert.Equal(["src/**"], taken.Previous);
    }

    [Fact]
    public async Task A_retry_is_refused_a_path_the_plan_no_longer_allows()
    {
        using var repo = await Escalated("src/**", Design);
        Approve(repo, "src/**");

        var result = await Retry(repo, Design);

        Assert.Equal([Design], Assert.Single(repo.Events("t").OfType<FilesPutBack>()).Paths);
        Assert.False(repo.BranchHas(result.TaskBranch, Design));
    }

    [Fact]
    public async Task A_retry_under_an_unchanged_territory_records_none()
    {
        using var repo = await Escalated("src/**");

        await Retry(repo, "src/more.txt");

        Assert.Empty(repo.Events("t").OfType<TerritoryTaken>());
    }
}
