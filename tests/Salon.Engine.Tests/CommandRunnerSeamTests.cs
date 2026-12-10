using System.Diagnostics;
using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

public class TableCommandRunnerTests
{
    private static CommandRequest Request(string line) => new(line, "somewhere", TimeSpan.FromMinutes(1));

    [Fact]
    public async Task It_answers_an_exact_line_and_records_the_request()
    {
        var table = new TableCommandRunner().Answers("build it", 3, "out", TimeSpan.FromSeconds(2));

        var result = await table.RunAsync(Request("build it"), CancellationToken.None);

        Assert.Equal(new ToolProcessResult(3, "out", TimeSpan.FromSeconds(2), ToolProcessEnd.Completed), result);
        Assert.Equal(["build it"], table.CommandLines);
        Assert.Equal("somewhere", Assert.Single(table.Requests).WorkingDirectory);
    }

    [Fact]
    public async Task An_exact_line_wins_over_a_pattern_and_a_pattern_answers_the_rest()
    {
        var table = new TableCommandRunner().AnswersMatching("^dotnet ", 5).Answers("dotnet test", 0);

        Assert.Equal(0, (await table.RunAsync(Request("dotnet test"), CancellationToken.None)).ExitCode);
        Assert.Equal(5, (await table.RunAsync(Request("dotnet build"), CancellationToken.None)).ExitCode);
    }

    [Fact]
    public async Task It_answers_timed_out_and_stopped_as_ends()
    {
        var table = new TableCommandRunner().TimesOut("slow").Stops("cut");

        Assert.Equal(ToolProcessEnd.TimedOut, (await table.RunAsync(Request("slow"), CancellationToken.None)).End);
        Assert.Equal(ToolProcessEnd.Stopped, (await table.RunAsync(Request("cut"), CancellationToken.None)).End);
    }

    [Fact]
    public async Task It_never_calls_the_started_callback()
    {
        var called = false;
        var table = new TableCommandRunner().Answers("x");

        await table.RunAsync(Request("x") with { Started = _ => called = true }, CancellationToken.None);

        Assert.False(called);
    }

    [Fact]
    public async Task A_command_with_no_answer_throws_and_names_it()
    {
        var table = new TableCommandRunner().Answers("known");

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => table.RunAsync(Request("unknown"), CancellationToken.None));

        Assert.Contains("unknown", error.Message);
        Assert.Equal(["unknown"], table.CommandLines);
    }

    [Fact]
    public async Task A_held_answer_waits_for_its_release_and_a_stop_ends_the_wait()
    {
        var table = new TableCommandRunner();
        var held = table.Holds("held", 4);

        var running = table.RunAsync(Request("held"), CancellationToken.None);
        await table.ArrivedAsync(TimeSpan.FromMinutes(1));
        Assert.False(running.IsCompleted);
        held.Release();
        Assert.Equal(4, (await running.WaitAsync(TimeSpan.FromMinutes(1))).ExitCode);

        using var stop = new CancellationTokenSource();
        var other = new TableCommandRunner();
        other.Holds("held");
        var waiting = other.RunAsync(Request("held"), stop.Token);
        await stop.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting.WaitAsync(TimeSpan.FromMinutes(1)));
    }
}

public class ShellCommandRunnerContractTests
{
    [Fact]
    public void The_shell_runner_is_a_command_runner_and_one_instance_serves_all()
    {
        ICommandRunner runner = ShellCommandRunner.Instance;

        Assert.Same(runner, ShellCommandRunner.Instance);
    }

    [Fact]
    public void A_request_carries_the_line_the_directory_the_timeout_the_limit_and_the_callback()
    {
        Action<Process> callback = _ => { };

        var request = new CommandRequest("line", "dir", TimeSpan.FromSeconds(3), 7, callback);

        Assert.Equal(("line", "dir", TimeSpan.FromSeconds(3), 7), (request.CommandLine, request.WorkingDirectory, request.Timeout, request.OutputLimit));
        Assert.Same(callback, request.Started);
        Assert.Null(new CommandRequest("a", "b", TimeSpan.Zero).OutputLimit);
    }
}

public class CommandRunnerSourceTests
{
    private static string EngineSource(string file)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Salon.slnx")))
        {
            directory = directory.Parent;
        }

        return File.ReadAllText(Path.Combine(directory.FullName, "src", "Salon.Engine", file));
    }

    [Theory]
    [InlineData("Driver.cs")]
    [InlineData("StepTools.cs")]
    public void The_driver_and_the_step_tools_run_commands_only_through_the_runner(string file)
    {
        var text = EngineSource(file);

        Assert.DoesNotContain("ToolProcess.RunShellAsync", text);
        Assert.DoesNotContain("Processes.", text);
    }
}

[Trait("Tier", "process")]
public class CommandRunnerSeamTests
{
    private const string Build = "table-build --all";
    private const string Test = "table-test --all";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Dictionary<string, int> Small = new() { [ResourceNames.Memory] = 100, [ResourceNames.Processors] = 1 };

    // Only ends a hung test: under the whole tier, work that takes seconds alone has taken minutes.
    private static readonly TimeSpan Hung = TimeSpan.FromMinutes(5);

    private sealed class Claim(Queue queue) : IResourceClaim
    {
        public string Id { get; } = Guid.NewGuid().ToString("N");

        public int Disposed;
        public bool Attached;

        public void Attach(Process command) => Attached = true;

        public void Dispose()
        {
            Interlocked.Increment(ref Disposed);
            queue.Released.Release();
        }
    }

    private sealed class Queue : IResourceQueue
    {
        public ResourceBudget Budget { get; } = ResourceBudget.Of(1000, 4);
        public readonly List<Claim> Claims = [];
        public readonly SemaphoreSlim Free = new(0);
        public readonly SemaphoreSlim Released = new(0);

        public async Task<IResourceClaim> ClaimAsync(ResourceRequest request, CancellationToken cancel = default, Action<QueuePlace>? queued = null)
        {
            queued?.Invoke(new QueuePlace(1, 2));
            await Free.WaitAsync(cancel);
            var claim = new Claim(this);
            lock (Claims)
            {
                Claims.Add(claim);
            }

            return claim;
        }
    }

    private static SalonConfig Config(Dictionary<string, int>? buildClaim = null) =>
        DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = Test },
            CheckClaims = buildClaim is null
                ? new Dictionary<string, IReadOnlyDictionary<string, int>>()
                : new Dictionary<string, IReadOnlyDictionary<string, int>> { ["build"] = buildClaim, ["test"] = new Dictionary<string, int>() },
        };

    private static Driver DriverOver(TestRepo repo, TableCommandRunner table)
    {
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Commands = table;
        return driver;
    }

    private static void AssertNoProcessWasStarted(TableCommandRunner table)
    {
        Assert.NotEmpty(table.Requests);
        // The queue's attach may be handed over with a request; the table never calls it, so no process was there to attach.
        Assert.All(table.CommandLines, line => Assert.Contains(line, new[] { Build, Test }));
    }

    [Fact]
    public async Task Checks_that_pass_end_the_step_and_are_recorded_without_a_process()
    {
        using var repo = new TestRepo(Config());
        var table = new TableCommandRunner().Answers(Build, 0, "built").Answers(Test, 0, "tested");

        var result = await DriverOver(repo, table).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal([Build, Test], table.CommandLines);
        Assert.Equal([("build", 0, "built"), ("test", 0, "tested")], events.OfType<CheckResult>().Select(c => (c.Name, c.ExitCode, c.Output)));
        Assert.True(events.OfType<StepFinished>().Single(f => f.StepId == "check").Succeeded);
        Assert.All(table.Requests, r => Assert.Equal(int.MaxValue, r.OutputLimit));
        AssertNoProcessWasStarted(table);
    }

    [Fact]
    public async Task A_check_records_what_its_command_was_measured_to_take_and_one_not_measured_records_nothing()
    {
        using var repo = new TestRepo(Config());
        var table = new TableCommandRunner().Answers(Build, 0, "built", usage: new CommandUsage(512, 1500)).Answers(Test, 0, "tested");

        var result = await DriverOver(repo, table).StartAsync(Direct, new TaskOptions());

        Assert.Equal(
            [("build", (long?)512, (long?)1500), ("test", null, null)],
            repo.Events(result.TaskId).OfType<CheckResult>().Select(c => (c.Name, c.PeakMemoryMb, c.ProcessorMs)));
    }

    [Fact]
    public async Task An_agents_call_records_what_its_command_was_measured_to_take()
    {
        using var repo = new TestRepo(Config());
        var table = new TableCommandRunner().Answers(Build, 0, "built", usage: new CommandUsage(700, 2400)).Answers(Test, 0, "tested");
        var driver = repo.Driver(new FakeProvider(Script(Passing with { ToolCalls = [new FakeToolCall { Tool = "build" }] })));
        driver.Commands = table;

        var result = await driver.StartAsync(Direct, new TaskOptions());

        var call = Assert.Single(repo.Events(result.TaskId).OfType<ToolCallFinished>(), f => f.StepId == "implement");
        Assert.Equal(((long?)700, (long?)2400), (call.PeakMemoryMb, call.ProcessorMs));
    }

    [Fact]
    public async Task A_failing_check_is_recorded_stops_the_later_ones_and_escalates()
    {
        using var repo = new TestRepo(Config());
        var table = new TableCommandRunner().Answers(Build, 7, "boom").Answers(Test, 0);

        var result = await DriverOver(repo, table).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var first = events.OfType<CheckResult>().First();
        Assert.Equal(("build", 7, "boom"), (first.Name, first.ExitCode, first.Output));
        Assert.DoesNotContain(Test, table.CommandLines);
        Assert.False(events.OfType<StepFinished>().First(f => f.StepId == "check").Succeeded);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        AssertNoProcessWasStarted(table);
    }

    [Fact]
    public async Task A_check_that_times_out_is_recorded_as_minus_one_with_the_reason()
    {
        using var repo = new TestRepo(Config());
        var table = new TableCommandRunner().TimesOut(Build, "partial");
        var driver = DriverOver(repo, table);
        driver.CheckTimeout = TimeSpan.FromMinutes(2);

        var result = await driver.StartAsync(Direct, new TaskOptions());

        var check = repo.Events(result.TaskId).OfType<CheckResult>().First();
        Assert.Equal(-1, check.ExitCode);
        Assert.Contains("partial", check.Output);
        // CheckOutput and Friction read this line back out of a check's output.
        Assert.Contains("[The check was stopped after 2 minutes.]", check.Output);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal(TimeSpan.FromMinutes(2), table.Requests[0].Timeout);
        AssertNoProcessWasStarted(table);
    }

    [Fact]
    public async Task A_check_behind_a_claim_waits_in_the_queue_then_runs_and_releases_without_attaching()
    {
        using var repo = new TestRepo(Config(Small));
        var queue = new Queue();
        var table = new TableCommandRunner().Answers(Build).Answers(Test);
        var driver = DriverOver(repo, table);
        driver.Resources = queue;

        var running = driver.StartAsync(Direct, new TaskOptions());
        await Task.Delay(500);
        Assert.False(running.IsCompleted);
        Assert.Empty(table.Requests);

        queue.Free.Release(10);
        var result = await running.WaitAsync(Hung);

        var events = repo.Events(result.TaskId);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var claim = Assert.Single(queue.Claims);
        Assert.Equal(1, claim.Disposed);
        Assert.False(claim.Attached);
        Assert.Single(events.OfType<ResourceQueued>());
        Assert.Single(events.OfType<ResourceGranted>());
        Assert.Equal([Build, Test], table.CommandLines);
        AssertNoProcessWasStarted(table);
    }

    [Fact]
    public async Task A_held_check_keeps_the_task_running_until_released()
    {
        using var repo = new TestRepo(Config());
        var table = new TableCommandRunner().Answers(Test);
        var held = table.Holds(Build);

        var running = DriverOver(repo, table).StartAsync(Direct, new TaskOptions());
        await table.ArrivedAsync(Hung);
        await Task.Delay(300);
        Assert.False(running.IsCompleted);

        held.Release();
        var result = await running.WaitAsync(Hung);

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        AssertNoProcessWasStarted(table);
    }

    [Fact]
    public async Task Stopping_the_task_ends_a_held_check_with_no_result_recorded()
    {
        using var repo = new TestRepo(Config());
        var table = new TableCommandRunner();
        table.Holds(Build);
        using var stop = new CancellationTokenSource();

        var running = DriverOver(repo, table).StartAsync(Direct, new TaskOptions(), stop.Token);
        await table.ArrivedAsync(TimeSpan.FromSeconds(120));
        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running.WaitAsync(TimeSpan.FromSeconds(120)));
        var taskId = new DirectoryInfo(repo.TasksDirectory).GetDirectories().Single().Name;
        Assert.Empty(repo.Events(taskId).OfType<CheckResult>());
    }
}
