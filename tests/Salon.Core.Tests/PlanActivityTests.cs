namespace Salon.Core.Tests;

public class PlanActivityTests
{
    private static readonly Address Plan = new("TST", Addresses.Plan, 1);

    private static readonly PlanDocument Document = Plans.Read(Plan, """
        - [ ] [[a]] The first thing.
        - [ ] [[b]] The second thing.
        - [ ] [[c]] {after a, b} After both.
        - [ ] [[d]] {after c; gate} Land.
        """);

    private static readonly PlanState Approved = PlanState.Fold(
    [
        new PlanApproved
        {
            Seq = 1,
            At = DateTimeOffset.UnixEpoch,
            Plan = Plan.ToString(),
            Branch = Plan.Branch,
            Document = "docs/salon/plans/TST-PL-1.md",
            Base = "c0",
            Into = "main",
            Steps = [.. Document.Steps.Select(ApprovedStep.Of)],
            Budget = 1000,
            Territory = ["src/**"],
        },
    ]);

    private static PlanView Told(PlanState state, PlanHeldBy? held = null)
    {
        static bool Met(After after) => false;
        return PlanActivity.Told(PlanView.Of(Document, state, "", Met), Document, state, Met, held ?? new PlanHeldBy());
    }

    private static string[] Marked(PlanView view) => [.. view.Steps.Select(step => step.Next ?? "")];

    [Fact]
    public void A_plan_checking_after_main_moved_says_so_and_marks_every_step_that_starts_next()
    {
        var checking = new ChecksBegun { Commit = "59e26200aaaa", Checks = ["build", "test"], Passed = ["build"], Why = BranchFailure.AfterTakingIn };

        var view = Told(Approved with { Checking = checking, Owed = checking.Commit });

        Assert.Equal((PlanDoingKind.Checking, "Checking after main moved", "test", "a, b"), (view.Doing!.Kind, view.Doing.What, view.Doing.Check, view.Doing.Next));
        Assert.Equal(["Next", "Next", "", ""], Marked(view));
    }

    [Fact]
    public void A_plan_whose_run_of_checks_is_gone_does_not_look_as_if_it_is_checking()
    {
        var view = Told(Approved with { Owed = "59e26200aaaa" });

        Assert.Equal((PlanDoingKind.Waiting, "Checks due after main moved"), (view.Doing!.Kind, view.Doing.What));
    }

    [Fact]
    public void A_ready_step_says_what_holds_it()
    {
        var full = Told(Approved, new PlanHeldBy { Full = 4 });
        var unbriefed = Told(Approved, new PlanHeldBy { Unbriefed = new HashSet<string> { "a", "b" } });

        Assert.Equal("Waiting for a free place", full.Doing!.What);
        Assert.Equal(["No free place", "No free place", "", ""], Marked(full));
        Assert.Equal("Waiting for the owner's brief", unbriefed.Doing!.What);
        Assert.Equal(["Owner's brief", "Owner's brief", "", ""], Marked(unbriefed));
    }

    [Fact]
    public void Nothing_is_guessed_where_nothing_known_holds_the_plan() => Assert.Null(Told(Approved).Doing);
}
