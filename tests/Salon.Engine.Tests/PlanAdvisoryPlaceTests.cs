using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A landing that only advisory checks are left of holds no place for the repository's branch.</summary>
public sealed class PlanAdvisoryPlaceTests : IDisposable
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Address Two = new("TST", "PL", 2);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Another = "docs/salon/plans/TST-PL-2-another.md";
    private const string Text = "# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Build = "echo ok";
    private const string Process = "run the process tier";
    private const string Other = "t9";

    private static readonly SalonConfig Advising = DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = PassingTest, ["process"] = Process },
        LandingOnly = new HashSet<string> { "process" },
        Landing = ["build", "test", "process"],
        Advisory = new Dictionary<string, int> { ["process"] = 20 },
        TakeInIntervalMinutes = 0,
    };

    private static readonly SalonConfig Ignoring = Advising with
    {
        CheckIgnores = new Dictionary<string, IReadOnlyList<string>> { ["build"] = ["notes/**"], ["test"] = ["notes/**"] },
    };

    private readonly TempFolder _data = new();

    public void Dispose() => _data.Dispose();

    private static SimulatedTestRepo Approved(SalonConfig? config = null, bool two = false)
    {
        var repo = new SimulatedTestRepo(config ?? Advising);
        repo.ConfigureUserName("test");
        Commit(repo, "src/ok.txt", "pass\n");
        Commit(repo, Document, Text);
        if (two)
        {
            Commit(repo, Another, Text);
        }

        foreach (var plan in two ? [One, Two] : new[] { One })
        {
            PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**", "tests/**"], TimeProvider.System);
        }

        return repo;
    }

    private static void Commit(SimulatedTestRepo repo, string path, string content)
    {
        repo.Write(path, content);
        repo.CommitPath(path, $"Change {path}");
    }

    /// <summary>A commit on the plan's branch, as a task's merge or a person would make.</summary>
    private static void CommitOnPlan(SimulatedTestRepo repo, string path) =>
        repo.MoveBranch("tst/pl-1", repo.MakeCommit(repo.Rev("tst/pl-1"), new Dictionary<string, string?> { [path] = "own\n" }, "Own work"));

    private PlanScheduler Scheduler(SimulatedTestRepo repo, ICommandRunner commands, bool holdsGates = false) =>
        TestEngine.PlanScheduler(repo.Root, repo.Source, commands, holdsGates, _data.Path);

    private static IRepository Opened(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private MergeQueueFile Queues() => new(_data.Path, TimeSpan.FromMilliseconds(200));

    private string[] Holders(SimulatedTestRepo repo) => [.. Queues().Read(Opened(repo)).SelectMany(queue => queue.Places).Select(place => place.Holder)];

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static PlanState Plan(SimulatedTestRepo repo) => Log(repo).State();

    /// <summary>Looks, and begins the plan's checks, which stand at the line <paramref name="commands"/> holds.</summary>
    private static async Task<Task<string?>> Begun(PlanScheduler scheduler, Commands commands, CancellationToken cancellationToken = default)
    {
        scheduler.Next(Noon);
        var running = scheduler.CheckAsync(One, cancellationToken);
        await commands.Arrived.WaitAsync(Soon);
        return running;
    }

    private static async Task Ended(Commands commands, Task<string?> running)
    {
        commands.Release();
        Assert.Null(await running.WaitAsync(Soon));
    }

    [Theory]
    [InlineData("passed")]
    [InlineData("failed")]
    [InlineData("timed out")]
    public async Task A_plan_left_with_its_advisory_check_gives_its_place_up_takes_nothing_in_and_shows_its_gate_when_that_ends(string ended)
    {
        using var repo = Approved();
        var commands = new Commands(Process);
        if (ended == "timed out")
        {
            commands.Table.TimesOut(Process);
        }
        else
        {
            commands.Table.Answers(Process, ended == "passed" ? 0 : 1, "said");
        }

        var scheduler = Scheduler(repo, commands);
        scheduler.Next(Noon);
        Assert.Equal([One.ToString()], Holders(repo));
        var tip = repo.Rev("tst/pl-1");
        var running = await Begun(scheduler, commands);
        Queues().Join(Opened(repo), "main", Other, gate: null);

        scheduler.Next(Noon);
        Assert.Equal([Other], Holders(repo));
        Commit(repo, "moved.txt", "moved\n");
        scheduler.Next(Noon);
        scheduler.Next(Noon);

        Assert.Equal(tip, repo.Rev("tst/pl-1"));
        Assert.Null(Plan(repo).Owed);
        Assert.Null(Plan(repo).Landing);

        await Ended(commands, running);
        Assert.Equal(new PlanLanding("b", tip), Plan(repo).Landing);
        Assert.Equal([Other], Holders(repo));
    }

    [Theory]
    [InlineData(new[] { "build", "test", "process" }, "test")]
    [InlineData(new[] { "process", "build", "test" }, "process")]
    public async Task A_plan_keeps_its_place_while_a_check_that_can_fail_its_landing_is_left(string[] landing, string held)
    {
        using var repo = Approved(Advising with { Landing = landing });
        var commands = new Commands(Advising.Checks[held]);
        var scheduler = Scheduler(repo, commands);
        var running = await Begun(scheduler, commands);

        scheduler.Next(Noon);

        Assert.Equal([One.ToString()], Holders(repo));
        await Ended(commands, running);
    }

    [Fact]
    public async Task Another_plan_becomes_the_head_while_the_advisory_check_runs()
    {
        using var repo = Approved(two: true);
        var commands = new Commands(Process);
        var scheduler = Scheduler(repo, commands);
        var running = await Begun(scheduler, commands);
        Assert.Equal([One.ToString(), Two.ToString()], Holders(repo));

        scheduler.Next(Noon);

        Assert.Equal([Two.ToString()], Holders(repo));
        await Ended(commands, running);
        Assert.Equal("b", Plan(repo).Landing?.Gate);
    }

    [Theory]
    [InlineData("carried")]
    [InlineData("skipped")]
    public async Task A_gate_whose_other_checks_are_carried_or_skipped_takes_no_place(string how)
    {
        using var repo = Approved(Ignoring);
        var commands = new Commands();
        var scheduler = Scheduler(repo, commands);
        if (how == "carried")
        {
            // Work of the plan's own, so that the run after the taking in has checks to pass.
            CommitOnPlan(repo, "src/own.txt");
            Commit(repo, "src/theirs.txt", "theirs\n");
            scheduler.Next(Noon);
            Assert.Null(await scheduler.CheckAsync(One));
        }

        scheduler.Next(Noon);

        Assert.Empty(Holders(repo));
        Assert.Null(await scheduler.CheckAsync(One));
        var made = Log(repo).Read().OfType<LandingChecked>().Last();
        Assert.Equal(["build", "test"], how == "carried" ? made.Carried.Select(check => check.Check) : made.Skipped);
        Assert.Equal("b", Plan(repo).Landing?.Gate);
    }

    [Fact]
    public void Where_the_repositorys_branch_has_moved_and_no_check_has_begun_it_is_taken_in_from_a_place()
    {
        using var repo = Approved(Ignoring);
        Commit(repo, "moved.txt", "moved\n");
        var scheduler = Scheduler(repo, new Commands());

        scheduler.Next(Noon);

        Assert.Equal([One.ToString()], Holders(repo));
        Assert.NotNull(Plan(repo).Owed);
    }

    [Theory]
    [InlineData("a pause")]
    [InlineData("a fork's hold")]
    public async Task No_advisory_check_starts_under_a_pause_or_a_forks_hold_and_it_does_once_that_ends(string what)
    {
        using var repo = Approved(Ignoring);
        var commands = new Commands();
        var scheduler = Scheduler(repo, commands);
        var held = true;
        if (what == "a pause")
        {
            scheduler.Paused = _ => held;
        }
        else
        {
            scheduler.Forks = () => new ForkLook(address => held && address == One.ToString() ? null : [], () => true);
        }

        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Empty(commands.Ran);

        held = false;
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal([Process], commands.Ran);
        Assert.Equal("b", Plan(repo).Landing?.Gate);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_gate_is_shown_after_a_restart_during_its_advisory_check(bool killed)
    {
        using var repo = Approved();
        var first = new Commands(Process);
        using var stopping = new CancellationTokenSource();
        var running = await Begun(Scheduler(repo, first), first, stopping.Token);
        await stopping.CancelAsync();
        await Record.ExceptionAsync(() => running.WaitAsync(Soon));
        if (killed)
        {
            // The last begin again with no cut-off after it and its runner gone: what a killed server leaves.
            var begun = Log(repo).Read().OfType<ChecksBegun>().Last() with { Runner = new ChecksRunner(int.MaxValue, null) };
            Log(repo).Append(TimeProvider.System, _ => begun);
        }

        var commands = new Commands();
        var restarted = Scheduler(repo, commands);
        restarted.Next(Noon);

        Assert.Empty(Holders(repo));
        Assert.Null(await restarted.CheckAsync(One));
        Assert.Equal([Process], commands.Ran);
        Assert.Equal("b", Plan(repo).Landing?.Gate);
    }

    [Fact]
    public async Task A_commit_on_the_plans_branch_during_the_advisory_check_makes_the_gate_take_a_place_again()
    {
        using var repo = Approved();
        var commands = new Commands(Process);
        var scheduler = Scheduler(repo, commands);
        var running = await Begun(scheduler, commands);
        scheduler.Next(Noon);
        Assert.Empty(Holders(repo));

        CommitOnPlan(repo, "src/own.txt");
        await Ended(commands, running);

        Assert.Null(Plan(repo).Landing);
        Assert.Empty(Log(repo).Read().OfType<LandingChecked>());
        scheduler.Next(Noon);
        Assert.Equal([One.ToString()], Holders(repo));
    }

    [Fact]
    public async Task A_gate_held_for_its_owner_takes_no_place()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo, new Commands(), holdsGates: true);
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(Plan(repo).HeldGate);
        Assert.Equal([One.ToString()], Holders(repo));

        scheduler.Next(Noon);

        Assert.Empty(Holders(repo));
    }

    [Fact]
    public async Task An_advisory_check_asks_for_the_machine_as_no_head_once_its_plans_place_is_gone()
    {
        using var repo = Approved();
        var commands = new Commands(Process);
        var queue = new CheckQueueTests.FakeQueue();
        var scheduler = Scheduler(repo, commands);
        scheduler.Resources = () => queue;
        var running = await Begun(scheduler, commands);
        var asked = queue.Requests[^1];
        Assert.True(asked.Head());

        scheduler.Next(Noon);

        Assert.False(asked.Head());
        await Ended(commands, running);
    }

    /// <summary>Answers as <see cref="SimulatedChecks"/>, notes what ran and holds the line named until released.</summary>
    private sealed class Commands : ICommandRunner
    {
        private readonly string? _held;
        private readonly SimulatedChecks _answers = new();
        private readonly TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Commands(string? held = null)
        {
            _held = held;
            _answers.Table.Answers(Process);
        }

        public TableCommandRunner Table => _answers.Table;

        public List<string> Ran { get; } = [];

        public Task Arrived => _arrived.Task;

        public void Release() => _released.TrySetResult();

        public async Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken)
        {
            Ran.Add(request.CommandLine);
            if (request.CommandLine == _held)
            {
                _arrived.TrySetResult();
                await _released.Task.WaitAsync(cancellationToken);
            }

            return await _answers.RunAsync(request, cancellationToken);
        }
    }
}
