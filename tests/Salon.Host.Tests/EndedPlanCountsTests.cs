using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl.Simulated;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>A plan round leaves ended plans unread, and nothing it keeps of a plan hides what changed.</summary>
public sealed class EndedPlanCountsTests : IDisposable
{
    private static readonly Address First = new("TST", "PL", 1);
    private static readonly Address Second = new("TST", "PL", 2);

    private readonly SimulatedTestRepo _repo;
    private readonly DataFolder _data = new();
    private readonly NotingCommands _commands = new();
    private PlanScheduler? _scheduler;

    public EndedPlanCountsTests()
    {
        _repo = new(SimulatedTestRepo.DefaultConfig with
        {
            Scopes = new Dictionary<string, ScopeConfig> { ["given"] = new() { Paths = ["src/**"] } },
        });
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    [Fact]
    public async Task Many_ended_plans_are_neither_folded_nor_read_in_a_quiet_round_or_after_main_moved()
    {
        var few = await CountedOverEndedPlansAsync(ended: 3);
        var many = await CountedOverEndedPlansAsync(ended: 12);

        // The one plan under way is read again once main has moved, and no log has moved to fold.
        Assert.Equal((Quiet: (0, 0), Moved: (0, 1)), few);
        Assert.Equal(few, many);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_quiet_round_reads_no_unmoved_task_log_to_count_what_a_plan_has_used(bool owned)
    {
        APlanWithAMergedTaskAndAStepToStart(budget: 1_000_000);
        var runner = Runner(owned);
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        var read = _scheduler!.Spending!.LogsRead;

        await runner.RunOnceAsync();
        // Asked of the scheduler itself, since an owner may hold a step it gives.
        var next = Next();

        Assert.True(read > 0);
        Assert.Equal(read, _scheduler.Spending.LogsRead);
        Assert.Equal(["TST-PL-1b"], next);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task What_another_process_spent_is_counted_by_the_next_round(bool owned)
    {
        APlanWithAMergedTaskAndAStepToStart(budget: 1000);
        var runner = Runner(owned);
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        Assert.Equal(["TST-PL-1b"], Next());

        new EventStore(Path.Combine(_repo.TasksDirectory, "task-a", "events.jsonl"))
            .Append(new UsageReported { Seq = 3, StepId = "implement", Attempt = 1, InputTokens = 1_000_000, OutputTokens = 1 });
        await runner.RunOnceAsync();

        Assert.Empty(Next());
    }

    [Fact]
    public async Task What_another_process_appends_to_an_ended_plans_log_is_seen_by_the_next_round()
    {
        var runner = await WithAnEndedPlanAsync();
        Assert.Empty(_scheduler!.Owed(TimeProvider.System.GetUtcNow()));

        Append(First, new BranchTookIn { From = _repo.Head(), Commit = _repo.Head() });
        await runner.RunOnceAsync();

        Assert.Equal([First], _scheduler.Owed(TimeProvider.System.GetUtcNow()));
    }

    [Fact]
    public async Task An_ended_plans_branch_moved_by_hand_is_seen_by_the_next_round()
    {
        var runner = await WithAnEndedPlanAsync();

        _repo.Write(DocumentOf(First), Landed.Replace("- [ ] [[c]]", "- [x] [[c]]", StringComparison.Ordinal));
        _repo.Commit("Step c, by hand");
        _repo.MoveBranch(First.Branch, _repo.Head());
        await runner.RunOnceAsync();

        Assert.Equal(["TST-PL-1d"], _commands.Started);
    }

    [Fact]
    public async Task A_wait_met_by_another_plans_landing_is_noticed_though_no_branch_has_moved_since()
    {
        Write(First, "# First\n\nTerritory: src/**\n\n- [ ] [[a]] {after TST-PL-2a} One.\n- [ ] [[b]] {after a; gate} Land.\n");
        Write(Second, "# Second\n\nTerritory: src/**\n\n- [ ] [[a]] {gate} Land.\n");
        _repo.Commit("Two plans");
        Approve(First);
        Approve(Second);
        var runner = Runner();
        await runner.RunOnceAsync();
        await runner.Checks;
        await runner.RunOnceAsync();
        await runner.Checks;
        // Once the plans have settled and nothing moves, the waits are judged and neither plan is read anew.
        var readings = _scheduler!.Readings;
        await runner.RunOnceAsync();
        Assert.Equal(readings, _scheduler.Readings);

        // A landing moves the branch before the plan's log says it did, and a round may come between.
        _repo.Write("src/landed.txt", "landed\n");
        _repo.Commit("The second plan's work");
        var landed = _repo.Head();
        await runner.RunOnceAsync();
        Assert.Empty(_commands.Started);

        Append(Second, new LandingMerged { Gate = "a", Commit = landed, From = landed });
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();

        Assert.Contains("TST-PL-1a", _commands.Started);
    }

    [Fact]
    public async Task A_landed_plan_with_a_step_after_a_task_is_read_again_when_the_task_is_merged()
    {
        // The last gate does not come after step b, so it has landed with b still to do.
        Write(First, "# First\n\nTerritory: src/**\n\n- [x] [[a]] One.\n- [ ] [[b]] {after TST-TK-101} More.\n- [x] [[c]] {after a; gate} Land.\n");
        _repo.Commit("A plan");
        Approve(First);
        Append(First, new LandingMerged { Gate = "c", Commit = _repo.Head(), From = _repo.Head() });
        var runner = Runner();
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        Assert.Empty(_commands.Started);

        _repo.Write("src/made.txt", "made\n");
        _repo.Commit("The task's work");
        var merged = _repo.Head();
        LargeWorld.WriteMerged((path, text) => _repo.Write(path, text), SimulatedTestRepo.DefaultConfig.Models, 101, merged, merged, merged, squashed: false);
        _repo.Write("docs/salon/tasks/merged-101/task.json", TaskInfoJson.Write(new TaskInfo { TaskId = "merged-101", WorkflowId = "small", TaskBranch = "salon/merged-101", Address = "TST-TK-101" }));
        _repo.Commit("The task's record");
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();

        Assert.Contains("TST-PL-1b", _commands.Started);
    }

    [Fact]
    public async Task A_start_cut_off_in_an_ended_plan_is_dropped_once_its_driver_is_gone_though_no_log_moved()
    {
        var runner = await WithAnEndedPlanAsync();
        var folder = Path.Combine(_repo.TasksDirectory, "cut");
        Directory.CreateDirectory(folder);
        using (TaskLock.Take(folder, "cut"))
        {
            Append(First, new TaskDispatched { TaskId = "cut", Address = "TST-TK-2", Steps = [] });
            await runner.RunOnceAsync();
            Assert.Empty(new PlanLog(_repo.Root, First).Read().OfType<TaskDropped>());
        }

        await runner.RunOnceAsync();

        Assert.Equal("cut", Assert.Single(new PlanLog(_repo.Root, First).Read().OfType<TaskDropped>()).TaskId);
    }

    [Fact]
    public async Task A_specialists_work_is_landed_by_a_round()
    {
        _repo.Write("docs/salon/specialists/docs.json", """
            { "name": "docs", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
              "workflows": ["direct"], "cap": 1000000 }
            """);
        Write(First, "# First\n\nTerritory: src/**\n\n- [x] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("A Specialist and a plan");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, "docs", activations.Look(repository, "docs").Difference!).Refusal);
        Approve(First);
        // The plan's log is committed now, so that the task's commit holds only its work.
        _repo.Commit("The approval");
        var cut = _repo.Head();
        var source = (SimulatedSourceControl)_repo.Source;
        _repo.MoveBranch(First.Branch, cut);
        source.CheckOutBranch(_repo.Root, First.Branch);
        _repo.Write("src/made.txt", "made\n");
        _repo.Commit("The Specialist's work");
        var made = _repo.Head();
        source.CheckOutBranch(_repo.Root, "main");
        TaskOfASpecialist("docs", cut, made);
        Append(First, new TaskDispatched { TaskId = "delegated", Address = "TST-TK-1", Steps = ["a"] });
        Append(First, new TaskMerged { TaskId = "delegated", Commit = made });
        Append(First, new LandingChecked { Gate = "b", Commit = made });
        Append(First, new LandingApproved { Gate = "b", Commit = made, By = "person" });

        await Runner(owned: true).RunOnceAsync();

        var events = new PlanLog(_repo.Root, First).Read();
        Assert.Empty(events.OfType<LandingWithdrawn>().Select(withdrawn => withdrawn.Reason));
        Assert.Single(events.OfType<LandingMerged>());
    }

    [Fact]
    public async Task What_is_appended_to_a_plans_log_is_folded_once_in_a_round_with_owners()
    {
        OwnerNews? news = null;
        var runner = await WithAnEndedPlanAsync(Runner(_repo, _data.Path, _commands, made => _scheduler = made,
            of => news = TestEngine.OwnerNews(_data.Path, of.Key, of.Path, _repo.Source)));
        // The news has states of its own where the runner gives it none.
        int Folded() => new[] { _scheduler!.States, news!.States }.Distinct().Sum(states => states.Folds);
        var before = Folded();

        Append(First, new PlanBudgetRaised { Tokens = 1, By = "person" });
        await runner.RunOnceAsync();

        Assert.Equal(1, Folded() - before);
    }

    private const string Landed = "# First\n\nTerritory: src/**\n\n- [x] [[a]] One.\n- [ ] [[c]] {human} Look.\n- [ ] [[d]] {after c} More.\n- [x] [[b]] {after a; gate} Land.\n";

    /// <summary>A plan that has landed with a step of the person's to do, after which one waits, once two rounds have read it.</summary>
    private async Task<PlanRunner> WithAnEndedPlanAsync(PlanRunner? given = null)
    {
        Write(First, Landed);
        _repo.Commit("A plan");
        Approve(First);
        _repo.MoveBranch(First.Branch, _repo.Head());
        Append(First, new LandingMerged { Gate = "b", Commit = _repo.Head(), From = _repo.Head() });
        var runner = given ?? Runner();
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        Assert.Empty(_commands.Started);
        return runner;
    }

    /// <summary>Step a is done by a task that reported usage and was merged, so that step b is to be started.</summary>
    private void APlanWithAMergedTaskAndAStepToStart(long budget)
    {
        Write(First, "# First\n\nTerritory: src/**\n\n- [x] [[a]] One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {after b; gate} Land.\n");
        _repo.Commit("A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, First, budget, ["src/**"], TimeProvider.System);
        var head = _repo.Head();
        TaskLog("task-a",
            new TaskStarted { TaskId = "task-a", WorkflowId = "small", BaseCommit = head, TaskBranch = "salon/task-a", Description = "A.", Models = SimulatedTestRepo.DefaultConfig.Models, Address = "TST-TK-1" },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 10, OutputTokens = 1 });
        Append(First, new TaskDispatched { TaskId = "task-a", Address = "TST-TK-1", Steps = ["a"] });
        Append(First, new TaskMerged { TaskId = "task-a", Commit = head });
    }

    /// <summary>The record of a merged task a Specialist delegated, as far as a landing reads it.</summary>
    private void TaskOfASpecialist(string specialist, string from, string made)
    {
        var workflow = Templates.Load("direct");
        var author = workflow.Steps.First(step => step.Kind == StepKind.Author);
        _repo.Write("docs/salon/tasks/delegated/workflow.json", SalonJson.Serialize(workflow));
        TaskLog("delegated",
            new TaskStarted
            {
                TaskId = "delegated",
                WorkflowId = workflow.Id,
                BaseCommit = from,
                TaskBranch = "salon/delegated",
                Description = "Delegated.",
                Models = SimulatedTestRepo.DefaultConfig.Models,
                Address = "TST-TK-1",
                Specialist = specialist,
                WorkflowGrantName = "direct",
            },
            new StepStarted { StepId = author.Id, Attempt = 1, BaseCommit = from, Model = "model-b" },
            new StepFinished { StepId = author.Id, Attempt = 1, Succeeded = true, Commit = made },
            new TaskFinished { Outcome = TaskOutcome.Approved },
            new Merged { Into = First.Branch, Commit = made });
    }

    private void TaskLog(string id, params TaskEvent[] events) => _repo.Write(
        $"docs/salon/tasks/{id}/events.jsonl",
        string.Concat(events.Select((e, n) => SalonJson.SerializeEvent(e with { Seq = n + 1, At = DateTimeOffset.UtcNow }) + "\n")));

    /// <summary>How often the scheduler folded a plan's log and read a plan, in a quiet round and in one after main moved.</summary>
    private static async Task<((int Folds, int Readings) Quiet, (int Folds, int Readings) Moved)> CountedOverEndedPlansAsync(int ended)
    {
        using var repo = LargeWorld.OnSimulated();
        var work = LargeWorld.AddEnded(
            repo.Root, (path, text) => repo.Write(path, text), message => repo.Commit(message), () => repo.Head(),
            SimulatedTestRepo.DefaultConfig.Models, tasks: ended, plans: ended);
        foreach (var branch in work.Branches)
        {
            repo.CreateBranchAt(branch, work.Commit);
        }

        repo.Commit("Ended plans are finished");
        using var data = new DataFolder();
        PlanScheduler? scheduler = null;
        var runner = Runner(repo, data.Path, new NotingCommands(), made => scheduler = made,
            of => TestEngine.OwnerNews(data.Path, of.Key, of.Path, repo.Source));
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        await runner.Checks;
        Assert.True(scheduler!.Folds > ended);

        async Task<(int, int)> RoundAsync()
        {
            var (folds, readings) = (scheduler.Folds, scheduler.Readings);
            await runner.RunOnceAsync();
            await runner.Checks;
            return (scheduler.Folds - folds, scheduler.Readings - readings);
        }

        var quiet = await RoundAsync();
        repo.Write("src/more.txt", "more\n");
        repo.Commit("Main moves");
        return (quiet, await RoundAsync());
    }

    /// <summary>The steps the scheduler would have started now.</summary>
    private IEnumerable<string> Next() => [.. _scheduler!.Next(TimeProvider.System.GetUtcNow()).Select(step => step.Step)];

    private static string DocumentOf(Address plan) => $"docs/salon/plans/{plan}-a.md";

    private void Write(Address plan, string text) => _repo.Write(DocumentOf(plan), text);

    private void Approve(Address plan) => PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1_000_000, ["src/**"], TimeProvider.System);

    private void Append(Address plan, PlanEvent e) => new PlanLog(_repo.Root, plan).Append(TimeProvider.System, _ => e);

    /// <param name="owned">Whether the runner has the repository's owners, whose spending limit the scheduler then counts with.</param>
    private PlanRunner Runner(bool owned = false) => Runner(
        _repo, _data.Path, _commands, made => _scheduler = made,
        owned ? of => TestEngine.OwnerNews(_data.Path, of.Key, of.Path, _repo.Source) : null);

    private static PlanRunner Runner(
        SimulatedTestRepo repo, string data, NotingCommands commands, Action<PlanScheduler> scheduling, Func<ListedRepository, OwnerNews?>? owners)
    {
        var listed = new RepositoryList(data, repo.Source).Add(repo.Root);
        return new PlanRunner(
            new FixedRepositories(listed),
            commands,
            TestEngine.Of<PlanSchedulerFactory>(repo.Source),
            TestEngine.Of<RetryWaitsFactory>(repo.Source),
            TestEngine.Of<LimitResetsFactory>(repo.Source),
            TestEngine.Of<StalledTasksFactory>(repo.Source),
            TestEngine.Of<SpendingLimitFactory>(repo.Source),
            TestEngine.Of<PauseChecksFactory>(repo.Source),
            TimeProvider.System,
            resources: null,
            data,
            owners: owners)
        {
            Gone = _ => false,
            Scheduling = scheduler =>
            {
                scheduler.AnswerChecks();
                scheduling(scheduler);
            },
        };
    }

    /// <summary>Does what it is asked to, and notes the steps.</summary>
    private sealed class NotingCommands : IPlanCommands
    {
        public List<string> Started { get; } = [];

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step)
        {
            Started.Add(step.Step);
            return Task.FromResult(new CommandOutcome(true, ""));
        }

        public Task<CommandOutcome> StartWaitingProposalAsync(string repository, string proposalId) =>
            Task.FromResult(new CommandOutcome(true, ""));
    }
}
