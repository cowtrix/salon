using System.Text.Json;
using Salon.Core;

namespace Salon.Core.Tests;

public class PlanRecheckedAllTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private const string Commit = "3333333333334444";

    private static PlanState Fold(params PlanEvent[] then) => PlanState.Fold(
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
            Steps = [.. Plans.Read(One, "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.").Steps.Select(ApprovedStep.Of)],
            Budget = 1000,
            Territory = ["src/**"],
        },
        .. then.Select((e, index) => e with { Seq = index + 2, At = Noon }),
    ]);

    private static BranchRechecked Full(BranchFailure of, string? failed, string taskId = "", string? gate = null) =>
        new() { Of = of, Commit = Commit, Checks = ["build", "test"], All = true, TaskId = taskId, Failed = failed, Output = "said", Gate = gate };

    [Theory]
    [InlineData(BranchFailure.AfterTask, "t")]
    [InlineData(BranchFailure.AfterTakingIn, "")]
    [InlineData(BranchFailure.ForLanding, "")]
    public void A_full_run_raises_an_escalation_of_its_kind_where_none_stood_and_a_pass_ends_it(BranchFailure of, string taskId)
    {
        var failed = Fold(Full(of, "build", taskId));

        var raised = failed.FailureOf(of)!;
        Assert.Equal((Commit, taskId, "build", "said"), (raised.Commit, raised.TaskId, raised.Check, raised.Output));
        Assert.Equal(of == BranchFailure.ForLanding ? null : of == BranchFailure.AfterTask ? raised : null, failed.TaskEscalation);

        Assert.Null(Fold(Full(of, "build", taskId), Full(of, null, taskId)).Failing);
    }

    [Fact]
    public void A_full_run_of_a_landing_that_passes_shows_its_gate()
    {
        var shown = Fold(Full(BranchFailure.ForLanding, "test"), Full(BranchFailure.ForLanding, null, gate: "b"));

        Assert.Equal(new PlanLanding("b", Commit), shown.Landing);
        Assert.Null(shown.LandingEscalation);
    }

    [Fact]
    public void A_recheck_that_is_not_a_full_run_says_nothing_of_a_failure_that_does_not_stand()
    {
        var plain = Full(BranchFailure.AfterTakingIn, "build") with { All = false };

        Assert.Null(Fold(plain).Failing);
    }

    [Fact]
    public void A_log_written_before_full_runs_reads_as_not_one()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var read = JsonSerializer.Deserialize<PlanEvent>("""{"type":"branchRechecked","of":2,"commit":"c","checks":["build"]}""", options);

        Assert.False(Assert.IsType<BranchRechecked>(read).All);
        Assert.DoesNotContain("\"all\"", JsonSerializer.Serialize(read, options));
    }
}
