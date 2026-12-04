using Salon.Core;

namespace Salon.Core.Tests;

public class PlanSideBySideTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Address Two = new("TST", "PL", 2);
    private static readonly Address Three = new("TST", "PL", 3);
    private static readonly DateTimeOffset Noon = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    private static PlanDocument Read(Address address, string text) => Plans.Read(address, text);

    private static IReadOnlyList<string> Alone(string text) => PlanSideBySide.Lines(Read(One, text), [Read(One, text)], []);

    private static PlanOnBranch Approved(PlanDocument asApproved, PlanDocument? onBranch = null, params PlanEvent[] then) => new(onBranch ?? asApproved, PlanState.Fold([new PlanApproved
    {
        Seq = 1,
        At = Noon,
        Plan = asApproved.Address.ToString(),
        Branch = asApproved.Address.Branch,
        Document = $"docs/salon/plans/{asApproved.Address}.md",
        Base = "c0",
        Into = "main",
        Steps = [.. asApproved.Steps.Select(ApprovedStep.Of)],
        Budget = 1000,
        Territory = ["src/**"],
    }, .. then]));

    [Fact]
    public void Steps_that_come_after_neither_one_another_run_side_by_side()
    {
        Assert.Equal(
            ["a: b, c", "b: a, d", "c: a, d", "d: b, c"],
            Alone("- [ ] [[a]] A.\n- [ ] [[b]] B.\n- [ ] [[c]] {after b} C.\n- [ ] [[d]] {after a} D.\n- [ ] [[e]] {gate} Land.\n"));
    }

    [Fact]
    public void A_step_that_comes_after_another_through_others_does_not_run_beside_it()
    {
        Assert.Empty(Alone("- [ ] [[a]] A.\n- [ ] [[b]] {after a} B.\n- [ ] [[c]] {after b} C.\n- [ ] [[d]] {gate} Land.\n"));
        // Through a gate and through the person's step, neither of which a task does.
        Assert.Empty(Alone("- [ ] [[a]] A.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[h]] {after b; human} H.\n- [ ] [[c]] {after h} C.\n- [ ] [[d]] {gate} Land.\n"));
    }

    [Fact]
    public void Ticked_dropped_gates_planning_and_the_persons_steps_are_left_out()
    {
        Assert.Equal(
            ["a: b", "b: a"],
            Alone("- [ ] [[a]] A.\n- [ ] [[b]] B.\n- [x] [[c]] C.\n- [ ] [[d]] {dropped} D.\n- [ ] [[e]] {human} E.\n- [ ] [[f]] {plan} F.\n- [ ] [[g]] {gate} Land.\n- [ ] [[h]] {gate} Land.\n"));
    }

    [Fact]
    public void A_split_step_is_its_parts_which_come_after_what_it_does()
    {
        Assert.Equal(
            ["b.1: b.2, c", "b.2: b.1, c", "c: b.1, b.2"],
            Alone("- [ ] [[a]] A.\n- [ ] [[b]] {after a} B.\n  - [ ] [[b.1]] One.\n  - [ ] [[b.2]] Two.\n- [ ] [[c]] {after a} C.\n- [ ] [[d]] {gate} Land.\n"));
        // What waits on the split step waits on each of its parts.
        Assert.Equal(
            ["b.1: b.2", "b.2: b.1"],
            Alone("- [ ] [[b]] B.\n  - [ ] [[b.1]] One.\n  - [ ] [[b.2]] Two.\n- [ ] [[c]] {after b} C.\n- [ ] [[d]] {gate} Land.\n"));
    }

    [Fact]
    public void Steps_of_a_running_plan_are_named_by_their_addresses_unless_one_comes_after_the_other()
    {
        var plan = Read(One, "- [ ] [[a]] {after TST-PL-2a} A.\n- [ ] [[b]] B.\n- [ ] [[c]] {after a, b; gate} Land.\n");
        var other = Read(Two, "- [ ] [[a]] A.\n- [ ] [[b]] B.\n- [ ] [[c]] {after a; gate} Land.\n- [ ] [[d]] {after c} D.\n- [ ] [[e]] {gate} Land.\n");

        // a waits on the gate that lands TST-PL-2a, so on that gate's steps alone.
        Assert.Equal(
            ["a: b, TST-PL-2b, TST-PL-2d", "b: a, TST-PL-2a, TST-PL-2b, TST-PL-2d"],
            PlanSideBySide.Lines(plan, [plan, other], [Approved(other)]));
        Assert.Equal(["a: b", "b: a"], PlanSideBySide.Lines(plan, [plan, other], []));
    }

    [Fact]
    public void A_chain_through_another_plan_orders_two_steps_and_waiting_on_a_whole_plan_is_waiting_on_all_of_it()
    {
        var plan = Read(One, "- [ ] [[a]] A.\n- [ ] [[b]] {after TST-PL-3} B.\n- [ ] [[c]] {gate} Land.\n");
        var between = Read(Three, "- [ ] [[a]] {after TST-PL-1a} A.\n- [ ] [[b]] {gate} Land.\n");
        var running = Read(Two, "- [ ] [[a]] {after TST-PL-1b} A.\n- [ ] [[b]] {gate} Land.\n");

        Assert.Empty(PlanSideBySide.Lines(plan, [plan, between, running], [Approved(running)]));
    }

    [Fact]
    public void Another_plan_is_read_as_its_branch_has_it_and_one_that_has_ended_or_is_the_plan_itself_is_not_named()
    {
        var plan = Read(One, "- [ ] [[a]] A.\n- [ ] [[b]] {gate} Land.\n");
        const string Others = "- [ ] [[a]] A.\n- [ ] [[b]] B.\n- [ ] [[c]] {dropped} C.\n- [ ] [[d]] {gate} Land.\n";
        var committed = Read(Two, Others);
        var onBranch = Read(Two, "- [x] [[a]] A.\n- [ ] [[b]] B.\n  - [ ] [[b.1]] One.\n- [ ] [[c]] {dropped} C.\n- [ ] [[d]] {gate} Land.\n");

        Assert.Equal(["a: TST-PL-2b.1"], PlanSideBySide.Lines(plan, [plan, committed], [Approved(committed, onBranch), Approved(plan)]));

        var declined = Approved(committed, null, new PlanDeclined { Seq = 2, Commit = "c1", Tag = "t" });
        var finished = Approved(committed, null, new LandingMerged { Seq = 2, Gate = "d", Commit = "c1", From = "c0" });
        Assert.Empty(PlanSideBySide.Lines(plan, [plan, committed], [declined]));
        Assert.Empty(PlanSideBySide.Lines(plan, [plan, committed], [finished]));
    }

    [Fact]
    public void A_plan_not_approved_carries_the_lines()
    {
        var plan = Read(One, "- [ ] [[a]] A.\n- [ ] [[b]] {gate} Land.\n");
        var other = Read(Two, "- [ ] [[a]] A.\n- [ ] [[b]] {gate} Land.\n");

        Assert.Equal(["a: TST-PL-2a"], PlanView.OfUnapproved(plan, [plan, other], "T", [], uncommitted: false, approved: [Approved(other)]).SideBySide);
        Assert.Empty(PlanView.OfUnapproved(plan, [plan, other], "T", [], uncommitted: false).SideBySide);
    }
}
