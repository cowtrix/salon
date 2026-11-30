using Salon.Core;

namespace Salon.Core.Tests;

public class PlanScheduleTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Text = """
        - [x] **a** One.
        - [ ] **b** Two.
        - [ ] **c** (after b) Three.
        - [ ] **d** (after a) Four.
        - [ ] **e** (human) The person's.
        - [ ] **f** (plan) Writes a plan.
        - [ ] **g** (dropped) Not wanted.
        - [ ] **h** (gate) Land.
        """;

    private static PlanDocument Read(string text) => Plans.Read(One, text);

    private static PlanApproved Approval(string text) => new()
    {
        Seq = 1,
        At = Noon,
        Plan = One.ToString(),
        Branch = One.Branch,
        Document = "docs/salon/plans/TST-PL-1.md",
        Base = "c0",
        Into = "main",
        Steps = [.. Read(text).Steps.Select(ApprovedStep.Of)],
        Budget = 1000,
        Territory = ["src/**"],
    };

    private static PlanState Approved(string text, params PlanEvent[] then) => PlanState.Fold([Approval(text), .. then]);

    private static string[] Ready(PlanState state, string text, Func<After, bool>? met = null) =>
        [.. PlanSchedule.Ready(state, Read(text), met ?? (_ => false)).Select(s => s.Letter)];

    [Fact]
    public void A_step_is_ready_when_it_is_unticked_a_tasks_to_do_and_what_it_comes_after_is_ticked()
    {
        Assert.Equal(["b", "d"], Ready(Approved(Text), Text));
    }

    [Fact]
    public void A_step_comes_ready_when_the_step_before_it_is_ticked_on_the_branch()
    {
        var later = Text.Replace("- [ ] **b**", "- [x] **b**");

        Assert.Equal(["c", "d"], Ready(Approved(Text), later));
    }

    [Fact]
    public void A_step_is_started_once_however_its_task_ended_unless_that_task_never_began()
    {
        var taken = Approved(Text, new TaskDispatched { Seq = 2, TaskId = "t", Address = "TST-TK-1", Steps = ["b"] });
        var declined = taken.Apply(new TaskDropped { Seq = 3, TaskId = "t", Reason = "It was declined." });
        var cutOff = taken.Apply(new TaskDropped { Seq = 3, TaskId = "t", NeverBegan = true });
        var merged = taken.Apply(new TaskMerged { Seq = 3, TaskId = "t", Commit = "c1" });

        Assert.Equal(["d"], Ready(taken, Text));
        Assert.Equal(["d"], Ready(declined, Text));
        Assert.Null(declined.TaskOf("b"));
        Assert.Equal(["b", "d"], Ready(cutOff, Text));
        Assert.Equal(["d"], Ready(merged, Text));
    }

    [Fact]
    public void Nothing_is_ready_while_the_branch_has_an_escalation()
    {
        var failed = Approved(Text, new BranchChecked { Seq = 2, Commit = "c1", TaskId = "t", Failed = "test" });
        var mended = failed.Apply(new BranchChecked { Seq = 3, Commit = "c2", TaskId = "u" });

        Assert.Empty(Ready(failed, Text));
        Assert.Equal(["b", "d"], Ready(mended, Text));
    }

    [Fact]
    public void Nothing_is_ready_in_a_plan_that_is_not_approved()
    {
        Assert.Empty(Ready(PlanState.Initial, Text));
    }

    [Fact]
    public void A_step_the_plan_was_not_approved_with_is_not_ready()
    {
        var added = Text.Replace("- [ ] **h**", "- [ ] **j** Slipped in.\n- [ ] **h**");
        var undropped = Text.Replace("**g** (dropped)", "**g**");

        Assert.Equal(["b", "d"], Ready(Approved(Text), added));
        Assert.Equal(["b", "d"], Ready(Approved(Text), undropped));
    }

    [Fact]
    public void A_step_after_the_persons_step_waits_until_that_is_ticked()
    {
        var text = "- [ ] **a** (human) Decide.\n- [ ] **b** (after a) Build.\n- [ ] **c** (gate) Land.\n";

        Assert.Empty(Ready(Approved(text), text));
        Assert.Equal(["b"], Ready(Approved(text), text.Replace("- [ ] **a**", "- [x] **a**")));
    }

    [Fact]
    public void A_step_after_something_outside_its_plan_is_ready_when_that_is_said_to_be_met()
    {
        var text = "- [ ] **a** (after TST-PL-2b, TST-TK-7) Build.\n- [ ] **b** (gate) Land.\n";
        var asked = new List<string>();

        Assert.Empty(Ready(Approved(text), text, after => after.Thing.Kind == Addresses.Task));
        Assert.Equal(["a"], Ready(Approved(text), text, after =>
        {
            asked.Add(after.ToString());
            return true;
        }));
        Assert.Equal(["TST-PL-2b", "TST-TK-7"], asked);
    }

    [Fact]
    public void The_last_gate_is_never_ready_for_a_task()
    {
        var done = "- [x] **a** One.\n- [ ] **b** (gate) Land.\n";

        Assert.Empty(Ready(Approved(done), done));
    }
}
