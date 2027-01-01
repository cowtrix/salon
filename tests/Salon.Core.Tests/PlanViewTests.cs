using Salon.Core;

namespace Salon.Core.Tests;

public class PlanViewTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Text = """
        - [x] [[a]] One.
        - [ ] [[b]] Two.
        - [ ] [[c]] {after b} Three.
        - [ ] [[d]] {after a} Four.
        - [ ] [[e]] {human} The person's.
        - [ ] [[f]] {plan, spends} Writes a plan.
        - [ ] [[g]] {dropped} Not wanted.
        - [ ] [[h]] {gate} Land.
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
    public void An_approved_plan_gives_the_paths_its_tasks_may_write() =>
        Assert.Equal(["src/**"], PlanView.Of(Read(Text), Approved(Text), "").Territory);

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
    public void A_waiting_landing_says_how_many_steps_and_parts_lose_their_ticks_if_reverted()
    {
        // Lost: b, c.1 and c.2. Not a, ticked on both; not c, counted by its parts; not the choice m.
        const string branch = """
            - [x] [[a]] One.
            - [x] [[b]] Two.
            - [x] [[c]] Three.
              - [x] [[c.1]] Half.
              - [x] [[c.2]] The rest.
            - [x] [[m]] {after a; choice} Where are they kept?
              - a) (recommended) Files | Each is a file | A day
              - b) Rows | Each is a row | A week
              - Why: Files can be read.
            - [ ] [[h]] {gate} Land.
            """;
        var into = branch.Replace("[x]", "[ ]").Replace("- [ ] [[a]]", "- [x] [[a]]");
        var shown = Approved(branch) with { Landing = new PlanLanding("h", "abc") };

        Assert.Equal(3, PlanView.Of(Read(branch), shown, "", tip: "abc", onInto: Read(into)).Landing!.Unticks);
        Assert.Equal(0, PlanView.Of(Read(branch), shown, "", tip: "abc").Landing!.Unticks);
    }

    [Fact]
    public void A_step_the_person_dropped_since_the_last_landing_is_among_those_a_revert_takes_back()
    {
        // Lost: b, dropped by the person here. Not c, dropped by a change, which the log keeps; not d, dropped on both.
        const string into = """
            - [x] [[a]] One.
            - [ ] [[b]] {human} Two.
            - [ ] [[c]] {human} Three.
            - [ ] [[d]] {human; dropped} Four.
            - [ ] [[h]] {gate} Land.
            """;
        var changed = into.Replace("[[c]] {human}", "[[c]] {human; dropped}");
        var branch = changed.Replace("[[b]] {human}", "[[b]] {human; dropped}");
        var shown = Approved(changed) with { Marked = [new MarkedStep("b", "def") { Dropped = true }], Landing = new PlanLanding("h", "abc") };

        Assert.Equal(1, PlanView.Of(Read(branch), shown, "", tip: "abc", onInto: Read(into)).Landing!.Unticks);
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
        Assert.NotEqual(0, view.TasksUnderWay);

        var declined = PlanView.Of(Read(Text), waiting with { Declined = new PlanDecline("", "", "abc", "tag") }, "");
        Assert.Null(declined.Change);
        Assert.NotEqual(0, declined.TasksUnderWay);
        Assert.Equal(0, PlanView.Of(Read(Text), Approved(Text), "").TasksUnderWay);
    }

    private static DateTimeOffset Minute(int minute) => Noon.AddMinutes(minute);

    private static ChangeProposed Put(int seq, int change, long ask = 0) => new() { Seq = seq, At = Minute(seq), Change = change, Ask = ask, Lines = "" };

    private static ChangeWithdrawn Took(int seq, int change) => new() { Seq = seq, At = Minute(seq), Change = change, Why = "A mistake." };

    private static ChangeRejected Refused(int seq, int change) => new() { Seq = seq, At = Minute(seq), Change = change, Reason = "Not now." };

    [Fact]
    public void Each_past_change_says_when_it_was_put_what_asked_for_it_and_how_and_when_it_ended()
    {
        var approved = new ChangeApproved { Seq = 3, At = Minute(3), Change = 1, Steps = [.. Read(Text).Steps.Select(ApprovedStep.Of)], Commit = "c1" };

        var view = PlanView.Of(Read(Text), Approved(Text,
            Put(2, 1, ask: 7), approved, Put(4, 2), Refused(5, 2), Put(6, 3, ask: 9), Took(7, 3), Put(8, 4), Put(9, 5, ask: 11)), "");

        Assert.Equal(
            [
                new PastChange(1, Minute(2), 7, ChangeOutcomeKind.Approved, Minute(3)),
                new PastChange(2, Minute(4), 0, ChangeOutcomeKind.Declined, Minute(5)) { Reason = "Not now." },
                new PastChange(3, Minute(6), 9, ChangeOutcomeKind.TakenBack, Minute(7)) { Reason = "A mistake." },
                new PastChange(4, Minute(8), 0, ChangeOutcomeKind.Replaced, Minute(9)) { ReplacedBy = 5 },
            ],
            view.PastChanges);
        Assert.Equal((5, Minute(9), 11L), (view.Change!.Number, view.Change.Put, view.Change.Ask));
    }

    [Fact]
    public void A_replaced_change_stays_listed_once_the_one_that_replaced_it_is_taken_back()
    {
        var view = PlanView.Of(Read(Text), Approved(Text, Put(2, 1), Put(3, 2), Took(4, 2)), "");

        Assert.Equal(
            [(1, ChangeOutcomeKind.Replaced, Minute(3), 2), (2, ChangeOutcomeKind.TakenBack, Minute(4), null)],
            view.PastChanges.Select(past => (past.Number, past.Outcome, past.Ended, past.ReplacedBy)));
    }

    [Fact]
    public void A_plan_that_has_landed_or_was_declined_lists_no_past_change()
    {
        PlanEvent[] past = [Put(2, 1), Refused(3, 1)];
        IReadOnlyList<PastChange> Listed(params PlanEvent[] then) => PlanView.Of(Read(Text), Approved(Text, [.. past, .. then]), "").PastChanges;

        Assert.Single(Listed());
        Assert.Empty(Listed(new LandingMerged { Seq = 4, At = Minute(4), Gate = "h", From = "m0", Commit = "m1" }));
        Assert.Empty(Listed(new PlanDeclined { Seq = 4, At = Minute(4), Commit = "abc", Tag = "tag" }));
    }

    [Fact]
    public void A_plan_ended_when_its_last_gate_landed_or_when_it_was_declined()
    {
        const string gated = """
            - [ ] [[a]] {gate} First.
            - [ ] [[b]] {gate} {after a} Land.
            """;
        var first = new LandingMerged { Seq = 2, At = Minute(2), Gate = "a", From = "m0", Commit = "m1" };
        var last = new LandingMerged { Seq = 3, At = Minute(3), Gate = "b", From = "m1", Commit = "m2" };
        var declined = new PlanDeclined { Seq = 3, At = Minute(4), Commit = "abc", Tag = "tag" };
        DateTimeOffset? Ended(params PlanEvent[] then) => PlanView.Of(Read(gated), Approved(gated, then), "").EndedAt;

        Assert.Null(Ended(first));
        Assert.Equal(Minute(3), Ended(first, last));
        Assert.Equal(Minute(4), Ended(first, declined));
        Assert.Equal(Minute(3), Ended(first, last, declined with { Seq = 4 }));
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
    public void Only_a_failed_steps_escalation_is_open_on_a_plan_that_has_landed_and_none_on_a_declined_one()
    {
        var landed = new LandingMerged { Seq = 2, At = Noon, Gate = "h", From = "m0", Commit = "m1" };
        PlanEscalation[] standing =
        [
            new("stranded:d:TST-PL-2a", "TST-PL-1d", "Step d cannot be met."),
            new("failed:e:3", "failed-e", "Step e failed."),
        ];
        IReadOnlyList<PlanEscalationView> Shown(params PlanEvent[] then) =>
            PlanView.Of(Read(Text), Approved(Text, then), "", escalations: standing).Escalations;

        Assert.Equal([("d", false), ("e", true)], Shown(landed).Select(e => (e.Step, e.Open)));
        Assert.All(Shown(landed, new PlanDeclined { Seq = 4, At = Noon, Commit = "abc", Tag = "tag" }), e => Assert.False(e.Open));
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
        var ticked = Text.Replace("- [ ] [[b]]", "- [x] [[b]]");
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

    private const string SplitText = """
        - [x] [[a]] One.
        - [ ] [[b]] {after a} Two.
          - [x] [[b.1]] {by TST-TK-1} Half.
          - [ ] [[b.2]] The rest.
          - [ ] [[b.3]] {after c} The last.
        - [ ] [[c]] Three.
        - [ ] [[d]] {gate} Land.
        """;

    [Fact]
    public void A_split_step_carries_its_parts_and_no_part_stands_as_a_step()
    {
        var view = PlanView.Of(Read(SplitText), Approved(SplitText), "");

        Assert.Equal(["a", "b", "c", "d"], view.Steps.Select(s => s.Letter));
        var b = Step(view, "b");
        Assert.Equal(["b.1", "b.2", "b.3"], b.Parts.Select(p => p.Letter));
        Assert.Equal(("Half.", new Address("TST", "TK", 1)), (b.Parts[0].Text, b.Parts[0].By));
        Assert.Equal([PlanStepState.Done, PlanStepState.Ready, PlanStepState.Waiting], b.Parts.Select(p => p.State));
        Assert.Equal(["c"], b.Parts[2].After);
        Assert.All(view.Steps, s => Assert.All(s.Parts, p => Assert.Empty(p.Parts)));
        Assert.Empty(Step(view, "c").Parts);
    }

    [Fact]
    public void A_split_step_is_ready_where_a_part_is_runs_while_a_part_runs_and_is_done_when_every_part_is()
    {
        Assert.Equal(PlanStepState.Ready, Step(PlanView.Of(Read(SplitText), Approved(SplitText), ""), "b").State);

        var taken = Approved(SplitText, new TaskDispatched { Seq = 2, TaskId = "t", Address = "TST-TK-2", Steps = ["b.2"] });
        var running = PlanView.Of(Read(SplitText), taken, "");
        Assert.Equal(PlanStepState.Running, Step(running, "b").State);
        Assert.Equal(["t"], Step(running, "b").TaskIds);
        Assert.Equal(["t"], Step(running, "b").Parts[1].TaskIds);
        Assert.Empty(Step(running, "b").Parts[2].TaskIds);

        var merged = taken.Apply(new TaskMerged { Seq = 3, TaskId = "t", Commit = "c1" });
        var waits = SplitText.Replace("- [ ] [[b.2]]", "- [x] [[b.2]] {by TST-TK-2}");
        Assert.Equal(PlanStepState.Waiting, Step(PlanView.Of(Read(waits), merged, ""), "b").State);

        var all = waits.Replace("- [ ] [[b.3]] {after c}", "- [x] [[b.3]] {after c}");
        Assert.Equal(PlanStepState.Done, Step(PlanView.Of(Read(all), merged, ""), "b").State);
    }

    [Fact]
    public void A_step_keeps_its_waits_on_steps_and_parts_of_other_plans_apart_from_those_of_its_own()
    {
        const string text = "- [ ] [[a]] One.\n- [ ] [[b]] {after a, TST-PL-2a, TST-PL-3b.1, TST-PL-4, TST-TK-7} Two.\n- [ ] [[c]] {gate} Land.\n";
        var view = PlanView.Of(Read(text), Approved(text), "");

        var b = Step(view, "b");
        Assert.Equal(["a"], b.After);
        Assert.Equal(
            [new StepAddress(new Address("TST", Addresses.Plan, 2), "a"), new StepAddress(new Address("TST", Addresses.Plan, 3), "b.1")],
            b.AfterElsewhere);
        Assert.Empty(Step(view, "a").AfterElsewhere);
        Assert.True(b.Same(b with { AfterElsewhere = [.. b.AfterElsewhere] }));
        Assert.False(b.Same(b with { AfterElsewhere = [b.AfterElsewhere[0]] }));
        Assert.Equal([new Address("TST", Addresses.Plan, 4), new Address("TST", "TK", 7)], b.AfterWhole);
        Assert.True(b.Same(b with { AfterWhole = [.. b.AfterWhole] }));
        Assert.False(b.Same(b with { AfterWhole = [b.AfterWhole[0]] }));
    }

    private const string GatedText = """
        - [ ] [[a]] One.
        - [ ] [[b]] {after c} Two.
        - [ ] [[c]] Three.
        - [ ] [[m]] {after a; choice} Which?
          - a) (recommended) Files | Each is a file | A day
          - b) Rows | Each is a row | A week
          - Why: Files can be read.
        - [ ] [[d]] {after b, m; gate} Land.
        - [ ] [[e]] {after d; human} Look.
        - [ ] [[f]] {human} Think.
        """;

    [Fact]
    public void Each_step_has_the_gate_that_lands_it_or_the_one_it_follows_and_says_which_of_its_waits_are_choices()
    {
        var view = PlanView.Of(Read(GatedText), Approved(GatedText), "");

        Assert.Equal(["d", "d", "d", "d", null, null], view.Steps.Select(s => s.LandsAt));
        Assert.Equal("d", Step(view, "e").Follows);
        Assert.Null(Step(view, "f").Follows);
        var gate = Step(view, "d");
        Assert.Equal(["b", "m"], gate.After);
        Assert.Equal(["m"], gate.AfterChoices);
        Assert.False(gate.Same(gate with { AfterChoices = [] }));
        Assert.False(gate.Same(gate with { LandsAt = null }));
    }

    [Fact]
    public void Steps_are_grouped_by_gate_with_none_above_one_it_waits_on_and_those_no_gate_lands_last()
    {
        var groups = PlanStepGroup.Of(PlanView.Of(Read(GatedText), Approved(GatedText), "").Steps);

        Assert.Equal(
            [("d", false, "a c b d"), ("d", true, "e"), (null, false, "f")],
            groups.Select(g => (g.Gate, g.After, string.Join(' ', g.Rows.Select(s => s.Letter)))));
    }

    [Fact]
    public void A_row_waits_through_a_choice_on_what_the_choice_waits_on_and_on_the_gate_it_is_written_at()
    {
        const string text = """
            - [ ] [[a]] {after m} One.
            - [ ] [[b]] {after n} Two.
            - [ ] [[y]] Three.
            - [ ] [[m]] {after y; choice} Which?
              - a) (recommended) Files | Each is a file | A day
              - b) Rows | Each is a row | A week
              - Why: Files can be read.
            - [ ] [[d]] {after a, b; gate} Land.
            - [ ] [[k]] {gate} First.
            - [ ] [[n]] {at k; choice} Which too?
              - a) (recommended) Files | Each is a file | A day
              - b) Rows | Each is a row | A week
              - Why: Files can be read.
            - [ ] [[z]] {after d; gate} Land the rest.
            """;

        var view = PlanView.Of(Read(text), Approved(text), "");

        Assert.Equal("y a k b d", string.Join(' ', PlanStepGroup.Of(view.Steps)[0].Rows.Select(s => s.Letter)));
        var a = Step(view, "a");
        Assert.False(a.Same(a with { AfterThroughChoices = [] }));
    }

    [Fact]
    public void Two_views_of_steps_are_the_same_only_where_their_lists_are()
    {
        var view = PlanView.Of(Read(SplitText), Approved(SplitText), "");
        var again = PlanView.Of(Read(SplitText), Approved(SplitText), "");
        var ticked = PlanView.Of(Read(SplitText.Replace("- [ ] [[b.2]]", "- [x] [[b.2]]")), Approved(SplitText), "");

        Assert.All(view.Steps.Zip(again.Steps), p => Assert.True(p.First.Same(p.Second)));
        Assert.False(Step(view, "b").Same(Step(ticked, "b")));
        Assert.False(Step(view, "c").Same(Step(view, "c") with { After = ["a"] }));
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
        var all = Text.Replace("- [ ] [[b]]", "- [x] [[b]]").Replace("- [ ] [[c]]", "- [x] [[c]]").Replace("- [ ] [[d]]", "- [x] [[d]]")
            .Replace("- [ ] [[f]]", "- [x] [[f]]").Replace("- [ ] [[e]]", "- [x] [[e]]");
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

    private const string AllTicked = """
        - [x] [[a]] One.
        - [x] [[h]] {gate} Land.
        """;

    private static string Unticked(string text) => text.Replace("- [x] [[h]]", "- [ ] [[h]]");

    private static PlanState AtLanding(params PlanEvent[] then) => Approved(Unticked(AllTicked), then);

    private static ChecksBegun Checks(BranchFailure why, params string[] passed) =>
        new() { Seq = 2, Commit = "c1", Checks = ["build", "test"], Passed = passed, Why = why, Gate = why == BranchFailure.ForLanding ? "h" : null };

    private static PlanStepState GateState(PlanState state) => Step(PlanView.Of(Read(Unticked(AllTicked)), state, ""), "h").State;

    [Fact]
    public void A_gate_is_running_while_its_landings_checks_run_or_wait_and_is_at_the_gate_once_shown()
    {
        Assert.Contains(GateState(AtLanding()), new[] { PlanStepState.Ready, PlanStepState.Waiting });

        var running = AtLanding(Checks(BranchFailure.ForLanding));
        Assert.Equal(PlanStepState.Running, GateState(running));
        Assert.Equal(PlanStepState.Running, GateState(running.Apply(Checks(BranchFailure.ForLanding, "build") with { Seq = 3 })));
        Assert.Equal(PlanStepState.Running, GateState(running.Apply(Checks(BranchFailure.ForLanding) with { Seq = 3, AwaitsTurn = true })));

        var shown = running.Apply(new LandingChecked { Seq = 3, Gate = "h", Commit = "c1" });
        Assert.Equal(PlanStepState.AtGate, GateState(shown));

        var approved = shown.Apply(new LandingApproved { Seq = 4, Gate = "h", Commit = "c1" });
        Assert.Equal(PlanStepState.Running, GateState(approved));

        var landed = approved.Apply(new LandingMerged { Seq = 5, Gate = "h", Commit = "c2", From = "m1" });
        Assert.Equal(PlanStepState.Done, Step(PlanView.Of(Read(AllTicked), landed, ""), "h").State);
    }

    [Fact]
    public void An_offer_of_a_landing_stands_while_that_landing_waits_and_then_says_what_became_of_it()
    {
        var offer = new PassedOffer(One, "h", "c1");
        OfferState Of(PlanState state, string tip, string? text = null) =>
            Escalations.Offered(PlanView.Of(Read(text ?? Unticked(AllTicked)), state, "", tip: tip), offer);

        var shown = AtLanding(new LandingChecked { Seq = 2, Gate = "h", Commit = "c1" });
        Assert.Equal(OfferState.Stands, Of(shown, "c1"));
        // The gate's step is ticked and its landing still to come.
        Assert.Equal(OfferState.NoLongerWaiting, Of(AtLanding(), "c1", AllTicked));
        Assert.Equal(OfferState.AnotherLandingWaits, Of(shown.Apply(new LandingChecked { Seq = 3, Gate = "h", Commit = "c3" }), "c3"));
        var approved = shown.Apply(new LandingApproved { Seq = 3, Gate = "h", Commit = "c1" });
        Assert.Equal(OfferState.NoLongerWaiting, Of(approved, "c1"));
        Assert.Equal(OfferState.Landed, Of(approved.Apply(new LandingMerged { Seq = 4, Gate = "h", Commit = "c2", From = "m1" }), "c2"));
        Assert.Equal(OfferState.PlanDeclined, Of(shown.Apply(new PlanDeclined { Seq = 3, Commit = "c1", Tag = "t" }), "c1"));

        var revised = shown.Apply(new LandingRevised { Seq = 3, Gate = "h", Commit = "c1", Note = "No." });
        Assert.Equal(OfferState.SentBack, Of(revised, "c1"));
        var mended = revised
            .Apply(new TaskDispatched { Seq = 4, TaskId = "t", Address = "TST-TK-2", Steps = [] })
            .Apply(new TaskMerged { Seq = 5, TaskId = "t", Commit = "c3" })
            .Apply(new LandingChecked { Seq = 6, Gate = "h", Commit = "c3" });
        Assert.Null(mended.Revising);
        Assert.Equal(OfferState.SentBack, Of(mended, "c3"));

        var reverted = shown.Apply(new LandingRejected { Seq = 3, Gate = "h", Commit = "c1", Tag = "t", To = "m1" });
        Assert.Equal(OfferState.SentBack, Of(reverted, "m1"));
        var redone = reverted
            .Apply(new ChangeApproved { Seq = 4, Change = 1, Steps = [.. Read(Unticked(AllTicked)).Steps.Select(ApprovedStep.Of)], Commit = "c3" })
            .Apply(new LandingChecked { Seq = 5, Gate = "h", Commit = "c3" })
            .Apply(new LandingApproved { Seq = 6, Gate = "h", Commit = "c3" })
            .Apply(new LandingMerged { Seq = 7, Gate = "h", Commit = "c4", From = "m1" });
        Assert.Null(redone.Rejected);
        Assert.Equal(OfferState.SentBack, Of(redone, "c4"));
    }

    [Fact]
    public void An_offer_of_a_step_stands_until_the_step_is_done_failed_again_or_dropped()
    {
        const string text = "- [ ] [[a]] {human} Decide.\n- [ ] [[h]] {gate} Land.\n";
        var untried = new PassedOffer(One, "a", null);
        OfferState Of(PassedOffer offer, PlanState state, string? now = null) => Escalations.Offered(PlanView.Of(Read(now ?? text), state, ""), offer);

        var approved = Approved(text);
        Assert.Equal(OfferState.Stands, Of(untried, approved));

        var failed = approved.Apply(new StepFailed { Seq = 2, Step = "a", Note = "Blank.", By = "test", How = "page" });
        Assert.Equal(OfferState.StepFailed, Of(untried, failed));
        var tried = untried with { Failure = 2 };
        Assert.Equal(OfferState.Stands, Of(tried, failed));
        Assert.Equal(OfferState.StepFailed, Of(tried, failed.Apply(new StepFailed { Seq = 3, Step = "a", Note = "Still.", By = "test", How = "page" })));

        Assert.Equal(OfferState.StepDone, Of(untried, approved, text.Replace("- [ ] [[a]]", "- [x] [[a]]")));
        Assert.Equal(OfferState.StepDropped, Of(untried, approved, text.Replace("{human}", "{human; dropped}")));
        Assert.Equal(OfferState.PlanDeclined, Of(untried, approved.Apply(new PlanDeclined { Seq = 2, Commit = "c1", Tag = "t" })));
        Assert.Equal(OfferState.NoLongerWaiting, Of(untried with { Letter = "z" }, approved));

        // A part is the person's by its step's mark, and goes when its step is dropped.
        const string parts = "- [ ] [[a]] {human} Decide.\n  - [ ] [[a.1]] First.\n- [ ] [[h]] {gate} Land.\n";
        var part = untried with { Letter = "a.1" };
        Assert.Equal(OfferState.Stands, Of(part, Approved(parts), parts));
        Assert.Equal(OfferState.StepDropped, Of(part, Approved(parts), parts.Replace("{human}", "{human; dropped}")));
    }

    [Theory]
    [InlineData("h", "abc", null)]
    [InlineData("b.1", null, null)]
    [InlineData("a", null, 12L)]
    public void An_offers_key_reads_back_as_the_offer_and_gives_the_Desk_no_turn(string letter, string? commit, long? failure)
    {
        var offer = new PassedOffer(One, letter, commit, failure);

        Assert.Equal(offer, PassedOffer.Read(offer.Key));
        Assert.False(Escalations.Wakes(offer.Key));
    }

    [Fact]
    public void A_gate_whose_landings_checks_failed_is_not_running()
    {
        var failed = AtLanding(Checks(BranchFailure.ForLanding), new LandingChecked { Seq = 3, Gate = "h", Commit = "c1", Failed = "test", Output = "x" });

        Assert.Equal(GateState(AtLanding()), GateState(failed));
    }

    [Theory]
    [InlineData(BranchFailure.AfterTask)]
    [InlineData(BranchFailure.AfterTakingIn)]
    public void Checks_of_a_merge_or_a_taking_in_leave_a_gate_as_it_was(BranchFailure why)
    {
        Assert.Equal(GateState(AtLanding()), GateState(AtLanding(Checks(why))));
    }

    [Fact]
    public void A_failed_step_of_a_landed_plan_is_not_the_persons_turn_is_named_apart_and_may_still_be_marked_done()
    {
        const string text = "- [x] [[a]] {gate} Land.\n- [ ] [[b]] {after a; human} Look.\n- [ ] [[c]] {after a; human} Try.";
        var failed = Approved(text, new LandingMerged { Seq = 2, Gate = "a", Commit = "c2", From = "m1" }, new StepFailed { Seq = 3, Step = "c", Note = "Blank.", By = "test", How = "page" });
        var view = PlanView.Of(Read(text), failed, "");

        Assert.False(view.Finished);
        Assert.Equal(["b", "c"], view.LeftToYou);
        Assert.True(Step(view, "c") is { YourTurn: false, MayMark: true, State: PlanStepState.Failed, Standing.Note: "Blank." });
        var world = WorldView.Of([new WorldRepository("demo")], [], [new RepositoryPlan("demo", view)]);
        Assert.True(world.Find(WorldView.PlanStepNodeId("demo", One, "c")) is { State: NodeState.Failed, Live: true, WaitsOnHuman: false });
        Assert.Equal("your steps: b · failed steps: c", world.Find(WorldView.PlanNodeId("demo", One))!.WaitingFor);
    }

    [Theory]
    [InlineData("- [ ] [[c.2]] {after c.1; human} Second.", PlanStepState.Failed, NodeState.Failed)]
    [InlineData("- [ ] [[c.2]] {human} Second.", PlanStepState.Waiting, NodeState.AwaitingHuman)]
    public void A_failed_part_fails_its_step_unless_another_part_is_the_persons_turn(string second, PlanStepState state, NodeState drawn)
    {
        var text = $"- [ ] [[c]] Try.\n  - [ ] [[c.1]] {{human}} First.\n  {second}";
        var view = PlanView.Of(Read(text), Approved(text, new StepFailed { Seq = 2, Step = "c.1", Note = "Blank." }), "");

        Assert.Equal(state, Step(view, "c").State);
        Assert.Equal(drawn, WorldView.Of([new WorldRepository("demo")], [], [new RepositoryPlan("demo", view)]).Find(WorldView.PlanStepNodeId("demo", One, "c"))!.State);
    }

    [Fact]
    public void A_mended_step_of_a_landed_plan_is_among_your_steps_and_waits_on_the_person()
    {
        const string text = "- [x] [[a]] {gate} Land.\n- [ ] [[b]] {after a; human} Look.\n- [ ] [[c]] {after a; human} Try.";
        var mended = Approved(text, new LandingMerged { Seq = 2, Gate = "a", Commit = "c2", From = "m1" }, new StepFailed { Seq = 3, Step = "c", Note = "Blank." },
            new StepMended { Seq = 4, Step = "c", Failure = 3, Task = "m", Commit = "c3" });
        var view = PlanView.Of(Read(text), mended, "");

        Assert.True(Step(view, "c") is { YourTurn: true, State: PlanStepState.Waiting, Standing.Note: "Blank." });
        var world = WorldView.Of([new WorldRepository("demo")], [], [new RepositoryPlan("demo", view)]);
        Assert.True(world.Find(WorldView.FollowUpNodeId("demo", $"{One}c")) is { State: NodeState.AwaitingHuman, WaitsOnHuman: true });
        Assert.Equal("your steps: b, c", world.Find(WorldView.PlanNodeId("demo", One))!.WaitingFor);
    }

    [Fact]
    public void A_mended_part_makes_its_step_the_persons_turn()
    {
        const string text = "- [ ] [[c]] Try.\n  - [ ] [[c.1]] {human} First.\n  - [ ] [[c.2]] {after c.1; human} Second.";
        var state = Approved(text, new StepFailed { Seq = 2, Step = "c.1", Note = "Blank." }, new StepMended { Seq = 3, Step = "c.1", Failure = 2, Task = "m", Commit = "c3" });
        var view = PlanView.Of(Read(text), state, "");

        Assert.Equal(PlanStepState.Waiting, Step(view, "c").State);
        Assert.True(WorldView.Of([new WorldRepository("demo")], [], [new RepositoryPlan("demo", view)]).Find(WorldView.PlanStepNodeId("demo", One, "c"))
            is { State: NodeState.AwaitingHuman, WaitsOnHuman: true });
    }

    [Fact]
    public void A_landed_plan_waits_on_an_unticked_human_step_and_is_finished_once_it_is_marked()
    {
        const string text = "- [x] [[a]] {gate} Land.\n- [ ] [[b]] {after a; human} Look.";
        var landed = Approved(text, new LandingMerged { Seq = 2, Gate = "a", Commit = "c2", From = "m1" });
        var waits = PlanView.Of(Read(text), landed, "");

        Assert.True(waits is { Landed: true, Finished: false, Runs: false });
        Assert.Equal(["b"], waits.LeftToYou);
        Assert.True(Step(waits, "b").YourTurn);
        var node = WorldView.Of([new WorldRepository("demo")], [], [new RepositoryPlan("demo", waits)])
            .Find(WorldView.FollowUpNodeId("demo", $"{One}b"))!;
        Assert.True(node is { WaitsOnHuman: true, Live: true });

        var marked = landed.Apply(new StepMarkedDone { Seq = 3, Step = "b", Branch = "main", From = "m2", Commit = "m3", By = "test", How = "page", Note = "" });

        Assert.True(PlanView.Of(Read(text), marked, "").Finished);
    }

    [Fact]
    public void An_approved_landings_gate_runs_and_waits_on_no_one_until_it_is_withdrawn()
    {
        var all = Text.Replace("- [ ] [[b]]", "- [x] [[b]]").Replace("- [ ] [[c]]", "- [x] [[c]]").Replace("- [ ] [[d]]", "- [x] [[d]]")
            .Replace("- [ ] [[f]]", "- [x] [[f]]");
        var shown = Approved(all, new LandingChecked { Seq = 2, Gate = "h", Commit = "c1" });
        var approved = shown.Apply(new LandingApproved { Seq = 3, Gate = "h", Commit = "c1" });
        var tookIn = approved.Apply(new BranchTookIn { Seq = 4, Commit = "c2", From = "m1" });
        var passed = tookIn.Apply(new LandingChecked { Seq = 5, Gate = "h", Commit = "c2" });

        (PlanStepState, NodeState, bool) Gate(PlanState state)
        {
            var view = PlanView.Of(Read(all), state, "");
            var node = WorldView.Of([new WorldRepository("demo")], [], [new RepositoryPlan("demo", view)])
                .Find(WorldView.PlanStepNodeId("demo", One, "h"))!;
            return (Step(view, "h").State, node.State, node.WaitsOnHuman);
        }

        Assert.Equal((PlanStepState.AtGate, NodeState.AwaitingHuman, true), Gate(shown));
        Assert.All([approved, tookIn, passed], state => Assert.Equal((PlanStepState.Running, NodeState.Running, false), Gate(state)));
        Assert.Equal((PlanStepState.Waiting, NodeState.Waiting, false), Gate(passed.Apply(new LandingWithdrawn { Seq = 6, Gate = "h" })));
        Assert.Equal((PlanStepState.AtGate, NodeState.AwaitingHuman, true), Gate(approved.Apply(new LandingChecked { Seq = 4, Gate = "h", Commit = "moved" })));
        Assert.Single(Escalations.DeskNews(One, shown));
        Assert.All([approved, passed], state => Assert.Empty(Escalations.DeskNews(One, state)));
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
        const string NoGate = "- [ ] [[a]] One.\n";
        var bare = PlanView.OfUnapproved(Read(NoGate), [Read(NoGate)], "T", [], uncommitted: true);

        Assert.Null(bare.Budget);
        Assert.Empty(bare.Territory);
        Assert.Contains(bare.Refusals, r => r.Contains("must be a gate", StringComparison.Ordinal));
        Assert.Contains("A plan is approved with a territory: the paths its tasks may write.", bare.Refusals);
        Assert.Contains("Its document has changes that are not committed.", bare.Refusals);
        Assert.DoesNotContain(bare.Refusals, r => r.Contains("budget", StringComparison.Ordinal));

        const string Guarded = "Territory: docs/salon/salon.json\n\n- [ ] [[a]] {gate} Land.\n";
        Assert.Contains("The territory 'docs/salon/salon.json' overlaps the protected path 'docs/salon/salon.json'.",
            PlanView.OfUnapproved(Read(Guarded), [Read(Guarded)], "T", ["docs/salon/salon.json"], uncommitted: false).Refusals);
    }

    [Fact]
    public void A_plan_not_approved_lists_no_refusal_for_a_wait_on_a_drafted_plan()
    {
        const string Waits = "Territory: src/**\nBudget: 5,000\n\n- [ ] [[a]] {after TST-PL-2a} One.\n- [ ] [[b]] {gate} Land.\n";
        var drafted = new HashSet<Address> { new("TST", "PL", 2) };

        Assert.Empty(PlanView.OfUnapproved(Read(Waits), [Read(Waits)], "T", [], uncommitted: false, drafted: drafted).Refusals);
        Assert.Contains(PlanView.OfUnapproved(Read(Waits), [Read(Waits)], "T", [], uncommitted: false).Refusals, r => r.Contains("TST-PL-2", StringComparison.Ordinal));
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
        var text = "- [ ] [[a]] {after TST-PL-2a} One.\n- [ ] [[b]] {gate} Land.";
        var state = Approved(text);

        Assert.Equal(PlanStepState.Waiting, Step(PlanView.Of(Read(text), state, ""), "a").State);
        Assert.Equal(PlanStepState.Ready, Step(PlanView.Of(Read(text), state, "", _ => true), "a").State);
    }

    [Fact]
    public void A_step_waits_after_an_unmet_step_of_another_plan_and_is_ready_after_a_met_one()
    {
        var text = "- [ ] [[a]] {after TST-PL-2a} One.\n- [ ] [[b]] {after TST-PL-3a} Two.\n- [ ] [[c]] {gate} Land.";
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

    [Theory]
    [InlineData("", "Reports are kept, cleared and logged", null)]
    [InlineData("Display title:   \n", "Reports are kept, cleared and logged", null)]
    [InlineData("Display title: Report clearing\n", "Report clearing", "Reports are kept, cleared and logged")]
    [InlineData("```\nDisplay title: Fenced\n```\n", "Reports are kept, cleared and logged", null)]
    public void A_plan_is_listed_by_its_display_title_and_keeps_its_heading(string line, string title, string? heading)
    {
        var text = $"# Reports are kept, cleared and logged\n\nTerritory: src/**\n{line}\n- [ ] [[a]] {{gate}} Land.\n";
        var edited = Plans.WithTerritory(text, ["src/**", "docs/**"]);

        var plan = PlanView.OfUnapproved(Read(edited), [Read(edited)], PlanView.TitleOf(edited), [], uncommitted: false);
        var world = WorldView.Of([new WorldRepository("demo")], [], [new RepositoryPlan("demo", plan)]);
        var node = world.Find(WorldView.PlanNodeId("demo", plan.Address))!;

        Assert.Equal($"TST-PL-1 {title}", node.Label);
        Assert.Equal("TST-PL-1", node.Address);
        Assert.Equal(heading, node.Heading);
        Assert.Equal("Reports are kept, cleared and logged", PlanView.TitleOf(edited));
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("Icon: 🧭\n", "🧭")]
    [InlineData("```\nIcon: 🧭\n```\n", null)]
    public void A_plan_node_carries_the_icon_of_its_document(string line, string? icon)
    {
        var text = $"# Reports\n\nTerritory: src/**\n{line}\n- [ ] [[a]] {{gate}} Land.\n";

        var plan = PlanView.OfUnapproved(Read(text), [Read(text)], PlanView.TitleOf(text), [], uncommitted: false);
        var node = WorldView.Of([new WorldRepository("demo")], [], [new RepositoryPlan("demo", plan)]).Find(WorldView.PlanNodeId("demo", plan.Address))!;

        Assert.Equal(icon, node.Icon);
    }

    [Theory]
    [InlineData("TST-PL-1: Loose faults", "Loose faults")]
    [InlineData("TST-PL-1 - Loose faults", "Loose faults")]
    [InlineData("TST-PL-1 -- Loose faults", "Loose faults")]
    [InlineData("TST-PL-1—Loose faults", "Loose faults")]
    [InlineData("TST-PL-1 —", "")]
    public void A_title_leaves_out_the_plans_own_address_before_a_colon_or_a_dash(string heading, string title)
    {
        Assert.Equal(title, PlanView.Of(Read(Text), PlanState.Initial, heading).Title);
        Assert.Equal(title, PlanView.OfUnapproved(Read(Text), [Read(Text)], heading, [], uncommitted: false).Title);
    }

    [Theory]
    [InlineData("TST-PL-12: Loose faults")]
    [InlineData("TST-PL-1 loose faults")]
    [InlineData("TST-PL-1")]
    [InlineData("Faults of TST-PL-1: the loose ones")]
    public void A_title_keeps_another_plans_address_and_one_with_no_colon_or_dash_at_its_start(string heading)
    {
        Assert.Equal(heading, PlanView.Of(Read(Text), PlanState.Initial, heading).Title);
    }

    [Fact]
    public void A_step_carries_the_letters_of_the_steps_of_its_own_plan_it_is_written_after_and_nothing_of_another_plan()
    {
        const string text = """
            - [x] [[a]] One.
            - [ ] [[b]] {after a} Two.
            - [ ] [[c]] {after a, b, TST-PL-2c} Three.
            - [ ] [[d]] {after TST-PL-2c, TST-PL-2} Four.
            - [ ] [[e]] {after c; gate} Land.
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
