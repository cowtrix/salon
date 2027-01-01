using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>What the server does for an approved Desk proposal that waits on other work.</summary>
public sealed class WaitingProposalFollowTests : IDisposable
{
    private readonly SimulatedDesk _world = new();
    private readonly ListedRepository _listed;
    private Following _commands;

    public WaitingProposalFollowTests()
    {
        _world.Repo.ConfigureUserName("test");
        _listed = new RepositoryList(_world.Home, _world.Repo.Source).Add(_world.Repo.Root);
        _commands = new Following(new MachineCommands(new RepositoryList(_world.Home, _world.Repo.Source), null, _world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(_world.Repo.Source), TestEngine.Of<DeskRoomFactory>(_world.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(_world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source), "never-started", [], null, _world.Home, new PauseFile(_world.Home), TimeProvider.System));
    }

    public void Dispose() => _world.Dispose();

    private ConversationSettings Desk => new(_world.Folder, _world.Repo.Root, "model", "");

    private PlanRunner Server() => new(
        new FixedRepositories(_listed),
        _commands,
        TestEngine.Of<PlanSchedulerFactory>(_world.Repo.Source),
        TestEngine.Of<RetryWaitsFactory>(_world.Repo.Source),
        TestEngine.Of<LimitResetsFactory>(_world.Repo.Source),
        TestEngine.Of<StalledTasksFactory>(_world.Repo.Source),
        TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source),
        TestEngine.Of<PauseChecksFactory>(_world.Repo.Source),
        TimeProvider.System,
        resources: null,
        _world.Home)
    {
        Gone = _ => true,
    };

    /// <summary>Counts what the runner asks of the real commands, and forwards it.</summary>
    private sealed class Following(MachineCommands inner) : IPlanCommands
    {
        public MachineCommands Inner => inner;

        public List<string> Started { get; } = [];

        public List<string> Held { get; } = [];

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => inner.StartStepAsync(repository, step);

        /// <summary>What happens between the server's look and the start it asks for.</summary>
        public Action? Meanwhile { get; set; }

        public Task<CommandOutcome> StartWaitingProposalAsync(string repository, string proposalId)
        {
            Meanwhile?.Invoke();
            Started.Add(proposalId);
            return inner.StartWaitingProposalAsync(repository, proposalId);
        }

        public Task<CommandOutcome> HoldWaitingProposalAsync(string repository, string proposalId, string awaited, string why)
        {
            Held.Add(proposalId);
            return inner.HoldWaitingProposalAsync(repository, proposalId, awaited, why);
        }
    }

    /// <summary>TST-TK-1 is "other", which waits at its gate until it is decided; TST-PR-1 waits on it.</summary>
    private async Task<Driver> ProposeAndApproveWaitingAsync()
    {
        var driver = _world.Repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)));
        await driver.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "other" });
        Directory.CreateDirectory(_world.Folder);
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Record(Desk, new TaskProposed { Id = "TST-PR-1", Name = "n", Description = "d", Workflow = "reviewed", After = ["TST-TK-1"] });
        var approved = await _commands.Inner.AnswerAsync(WorldView.DeskNodeId(_world.Key), "TST-PR-1", Widgets.Approve, null);
        Assert.True(approved.Done, approved.Message);
        Assert.True(Assert.Single(_world.State.Proposals).Waiting);
        return driver;
    }

    private static void Hold(ConversationSettings agent, string fork, string proposal) =>
        new ConversationHost(provider: null, TimeProvider.System).Record(agent, new ForkPut
        {
            Id = fork,
            Fork = "Which way?",
            Options = [new ForkOption("a", "one", "x", "none"), new ForkOption("b", "two", "y", "none")],
            Holds = [proposal],
        });

    private static void Propose(ConversationSettings agent, string workflow = "reviewed")
    {
        Directory.CreateDirectory(agent.Directory);
        new ConversationHost(provider: null, TimeProvider.System).Record(agent, new TaskProposed { Id = "TST-PR-1", Name = "n", Description = "d", Workflow = workflow });
    }

    private void Answer(string fork) => Assert.True(ForkAnswers.Record(
        new ConversationHost(provider: null, TimeProvider.System), Desk, fork, "a", null, ConversationState.Human, desk: true).Done);

    private void EndTurnWell(int turn)
    {
        var log = new EventStore(Path.Combine(_world.Folder, ConversationHost.LogFile));
        var last = ConversationHost.Read(_world.Folder).LastSeq;
        log.Append(new TurnStarted { Turn = turn, SessionId = "s", UpTo = last, Seq = last + 1 });
        log.Append(new TurnFinished { Turn = turn, Succeeded = true, Seq = last + 2 });
    }

    [Fact]
    public async Task An_approved_proposal_that_two_forks_hold_starts_only_once_both_answers_have_been_acted_on()
    {
        Propose(Desk);
        Hold(Desk, "TST-PR-2", "TST-PR-1");
        Hold(Desk, "TST-PR-3", "TST-PR-1");
        var desk = WorldView.DeskNodeId(_world.Key);
        var server = Server();

        var approved = await _commands.Inner.AnswerAsync(desk, "TST-PR-1", Widgets.Approve, null);
        var now = await _commands.Inner.AnswerAsync(desk, "TST-PR-1", Widgets.StartNow, null);
        await server.RunOnceAsync();

        Assert.True(approved.Done, approved.Message);
        Assert.Contains("waits on TST-PR-2, TST-PR-3", approved.Message, StringComparison.Ordinal);
        Assert.False(now.Done);
        Assert.Contains("TST-PR-2", now.Message, StringComparison.Ordinal);
        Assert.True(Assert.Single(_world.State.Proposals).Waiting);
        Assert.Empty(_commands.Started);

        Answer("TST-PR-2");
        EndTurnWell(1);
        Answer("TST-PR-3");
        await server.RunOnceAsync();
        Assert.Empty(_commands.Started);

        EndTurnWell(2);
        await server.RunOnceAsync();
        Assert.Equal(["TST-PR-1"], _commands.Started);
    }

    [Fact]
    public async Task A_fork_put_just_before_the_start_refuses_it_and_the_start_is_asked_again_as_soon_as_the_fork_is_withdrawn()
    {
        Propose(Desk);
        Hold(Desk, "TST-PR-2", "TST-PR-1");
        var approved = await _commands.Inner.AnswerAsync(WorldView.DeskNodeId(_world.Key), "TST-PR-1", Widgets.Approve, null);
        Assert.True(approved.Done, approved.Message);
        Withdraw("TST-PR-2");
        var server = Server();

        _commands.Meanwhile = () => Hold(Desk, "TST-PR-3", "TST-PR-1");
        await server.RunOnceAsync();
        Assert.True(Assert.Single(_world.State.Proposals) is { Waiting: true, Claimed: false });

        _commands.Meanwhile = null;
        Withdraw("TST-PR-3");
        await server.RunOnceAsync();
        Assert.Equal(["TST-PR-1", "TST-PR-1"], _commands.Started);
    }

    private void Withdraw(string fork) =>
        new ConversationHost(provider: null, TimeProvider.System).Record(Desk, new ForkWithdrawn { Id = fork, Reason = "Not needed." });

    [Fact]
    public async Task A_Specialists_held_proposal_waits_when_approved_and_is_asked_to_start_once_the_fork_is_withdrawn()
    {
        var specialist = Specialist();
        Propose(specialist);
        Hold(specialist, "TST-PR-2", "TST-PR-1");
        var server = Server();

        var approved = await _commands.Inner.AnswerAsync(WorldView.SpecialistNodeId(_world.Key, "migration"), "TST-PR-1", Widgets.Approve, "Changed.");
        await server.RunOnceAsync();

        Assert.True(approved.Done, approved.Message);
        var proposal = Assert.Single(ConversationHost.Read(specialist.Directory).Proposals);
        Assert.True(proposal.Waiting);
        Assert.StartsWith("Changed.", proposal.Decided!.Description, StringComparison.Ordinal);
        Assert.Empty(_commands.Started);

        new ConversationHost(provider: null, TimeProvider.System).Record(specialist, new ForkWithdrawn { Id = "TST-PR-2", Reason = "Not needed." });
        await server.RunOnceAsync();
        Assert.Equal(["TST-PR-1"], _commands.Started);
    }

    private ConversationSettings Specialist() =>
        new(SpecialistRoom.Folder(_world.Home, _world.Key, "migration"), _world.Repo.Root, "model", "");

    /// <summary>
    /// A process test: the start of a Specialist's task hands over to the stand-in program, which the simulated
    /// repository cannot do inside the test, and what the task was asked for is read from what that was started with.
    /// </summary>
    [Fact]
    [Trait("Tier", "process")]
    public async Task A_Specialists_held_proposal_starts_as_the_person_approved_it_once_the_fork_is_withdrawn()
    {
        using var standIn = new StandIn();
        _commands = new Following(new MachineCommands(new RepositoryList(_world.Home, _world.Repo.Source), null, _world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(_world.Repo.Source), TestEngine.Of<DeskRoomFactory>(_world.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(_world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source), standIn.FileName, standIn.Leading, null, _world.Home, new PauseFile(_world.Home), TimeProvider.System));
        var specialist = Specialist();
        Propose(specialist, SpecialistAgent.PlanWorkflow);
        Hold(specialist, "TST-PR-2", "TST-PR-1");
        var approved = await _commands.Inner.AnswerAsync(WorldView.SpecialistNodeId(_world.Key, "migration"), "TST-PR-1", Widgets.Approve, "Changed.");
        Assert.True(approved.Done, approved.Message);
        Assert.Empty(standIn.Launches);

        new ConversationHost(provider: null, TimeProvider.System).Record(specialist, new ForkWithdrawn { Id = "TST-PR-2", Reason = "Not needed." });
        var server = Server();
        await server.RunOnceAsync();
        await server.RunOnceAsync();

        var launch = Assert.Single(standIn.Launches);
        var description = launch.Files[launch.After("--description-file")];
        Assert.StartsWith("Changed.", description, StringComparison.Ordinal);
        Assert.Contains($"{SpecialistAgent.PlanLine} migration", description, StringComparison.Ordinal);
        var state = ConversationHost.Read(specialist.Directory);
        Assert.False(Assert.Single(state.Proposals).Waiting);
        var told = Assert.Single(new EventStore(Path.Combine(specialist.Directory, ConversationHost.LogFile)).ReadAll().OfType<WaitingProposalStarted>()).TaskId;
        Assert.Empty(_world.Log.OfType<WaitingProposalStarted>());
        Assert.Contains(state.Lines, l => l.From == ConversationState.Human && l.Text.Contains($"It is task `{told}`", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_Specialists_held_proposal_does_not_start_with_rights_its_workflow_came_to_carry_while_it_waited()
    {
        const string name = "mine.json";
        var shown = Templates.Load("direct");
        void Save(Workflow flow) => _world.Repo.Write($"docs/salon/workflows/{name}", SalonJson.Serialize(flow));
        Save(shown);
        var specialist = Specialist();
        Directory.CreateDirectory(specialist.Directory);
        new ConversationHost(provider: null, TimeProvider.System).Record(specialist, new TaskProposed { Id = "TST-PR-1", Name = "n", Description = "d", Workflow = name, Named = shown });
        Hold(specialist, "TST-PR-2", "TST-PR-1");
        var approved = await _commands.Inner.AnswerAsync(WorldView.SpecialistNodeId(_world.Key, "migration"), "TST-PR-1", Widgets.Approve, null);
        Assert.True(approved.Done, approved.Message);

        Save(shown with { Steps = [.. shown.Steps.Select(s => s.Id == "implement" ? s with { Rights = [new StepRight { Name = Rights.Search }] } : s)] });
        new ConversationHost(provider: null, TimeProvider.System).Record(specialist, new ForkWithdrawn { Id = "TST-PR-2", Reason = "Not needed." });
        var started = await _commands.Inner.StartWaitingProposalAsync(_world.Key, "TST-PR-1");

        Assert.False(started.Done);
        Assert.Contains("changed since it was shown", started.Message, StringComparison.Ordinal);
        Assert.True(Assert.Single(ConversationHost.Read(specialist.Directory).Proposals) is { Waiting: true, Claimed: false });
    }

    [Fact]
    public async Task A_waiting_proposal_is_asked_to_start_once_when_the_task_it_awaits_has_merged_and_not_before()
    {
        var driver = await ProposeAndApproveWaitingAsync();
        var server = Server();

        await server.RunOnceAsync();
        Assert.Empty(_commands.Started);

        await driver.DecideAsync("other", approve: true);
        await server.RunOnceAsync();
        await server.RunOnceAsync();

        // The program that would start the task is not there, so the start fails and waits out its patience: one ask for two looks.
        Assert.Equal(["TST-PR-1"], _commands.Started);
        Assert.Empty(_commands.Held);
    }

    [Fact]
    public async Task A_proposal_whose_awaited_task_was_declined_is_held_once_the_Desk_is_told_and_nothing_starts()
    {
        var driver = await ProposeAndApproveWaitingAsync();
        await driver.DecideAsync("other", approve: false);
        var server = Server();

        await server.RunOnceAsync();
        await server.RunOnceAsync();

        Assert.Empty(_commands.Started);
        var proposal = Assert.Single(_world.State.Proposals);
        Assert.True(proposal.Held);
        Assert.True(proposal.Waiting);
        Assert.Single(_world.Log.OfType<ProposalHeld>());
        Assert.Contains(_world.State.Lines, l => l.Text.Contains("TST-PR-1", StringComparison.Ordinal) && l.Text.Contains("start it anyway", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_failed_start_releases_the_claim_and_is_not_tried_again_before_the_patience_has_passed()
    {
        var driver = await ProposeAndApproveWaitingAsync();
        await driver.DecideAsync("other", approve: true);
        var server = Server();

        // The program that would start the task is not there, so the start fails.
        await server.RunOnceAsync();
        await server.RunOnceAsync();

        Assert.Equal(["TST-PR-1"], _commands.Started);
        var proposal = Assert.Single(_world.State.Proposals);
        Assert.True(proposal.Waiting);
        Assert.False(proposal.Claimed);
        Assert.Empty(_world.Log.OfType<WaitingProposalStarted>());
    }

    [Fact]
    public async Task A_paused_Desk_does_not_stop_the_start_but_a_paused_repository_does()
    {
        var driver = await ProposeAndApproveWaitingAsync();
        await driver.DecideAsync("other", approve: true);
        var pauses = new PauseFile(_world.Home);
        var repository = _world.Repo.Source.Open(_world.Repo.Root, new("test", "test@localhost"));

        Assert.True(pauses.Pause(repository, PauseNode.Repository));
        await Server().RunOnceAsync();
        Assert.Empty(_commands.Started);

        Assert.True(pauses.Resume(repository, PauseNode.Repository));
        Assert.True(pauses.Pause(repository, PauseNode.Desk));
        await Server().RunOnceAsync();
        Assert.Equal(["TST-PR-1"], _commands.Started);
    }

    /// <summary>
    /// A process test: the start hands over to the stand-in program, which is the one thing the simulated repository
    /// cannot do inside the test, and the test then does what was asked in process.
    /// </summary>
    [Fact]
    [Trait("Tier", "process")]
    public async Task A_task_that_merges_starts_the_waiting_proposals_task_once_from_a_commit_that_holds_the_merge()
    {
        using var standIn = new StandIn();
        _commands = new Following(new MachineCommands(new RepositoryList(_world.Home, _world.Repo.Source), null, _world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(_world.Repo.Source), TestEngine.Of<DeskRoomFactory>(_world.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(_world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source), standIn.FileName, standIn.Leading, null, _world.Home, new PauseFile(_world.Home), TimeProvider.System));
        var driver = await ProposeAndApproveWaitingAsync();
        await driver.DecideAsync("other", approve: true);
        var server = Server();

        await server.RunOnceAsync();
        await server.RunOnceAsync();

        Assert.Single(standIn.Launches);
        var proposal = Assert.Single(_world.State.Proposals);
        Assert.False(proposal.Waiting);
        var (_, output) = await standIn.RunAsync(standIn.Launches[^1], _world.Home, _world.Repo.Source);
        var taskId = SimulatedLaunch.Driven(output);
        // The stand-in names the task it pretends to have started; the task the test then runs has its own id.
        var told = Assert.Single(_world.Log.OfType<WaitingProposalStarted>()).TaskId;
        Assert.Contains(_world.State.Lines, l => l.Text.Contains("started as task", StringComparison.Ordinal) && l.Text.Contains(told, StringComparison.Ordinal));
        var merged = new EventStore(Path.Combine(_world.Repo.TasksDirectory, "other", "events.jsonl")).ReadAll().OfType<Merged>().Single();
        var started = new EventStore(Path.Combine(_world.Repo.TasksDirectory, taskId, "events.jsonl")).ReadAll().OfType<TaskStarted>().Single();
        var repository = _world.Repo.Source.Open(_world.Repo.Root, new("test", "test@localhost"));
        Assert.True(repository.IsAncestor(merged.Commit, started.BaseCommit));
    }

    /// <summary>
    /// A process test: the start hands over to the stand-in program, as in the test above. The awaited task is still
    /// at its gate and its wait is held, and the person starts the proposal now.
    /// </summary>
    [Fact]
    [Trait("Tier", "process")]
    public async Task A_held_proposal_started_now_makes_its_task_and_records_that_it_started_anyway()
    {
        using var standIn = new StandIn();
        _commands = new Following(new MachineCommands(new RepositoryList(_world.Home, _world.Repo.Source), null, _world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(_world.Repo.Source), TestEngine.Of<DeskRoomFactory>(_world.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(_world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source), standIn.FileName, standIn.Leading, null, _world.Home, new PauseFile(_world.Home), TimeProvider.System));
        await ProposeAndApproveWaitingAsync();
        new ConversationHost(provider: null, TimeProvider.System).Record(Desk, new ProposalHeld { Id = "TST-PR-1", Awaited = "TST-TK-1", Why = "It was declined." });

        var outcome = await _commands.Inner.AnswerAsync(WorldView.DeskNodeId(_world.Key), "TST-PR-1", Widgets.StartNow, null);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Single(standIn.Launches);
        Assert.True(Assert.Single(_world.Log.OfType<WaitingProposalStarted>()).Anyway);
        Assert.False(Assert.Single(_world.State.Proposals).Waiting);
        Assert.Contains(_world.State.Lines, l => l.Text.Contains("started proposal TST-PR-1 now", StringComparison.Ordinal));
    }
}
