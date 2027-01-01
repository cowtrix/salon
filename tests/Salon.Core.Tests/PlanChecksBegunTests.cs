using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class PlanChecksBegunTests
{
    private const string Commit = "867d7771a2b3";
    private const string Moved = "fa03c1490d2e";

    private static readonly DateTimeOffset Noon = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private static ChecksBegun Begun(params string[] passed) =>
        new() { Commit = Commit, Checks = ["build", "process"], Passed = passed, Why = BranchFailure.ForLanding, Gate = "b" };

    private static PlanState Fold(params PlanEvent[] events) => PlanState.Fold(events.Select((e, i) => e with { Seq = i + 1, At = Noon }));

    [Fact]
    public void A_later_begin_says_which_check_the_run_is_at()
    {
        var state = Fold(Begun(), Begun("build"));

        Assert.Equal("process", state.Checking!.Running);
    }

    [Fact]
    public void A_result_or_a_cut_off_ends_what_began_on_its_commit_and_no_other()
    {
        Assert.Null(Fold(Begun(), new LandingChecked { Gate = "b", Commit = Commit }).Checking);
        Assert.Null(Fold(Begun(), new ChecksCutOff { Commit = Commit }).Checking);
        Assert.NotNull(Fold(Begun(), new ChecksCutOff { Commit = Moved }).Checking);
    }

    [Fact]
    public void A_landing_that_goes_round_again_names_the_commit_that_sent_it()
    {
        var tookIn = Fold(
            new LandingChecked { Gate = "b", Commit = Commit },
            new LandingApproved { Gate = "b", Commit = Commit },
            new BranchTookIn { From = Moved, Commit = "1111111aaaa" });
        var moved = Fold(Begun(), new ChecksStopped { Gate = "b", Commit = Commit, MovedTo = Moved, Ended = true });

        Assert.Equal("Started again: main moved (fa03c14).", tookIn.Restarted!.Said("main"));
        Assert.Equal("Started again: the branch moved (fa03c14).", moved.Restarted!.Said("main"));
        Assert.Equal("Result on 867d777 dropped: the branch moved (fa03c14).", PlanChecksText.Dropped(moved.DroppedRun!));
        Assert.Null(moved.Checking);
        Assert.Null(Fold(Begun(), new LandingMerged { Gate = "b", Commit = Commit, From = Moved }).Restarted);
    }

    [Fact]
    public void A_landing_that_goes_round_again_is_not_told_twice_where_why_the_gate_asks_again_says_it()
    {
        var merged = Fold(
            new LandingChecked { Gate = "b", Commit = Commit },
            new LandingApproved { Gate = "b", Commit = Commit },
            new TaskMerged { TaskId = "t", Commit = Moved });

        Assert.NotNull(merged.Restarted);
        Assert.Equal(AsksAgainWhy.Merged, merged.AsksAgain!.Why);
        Assert.Null(PlanChecksView.Of(merged)?.Restarted);
    }

    [Fact]
    public void A_log_written_before_these_records_reads_and_folds()
    {
        const string line = """{"type":"checksStopped","gate":"b","commit":"867d777","movedTo":"fa03c14","seq":1,"at":"2026-12-04T12:00:00+00:00"}""";

        var read = JsonSerializer.Deserialize<PlanEvent>(line, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var state = PlanState.Fold([read]);

        Assert.False(Assert.IsType<ChecksStopped>(read).Ended);
        Assert.Null(state.Checking);
        Assert.Equal("Started again: the branch moved (fa03c14).", state.Restarted!.Said("main"));
    }

    [Fact]
    public void A_report_is_made_of_all_of_a_long_output_and_none_where_the_check_has_no_reader()
    {
        var config = new SalonConfig
        {
            Checks = new Dictionary<string, string> { ["build"] = "dotnet build" },
            CheckReaders = new Dictionary<string, string?> { ["build"] = DotnetBuildReader.ReaderName },
        };
        var output = "Program.cs(3,5): error CS1002: ; expected [/r/A.csproj]\n" + new string('\n', 9000) + "Build FAILED.\n\n    0 Warning(s)\n    1 Error(s)\n";

        var report = FailureReport.Of(config, "build", output)!;

        Assert.Contains("CS1002", report.Full);
        Assert.Contains("CS1002", report.Brief);
        Assert.Null(FailureReport.Of(config, "other", output));
        Assert.Null(FailureReport.Of(null, "build", output));
    }

    [Fact]
    public void A_log_written_with_the_first_errors_and_no_report_reads_folds_and_is_told()
    {
        const string line = """{"type":"branchChecked","commit":"867d777","taskId":"t","failed":"build","output":"the end","errors":"the first error","seq":1,"at":"2026-12-04T12:00:00+00:00"}""";

        var read = JsonSerializer.Deserialize<PlanEvent>(line, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        var failing = PlanState.Fold([read]).TaskEscalation!;

        Assert.Null(failing.Report);
        Assert.Equal("The first errors it found:\n\n~~~\nthe first error\n~~~\n\nWhat it printed:\n\n~~~\nthe end\n~~~", FailedCheckText.ForMend(failing));
    }

    [Fact]
    public void A_report_survives_the_log()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        PlanEvent written = new BranchChecked { Commit = Commit, TaskId = "t", Failed = "test", Output = "x", Report = new FailureReport("full", "brief"), Seq = 1, At = Noon };

        var read = JsonSerializer.Deserialize<PlanEvent>(JsonSerializer.Serialize(written, options), options)!;

        Assert.Equal(new FailureReport("full", "brief"), PlanState.Fold([read]).TaskEscalation!.Report);
    }

    [Fact]
    public void The_owner_is_told_less_of_a_failed_check_than_its_mend()
    {
        var config = new SalonConfig { CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName } };
        var tests = string.Concat(Enumerable.Range(1, 15).Select(i => $"  Failed T.Test{i} [1 ms]\n  Error Message:\n   {new string('m', 400)}\n"));
        var output = $"The first line of the run\n{tests}{new string('\n', 30_000)}Failed!  - Failed:    15, Passed:    1, Skipped:     0, Total:    16, Duration: 1 s - T.dll (net10.0)";
        var failing = new BranchEscalation(Commit, "t", "test", CheckOutput.Kept(output)) { Report = FailureReport.Of(config, "test", output) };

        var mend = FailedCheckText.ForMend(failing);
        var owner = FailedCheckText.ForOwner(failing);

        Assert.All([mend, owner], text =>
        {
            Assert.Contains("T.Test1", text);
            Assert.Contains("The first line of the run", text);
            Assert.Contains("[the middle of the output is removed here]", text);
            Assert.Contains("Failed!  - Failed:    15", text);
        });
        Assert.True(owner.Length <= ReportText.BriefLimit + FailedCheckText.OwnerHeadShown + FailedCheckText.OwnerTailShown + 200, $"{owner.Length}");
        Assert.True(owner.Length < mend.Length, $"{owner.Length} {mend.Length}");
    }
}
