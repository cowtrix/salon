using Salon.Core;
using Salon.Engine;

namespace Salon.Host.Tests;

public class StopTaskHostTests
{
    private static void WaitForEnd(System.Diagnostics.Process process)
    {
        Assert.True(process.WaitForExit(TimeSpan.FromSeconds(60)), "the driver was not ended");
    }

    [Fact]
    public void Abandoning_a_task_driven_by_another_process_ends_that_process_and_what_it_started()
    {
        using var held = new HeldTask();
        var waiter = held.WaiterId;
        Assert.True(HeldTask.IsRunning(held.Driver.Id));
        Assert.True(HeldTask.IsRunning(waiter));

        var (exitCode, output) = held.Salon("abandon", HeldTask.Id, "--reason", "not wanted");

        Assert.True(exitCode == 2, output);
        Assert.Contains("task held: Escalated", output);
        WaitForEnd(held.Driver);
        HeldTask.WaitFor(() => !HeldTask.IsRunning(waiter), "the driver's check to end");
        Assert.Null(TaskLock.Driver(held.Folder));
    }

    [Fact]
    public void The_task_is_recorded_as_stopped_while_it_ran_then_given_up_and_finished()
    {
        using var held = new HeldTask();

        held.Salon("abandon", HeldTask.Id, "--reason", "not wanted");

        var events = held.Repo.Events(HeldTask.Id);
        var escalated = Assert.Single(events.OfType<Escalated>());
        Assert.StartsWith("Stopped while it ran, by ", escalated.Reason);
        var given = Assert.Single(events.OfType<GivenUp>());
        Assert.Equal("not wanted", given.Reason);
        Assert.True(escalated.Seq < given.Seq);
        var finished = Assert.Single(events.OfType<TaskFinished>());
        Assert.Equal(TaskOutcome.Escalated, finished.Outcome);
        Assert.True(given.Seq < finished.Seq);
        Assert.True(TaskState.Fold(events).Finished);
    }

    [Fact]
    public void A_task_that_was_abandoned_while_driven_cannot_be_abandoned_again()
    {
        using var held = new HeldTask();
        held.Salon("abandon", HeldTask.Id);
        var before = held.Repo.Events(HeldTask.Id).Count;

        var (exitCode, output) = held.Salon("abandon", HeldTask.Id);

        Assert.Equal(4, exitCode);
        Assert.Contains("is not running", output);
        Assert.Equal(before, held.Repo.Events(HeldTask.Id).Count);
    }

    [Fact]
    public void Abandoning_a_task_whose_driver_has_already_gone_ends_it_without_a_process_to_stop()
    {
        using var held = new HeldTask();
        var waiter = held.WaiterId;
        held.Driver.Kill();
        held.Driver.WaitForExit();
        HeldTask.WaitFor(() => !HeldTask.IsRunning(waiter), "the killed driver's check to end");
        Assert.Null(TaskLock.Driver(held.Folder));

        var (exitCode, output) = held.Salon("abandon", HeldTask.Id, "--reason", "it stalled");

        Assert.True(exitCode == 2, output);
        var events = held.Repo.Events(HeldTask.Id);
        Assert.Equal("Stopped while it ran, by " + events.OfType<GivenUp>().Single().By + ".", events.OfType<Escalated>().Single().Reason);
        Assert.Equal("it stalled", events.OfType<GivenUp>().Single().Reason);
        Assert.True(TaskState.Fold(events).Finished);
    }

    [Fact]
    public void Abandoning_a_task_at_its_gate_is_refused_and_changes_nothing()
    {
        using var held = new HeldTask();
        held.LetGo();
        WaitForEnd(held.Driver);
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(held.Repo.Events(HeldTask.Id)).Outcome);
        var before = held.Repo.Events(HeldTask.Id).Count;

        var (exitCode, output) = held.Salon("abandon", HeldTask.Id);

        Assert.Equal(4, exitCode);
        Assert.Contains("At a gate, reject it.", output);
        Assert.Equal(before, held.Repo.Events(HeldTask.Id).Count);
    }
}
