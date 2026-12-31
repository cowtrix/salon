using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class PlanChecksRunTests
{
    private const string Commit = "867d7771a2b3";
    private const string Earlier = "fa03c1490d2e";

    private static readonly DateTimeOffset Noon = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private static ChecksBegun Landing(IReadOnlyList<string> passed, bool awaitsTurn = false, IReadOnlyList<CheckTook>? took = null) =>
        new()
        {
            Commit = Commit, Checks = ["build", "test", "process", "lint"], Passed = passed, Why = BranchFailure.ForLanding, Gate = "b",
            Took = took, AwaitsTurn = awaitsTurn,
        };

    private static PlanState Fold(params PlanEvent[] events) => PlanState.Fold(events.Select((e, i) => e with { Seq = i + 1, At = Noon }));

    private static IReadOnlyList<(string, PlanCheckState)> Rows(PlanChecksRun run) => [.. run.Checks.Select(row => (row.Name, row.State))];

    [Fact]
    public void A_landing_part_way_says_which_checks_passed_which_runs_which_waits_and_which_is_still_to_run()
    {
        var run = Fold(Landing(["build"], took: [new CheckTook("build", 0, 4200)])).LatestRun!;

        Assert.Equal([("build", PlanCheckState.Passed), ("test", PlanCheckState.Running), ("process", PlanCheckState.ToRun), ("lint", PlanCheckState.ToRun)], Rows(run));
        Assert.Equal((Commit, BranchFailure.ForLanding, "b", true), (run.Commit, run.Why, run.Gate, run.UnderWay));
        Assert.Equal((0, 4200L), (run.Checks[0].ExitCode, run.Checks[0].DurationMs));
        Assert.Null(run.Checks[1].DurationMs);
        Assert.Equal(PlanCheckState.Waiting, Fold(Landing(["build"], awaitsTurn: true)).LatestRun!.Checks[1].State);
    }

    [Fact]
    public void A_run_that_failed_keeps_the_output_report_and_errors_of_the_check_and_leaves_the_rest_to_run()
    {
        var report = new FailureReport("full", "brief");
        var run = Fold(
            Landing(["build"]),
            new LandingChecked
            {
                Gate = "b", Commit = Commit, Failed = "test", Passed = ["build"], Output = "the end", Report = report, Errors = "first error",
                FailedTests = ["T.One"], Took = [new CheckTook("build", 0, 1000), new CheckTook("test", 1, 9000)],
            }).LatestRun!;

        Assert.Equal(PlanRunEnd.Failed, run.End);
        Assert.Equal([("build", PlanCheckState.Passed), ("test", PlanCheckState.Failed), ("process", PlanCheckState.ToRun), ("lint", PlanCheckState.ToRun)], Rows(run));
        var failed = run.Checks[1];
        Assert.Equal(("the end", report, "first error", 1, 9000L), (failed.Output, failed.Report, failed.Errors, failed.ExitCode, failed.DurationMs));
        Assert.Equal(["T.One"], failed.FailedTests);
    }

    [Fact]
    public void A_carried_check_says_what_carried_it_and_runs_nothing()
    {
        var carried = new CarriedCheck("build", Earlier, 3);
        var run = Fold(
            Landing(["test"]) with { Checks = ["test", "process"], Carried = [carried] },
            new LandingChecked { Gate = "b", Commit = Commit, Passed = ["test", "process"], Carried = [carried] }).LatestRun!;

        Assert.Equal([("build", PlanCheckState.Carried), ("test", PlanCheckState.Passed), ("process", PlanCheckState.Passed)], Rows(run));
        Assert.Equal((carried, PlanRunEnd.Passed), (run.Checks[0].CarriedBy, run.End));
        Assert.Null(run.Checks[0].DurationMs);
    }

    [Fact]
    public void A_run_where_every_check_is_carried_is_the_latest_though_none_began()
    {
        var carried = new CarriedCheck("build", Earlier, 1);

        var run = Fold(new BranchChecked { Commit = Commit, Carried = [carried] }).LatestRun!;

        Assert.Equal([("build", PlanCheckState.Carried)], Rows(run));
        Assert.Equal(BranchFailure.AfterTakingIn, run.Why);
    }

    [Fact]
    public void A_skipped_check_has_a_row_of_its_own_while_the_run_is_under_way_and_after_it_and_is_never_passed()
    {
        var carried = new CarriedCheck("build", Earlier, 1);
        var begun = Landing([]) with { Checks = ["process"], Carried = [carried], Skipped = ["test"] };
        var ended = new LandingChecked { Gate = "b", Commit = Commit, Passed = ["process"], Carried = [carried], Skipped = ["test"] };
        IReadOnlyList<(string, PlanCheckState)> rows = [("build", PlanCheckState.Carried), ("test", PlanCheckState.Skipped)];

        var under = Fold(begun).LatestRun!;
        var run = Fold(begun, ended).LatestRun!;
        var none = Fold(new BranchChecked { Commit = Commit, Carried = [carried], Skipped = ["test"] }).LatestRun!;

        Assert.Equal([.. rows, ("process", PlanCheckState.Running)], Rows(under));
        Assert.Equal([.. rows, ("process", PlanCheckState.Passed)], Rows(run));
        Assert.Equal((false, true), (run.NoneRan, none.NoneRan));
        Assert.Equal(rows, Rows(none));
    }

    [Fact]
    public void A_run_that_left_an_advisory_check_out_and_ran_none_says_so_and_names_the_one_left_out()
    {
        var landing = new LandingChecked { Gate = "b", Commit = Commit, Skipped = ["test"], LeftOut = ["lint"] };

        var run = Fold(landing).LatestRun!;

        Assert.Equal((true, true), (run.NoneRan, CarriedRun.Of(landing).NoneRan));
        Assert.Equal([("test", PlanCheckState.Skipped)], Rows(run));
        Assert.Equal(["lint"], run.LeftOut);
    }

    [Fact]
    public void A_recheck_of_a_failed_check_still_names_the_advisory_check_left_out()
    {
        var failed = new LandingChecked { Gate = "b", Commit = Commit, Failed = "process", LeftOut = ["lint"] };
        var recheck = new ChecksBegun { Commit = Commit, Checks = ["process"], Why = BranchFailure.ForLanding, Gate = "b", Rechecked = true };
        var passed = new BranchRechecked { Of = BranchFailure.ForLanding, Commit = Commit, Checks = ["process"], Passed = ["process"] };

        Assert.Equal(["lint"], Fold(failed, recheck).LatestRun!.LeftOut);
        Assert.Equal(["lint"], Fold(failed, recheck, passed).LatestRun!.LeftOut);
    }

    [Fact]
    public void A_carried_check_is_listed_as_carried_no_more_once_a_recheck_of_every_check_has_run_it()
    {
        var failed = new LandingChecked { Gate = "b", Commit = Commit, Failed = "process", Carried = [new CarriedCheck("build", Earlier, 1)] };
        var passed = new BranchRechecked { Of = BranchFailure.ForLanding, Commit = Commit, Checks = ["build", "process"], Passed = ["build", "process"], All = true };

        Assert.Equal(["build"], Fold(failed).CarriedAt(BranchFailure.ForLanding, Commit)!.Checks.Select(check => check.Check));
        Assert.Equal([], Fold(failed, passed).CarriedAt(BranchFailure.ForLanding, Commit)?.Checks ?? []);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_recheck_leaves_a_skipped_check_as_it_was_unless_it_asked_for_every_check(bool all)
    {
        IReadOnlyList<string> asked = all ? ["test", "process"] : ["process"];
        var failed = new LandingChecked { Gate = "b", Commit = Commit, Failed = "process", Skipped = ["test"] };
        var recheck = new ChecksBegun { Commit = Commit, Checks = asked, Why = BranchFailure.ForLanding, Gate = "b", Rechecked = true };
        var passed = new BranchRechecked { Of = BranchFailure.ForLanding, Commit = Commit, Checks = asked, Passed = asked, All = all };
        var test = all ? PlanCheckState.Passed : PlanCheckState.Skipped;

        var under = Fold(failed, recheck).LatestRun!;
        var ended = Fold(failed, recheck, passed);

        Assert.Equal(all ? PlanCheckState.Running : PlanCheckState.Skipped, Assert.Single(under.Checks, row => row.Name == "test").State);
        Assert.Equal(test, Assert.Single(ended.LatestRun!.Checks, row => row.Name == "test").State);
        // What the plan keeps of the landing says the same.
        Assert.Equal(all ? [] : ["test"], ended.CarriedAt(BranchFailure.ForLanding, Commit)?.Skipped ?? []);
    }

    [Fact]
    public void A_check_run_again_shows_both_runs_and_a_recheck_keeps_what_the_run_before_it_passed()
    {
        var rerun = new CheckRerun { Check = "test", First = "one", Second = "two" };
        var failedTwice = new LandingChecked { Gate = "b", Commit = Commit, Failed = "test", Passed = ["build"], Output = "two", Rerun = rerun };
        var recheck = new ChecksBegun { Commit = Commit, Checks = ["test", "process", "lint"], Why = BranchFailure.ForLanding, Gate = "b", Rechecked = true };
        var passedUnchanged = new CheckPassedUnchanged { Commit = Commit, Rerun = rerun };

        Assert.Equal(rerun, Fold(Landing(["build"]), failedTwice).LatestRun!.Checks[1].Rerun);
        var under = Fold(Landing(["build"]), failedTwice, recheck).LatestRun!;
        Assert.Equal([("build", PlanCheckState.Passed), ("test", PlanCheckState.Running), ("process", PlanCheckState.ToRun), ("lint", PlanCheckState.ToRun)], Rows(under));
        Assert.True(under.Rechecked);

        var ended = Fold(
            Landing(["build"]), failedTwice, recheck, passedUnchanged,
            new BranchRechecked { Of = BranchFailure.ForLanding, Commit = Commit, Checks = ["test", "process", "lint"], Passed = ["test", "process", "lint"] }).LatestRun!;

        Assert.Equal([("build", PlanCheckState.Passed), ("test", PlanCheckState.Passed), ("process", PlanCheckState.Passed), ("lint", PlanCheckState.Passed)], Rows(ended));
        Assert.Equal((rerun, PlanRunEnd.Passed, "b"), (ended.Checks[1].Rerun, ended.End, ended.Gate));
        Assert.True(ended.Checks[1].PassedUnchanged);
    }

    [Fact]
    public void A_run_stays_the_latest_until_a_later_one_begins_and_a_cut_off_run_has_nothing_running()
    {
        var done = Fold(Landing(["build"]), new LandingChecked { Gate = "b", Commit = Commit, Passed = ["build"] }, new LandingMerged { Gate = "b", Commit = Commit, From = Earlier });
        var cut = Fold(Landing(["build"]), new ChecksCutOff { Commit = Commit }).LatestRun!;
        var next = Fold(Landing(["build"]), new LandingChecked { Gate = "b", Commit = Commit, Passed = ["build"] }, Landing([]) with { Commit = Earlier }).LatestRun!;

        Assert.Equal(PlanRunEnd.Passed, done.LatestRun!.End);
        Assert.Equal(PlanRunEnd.Stopped, cut.End);
        Assert.Equal([("build", PlanCheckState.Passed), ("test", PlanCheckState.ToRun), ("process", PlanCheckState.ToRun), ("lint", PlanCheckState.ToRun)], Rows(cut));
        Assert.Equal((Earlier, true), (next.Commit, next.UnderWay));
    }

    [Fact]
    public void A_log_written_before_the_time_and_exit_code_were_recorded_reads_with_none()
    {
        const string begun = """{"type":"checksBegun","commit":"867d777","checks":["build","test"],"passed":["build"],"why":0,"taskId":"t","seq":1,"at":"2026-12-17T12:00:00+00:00"}""";
        const string ended = """{"type":"branchChecked","commit":"867d777","taskId":"t","failed":"test","passed":["build"],"output":"the end","seq":2,"at":"2026-12-17T12:01:00+00:00"}""";
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        var reads = new[] { begun, ended }.Select(line => JsonSerializer.Deserialize<PlanEvent>(line, options)!).ToList();
        var under = PlanState.Fold(reads.Take(1)).LatestRun!;
        var run = PlanState.Fold(reads).LatestRun!;

        Assert.Equal([("build", PlanCheckState.Passed), ("test", PlanCheckState.Running)], Rows(under));
        Assert.Equal([("build", PlanCheckState.Passed), ("test", PlanCheckState.Failed)], Rows(run));
        Assert.All(run.Checks, row => Assert.Equal((null, null), (row.ExitCode, row.DurationMs)));
        Assert.Equal(("the end", BranchFailure.AfterTask, "t"), (run.Checks[1].Output, run.Why, run.TaskId));
    }

    [Fact]
    public void A_log_written_before_waits_were_recorded_reads_a_took_with_no_wait_and_a_new_one_keeps_its_wait()
    {
        const string old = """{"type":"branchChecked","commit":"867d777","passed":["build"],"took":[{"check":"build","exitCode":0,"durationMs":4200}],"seq":1,"at":"2026-12-17T12:01:00+00:00"}""";
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var shares = new WaitShares(0, 700, 300);
        PlanEvent waited = new BranchChecked { Commit = Commit, Passed = ["build"], Took = [new CheckTook("build", 0, 12, 1000, shares)], Seq = 1, At = Noon };

        var before = PlanState.Fold([JsonSerializer.Deserialize<PlanEvent>(old, options)!]).LatestRun!.Checks[0];
        var after = PlanState.Fold([JsonSerializer.Deserialize<PlanEvent>(JsonSerializer.Serialize(waited, options), options)!]).LatestRun!.Checks[0];

        Assert.Equal(4200L, before.DurationMs);
        Assert.Null(before.WaitedMs);
        Assert.Null(before.WaitedFor);
        Assert.Equal(12L, after.DurationMs);
        Assert.Equal(1000L, after.WaitedMs);
        Assert.Equal(shares, after.WaitedFor);
    }

    [Fact]
    public void What_a_check_took_survives_the_log_and_an_unrecorded_one_is_left_out_of_it()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        PlanEvent with = new BranchChecked { Commit = Commit, Passed = ["build"], Took = [new CheckTook("build", 0, 12)], Seq = 1, At = Noon };
        PlanEvent without = new BranchChecked { Commit = Commit, Passed = ["build"], Seq = 1, At = Noon };

        var read = PlanState.Fold([JsonSerializer.Deserialize<PlanEvent>(JsonSerializer.Serialize(with, options), options)!]).LatestRun!;

        Assert.Equal(12L, read.Checks[0].DurationMs);
        Assert.DoesNotContain("took", JsonSerializer.Serialize(without, options));
    }
}
