using Salon.Core;

namespace Salon.Core.Tests;

public class QuestionWaitViewTests
{
    private static readonly TaskEvent[] Asking =
    [
        TaskViewTests.ToTheGate[0],
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s" },
        new QuestionAsked { StepId = "implement", Attempt = 1, Question = "Who reads it?", Blocks = "Step b" },
        new StepFinished { StepId = "implement", Attempt = 1, Succeeded = false, Asking = true, Commit = "c1", Result = "a draft" },
    ];

    private static WorldNode Node(WorldView world, string id) => world.Find(id) ?? throw new InvalidOperationException($"No node {id}.");

    [Fact]
    public void A_task_whose_step_ended_asking_waits_on_the_person_and_is_not_stalled()
    {
        var view = TaskViewTests.ViewOf(Asking) with { Repository = "demo" };

        var world = WorldView.Of([new("demo")], [view]);

        Assert.True(view.WaitsOnAnswers);
        Assert.Equal(StepStatus.Asking, view.Steps[0].Status);
        var attempt = view.Steps[0].Attempts[0];
        Assert.True(attempt.Asked);
        Assert.Null(attempt.Succeeded);
        Assert.NotNull(attempt.FinishedAt);

        var task = Node(world, "demo/r");
        Assert.True(task.WaitsOnHuman);
        Assert.False(task.Stalled);
        Assert.True(task.Live);
        var step = Node(world, "demo/r/implement");
        Assert.True(step.WaitsOnHuman);
        Assert.Equal(NodeState.AwaitingHuman, step.State);
        Assert.Equal(NodeState.AwaitingHuman, Node(world, "demo/r/implement/1").State);
    }

    private static TaskView Driven(params TaskEvent[] events) => TaskViewTests.ViewOf(events) with { Repository = "demo", DrivenBy = 42 };

    private static void AssertWaits(bool waits, TaskView view)
    {
        var world = WorldView.Of([new("demo")], [view]);
        var task = Node(world, "demo/r");

        Assert.Equal(waits, view.WaitsOnAnswers);
        Assert.Equal(waits, task.WaitsOnHuman);
        Assert.Equal(waits, Node(world, "demo/r/implement").WaitsOnHuman);
        Assert.False(task.Stalled);
        Assert.Equal(waits, Desk.Line(view).Contains("waiting on the user's answers", StringComparison.Ordinal));
        Assert.Equal(waits, Desk.Status(view, null).Contains("waiting on the user's answers", StringComparison.Ordinal));
    }

    [Fact]
    public void A_running_step_with_an_open_question_that_blocks_shows_the_task_waiting_on_the_person()
    {
        var view = Driven(Asking[..3]);

        AssertWaits(true, view);
        Assert.Equal(StepStatus.Running, view.Steps[0].Status);
    }

    [Fact]
    public void A_fork_put_with_meanwhile_by_a_running_step_does_not_show_the_task_waiting()
    {
        AssertWaits(false, Driven(
        [
            .. Asking[..2],
            new ChoicesOffered { StepId = "implement", Attempt = 1, Fork = "Which", Options = [], Elevated = "a", Why = "smaller", ProceedsMeanwhile = true },
        ]));
    }

    [Fact]
    public void A_running_step_stops_showing_as_waiting_once_its_question_is_answered_or_withdrawn()
    {
        AssertWaits(false, Driven([.. Asking[..3], new QuestionReplied { Question = 3, Text = "The team." }]));
        AssertWaits(false, Driven([.. Asking[..3], new QuestionWithdrawn { Question = 3 }]));
    }

    [Fact]
    public void A_task_stops_showing_as_waiting_once_the_step_ends_without_asking()
    {
        AssertWaits(false, Driven([.. Asking[..3], new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = "c1" }]));
    }

    [Fact]
    public void An_undriven_step_under_way_with_an_open_question_shows_as_stalled()
    {
        var view = TaskViewTests.ViewOf(Asking[..3]) with { Repository = "demo" };

        var task = Node(WorldView.Of([new("demo")], [view]), "demo/r");

        Assert.False(view.WaitsOnAnswers);
        Assert.False(task.WaitsOnHuman);
        Assert.True(task.Stalled);
        Assert.DoesNotContain("waiting on the user", Desk.Line(view), StringComparison.Ordinal);
    }

    [Fact]
    public void The_planner_does_not_hold_a_running_step_for_its_question()
    {
        var running = TaskState.Fold(Asking[..3].Select((e, i) => e with { Seq = i + 1 }));

        Assert.True(running.RunningStepAsks);
        Assert.False(running.WaitsOnAnswers);
        Assert.IsNotType<WaitForAnswers>(Planner.Next(running, Workflows.WithLoops()));
    }

    [Fact]
    public void A_task_declined_while_it_waited_on_answers_waits_on_no_one()
    {
        var view = TaskViewTests.ViewOf(
        [
            .. Asking,
            new Escalated { StepId = "implement", Reason = "Declined while it waited on answers, by sean." },
            new GivenUp { By = "sean" },
            new TaskFinished { Outcome = TaskOutcome.Escalated },
        ]) with { Repository = "demo" };

        Assert.False(view.WaitsOnAnswers);
        Assert.False(Node(WorldView.Of([new("demo")], [view]), "demo/r").WaitsOnHuman);
    }

    [Fact]
    public void The_planner_waits_while_a_question_blocks_and_runs_the_step_again_once_none_does()
    {
        var workflow = Workflows.WithLoops();
        var waiting = TaskState.Fold(Asking);
        var meanwhile = TaskState.Fold(
        [
            .. Asking[..2],
            new ChoicesOffered { StepId = "implement", Attempt = 1, Fork = "Which", Options = [], Elevated = "a", Why = "smaller", ProceedsMeanwhile = true },
            Asking[3],
        ]);

        Assert.Equal(new WaitForAnswers("implement"), Planner.Next(waiting, workflow));
        Assert.True(waiting.WaitsOnAnswers);
        var again = Assert.IsType<RunStep>(Planner.Next(meanwhile, workflow));
        Assert.Equal(("implement", 2), (again.Step.Id, again.Attempt));
    }

    [Fact]
    public void A_step_that_ended_asking_is_read_back_from_its_log_line()
    {
        var line = System.Text.Json.JsonSerializer.Serialize<TaskEvent>(Asking[3]);
        var plain = System.Text.Json.JsonSerializer.Serialize<TaskEvent>(TaskViewTests.ToTheGate[8]);

        Assert.True(Assert.IsType<StepFinished>(System.Text.Json.JsonSerializer.Deserialize<TaskEvent>(line)).Asking);
        Assert.DoesNotContain("asking", plain, StringComparison.OrdinalIgnoreCase);
    }
}
