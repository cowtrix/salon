using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class CheckQueueTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    // Long enough for a whole task on a loaded machine: it only ends a test that would hang.
    private static readonly TimeSpan Hung = TimeSpan.FromMinutes(5);
    internal static readonly Dictionary<string, int> Small = new() { [ResourceNames.Memory] = 100, [ResourceNames.Processors] = 1 };

    private static readonly Dictionary<string, int> Nothing = [];

    internal static SalonConfig WithBuild(SalonConfig config, string command, Dictionary<string, int>? claim) =>
        config with
        {
            Checks = new Dictionary<string, string> { ["build"] = command, ["test"] = PassingTest },
            CheckClaims = claim is null
                ? new Dictionary<string, IReadOnlyDictionary<string, int>> { ["test"] = Nothing }
                : new Dictionary<string, IReadOnlyDictionary<string, int>> { ["build"] = claim, ["test"] = Nothing },
        };

    private static SalonConfig WithBuild(string command, Dictionary<string, int>? claim) => WithBuild(DefaultConfig, command, claim);

    internal sealed class FakeClaim(FakeQueue queue) : IResourceClaim
    {
        public string Id { get; } = Guid.NewGuid().ToString("N");

        public int Disposed;
        public bool ThrowOnAttach;
        public Process? Attached;

        public WaitShares? Waited { get; init; }

        public void Attach(Process command)
        {
            Attached = command;
            if (ThrowOnAttach)
            {
                throw new InvalidOperationException("no");
            }
        }

        public void Dispose()
        {
            Interlocked.Increment(ref Disposed);
            queue.Released.Release();
        }
    }

    internal sealed class FakeQueue(ResourceBudget? budget = null) : IResourceQueue
    {
        public ResourceBudget Budget { get; } = budget ?? ResourceBudget.Of(1000, 4);
        public CommandRuns? Runs { get; init; }
        public bool Throws;
        public bool Hold;
        public WaitShares? Shares;
        public string? Broken;
        public readonly List<ResourceRequest> Requests = [];
        public readonly List<FakeClaim> Claims = [];
        public readonly SemaphoreSlim Released = new(0);
        public readonly SemaphoreSlim Granted = new(0);
        public readonly SemaphoreSlim Free = new(0);

        public readonly SemaphoreSlim Waiting = new(0);

        /// <summary>Run between a claim's being granted and its being given back, with the token that ends the wait for it.</summary>
        public Func<CancellationToken, Task>? Granting;

        public async Task<IResourceClaim> ClaimAsync(ResourceRequest request, CancellationToken cancel = default, Action<QueuePlace>? queued = null)
        {
            lock (Requests)
            {
                Requests.Add(request);
            }

            if (Broken is not null)
            {
                throw new ResourceQueueException(Broken);
            }

            if (Hold)
            {
                queued?.Invoke(new QueuePlace(1, 2));
                Waiting.Release();
                await Free.WaitAsync(cancel);
            }

            var claim = new FakeClaim(this) { ThrowOnAttach = Throws, Waited = Shares };
            lock (Claims)
            {
                Claims.Add(claim);
            }

            Granted.Release();
            if (Granting is { } granting)
            {
                await granting(cancel);
            }

            return claim;
        }
    }

    private static async Task<(TaskResult Result, IReadOnlyList<TaskEvent> Events)> Run(
        SimulatedTestRepo repo, IResourceQueue? queue, SimulatedChecks? checks = null)
    {
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks);
        driver.Resources = queue;
        var result = await driver.StartAsync(Direct, new TaskOptions());
        return (result, repo.Events(result.TaskId));
    }

    [Fact]
    public async Task A_check_declared_to_claim_nothing_does_not_touch_the_queue()
    {
        using var repo = new SimulatedTestRepo(WithBuild("echo ok", Nothing));
        var queue = new FakeQueue();

        var (_, events) = await Run(repo, queue);

        Assert.Empty(queue.Requests);
        Assert.Equal(2, events.OfType<CheckResult>().Count());
    }

    [Fact]
    public async Task A_check_with_no_claim_declared_and_no_run_kept_claims_a_third_of_the_budget()
    {
        using var repo = new SimulatedTestRepo(WithBuild("echo ok", null));
        var queue = new FakeQueue();

        await Run(repo, queue);

        Assert.Equal(ClaimEstimate.Of(queue.Budget, []), Assert.Single(queue.Requests).Claim);
    }

    [Fact]
    public async Task A_check_with_no_claim_declared_claims_the_estimate_from_its_runs_and_records_what_it_took()
    {
        using var repo = new SimulatedTestRepo(WithBuild("echo ok", null));
        var data = TempFolder.Make();
        try
        {
            var runs = new CommandRuns(data);
            runs.Record(repo.Root, CommandKinds.Check("build"), new MeasuredRun(200, 1_000, 1_000));
            var queue = new FakeQueue { Runs = runs };
            var checks = new SimulatedChecks();
            checks.Table.Answers("echo ok", 0, "ok", usage: new CommandUsage(50, 500));

            await Run(repo, queue, checks);

            Assert.Equal(ClaimEstimate.Of(queue.Budget, [new MeasuredRun(200, 1_000, 1_000)]), Assert.Single(queue.Requests).Claim);
            Assert.Equal(2, runs.Of(repo.Root, CommandKinds.Check("build")).Count);
        }
        finally
        {
            TempFolder.Remove(data);
        }
    }

    private const string OnlySome = "run some";
    private const string Repo = "repo";
    private static readonly MeasuredRun WholeRun = new(200, 1_000, 1_000);
    private static readonly MeasuredRun SelectedRun = new(40, 100, 500);

    private static async Task<ResourceRequest> RunSelected(SalonConfig config, FakeQueue queue, string selected = OnlySome)
    {
        var table = new TableCommandRunner().Answers(selected, 0, "ok", usage: new CommandUsage(30, 200));
        await CheckRuns.RunAsync(config, "build", Path.GetTempPath(), Repo, () => null, table, queue, null, null, "task", "check", () => false, null, null, CancellationToken.None, selected: selected);
        return queue.Requests[^1];
    }

    private static async Task WithRuns(Func<CommandRuns, Task> body)
    {
        var data = TempFolder.Make();
        try
        {
            await body(new CommandRuns(data));
        }
        finally
        {
            TempFolder.Remove(data);
        }
    }

    [Fact]
    public Task A_selected_run_once_measured_claims_and_is_expected_to_take_what_selected_runs_took() => WithRuns(async runs =>
    {
        runs.Record(Repo, CommandKinds.Check("build"), WholeRun);
        runs.Record(Repo, CommandKinds.Check("build", selected: true), SelectedRun);
        var queue = new FakeQueue { Runs = runs };

        var request = await RunSelected(WithBuild("echo ok", null), queue);

        Assert.Equal(ClaimEstimate.Of(queue.Budget, [SelectedRun]), request.Claim);
        Assert.Equal(QueueForecast.Takes([SelectedRun]), request.Takes);
    });

    [Fact]
    public Task A_selected_run_never_measured_claims_and_is_expected_to_take_as_the_whole_check_does() => WithRuns(async runs =>
    {
        runs.Record(Repo, CommandKinds.Check("build"), WholeRun);
        var queue = new FakeQueue { Runs = runs };

        var request = await RunSelected(WithBuild("echo ok", null), queue);

        Assert.Equal(ClaimEstimate.Of(queue.Budget, [WholeRun]), request.Claim);
        Assert.NotEqual(ClaimEstimate.Of(queue.Budget, []), request.Claim);
        Assert.Equal(QueueForecast.Takes([WholeRun]), request.Takes);
    });

    [Fact]
    public Task A_selected_run_never_measured_claims_what_the_whole_check_declares() => WithRuns(async runs =>
    {
        var queue = new FakeQueue { Runs = runs };

        var request = await RunSelected(WithBuild("echo ok", Small), queue);

        Assert.Equal(Small, request.Claim);
    });

    [Fact]
    public Task A_selected_run_that_completes_is_recorded_under_its_own_kind_and_leaves_the_whole_checks_runs_alone() => WithRuns(async runs =>
    {
        runs.Record(Repo, CommandKinds.Check("build"), WholeRun);
        var queue = new FakeQueue { Runs = runs };
        var config = WithBuild("echo ok", null);

        await RunSelected(config, queue);
        var after = await RunSelected(config, queue);

        Assert.Single(runs.Of(Repo, CommandKinds.Check("build")));
        Assert.Equal(2, runs.Of(Repo, CommandKinds.Check("build", selected: true)).Count);
        Assert.Equal(ClaimEstimate.Of(queue.Budget, runs.Of(Repo, CommandKinds.Check("build", selected: true))), after.Claim);

        var table = new TableCommandRunner().Answers("echo ok", 0, "ok", usage: new CommandUsage(30, 200));
        await CheckRuns.RunAsync(config, "build", Path.GetTempPath(), Repo, () => null, table, queue, null, null, "task", "check", () => false, null, null, CancellationToken.None);
        Assert.Equal(ClaimEstimate.Of(queue.Budget, [WholeRun]), queue.Requests[^1].Claim);
    });

    [Fact]
    public async Task A_queue_that_cannot_be_read_ends_the_check_step_with_the_reason_in_the_tasks_log()
    {
        using var repo = new SimulatedTestRepo(WithBuild("echo ok", Small));

        var (result, events) = await Run(repo, new FakeQueue { Broken = "The queue is broken." });

        var finished = events.OfType<StepFinished>().Single(f => f.StepId == "check");
        Assert.False(finished.Succeeded);
        Assert.Contains("The queue is broken.", finished.Result);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Fact]
    public async Task A_driver_with_no_queue_runs_a_claiming_check_at_once()
    {
        using var repo = new SimulatedTestRepo(WithBuild("echo ok", Small));

        var (_, events) = await Run(repo, null);

        Assert.All(events.OfType<CheckResult>(), c => Assert.Equal(0, c.ExitCode));
        Assert.Equal(2, events.OfType<CheckResult>().Count());
    }

    [Fact]
    public async Task A_check_past_its_timeout_is_run_once_more_recorded_as_minus_one_with_the_reason_and_releases_each_claim()
    {
        using var repo = new SimulatedTestRepo(WithBuild("slow-build", Small));
        var queue = new FakeQueue();
        var checks = new SimulatedChecks();
        checks.Table.TimesOut("slow-build");

        var (result, events) = await Run(repo, queue, checks);

        var check = Assert.Single(events.OfType<CheckResult>());
        Assert.Equal(-1, check.ExitCode);
        Assert.Contains("stopped after", check.Output);
        Assert.NotNull(check.Rerun?.Fault);
        Assert.NotNull(check.Rerun.FaultAgain);
        var finished = events.OfType<StepFinished>().Single(f => f.StepId == "check");
        Assert.False(finished.Succeeded);
        Assert.True(finished.Faulted);
        Assert.Equal(2, queue.Requests.Count);
        Assert.Equal([1, 1], queue.Claims.Select(c => c.Disposed));
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Fact]
    public async Task Stopping_the_task_ends_a_running_check_as_interrupted_and_releases()
    {
        using var repo = new SimulatedTestRepo(WithBuild("slow-build", Small));
        var queue = new FakeQueue();
        var checks = new SimulatedChecks();
        checks.Table.Holds("slow-build");
        using var stop = new CancellationTokenSource();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks);
        driver.Resources = queue;

        var running = driver.StartAsync(Direct, new TaskOptions(), stop.Token);
        await checks.Table.ArrivedAsync(Hung);
        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running.WaitAsync(Hung));
        var events = repo.Events(TaskIdOf(repo));
        Assert.Empty(events.OfType<CheckResult>());
        Assert.DoesNotContain(events.OfType<StepFinished>(), f => f.StepId == "check");
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task Stopping_the_task_ends_a_queued_check_without_starting_it()
    {
        using var repo = new SimulatedTestRepo(WithBuild("echo ok", Small));
        var queue = new FakeQueue { Hold = true };
        using var stop = new CancellationTokenSource();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        driver.Resources = queue;

        var running = driver.StartAsync(Direct, new TaskOptions(), stop.Token);
        Assert.True(await queue.Waiting.WaitAsync(Hung));
        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running.WaitAsync(Hung));
        Assert.Empty(queue.Claims);
        Assert.Empty(repo.Events(TaskIdOf(repo)).OfType<CheckResult>());
    }

    [Fact]
    public async Task A_second_check_waits_for_the_first_to_release()
    {
        using var repo = new SimulatedTestRepo(WithBuild("echo ok", Small));
        var queue = new FakeQueue { Hold = true };
        var checks = new SimulatedChecks();

        var running = Run(repo, queue, checks);
        Assert.True(await queue.Waiting.WaitAsync(Hung));
        await Task.Delay(300);

        Assert.False(running.IsCompleted);
        Assert.Empty(queue.Claims);
        Assert.Empty(checks.Table.Requests);

        queue.Free.Release(10);
        var (_, events) = await running.WaitAsync(Hung);
        Assert.Equal(0, events.OfType<CheckResult>().First().ExitCode);
    }

    [Fact]
    public async Task A_claim_larger_than_the_budget_fails_the_check_at_once_with_both_numbers()
    {
        var big = new Dictionary<string, int> { [ResourceNames.Memory] = 5000 };
        using var repo = new SimulatedTestRepo(WithBuild("echo ok", big));
        var queue = new FakeQueue(ResourceBudget.Of(1000, 4));

        var (result, events) = await Run(repo, queue);

        var check = Assert.Single(events.OfType<CheckResult>());
        Assert.Equal(-1, check.ExitCode);
        Assert.Contains("5000", check.Output);
        Assert.Contains("1000", check.Output);
        Assert.Empty(queue.Requests);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Fact]
    public async Task Two_drivers_sharing_the_queue_file_run_whole_budget_checks_one_after_the_other()
    {
        // Two drivers in this process over one queue file, not two processes: the queue is the file's.
        var folder = Path.Combine(Path.GetTempPath(), "salon-cq-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var whole = new Dictionary<string, int> { [ResourceNames.Memory] = 1000, [ResourceNames.Processors] = 4 };
        using var first = new SimulatedTestRepo(WithBuild("whole-build", whole));
        using var second = new SimulatedTestRepo(WithBuild("whole-build", whole));
        var checks = new SimulatedChecks();
        var held = checks.Table.Holds("whole-build");
        try
        {
            var budget = ResourceBudget.Of(1000, 4);
            var queue = new ResourceQueue(Path.Combine(folder, "q"), budget, TimeProvider.System);
            var one = Run(first, queue, checks);
            var two = Run(second, new ResourceQueue(Path.Combine(folder, "q"), budget, TimeProvider.System), checks);

            var waited = Stopwatch.StartNew();
            while (queue.Read().Waiters.Count == 0 || checks.Table.Requests.Count == 0)
            {
                Assert.True(waited.Elapsed < Hung, "the second check never queued behind the first");
                await Task.Delay(20);
            }

            Assert.Equal(["whole-build"], checks.Table.CommandLines);
            held.Release();
            await Task.WhenAll(one, two).WaitAsync(Hung);

            Assert.Equal(["whole-build", "whole-build"], checks.Table.CommandLines);
        }
        finally
        {
            held.Release();
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public async Task A_check_that_waits_records_its_place_and_then_the_grant_with_the_wait()
    {
        using var repo = new SimulatedTestRepo(WithBuild("echo ok", Small));
        var queue = new FakeQueue { Hold = true };

        var running = Run(repo, queue);
        await queue.Waiting.WaitAsync(Hung);
        await Task.Delay(300);
        queue.Free.Release(10);
        var (_, events) = await running.WaitAsync(Hung);

        var queued = Assert.Single(events.OfType<ResourceQueued>());
        Assert.Equal(("check", "build", null), (queued.StepId, queued.Check, queued.Call));
        Assert.Equal((1, 2), (queued.Place, queued.Total));
        Assert.Equal(Small, queued.Claim);
        var granted = Assert.Single(events.OfType<ResourceGranted>());
        Assert.Equal("build", granted.Check);
        Assert.True(granted.WaitedMs >= 200, $"{granted.WaitedMs} ms");
        Assert.True(queued.Seq < granted.Seq);
        Assert.True(granted.Seq < events.OfType<CheckResult>().First(c => c.Name == "build").Seq);
    }

    [Fact]
    public async Task A_check_that_does_not_wait_records_neither_event()
    {
        using var repo = new SimulatedTestRepo(WithBuild("echo ok", Small));

        var (_, events) = await Run(repo, new FakeQueue());

        Assert.Empty(events.OfType<ResourceQueued>());
        Assert.Empty(events.OfType<ResourceGranted>());
    }

    [Fact]
    public async Task A_cancelled_waiting_check_records_no_grant()
    {
        using var repo = new SimulatedTestRepo(WithBuild("echo ok", Small));
        var queue = new FakeQueue { Hold = true };
        using var stop = new CancellationTokenSource();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        driver.Resources = queue;

        var running = driver.StartAsync(Direct, new TaskOptions(), stop.Token);
        await queue.Waiting.WaitAsync(Hung);
        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => running.WaitAsync(Hung));
        var events = repo.Events(TaskIdOf(repo));
        Assert.Single(events.OfType<ResourceQueued>());
        Assert.Empty(events.OfType<ResourceGranted>());
    }

    private static readonly Address One = new("TST", "PL", 1);
    private const string PlanDocument = "docs/salon/plans/TST-PL-1-a-plan.md";

    private static SimulatedTestRepo Approved(SalonConfig? config = null)
    {
        var repo = new SimulatedTestRepo(config ?? WithBuild(DefaultConfig, "echo ok", Small));
        repo.ConfigureUserName("test");
        repo.Write(PlanDocument, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(PlanDocument, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    [Fact]
    public async Task A_branch_check_of_a_tasks_merge_records_how_long_it_waited_and_for_what_and_its_own_time_leaves_the_wait_out()
    {
        using var repo = Approved();
        var shares = new WaitShares(0, 300, 100);
        var queue = new FakeQueue { Hold = true, Shares = shares };
        using var stop = new CancellationTokenSource();
        var releasing = Task.Run(async () =>
        {
            while (true)
            {
                await queue.Waiting.WaitAsync(stop.Token);
                await Task.Delay(300);
                queue.Free.Release();
            }
        });
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        driver.Resources = queue;

        var result = await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] }).WaitAsync(Hung);
        await stop.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => releasing);

        var took = Assert.Single(new PlanLog(repo.Root, One).Read().OfType<BranchChecked>(), c => c.TaskId == "t").Took!.Single(t => t.Check == "build");
        Assert.True(took.WaitedMs >= 250, $"{took.WaitedMs} ms");
        Assert.True(took.DurationMs < took.WaitedMs, $"{took.DurationMs} ms of its own, {took.WaitedMs} ms waited");
        Assert.Equal(shares, took.WaitedFor);
        Assert.Contains(CheckRuns.BranchCheckStep, queue.Requests.Select(r => r.Step));
        Assert.DoesNotContain("plan", queue.Requests.Select(r => r.Step));
        Assert.All(repo.Events(result.TaskId).OfType<ResourceGranted>(), g => Assert.Equal(shares, g.Shares));
    }

    [Fact]
    public async Task A_branch_check_of_a_landing_that_did_not_wait_records_no_wait_and_asks_as_a_branch_check()
    {
        using var repo = Approved();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        var log = new PlanLog(repo.Root, One);
        var tip = repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1");
        var queue = new FakeQueue();
        var branches = TestEngine.Branches(repo.Source.Open(repo.Root, new("test", "test@localhost")), repo.Source, new SimulatedChecks(), queue);

        await branches.CheckLandingAsync(log, "b", tip);

        var took = Assert.Single(log.Read().OfType<LandingChecked>()).Took!.Single(t => t.Check == "build");
        Assert.Null(took.WaitedMs);
        Assert.Null(took.WaitedFor);
        Assert.Equal([CheckRuns.BranchCheckStep], queue.Requests.Select(r => r.Step));
    }

    [Fact]
    public async Task An_advisory_checks_wait_for_its_turn_does_not_count_against_its_limit()
    {
        var ordinary = WithBuild(DefaultConfig, "echo ok", Small);
        using var repo = Approved(ordinary with
        {
            Checks = new Dictionary<string, string>(ordinary.Checks) { ["slow"] = "echo ok" },
            LandingOnly = new HashSet<string> { "slow" },
            Landing = ["slow"],
            CheckClaims = new Dictionary<string, IReadOnlyDictionary<string, int>>(ordinary.CheckClaims) { ["slow"] = Small },
            Advisory = new Dictionary<string, int> { ["slow"] = 1 },
        });
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        var log = new PlanLog(repo.Root, One);
        var tip = repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1");
        var queue = new FakeQueue { Hold = true };
        var branches = TestEngine.Branches(repo.Source.Open(repo.Root, new("test", "test@localhost")), repo.Source, new SimulatedChecks(), queue);
        branches.CheckTimeout = TimeSpan.FromMilliseconds(100);

        var running = branches.CheckLandingAsync(log, "b", tip);
        Assert.True(await queue.Waiting.WaitAsync(Hung));
        await Task.Delay(400);
        queue.Free.Release();
        await running.WaitAsync(Hung);

        Assert.Equal(AdvisedOutcome.Passed, Assert.Single(Assert.Single(log.Read().OfType<LandingChecked>()).Advised!).Outcome);
    }

    private static string TaskIdOf(SimulatedTestRepo repo) =>
        new DirectoryInfo(repo.TasksDirectory).GetDirectories().Single().Name;
}
