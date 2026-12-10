using Salon.Core;

namespace Salon.Core.Tests;

public class GivenUpViewTests
{
    private static TaskView Escalated(params TaskEvent[] after) => TaskViewTests.ViewOf([.. EscalatedLog, .. after]);

    private static TaskView OverBudget(params TaskEvent[] after) => TaskViewTests.ViewOf([.. OverBudgetLog, .. after]);

    private static readonly TaskEvent[] EscalatedLog =
    [
        .. TaskViewTests.ToTheGate[..12],
        new Escalated { StepId = "check", Reason = "the loop limit is used up" },
    ];

    private static readonly TaskEvent[] OverBudgetLog =
    [
        .. TaskViewTests.ToTheGate[..13],
        new BudgetExceeded { Used = 120, Budget = 100 },
    ];

    private static readonly TaskEvent[] Given = [new GivenUp { By = "sean", Reason = "not wanted" }, new TaskFinished { Outcome = TaskOutcome.Escalated }];

    [Fact]
    public void A_task_nobody_gave_up_is_not_given_up()
    {
        var view = TaskViewTests.View("at the gate");

        Assert.False(view.GivenUp);
        Assert.Null(view.GivenUpBy);
        Assert.Equal("", view.GivenUpReason);
    }

    [Fact]
    public void A_task_that_was_given_up_says_by_whom_and_why()
    {
        var view = Escalated(Given);

        Assert.True(view.GivenUp);
        Assert.Equal(("sean", "not wanted"), (view.GivenUpBy, view.GivenUpReason));
    }

    [Fact]
    public void A_given_up_event_with_no_reason_still_makes_the_task_given_up()
    {
        var view = Escalated(new GivenUp { By = "sean" });

        Assert.True(view.GivenUp);
        Assert.Equal("", view.GivenUpReason);
    }

    [Fact]
    public void The_step_that_had_escalated_is_failed_once_the_task_is_given_up_and_the_task_keeps_where_it_stopped()
    {
        var waiting = Escalated();
        var given = Escalated(Given);

        Assert.Equal(StepStatus.Escalated, waiting.Steps.Single(s => s.Step.Id == "check").Status);
        Assert.Equal(StepStatus.Failed, given.Steps.Single(s => s.Step.Id == "check").Status);
        Assert.DoesNotContain(given.Steps, s => s.Status == StepStatus.Escalated);
        Assert.Equal(("check", "the loop limit is used up"), (given.EscalatedStep, given.EscalationReason));
    }

    [Fact]
    public void A_task_given_up_after_a_budget_stop_keeps_the_budget_stop()
    {
        var view = OverBudget(Given);

        Assert.True(view.GivenUp);
        Assert.Equal(new BudgetStop(120, 100), view.BudgetStop);
        Assert.DoesNotContain(view.Steps, s => s.Status == StepStatus.Escalated);
    }

    [Fact]
    public void A_task_that_escalated_and_still_waits_is_not_given_up()
    {
        var view = Escalated();

        Assert.False(view.GivenUp);
        Assert.Equal(StepStatus.Escalated, view.Steps.Single(s => s.Step.Id == "check").Status);
    }

    [Fact]
    public void Steps_that_had_not_escalated_keep_their_status_when_the_task_is_given_up()
    {
        var waiting = Escalated().Steps.Where(s => s.Step.Id != "check").Select(s => s.Status);
        var given = Escalated(Given).Steps.Where(s => s.Step.Id != "check").Select(s => s.Status);

        Assert.Equal(waiting, given);
    }

    [Fact]
    public void A_task_given_up_while_it_ran_shows_the_step_that_was_stopped_as_failed()
    {
        var view = TaskViewTests.ViewOf([
            .. TaskViewTests.ToTheGate[..5],
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = false, Result = "Stopped while it ran, by sean." },
            new Escalated { StepId = "implement", Reason = "Stopped while it ran, by sean." },
            new GivenUp { By = "sean", Reason = "" },
            new TaskFinished { Outcome = TaskOutcome.Escalated }]);

        Assert.Equal(StepStatus.Failed, view.Steps.Single(s => s.Step.Id == "implement").Status);
        Assert.True(view.GivenUp);
    }

    [Fact]
    public void The_desk_reports_a_task_declined_after_escalating_in_its_own_words()
    {
        var view = Escalated(Given);

        // A conversation's log records which standing the Desk was told of in these words, and salon matches them.
        Assert.Equal("declined by the user after escalating", Desk.StandingOf(view));
        Assert.Contains("declined by the user after escalating", Desk.Report(view));
    }

    [Fact]
    public void The_desk_reports_a_task_declined_after_a_budget_stop_in_its_own_words()
    {
        var view = OverBudget(new GivenUp { By = "sean" }, new TaskFinished { Outcome = TaskOutcome.BudgetExceeded });

        Assert.Equal("declined by the user after stopping for budget", Desk.StandingOf(view));
    }

    [Fact]
    public void The_desk_calls_a_waiting_escalation_escalated_and_not_given_up()
    {
        Assert.Equal("escalated", Desk.StandingOf(Escalated()));
    }

    [Fact]
    public void A_given_up_task_is_a_failed_node_and_a_waiting_escalation_is_not()
    {
        var given = WorldView.Of([new("demo")], [TaskViewTests.ViewOf([.. EscalatedLog, .. Given]) with { Repository = "demo" }]);
        var waiting = WorldView.Of([new("demo")], [TaskViewTests.ViewOf(EscalatedLog) with { Repository = "demo" }]);

        Assert.Equal(NodeState.Failed, given.Find("demo/r")!.State);
        Assert.NotEqual(NodeState.Failed, waiting.Find("demo/r")!.State);
        Assert.Equal(NodeState.Escalated, waiting.Find("demo/r")!.State);
    }

    [Fact]
    public void A_retry_after_a_give_up_clears_who_and_why()
    {
        var view = Escalated(new GivenUp { By = "sean", Reason = "no" }, new Retried { StepId = "implement", From = "check" });

        Assert.False(view.GivenUp);
        Assert.Null(view.GivenUpBy);
        Assert.Equal("", view.GivenUpReason);
    }

    [Fact]
    public void A_budget_raise_after_a_give_up_clears_who_and_why()
    {
        var view = OverBudget(new GivenUp { By = "sean", Reason = "no" }, new BudgetRaised { Tokens = 50 });

        Assert.False(view.GivenUp);
        Assert.Null(view.GivenUpBy);
        Assert.Equal("", view.GivenUpReason);
    }

    [Fact]
    public void Who_gave_the_task_up_is_trimmed_and_a_blank_name_still_counts_as_given_up()
    {
        Assert.Equal("sean", Escalated(new GivenUp { By = "  sean \t" }).GivenUpBy);

        var blank = Escalated(new GivenUp { By = "" });
        Assert.True(blank.GivenUp);
        Assert.Equal("", blank.GivenUpBy);
    }

    [Fact]
    public void A_given_up_task_that_is_not_finished_yet_is_a_given_up_node_that_waits_on_nobody()
    {
        foreach (var log in new[] { EscalatedLog, OverBudgetLog })
        {
            var given = WorldView.Of([new("demo")], [TaskViewTests.ViewOf([.. log, new GivenUp { By = "sean" }]) with { Repository = "demo" }]).Find("demo/r")!;
            var waiting = WorldView.Of([new("demo")], [TaskViewTests.ViewOf(log) with { Repository = "demo" }]).Find("demo/r")!;

            Assert.True(given.GivenUp);
            Assert.False(given.WaitsOnHuman);
            Assert.False(waiting.GivenUp);
            Assert.True(waiting.WaitsOnHuman);
        }
    }

    [Fact]
    public void A_finished_given_up_task_is_a_given_up_node_and_one_rejected_or_waiting_is_not()
    {
        var node = WorldView.Of([new("demo")], [TaskViewTests.ViewOf([.. EscalatedLog, .. Given]) with { Repository = "demo" }]).Find("demo/r")!;
        var rejected = WorldView.Of([new("demo")], [TaskViewTests.View("rejected") with { Repository = "demo" }]).Find("demo/r")!;

        Assert.True(node.GivenUp);
        Assert.False(rejected.GivenUp);
    }
}
