using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A task of an approved plan under a built-in workflow runs every ordinary check of the repository.</summary>
public class PlanTaskChecksTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Web = "echo web";
    private const string Slow = "echo slow";

    private static SalonConfig WithWeb => DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = "echo ok", ["test"] = PassingTest, ["web"] = Web },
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

    private static SimulatedChecks Checks()
    {
        var checks = new SimulatedChecks();
        checks.Table.Answers(Web, 0, "ok");
        return checks;
    }

    private static Task<TaskResult> Start(SimulatedTestRepo repo, SimulatedChecks checks, Workflow workflow, params string[] steps) =>
        repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks).StartAsync(workflow, new TaskOptions { TaskId = "t", Steps = steps });

    private static IEnumerable<string> Ran(SimulatedTestRepo repo) => repo.Events("t").OfType<CheckResult>().Select(c => c.Name);

    [Fact]
    public async Task A_third_check_that_fails_sends_the_work_back_to_its_author_and_runs_on_the_plans_branch_after_the_merge()
    {
        using var repo = Planned(WithWeb);
        var checks = new SimulatedChecks();
        checks.Table.AnswersOnce(Web, 1, "broke").Answers(Web, 0, "ok");

        var result = await Start(repo, checks, Reviewed, "TST-PL-1a");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        Assert.Single(repo.Events("t").OfType<LoopIteration>());
        Assert.Equal("web", Assert.Single(repo.Events("t").OfType<CheckResult>(), c => c.ExitCode != 0).Name);
        Assert.Equal(["build", "test", "web"], new PlanLog(repo.Root, One).Read().OfType<BranchChecked>().Last().Passed);
    }

    [Fact]
    public async Task A_mend_of_the_plans_branch_runs_every_ordinary_check()
    {
        using var repo = Planned(WithWeb);
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        repo.Write("src/existing.txt", "the plan's\n");
        repo.CommitPath("src/existing.txt", "The plan's change");
        repo.CheckOutBranch(main);
        repo.Write("src/existing.txt", "the repository's\n");
        repo.CommitPath("src/existing.txt", "The repository's change");
        // The scheduler finds the conflict, which a mend is started for.
        TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks()).Next(DateTimeOffset.UnixEpoch);
        var mended = new FakeAttempt { Files = { ["src/existing.txt"] = "both", ["src/ok.txt"] = "pass" } };

        var result = await repo.DriverWithChecks(new FakeProvider(Script(mended)), Checks())
            .StartAsync(Reviewed, new TaskOptions { TaskId = "t", Mend = "TST-PL-1" });

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal(["build", "test", "web"], Ran(repo));
    }

    [Fact]
    public async Task A_check_for_landings_only_does_not_run_in_a_steps_task()
    {
        var config = WithWeb;
        using var repo = Planned(config with
        {
            Checks = new Dictionary<string, string>(config.Checks) { ["slow"] = Slow },
            LandingOnly = new HashSet<string> { "slow" },
            Landing = ["build", "slow"],
        });
        var checks = Checks();

        var result = await Start(repo, checks, Reviewed, "TST-PL-1a");

        Assert.True(result.Merge!.Done);
        Assert.Equal(["build", "test", "web"], Ran(repo));
        Assert.DoesNotContain(Slow, checks.Table.CommandLines);
    }

    [Fact]
    public async Task A_third_check_that_ignores_every_path_the_step_changed_is_skipped()
    {
        using var repo = Planned(WithWeb with { CheckIgnores = new Dictionary<string, IReadOnlyList<string>> { ["web"] = ["src/**"] } });

        await Start(repo, Checks(), Reviewed, "TST-PL-1a");

        Assert.Equal("web", Assert.Single(repo.Events("t").OfType<CheckSkipped>()).Name);
        Assert.Equal(["build", "test"], Ran(repo));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_task_of_no_plan_and_a_step_under_the_repositorys_own_workflow_run_only_the_checks_named(bool ownFile)
    {
        using var repo = Planned(WithWeb);
        var workflow = Reviewed;
        if (ownFile)
        {
            var file = Path.Combine(repo.Root, "docs", "salon", "workflows", "mine.json");
            repo.Write("docs/salon/workflows/mine.json", SalonJson.Serialize(Reviewed with { Id = "mine" }));
            workflow = Templates.Resolve(file, repo.Root);
        }

        await Start(repo, Checks(), workflow, ownFile ? ["TST-PL-1a"] : []);

        Assert.Equal(["build", "test"], Ran(repo));
    }

    [Fact]
    public async Task A_step_of_a_repository_with_no_ordinary_check_is_not_started()
    {
        using var repo = Planned(DefaultConfig with { LandingOnly = new HashSet<string> { "build", "test" }, Landing = ["build", "test"] });

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, Checks(), Reviewed, "TST-PL-1a"));

        Assert.Equal(SetupError.UndefinedCheck, refused.Error);
        Assert.Empty(new PlanLog(repo.Root, One).State().Tasks);
    }
}
