using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanChecksStoppedTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.\n";
    private const string Build = "echo ok";

    private static readonly SalonConfig Claiming = DefaultConfig with
    {
        CheckClaims = new Dictionary<string, IReadOnlyDictionary<string, int>>
        {
            ["build"] = new Dictionary<string, int> { [ResourceNames.Memory] = 100, [ResourceNames.Processors] = 1 },
            ["test"] = new Dictionary<string, int>(),
        },
    };

    private static SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo(Claiming);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static string Tip(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1");

    private static PlanScheduler Scheduler(SimulatedTestRepo repo) => TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());

    private static PlanBranches Branches(SimulatedTestRepo repo, ICommandRunner commands, IResourceQueue queue) =>
        TestEngine.Branches(repo.Source.Open(repo.Root, new("test", "test@localhost")), repo.Source, commands, queue, watchEvery: TimeSpan.FromMilliseconds(5));

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step) =>
        repo.DriverWithChecks(new FakeProvider(Script(id == "t" ? Passing : Writes($"src/{id}.txt", "more"))))
            .StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    /// <summary>The plan's branch after it took in a commit of the repository's branch, its checks owed.</summary>
    private static string TookIn(SimulatedTestRepo repo)
    {
        repo.Write("src/ok.txt", "pass\n");
        repo.CommitPath("src/ok.txt", "Change ok");
        Assert.Empty(Scheduler(repo).Next(Noon));
        return Log(repo).State().Owed!;
    }

    private static (SimulatedChecks Checks, TableCommandRunner.Held Held) Holding()
    {
        var checks = new SimulatedChecks();
        return (checks, checks.Table.Holds(Build));
    }

    private sealed class Queue(bool full = false) : IResourceQueue
    {
        public ResourceBudget Budget { get; } = ResourceBudget.Of(1000, 4);

        public TaskCompletionSource Asked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int Granted;
        public int Released;
        public bool LeftTheLine;

        public async Task<IResourceClaim> ClaimAsync(ResourceRequest request, CancellationToken cancel = default, Action<QueuePlace>? queued = null)
        {
            Asked.TrySetResult();
            if (full)
            {
                try
                {
                    await Task.Delay(Timeout.Infinite, cancel);
                }
                catch (OperationCanceledException)
                {
                    LeftTheLine = true;
                    throw;
                }
            }

            Interlocked.Increment(ref Granted);
            return new Claim(this);
        }

        private sealed class Claim(Queue queue) : IResourceClaim
        {
            public string Id { get; } = Guid.NewGuid().ToString("N");

            public void Attach(Process command)
            {
            }

            public void Dispose() => Interlocked.Increment(ref queue.Released);
        }
    }

    [Fact]
    public async Task Checks_after_a_taking_in_are_stopped_when_a_task_is_merged_on_top_and_are_owed_on_its_merge()
    {
        using var repo = Approved();
        var was = TookIn(repo);
        var (checks, _) = Holding();
        var queue = new Queue();

        var run = Branches(repo, checks, queue).CheckAsync(Log(repo));
        await checks.Table.ArrivedAsync(Soon);
        await Start(repo, "u", "TST-PL-1c");
        await run.WaitAsync(Soon);

        var stopped = Assert.Single(Log(repo).Read().OfType<ChecksStopped>());
        Assert.Equal((null, was, Tip(repo)), (stopped.Gate, stopped.Commit, stopped.MovedTo));
        Assert.NotEqual(was, stopped.MovedTo);
        Assert.Equal((1, 1), (queue.Granted, queue.Released));
        Assert.Equal(0, repo.WorkingCopyCount());
        Assert.Equal(Tip(repo), Log(repo).State().Owed);
        Assert.Null(Log(repo).State().Escalation);
        Assert.DoesNotContain(Log(repo).Read().OfType<BranchChecked>(), check => check.TaskId.Length == 0);

        var scheduler = Scheduler(repo);
        scheduler.Next(Noon);
        Assert.Equal([One], scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Null(Log(repo).State().Owed);
        Assert.Equal(Tip(repo), Log(repo).Read().OfType<BranchChecked>().Last(check => check.TaskId.Length == 0).Commit);
    }

    [Fact]
    public async Task Checks_of_a_landing_are_stopped_when_the_plans_branch_moves_and_are_due_on_the_new_commit()
    {
        using var repo = Approved();
        await Start(repo, "t", "TST-PL-1a");
        var was = Tip(repo);
        var (checks, _) = Holding();
        var queue = new Queue();

        var run = Branches(repo, checks, queue).CheckLandingAsync(Log(repo), "b", was);
        await checks.Table.ArrivedAsync(Soon);
        await Start(repo, "u", "TST-PL-1c");
        await run.WaitAsync(Soon);

        var stopped = Assert.Single(Log(repo).Read().OfType<ChecksStopped>());
        Assert.Equal(("b", was, Tip(repo)), (stopped.Gate, stopped.Commit, stopped.MovedTo));
        Assert.Equal((1, 1), (queue.Granted, queue.Released));
        Assert.Equal(0, repo.WorkingCopyCount());
        Assert.Empty(Log(repo).Read().OfType<LandingChecked>());
        Assert.Null(Log(repo).State().Escalation);
        Assert.Null(Log(repo).State().Owed);
        Assert.True(Log(repo).State().LandingDue("b", Tip(repo)));

        var scheduler = Scheduler(repo);
        scheduler.Next(Noon);
        Assert.Equal([One], scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(new PlanLanding("b", Tip(repo)), Log(repo).State().Landing);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_run_of_checks_is_cancelled_by_an_abort_even_where_resumed_at_once_and_not_by_a_pause(bool abort)
    {
        using var repo = Approved();
        using var data = new TempFolder();
        await Start(repo, "t", "TST-PL-1a");
        var was = Tip(repo);
        var (checks, held) = Holding();
        var opened = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var branches = TestEngine.Branches(opened, repo.Source, checks, dataFolder: data.Path, watchEvery: TimeSpan.FromMilliseconds(20));
        var pauses = new PauseFile(data.Path);

        var run = branches.CheckLandingAsync(Log(repo), "b", was);
        await checks.Table.ArrivedAsync(Soon);
        pauses.Pause(opened, PauseNode.Repository);
        if (abort)
        {
            pauses.Abort(opened, PauseNode.Repository);
            pauses.Resume(opened, PauseNode.Repository);
            await run.WaitAsync(Soon);

            Assert.Empty(Log(repo).Read().OfType<LandingChecked>());
            held.Release();
            await branches.CheckLandingAsync(Log(repo), "b", was).WaitAsync(Soon);
        }
        else
        {
            await Task.Delay(200);
            Assert.False(run.IsCompleted);
            held.Release();
            await run.WaitAsync(Soon);

            // The running check finished and no next one started.
            Assert.Empty(Log(repo).Read().OfType<LandingChecked>());
            pauses.Resume(opened, PauseNode.Repository);
            await branches.CheckLandingAsync(Log(repo), "b", was).WaitAsync(Soon);
        }

        Assert.Null(Assert.Single(Log(repo).Read().OfType<LandingChecked>()).Failed);
    }

    [Fact]
    public async Task An_abort_that_comes_as_the_server_asks_about_the_pause_starts_no_check()
    {
        using var repo = Approved();
        using var data = new TempFolder();
        await Start(repo, "t", "TST-PL-1a");
        var opened = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var pauses = new PauseFile(data.Path);
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks(), dataFolder: data.Path);
        scheduler.Next(Noon);
        // The abort is recorded, and its Resume, before the answer comes: only the stamp tells of it.
        scheduler.Paused = _ =>
        {
            pauses.Abort(opened, PauseNode.Repository);
            return false;
        };

        await scheduler.CheckAsync(One);

        Assert.Empty(Log(repo).Read().OfType<LandingChecked>());

        scheduler.Paused = null;
        await scheduler.CheckAsync(One);

        Assert.Single(Log(repo).Read().OfType<LandingChecked>());
    }

    [Fact]
    public async Task A_landings_result_that_ends_before_the_move_is_seen_is_said_to_be_dropped()
    {
        using var repo = Approved();
        await Start(repo, "t", "TST-PL-1a");
        var was = Tip(repo);
        var (checks, held) = Holding();
        var branches = TestEngine.Branches(repo.Source.Open(repo.Root, new("test", "test@localhost")), repo.Source);
        (branches.Commands, branches.WatchEvery) = (checks, TimeSpan.FromHours(1));

        var run = branches.CheckLandingAsync(Log(repo), "b", was);
        await checks.Table.ArrivedAsync(Soon);
        await Start(repo, "u", "TST-PL-1c");
        held.Release();
        await run.WaitAsync(Soon);

        var dropped = Assert.Single(Log(repo).Read().OfType<ChecksStopped>());
        Assert.Equal(("b", was, true), (dropped.Gate, dropped.Commit, dropped.Ended));
        Assert.Empty(Log(repo).Read().OfType<LandingChecked>());
        Assert.Null(Log(repo).State().Checking);

        var shown = new StringWriter();
        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains($"Result on {was[..7]} dropped: the branch moved (", shown.ToString());
        Assert.Contains("Started again: a task was merged (", shown.ToString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_run_still_waiting_for_its_claim_leaves_the_line_when_the_branch_moves(bool landing)
    {
        using var repo = Approved();
        string was;
        if (landing)
        {
            await Start(repo, "t", "TST-PL-1a");
            was = Tip(repo);
        }
        else
        {
            was = TookIn(repo);
        }

        var queue = new Queue(full: true);
        var branches = Branches(repo, new SimulatedChecks(), queue);

        var run = landing ? branches.CheckLandingAsync(Log(repo), "b", was) : branches.CheckAsync(Log(repo));
        await queue.Asked.Task.WaitAsync(Soon);
        await Start(repo, "u", "TST-PL-1c");
        await run.WaitAsync(Soon);

        Assert.True(queue.LeftTheLine);
        Assert.Equal(was, Assert.Single(Log(repo).Read().OfType<ChecksStopped>()).Commit);
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Fact]
    public async Task Checks_owed_on_a_commit_the_branch_has_left_already_are_not_run_and_are_owed_where_it_is()
    {
        using var repo = Approved();
        var was = TookIn(repo);
        await Start(repo, "u", "TST-PL-1c");
        var checks = new SimulatedChecks();

        await Branches(repo, checks, new Queue()).CheckAsync(Log(repo));

        Assert.Empty(checks.Table.CommandLines);
        Assert.Equal(was, Assert.Single(Log(repo).Read().OfType<ChecksStopped>()).Commit);
        Assert.Equal(Tip(repo), Log(repo).State().Owed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Checks_of_a_branch_that_has_not_moved_run_to_their_end_and_are_recorded(bool landing)
    {
        using var repo = Approved();
        string commit;
        if (landing)
        {
            await Start(repo, "t", "TST-PL-1a");
            commit = Tip(repo);
        }
        else
        {
            commit = TookIn(repo);
        }

        var (checks, held) = Holding();
        var queue = new Queue();
        var branches = Branches(repo, checks, queue);

        var run = landing ? branches.CheckLandingAsync(Log(repo), "b", commit) : branches.CheckAsync(Log(repo));
        await checks.Table.ArrivedAsync(Soon);
        await Task.Delay(TimeSpan.FromMilliseconds(50));
        Assert.False(run.IsCompleted);
        held.Release();
        await run.WaitAsync(Soon);

        Assert.Empty(Log(repo).Read().OfType<ChecksStopped>());
        Assert.Equal((1, 1), (queue.Granted, queue.Released));
        Assert.Contains(commit, landing
            ? Log(repo).Read().OfType<LandingChecked>().Select(check => check.Commit)
            : Log(repo).Read().OfType<BranchChecked>().Select(check => check.Commit));
    }

    [Fact]
    public async Task Checks_cut_off_by_their_caller_record_no_result()
    {
        using var repo = Approved();
        var was = TookIn(repo);
        var (checks, _) = Holding();
        var queue = new Queue();
        using var stopping = new CancellationTokenSource();
        var made = Log(repo).Read().Count;

        var run = Branches(repo, checks, queue).CheckAsync(Log(repo), stopping.Token);
        await checks.Table.ArrivedAsync(Soon);
        await stopping.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(Soon));
        Assert.Equal([typeof(ChecksBegun), typeof(ChecksCutOff)], Log(repo).Read().Skip(made).Select(e => e.GetType()));
        Assert.Equal(was, Log(repo).State().Owed);
        Assert.Equal((1, 1), (queue.Granted, queue.Released));
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Fact]
    public async Task A_tasks_checks_of_its_merge_are_not_stopped_when_the_plans_branch_moves()
    {
        using var repo = Approved();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Commands = new OnThePlansBranch(async cancellationToken =>
        {
            await Start(repo, "u", "TST-PL-1c");
            await Task.Delay(TimeSpan.FromMilliseconds(50), cancellationToken);
        });

        await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        var check = Assert.Single(Log(repo).Read().OfType<BranchChecked>(), made => made.TaskId == "t");
        Assert.NotEqual(Tip(repo), check.Commit);
        Assert.Empty(Log(repo).Read().OfType<ChecksStopped>());
    }

    /// <summary>Does something once, in the middle of the first check run on the plan's branch.</summary>
    private sealed class OnThePlansBranch(Func<CancellationToken, Task> meanwhile) : ICommandRunner
    {
        private readonly SimulatedChecks _checks = new();
        private bool _done;

        public async Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken)
        {
            if (!_done && Path.GetFileName(request.WorkingDirectory).StartsWith("plan-", StringComparison.Ordinal))
            {
                _done = true;
                await meanwhile(cancellationToken);
            }

            return await _checks.RunAsync(request, cancellationToken);
        }
    }
}
