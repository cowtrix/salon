using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A task's merge into its plan's branch carries the checks of the task's own check step where the rule allows, and runs the rest.</summary>
public class PlanTaskCarryTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Build = "echo ok";
    /// <summary>What a merge adds to the task's work: the plan's tick and the task's own record.</summary>
    private static readonly string[] Plans = ["docs/salon/plans/**", "docs/salon/tasks/**"];

    private static SalonConfig Ignoring(params (string Check, string[] Patterns)[] ignores) => DefaultConfig with
    {
        CheckIgnores = ignores.ToDictionary(i => i.Check, i => (IReadOnlyList<string>)i.Patterns),
    };

    private static SimulatedTestRepo Planned(SalonConfig config)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static Task Start(SimulatedTestRepo repo, SimulatedChecks checks) =>
        repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static BranchChecked LastOfBranch(SimulatedTestRepo repo) => Log(repo).Read().OfType<BranchChecked>().Last();

    private static int Builds(SimulatedChecks checks) => checks.Table.CommandLines.Count(line => line == Build);

    [Fact]
    public async Task A_merge_that_only_ticks_the_plan_carries_what_the_tasks_check_step_passed_and_runs_no_check_command()
    {
        using var repo = Planned(Ignoring(("build", Plans), ("test", Plans)));
        var checks = new SimulatedChecks();

        await Start(repo, checks);

        Assert.Equal(1, Builds(checks));
        var made = LastOfBranch(repo);
        Assert.Equal("t", made.TaskId);
        Assert.Empty(made.Passed);
        Assert.Null(made.Failed);
        Assert.Equal(["build", "test"], made.Carried.Select(c => c.Check));
        Assert.All(made.Carried, c => Assert.Equal("t", c.Task));
        Assert.Equal(repo.Events("t").OfType<Merged>().Last().Commit, made.Commit);
        Assert.Contains(made.Commit, Log(repo).State().Checked);
    }

    [Fact]
    public async Task A_check_without_ignores_runs_on_the_merge_beside_one_carried()
    {
        using var repo = Planned(Ignoring(("build", Plans)));
        var checks = new SimulatedChecks();

        await Start(repo, checks);

        Assert.Equal(1, Builds(checks));
        var made = LastOfBranch(repo);
        Assert.Equal(["test"], made.Passed);
        Assert.Equal(["build"], made.Carried.Select(c => c.Check));
    }

    [Fact]
    public async Task A_check_the_step_skipped_runs_on_the_merge()
    {
        using var repo = Planned(Ignoring(("build", [.. Plans, "src/**"])));
        var checks = new SimulatedChecks();

        await Start(repo, checks);

        Assert.Single(repo.Events("t").OfType<CheckSkipped>());
        Assert.Equal(1, Builds(checks));
        var made = LastOfBranch(repo);
        Assert.Equal(["build", "test"], made.Passed);
        Assert.Empty(made.Carried);
    }

    [Fact]
    public async Task A_recheck_after_a_merge_that_carried_a_check_and_failed_another_does_not_run_the_carried_one()
    {
        using var repo = Planned(Ignoring(("test", Plans)));
        var checks = new SimulatedChecks();
        checks.Table.AnswersOnce(Build, 0, "ok").Answers(Build, 1, "broke");

        await Start(repo, checks);

        var made = LastOfBranch(repo);
        Assert.Equal("build", made.Failed);
        Assert.Equal(["test"], made.Carried.Select(c => c.Check));
        var again = new SimulatedChecks();
        again.Table.Answers(Build, 0, "ok");
        using var recheck = TestEngine.Branches(repo.Source.Open(repo.Root, new("test", "test@localhost")), repo.Source, again, watchEvery: TimeSpan.FromMilliseconds(5)).BeginRecheck(Log(repo));
        var ran = Assert.Single(await recheck.RunAsync());

        Assert.Equal(["build"], ran.Checks);
    }
}
