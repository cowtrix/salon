using Salon.Core;

namespace Salon.Core.Tests;

public class ResourceQueuedViewTests
{
    private static readonly DateTimeOffset T0 = new(2026, 11, 29, 9, 0, 0, TimeSpan.Zero);
    private static readonly Dictionary<string, int> Claim = new() { ["memory"] = 100, ["processors"] = 1 };
    private static readonly Workflow Workflow = Workflows.WithLoops();

    private static TaskEvent At(TaskEvent e, long seq, int seconds) => e with { Seq = seq, At = T0.AddSeconds(seconds) };

    private static TaskEvent[] Head() =>
    [
        At(new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r", Budget = 1000 }, 1, 0),
        At(new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0" }, 2, 1),
    ];

    private static readonly ToolCallStarted Call = new() { StepId = "implement", Attempt = 1, Tool = "test" };

    private static ResourceQueued QueuedCall(long seq, int seconds) =>
        (ResourceQueued)At(new ResourceQueued { StepId = "implement", Attempt = 1, Call = 3, Claim = Claim, Place = 2, Total = 3 }, seq, seconds);

    private static ToolCallView CallOf(TaskView view) =>
        Assert.Single(view.Steps.First(s => s.Step.Id == "implement").Attempts).Transcript.Single(t => t.Call is not null).Call!;

    private static TaskView Build(IEnumerable<TaskEvent> events) => TaskView.Build("r", Workflow, [.. events]);

    [Fact]
    public void A_queued_call_reads_queued_with_its_place_and_since_and_the_step_is_still_running()
    {
        var view = Build([.. Head(), At(Call, 3, 2), QueuedCall(4, 3)]);

        var call = CallOf(view);
        Assert.Equal(ToolCallView.Queued, call.State);
        Assert.Equal(new QueueWait(2, 3, T0.AddSeconds(3)), call.Wait);
        Assert.Equal(StepStatus.Running, view.FindStep("implement")!.Status);
        Assert.Equal(TaskOutcome.Running, view.Outcome);
        Assert.Null(view.EscalatedStep);
        Assert.False(view.Finished);
    }

    [Fact]
    public void A_granted_call_reads_running_again_and_ends_as_it_does_without_a_wait()
    {
        var granted = At(new ResourceGranted { StepId = "implement", Attempt = 1, Call = 3, Claim = Claim, WaitedMs = 4000 }, 5, 7);
        var finished = At(new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 3, ExitCode = 0, Output = "ok" }, 6, 8);

        var running = CallOf(Build([.. Head(), At(Call, 3, 2), QueuedCall(4, 3), granted]));
        Assert.Equal(ToolCallView.Running, running.State);
        Assert.Null(running.Wait);

        var waited = CallOf(Build([.. Head(), At(Call, 3, 2), QueuedCall(4, 3), granted, finished]));
        var direct = CallOf(Build([.. Head(), At(Call, 3, 2), finished]));
        Assert.Equal(direct, waited);
    }

    [Fact]
    public void A_queued_call_with_no_grant_that_ends_is_read_as_ended()
    {
        var finished = At(new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 3, ExitCode = -1, Output = "stopped", End = ToolCallFinished.Stopped }, 5, 9);

        var call = CallOf(Build([.. Head(), At(Call, 3, 2), QueuedCall(4, 3), finished]));

        Assert.Equal(ToolCallFinished.Stopped, call.State);
        Assert.Null(call.Wait);
    }

    [Fact]
    public void A_queued_call_in_an_attempt_that_finished_is_interrupted_not_queued()
    {
        var done = At(new StepFinished { StepId = "implement", Attempt = 1, Succeeded = false, Result = "stopped" }, 5, 9);

        var call = CallOf(Build([.. Head(), At(Call, 3, 2), QueuedCall(4, 3), done]));

        Assert.Equal(ToolCallView.Interrupted, call.State);
        Assert.Null(call.Wait);
    }

    [Fact]
    public void A_call_granted_at_the_first_try_records_nothing_and_folds_as_before()
    {
        var finished = At(new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 3, ExitCode = 0 }, 4, 3);

        var call = CallOf(Build([.. Head(), At(Call, 3, 2), finished]));

        Assert.Equal(ToolCallFinished.Completed, call.State);
        Assert.Null(call.Wait);
    }

    [Fact]
    public void A_queued_check_is_said_on_the_attempt_until_its_result()
    {
        var queued = At(new ResourceQueued { StepId = "implement", Attempt = 1, Check = "build", Claim = Claim, Place = 1, Total = 2 }, 3, 4);
        var result = At(new CheckResult { StepId = "implement", Attempt = 1, Name = "build", ExitCode = 0 }, 5, 20);

        var waiting = Build([.. Head(), queued]);
        var attempt = Assert.Single(waiting.FindStep("implement")!.Attempts);
        Assert.Equal(new QueuedCheck("build", 1, 2, T0.AddSeconds(4)), attempt.QueuedCheck);
        Assert.Equal(StepStatus.Running, waiting.FindStep("implement")!.Status);
        Assert.Null(waiting.EscalatedStep);

        var granted = At(new ResourceGranted { StepId = "implement", Attempt = 1, Check = "build", Claim = Claim, WaitedMs = 5000 }, 4, 9);
        Assert.Null(Assert.Single(Build([.. Head(), queued, granted]).FindStep("implement")!.Attempts).QueuedCheck);

        // Queued and then ended with no grant: the result, or the end of the attempt, ends the wait.
        Assert.Null(Assert.Single(Build([.. Head(), queued, result]).FindStep("implement")!.Attempts).QueuedCheck);
        var done = At(new StepFinished { StepId = "implement", Attempt = 1, Succeeded = false, Result = "stopped" }, 5, 30);
        Assert.Null(Assert.Single(Build([.. Head(), queued, done]).FindStep("implement")!.Attempts).QueuedCheck);
        var escalated = At(new Escalated { StepId = "implement", Reason = "x" }, 5, 30);
        Assert.Null(Assert.Single(Build([.. Head(), queued, escalated]).FindStep("implement")!.Attempts).QueuedCheck);
    }

    [Fact]
    public void An_old_log_folds_to_a_view_with_no_queue_in_it()
    {
        var view = TaskView.Build("r", Workflow, TaskViewTests.ToTheGate);

        Assert.All(view.Steps.SelectMany(s => s.Attempts), a =>
        {
            Assert.Null(a.QueuedCheck);
            Assert.All(a.Transcript.Where(t => t.Call is not null), t => Assert.Null(t.Call!.Wait));
        });
        // The records compare their lists by reference, so the view is compared as what it says.
        var again = TaskView.Build("r", Workflow, TaskViewTests.ToTheGate);
        Assert.Equal(
            view.Steps.Select(s => (s.Status, s.Attempts.Select(a => (a.Number, a.Succeeded, a.Result, a.Checks.Count)).ToList())),
            again.Steps.Select(s => (s.Status, s.Attempts.Select(a => (a.Number, a.Succeeded, a.Result, a.Checks.Count)).ToList())));
        Assert.Equal((view.Outcome, view.CurrentStep, view.EscalatedStep), (TaskOutcome.AwaitingGate, "approve", null));
        Assert.Equal(TaskViewTests.ToTheGate.Length, view.EventCount);
    }

    [Fact]
    public void The_new_events_survive_a_round_trip_through_json()
    {
        var queued = Assert.IsType<ResourceQueued>(SalonJson.ParseEvent(SalonJson.SerializeEvent(QueuedCall(4, 3))));
        Assert.Equal((3L, (string?)null, 2, 3, 4L), (queued.Call, queued.Check, queued.Place, queued.Total, queued.Seq));
        Assert.Equal(Claim, queued.Claim);

        var granted = Assert.IsType<ResourceGranted>(SalonJson.ParseEvent(SalonJson.SerializeEvent(
            new ResourceGranted { StepId = "check", Attempt = 2, Check = "build", Claim = Claim, WaitedMs = 1234 })));
        Assert.Equal(("build", (long?)null, 1234L), (granted.Check, granted.Call, granted.WaitedMs));
        Assert.Equal(Claim, granted.Claim);
    }
}
