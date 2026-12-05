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
    public void Two_readings_of_a_landing_are_the_same_only_where_they_carried_the_same()
    {
        LandingChecked Checked(CarriedCheck carried) => new() { Gate = "b", Commit = Commit, Carried = [carried] };

        Assert.True(Landing(Checked(Build)).Same(Landing(Checked(Build with { }))));
        Assert.False(Landing(Checked(Build)).Same(Landing(Checked(Process))));
        Assert.False(Landing(Checked(Build)).Same(Landing(new LandingChecked { Gate = "b", Commit = Commit, Passed = ["build"] })));
    }
}
