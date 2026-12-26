using Salon.Core;
using Salon.Engine;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanChecksBegunTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";

    private static SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo(DefaultConfig with { CheckReaders = new Dictionary<string, string?> { ["build"] = DotnetBuildReader.ReaderName }, TakeInIntervalMinutes = 0 });
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        repo.Write("src/ok.txt", "pass\n");
        repo.CommitPath("src/ok.txt", "Change ok");
        Assert.Empty(TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks()).Next(DateTimeOffset.UtcNow));
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static PlanBranches Branches(SimulatedTestRepo repo, ICommandRunner commands) =>
        TestEngine.Branches(repo.Source.Open(repo.Root, new("test", "test@localhost")), repo.Source, commands);

    [Fact]
    public async Task A_begin_is_recorded_with_why_and_reads_as_under_way_until_the_run_is_cut_off()
    {
        using var repo = Approved();
        var was = Log(repo).State().Owed!;
        var checks = new SimulatedChecks();
        checks.Table.Holds("echo ok");
        using var stopping = new CancellationTokenSource();

        var run = Branches(repo, checks).CheckAsync(Log(repo), stopping.Token);
        await checks.Table.ArrivedAsync(Soon);
        var under = RunningChecks.Standing(Log(repo).State()).Checking!;
        await stopping.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(Soon));

        Assert.Equal((was, BranchFailure.AfterTakingIn), (under.Commit, under.Why));
        Assert.NotNull(under.From);
        Assert.Null(Log(repo).State().Checking);
        Assert.Equal(was, Log(repo).State().Owed);
    }

    [Fact]
    public void A_begin_whose_runner_is_gone_does_not_read_as_under_way()
    {
        using var repo = Approved();
        Log(repo).Append(TimeProvider.System, _ => new ChecksBegun { Commit = "abc", Checks = ["build"], Why = BranchFailure.AfterTakingIn, Runner = new ChecksRunner(int.MaxValue, null) });

        Assert.NotNull(Log(repo).State().Checking);
        Assert.Null(RunningChecks.Standing(Log(repo).State()).Checking);
    }

    [Fact]
    public async Task A_failed_check_keeps_the_errors_from_the_removed_middle_of_a_long_output()
    {
        using var repo = Approved();

        await Branches(repo, new Failing()).CheckAsync(Log(repo));

        var failure = Log(repo).State().TookInEscalation!;
        Assert.DoesNotContain("CS1002", failure.Output);
        Assert.Contains("CS1002", PlanScheduler.FixText(Log(repo).State(), One, failure));
        Assert.Contains("CS1002", FailedCheckText.ForOwner(failure));
    }

    [Fact]
    public void Plan_show_says_what_is_under_way()
    {
        using var repo = Approved();
        Log(repo).Append(TimeProvider.System, _ => new ChecksBegun { Commit = "867d7771a2b3", Checks = ["build", "process"], Passed = ["build"], Why = BranchFailure.AfterTakingIn });

        var shown = new StringWriter();
        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);

        Assert.Contains("Checking after main moved · process, since ", shown.ToString());
        Assert.Contains("(Commit 867d777)", shown.ToString());
    }

    private static string Shown(SimulatedTestRepo repo)
    {
        var shown = new StringWriter();
        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        return shown.ToString();
    }

    [Fact]
    public void Plan_show_lists_the_checks_of_a_landing_part_way_in_order_with_time_where_known()
    {
        using var repo = Approved();
        Log(repo).Append(TimeProvider.System, _ => new ChecksBegun
        {
            Commit = "867d7771a2b3", Checks = ["build", "test", "lint"], Passed = ["build"], Why = BranchFailure.ForLanding, Gate = "b",
            Took = [new CheckTook("build", 0, 4200)],
        });

        var lines = Shown(repo).ReplaceLineEndings("\n").Split('\n').SkipWhile(line => !line.StartsWith("Checks ", StringComparison.Ordinal)).Take(4);

        Assert.Equal(["Checks for the landing at gate b, at 867d7771a2b3:", "  build: passed, 4.2s", "  test: running", "  lint: still to run"], lines);
    }

    [Fact]
    public void Plan_show_says_where_a_failed_checks_output_is_and_does_not_print_it()
    {
        using var repo = Approved();
        Log(repo).Append(TimeProvider.System, _ => new ChecksBegun { Commit = "867d7771a2b3", Checks = ["build", "test"], Why = BranchFailure.AfterTakingIn });
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked
        {
            Commit = "867d7771a2b3", Failed = "build", Output = "error CS1002 in the output", Took = [new CheckTook("build", 1, 75_000)],
        });

        var shown = Shown(repo);

        Assert.Contains("  build: failed, exit code 1, 1m 15s\n    Its output is on the plan's page.\n  test: still to run", shown.ReplaceLineEndings("\n"));
        Assert.DoesNotContain("CS1002 in the output", shown.Split("Checks after")[1]);
    }

    [Theory]
    [InlineData(AdvisedOutcome.Passed, 0, "  e2e: passed, 1m 15s")]
    [InlineData(AdvisedOutcome.Failed, 1, "  e2e: failed, exit code 1, 1m 15s, does not hold the gate\n    Its output is on the plan's page.")]
    [InlineData(AdvisedOutcome.TimedOut, -1, "  e2e: timed out, 1m 15s, does not hold the gate\n    Its output is on the plan's page.")]
    public void Plan_show_says_how_an_advisory_check_ended_where_it_ran_and_that_it_holds_nothing(AdvisedOutcome outcome, int code, string said)
    {
        using var repo = Approved();
        Log(repo).Append(TimeProvider.System, _ => new ChecksBegun { Commit = "867d7771a2b3", Checks = ["build", "e2e", "test"], Why = BranchFailure.ForLanding, Gate = "b" });
        Log(repo).Append(TimeProvider.System, _ => new LandingChecked
        {
            Commit = "867d7771a2b3", Gate = "b", Passed = ["build", "test"],
            Advised = [new AdvisedCheck(outcome, new CheckTook("e2e", code, 75_000)) { Output = code == 0 ? "" : "the advisory output" }],
        });

        var shown = Shown(repo);

        Assert.Contains($"  build: passed\n{said}\n  test: passed", shown.ReplaceLineEndings("\n"));
        Assert.DoesNotContain("the advisory output", shown);
    }

    [Fact]
    public void Plan_show_says_a_check_was_carried_and_from_where()
    {
        using var repo = Approved();
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = "867d7771a2b3", Carried = [new CarriedCheck("build", "fa03c1490d2e", 2)], Passed = ["test"] });

        Assert.Contains("  build: carried from fa03c1490d2e, 2 paths changed since\n  test: passed", Shown(repo).ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Plan_show_prints_no_checks_for_a_plan_that_has_run_none()
    {
        using var repo = Approved();

        Assert.DoesNotMatch(@"(?m)^Checks (for|after|run again) ", Shown(repo));
    }

    [Fact]
    public async Task A_run_records_the_exit_code_and_time_of_each_check_as_it_ends_and_the_view_reads_them()
    {
        using var passing = Approved();
        using var failing = Approved();

        await Branches(passing, new SimulatedChecks()).CheckAsync(Log(passing));
        await Branches(failing, new Failing()).CheckAsync(Log(failing));

        var passed = Log(passing).Read().OfType<BranchChecked>().Single();
        Assert.NotEmpty(passed.Passed);
        Assert.Equal(passed.Passed, passed.Took!.Select(t => t.Check));
        Assert.All(passed.Took!, t => Assert.True(t.ExitCode == 0 && t.DurationMs >= 0));
        var failed = Log(failing).Read().OfType<BranchChecked>().Single();
        var took = Assert.Single(failed.Took!);
        Assert.Equal((failed.Failed, 1), (took.Check, took.ExitCode));
        var row = Assert.Single(Log(failing).State().LatestRun!.Checks, r => r.State == PlanCheckState.Failed);
        Assert.Equal((1, took.DurationMs), (row.ExitCode, row.DurationMs));
    }

    private sealed class Failing : ICommandRunner
    {
        private readonly SimulatedChecks _checks = new();

        public async Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken) =>
            await _checks.RunAsync(request, cancellationToken) with
            {
                ExitCode = 1,
                Output = new string('\n', CheckOutput.HeadKept) + "Program.cs(3,5): error CS1002: ; expected [/r/A.csproj]\n" + new string('\n', CheckOutput.TailKept) + "Build FAILED.\n\n    0 Warning(s)\n    1 Error(s)\n",
            };
    }
}
