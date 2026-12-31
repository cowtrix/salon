using System.Collections.Concurrent;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Runs of the checks of a plan's branch at one commit take turns, and share what passed there.</summary>
public class PlanSharedPassTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Build = "echo ok";
    private const string Tests = "run the tests";
    private const string Lint = "run the lint";

    private static SalonConfig Ignoring(string paths, params string[] checks) => DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = Tests },
        Landing = ["build", "test"],
        CheckIgnores = checks.ToDictionary(check => check, _ => (IReadOnlyList<string>)[paths]),
        TakeInIntervalMinutes = 0,
    };

    // Not the tasks' records, so that the branch as a mend leaves it is run and not carried from the mend's own checks.
    private static readonly SalonConfig Notes = Ignoring("notes/**", "build", "test");

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static IRepository Opened(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static string Tip(SimulatedTestRepo repo) => Opened(repo).ResolveBranch("tst/pl-1");

    private static PlanScheduler Scheduler(SimulatedTestRepo repo, ICommandRunner commands) =>
        TestEngine.PlanScheduler(repo.Root, repo.Source, commands);

    private static SimulatedTestRepo Approved(SalonConfig config)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "notes/**"], TimeProvider.System);
        return repo;
    }

    private static void Commit(SimulatedTestRepo repo, string path, string content)
    {
        repo.Write(path, content);
        repo.CommitPath(path, $"Change {path}");
    }

    private static void CommitOnPlan(SimulatedTestRepo repo, string path, string content)
    {
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        Commit(repo, path, content);
        repo.CheckOutBranch(main);
    }

    /// <summary>A plan whose branch and the repository's changed one file each its own way, which calls for a mend.</summary>
    private static SimulatedTestRepo Conflicted(SalonConfig config)
    {
        var repo = Approved(config);
        var scheduler = Scheduler(repo, new Commands());
        scheduler.Next(Noon);
        CommitOnPlan(repo, "src/existing.txt", "the plan's\n");
        Commit(repo, "src/existing.txt", "the repository's\n");
        scheduler.Next(Noon);
        Assert.NotNull(Log(repo).State().Conflict);
        return repo;
    }

    private static Driver Driving(SimulatedTestRepo repo, Commands commands)
    {
        var driver = repo.Driver(new FakeProvider(Script(new FakeAttempt { Files = { ["src/existing.txt"] = "both\n", ["src/ok.txt"] = "pass" } })));
        driver.Commands = commands;
        driver.RunningPoll = TimeSpan.FromMilliseconds(10);
        return driver;
    }

    private static Task<TaskResult> Mend(Driver driver, CancellationToken cancellationToken = default, Workflow? workflow = null) =>
        driver.StartAsync(workflow ?? Direct, new TaskOptions { TaskId = "m", Mend = "TST-PL-1" }, cancellationToken);

    /// <summary>The mend merged, and its run of the plan's branch ended with no check of it passed.</summary>
    private static async Task MergedUnchecked(SimulatedTestRepo repo)
    {
        var commands = new Commands(held: Build);
        using var stopping = new CancellationTokenSource();
        var driving = Mend(Driving(repo, commands), stopping.Token);
        await commands.Arrived.WaitAsync(Soon);
        await stopping.CancelAsync();
        await Record.ExceptionAsync(() => driving.WaitAsync(Soon));
    }

    /// <summary>The taking in that the merged mend made, as the server records and checks it.</summary>
    private static async Task ServerChecks(SimulatedTestRepo repo, Commands commands)
    {
        var scheduler = Scheduler(repo, commands);
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task After_a_mend_each_check_runs_once_and_the_server_waits_while_the_driver_runs(bool fails)
    {
        // A third check, after the one that fails, so that a failure leaves a check unrun.
        using var repo = Conflicted(Ignoring("notes/**", "build", "test", "lint") with
        {
            Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = Tests, ["lint"] = Lint },
        });
        var workflow = Direct with
        {
            Steps = [.. Direct.Steps.Select(step => step.Kind == StepKind.Check ? step with { Checks = ["build", "test", "lint"] } : step)],
        };
        var commands = new Commands(held: Build, fails: fails ? Tests : null);
        var driving = Mend(Driving(repo, commands), workflow: workflow);
        await commands.Arrived.WaitAsync(Soon);
        var server = new Commands();

        await ServerChecks(repo, server).WaitAsync(Soon);

        Assert.Empty(server.OnBranch);
        Assert.Equal(Tip(repo), Log(repo).State().Owed);
        commands.Release();
        await driving.WaitAsync(Soon);
        Assert.Equal(Tip(repo), Log(repo).State().Owed);
        await ServerChecks(repo, server).WaitAsync(Soon);

        Assert.Equal(fails ? [Build, Tests] : [Build, Tests, Lint], commands.OnBranch);
        // A failure and what it left unrun are run, and what passed is not.
        Assert.Equal(fails ? [Tests, Lint] : [], server.OnBranch);
        Assert.Null(Log(repo).State().Owed);
        Assert.Empty(Log(repo).Read().OfType<ChecksCutOff>());
    }

    [Fact]
    public async Task A_paused_run_leaves_the_taking_in_owed_and_the_next_runs_only_what_had_not_passed()
    {
        // The build has no ignores, so only what the paused run kept can spare it.
        using var repo = Conflicted(Ignoring("notes/**", "test"));
        using var data = new TempFolder();
        var commands = new Commands(held: Build);
        var driver = Driving(repo, commands);
        var pauses = new PauseFile(data.Path);
        driver.Pauses = pauses;
        var driving = Mend(driver);
        await commands.Arrived.WaitAsync(Soon);

        pauses.Pause(Opened(repo), PauseNode.Repository);
        commands.Release();
        await driving.WaitAsync(Soon);

        Assert.Equal([Build], commands.OnBranch);
        Assert.Single(Log(repo).Read().OfType<ChecksHeld>());
        pauses.Resume(Opened(repo), PauseNode.Repository);
        var server = new Commands();
        var scheduler = Scheduler(repo, server);
        scheduler.Next(Noon);
        Assert.Equal(Tip(repo), Log(repo).State().Owed);
        Assert.Null(await scheduler.CheckAsync(One).WaitAsync(Soon));

        Assert.Equal([Tests], server.OnBranch);
        Assert.Null(Log(repo).State().Owed);
    }

    [Fact]
    public async Task A_driver_that_finds_the_server_running_waits_and_then_has_nothing_to_run()
    {
        using var repo = Conflicted(Notes);
        await MergedUnchecked(repo);
        var cut = Log(repo).Read().OfType<ChecksCutOff>().Count();
        var server = new Commands(held: Build);
        var serving = ServerChecks(repo, server);
        await server.Arrived.WaitAsync(Soon);
        var commands = new Commands();

        var driving = Driving(repo, commands).ResumeAsync("m");
        await Task.Delay(200);

        Assert.False(driving.IsCompleted);
        Assert.Empty(commands.OnBranch);
        server.Release();
        await serving.WaitAsync(Soon);
        await driving.WaitAsync(Soon);

        Assert.Equal([Build, Tests], server.OnBranch);
        Assert.Empty(commands.OnBranch);
        Assert.Equal(cut, Log(repo).Read().OfType<ChecksCutOff>().Count());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_pause_or_an_abort_ends_the_drivers_wait_and_leaves_the_other_run_alone(bool abort)
    {
        using var repo = Conflicted(Notes);
        using var data = new TempFolder();
        await MergedUnchecked(repo);
        var cut = Log(repo).Read().OfType<ChecksCutOff>().Count();
        var server = new Commands(held: Build);
        var serving = ServerChecks(repo, server);
        await server.Arrived.WaitAsync(Soon);
        var commands = new Commands();
        var driver = Driving(repo, commands);
        var pauses = new PauseFile(data.Path);
        driver.Pauses = pauses;
        using var stopping = new CancellationTokenSource();
        var driving = driver.ResumeAsync("m", stopping.Token);
        await Task.Delay(200);
        Assert.False(driving.IsCompleted);

        if (abort)
        {
            await stopping.CancelAsync();
        }
        else
        {
            pauses.Pause(Opened(repo), PauseNode.Repository);
        }

        await Record.ExceptionAsync(() => driving.WaitAsync(Soon));

        Assert.True(driving.IsCompleted);
        Assert.False(serving.IsCompleted);
        Assert.Empty(commands.OnBranch);
        Assert.Equal(cut, Log(repo).Read().OfType<ChecksCutOff>().Count());
        Assert.Equal(abort ? 0 : 1, Log(repo).Read().OfType<ChecksHeld>().Count());
        Assert.Equal(Tip(repo), Log(repo).State().Owed);
        server.Release();
        await serving.WaitAsync(Soon);
        Assert.Null(Log(repo).State().Owed);
    }

    [Fact]
    public async Task A_driver_that_cannot_make_the_lock_says_so_and_records_nothing()
    {
        using var repo = Conflicted(Notes);
        await MergedUnchecked(repo);
        var file = $"{Driver.WorktreeRootOf(repo.Root, One.ToString())}.{Tip(repo)}.checks.lock";
        Directory.CreateDirectory(file);
        var commands = new Commands();

        var result = await Driving(repo, commands).ResumeAsync("m").WaitAsync(Soon);
        Directory.Delete(file);

        Assert.StartsWith("the checks of the plan's branch could not be run: ", result.Unchecked);
        Assert.Empty(commands.OnBranch);
        Assert.Empty(Log(repo).Read().OfType<BranchChecked>());
    }

    [Fact]
    public async Task A_commits_lock_has_one_holder_and_can_be_asked_for_as_it_is_let_go()
    {
        using var folder = new TempFolder();
        var worktrees = Path.Combine(folder.Path, "worktrees");
        var holders = 0;

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < 1000; i++)
            {
                using var held = ChecksLock.TryTakeAt(worktrees, "abc");
                if (held is not null)
                {
                    Assert.Equal(1, Interlocked.Increment(ref holders));
                    Interlocked.Decrement(ref holders);
                }
            }
        })));
    }

    [Fact]
    public async Task A_mend_carries_what_passed_in_paths_it_ignores_and_a_check_without_ignores_runs_each_time()
    {
        using var repo = Conflicted(Ignoring("docs/**", "build"));
        var commands = new Commands();

        await Mend(Driving(repo, commands)).WaitAsync(Soon);
        var server = new Commands();
        await ServerChecks(repo, server).WaitAsync(Soon);

        Assert.Equal([Tests], commands.OnBranch);
        Assert.Equal([Tests], server.OnBranch);
    }

    [Fact]
    public void A_landings_result_serves_a_merge_only_at_its_own_commit_and_only_where_it_passed()
    {
        using var repo = Approved(Notes);
        CommitOnPlan(repo, "src/a.txt", "a\n");
        var at = Tip(repo);
        CommitOnPlan(repo, "notes/b.md", "b\n");
        var later = Tip(repo);
        // The test passed before the landing's run failed it, and what the landing carried is not its own result.
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = at, TaskId = "", Passed = ["test"] });
        Log(repo).Append(TimeProvider.System, _ => new LandingChecked { Commit = at, Gate = "b", Passed = ["build"], Failed = "test" });

        IEnumerable<string> Carried(string commit) =>
            PlanBranches.NotRun(Opened(repo), Log(repo), false, Notes, Notes.OrdinaryChecks, commit).Carried.Select(c => c.Check);

        Assert.Equal(["build"], Carried(at));
        // Elsewhere the landing's run is unread: the branch's own pass of the test stands, and no pass of the build.
        Assert.Equal(["test"], Carried(later));

        Log(repo).Append(TimeProvider.System, _ => new LandingChecked { Commit = later, Gate = "b", Passed = [], Carried = [new CarriedCheck("build", at, 1)] });
        Assert.Equal(["test"], Carried(later));
    }

    [Theory]
    [InlineData(BranchFailure.AfterTask, BranchFailure.AfterTakingIn)]
    [InlineData(BranchFailure.AfterTakingIn, BranchFailure.AfterTask)]
    [InlineData(BranchFailure.AfterTask, BranchFailure.ForLanding)]
    [InlineData(BranchFailure.ForLanding, BranchFailure.AfterTask)]
    public void A_run_cut_short_is_gone_on_with_by_a_run_of_another_kind_until_a_result_is_recorded(BranchFailure first, BranchFailure second)
    {
        using var repo = Approved(Notes);
        var at = Tip(repo);
        var log = Log(repo);
        ChecksBegun Begun(BranchFailure why) => new()
        {
            Commit = at,
            Checks = ["build", "test"],
            Marks = PlanBranches.Marks(Notes, ["build", "test"]),
            Why = why,
            Gate = why == BranchFailure.ForLanding ? "b" : null,
            TaskId = why == BranchFailure.AfterTask ? "t" : "",
        };
        RunningChecks.Begin(log, TimeProvider.System, Begun(first) with { Passed = ["build"] });
        RunningChecks.End(log, TimeProvider.System, at);

        Assert.Equal(["build"], PlanBranches.Resumed(log, Notes, ["build", "test"], Begun(second)).Passed);

        log.Append(TimeProvider.System, _ => first == BranchFailure.ForLanding
            ? new LandingChecked { Commit = at, Gate = "b", Passed = ["build", "test"] }
            : new BranchChecked { Commit = at, TaskId = first == BranchFailure.AfterTask ? "t" : "", Passed = ["build", "test"] });

        Assert.Empty(PlanBranches.Resumed(log, Notes, ["build", "test"], Begun(second)).Passed);
    }

    [Fact]
    public void A_second_run_cut_short_with_fewer_checks_loses_nothing_the_first_passed()
    {
        using var repo = Approved(Notes);
        var at = Tip(repo);
        var log = Log(repo);
        ChecksBegun Begun(BranchFailure why, params string[] checks) => new()
        {
            Commit = at,
            Checks = checks,
            Marks = PlanBranches.Marks(Notes, checks),
            Why = why,
            TaskId = why == BranchFailure.AfterTask ? "t" : "",
        };
        RunningChecks.Begin(log, TimeProvider.System, Begun(BranchFailure.AfterTakingIn, "build", "test") with { Passed = ["build"] });
        RunningChecks.End(log, TimeProvider.System, at);
        // As where the task's own check step spares its run the build.
        RunningChecks.Begin(log, TimeProvider.System, Begun(BranchFailure.AfterTask, "test"));
        RunningChecks.End(log, TimeProvider.System, at);

        var third = PlanBranches.Resumed(log, Notes, ["build", "test"], Begun(BranchFailure.AfterTakingIn, "build", "test"));

        Assert.Equal(["build"], third.Passed);
    }

    /// <summary>Answers as <see cref="SimulatedChecks"/> and notes what ran on the plan's branch, where one line may be held until released and one fails.</summary>
    private sealed class Commands(string? held = null, string? fails = null) : ICommandRunner
    {
        private readonly SimulatedChecks _own = Answering(null);
        private readonly SimulatedChecks _branch = Answering(fails);
        private readonly TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly ConcurrentQueue<string> _onBranch = new();

        private static SimulatedChecks Answering(string? fails)
        {
            var checks = new SimulatedChecks();
            checks.Table.Answers(Tests, fails == Tests ? 1 : 0, "said");
            checks.Table.Answers(Lint, 0, "said");
            return checks;
        }

        public IReadOnlyList<string> OnBranch => [.. _onBranch];

        public Task Arrived => _arrived.Task;

        public void Release() => _released.TrySetResult();

        public async Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken)
        {
            if (!Path.GetFileName(request.WorkingDirectory).StartsWith("plan-", StringComparison.Ordinal))
            {
                return await _own.RunAsync(request, cancellationToken);
            }

            _onBranch.Enqueue(request.CommandLine);
            if (request.CommandLine == held)
            {
                _arrived.TrySetResult();
                await _released.Task.WaitAsync(cancellationToken);
            }

            return await _branch.RunAsync(request, cancellationToken);
        }
    }
}
