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
    public void A_begin_says_which_checks_passed_and_which_runs_since_when()
    {
        var state = Fold(Begun(), Begun("build"));

        Assert.Equal("Checking on 867d777: build passed, process running since 00:46", state.Checking!.Said("00:46"));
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
    public void The_first_errors_are_found_at_the_start_of_a_long_output()
    {
        var config = new SalonConfig
        {
            Checks = new Dictionary<string, string> { ["build"] = "dotnet build" },
            CheckReaders = new Dictionary<string, string?> { ["build"] = DotnetBuildReader.ReaderName },
        };
        var output = "Program.cs(3,5): error CS1002: ; expected [/r/A.csproj]\n" + new string('\n', 9000) + "Build FAILED.\n\n    0 Warning(s)\n    1 Error(s)\n";

        Assert.Contains("CS1002: ; expected", ReportText.FirstErrors(config, "build", output));
        Assert.Null(ReportText.FirstErrors(config, "other", output));
    }
}
