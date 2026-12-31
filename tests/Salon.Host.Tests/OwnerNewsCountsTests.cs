using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl.Simulated;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>The owners' news reads each plan once, and nothing it keeps hides what changed.</summary>
public sealed class OwnerNewsCountsTests : IDisposable
{
    private const string Specialist = "migration";

    private const string Open = "# First\n\nTerritory: src/**\n\n- [ ] [[a]] {human} Look.\n- [ ] [[b]] {after a; gate} Land.\n";

    private const string Landed = "# First\n\nTerritory: src/**\n\n- [x] [[a]] One.\n- [ ] [[c]] {human} Look.\n- [ ] [[d]] {after c} More.\n- [x] [[b]] {after a; gate} Land.\n";

    private static readonly Address First = new("TST", "PL", 1);

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["given"] = new() { Paths = ["src/**"] } },
    });

    private readonly DataFolder _data = new();
    private readonly AnsweringCommands _commands = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    [Fact]
    public void A_quiet_round_costs_the_owners_news_the_same_with_few_and_many_ended_plans()
    {
        var few = CountedOverEndedPlans(ended: 3);
        var many = CountedOverEndedPlans(ended: 12);

        Assert.Equal(0, few.Folds);
        Assert.NotEqual(0, few.Looks);
        Assert.NotEmpty(few.Calls);
        Assert.Equal(few, many);
    }

    [Fact]
    public async Task What_another_process_appends_to_an_ended_plans_log_is_told_once_also_after_a_restart()
    {
        AnEndedPlan();
        var runner = Runner();
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        Assert.Empty(Heard);

        Append(new ChangeAsked { Request = 1, Specialist = Specialist, Words = "Add the index." });
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        Assert.Contains("Request 1", Assert.Single(Heard));

        await Runner().RunOnceAsync();
        Assert.Single(Heard);

        // Appended while no server runs.
        Append(new ChangeAsked { Request = 2, Specialist = Specialist, Words = "And the glossary." });
        Append(new RequestDeclined { Request = 2, Why = "No." });
        runner = Runner();
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        Assert.Equal(2, Heard.Length);
    }

    [Fact]
    public async Task An_outcome_that_another_process_told_is_not_told_again()
    {
        AnEndedPlan();
        var runner = Runner();
        Append(new ChangeAsked { Request = 1, Specialist = Specialist, Words = "Add the index." });
        await runner.RunOnceAsync();
        // The conversation is now as the runner has it kept.
        await runner.RunOnceAsync();

        Append(new ChangeAsked { Request = 2, Specialist = Specialist, Words = "And the glossary." });
        Append(new RequestDeclined { Request = 2, Why = "No." });
        News().Pass();
        Assert.Equal(2, Heard.Length);
        await runner.RunOnceAsync();

        Assert.Equal(2, Heard.Length);
    }

    [Fact]
    public async Task An_owner_that_fell_silent_leaves_no_answer_coming_though_no_plan_log_moved()
    {
        Write(Open);
        _repo.Commit("A plan");
        Approve();
        Append(new ChangeAsked { Request = 1, Specialist = Specialist, Words = "Add the index." });
        var runner = Runner();
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        Assert.Empty(Heard);
        var events = new PlanLog(_repo.Root, First).Read().Count;

        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var paused = PauseNode.Owner(First.ToString());
        new PauseFile(_data.Path).Pause(repository, paused);
        News().Refused(First, "The owner could not be given a turn: no salon");
        await runner.RunOnceAsync();
        Assert.Empty(Heard);
        Assert.Equal(events, new PlanLog(_repo.Root, First).Read().Count);

        new PauseFile(_data.Path).Resume(repository, paused);
        await runner.RunOnceAsync();

        Assert.Contains("no answer is coming. The plan's owner", Assert.Single(Heard));
    }

    [Fact]
    public async Task A_plans_branch_moved_by_git_is_judged_at_its_new_tip()
    {
        AnEndedPlan();
        var runner = Runner();
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();

        // Step d is ready, and a later gate that has not landed gives the plan its owner again, who is to brief it.
        Write(Landed.Replace("- [ ] [[c]]", "- [x] [[c]]", StringComparison.Ordinal) + "- [ ] [[e]] {after d; gate} Land the rest.\n");
        _repo.Commit("Step c, by hand, and one more gate");
        _repo.MoveBranch(First.Branch, _repo.Head());
        await runner.RunOnceAsync();

        Assert.Empty(_commands.Started);
        Assert.Contains(Said(OwnerRoom.Folder(_data.Path, Key, First)), line => line.Contains("TST-PL-1d is ready", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false, "mended")]
    [InlineData(true, "mended")]
    // Its mend merged after the person gave the step up, so no record of the mend is owed.
    [InlineData(false, "dropped")]
    // It waits on the Desk, whose conversation has not moved.
    [InlineData(false, "standing")]
    public void A_failed_step_costs_a_quiet_round_no_reading_and_no_append(bool landed, string failure)
    {
        if (landed)
        {
            AnEndedPlan();
        }
        else
        {
            Write(Open);
            _repo.Commit("A plan");
            Approve();
        }

        var step = landed ? "c" : "a";
        var news = News();
        news.Pass();
        news.Pass();
        var without = QuietRound(news);

        Append(new StepFailed { Step = step, Note = "It broke." });
        if (failure != "standing")
        {
            AMergedMend(step);
        }

        if (failure == "dropped")
        {
            Append(new StepDropped { Step = step, Branch = First.Branch, From = _repo.Head(), Commit = _repo.Head() });
        }

        news.Pass();
        news.Pass();

        Assert.False(without.Appended);
        Assert.Equal(without, QuietRound(news));
        Assert.Equal(failure == "mended" ? 1 : 0, new PlanLog(_repo.Root, First).State().StepMends.Count);
    }

    /// <summary>The conversations a round of the news reads, and whether it opens the plan's log for append, which makes its lock file.</summary>
    private (int Reads, bool Appended) QuietRound(OwnerNews news)
    {
        var held = Path.Combine(new PlanLog(_repo.Root, First).Directory, PlanLog.LockFile);
        File.Delete(held);
        var reads = news.ConversationReads;
        news.Pass();
        return (news.ConversationReads - reads, File.Exists(held));
    }

    /// <summary>A task the Desk proposed to mend the step's failure, merged into the branch the plan lands into.</summary>
    private void AMergedMend(string step)
    {
        var state = new PlanLog(_repo.Root, First).State();
        var desk = new ConversationSettings(DeskRoom.Folder(_data.Path, Key), _repo.Root, "", "");
        var host = TestEngine.Conversations();
        host.Record(desk, new TaskProposed
        {
            Id = "TST-PR-1", Name = "Mend", Description = "Mend it.", Workflow = "direct",
            Mends = new MendedFailure($"{First}{step}", state.Failures[^1].Seq),
        });
        host.Record(desk, new ProposalDecided { Id = "TST-PR-1", Approved = true, TaskId = "m" });
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "m", WorkflowId = "direct", BaseCommit = _repo.Head(), TaskBranch = "salon/m", Description = "Mend it.", Models = SimulatedTestRepo.DefaultConfig.Models },
            new Merged { Into = state.Into!, Commit = _repo.Head() },
        ];
        _repo.Write("docs/salon/tasks/m/events.jsonl",
            string.Concat(events.Select((e, n) => SalonJson.SerializeEvent(e with { Seq = n + 1, At = DateTimeOffset.UtcNow }) + "\n")));
    }

    /// <summary>What the owners' news alone folds, looks at, reads and asks git in a round once nothing is left to tell.</summary>
    private static (int Folds, long Looks, int Reads, string Calls) CountedOverEndedPlans(int ended)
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

        // Two plans in three have an outcome to tell, to one of two Specialists.
        foreach (var (plan, i) in work.Plans.Select((plan, i) => (plan, i)).Where(p => p.i % 3 != 0))
        {
            var log = new PlanLog(repo.Root, plan);
            log.Append(TimeProvider.System, _ => new ChangeAsked { Request = 1, Specialist = i % 2 == 0 ? "docs" : Specialist, Words = "Add it." });
            log.Append(TimeProvider.System, _ => new RequestDeclined { Request = 1, Why = "No." });
        }

        using var data = new DataFolder();
        var calls = new Dictionary<string, int>();
        var source = CountingSource.Over(repo.Source, calls);
        var news = TestEngine.OwnerNews(data.Path, "large", repo.Root, source);
        var reader = TestEngine.Of<ReadingRepositoryFactory>(source).Reader();
        var states = new PlanStates();
        news.ReadsInRounds(reader, states);

        // What a server's round asks of the news.
        void Round()
        {
            reader.Forget();
            news.ShowGates();
            news.StoppedThoughRaised();
            news.Asks();
            news.DeskAsks();
            news.Due();
            news.Pass();
            news.SpecialistTurnsDue();
        }

        Round();
        Round();
        Assert.True(states.Folds > ended);
        var (folds, looks, reads) = (states.Folds, ConversationLogs.Looks(data.Path), news.ConversationReads);
        calls.Clear();
        Round();

        return (states.Folds - folds, ConversationLogs.Looks(data.Path) - looks, news.ConversationReads - reads, string.Join(", ", calls.OrderBy(call => call.Key, StringComparer.Ordinal).Where(call => !call.Key.Contains(' '))));
    }

    /// <summary>A plan that has landed its last gate, with steps still in its document.</summary>
    private void AnEndedPlan()
    {
        Write(Landed);
        _repo.Commit("A plan");
        Approve();
        _repo.MoveBranch(First.Branch, _repo.Head());
        Append(new LandingMerged { Gate = "b", Commit = _repo.Head(), From = _repo.Head() });
    }

    private string Key => new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root).Key;

    /// <summary>What salon has said in the Specialist's conversation.</summary>
    private string[] Heard => Said(SpecialistRoom.Folder(_data.Path, Key, Specialist));

    private static string[] Said(string conversation) =>
        [.. ConversationHost.Read(conversation).Lines.Where(line => line.From == ConversationState.Salon).Select(line => line.Text)];

    /// <summary>News of another process.</summary>
    private OwnerNews News() => TestEngine.OwnerNews(_data.Path, Key, _repo.Root, _repo.Source);

    private void Write(string text) => _repo.Write($"docs/salon/plans/{First}-a.md", text);

    private void Approve() => PlanApprovals.Approve(_repo.Root, _repo.Source, First, 1_000_000, ["src/**"], TimeProvider.System);

    private void Append(PlanEvent e) => new PlanLog(_repo.Root, First).Append(TimeProvider.System, _ => e);

    private PlanRunner Runner() => new(
        new FixedRepositories(new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root)),
        _commands,
        TestEngine.Of<PlanSchedulerFactory>(_repo.Source),
        TestEngine.Of<RetryWaitsFactory>(_repo.Source),
        TestEngine.Of<LimitResetsFactory>(_repo.Source),
        TestEngine.Of<StalledTasksFactory>(_repo.Source),
        TestEngine.Of<SpendingLimitFactory>(_repo.Source),
        TestEngine.Of<PauseChecksFactory>(_repo.Source),
        TimeProvider.System,
        resources: null,
        _data.Path,
        owners: of => TestEngine.OwnerNews(_data.Path, of.Key, of.Path, _repo.Source))
    {
        Gone = _ => false,
        Scheduling = scheduler => scheduler.AnswerChecks(),
    };

    /// <summary>Does what it is asked to, and notes the steps. An owner asked to take a turn has not taken it yet.</summary>
    private sealed class AnsweringCommands : IPlanCommands
    {
        public List<string> Started { get; } = [];

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step)
        {
            Started.Add(step.Step);
            return Task.FromResult(new CommandOutcome(true, ""));
        }

        public Task<CommandOutcome> OwnerTurnAsync(string repository, Address plan) => Task.FromResult(new CommandOutcome(true, ""));
    }
}
