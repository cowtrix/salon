using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>The parts of a plan's answer the page lays out, which it never reads out of the message.</summary>
public class PlanResultTests
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {after c; gate} Land.\n";

    private sealed class NotEnding : IPlanTaskEnding
    {
        public Task<bool> EndTaskAsync(string repository, string taskId, string reason) => Task.FromResult(false);
    }

    private static SimulatedTestRepo Committed(string text)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
        return repo;
    }

    private static async Task<SimulatedTestRepo> Shown()
    {
        var repo = Committed(Text);
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        var scheduler = TestEngine.Of<PlanSchedulerFactory>(repo.Source)
            .For(repo.Root, resources: null, dataFolder: null, root => TestEngine.Counting(root, repo.Source));        Assert.Empty(scheduler.Next(new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero)).Select(s => s.Step));
        Assert.Null(await scheduler.CheckAsync(One));
        return repo;
    }

    private static PlanMoves Moves(SimulatedTestRepo repo) =>
        new(new FixedRepositories(new ListedRepository("repo", repo.Root)), new NotEnding(), repo.Source, TestEngine.Of<PlanBranchesFactory>(repo.Source),
            TestEngine.Of<SpendingLimitFactory>(repo.Source), TestEngine.Of<PlanApprovals>(repo.Source), TestEngine.Of<PlanMarksDone>(repo.Source),
            TestEngine.Of<PlanLandings>(repo.Source), TestEngine.Of<PlanChanges>(repo.Source), TestEngine.Of<PlanBudgets>(repo.Source),
            TestEngine.Of<PlanDeclines>(repo.Source), dataFolder: null, resources: null, changed: null);

    private static string Fact(PlanResult result, string name) => Assert.Single(result.Facts, f => f.Name == name).Value;

    [Fact]
    public async Task An_approval_gives_steps_budget_and_branch_apart_from_territory_and_calculation_and_a_refusal_gives_why()
    {
        using var repo = Committed("Territory: src/**, tests/**\n\n" + Text);

        var approved = (await Moves(repo).ApprovePlanAsync("repo", One, 50_000)).Plan!;

        Assert.Equal(("Approved", PlanStanding.Done), (approved.Verdict, approved.Standing));
        Assert.Equal(("4", "50,000", "tst/pl-1"), (Fact(approved, "Steps"), Fact(approved, "Budget"), Fact(approved, "Branch")));
        Assert.Equal(["src/**", "tests/**"], approved.Details.Single(d => d.Title == "Territory").Lines);
        Assert.NotEmpty(approved.Details.Single(d => d.Title == "Budget calculation").Lines);
        Assert.Empty(approved.Warnings);

        var again = await Moves(repo).ApprovePlanAsync("repo", One, 50_000);
        Assert.Equal(PlanStanding.Failed, again.Plan!.Standing);
        Assert.Equal([again.Message], again.Plan.Warnings);
    }

    [Fact]
    public async Task A_landing_says_landed()
    {
        using var repo = await Shown();

        var result = (await Moves(repo).ApproveLandingAsync("repo", One)).Plan!;

        Assert.Equal(("Landed", PlanStanding.Done), (result.Verdict, result.Standing));
        Assert.Equal("b", Fact(result, "Gate"));
    }

    [Fact]
    public async Task A_landing_that_waits_for_its_merge_is_pending_and_not_landed()
    {
        using var repo = await Shown();
        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");

        var result = (await Moves(repo).ApproveLandingAsync("repo", One)).Plan!;

        Assert.Equal(("Approved, merge pending", PlanStanding.Pending), (result.Verdict, result.Standing));
        Assert.NotEmpty(result.Warnings);
    }

    [Fact]
    public async Task A_landing_the_checkout_would_not_take_warns_how_to_recover()
    {
        using var repo = await Shown();
        repo.Write("src/ok.txt", "mine\n");

        var result = (await Moves(repo).ApproveLandingAsync("repo", One)).Plan!;

        Assert.Equal(("Approved, not merged", PlanStanding.Failed), (result.Verdict, result.Standing));
        Assert.Contains("Approve again once that is mended.", result.Warnings);
    }

    [Fact]
    public async Task A_decline_that_could_not_end_a_task_says_to_decline_again()
    {
        using var repo = await Shown();
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "running", Address = "TST-TK-9", Steps = ["c"] });

        Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, "running"));
        File.WriteAllText(Path.Combine(repo.TasksDirectory, "running", "events.jsonl"), "");

        var result = (await Moves(repo).DeclineAsync("repo", One, "no")).Plan!;

        Assert.Equal(PlanStanding.Failed, result.Standing);
        Assert.Contains("Not ended: running.", result.Warnings);
        Assert.Contains("Decline again to end it.", result.Warnings);
    }
}
