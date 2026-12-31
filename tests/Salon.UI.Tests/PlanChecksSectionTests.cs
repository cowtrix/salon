using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class PlanChecksSectionTests : BunitContext
{
    private static readonly DateTimeOffset Began = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

    private readonly Clock _clock = new() { Now = Began.AddMinutes(3) };

    public PlanChecksSectionTests() => Services.AddSingleton<IPageClock>(_clock);

    private sealed class Clock : IPageClock
    {
        public DateTimeOffset Now { get; set; }

        public IDisposable Every(TimeSpan period, Action tick) => new Ticking();

        private sealed class Ticking : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }

    private IRenderedComponent<PlanChecksSection> Draw(PlanChecksRun run) => Render<PlanChecksSection>(p => p.Add(x => x.Run, run));

    private static PlanChecksRun Landing(params PlanCheckRow[] rows) =>
        new("867d7771a2b3", BranchFailure.ForLanding, rows) { Gate = "b", At = Began };

    [Fact]
    public void A_carried_row_names_the_task_whose_check_step_passed_it_only_where_a_task_did()
    {
        var cut = Draw(new("a1b2c3d4e5f6", BranchFailure.AfterTask,
        [
            new PlanCheckRow("lint", PlanCheckState.Carried) { CarriedBy = new CarriedCheck("lint", "4c1f09d2e7b8", 1) { Task = "DEM-TK-4" } },
            new PlanCheckRow("format", PlanCheckState.Carried) { CarriedBy = new CarriedCheck("format", "59e2620f13aa", 3) },
        ])
        { TaskId = "DEM-TK-4", At = Began });

        var rows = cut.FindAll(".check.carried").Select(row => string.Join(' ', row.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))).ToList();
        Assert.Contains("passed in DEM-TK-4 at 4c1f09d, 1 path changed since", rows[0]);
        Assert.Contains("passed at 59e2620, 3 paths changed since", rows[1]);
        Assert.DoesNotContain("passed in", rows[1]);
    }

    [Theory]
    [InlineData(false, "No check was run: all skipped (nothing it reads changed)")]
    [InlineData(true, "No check was run: some carried, the rest skipped (nothing it reads changed)")]
    public void A_skipped_check_says_why_and_is_not_drawn_as_passed_and_a_run_of_none_does_not_say_passed(bool carried, string state)
    {
        PlanCheckRow[] rows = [new("test", PlanCheckState.Skipped)];
        if (carried)
        {
            rows = [new("build", PlanCheckState.Carried) { CarriedBy = new CarriedCheck("build", "59e2620f13aa", 3) }, .. rows];
        }

        var cut = Draw(Landing(rows) with { End = PlanRunEnd.Passed });

        var skipped = cut.Find(".check.skipped");
        Assert.Contains("skipped: nothing it reads changed", skipped.TextContent);
        Assert.DoesNotContain("passed", skipped.ClassList);
        Assert.Contains(state, cut.Find(".plan-checks-facts").TextContent);
        Assert.DoesNotContain("Passed", cut.Markup);
    }

    [Theory]
    [InlineData(true, false, "No check was run: carried")]
    [InlineData(false, true, "No check was run: skipped (nothing it reads changed)")]
    [InlineData(true, true, "No check was run: some carried, some skipped (nothing it reads changed)")]
    public void A_run_of_none_that_left_an_advisory_check_out_names_it_apart_and_does_not_say_all(bool carried, bool skipped, string state)
    {
        List<PlanCheckRow> rows = [];
        if (carried)
        {
            rows.Add(new("build", PlanCheckState.Carried) { CarriedBy = new CarriedCheck("build", "59e2620f13aa", 3) });
        }

        if (skipped)
        {
            rows.Add(new("test", PlanCheckState.Skipped));
        }

        var cut = Draw(Landing([.. rows]) with { End = PlanRunEnd.Passed, LeftOut = ["lint"] });

        Assert.Contains(state, cut.Find(".plan-checks-facts").TextContent);
        Assert.Equal("Advisory, not run on this commit: lint", cut.Find(".plan-checks-run > p.muted").TextContent.Trim());
        Assert.All(cut.FindAll(".check"), row => Assert.DoesNotContain("lint", row.TextContent));
        Assert.Equal(rows.Count, cut.FindAll(".check").Count);
    }

    [Fact]
    public void Only_a_check_kept_from_before_the_restart_says_so()
    {
        var cut = Draw(Landing(
            new PlanCheckRow("build", PlanCheckState.Passed) { ExitCode = 0, DurationMs = 4200, KeptFromBefore = true },
            new PlanCheckRow("test", PlanCheckState.Passed) { ExitCode = 0, DurationMs = 75_000 }));

        var rows = cut.FindAll(".check.passed").Select(row => row.TextContent).ToList();
        Assert.Contains("kept from before the restart", rows[0]);
        Assert.DoesNotContain("kept", rows[1]);
    }

    [Fact]
    public void A_merge_that_ran_nothing_shows_no_running_or_ran_text()
    {
        var cut = Draw(new("a1b2c3d4e5f6", BranchFailure.AfterTask,
        [
            new PlanCheckRow("lint", PlanCheckState.Carried) { CarriedBy = new CarriedCheck("lint", "4c1f09d2e7b8", 1) { Task = "DEM-TK-4" } },
        ])
        { TaskId = "DEM-TK-4", At = Began, End = PlanRunEnd.Passed });

        Assert.Contains("Merge of DEM-TK-4", cut.Markup);
        Assert.DoesNotContain("running", cut.Markup);
        Assert.Empty(cut.FindAll(".check.running, details.check"));
        Assert.DoesNotContain("for 3 min", cut.Markup);
    }

    [Fact]
    public void A_landing_part_way_shows_each_check_as_it_stands_in_order_with_how_long_the_running_one_has_run()
    {
        var cut = Draw(Landing(
            new PlanCheckRow("format", PlanCheckState.Carried) { CarriedBy = new CarriedCheck("format", "59e2620f13aa", 3) },
            new PlanCheckRow("build", PlanCheckState.Passed) { ExitCode = 0, DurationMs = 74_000 },
            new PlanCheckRow("process", PlanCheckState.Running),
            new PlanCheckRow("slow", PlanCheckState.ToRun)));

        Assert.Equal(["format", "build", "process", "slow"], cut.FindAll(".check b").Select(b => b.TextContent));
        Assert.Contains("carried", cut.Find(".check.carried").TextContent);
        Assert.Contains("3 paths changed since", cut.Find(".check.carried").TextContent);
        Assert.Contains("1m 14s", cut.Find("details.check.passed").TextContent);
        Assert.Contains("for 3 min", cut.Find(".check.running").TextContent);
        Assert.Contains("to run", cut.Find(".check.to-run").TextContent);
        Assert.Contains("Under way", cut.Markup);

        // The time run is as of the render.
        _clock.Now = Began.AddMinutes(65);
        cut.Render();
        Assert.Contains("for 1 h 5 min", cut.Find(".check.running").TextContent);
    }

    [Fact]
    public void A_check_that_waits_its_turn_is_not_drawn_as_running()
    {
        var cut = Draw(Landing(new PlanCheckRow("process", PlanCheckState.Waiting)));

        Assert.Contains("waiting its turn", cut.Find(".check.waiting").TextContent);
        Assert.Empty(cut.FindAll(".check.running"));
    }

    [Fact]
    public void A_failed_landing_opens_the_failed_check_with_its_report_output_and_both_runs_and_says_the_rest_were_not_run()
    {
        var cut = Draw(Landing(
            new PlanCheckRow("build", PlanCheckState.Passed) { ExitCode = 0, DurationMs = 74_000 },
            new PlanCheckRow("test", PlanCheckState.Failed)
            {
                ExitCode = 1,
                DurationMs = 431_000,
                Output = "the whole log",
                Report = new FailureReport("1 of 88 tests failed", "1 failed"),
                Errors = "CS0103: no such name",
                Rerun = new CheckRerun { Check = "test", First = "first said", Second = "second said" },
            },
            new PlanCheckRow("process", PlanCheckState.ToRun)) with { End = PlanRunEnd.Failed });

        var failed = cut.Find("details.check.failed");
        Assert.True(failed.HasAttribute("open"));
        Assert.Contains("exit 1", failed.TextContent);
        Assert.Contains("7m 11s", failed.TextContent);
        Assert.Contains("1 of 88 tests failed", failed.TextContent);
        Assert.Contains("CS0103: no such name", failed.TextContent);
        Assert.Contains("the whole log", failed.TextContent);
        var runs = cut.Find("details.check-runs");
        Assert.Contains("first said", runs.TextContent);
        Assert.Contains("second said", runs.TextContent);
        Assert.False(cut.Find("details.check.passed").HasAttribute("open"));
        Assert.Contains("not run", cut.Find(".check.to-run").TextContent);
        Assert.Contains("Failed", cut.Find(".plan-checks-facts").TextContent);
    }

    [Theory]
    [InlineData(AdvisedOutcome.Passed, PlanCheckState.Passed, 0, "passed")]
    [InlineData(AdvisedOutcome.Failed, PlanCheckState.Failed, 1, "failed")]
    [InlineData(AdvisedOutcome.TimedOut, PlanCheckState.Failed, -1, "timed out")]
    public void An_advisory_check_says_how_it_ended_and_that_it_does_not_hold_the_gate(AdvisedOutcome outcome, PlanCheckState state, int code, string said)
    {
        var failed = state == PlanCheckState.Failed;
        var cut = Draw(Landing(
            new PlanCheckRow("test", PlanCheckState.Failed) { ExitCode = 1, DurationMs = 74_000 },
            new PlanCheckRow("browser", state)
            {
                Advisory = outcome,
                ExitCode = code,
                DurationMs = 431_000,
                Output = failed ? "the whole log" : "",
                Report = failed ? new FailureReport("1 of 12 tests failed", "1 failed") : null,
            }) with { End = PlanRunEnd.Passed });

        var checks = cut.FindAll("details.check");
        var advisory = checks[1];
        var summary = advisory.QuerySelector("summary")!.TextContent;
        Assert.Equal(said, advisory.QuerySelector(".word")!.TextContent);
        Assert.Contains("7m 11s", summary);
        Assert.Contains("does not hold the gate", summary);
        Assert.DoesNotContain("exit -1", summary);
        Assert.Equal(failed, advisory.HasAttribute("open"));
        Assert.Equal(failed, advisory.TextContent.Contains("1 of 12 tests failed"));
        Assert.Equal(failed, advisory.TextContent.Contains("the whole log"));
        Assert.DoesNotContain("does not hold the gate", checks[0].TextContent);
    }

    [Theory]
    [InlineData(BranchFailure.AfterTask, "r1", null, "r1")]
    [InlineData(BranchFailure.AfterTakingIn, "", "fa03c1490d2e", "fa03c14")]
    public void A_run_says_why_it_ran_and_a_landing_names_its_gate(BranchFailure why, string task, string? from, string said)
    {
        var cut = Draw(new PlanChecksRun("867d7771a2b3", why, []) { TaskId = task, From = from, At = Began });

        Assert.Contains(said, cut.Find(".plan-checks-facts").TextContent);
        Assert.DoesNotContain("Gate", cut.Find(".plan-checks-facts").TextContent);
        Assert.Contains("Gate", Draw(Landing()).Find(".plan-checks-facts").TextContent);
    }
}
