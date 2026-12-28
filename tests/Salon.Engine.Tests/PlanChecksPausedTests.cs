using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers.Fake;
using Salon.SourceControl;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>What a pause does to the checks of a plan's branch.</summary>
public sealed class PlanChecksPausedTests : IDisposable
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly PauseNode Plan = PauseNode.Plan("TST-PL-1");
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Build = "echo ok";
    private const string Lint = "run lint";

    private static readonly SalonConfig Config = DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = PassingTest, ["lint"] = Lint },
        Landing = ["build", "test", "lint"],
    };

    private readonly SimulatedTestRepo _repo = new(Config);
    private readonly TempFolder _data = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private PlanLog Log => new(_repo.Root, One);

    private IRepository Opened => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private string Tip => Opened.ResolveBranch("tst/pl-1");

    private void Pause() => new PauseFile(_data.Path).Pause(Opened, Plan);

    private void Resume() => new PauseFile(_data.Path).Resume(Opened, Plan);

    private PlanBranches Runner(ICommandRunner commands, IResourceQueue? queue = null) =>
        TestEngine.Branches(Opened, _repo.Source, commands, queue, _data.Path, watchEvery: TimeSpan.FromMilliseconds(5));

    private Driver Driving(ICommandRunner commands, IResourceQueue? queue = null)
    {
        var driver = _repo.Driver(new FakeProvider(Script(Passing)));
        driver.Commands = commands;
        driver.Resources = queue;
        driver.Pauses = new PauseFile(_data.Path);
        driver.RunningPoll = TimeSpan.FromMilliseconds(20);
        return driver;
    }

    private Task Start(ICommandRunner commands, IResourceQueue? queue = null) =>
        Driving(commands, queue).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

    private Task Run(BranchFailure why, ICommandRunner commands) => why switch
    {
        BranchFailure.AfterTakingIn => Runner(commands).CheckAsync(Log),
        BranchFailure.ForLanding => Runner(commands).CheckLandingAsync(Log, "b", Tip),
        _ when Log.Read().OfType<TaskMerged>().Any() => Driving(commands).MergeAsync("t"),
        _ => Start(commands),
    };

    /// <summary>The plan approved, and its branch about to be checked for that reason.</summary>
    private async Task Owing(BranchFailure why)
    {
        _repo.ConfigureUserName("test");
        _repo.Write(Document, Text);
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        if (why == BranchFailure.AfterTask)
        {
            return;
        }

        await Start(new Checks());
        if (why == BranchFailure.AfterTakingIn)
        {
            _repo.Write("notes.md", "moved\n");
            _repo.CommitPath("notes.md", "Move main");
            Runner(new Checks()).TakeIn(Log);
        }
    }

    private int Results => Log.Read().Count(e => e is BranchChecked or LandingChecked or ChecksStopped);

    [Theory]
    [InlineData(BranchFailure.AfterTakingIn)]
    [InlineData(BranchFailure.AfterTask)]
    [InlineData(BranchFailure.ForLanding)]
    public async Task A_running_check_finishes_under_a_pause_no_next_one_starts_and_a_resume_runs_what_is_left(BranchFailure why)
    {
        await Owing(why);
        var before = Results;
        var commands = new Checks { Held = PassingTest };
        var run = Run(why, commands);
        await commands.Arrived.WaitAsync(Soon);

        Pause();
        commands.Release();
        await run.WaitAsync(Soon);

        Assert.Equal([Build, PassingTest], commands.OnBranch);
        Assert.Equal(before, Results);
        Assert.Single(Log.Read().OfType<ChecksCutOff>());

        Resume();
        var after = new Checks();
        await Run(why, after);

        Assert.Equal([Lint], after.OnBranch);
        Assert.Equal(before + 1, Results);
    }

    [Fact]
    public async Task A_check_waiting_for_a_place_leaves_the_queue_and_nothing_starts_under_the_pause()
    {
        await Owing(BranchFailure.AfterTakingIn);
        var queue = new CheckQueueTests.FakeQueue { Hold = true };
        var commands = new Checks();
        var run = Runner(commands, queue).CheckAsync(Log);
        Assert.True(await queue.Waiting.WaitAsync(Soon));

        Pause();
        await run.WaitAsync(Soon);

        Assert.IsType<ChecksCutOff>(Log.Read().Last());
        var recorded = Log.Read().Count();
        await Runner(commands, queue).CheckAsync(Log);
        Assert.Equal(recorded, Log.Read().Count());
        Assert.Empty(commands.OnBranch);
        Assert.Single(queue.Requests);
    }

    [Fact]
    public async Task A_recheck_waiting_at_a_pause_gives_up_and_another_is_refused_with_nothing_queued()
    {
        await Owing(BranchFailure.AfterTakingIn);
        var failing = new Checks();
        failing.Table.Answers(Build, 1, "broke");
        await Run(BranchFailure.AfterTakingIn, failing);
        var queue = new CheckQueueTests.FakeQueue { Hold = true };
        var runner = Runner(new Checks(), queue);
        using (var recheck = runner.BeginRecheck(Log))
        {
            var run = recheck.RunAsync();
            Assert.True(await queue.Waiting.WaitAsync(Soon));

            Pause();

            Assert.Empty(await run.WaitAsync(Soon));
            Assert.True(recheck.Paused);
        }

        Assert.Contains("is paused", Assert.Throws<SalonSetupException>(() => runner.BeginRecheck(Log)).Message);
        Assert.Contains("is paused", Assert.Throws<SalonSetupException>(() => runner.BeginRecheckAll(Log)).Message);
        Assert.Empty(Log.Read().OfType<BranchRechecked>());
        Assert.Single(queue.Requests);
    }

    [Fact]
    public async Task The_server_runs_a_tasks_held_checks_after_a_resume_and_no_gate_is_shown_before_them()
    {
        await Owing(BranchFailure.AfterTask);
        var commands = new Checks { Held = Build };
        var queue = new CheckQueueTests.FakeQueue();
        var run = Start(commands, queue);
        await commands.Arrived.WaitAsync(Soon);
        queue.Hold = true;
        commands.Release();
        Assert.True(await queue.Waiting.WaitAsync(Soon));

        Pause();
        await run.WaitAsync(Soon);

        Assert.Equal("t", Assert.Single(Log.State().HeldChecks).TaskId);
        var merges = new Merging(id => Driving(commands).MergeAsync(id));
        var server = TestEngine.Runner(new FixedRepositories(new ListedRepository("repo", _repo.Root)), merges, _repo.Source, dataFolder: _data.Path);
        await server.RunOnceAsync();
        await server.Checks;
        Assert.Empty(merges.Asked);

        Resume();
        await Runner(commands).CheckLandingAsync(Log, "b", Tip);
        Assert.Empty(Log.Read().OfType<LandingChecked>());
        await server.RunOnceAsync();
        await server.Checks;

        Assert.Equal(["t"], merges.Asked);
        Assert.Equal([Build, PassingTest, Lint], commands.OnBranch);
        Assert.Empty(Log.State().HeldChecks);
        Assert.True(Log.State().LandingDue("b", Tip) || Log.Read().OfType<LandingChecked>().Any());
    }

    private sealed class Merging(Func<string, Task> merge) : IPlanCommands
    {
        public List<string> Asked { get; } = [];

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) =>
            Task.FromResult(new CommandOutcome(false, "No step is started here."));

        public async Task<CommandOutcome> MergeTaskAsync(string repository, string taskId)
        {
            Asked.Add(taskId);
            await merge(taskId);
            return new CommandOutcome(true, "");
        }
    }

    /// <summary>Answers as <see cref="SimulatedChecks"/>, notes what ran on the plan's branch and keeps the line held there until it is released.</summary>
    private sealed class Checks : ICommandRunner
    {
        private readonly SimulatedChecks _answers = Answering();
        private readonly TaskCompletionSource _arrived = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private static SimulatedChecks Answering()
        {
            var checks = new SimulatedChecks();
            checks.Table.Answers(Lint);
            return checks;
        }

        public string? Held { get; init; }

        public TableCommandRunner Table => _answers.Table;

        public List<string> OnBranch { get; } = [];

        public Task Arrived => _arrived.Task;

        public void Release() => _released.TrySetResult();

        public async Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken)
        {
            if (Path.GetFileName(request.WorkingDirectory).StartsWith("plan-", StringComparison.Ordinal))
            {
                OnBranch.Add(request.CommandLine);
                if (request.CommandLine == Held)
                {
                    _arrived.TrySetResult();
                    await _released.Task.WaitAsync(cancellationToken);
                }
            }

            return await _answers.RunAsync(request, cancellationToken);
        }
    }
}
