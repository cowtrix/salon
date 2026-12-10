using Salon.Core;

namespace Salon.Core.Tests;

public class PlanHeldTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Text = """
        - [x] [[a]] One.
        - [ ] [[b]] {after a; gate} Land.
        - [ ] [[c]] {after a} After a done step.
        - [ ] [[d]] After nothing.
        - [ ] [[e]] {after c} After a held step.
        - [ ] [[f]] {human} The person's.
        - [ ] [[g]] {plan, spends} Writes a plan.
        - [ ] [[h]] {after d, e; gate} Land again.
        """;

    private static PlanDocument Read(string text) => Plans.Read(One, text);

    private static PlanState Approved(string text, params PlanEvent[] then) => PlanState.Fold([new PlanApproved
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
    }, .. then]);

    private static PlanStepView Step(PlanView view, string letter) => view.Steps.Single(s => s.Letter == letter);

    private static WorldView World(PlanView view) => WorldView.Of([new WorldRepository("demo")], [], [new RepositoryPlan("demo", view)]);

    private static string Node(string letter) => WorldView.PlanStepNodeId("demo", One, letter);

    private static List<(string From, string To, LinkState State)> Holds(PlanView view) =>
        [.. World(view).Links.Where(l => l.Kind == LinkKind.Holds).Select(l => (l.From, l.To, l.State))];

    [Fact]
    public void A_step_is_held_while_the_gates_landing_is_checked_shown_and_approved()
    {
        var checking = Approved(Text);
        var shown = checking.Apply(new LandingChecked { Seq = 2, Gate = "b", Commit = "c1" });
        var approved = shown.Apply(new LandingApproved { Seq = 3, Gate = "b", Commit = "c1" });
        var owed = approved.Apply(new BranchTookIn { Seq = 4, Commit = "c2", From = "m1" });
        Assert.NotNull(owed.Owed);

        Assert.All([checking, shown, approved, owed], state =>
        {
            var view = PlanView.Of(Read(Text), state, "");
            Assert.Equal(["c", "d"], view.Steps.Where(s => s.State == PlanStepState.Held).Select(s => s.Letter));
            Assert.Equal(["c", "d"], view.Steps.Where(s => s.HeldBy == "b").Select(s => s.Letter));
            Assert.All(["e", "f", "g", "h"], letter => Assert.Equal(PlanStepState.Waiting, Step(view, letter).State));
            Assert.Empty(PlanSchedule.Ready(state, Read(Text), _ => false));
        });
    }

    [Fact]
    public void The_world_has_a_link_from_the_gate_to_each_held_step_which_then_waits_on_the_gate()
    {
        var view = PlanView.Of(Read(Text), Approved(Text), "");

        Assert.Equal([(Node("b"), Node("c"), LinkState.Waiting), (Node("b"), Node("d"), LinkState.Waiting)], Holds(view));
        Assert.Equal([Node("b")], World(view).NotDoneBefore(Node("d")).Select(n => n.Id));
        Assert.Equal(NodeState.Waiting, World(view).Find(Node("d"))!.State);
    }

    [Fact]
    public void Nothing_is_held_once_the_gate_is_ticked()
    {
        var ticked = Text.Replace("- [ ] [[b]]", "- [x] [[b]]");
        var view = PlanView.Of(Read(ticked), Approved(Text), "");

        Assert.Null(PlanSchedule.Held(Approved(Text), Read(ticked), _ => false));
        Assert.DoesNotContain(view.Steps, s => s.State == PlanStepState.Held || s.HeldBy is not null);
        Assert.Empty(Holds(view));
    }

    [Fact]
    public void A_stranded_step_is_not_held()
    {
        var stranded = Approved(Text, new StepsStranded { Seq = 2, Steps = ["d"], After = "TST-PL-2" });
        var view = PlanView.Of(Read(Text), stranded, "");

        Assert.Equal((PlanStepState.Waiting, (string?)null), (Step(view, "d").State, Step(view, "d").HeldBy));
        Assert.Equal([(Node("b"), Node("c"), LinkState.Waiting)], Holds(view));
    }

    [Theory]
    [InlineData("", PlanStepState.Held)]
    [InlineData("c.1", PlanStepState.Running)]
    public void A_split_step_is_held_where_a_part_is_and_none_runs_or_is_ready(string taken, PlanStepState expected)
    {
        var split = Text.Replace("- [ ] [[c]] {after a} After a done step.", "- [ ] [[c]] {after a} Split.\n  - [ ] [[c.1]] Half.\n  - [ ] [[c.2]] The rest.");
        var state = taken.Length == 0 ? Approved(split) : Approved(split, new TaskDispatched { Seq = 2, TaskId = "t", Address = "TST-TK-1", Steps = [taken] });
        var c = Step(PlanView.Of(Read(split), state, ""), "c");

        Assert.Equal(expected, c.State);
        Assert.Equal(PlanStepState.Held, c.Parts[1].State);
        Assert.Equal("b", c.Parts[1].HeldBy);
        Assert.Equal(expected == PlanStepState.Held ? 1 : 0, Holds(PlanView.Of(Read(split), state, "")).Count(l => l.To == Node("c")));
    }
}
