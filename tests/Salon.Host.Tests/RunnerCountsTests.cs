using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>A plan round asks git once for what it reads, and nothing it keeps hides what changed.</summary>
public sealed class RunnerCountsTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-first.md";

    // Step a is the person's, so nothing is started, and nothing acted on, until it is ticked.
    private const string Text = "# First\n\nTerritory: src/**\n\n- [ ] [[a]] {human} One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {after b; gate} Land.\n";

    private static readonly Address First = new("TST", "PL", 1);
    private static readonly Address Second = new("TST", "PL", 2);

    private readonly SimulatedTestRepo _repo = new();
    private readonly DataFolder _data = new();
    private readonly NotingCommands _commands = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    [Fact]
    public async Task A_quiet_round_asks_git_no_more_for_many_ended_plans_than_for_few()
    {
        var few = await AskedByAQuietRoundAsync(ended: 3);
        var many = await AskedByAQuietRoundAsync(ended: 12);

        Assert.Equal(few, many);
        Assert.Contains($"{nameof(IRepository.BranchTips)} 1", many);
    }

    [Fact]
    public async Task A_branch_moved_by_hand_is_seen_by_the_next_round()
    {
        Approved(First, Text);
        var runner = Runner(_repo.Source);

        await runner.RunOnceAsync();
        TickStepA();
        await runner.RunOnceAsync();

        Assert.Equal(["TST-PL-1b"], _commands.Started);
    }

    [Fact]
    public async Task A_plan_read_after_a_landing_in_the_same_round_takes_in_what_landed()
    {
        _repo.Write(Document, "# First\n\nTerritory: src/**\n\n- [ ] [[a]] {gate} Land.\n");
        _repo.Write($"docs/salon/plans/{Second}-second.md", "# Second\n\nTerritory: src/**\n\n- [ ] [[a]] {after TST-PL-1a} One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("Two plans");
        Approve(First);
        Approve(Second);
        ApproveLanding(First, "a");
        var runner = Runner(_repo.Source);

        await runner.RunOnceAsync();
        await runner.Checks;

        var landed = Assert.Single(new PlanLog(_repo.Root, First).Read().OfType<LandingMerged>());
        var took = Assert.Single(new PlanLog(_repo.Root, Second).Read().OfType<BranchTookIn>());
        Assert.True(_repo.Source.Open(_repo.Root, new("test", "test@localhost")).IsAncestor(landed.Commit, took.From));
    }

    [Fact]
    public async Task A_landing_judges_a_branch_moved_after_the_round_read_its_tips()
    {
        Approved(First, "# First\n\nTerritory: src/**\n\n- [ ] [[a]] {gate} Land.\n");
        ApproveLanding(First, "a");
        var main = "";
        var runner = Runner(new MovedOnceRead(_repo.Source, () =>
        {
            _repo.Write("src/by-hand.txt", "x\n");
            _repo.Commit("By hand");
            main = _repo.Head();
            _repo.MoveBranch(First.Branch, main);
        }));

        await runner.RunOnceAsync();

        var events = new PlanLog(_repo.Root, First).Read();
        Assert.Contains(main, Assert.Single(events.OfType<LandingWithdrawn>()).Reason);
        Assert.Empty(events.OfType<LandingMerged>());
        Assert.Equal(main, _repo.Head());
    }

    [Fact]
    public async Task After_an_act_the_round_reads_the_branches_again_and_lists_the_tasks_again()
    {
        Approved(First, Text);
        LargeWorld.AddEnded(
            _repo.Root, (path, text) => _repo.Write(path, text), message => _repo.Commit(message), () => _repo.Head(),
            SimulatedTestRepo.DefaultConfig.Models, tasks: 1, plans: 0);
        _repo.Commit("A merged task");
        _repo.MoveBranch(First.Branch, _repo.Head());
        // Asked in this order: the first wait reads the plan's branch, and the second is over, so its task is started.
        Waiting("TST-PR-1", "TST-PL-1c");
        Waiting("TST-PR-2", "TST-TK-101");
        _commands.StartingAProposal = TickStepA;
        var runner = Runner(_repo.Source);
        var tasks = Driver.TasksDirectory(_repo.Root);
        // Far enough back that a listing of the folder may be kept.
        Directory.SetLastWriteTimeUtc(tasks, DateTime.UtcNow.AddMinutes(-10));
        var listed = TaskListing.Listings(tasks);

        await runner.RunOnceAsync();

        Assert.Equal(["TST-PL-1b"], _commands.Started);
        // Once for the waits, and once more after the act, which may have made a task.
        Assert.Equal(2, TaskListing.Listings(tasks) - listed);
    }

    [Fact]
    public async Task A_line_added_to_a_task_s_log_is_read_once_for_waits_limit_resets_and_fork_holds_together()
    {
        var clock = TimeProvider.System;
        // Stopped at the limit with no reset named, so that the rounds ask about it and leave it.
        await _repo.Driver(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing with { Limit = new FakeLimit() })), clock)
            .StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "t" });
        var folder = Path.Combine(_repo.TasksDirectory, "t");
        var runner = Runner(_repo.Source);
        await runner.RunOnceAsync();
        var before = EventStore.LogsOpened(folder);
        await runner.RunOnceAsync();
        var quiet = EventStore.LogsOpened(folder) - before;

        new EventStore(Path.Combine(folder, "events.jsonl"))
            .Append(new ProviderLimitResumed { Seq = _repo.Events("t")[^1].Seq + 1, At = clock.GetUtcNow() });
        before = EventStore.LogsOpened(folder);
        await runner.RunOnceAsync();

        // What else a round opens the log for, it opens it for in the quiet round too.
        Assert.Equal(1, EventStore.LogsOpened(folder) - before - quiet);
    }

    /// <summary>Every call to git a round makes once the first rounds have done what there is to do, by name and number.</summary>
    private static async Task<string> AskedByAQuietRoundAsync(int ended)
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
        var calls = new Dictionary<string, int>();
        var runner = Runner(repo, data.Path, CountingSource.Over(repo.Source, calls), new NotingCommands(),
            owners: of => TestEngine.OwnerNews(data.Path, of.Key, of.Path, repo.Source));
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        await runner.Checks;
        calls.Clear();

        await runner.RunOnceAsync();

        // A name with a space is one of the counts by argument, and a property asks git nothing.
        return string.Join(", ", calls
            .Where(call => !call.Key.Contains(' ') && !call.Key.StartsWith("get_", StringComparison.Ordinal))
            .OrderBy(call => call.Key, StringComparer.Ordinal)
            .Select(call => $"{call.Key} {call.Value}"));
    }

    private PlanRunner Runner(ISourceControl source) => Runner(_repo, _data.Path, source, _commands);

    private static PlanRunner Runner(
        SimulatedTestRepo repo, string data, ISourceControl source, NotingCommands commands, Func<ListedRepository, OwnerNews?>? owners = null)
    {
        var listed = new RepositoryList(data, repo.Source).Add(repo.Root);
        return new PlanRunner(
            new FixedRepositories(listed),
            commands,
            TestEngine.Of<PlanSchedulerFactory>(source),
            TestEngine.Of<RetryWaitsFactory>(source),
            TestEngine.Of<LimitResetsFactory>(source),
            TestEngine.Of<StalledTasksFactory>(source),
            TestEngine.Of<SpendingLimitFactory>(source),
            TestEngine.Of<PauseChecksFactory>(source),
            TimeProvider.System,
            resources: null,
            data,
            owners: owners)
        {
            Gone = _ => false,
            Scheduling = scheduler => scheduler.AnswerChecks(),
        };
    }

    private void Approved(Address plan, string text)
    {
        _repo.Write(Document, text);
        _repo.Commit("A plan");
        Approve(plan);
    }

    private void Approve(Address plan) => PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1_000_000, ["src/**"], TimeProvider.System);

    /// <summary>The gate passed its checks and the person approved it, and the merge is left to the server.</summary>
    private void ApproveLanding(Address plan, string gate)
    {
        var log = new PlanLog(_repo.Root, plan);
        var commit = _repo.Head();
        log.Append(TimeProvider.System, _ => new LandingChecked { Gate = gate, Commit = commit });
        log.Append(TimeProvider.System, _ => new LandingApproved { Gate = gate, Commit = commit, By = "person" });
    }

    /// <summary>Ticks step a on the first plan's branch, as a person does with git.</summary>
    private void TickStepA()
    {
        _repo.Write(Document, Text.Replace("- [ ] [[a]]", "- [x] [[a]]", StringComparison.Ordinal));
        _repo.Commit("Step a, by hand");
        _repo.MoveBranch(First.Branch, _repo.Head());
    }

    /// <summary>A proposal the person approved, whose task waits on <paramref name="awaited"/>.</summary>
    private void Waiting(string proposal, string awaited)
    {
        var folder = DeskRoom.Folder(_data.Path, new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root).Key);
        Directory.CreateDirectory(folder);
        var desk = new ConversationSettings(folder, _repo.Root, "model", "");
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Record(desk, new TaskProposed { Id = proposal, Name = "n", Description = "d", Workflow = "reviewed", After = [awaited] });
        host.Record(desk, new ProposalDecided { Id = proposal, Approved = true, Waiting = true });
    }

    /// <summary>Does what it is asked to, and notes the steps.</summary>
    private sealed class NotingCommands : IPlanCommands
    {
        public List<string> Started { get; } = [];

        public Action? StartingAProposal { get; set; }

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step)
        {
            Started.Add(step.Step);
            return Task.FromResult(new CommandOutcome(true, ""));
        }

        public Task<CommandOutcome> StartWaitingProposalAsync(string repository, string proposalId)
        {
            StartingAProposal?.Invoke();
            return Task.FromResult(new CommandOutcome(true, ""));
        }
    }

    /// <summary>Does <paramref name="then"/> once, as soon as the branches and their tips have been answered.</summary>
    private sealed class MovedOnceRead(ISourceControl inner, Action then) : ISourceControl
    {
        private bool _done;

        public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;

        public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

        public IRepository Open(string folder, Signature author) => Stand.Over(inner.Open(folder, author), (method, _, call) =>
        {
            var answer = call();
            if (method.Name == nameof(IRepository.BranchTips) && !_done)
            {
                _done = true;
                then();
            }

            return answer;
        });
    }
}
