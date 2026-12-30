using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Host;
using Salon.Providers.Fake;
using Salon.UI;

namespace Salon.Engine.Tests;

/// <summary>What a fork's hold does to a running task, its gate and a plan's landing.</summary>
public sealed class ForkHoldDriverTests : IDisposable
{
    private const string Options = """[{"label":"one","leadsTo":"x","costToUndo":"none"},{"label":"two","leadsTo":"y","costToUndo":"none"}]""";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);

    private readonly SimulatedTestRepo _repo = new();
    private readonly TempFolder _data = new();
    private readonly FakeProvider _provider = new(SimulatedTestRepo.Script(SimulatedTestRepo.Passing));
    private readonly string _key;
    private int _turns;

    public ForkHoldDriverTests()
    {
        _repo.ConfigureUserName("test");
        _key = new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root).Key;
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    [Fact]
    public async Task A_fork_stops_the_next_step_until_a_turn_given_its_answer_has_ended()
    {
        var result = await Start(Forking("implement", "TST-TK-1"));

        Assert.Equal(TaskOutcome.Paused, result.Outcome);
        Assert.Equal([Fork], result.Forks!);
        Assert.Equal(["implement"], Started);
        await Refused(() => Driver().ResumeAsync("t", liftPause: true));
        Assert.Empty(Holds().Released());

        Answer();
        Turn(succeeded: false);
        Assert.Contains("its turn failed", await Refused(() => Driver().ResumeAsync("t")), StringComparison.Ordinal);
        Assert.Empty(Holds().Released());

        Turn();
        Assert.Equal(["t"], Holds().Released());
        Assert.Equal(TaskOutcome.AwaitingGate, (await Driver().ResumeAsync("t")).Outcome);
    }

    [Fact]
    public async Task A_gate_is_not_approved_while_a_fork_holds_its_task_and_is_still_sent_back()
    {
        await Start(Driver());
        await Choose("TST-TK-1");

        await Refused(() => Driver().DecideAsync("t", approve: true));
        Answer();
        Turn(succeeded: false);
        Assert.Contains("its turn failed", await Refused(() => Driver().DecideAsync("t", approve: true)), StringComparison.Ordinal);

        Assert.DoesNotContain(_repo.Events("t"), e => e is GateDecided or TaskFinished);
        await Driver().DecideAsync("t", approve: false, "no");
        Assert.Contains(_repo.Events("t"), e => e is GateDecided { Approved: false });
    }

    [Fact]
    public async Task A_fork_ends_a_tasks_wait_to_merge_and_the_task_is_released_to_merge_once_it_lets_go()
    {
        var queues = new MergeQueueFile(_data.Path);
        queues.Join(Repository, "main", "other", gate: null);
        Driver Queueing()
        {
            var driver = Driver();
            driver.MergeQueues = queues;
            driver.RunningPoll = TimeSpan.FromMilliseconds(20);
            return driver;
        }

        await Start(Queueing());
        var waiting = Task.Run(() => Queueing().DecideAsync("t", approve: true));
        var log = new EventStore(Path.Combine(_repo.TasksDirectory, "t", "events.jsonl"));
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (!log.ReadFrom(0).Events.Any(e => e is MergeQueued))
        {
            Assert.True(waited.Elapsed < TimeSpan.FromMinutes(2), "The task did not come to wait.");
            await Task.Delay(20);
        }

        await Choose("TST-TK-1");

        Assert.Equal(TaskOutcome.Paused, (await waiting).Outcome);
        Assert.Equal(["other"], queues.Read(Repository).SelectMany(queue => queue.Places).Select(place => place.Holder));

        Answer();
        Turn();
        Assert.Equal(["t"], Holds().Released());
        queues.Leave(Repository, "main", "other");
        Assert.True((await Queueing().ResumeAsync("t")).Merge is { Done: true });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_fork_put_as_the_turn_comes_still_holds_the_merge(bool salonMerge)
    {
        var queues = new MergeQueueFile(_data.Path);
        await Start(Driver());
        if (salonMerge)
        {
            // Held by the person's own change, so that salon merge has it to do.
            _repo.Write("src/ok.txt", "my work in progress\n");
            await Driver().DecideAsync("t", approve: true);
            File.Delete(Path.Combine(_repo.Root, "src", "ok.txt"));
        }

        queues.Join(Repository, "main", "other", gate: null);
        var driver = Driver();
        driver.RunningPoll = TimeSpan.FromMilliseconds(20);
        driver.MergeQueues = new BetweenTwoLooks(queues, () =>
        {
            Choose("TST-TK-1").GetAwaiter().GetResult();
            queues.Leave(Repository, "main", "other");
        });

        var result = await (salonMerge ? driver.MergeAsync("t") : driver.DecideAsync("t", approve: true));

        Assert.False(result.Merge is { Done: true });
        Assert.DoesNotContain(_repo.Events("t"), e => e is Merged or MergeTurnCame);
        Assert.Empty(queues.Read(Repository).SelectMany(queue => queue.Places));
        if (salonMerge)
        {
            Assert.Contains("Held by", _repo.Events("t").OfType<MergeHeld>().Last().Reason, StringComparison.Ordinal);
        }
        else
        {
            Assert.Equal([Fork], _repo.Events("t").OfType<TaskPaused>().Single().Forks!);
            Assert.DoesNotContain(_repo.Events("t"), e => e is TaskFinished);
        }
    }

    /// <summary>Runs <paramref name="act"/> as the queue is asked a second time: after the look that asked the forks.</summary>
    private sealed class BetweenTwoLooks(IMergeQueues queues, Action act) : IMergeQueues
    {
        private int _looks;

        public MergeTurn Join(SourceControl.IRepository repository, string branch, string holder, MergeGate? gate)
        {
            if (++_looks == 2)
            {
                act();
            }

            return queues.Join(repository, branch, holder, gate);
        }

        public void Leave(SourceControl.IRepository repository, string branch, string holder) => queues.Leave(repository, branch, holder);

        public IReadOnlyList<MergeQueue> Read(SourceControl.IRepository repository) => queues.Read(repository);

        public void Name(SourceControl.IRepository repository, Func<MergePlace, bool> which, int processId, DateTimeOffset? startedAt) =>
            queues.Name(repository, which, processId, startedAt);
    }

    [Fact]
    public async Task A_task_the_person_paused_is_not_released_by_a_forks_answer()
    {
        var driver = Driver();
        driver.Probe = During("implement", () =>
        {
            new PauseFile(_data.Path).Pause(Repository, PauseNode.Task("t"));
            Choose("TST-TK-1").GetAwaiter().GetResult();
        });
        await Start(driver);

        Answer();
        Turn();

        Assert.Empty(Holds().Released());
    }

    [Fact]
    public async Task A_plan_resumed_while_a_fork_holds_its_task_leaves_the_task_to_go_on_once_the_fork_lets_go()
    {
        ApprovePlan();
        var driver = Driver();
        driver.Probe = During("implement", () => new PauseFile(_data.Path).Pause(Repository, PauseNode.Plan("TST-PL-1")));
        await Start(driver, "TST-PL-1a");
        await Choose("TST-PL-1a");
        var started = new List<string>();

        await TestEngine.Of<PauseMovesFactory>(_repo.Source).For(_data.Path, _repo.Root).ResumeAsync(PauseNode.Plan("TST-PL-1"), id =>
        {
            started.Add(id);
            return Task.FromResult((true, ""));
        });

        Assert.Empty(started);
        Answer();
        Turn();
        Assert.Equal(["t"], Holds().Released());
    }

    [Fact]
    public async Task A_landing_is_not_approved_while_a_fork_holds_a_step_it_lands()
    {
        ApprovePlan();
        await Start(Driver(), "TST-PL-1a");
        var scheduler = TestEngine.PlanScheduler(_repo.Root, _repo.Source, new SimulatedChecks());
        scheduler.Next(TimeProvider.System.GetUtcNow());
        Assert.Null(await scheduler.CheckAsync(One));
        await Choose("TST-PL-1a");
        void Approve() => TestEngine.Of<PlanLandings>(_repo.Source)
            .Approve(Repository, One, TestEngine.Counting(_repo.Root, _repo.Source), _data.Path, server: null);

        Assert.Contains(Fork, Assert.ThrowsAny<SalonSetupException>(Approve).Message, StringComparison.Ordinal);

        Answer();
        Turn(succeeded: false);
        Assert.Contains("its turn failed", Assert.ThrowsAny<SalonSetupException>(Approve).Message, StringComparison.Ordinal);

        Turn();
        Approve();
    }

    [Fact]
    public async Task A_fork_put_while_a_task_waits_for_its_turn_stops_it_before_its_first_step()
    {
        _repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Running = 1 });
        Task<TaskResult>? second = null;
        var first = Driver();
        first.Probe = During("implement", () =>
        {
            var waiting = Driver();
            waiting.RunningPoll = TimeSpan.FromMilliseconds(20);
            second = Task.Run(() => waiting.StartAsync(Direct, new TaskOptions { TaskId = "second" }));
            Assert.True(SpinWait.SpinUntil(() => second.IsCompleted || Queued("second"), TimeSpan.FromSeconds(30)), "The second start neither queued nor ended.");
            Choose("TST-TK-2").GetAwaiter().GetResult();
            second.WaitAsync(TimeSpan.FromSeconds(30)).GetAwaiter().GetResult();
        });

        await Start(first);

        Assert.Equal([Fork], (await second!).Forks!);
        Assert.Equal([Fork], _repo.Events("second").OfType<TaskPaused>().Single().Forks!);
        Assert.DoesNotContain(_repo.Events("second"), e => e is StepStarted);

        Answer();
        Assert.Empty(Holds().Released());
        Turn();
        Assert.Equal(["second"], Holds().Released());
        Assert.Equal(TaskOutcome.AwaitingGate, (await Driver().ResumeAsync("second")).Outcome);
        Assert.Equal(1, _repo.Events("second").OfType<StepStarted>().First(s => s.StepId == "implement").Attempt);
    }

    // Read as the page reads a log being written: a plain read would refuse the driver's next append.
    private bool Queued(string taskId) =>
        new EventStore(Path.Combine(_repo.TasksDirectory, taskId, "events.jsonl")).ReadFrom(0).Events.OfType<StartQueued>().Any();

    [Fact]
    public async Task A_fork_put_while_a_check_waits_for_the_machine_ends_the_wait_and_the_check_runs_after_the_answer()
    {
        var queue = new CheckQueueTests.FakeQueue { Hold = true };
        var driver = Driver();
        driver.Resources = queue;
        driver.RunningPoll = TimeSpan.FromMilliseconds(20);
        var run = Start(driver);
        Assert.True(await queue.Waiting.WaitAsync(TimeSpan.FromSeconds(30)));
        var read = EventStore.LogsOpened(Path.Combine(_repo.TasksDirectory, "t"));
        await Task.Delay(TimeSpan.FromMilliseconds(200));
        // The process that drives a task has its state: a wait does not read the task's log again at each poll.
        Assert.Equal(read, EventStore.LogsOpened(Path.Combine(_repo.TasksDirectory, "t")));

        await Choose("TST-TK-1");

        Assert.Equal([Fork], (await run.WaitAsync(TimeSpan.FromSeconds(30))).Forks!);
        Assert.Equal([Fork], _repo.Events("t").OfType<TaskPaused>().Single().Forks!);
        Assert.Empty(_repo.Events("t").OfType<CheckResult>());

        Answer();
        Assert.Empty(Holds().Released());
        Turn();
        Assert.Equal(TaskOutcome.AwaitingGate, (await Driver().ResumeAsync("t")).Outcome);
        // The attempt that waited is the one run again, so it counts against no loop.
        Assert.Equal([1, 1], _repo.Events("t").OfType<StepStarted>().Where(s => s.StepId == "check").Select(s => s.Attempt));
    }

    [Fact]
    public async Task A_task_a_pause_and_a_fork_both_stop_is_not_told_that_the_server_resumes_it()
    {
        // Started by the command, which keeps what a later command needs to run the task.
        var workflow = Path.Combine(_data.Path, "workflow.json");
        var script = Path.Combine(_data.Path, "script.json");
        File.WriteAllText(workflow, SalonJson.Serialize(CommandedRepo.Unchecked));
        File.WriteAllText(script, SimulatedTestRepo.Script(CommandedRepo.Passing).ToJson());
        Task<(int ExitCode, string Output)> Salon(params string[] arguments) =>
            InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, arguments);
        await Salon("task", workflow, "--provider", "fake", "--script", script, "--task-id", "t", "--wait");
        await Choose("TST-TK-1");
        new PauseFile(_data.Path).Pause(Repository, PauseNode.Task("t"));

        var (_, sentBack) = await Salon("decide", "t", "revise", "--reason", "no", "--wait");
        var (_, status) = await Salon("status");

        Assert.Contains("its own pause", sentBack, StringComparison.Ordinal);
        Assert.DoesNotContain("server resumes", sentBack, StringComparison.Ordinal);
        Assert.Contains($"Held by {Fork}", status, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_page_that_could_not_read_the_conversations_reads_them_again_though_nothing_more_is_written()
    {
        await Start(Driver());
        await Choose("TST-TK-1");
        var feed = Feed();

        using (new FileStream(Path.Combine(Desk, ConversationHost.LogFile), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Until(feed, _ => true);
        }

        Until(feed, task => task.Forks is [var held] && held.Fork == Fork);
        Answer();
        Until(feed, task => task.Forks is [{ Still.Length: > 0 }]);
    }

    [Fact]
    public async Task A_page_goes_on_showing_the_fork_of_a_task_whose_log_is_damaged()
    {
        await Start(Driver());
        await Choose("TST-TK-1");
        var feed = Feed();
        Until(feed, task => task.Forks is [var held] && held.Fork == Fork);

        File.AppendAllText(Path.Combine(_repo.TasksDirectory, "t", "events.jsonl"), "{damaged\n");
        // Written so that the page looks at the forks again.
        Answer();
        feed.Refresh();

        Assert.Equal(Fork, Assert.Single(Assert.Single(feed.Tasks).Forks).Fork);
    }

    private FolderTaskFeed Feed() => new(
        new FixedRepositories(new ListedRepository(_key, _repo.Root)), NullLogger<FolderTaskFeed>.Instance, _repo.Source,
        TestEngine.Of<OutsideMet>(_repo.Source), TestEngine.Of<PlanActivityReading>(_repo.Source), TimeProvider.System, _data.Path,
        TestEngine.Of<SpendingLimitFactory>(_repo.Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(_repo.Source),
        TestEngine.Of<TaskRecordsFactory>(_repo.Source), isRepository: Directory.Exists);

    private static void Until(FolderTaskFeed feed, Func<TaskView, bool> seen) => Assert.True(SpinWait.SpinUntil(
        () => { feed.Refresh(); return feed.Tasks is [var task] && seen(task); }, TimeSpan.FromSeconds(30)));

    [Fact]
    public async Task The_server_resumes_a_task_paused_for_a_fork_only_once_it_lets_go()
    {
        await Start(Forking("implement", "TST-TK-1"));

        await ResumedOnlyOnceTheForkLetsGo();
    }

    [Fact]
    public async Task The_server_asks_for_a_held_tasks_branch_checks_only_once_the_fork_lets_go()
    {
        ApprovePlan();
        var queue = new CheckQueueTests.FakeQueue();
        // The task's own two checks are let through, and the first check of the plan's branch waits.
        queue.Granting = _ =>
        {
            queue.Hold = queue.Requests.Count == 2;
            return Task.CompletedTask;
        };
        var driver = Driver();
        driver.Resources = queue;
        driver.RunningPoll = TimeSpan.FromMilliseconds(20);
        var run = Start(driver, "TST-PL-1a");
        Assert.True(await queue.Waiting.WaitAsync(TimeSpan.FromSeconds(30)));
        await Choose("TST-PL-1a");
        await run.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Single(new PlanLog(_repo.Root, One).State().HeldChecks);
        var commands = new Commands();
        var runner = Runner(commands);

        await runner.RunOnceAsync();
        Answer();
        await runner.RunOnceAsync();
        Assert.Empty(commands.Merged);

        Turn();
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        await runner.Checks;
        Assert.Equal(["t"], commands.Merged);
    }

    [Fact]
    public async Task A_limits_reset_leaves_a_held_task_paused_until_the_fork_lets_go()
    {
        var clock = new Clock { Now = new DateTimeOffset(2100, 1, 1, 12, 0, 0, TimeSpan.Zero) };
        var limited = SimulatedTestRepo.Passing with { Limit = new FakeLimit { ResetsAt = clock.Now.AddHours(1) } };
        var driver = _repo.Driver(new FakeProvider(SimulatedTestRepo.Script(limited)), clock);
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "t" });
        await Choose("TST-TK-1");
        clock.Now = clock.Now.AddHours(1);

        await ResumedOnlyOnceTheForkLetsGo(clock);
    }

    [Fact]
    public async Task A_stalled_task_a_fork_holds_is_resumed_once_the_fork_lets_go()
    {
        var driver = Driver();
        driver.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => Start(driver));
        await Choose("TST-TK-1");

        await ResumedOnlyOnceTheForkLetsGo();
    }

    [Fact]
    public async Task A_task_a_fork_holds_as_the_desk_raises_the_budget_is_resumed_once_the_fork_lets_go()
    {
        ApprovePlan("- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after a, b; gate} Land.\n");
        var costly = SimulatedTestRepo.Passing with { InputTokens = 300, OutputTokens = 250 };
        Task<TaskResult> Build(string id, string step, FakeAttempt work) => _repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(work)))
            .StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = id, Steps = [step] });
        await Build("t", "TST-PL-1a", costly);
        var out_ = await Build("u", "TST-PL-1b", costly with { Files = new() { ["src/ok.txt"] = "pass", ["src/other.txt"] = "more" } });
        Assert.Equal(TaskOutcome.BudgetExceeded, out_.Outcome);
        TestEngine.Conversations().Record(Settings, new OwnerAsked { Kind = Core.Desk.AddPlanBudget, Task = "TST-PL-1", Tokens = 200, Note = "" });
        await Choose("TST-TK-2");

        await ResumedOnlyOnceTheForkLetsGo(task: "u");

        Assert.Equal(200, new PlanLog(_repo.Root, One).State().DeskAdded);
    }

    [Theory]
    [InlineData(Owner.RetryTask, "retry t")]
    [InlineData(Owner.UpdateTask, "update t")]
    [InlineData(Owner.AddBudget, "add 100 to t")]
    public async Task What_an_owner_asks_of_a_held_task_stays_asked_until_no_fork_holds_it(string kind, string did)
    {
        await Escalated(kind);
        await Choose("TST-TK-1");
        var commands = new Commands();
        var runner = Runner(commands);

        await runner.RunOnceAsync();
        Answer();
        await runner.RunOnceAsync();
        Assert.Empty(commands.Did);
        Assert.Single(Owned.Asks);

        Turn();
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        Assert.Equal([did], commands.Did);
        Assert.Empty(Owned.Asks);
    }

    [Fact]
    public async Task An_owners_ask_that_fails_as_a_fork_takes_hold_of_the_task_is_left_asked_and_done_after_the_hold()
    {
        await Escalated(Owner.RetryTask);
        var commands = new Commands { Meanwhile = () => Choose("TST-TK-1") };
        var runner = Runner(commands);

        await runner.RunOnceAsync();
        Assert.Single(Owned.Asks);

        Answer();
        await runner.RunOnceAsync();
        Assert.Equal(["retry t"], commands.Did);

        Turn();
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        Assert.Equal(["retry t", "retry t"], commands.Did);
        Assert.Empty(Owned.Asks);
        // Settled once, and as done: the failure under the hold settled nothing.
        Assert.True(Assert.Single(new EventStore(Path.Combine(OwnerFolder, ConversationHost.LogFile)).ReadAll().OfType<OwnerAskSettled>()).Done);
    }

    private PlanRunner Runner(IPlanCommands commands, TimeProvider? time = null) => TestEngine.Runner(
        new FixedRepositories(new ListedRepository(_key, _repo.Root)), commands, _repo.Source, time,
        owners: _ => TestEngine.OwnerNews(_data.Path, _key, _repo.Root, _repo.Source), dataFolder: _data.Path);

    /// <summary>Looks as the server does at a task that a fork holds: while the fork is open, while it is answered and after.</summary>
    private async Task ResumedOnlyOnceTheForkLetsGo(TimeProvider? time = null, string task = "t")
    {
        var commands = new Commands();
        var runner = Runner(commands, time);

        await runner.RunOnceAsync();
        Answer();
        await runner.RunOnceAsync();
        Assert.Empty(commands.Resumed);

        Turn();
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        Assert.Equal([task], commands.Resumed);
    }

    /// <summary>The task t of the plan's step a, waiting escalated, of which the plan's owner has asked something.</summary>
    private async Task Escalated(string kind)
    {
        ApprovePlan();
        await _repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Failing)))
            .StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        var room = TestEngine.OwnerRoom(_data.Path, _key, _repo.Root, One, "model-a", _repo.Source);
        TestEngine.Conversations().Record(room.Settings, new OwnerAsked { Kind = kind, Task = "t", Note = "", Tokens = 100 });
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>Keeps what the server asked to have done to a task, and starts nothing.</summary>
    private sealed class Commands : IPlanCommands
    {
        public List<string> Resumed { get; } = [];

        public List<string> Did { get; } = [];

        public List<string> Merged { get; } = [];

        public Task<CommandOutcome> MergeTaskAsync(string repository, string taskId)
        {
            Merged.Add(taskId);
            return Task.FromResult(new CommandOutcome(true, ""));
        }

        /// <summary>Run as the first ask is acted on, which then fails.</summary>
        public Func<Task>? Meanwhile { get; set; }

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Task.FromResult(new CommandOutcome(false, "not here"));

        public Task<CommandOutcome> ResumeTaskAsync(string repository, string taskId)
        {
            Resumed.Add(taskId);
            return Task.FromResult(new CommandOutcome(true, ""));
        }

        public Task<CommandOutcome> RetryTaskAsync(string repository, string taskId, string note) => Act($"retry {taskId}");

        public Task<CommandOutcome> UpdateTaskAsync(string repository, string taskId) => Act($"update {taskId}");

        public Task<CommandOutcome> AddBudgetAsync(string repository, string taskId, long tokens) => Act($"add {tokens} to {taskId}");

        private async Task<CommandOutcome> Act(string did)
        {
            Did.Add(did);
            if (Meanwhile is not { } meanwhile)
            {
                return new CommandOutcome(true, "");
            }

            Meanwhile = null;
            await meanwhile();
            return new CommandOutcome(false, "salon could not be started.");
        }
    }

    private SourceControl.IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private string Desk => DeskRoom.Folder(_data.Path, _key);

    private ConversationState Log() => ConversationState.Fold(new EventStore(Path.Combine(Desk, ConversationHost.LogFile)).ReadAll());

    private string Fork => Log().Forks[0].Put.Id;

    private IEnumerable<string> Started => _repo.Events("t").OfType<StepStarted>().Select(s => s.StepId);

    private ForkHolds Holds() => TestEngine.SimulatedForkHolds(_data.Path, _key, _repo.Root, _repo.Source);

    private Driver Driver()
    {
        var driver = _repo.DriverWithChecks(_provider);
        driver.DataFolder = _data.Path;
        driver.Pauses = new PauseFile(_data.Path);
        return driver;
    }

    private static Func<DriverPoint, string, int, bool> During(string during, Action act) => (point, step, _) =>
    {
        if (point == DriverPoint.AfterStepStarted && step == during)
        {
            act();
        }

        return false;
    };

    /// <summary>A driver under which a fork opens that holds <paramref name="holds"/> while the named step runs.</summary>
    private Driver Forking(string during, string holds)
    {
        var driver = Driver();
        driver.Probe = During(during, () => Choose(holds).GetAwaiter().GetResult());
        return driver;
    }

    private Task<TaskResult> Start(Driver driver, params string[] steps) =>
        driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = steps });

    /// <summary>The words of a refusal that names a fork's hold.</summary>
    private static async Task<string> Refused(Func<Task> act)
    {
        var message = (await Assert.ThrowsAnyAsync<SalonSetupException>(act)).Message;
        Assert.Contains("Held by", message, StringComparison.Ordinal);
        return message;
    }

    private async Task Choose(string holds)
    {
        var tools = TestEngine.DeskRoom(_data.Path, _key, _repo.Root, ["direct"], "model-a", _repo.Source).Tools(TestEngine.Conversations());
        var put = await tools.CallAsync(Questions.Choose, ["Which?", Options, "", "", "", "", "", holds, ""], CancellationToken.None);
        Assert.False(put.Refused, put.Text);
    }

    private ConversationSettings Settings => new(Desk, _repo.Root, "model-a", "");

    private void Answer() => Assert.True(ForkAnswers.Record(
        new ConversationHost(null, TimeProvider.System), Settings, Fork, "a", null, ConversationState.Human, desk: true).Done);

    /// <summary>A turn of the Desk that is given the answer.</summary>
    private void Turn(bool succeeded = true)
    {
        var store = new EventStore(Path.Combine(Desk, ConversationHost.LogFile));
        store.Append(new TurnStarted { Turn = ++_turns, SessionId = "s", UpTo = Log().LastSeq, Seq = Log().LastSeq + 1 });
        store.Append(new TurnFinished { Turn = _turns, Succeeded = succeeded, Seq = Log().LastSeq + 1 });
    }

    private string OwnerFolder => OwnerRoom.Folder(_data.Path, _key, One);

    private ConversationState Owned => ConversationHost.Read(OwnerFolder);

    private void ApprovePlan(string steps = "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n")
    {
        var document = $"docs/salon/plans/{One}-a-plan.md";
        _repo.Write(document, $"# A plan\n\n{steps}");
        _repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
    }
}
