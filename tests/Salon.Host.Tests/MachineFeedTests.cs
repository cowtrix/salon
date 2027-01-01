using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host.Tests;

public sealed class MachineQueueViewTests : IDisposable
{
    private const int GoneProcess = int.MaxValue;

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "salon-tests", "machine-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly string _file;

    public MachineQueueViewTests()
    {
        Directory.CreateDirectory(_folder);
        _file = Path.Combine(_folder, ResourceQueue.FileName);
        File.WriteAllText(Path.Combine(_folder, MachineBudget.FileName), """{ "memoryMb": 6144, "cpus": 8 }""");
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static object Entry(string id, string task, string step, int memory, int cpus, int process, int minute) => new
    {
        id,
        owner = "salon driver",
        task,
        step,
        processId = process,
        startedAt = (DateTimeOffset?)null,
        commandProcessId = (int?)null,
        commandStartedAt = (DateTimeOffset?)null,
        claim = new Dictionary<string, int> { ["memoryMb"] = memory, ["cpus"] = cpus },
        at = new DateTimeOffset(2026, 11, 29, 10, minute, 0, TimeSpan.Zero),
    };

    private void Write(object[] claims, object[] waiters) =>
        File.WriteAllText(_file, JsonSerializer.Serialize(new { claims, waiters }));

    private MachineFeed Feed(params TaskView[] tasks) => new(_folder, new TasksOf(tasks), budget => new ResourceQueue(_folder, budget, TimeProvider.System), interval: TimeSpan.FromMilliseconds(20));

    [Fact]
    public void A_missing_file_is_an_idle_queue()
    {
        var feed = Feed();

        feed.Refresh();

        Assert.True(feed.Machine.Idle);
        Assert.Null(feed.Machine.Problem);
    }

    [Fact]
    public void The_budget_is_read_on_the_first_look_with_no_queue_file()
    {
        var feed = Feed();

        Assert.True(feed.Refresh());

        Assert.Equal((6144, 8), (feed.Machine.MemoryMb, feed.Machine.Processors));
        Assert.True(feed.Machine.Idle);
        Assert.False(feed.Refresh());
    }

    [Fact]
    public void A_budget_file_written_rewritten_or_removed_is_read_while_the_queue_is_quiet()
    {
        var budget = Path.Combine(_folder, MachineBudget.FileName);
        File.Delete(budget);
        var feed = Feed();
        feed.Refresh();

        File.WriteAllText(budget, """{ "memoryMb": 1000, "cpus": 2 }""");
        feed.Refresh();
        Assert.Equal((1000, 2), (feed.Machine.MemoryMb, feed.Machine.Processors));

        File.WriteAllText(budget, """{ "memoryMb": 20000, "cpus": 3 }""");
        Assert.True(feed.Refresh());
        Assert.Equal((20000, 3), (feed.Machine.MemoryMb, feed.Machine.Processors));

        File.Delete(budget);
        Assert.True(feed.Refresh());
        var reported = MachineBudget.Read(_folder);
        Assert.Equal((reported.Of(ResourceNames.Memory), reported.Of(ResourceNames.Cpus)), (feed.Machine.MemoryMb, feed.Machine.Processors));
    }

    [Fact]
    public void An_empty_queue_is_idle()
    {
        Write([], []);
        var feed = Feed();

        feed.Refresh();

        Assert.True(feed.Machine.Idle);
        Assert.Equal(6144, feed.Machine.MemoryMb);
    }

    [Fact]
    public void Claims_and_waiters_show_in_order_with_names_and_sizes()
    {
        var me = Environment.ProcessId;
        Write(
            [Entry("a", "20261129-0001-one", "check", 2048, 2, me, 1), Entry("b", "20261129-0002-two", "build", 2048, 2, me, 2)],
            [Entry("c", "20261129-0003-three", "test", 4096, 4, me, 3), Entry("d", "unknown-task", "lint", 512, 1, me, 4)]);
        var feed = Feed(
            new TaskView { TaskId = "20261129-0001-one", Repository = "demo", Address = "SAL-TK-1", Name = "First" },
            new TaskView { TaskId = "20261129-0003-three", Repository = "demo", Address = "SAL-TK-3", Name = "Third" });

        Assert.True(feed.Refresh());

        var machine = feed.Machine;
        Assert.Equal((6144, 8, 4096, 4), (machine.MemoryMb, machine.Processors, machine.UsedMemoryMb, machine.UsedProcessors));
        Assert.Equal(["SAL-TK-1", "20261129-0002-two"], machine.Claims.Select(c => c.Reference));
        Assert.Equal(["check", "build"], machine.Claims.Select(c => c.Step));
        Assert.Equal("First", machine.Claims[0].Name);
        Assert.Equal("demo", machine.Claims[0].Repository);
        Assert.Null(machine.Claims[1].Name);
        Assert.Equal(new DateTimeOffset(2026, 11, 29, 10, 1, 0, TimeSpan.Zero), machine.Claims[0].Since);
        Assert.Equal(["SAL-TK-3", "unknown-task"], machine.Waiters.Select(w => w.Reference));
        Assert.Equal([4096, 512], machine.Waiters.Select(w => w.MemoryMb));
        Assert.Equal([4, 1], machine.Waiters.Select(w => w.Cpus));
    }

    private sealed class Holding(Dictionary<string, long> held) : IMachineReadings
    {
        public MemoryReading? Memory() => null;

        public long? HoldsMb(string claimId) => held.TryGetValue(claimId, out var holds) ? holds : null;

        public CpuReading? Cpu() => null;

        public long? CpuMs(string claimId) => null;
    }

    /// <summary>A machine whose load a test sets.</summary>
    private sealed class Loads : IMachineReadings
    {
        public MemoryReading? Now { get; set; }

        public CpuReading? Time { get; set; }

        public Dictionary<string, long> Held { get; } = [];

        public Dictionary<string, long> Taken { get; } = [];

        public MemoryReading? Memory() => Now;

        public long? HoldsMb(string claimId) => Held.TryGetValue(claimId, out var holds) ? holds : null;

        public CpuReading? Cpu() => Time;

        public long? CpuMs(string claimId) => Taken.TryGetValue(claimId, out var ms) ? ms : null;
    }

    [Fact]
    public void The_machines_load_is_what_it_uses_less_what_salons_commands_use_or_claim_where_that_is_not_read()
    {
        var me = Environment.ProcessId;
        Write([Entry("a", "t-1", "check", 2048, 2, me, 1), Entry("b", "t-2", "build", 1024, 1, me, 2)], []);
        var loads = new Loads { Now = new MemoryReading(FreeMb: 6144, TotalMb: 16384), Time = new CpuReading(1000, 8000, 8) };
        loads.Held["a"] = 512;
        loads.Taken["a"] = 100;
        var feed = new MachineFeed(_folder, new TasksOf([]), budget => new ResourceQueue(_folder, budget, TimeProvider.System), readings: loads);

        feed.Refresh();

        // 10240 in use, less 512 that one holds and the 1024 the other claims. Salon's 3072 claimed are not its use.
        Assert.Equal(new MachineLoad(16384, 10240, 8704), feed.Machine.MemoryLoad);
        Assert.Null(feed.Machine.CpuLoad);

        // A second on eight processors, five of them busy: one with the first command, and the second claims one.
        loads.Time = new CpuReading(6000, 16000, 8);
        loads.Taken["a"] = 1100;
        Assert.True(feed.Refresh());
        Assert.Equal(new MachineLoad(8, 5, 3), feed.Machine.CpuLoad);

        // No time has passed: the load stands.
        Assert.False(feed.Refresh());
        Assert.Equal(new MachineLoad(8, 5, 3), feed.Machine.CpuLoad);

        // Less is in use than salon's commands claim where their use is not read: none of it is another's.
        loads.Now = new MemoryReading(FreeMb: 15360, TotalMb: 16384);
        Assert.True(feed.Refresh());
        Assert.Equal(new MachineLoad(16384, 1024, 0), feed.Machine.MemoryLoad);
    }

    [Fact]
    public void An_idle_queue_still_follows_the_machines_load_and_a_load_that_cannot_be_read_is_none()
    {
        var loads = new Loads { Now = new MemoryReading(FreeMb: 1024, TotalMb: 2048) };
        var feed = new MachineFeed(_folder, new TasksOf([]), budget => new ResourceQueue(_folder, budget, TimeProvider.System), readings: loads);
        feed.Refresh();
        Assert.Equal(new MachineLoad(2048, 1024, 1024), feed.Machine.MemoryLoad);

        loads.Now = new MemoryReading(FreeMb: 512, TotalMb: 2048);
        Assert.True(feed.Refresh());
        Assert.Equal(new MachineLoad(2048, 1536, 1536), feed.Machine.MemoryLoad);

        loads.Now = null;
        Assert.True(feed.Refresh());
        Assert.Null(feed.Machine.MemoryLoad);
        Assert.Null(feed.Machine.CpuLoad);
    }

    [Fact]
    public void A_claim_held_gives_what_its_command_holds_now_where_that_was_read_and_a_waiter_gives_none()
    {
        var me = Environment.ProcessId;
        Write(
            [Entry("a", "20261129-0001-one", "check", 2048, 2, me, 1), Entry("b", "20261129-0002-two", "build", 1024, 1, me, 2)],
            [Entry("c", "20261129-0003-three", "test", 512, 1, me, 3)]);
        var feed = new MachineFeed(_folder, new TasksOf([]), budget => new ResourceQueue(_folder, budget, TimeProvider.System), interval: TimeSpan.FromMilliseconds(20),
            readings: new Holding(new() { ["a"] = 700, ["c"] = 1 }));

        feed.Refresh();

        Assert.Equal([700L, null], feed.Machine.Claims.Select(c => c.HoldsMb));
        Assert.Equal([2048, 1024], feed.Machine.Claims.Select(c => c.MemoryMb));
        Assert.Null(Assert.Single(feed.Machine.Waiters).HoldsMb);
    }

    [Fact]
    public void The_view_says_what_holds_the_line_and_which_waiter_is_a_branch_check()
    {
        var me = Environment.ProcessId;
        Write([Entry("a", "t-1", "check", 2048, 2, me, 1)], [Entry("b", "SAL-PL-3", "branch check", 512, 1, me, 2)]);
        var loads = new Loads { Now = new MemoryReading(FreeMb: 1024, TotalMb: 16384) };
        loads.Held["a"] = 2048;
        var feed = new MachineFeed(_folder, new TasksOf([]), budget => new ResourceQueue(_folder, budget, TimeProvider.System), readings: loads);

        feed.Refresh();

        Assert.Equal(Lack.MachineMemory, feed.Machine.Lacks);
        Assert.True(Assert.Single(feed.Machine.Waiters).BranchCheck);
        Assert.False(Assert.Single(feed.Machine.Claims).BranchCheck);

        // Without a reading of the machine, only the budget holds the line: all eight processors are claimed.
        Write([Entry("a", "t-1", "check", 1024, 8, me, 1)], [Entry("b", "t-2", "check", 512, 1, me, 2)]);
        var budgetOnly = Feed();
        budgetOnly.Refresh();
        Assert.Equal(Lack.Processors, budgetOnly.Machine.Lacks);

        // Nothing waits: nothing is lacked.
        Write([Entry("a", "t-1", "check", 1024, 8, me, 1)], []);
        var quiet = Feed();
        quiet.Refresh();
        Assert.Null(quiet.Machine.Lacks);
    }

    [Fact]
    public void A_branch_check_names_the_repository_of_its_plan_only_where_one_repository_has_it()
    {
        static RepositoryPlan Plan(string repository, int number) =>
            new(repository, new PlanView { Address = new Address("SAL", Addresses.Plan, number), Title = "A plan" });
        var me = Environment.ProcessId;
        Write(
            [Entry("a", "SAL-PL-1", "branch check", 512, 1, me, 1)],
            [Entry("b", "SAL-PL-2", "branch check", 512, 1, me, 2), Entry("c", "SAL-PL-3", "branch check", 512, 1, me, 3)]);
        var feed = new MachineFeed(_folder, new TasksOf([], Plan("demo", 1), Plan("demo", 3), Plan("other", 3)),
            budget => new ResourceQueue(_folder, budget, TimeProvider.System));

        feed.Refresh();

        Assert.Equal("demo", Assert.Single(feed.Machine.Claims).Repository);
        // One of no known plan, and one of an address two repositories have.
        Assert.Equal([null, null], feed.Machine.Waiters.Select(w => w.Repository));
    }

    [Fact]
    public void The_branch_check_of_a_tasks_merge_is_filled_in_from_the_task()
    {
        Write([Entry("a", "20261129-0001-one", "branch check", 512, 1, Environment.ProcessId, 1)], []);
        var feed = Feed(new TaskView { TaskId = "20261129-0001-one", Repository = "demo", Address = "SAL-TK-1", Name = "First" });

        feed.Refresh();

        var check = Assert.Single(feed.Machine.Claims);
        Assert.Equal(("demo", "SAL-TK-1", "First", true), (check.Repository, check.Address, check.Name, check.BranchCheck));
    }

    [Fact]
    public void A_claims_command_is_carried_to_the_view_and_a_change_of_it_changes_the_view()
    {
        var plain = Entry("a", "t-1", "check", 1024, 1, Environment.ProcessId, 1);
        Write([plain], []);
        var feed = Feed();
        feed.Refresh();
        Assert.Null(Assert.Single(feed.Machine.Claims).Command);

        var entry = JsonSerializer.SerializeToNode(plain)!.AsObject();
        entry["command"] = "dotnet build";
        Write([entry], []);

        Assert.True(feed.Refresh());
        Assert.Equal("dotnet build", Assert.Single(feed.Machine.Claims).Command);
    }

    [Fact]
    public void A_file_that_cannot_be_understood_is_a_problem_naming_it()
    {
        File.WriteAllText(_file, "{ not json");
        var feed = Feed();

        feed.Refresh();

        Assert.False(feed.Machine.Idle);
        Assert.Contains(ResourceQueue.FileName, feed.Machine.Problem);
        Assert.Empty(feed.Machine.Claims);
    }

    [Fact]
    public void A_claim_whose_process_has_gone_is_not_held()
    {
        Write([Entry("a", "gone-task", "check", 2048, 2, GoneProcess, 1), Entry("b", "live-task", "build", 1024, 1, Environment.ProcessId, 2)], [Entry("c", "gone-waiter", "x", 1, 1, GoneProcess, 3)]);
        var feed = Feed();

        feed.Refresh();

        Assert.Equal(["live-task"], feed.Machine.Claims.Select(c => c.TaskId));
        Assert.Equal(1024, feed.Machine.UsedMemoryMb);
        Assert.Empty(feed.Machine.Waiters);
    }

    [Fact]
    public void The_view_changes_when_the_file_changes()
    {
        var feed = Feed();
        var raised = new TaskCompletionSource();
        feed.Changed += () => raised.TrySetResult();
        Write([Entry("a", "t-1", "check", 1024, 1, Environment.ProcessId, 1)], []);

        Assert.True(feed.Refresh());
        Assert.True(raised.Task.IsCompleted);
        Assert.Single(feed.Machine.Claims);

        Write([], []);
        Assert.True(feed.Refresh());
        Assert.True(feed.Machine.Idle);
        Assert.False(feed.Refresh());
    }

    [Fact]
    public async Task The_running_feed_notices_a_change_by_itself()
    {
        var feed = Feed();
        var raised = new TaskCompletionSource();
        // The first look raises Changed for the budget alone, before the queue file may be written.
        feed.Changed += () =>
        {
            if (feed.Machine.Claims.Count > 0)
            {
                raised.TrySetResult();
            }
        };
        await feed.StartAsync(CancellationToken.None);
        try
        {
            Write([Entry("a", "t-1", "check", 1024, 1, Environment.ProcessId, 1)], []);
            await raised.Task.WaitAsync(TimeSpan.FromSeconds(30));
            Assert.Single(feed.Machine.Claims);
        }
        finally
        {
            await feed.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public void Reading_writes_nothing()
    {
        Write([Entry("a", "gone-task", "check", 2048, 2, GoneProcess, 1)], [Entry("b", "live", "x", 1, 1, Environment.ProcessId, 2)]);
        var bytes = File.ReadAllBytes(_file);
        var stamp = File.GetLastWriteTimeUtc(_file);
        var before = Directory.GetFileSystemEntries(_folder).Order().ToList();
        var feed = Feed();

        feed.Refresh();
        feed.Refresh();

        Assert.Equal(bytes, File.ReadAllBytes(_file));
        Assert.Equal(stamp, File.GetLastWriteTimeUtc(_file));
        Assert.Equal(before, Directory.GetFileSystemEntries(_folder).Order().ToList());
    }

    private sealed class TasksOf(TaskView[] tasks, params RepositoryPlan[] plans) : ITaskFeed
    {
        public IReadOnlyList<RepositoryPlan> Plans => plans;

        public IReadOnlyList<RepositoryView> Repositories => [];

        public string? Problem => null;

        public IReadOnlyList<TaskView> Tasks => tasks;

        public event Action? Changed
        {
            add { }
            remove { }
        }

        public TaskView? Find(string repository, string taskId) => tasks.FirstOrDefault(t => t.Repository == repository && t.TaskId == taskId);

        public Task<string?> ChangeAsync(string repository, string taskId) => Task.FromResult<string?>(null);

        public Task<string?> RecordAsync(string repository, string taskId, string fileName) => Task.FromResult<string?>(null);
    }
}
