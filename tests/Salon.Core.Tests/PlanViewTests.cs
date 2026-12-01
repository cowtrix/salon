using Salon.Core;

namespace Salon.Core.Tests;

public class PlanViewTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Text = """
        - [x] **a** One.
        - [ ] **b** Two.
        - [ ] **c** (after b) Three.
        - [ ] **d** (after a) Four.
        - [ ] **e** (human) The person's.
        - [ ] **f** (plan, spends) Writes a plan.
        - [ ] **g** (dropped) Not wanted.
        - [ ] **h** (gate) Land.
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

    [Fact]
    public void A_landing_waits_only_at_the_branchs_tip_and_an_approved_one_says_so()
    {
        var landing = new PlanLanding("c", "abc");
        var shown = Approved(Text) with { Landing = landing };

        var waits = PlanView.Of(Read(Text), shown, "", tip: "abc").Landing!;
        Assert.Equal(("c", "abc", true, false), (waits.Gate, waits.Commit, waits.Waits, waits.Approved));
        Assert.Null(PlanView.Of(Read(Text), shown, "", tip: "moved").Landing);

        var approved = shown with { Approving = landing };
        var held = PlanView.Of(Read(Text), approved, "", tip: "abc").Landing!;
        Assert.Equal((true, true), (held.Waits, held.Approved));
        var moved = PlanView.Of(Read(Text), approved, "", tip: "moved").Landing!;
        Assert.Equal((false, true), (moved.Waits, moved.Approved));
    }

    [Fact]
    public void A_change_that_waits_and_the_tasks_under_way_are_shown_and_an_ended_plan_has_no_change()
    {
        var waiting = Approved(Text) with
        {
            Change = new PlanChange(2, "lines", null, 0, "Why.", [], ["One difference."]),
            Tasks = [new PlanTask("t", "", ["a"])],
        };

        var view = PlanView.Of(Read(Text), waiting, "");
        Assert.Equal((2, "Why."), (view.Change!.Number, view.Change.Why));
        Assert.Equal(["One difference."], view.Change.Difference);
        Assert.True(view.TasksUnderWay);

        var declined = PlanView.Of(Read(Text), waiting with { Declined = new PlanDecline("", "", "abc", "tag") }, "");
        Assert.Null(declined.Change);
        Assert.True(declined.TasksUnderWay);
        Assert.False(PlanView.Of(Read(Text), Approved(Text), "").TasksUnderWay);
    }

    private static EscalationPassed Passed(int seq, string key, string from, string line = "", string how = Escalations.Said) =>
        new() { Seq = seq, At = Noon, Key = key, About = "about", Text = "text", From = from, Line = line, How = how };

    [Fact]
    public void Each_escalation_that_stands_has_who_it_is_with_and_what_was_said_in_passing_it()
    {
        var state = Approved(Text,
            new TaskDispatched { Seq = 2, At = Noon, TaskId = "t", Address = "TST-PL-1-1", Steps = ["b"] },
            Passed(3, "budget:1000", Escalations.Owner, "No tool for it."),
            Passed(4, "branch:task:abc", Escalations.Owner, how: Escalations.Unanswered),
            Passed(5, "branch:task:abc", Escalations.Desk, "Yours to see."),
            Passed(6, "branch:gone", Escalations.Owner, "Of one that no longer stands."));
        PlanEscalation[] standing =
        [
            new("task:t:escalated:1", "TST-PL-1-1", "A task waits."),
            new("budget:1000", "budget", "The budget is used up."),
            new("branch:task:abc", "branch", "A check failed."),
            new("stranded:d:TST-PL-2a", "TST-PL-1d", "Step d cannot be met."),
        ];

        var shown = PlanView.Of(Read(Text), state, "", escalations: standing).Escalations;

        Assert.Equal(standing.Select(e => (e.Key, e.About, e.Text)), shown.Select(e => (e.Key, e.About, e.Text)));
        Assert.Equal([Escalations.Owner, Escalations.Desk, Escalations.User, Escalations.Owner], shown.Select(e => e.With));
        Assert.Equal(["t", null, null, null], shown.Select(e => e.TaskId));
        Assert.Equal([null, null, null, "d"], shown.Select(e => e.Step));
        Assert.Empty(shown[0].Passes);
        Assert.Equal(["The plan's owner passed it up, saying: \"No tool for it.\""], shown[1].Passes);
        Assert.Equal(state.Passes.Where(p => p.Key == "branch:task:abc").Select(Escalations.Passing), shown[2].Passes);
        Assert.Equal(2, shown[2].Passes.Count);
        Assert.Equal([false, false, true, false], shown.Select(e => e.WaitsOnYou));
        Assert.All(shown, e => Assert.True(e.Open));
        Assert.True(shown[2].Same(shown[2] with { Passes = [.. shown[2].Passes] }));
        Assert.False(shown[2].Same(shown[2] with { Passes = [] }));
        Assert.Empty(PlanView.Of(Read(Text), state, "").Escalations);
    }

    [Fact]
    public void An_escalation_of_a_declined_plan_is_shown_and_waits_on_nobody()
    {
        var state = Approved(Text,
            Passed(2, "budget:1000", Escalations.Owner),
            Passed(3, "budget:1000", Escalations.Desk),
            new PlanDeclined { Seq = 4, At = Noon, Commit = "abc", Tag = "tag" });

        var shown = Assert.Single(PlanView.Of(Read(Text), state, "", escalations: [new("budget:1000", "budget", "Used up.")]).Escalations);

        Assert.Equal((Escalations.User, false, false), (shown.With, shown.Open, shown.WaitsOnYou));
    }

    [Fact]
    public void Steps_are_in_document_order_with_their_marks_and_text()
    {
        var view = PlanView.Of(Read(Text), Approved(Text), "Title");

        Assert.Equal(One, view.Address);
        Assert.Equal("Title", view.Title);
        Assert.Equal(["a", "b", "c", "d", "e", "f", "g", "h"], view.Steps.Select(s => s.Letter));
        Assert.Equal("Two.", Step(view, "b").Text);
        Assert.True(Step(view, "e").Human);
        Assert.True(Step(view, "f").Planning);
        Assert.True(Step(view, "f").Spends);
        Assert.True(Step(view, "g").Dropped);
        Assert.True(Step(view, "h").Gate);
        Assert.False(Step(view, "b").Human);
    }

    [Fact]
    public void A_ticked_step_is_done_and_a_dropped_one_dropped()
    {
        var view = PlanView.Of(Read(Text), Approved(Text), "");

        Assert.Equal(PlanStepState.Done, Step(view, "a").State);
        Assert.Equal(PlanStepState.Dropped, Step(view, "g").State);
    }

    [Fact]
    public void An_unticked_step_with_nothing_unmet_is_ready_and_one_after_an_unticked_step_waits()
    {
        var view = PlanView.Of(Read(Text), Approved(Text), "");

        Assert.Equal(PlanStepState.Ready, Step(view, "b").State);
        Assert.Equal(PlanStepState.Ready, Step(view, "d").State);
        Assert.Equal(PlanStepState.Waiting, Step(view, "c").State);
        Assert.Equal(PlanStepState.Waiting, Step(view, "e").State);
        Assert.Equal(PlanStepState.Waiting, Step(view, "f").State);
        Assert.Equal(PlanStepState.Waiting, Step(view, "h").State);
    }

    [Fact]
    public void A_step_a_task_has_is_running_until_it_is_merged()
    {
        var taken = Approved(Text, new TaskDispatched { Seq = 2, TaskId = "t", Address = "TST-TK-1", Steps = ["b"] });
        var view = PlanView.Of(Read(Text), taken, "");

        Assert.Equal(PlanStepState.Running, Step(view, "b").State);
        Assert.Equal(["t"], Step(view, "b").TaskIds);
        Assert.Empty(Step(view, "d").TaskIds);

        var merged = taken.Apply(new TaskMerged { Seq = 3, TaskId = "t", Commit = "c1" });
        var ticked = Text.Replace("- [ ] **b**", "- [x] **b**");
        var after = PlanView.Of(Read(ticked), merged, "");

        Assert.Equal(PlanStepState.Done, Step(after, "b").State);
        Assert.Equal(["t"], Step(after, "b").TaskIds);
        Assert.Equal(PlanStepState.Ready, Step(after, "c").State);
    }

    [Fact]
    public void Dropped_tasks_are_not_among_a_steps_task_ids_and_the_step_is_ready_again_where_none_began()
    {
        var taken = Approved(Text,
            new TaskDispatched { Seq = 2, TaskId = "t", Address = "TST-TK-1", Steps = ["b"] },
            new TaskDropped { Seq = 3, TaskId = "t", NeverBegan = true },
            new TaskDispatched { Seq = 4, TaskId = "u", Address = "TST-TK-2", Steps = ["b", "d"] });
        var view = PlanView.Of(Read(Text), taken, "");

        Assert.Equal(["u"], Step(view, "b").TaskIds);
        Assert.Equal(["u"], Step(view, "d").TaskIds);
        Assert.Equal(PlanStepState.Running, Step(view, "d").State);
    }

    [Fact]
    public void Task_ids_are_in_the_order_started()
    {
        var taken = Approved(Text,
            new TaskDispatched { Seq = 2, TaskId = "t", Address = "TST-TK-1", Steps = ["b"] },
            new TaskDispatched { Seq = 3, TaskId = "u", Address = "TST-TK-2", Steps = ["b"] });

        Assert.Equal(["t", "u"], Step(PlanView.Of(Read(Text), taken, ""), "b").TaskIds);
    }

    [Fact]
    public void A_gate_whose_landing_is_shown_is_at_the_gate_and_once_landed_done()
    {
        var all = Text.Replace("- [ ] **b**", "- [x] **b**").Replace("- [ ] **c**", "- [x] **c**").Replace("- [ ] **d**", "- [x] **d**")
            .Replace("- [ ] **f**", "- [x] **f**");
        var shown = Approved(all, new LandingChecked { Seq = 2, Gate = "h", Commit = "c1" });
        var view = PlanView.Of(Read(all), shown, "");

        Assert.Equal(PlanStepState.AtGate, Step(view, "h").State);
        Assert.True(view.Runs);

        var landed = shown.Apply(new LandingMerged { Seq = 3, Gate = "h", Commit = "c2", From = "m1" });
        var done = PlanView.Of(Read(all), landed, "");

        Assert.Equal(PlanStepState.Done, Step(done, "h").State);
        Assert.True(done.Finished);
        Assert.False(done.Runs);
        Assert.False(done.Declined);
    }

    [Fact]
    public void A_declined_plan_runs_no_more_and_starts_nothing()
    {
        var declined = Approved(Text, new PlanDeclined { Seq = 2, Commit = "c1", Tag = "salon/declined/sal/pl-1" });
        var view = PlanView.Of(Read(Text), declined, "");

        Assert.True(view.Declined);
        Assert.False(view.Runs);
        Assert.False(view.Finished);
        Assert.Equal(PlanStepState.Waiting, Step(view, "b").State);
    }

    [Fact]
    public void A_running_plan_runs()
    {
        var view = PlanView.Of(Read(Text), Approved(Text), "");

        Assert.True(view.Runs);
        Assert.False(view.Finished);
        Assert.False(view.Declined);
    }

    [Fact]
    public void A_plan_not_approved_shows_its_steps_none_ready_with_what_it_asks_and_what_approving_it_would_be_refused_for()
    {
        const string Asks = "Territory: src/**, tests/**\nBudget: 5,000\n\n" + Text;
        var view = PlanView.OfUnapproved(Read(Asks), [Read(Asks)], "T", [], uncommitted: false);

        Assert.True(view.Unapproved);
        Assert.False(view.Runs || view.Finished || view.Declined);
        Assert.Equal(["a", "b", "c", "d", "e", "f", "g", "h"], view.Steps.Select(s => s.Letter));
        Assert.Equal(PlanStepState.Done, Step(view, "a").State);
        Assert.Equal(PlanStepState.Dropped, Step(view, "g").State);
        Assert.All(view.Steps.Where(s => s.Letter is not ("a" or "g")), s => Assert.Equal(PlanStepState.Waiting, s.State));
        Assert.Equal(5000L, view.Budget);
        Assert.Equal(["src/**", "tests/**"], view.Territory);
        Assert.Empty(view.Refusals);
    }

    [Fact]
    public void A_plan_not_approved_waits_on_the_user_in_the_world_and_an_approved_one_does_not()
    {
        PlanView Shown(bool unapproved) => new() { Address = One, Title = "T", Unapproved = unapproved, Runs = !unapproved };
        WorldNode Node(PlanView plan) =>
            WorldView.Of([new("r")], [], [new RepositoryPlan("r", plan)]).Nodes.Single(n => n.Kind == NodeKind.Plan);

        Assert.Equal((NodeState.AwaitingHuman, true, true), (Node(Shown(true)).State, Node(Shown(true)).WaitsOnHuman, Node(Shown(true)).Live));
        Assert.Equal((NodeState.Running, false), (Node(Shown(false)).State, Node(Shown(false)).WaitsOnHuman));
    }

    [Fact]
    public void A_plan_not_approved_says_what_approving_it_would_be_refused_for_and_asks_no_budget_of_its_document()
    {
        const string NoGate = "- [ ] **a** One.\n";
        var bare = PlanView.OfUnapproved(Read(NoGate), [Read(NoGate)], "T", [], uncommitted: true);

        Assert.Null(bare.Budget);
        Assert.Empty(bare.Territory);
        Assert.Contains(bare.Refusals, r => r.Contains("must be a gate", StringComparison.Ordinal));
        Assert.Contains("A plan is approved with a territory: the paths its tasks may write.", bare.Refusals);
        Assert.Contains("Its document has changes that are not committed.", bare.Refusals);
        Assert.DoesNotContain(bare.Refusals, r => r.Contains("budget", StringComparison.Ordinal));

        const string Guarded = "Territory: docs/salon/salon.json\n\n- [ ] **a** (gate) Land.\n";
        Assert.Contains("The territory 'docs/salon/salon.json' overlaps the protected path 'docs/salon/salon.json'.",
            PlanView.OfUnapproved(Read(Guarded), [Read(Guarded)], "T", ["docs/salon/salon.json"], uncommitted: false).Refusals);
    }

    [Fact]
    public void A_stranded_step_waits()
    {
        var stranded = Approved(Text, new StepsStranded { Seq = 2, Steps = ["b"], After = "TST-PL-2" });

        Assert.Equal(PlanStepState.Waiting, Step(PlanView.Of(Read(Text), stranded, ""), "b").State);
    }

    [Fact]
    public void A_step_after_another_plan_is_ready_once_that_is_met()
    {
        var text = "- [ ] **a** (after TST-PL-2a) One.\n- [ ] **b** (gate) Land.";
        var state = Approved(text);

        Assert.Equal(PlanStepState.Waiting, Step(PlanView.Of(Read(text), state, ""), "a").State);
        Assert.Equal(PlanStepState.Ready, Step(PlanView.Of(Read(text), state, "", _ => true), "a").State);
    }

    [Fact]
    public void A_step_waits_after_an_unmet_step_of_another_plan_and_is_ready_after_a_met_one()
    {
        var text = "- [ ] **a** (after TST-PL-2a) One.\n- [ ] **b** (after TST-PL-3a) Two.\n- [ ] **c** (gate) Land.";
        var view = PlanView.Of(Read(text), Approved(text), "", after => after.Thing.ToString().EndsWith("PL-2"));

        Assert.Equal(PlanStepState.Ready, Step(view, "a").State);
        Assert.Equal(PlanStepState.Waiting, Step(view, "b").State);
    }

    [Fact]
    public void The_title_is_the_first_heading()
    {
        Assert.Equal("Plans on the page", PlanView.TitleOf("Intro\n\n# Plans on the page\r\n\n## Later\n# Second"));
        Assert.Equal("Real", PlanView.TitleOf("```\n# Not\n```\n# Real"));
        Assert.Equal("", PlanView.TitleOf("no heading\n#nospace"));
    }

    [Fact]
    public void A_step_carries_the_letters_of_the_steps_of_its_own_plan_it_is_written_after_and_nothing_of_another_plan()
    {
        const string text = """
            - [x] **a** One.
            - [ ] **b** (after a) Two.
            - [ ] **c** (after a, b, TST-PL-2c) Three.
            - [ ] **d** (after TST-PL-2c, TST-PL-2) Four.
            - [ ] **e** (after c; gate) Land.
            """;
        Assert.Equal(3, Read(text).Steps.Single(s => s.Letter == "c").After.Count);
        Assert.Equal(2, Read(text).Steps.Single(s => s.Letter == "d").After.Count);

        var view = PlanView.Of(Read(text), Approved(text), "");

        Assert.Empty(Step(view, "a").After);
        Assert.Equal(["a"], Step(view, "b").After);
        Assert.Equal(["a", "b"], Step(view, "c").After);
        Assert.Empty(Step(view, "d").After);
        Assert.Equal(["c"], Step(view, "e").After);
    }
}
