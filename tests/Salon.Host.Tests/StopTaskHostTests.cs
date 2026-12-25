using Salon.Core;
using System.Diagnostics;
using System.Text.Json;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

// On git: what is stopped or given up is a task driven by a process of its own, which is given git.
[Trait("Tier", "process")]
public class StopTaskHostTests
{
    private static void WaitForEnd(System.Diagnostics.Process process)
    {
        Assert.True(process.WaitForExit(TimeSpan.FromSeconds(60)), "the driver was not ended");
    }

    [Fact]
    public void Declining_a_task_driven_by_another_process_ends_it_and_what_it_started_and_records_it_stopped_then_given_up()
    {
        using var held = new HeldTask();
        var waiter = held.WaiterId;
        Assert.True(HeldTask.IsRunning(held.Driver.Id));
        Assert.True(HeldTask.IsRunning(waiter));

        var (warned, warning) = held.Salon("decline", HeldTask.Id, "--reason", "not wanted");
        Assert.True(warned == Salon.Cli.Program.NotConfirmed, warning);
        Assert.True(HeldTask.IsRunning(held.Driver.Id));
        Assert.True(HeldTask.IsRunning(waiter));

        var (exitCode, output) = held.Salon("decline", HeldTask.Id, "--reason", "not wanted", "--yes");

        Assert.True(exitCode == 2, output);
        Assert.Contains("task held: Declined (it was Escalated)", output);
        WaitForEnd(held.Driver);
        HeldTask.WaitFor(() => !HeldTask.IsRunning(waiter), "the driver's check to end");
        Assert.Null(TaskLock.Driver(held.Folder));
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
    public void A_task_that_was_declined_while_driven_cannot_be_declined_again()
    {
        using var held = new HeldTask();
        held.Salon("decline", HeldTask.Id, "--yes");
        var before = held.Repo.Events(HeldTask.Id).Count;

        var (exitCode, output) = held.Salon("decline", HeldTask.Id);

        Assert.Equal(4, exitCode);
        Assert.Contains("is not running", output);
        Assert.Equal(before, held.Repo.Events(HeldTask.Id).Count);
    }

    [Fact]
    public void Declining_a_task_whose_driver_has_already_gone_ends_it_without_a_process_to_stop()
    {
        using var held = new HeldTask();
        var waiter = held.WaiterId;
        held.Driver.Kill();
        held.Driver.WaitForExit();
        HeldTask.WaitFor(() => !HeldTask.IsRunning(waiter), "the killed driver's check to end");
        Assert.Null(TaskLock.Driver(held.Folder));

        var (exitCode, output) = held.Salon("decline", HeldTask.Id, "--reason", "it stalled");

        Assert.True(exitCode == 2, output);
        var events = held.Repo.Events(HeldTask.Id);
        Assert.Equal("Stopped while it ran, by " + events.OfType<GivenUp>().Single().By + ".", events.OfType<Escalated>().Single().Reason);
        Assert.Equal("it stalled", events.OfType<GivenUp>().Single().Reason);
        Assert.True(TaskState.Fold(events).Finished);
    }

    [Fact]
    public void Declining_a_task_at_its_gate_declines_it_and_exits_as_an_escalated_task_does()
    {
        using var held = new HeldTask();
        held.LetGo();
        WaitForEnd(held.Driver);
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(held.Repo.Events(HeldTask.Id)).Outcome);

        var (exitCode, output) = held.Salon("decline", HeldTask.Id);

        Assert.True(exitCode == 2, output);
        var state = TaskState.Fold(held.Repo.Events(HeldTask.Id));
        Assert.True(state.Finished);
        Assert.True(state.GivenUp);
        Assert.Equal(TaskOutcome.Escalated, state.Outcome);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Declining_a_task_that_waits_leaves_the_process_holding_it_alive(bool escalated)
    {
        using var repo = new TestRepo();
        var script = Path.Combine(repo.Root, ".git", "fake-script.json");
        File.WriteAllText(script, Script(escalated ? Failing : Passing).ToJson());
        var driver = repo.Driver(new FakeProvider(Script(escalated ? Failing : Passing)));
        await driver.StartAsync(
            Templates.Load(escalated ? "reviewed" : "direct"),
            new TaskOptions { TaskId = "r", ProviderName = "fake", ProviderOptions = new Dictionary<string, string> { ["script"] = script } });
        var folder = Path.Combine(repo.TasksDirectory, "r");
        var waiting = TaskState.Fold(repo.Events("r")).Outcome;
        Assert.Equal(escalated ? TaskOutcome.Escalated : TaskOutcome.AwaitingGate, waiting);
        var before = repo.Events("r").Count;

        var info = new ProcessStartInfo("powershell")
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
            ArgumentList =
            {
                "-NoProfile",
                "-Command",
                $"$f = [IO.File]::Open('{Path.Combine(folder, TaskLock.LockFile)}', 'OpenOrCreate', 'ReadWrite', 'None'); 'ready'; Start-Sleep -Seconds 600",
            },
        };
        using var holder = Process.Start(info)!;
        try
        {
            Assert.Equal("ready", holder.StandardOutput.ReadLine());
            File.WriteAllText(
                Path.Combine(folder, TaskLock.OwnerFile),
                JsonSerializer.Serialize(new { processId = holder.Id, startedAt = new DateTimeOffset(holder.StartTime.ToUniversalTime()) }));
            Assert.Equal(holder.Id, TaskLock.Driver(folder)?.ProcessId);

            var (exitCode, output) = Commands.Run("dotnet", repo.Root, [], [HeldTask.Cli, "decline", "r"]);

            Assert.Equal(4, exitCode);
            Assert.Contains($"process {holder.Id}", output);
            Assert.True(HeldTask.IsRunning(holder.Id), "the process holding the task was ended");
            Assert.Equal(before, repo.Events("r").Count);
        }
        finally
        {
            if (!holder.HasExited)
            {
                holder.Kill(entireProcessTree: true);
            }

            holder.WaitForExit();
        }
    }
}
