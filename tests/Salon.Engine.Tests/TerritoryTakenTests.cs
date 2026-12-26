using Salon.Core;
using Salon.Engine;
using Salon.Providers;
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

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    // For the step whose task escalated, and no other.
    private static int Propose(SimulatedTestRepo repo, params string[] territory)
    {
        var (change, refusals) = PlanChanges.Propose(Source(repo), One, "For: a", territory, 0, "It is needed.", TimeProvider.System);
        Assert.Empty(refusals);
        return change!.Number;
    }

    private static void Approve(SimulatedTestRepo repo, params string[] territory) =>
        PlanChanges.Approve(Source(repo), One, Propose(repo, territory), TimeProvider.System);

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

    [Fact]
    public async Task A_task_whose_log_has_no_territory_taken_reads_as_the_territory_it_started_with()
    {
        using var repo = await Escalated("src/**");

        Assert.Empty(repo.Events("t").OfType<TerritoryTaken>());
        Assert.Equal(["src/**"], TaskState.Fold(repo.Events("t")).Territory);
    }

    [Fact]
    public async Task A_change_approved_while_an_attempt_runs_does_not_alter_that_attempts_write_checks()
    {
        using var repo = await Escalated("src/**");
        // Proposed before the retry: a change whose step's task runs is not put to the person, and one that waits is still approved.
        var change = Propose(repo, "src/**", Design);
        var provider = new MidAttempt(() => PlanChanges.Approve(Source(repo), One, change, TimeProvider.System));

        var driver = repo.Driver(provider);
        driver.Commands = new SimulatedChecks();
        await driver.RetryAsync("t");

        Assert.True(provider.Ran);
        Assert.Empty(repo.Events("t").OfType<TerritoryTaken>());
        Assert.False(repo.BranchHas(repo.Branch("t"), Design));
    }

    [Fact]
    public async Task Salon_explain_of_a_step_of_a_retried_task_reports_the_territory_it_ran_under_and_cites_the_event()
    {
        using var repo = await Escalated("src/**");
        Approve(repo, "src/**", Design);
        await Retry(repo, Design);
        var task = repo.Saved("t");
        var selection = StepSelection.Select(task, "implement", null, out _)!;
        var unread = new TodaysBounds(Policy.BuiltInProtectedPaths, TodaysInput.Build, null);
        var tools = new TodaysToolInputs(null, null, null, Salon.Cli.ProviderRegistrations.Shipped.ForCore);

        var explanation = StepExplanation.Of(task, selection, Templates.Today(repo.Root, task.Workflow.Id, "implement"), unread, tools, false);

        Assert.Equal(["src/**", Design], explanation.Writing.PlanTerritory);
        Assert.Equal(nameof(TerritoryTaken), explanation.Writing.Task?.Event);
    }

    [Fact]
    public async Task A_log_with_a_territory_taken_is_refused_with_a_problem_by_a_reader_that_does_not_know_the_event()
    {
        using var repo = await Escalated("src/**");
        Approve(repo, "src/**", Design);
        await Retry(repo, Design);
        var path = Path.Combine(repo.TasksDirectory, "t", "events.jsonl");
        var text = File.ReadAllText(path);
        Assert.Contains("\"type\":\"territoryTaken\"", text);
        var older = Path.Combine(Path.GetDirectoryName(path)!, "older.jsonl");
        File.WriteAllText(older, text.Replace("\"type\":\"territoryTaken\"", "\"type\":\"somethingElse\""));

        var read = new EventStore(older).ReadFrom(0);

        Assert.NotNull(read.Problem);
        Assert.DoesNotContain(read.Events, e => e is TerritoryTaken);
    }

    internal sealed class MidAttempt(Action beforeWriting) : IAgentProvider
    {
        public bool Ran { get; private set; }

        public string Name => "midattempt";

        public ProviderCapabilities Capabilities => ProviderCapabilities.CallsTools | ProviderCapabilities.NeedsFileTools;

        public async IAsyncEnumerable<AgentEvent> RunStepAsync(
            StepRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            if (request.Kind == AgentStepKind.Author)
            {
                beforeWriting();
                Ran = true;
                await request.Tools!.CallAsync("edit_file", [Design, "", "pass"], cancellationToken);
            }

            yield return new AgentFinished("pass", true);
        }
    }
}
