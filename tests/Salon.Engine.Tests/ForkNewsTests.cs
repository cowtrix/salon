using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>What the server's round tells a Desk about the work its open forks are about, and the turn that gives.</summary>
public sealed class ForkNewsTests : IDisposable
{
    private const string Key = "atlas";
    private const string Options = """[{"label":"one","leadsTo":"x","costToUndo":"none"},{"label":"two","leadsTo":"y","costToUndo":"none"}]""";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly NoteDesk _desk = new();
    private readonly TempFolder _sessions = new();
    private readonly Turns _commands;

    public ForkNewsTests() => _commands = new Turns(this);

    public void Dispose()
    {
        _desk.Dispose();
        _sessions.Dispose();
    }

    private ConversationState State => ConversationHost.Read(_desk.Folder);

    private string[] News => [.. State.Lines.Where(l => l.From == ConversationState.Salon && l.Text.Contains("open fork", StringComparison.Ordinal)).Select(l => l.Text)];

    private PlanRunner Runner() => TestEngine.Runner(
        new FixedRepositories(new ListedRepository(Key, _desk.Repo.Root)), _commands, _desk.Repo.Source,
        owners: _ => TestEngine.OwnerNews(_desk.Data, Key, _desk.Repo.Root, _desk.Repo.Source), dataFolder: _desk.Data);

    private Task<ToolCallResult> Choose(string about, string blocks = "the release") =>
        _desk.Result(Questions.Choose, "Which?", Options, "", "", "", "", about, "", blocks);

    private async Task<string> Put(string about, string blocks = "the release")
    {
        var put = await Choose(about, blocks);
        Assert.False(put.Refused, put.Text);
        return State.Forks[^1].Put.Id;
    }

    private async Task StartAtGate()
    {
        var gated = await _desk.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });
        Assert.Equal(TaskOutcome.AwaitingGate, gated.Outcome);
    }

    private void Merge()
    {
        var store = new EventStore(Path.Combine(_desk.Repo.TasksDirectory, "t", "events.jsonl"));
        foreach (var e in new TaskEvent[] { new Merged { Into = "main", Commit = "c" }, new TaskFinished { Outcome = TaskOutcome.Approved } })
        {
            store.Append(e with { Seq = store.ReadAll()[^1].Seq + 1 });
        }
    }

    [Fact]
    public async Task A_desk_is_told_once_that_its_fork_s_task_merged_takes_one_turn_and_neither_comes_before()
    {
        await StartAtGate();
        var fork = await Put("TST-TK-1");
        var runner = Runner();

        await runner.RunOnceAsync();

        Assert.Empty(News);
        Assert.Equal(0, _commands.Given);

        Merge();
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        await Runner().RunOnceAsync();

        var line = Assert.Single(News);
        Assert.Contains(fork, line, StringComparison.Ordinal);
        Assert.Contains("TST-TK-1 was merged.", line, StringComparison.Ordinal);
        Assert.Equal(1, _commands.Given);
        Assert.True(Assert.Single(State.Forks).Open);
        // The person is not told the Desk left them no way to act: the fork still waits on them.
        Assert.Null(State.ActGap);
        Assert.DoesNotContain(_desk.Log, e => e is ActNudged);
    }

    [Fact]
    public async Task News_of_advice_gives_no_turn()
    {
        await StartAtGate();
        await Put("TST-TK-1", blocks: "");
        Merge();

        await Runner().RunOnceAsync();

        Assert.Single(News);
        Assert.Equal(0, _commands.Given);
    }

    private void ApprovePlan()
    {
        var document = $"docs/salon/plans/{One}-a-plan.md";
        _desk.Repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _desk.Repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_desk.Repo.Root, _desk.Repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
    }

    [Fact]
    public async Task A_fork_about_a_whole_plan_is_told_nothing_while_it_runs_and_once_that_it_landed()
    {
        ApprovePlan();
        var fork = await Put(One.ToString());
        var forks = TestEngine.Of<ProposalWaitsFactory>(_desk.Repo.Source).Forks(_desk.Data, Key, _desk.Repo.Root, _desk.Repo.Source, TimeProvider.System, TestEngine.TaskStates(_desk.Repo.Root, _desk.Repo.Source));

        Assert.Equal(0, forks.Tell());
        SquashedLanding.Of(_desk.Repo, One, "b");

        Assert.Equal(1, forks.Tell() + forks.Tell());
        var line = Assert.Single(News);
        Assert.Contains(fork, line, StringComparison.Ordinal);
        Assert.Contains($"{One} has landed.", line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_paused_desk_takes_the_turn_for_the_news_only_once_resumed()
    {
        await StartAtGate();
        await Put("TST-TK-1");
        var pauses = new PauseFile(_desk.Data);
        var repository = _desk.Repo.Source.Open(_desk.Repo.Root, new("test", "test@localhost"));
        pauses.Pause(repository, PauseNode.Desk);
        Merge();

        await Runner().RunOnceAsync();

        Assert.Single(News);
        Assert.Equal(0, _commands.Given);

        pauses.Resume(repository, PauseNode.Desk);
        await Runner().RunOnceAsync();

        Assert.Single(News);
        Assert.Equal(1, _commands.Given);
    }

    [Fact]
    public async Task The_news_of_several_forks_and_plans_in_one_round_gives_one_turn_and_a_withdrawn_fork_is_told_nothing()
    {
        var plan = One.ToString();
        ApprovePlan();
        await StartAtGate();
        var whole = await Put(plan);
        var both = await Put($"{plan}a, TST-TK-1");
        var withdrawn = await Put("TST-TK-1");
        Assert.False((await _desk.Result(SpecialistAgent.Withdraw, withdrawn, "Not needed.")).Refused);

        Merge();
        new PlanLog(_desk.Repo.Root, One).Append(TimeProvider.System, _ => new PlanDeclined { By = "person", Commit = _desk.Repo.Head(), Tag = "declined" });
        await Runner().RunOnceAsync();

        Assert.Equal(3, News.Length);
        Assert.Contains(News, l => l.Contains(whole, StringComparison.Ordinal) && l.Contains($"{plan} was declined.", StringComparison.Ordinal));
        Assert.Equal(2, News.Count(l => l.Contains(both, StringComparison.Ordinal)));
        Assert.DoesNotContain(News, l => l.Contains(withdrawn, StringComparison.Ordinal));
        Assert.Equal(1, _commands.Given);
    }

    private async Task<string> Hold(string holds, string about = "", string blocks = "")
    {
        var put = await _desk.Result(Questions.Choose, "Which?", Options, "", "", "", "", about, holds, blocks);
        Assert.False(put.Refused, put.Text);
        return State.Forks[^1].Put.Id;
    }

    [Fact]
    public async Task Salon_closes_a_fork_only_once_everything_it_holds_has_ended_and_gives_no_turn_for_it()
    {
        ApprovePlan();
        await StartAtGate();
        await Hold($"TST-TK-1, {One}");
        Merge();

        await Runner().RunOnceAsync();

        Assert.True(Assert.Single(State.Forks).Open);

        new PlanLog(_desk.Repo.Root, One).Append(TimeProvider.System, _ => new PlanDeclined { By = "person", Commit = _desk.Repo.Head(), Tag = "declined" });
        await Runner().RunOnceAsync();
        await Runner().RunOnceAsync();

        var closed = Assert.Single(State.Forks).Withdrawal;
        Assert.Equal(ForkWithdrawn.Salon, closed?.By);
        Assert.Contains("TST-TK-1", closed?.Reason, StringComparison.Ordinal);
        Assert.Contains(One.ToString(), closed?.Reason, StringComparison.Ordinal);
        Assert.Equal(0, _commands.Given);
    }

    [Fact]
    public async Task A_fork_that_also_blocks_work_in_words_is_kept_and_told_once_that_its_held_work_ended()
    {
        await StartAtGate();
        await Hold("TST-TK-1", about: "TST-TK-1", blocks: "the release");
        Merge();

        await Runner().RunOnceAsync();
        await Runner().RunOnceAsync();

        Assert.True(Assert.Single(State.Forks).Open);
        Assert.Single(News);
        Assert.Equal(1, _commands.Given);
    }

    [Theory]
    [InlineData("the export", "is none")]
    [InlineData("TST-TK-9", "No task TST-TK-9 is found")]
    [InlineData("TST-PL-9", "No plan TST-PL-9 is found")]
    [InlineData("TST-PR-999", "No proposal TST-PR-999 is found")]
    public async Task A_fork_about_what_salon_cannot_find_is_refused_and_not_put(string about, string said)
    {
        var refused = await Choose(about);

        Assert.True(refused.Refused);
        Assert.Contains(said, refused.Text, StringComparison.Ordinal);
        Assert.False(Directory.Exists(_desk.Folder) && State.Forks.Count > 0);
    }

    /// <summary>Gives the Desk the turn asked for, as the server's own process would, and counts them.</summary>
    private sealed class Turns(ForkNewsTests world) : IPlanCommands
    {
        public int Given { get; private set; }

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Task.FromResult(new CommandOutcome(false, "not here"));

        public async Task<CommandOutcome> DeskTurnAsync(string repository)
        {
            Given++;
            var room = world._desk.Room;
            var host = TestEngine.Conversations(new FakeProvider(new FakeScript { Sessions = world._sessions.Path }));
            return new CommandOutcome(await host.RunTurnAsync(room.Settings, room.Tools(host), first: () => room.ReportTasks(host), wakes: room.EscalationDue), "");
        }
    }
}
