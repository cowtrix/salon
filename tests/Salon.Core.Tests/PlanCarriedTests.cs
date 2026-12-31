using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class PlanCarriedTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Text = """
        - [x] [[a]] One.
        - [ ] [[b]] {after a; gate} Land.
        """;

    private const string Earlier = "1111111111112222";
    private const string Commit = "3333333333334444";

    private static readonly CarriedCheck Build = new("build", Earlier, 1);
    private static readonly CarriedCheck Process = new("process", Earlier, 2);

    private static PlanDocument Document => Plans.Read(One, Text);

    private static PlanEvent[] Log(params PlanEvent[] then) =>
    [
        new PlanApproved
        {
            Seq = 1,
            At = Noon,
            Plan = One.ToString(),
            Branch = One.Branch,
            Document = "docs/salon/plans/TST-PL-1.md",
            Base = "c0",
            Into = "main",
            Steps = [.. Document.Steps.Select(ApprovedStep.Of)],
            Budget = 1000,
            Territory = ["src/**"],
        },
        .. then.Select((e, index) => e with { Seq = index + 2, At = Noon }),
    ];

    private static string Summary(params PlanEvent[] then) => PlanSummary.Write(One, Log(then), Document, new PlanSpent(0, 0, 1000), new Dictionary<string, long>(), new Dictionary<string, IReadOnlyList<FrictionItem>>());

    private static PlanLandingView Landing(params PlanEvent[] then) => PlanView.Of(Document, PlanState.Fold(Log(then)), "", tip: Commit).Landing!;

    [Fact]
    public void The_summary_names_what_a_landing_carried_with_the_commit_each_passed_at()
    {
        var summary = Summary(new LandingChecked { Gate = "b", Commit = Commit, Passed = ["test"], Carried = [Build, Process] });

        Assert.Contains(
            "## Landings\n\n- 2026-11-30T12:00:00Z gate b: checks at 333333333333. Carried, not run there: 'build' passed at 111111111111 (1 path changed since); 'process' passed at 111111111111 (2 paths changed since).\n",
            summary);
    }

    [Fact]
    public void The_summary_says_where_no_check_of_a_landing_was_run()
    {
        var summary = Summary(new LandingChecked { Gate = "b", Commit = Commit, Carried = [Build] });

        Assert.Contains("gate b: checks at 333333333333. No check was run there. Carried: 'build' passed at 111111111111 (1 path changed since).", summary);
    }

    private static AdvisedCheck Advised(AdvisedOutcome outcome) => new(outcome, new CheckTook("process", outcome == AdvisedOutcome.Passed ? 0 : 1, 100));

    [Theory]
    [InlineData(AdvisedOutcome.Failed, "failed")]
    [InlineData(AdvisedOutcome.TimedOut, "timed out")]
    public void The_summary_names_an_advisory_check_that_did_not_pass_though_nothing_was_carried(AdvisedOutcome outcome, string said)
    {
        var summary = Summary(new LandingChecked { Gate = "b", Commit = Commit, Passed = ["build"], Advised = [Advised(outcome)] });

        Assert.Contains($"## Landings\n\n- 2026-11-30T12:00:00Z gate b: checks at 333333333333. The advisory check 'process' {said}, which did not hold the gate.\n", summary);
        Assert.Contains($"## Friction\n\n- The advisory check 'process' {said} for the landing at gate b, which did not hold the gate.\n", summary);
    }

    [Fact]
    public void The_summary_names_an_advisory_check_that_did_not_pass_on_asking_again()
    {
        var summary = Summary(new BranchRechecked { Of = BranchFailure.ForLanding, Commit = Commit, Gate = "b", Checks = ["process", "test"], Passed = ["test"], Advised = [Advised(AdvisedOutcome.Failed)] });

        Assert.Contains("- 2026-11-30T12:00:00Z gate b: checks run again at 333333333333. The advisory check 'process' failed, which did not hold the gate.\n", summary);
        Assert.Contains("- The check 'test' was run again on asking, and passed. The advisory check 'process' failed, which did not hold the gate.\n", summary);
    }

    [Fact]
    public void A_landing_where_an_advisory_check_ran_is_not_one_where_no_check_ran()
    {
        LandingChecked ran = new() { Gate = "b", Commit = Commit, Carried = [Build], Advised = [Advised(AdvisedOutcome.Passed)] };

        Assert.DoesNotContain("No check was run there", Summary(ran));
        Assert.False(Landing(ran).Carried!.NoneRan);
    }

    [Fact]
    public void A_landing_logged_without_advisory_checks_reads_and_is_written_as_it_was()
    {
        const string line = """{"type":"landingChecked","gate":"b","commit":"3333333333334444","passed":["build"],"seq":1,"at":"2026-11-30T12:00:00+00:00"}""";

        var read = Assert.IsType<LandingChecked>(JsonSerializer.Deserialize<PlanEvent>(line, new JsonSerializerOptions(JsonSerializerDefaults.Web))!);

        Assert.Null(read.Advised);
        Assert.DoesNotContain("advised", JsonSerializer.Serialize(read, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }

    [Fact]
    public void The_summary_names_what_was_carried_after_a_taking_in()
    {
        var summary = Summary(new BranchChecked { Commit = Commit, Failed = "test", Carried = [Build] });

        Assert.Contains("## Carried after taking in\n\n- 2026-11-30T12:00:00Z checks at 333333333333, where 'test' failed. Carried, not run there: 'build' passed at 111111111111", summary);
    }

    [Fact]
    public void Nothing_is_said_of_carrying_where_every_check_ran()
    {
        LandingChecked ran = new() { Gate = "b", Commit = Commit, Passed = ["build", "process"] };

        Assert.DoesNotContain("arried", Summary(new BranchChecked { Commit = Commit, Passed = ["build"] }, ran));
        Assert.Null(Landing(ran).Carried);
    }

    [Fact]
    public void A_landing_shows_what_was_carried_and_whether_anything_ran()
    {
        var some = Landing(new LandingChecked { Gate = "b", Commit = Commit, Passed = ["test"], Carried = [Build] }).Carried!;
        Assert.Equal([Build], some.Checks);
        Assert.False(some.NoneRan);

        var all = Landing(new LandingChecked { Gate = "b", Commit = Commit, Carried = [Build, Process] }).Carried!;
        Assert.Equal([Build, Process], all.Checks);
        Assert.True(all.NoneRan);
    }

    [Fact]
    public void A_landing_shown_on_asking_again_keeps_what_the_failed_run_carried()
    {
        var carried = Landing(
            new LandingChecked { Gate = "b", Commit = Commit, Failed = "test", Carried = [Build] },
            new BranchRechecked { Of = BranchFailure.ForLanding, Commit = Commit, Checks = ["test"], Passed = ["test"], Gate = "b" }).Carried!;

        Assert.Equal([Build], carried.Checks);
        Assert.False(carried.NoneRan);
    }

    [Fact]
    public void What_was_carried_to_another_commit_or_to_the_branch_is_not_a_landings()
    {
        var landing = Landing(
            new LandingChecked { Gate = "b", Commit = Commit, Passed = ["build"] },
            new LandingChecked { Gate = "b", Commit = Earlier, Failed = "test", Carried = [Build] },
            new BranchChecked { Commit = Commit, Carried = [Process] },
            new LandingApproved { Gate = "b", Commit = Commit });

        Assert.Null(landing.Carried);
    }

    [Fact]
    public void A_log_from_before_a_carry_named_its_task_reads_and_folds_as_it_did()
    {
        const string line = """{"type":"branchChecked","commit":"3333333333334444","taskId":"TK-1","carried":[{"check":"build","from":"1111111111112222","changed":1}],"seq":1,"at":"2026-11-30T12:00:00+00:00"}""";

        var read = Assert.IsType<BranchChecked>(JsonSerializer.Deserialize<PlanEvent>(line, new JsonSerializerOptions(JsonSerializerDefaults.Web))!);

        Assert.Null(read.Carried[0].Task);
        Assert.Equal("'build' passed at 111111111111 (1 path changed since)", read.Carried[0].Said());
        Assert.Equal([Build], PlanState.Fold([read]).CarriedAt(BranchFailure.AfterTask, Commit)!.Checks);
        Assert.DoesNotContain("\"task\"", JsonSerializer.Serialize(read, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }

    [Fact]
    public void A_carry_from_a_tasks_check_step_names_the_task()
    {
        Assert.Equal("'build' passed at 111111111111 in task TK-2's check step (1 path changed since)", (Build with { Task = "TK-2" }).Said());
    }

    [Fact]
    public void What_a_tasks_merge_carried_is_found_by_the_commit_and_by_no_other()
    {
        var state = PlanState.Fold(Log(new BranchChecked { Commit = Commit, TaskId = "TK-1", Passed = ["test"], Carried = [Build] }));

        Assert.Equal([Build], state.CarriedAt(BranchFailure.AfterTask, Commit)!.Checks);
        Assert.Null(state.CarriedAt(BranchFailure.AfterTask, Earlier));
        Assert.Null(state.CarriedAt(BranchFailure.AfterTakingIn, Commit));
    }

    [Fact]
    public void The_summary_says_no_check_ran_after_a_task_and_names_its_source_task()
    {
        var summary = Summary(new BranchChecked { Commit = Commit, TaskId = "TK-1", Carried = [Build with { Task = "TK-2" }] });

        Assert.Contains("## Carried after a task's merge\n\n- 2026-11-30T12:00:00Z checks of task TK-1's merge at 333333333333. No check was run there. Carried: 'build' passed at 111111111111 in task TK-2's check step (1 path changed since).", summary);
    }

    [Fact]
    public void A_tasks_carry_is_never_listed_as_carried_after_taking_in_and_a_taking_ins_still_is()
    {
        var task = Summary(new BranchChecked { Commit = Commit, TaskId = "TK-1", Carried = [Build] });
        Assert.DoesNotContain("Carried after taking in", task);

        var tookIn = Summary(new BranchChecked { Commit = Commit, Carried = [Build] });
        Assert.Contains("## Carried after taking in", tookIn);
        Assert.DoesNotContain("Carried after a task's merge", tookIn);
    }

    [Fact]
    public void Two_readings_of_a_landing_are_the_same_only_where_they_carried_the_same()
    {
        LandingChecked Checked(CarriedCheck carried) => new() { Gate = "b", Commit = Commit, Carried = [carried] };

        Assert.True(Landing(Checked(Build)).Same(Landing(Checked(Build with { }))));
        Assert.False(Landing(Checked(Build)).Same(Landing(Checked(Process))));
        Assert.False(Landing(Checked(Build)).Same(Landing(new LandingChecked { Gate = "b", Commit = Commit, Passed = ["build"] })));
        Assert.False(Landing(Checked(Build) with { Skipped = ["test"] }).Same(Landing(Checked(Build) with { Skipped = ["process"] })));
    }
}
