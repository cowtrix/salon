using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class CheckStepRerunTests
{
    private const string Build = "echo built";
    private const string Whole = "run every test";
    // How the selection is quoted differs by shell.
    private const string Selected = "^run only .*A\\.FooTests\\.One";

    private static readonly SalonConfig Config = DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = Whole },
        CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName },
        Tools = new ToolsConfig { Test = new ToolCommand { Selected = "run only {selection}", Each = "{name}", Join = "|" } },
    };

    private const string Failure =
        "  Failed A.FooTests.One [3 ms]\n  Error Message:\n   no\n\nFailed!  - Failed: 1, Passed: 3, Skipped: 0, Total: 4, Duration: 1 s - A.Tests.dll (net10.0)";

    private const string Passed = "Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1, Duration: 1 s - A.Tests.dll (net10.0)";

    private static async Task<(SimulatedTestRepo Repo, TaskResult Result)> Run(SimulatedChecks checks, string workflow = "reviewed")
    {
        var repo = new SimulatedTestRepo(Config);
        repo.ConfigureUserName("test");
        checks.Table.Answers(Build, 0, "built");
        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks).StartAsync(Templates.Load(workflow), new TaskOptions { TaskId = "t" });
        return (repo, result);
    }

    [Fact]
    public async Task A_check_step_that_faults_and_then_passes_counts_as_passed_with_both_runs_recorded()
    {
        var checks = new SimulatedChecks();
        checks.Table.TimesOutOnce(Whole, "slow").Answers(Whole, 0, Passed);

        var (repo, result) = await Run(checks);
        using var _ = repo;

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(2, Tests(checks));
        var check = Assert.Single(repo.Events("t").OfType<CheckResult>(), c => c.Name == "test");
        Assert.True(check.PassedUnchanged);
        Assert.NotNull(check.Commit);
        Assert.Contains("slow", check.Rerun!.First);
        Assert.Contains("Passed!", check.Rerun.Second);
        Assert.Empty(repo.Events("t").OfType<LoopIteration>());
    }

    // The check step of reviewed has a loop back to its author; that of direct has none.
    [Theory]
    [InlineData("reviewed")]
    [InlineData("direct")]
    public async Task A_check_step_that_faults_twice_escalates_without_a_loop_and_a_retry_runs_the_check(string workflow)
    {
        var checks = new SimulatedChecks();
        checks.Table.TimesOutOnce(Whole, "slow").TimesOutOnce(Whole, "slower").Answers(Whole, 0, Passed);

        var (repo, result) = await Run(checks, workflow);
        using var _ = repo;

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal(2, Tests(checks));
        Assert.Contains("First run: stopped at its limit", result.Fault);
        Assert.Contains("Second run: stopped at its limit", result.Fault);
        Assert.Empty(repo.Events("t").OfType<LoopIteration>());
        var escalated = Assert.Single(repo.Events("t").OfType<Escalated>());
        Assert.Equal(result.Fault, escalated.Reason);

        var retried = await repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks).RetryAsync("t");

        Assert.Equal(TaskOutcome.AwaitingGate, retried.Outcome);
        Assert.Equal(escalated.StepId, Assert.Single(repo.Events("t").OfType<Retried>()).StepId);
        Assert.Equal(3, Tests(checks));
    }

    [Fact]
    public async Task Named_tests_of_a_check_step_that_pass_alone_count_as_a_pass()
    {
        var checks = new SimulatedChecks();
        checks.Table.Answers(Whole, 1, Failure).AnswersMatching(Selected, 0, Passed);

        var (repo, result) = await Run(checks);
        using var _ = repo;

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(2, Tests(checks));
        var check = Assert.Single(repo.Events("t").OfType<CheckResult>(), c => c.Name == "test");
        Assert.True(check.PassedUnchanged);
        Assert.Equal(["A.FooTests.One"], check.Rerun!.Tests);
    }

    [Fact]
    public async Task Named_tests_of_a_check_step_that_fail_again_send_the_work_back()
    {
        var checks = new SimulatedChecks();
        checks.Table.AnswersOnce(Whole, 1, Failure).Answers(Whole, 0, Passed).AnswersMatching(Selected, 1, Failure);

        var (repo, result) = await Run(checks);
        using var _ = repo;

        Assert.Single(repo.Events("t").OfType<LoopIteration>());
        Assert.Null(result.Fault);
        // The failed check ran twice and once on the base, and the one after the work was sent back once.
        Assert.Equal(4, Tests(checks));
    }

    private static int Tests(SimulatedChecks checks) => checks.Table.CommandLines.Count(line => line != Build);

    [Fact]
    public void A_task_log_written_before_check_steps_ran_a_check_again_still_reads()
    {
        var check = System.Text.Json.JsonSerializer.Deserialize<CheckResult>("""{"StepId":"check","Attempt":1,"Name":"test","ExitCode":1}""")!;
        var finished = System.Text.Json.JsonSerializer.Deserialize<StepFinished>("""{"StepId":"check","Attempt":1,"Succeeded":false}""")!;

        Assert.Null(check.Rerun);
        Assert.False(finished.Faulted);
    }
}
