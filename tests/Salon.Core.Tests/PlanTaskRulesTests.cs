using Salon.Core;
using static Salon.Core.Tests.Workflows;

namespace Salon.Core.Tests;

public class PlanTaskRulesTests
{
    private static readonly Address One = new("TST", "PL", 1);

    [Fact]
    public void Inside_a_plan_a_reviewed_workflow_may_end_without_a_gate()
    {
        var workflow = new Workflow { Id = "t", Steps = [Author(), Check(), Verify()] };

        Assert.Empty(TestProviders.Validate(workflow, inPlan: true));
        Assert.Equal([Validator.NoFinalHumanGate], TestProviders.Validate(workflow).Select(v => v.Code));
    }

    [Fact]
    public void Inside_a_plan_a_gate_of_the_users_is_refused_wherever_it_stands()
    {
        var last = new Workflow { Id = "t", Steps = [Author(), Check(), Verify(), Gate()] };
        var between = new Workflow { Id = "t", Steps = [Author(), Check(), Gate(), Verify()] };

        Assert.Equal([Validator.UsersGateInPlan], TestProviders.Validate(last, inPlan: true).Select(v => v.Code));
        Assert.Equal([Validator.UsersGateInPlan], TestProviders.Validate(between, inPlan: true).Select(v => v.Code));
        Assert.Empty(TestProviders.Validate(last));
    }

    [Fact]
    public void Inside_a_plan_a_workflow_with_no_review_is_refused()
    {
        var readOnly = new Workflow { Id = "t", Steps = [Author() with { WriteScope = [] }] };
        var unreviewed = new Workflow { Id = "t", Steps = [Author(), Check()] };

        Assert.Equal([Validator.NoReviewInPlan], TestProviders.Validate(readOnly, inPlan: true).Select(v => v.Code));
        Assert.Equal([Validator.UnverifiedAuthor, Validator.NoReviewInPlan], TestProviders.Validate(unreviewed, inPlan: true).Select(v => v.Code));
    }

    [Theory]
    [InlineData(new[] { "src/**" }, true)]
    [InlineData(new[] { "docs/**", "README.md" }, true)]
    [InlineData(new[] { "docs/**" }, false)]
    [InlineData(new string[0], false)]
    public void A_plans_author_with_no_check_before_its_review_is_refused_where_the_territory_reaches_past_documentation(string[] territory, bool refused)
    {
        var unchecked_ = new Workflow { Id = "t", Steps = [Check(), Author() with { WriteScope = ["docs/a.md"] }, Verify()] };

        Assert.Equal(refused ? [Validator.UncheckedInTerritory] : [], Validator.ValidateWithinTerritory(unchecked_, territory).Select(v => v.Code));
    }

    [Fact]
    public void A_territory_refuses_no_author_that_is_checked_or_may_write_nothing()
    {
        var checkedOne = new Workflow { Id = "t", Steps = [Author(), Check(), Verify()] };
        var readOnly = new Workflow { Id = "t", Steps = [Author() with { WriteScope = [] }, Verify()] };

        Assert.Empty(Validator.ValidateWithinTerritory(checkedOne, ["src/**"]));
        Assert.Empty(Validator.ValidateWithinTerritory(readOnly, ["src/**"]));
    }

    [Fact]
    public void Inside_a_plan_the_other_rules_hold_as_ever()
    {
        var sameModel = new Workflow { Id = "t", Steps = [Author(), Check(), Verify(model: "strong")] };
        var toDesk = new Workflow { Id = "t", Steps = [Author(), Check(), Verify(), Gate() with { GoesTo = GateTo.Desk }] };

        Assert.Equal([Validator.VerifierSharesModelLevel], TestProviders.Validate(sameModel, inPlan: true).Select(v => v.Code));
        Assert.Equal([Validator.LastGateNotTheUsers], TestProviders.Validate(toDesk, inPlan: true).Select(v => v.Code));
    }

    [Fact]
    public void A_workflow_loses_only_a_gate_of_the_users_that_is_its_last_step()
    {
        var gated = new Workflow { Id = "t", Steps = [Author(), Check(), Verify(), Gate()], Loops = [new Loop("check", "implement", 2)] };
        var toDesk = gated with { Steps = [.. gated.Steps.Take(3), Gate() with { GoesTo = GateTo.Desk }] };
        var ungated = gated with { Steps = [.. gated.Steps.Take(3)] };

        var without = gated.WithoutLastUsersGate();

        Assert.Equal(gated.Steps.Take(3).Select(s => s.Id), without.Steps.Select(s => s.Id));
        Assert.Equal(gated.Loops, without.Loops);
        Assert.Same(toDesk, toDesk.WithoutLastUsersGate());
        Assert.Same(ungated, ungated.WithoutLastUsersGate());
    }

    [Fact]
    public void Ticking_changes_the_boxes_of_the_steps_named_and_nothing_else()
    {
        const string text = "# A plan\r\n\r\n- [x] [[a]] Done.\r\n- [ ] [[b]] {after a} Two,\r\n  on two lines with a [ ] in them.\r\n```\n- [ ] [[c]] Not a step.\n```\n* [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.";

        var ticked = Plans.Tick(One, text, ["b", "c", "a", "k"]);

        Assert.Equal(text.Replace("- [ ] [[b]]", "- [x] [[b]]").Replace("* [ ] [[c]]", "* [x] [[c]]"), ticked);
        Assert.Equal(["a", "b", "c"], Plans.Read(One, ticked).Steps.Where(s => s.Ticked).Select(s => s.Letter));
        Assert.Equal(ticked, Plans.Tick(One, ticked, ["b", "c"]));
        Assert.Equal(text, Plans.Tick(One, text, []));
    }

    private static PlanState Folded(params PlanEvent[] events) =>
        PlanState.Fold(events.Select((e, i) => e with { Seq = i + 1 }));

    private static readonly PlanApproved Approval = new() { Plan = "TST-PL-1", Branch = "tst/pl-1", Document = "docs/salon/plans/TST-PL-1.md", Base = "c0", Into = "main", Steps = [], Budget = 1, Territory = [] };

    [Fact]
    public void A_step_is_a_tasks_from_its_dispatch_until_it_is_dropped_and_for_good_once_merged()
    {
        var one = new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["b", "c"] };
        var two = new TaskDispatched { TaskId = "two", Address = "TST-TK-2", Steps = ["b"] };

        var running = Folded(Approval, one);
        Assert.Equal("one", running.TaskOf("b")!.TaskId);
        Assert.Equal("one", running.TaskOf("c")!.TaskId);
        Assert.Null(running.TaskOf("d"));
        Assert.Equal("docs/salon/plans/TST-PL-1.md", running.Document);

        var dropped = Folded(Approval, one, new TaskDropped { TaskId = "one" });
        Assert.Null(dropped.TaskOf("b"));
        Assert.True(Assert.Single(dropped.Tasks).Dropped);

        var merged = Folded(Approval, one, new TaskDropped { TaskId = "one" }, two, new TaskMerged { TaskId = "two", Commit = "c9" }, new TaskDropped { TaskId = "two" });
        Assert.Equal(("two", "c9", false), (merged.TaskOf("b")!.TaskId, merged.TaskOf("b")!.Merged, merged.TaskOf("b")!.Dropped));
        Assert.Null(merged.TaskOf("c"));
    }

    [Fact]
    public void A_failed_check_of_the_branch_is_an_escalation_until_a_later_one_passes()
    {
        var failed = Folded(Approval, new BranchChecked { Commit = "c1", TaskId = "one", Failed = "test", Output = "boom" });
        Assert.Equal(new BranchEscalation("c1", "one", "test", "boom"), failed.Escalation);
        Assert.Equal(["c1"], failed.Checked);

        var mended = Folded(Approval, new BranchChecked { Commit = "c1", TaskId = "one", Failed = "test" }, new BranchChecked { Commit = "c2", TaskId = "two" });
        Assert.Null(mended.Escalation);
        Assert.Equal(["c1", "c2"], mended.Checked);
    }

    [Fact]
    public void A_check_overtaken_by_a_later_commits_neither_raises_an_escalation_nor_ends_one()
    {
        var failed = new BranchChecked { Commit = "c2", TaskId = "two", Failed = "test" };

        var kept = Folded(Approval, failed, new BranchChecked { Commit = "c1", TaskId = "one", Overtaken = true });
        Assert.Equal("c2", kept.Escalation!.Commit);

        var notRaised = Folded(Approval, new BranchChecked { Commit = "c2", TaskId = "two" }, new BranchChecked { Commit = "c1", TaskId = "one", Failed = "test", Overtaken = true });
        Assert.Null(notRaised.Escalation);
        Assert.Equal(["c2", "c1"], notRaised.Checked);
    }

    [Fact]
    public void Every_event_of_a_plan_is_read_back_as_written()
    {
        PlanEvent[] events =
        [
            Approval,
            new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["b"] },
            new TaskMerged { TaskId = "one", Commit = "c1" },
            new TaskDropped { TaskId = "two", Reason = "It was declined." },
            new BranchChecked { Commit = "c1", TaskId = "one", Failed = "test", Output = "boom" },
        ];

        foreach (var written in events)
        {
            var read = SalonJson.ParsePlanEvent(SalonJson.SerializePlanEvent(written));
            Assert.Equal(written.GetType(), read.GetType());
            Assert.Equal(SalonJson.SerializePlanEvent(written), SalonJson.SerializePlanEvent(read));
        }
    }

    [Fact]
    public void A_task_started_for_a_plan_carries_the_plan_and_its_territory_into_its_state_and_view()
    {
        var started = new TaskStarted { TaskId = "t", WorkflowId = "w", BaseCommit = "c0", TaskBranch = "tst/tk-1", Steps = ["TST-PL-1b"], Plan = "TST-PL-1", Territory = ["src/**"], Seq = 1 };
        var read = SalonJson.ParseEvent(SalonJson.SerializeEvent(started));

        var state = TaskState.Fold([read]);

        Assert.Equal("TST-PL-1", state.Plan);
        Assert.Equal(["src/**"], state.Territory);
        Assert.DoesNotContain("plan", SalonJson.SerializeEvent(started with { Plan = null, Territory = null, Steps = null }));
    }
}
