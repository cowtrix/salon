using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class DeskRecordTests
{
    [Fact]
    public async Task Listing_and_looking_for_what_is_due_open_no_ended_tasks_log()
    {
        using var desk = new DeskFixture();
        await End(desk, "recorded", new SimulatedChecks());
        await End(desk, "unrecorded", new SimulatedChecks());
        await desk.Start("open", DeskFixture.Breaks);
        await desk.Start("merged", Passing);
        Assert.True((await desk.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).DecideAsync("merged", approve: true)).Merge!.Done);
        var merged = Path.Combine(desk.Repo.TasksDirectory, "merged");
        var recorded = Path.Combine(desk.Repo.TasksDirectory, "recorded");
        var unrecorded = Path.Combine(desk.Repo.TasksDirectory, "unrecorded");
        // As a task that ended before records were written.
        File.Delete(Path.Combine(unrecorded, "record.json"));

        var opened = EventStore.LogsOpened(recorded);
        var openedMerged = EventStore.LogsOpened(merged);
        var list = await desk.Call(Desk.ListTasks);
        // The first list read the log that had no record, and wrote one.
        var openedSince = EventStore.LogsOpened(unrecorded);
        await desk.Call(Desk.ListTasks);
        desk.Room.EscalationDue();
        desk.Room.ActCause();
        desk.Room.ActSubject();

        Assert.Equal(opened, EventStore.LogsOpened(recorded));
        Assert.Equal(openedSince, EventStore.LogsOpened(unrecorded));
        Assert.Equal(openedMerged, EventStore.LogsOpened(merged));
        Assert.Contains("TST-TK-1", list);
        Assert.Contains("TST-TK-2", list);
        Assert.Contains("TST-TK-3", list);
        Assert.Contains("its work is in the last commit", list);
    }

    [Fact]
    public async Task The_status_of_an_ended_task_still_tells_what_only_its_log_holds()
    {
        using var desk = new DeskFixture();
        var checks = new SimulatedChecks();
        checks.Table.Answers("echo ok", 1, "boom");
        await End(desk, "t", checks);
        // With the project's configuration, a view of a log has the reports of its checks, which a record leaves out.
        var room = TestEngine.DeskRoom(desk.Data, DeskFixture.Key, desk.Repo.Root, ["direct"], "model-a", desk.Repo.Source, DefaultConfig);

        var status = await room.Tools(desk.Host).CallAsync(Desk.TaskStatus, ["t"], CancellationToken.None);

        Assert.Contains("Check `build` failed", status.Text);
    }

    [Fact]
    public async Task The_report_of_an_ended_task_still_holds_the_attempts_closing_words()
    {
        using var desk = new DeskFixture();
        // Longer than a record keeps of a reason, with what matters at its end.
        var words = $"{new string('a', 150)} the compiler is missing.";
        await End(desk, "t", new SimulatedChecks(), Passing with { Succeeded = false, Result = words });

        desk.Room.ReportTasks(desk.Host);

        Assert.Contains("the compiler is missing", Assert.Single(desk.State.Lines).Text);
    }

    /// <summary>A task that has ended: it is declined, whether it stood at its approval or had escalated.</summary>
    private static async Task End(DeskFixture desk, string id, SimulatedChecks checks, FakeAttempt? attempt = null)
    {
        var driver = desk.Repo.DriverWithChecks(new FakeProvider(Script(attempt ?? Passing)), checks);
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = id, DispatchedBy = Desk.Dispatcher });
        await driver.GiveUpAsync(id);
    }
}
