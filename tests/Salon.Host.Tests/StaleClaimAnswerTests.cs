using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>
/// The answers to a proposal whose claimer died after a task started for it: each settles the claim first, so that the task is recorded and no second is started.
/// The launcher is a stand-in that cannot start anything, so a second start would be refused and show.
/// </summary>
public sealed class StaleClaimAnswerTests : IDisposable
{
    private const string Id = "TST-PR-1";
    private const string Specialist = "writer";

    private readonly SimulatedDesk _world = new();

    public void Dispose() => _world.Dispose();

    private MachineCommands NeverStarting() =>
        new(new RepositoryList(_world.Home, _world.Repo.Source), null, _world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(_world.Repo.Source), TestEngine.Of<DeskRoomFactory>(_world.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(_world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source), "never-started", [], null, _world.Home, new PauseFile(_world.Home), TimeProvider.System);

    private Task<CommandOutcome> AnswerAsync(string option, string? nodeId = null) =>
        NeverStarting().AnswerAsync(nodeId ?? WorldView.DeskNodeId(_world.Key), Id, option, null);

    /// <summary>The proposal is claimed by a process that is gone, and the task "started" was made for it.</summary>
    private async Task ProposedWithStartedTaskAsync(bool waiting, string folder)
    {
        _world.Repo.ConfigureUserName("test");
        await _world.Repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)))
            .StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "started", Proposal = Id });
        _branchesAtStart = _world.Repo.SalonBranches();
        Assert.NotEmpty(_branchesAtStart);
        Directory.CreateDirectory(folder);
        var host = new ConversationHost(provider: null, TimeProvider.System);
        var settings = new ConversationSettings(folder, _world.Repo.Root, "model", "");
        host.Record(settings, new TaskProposed { Id = Id, Name = "n", Description = "d", Workflow = "reviewed" });
        if (waiting)
        {
            host.Record(settings, new ProposalDecided { Id = Id, Approved = true, Waiting = true });
        }

        host.Record(settings, new ProposalClaimed { Id = Id, Process = int.MaxValue });
    }

    private string[] _branchesAtStart = [];

    private void AssertNoSecondTask() =>
        Assert.Equal(_branchesAtStart, _world.Repo.SalonBranches());

    private void AssertWaitingProposalRecordedAsStarted()
    {
        Assert.Equal("started", Assert.Single(_world.Log.OfType<WaitingProposalStarted>()).TaskId);
        var proposal = Assert.Single(_world.State.Proposals);
        Assert.Equal(("started", false, false), (proposal.Decided!.TaskId, proposal.Waiting, proposal.Claimed));
        AssertNoSecondTask();
    }

    [Fact]
    public async Task Start_now_on_a_waiting_proposal_whose_claimer_died_after_its_task_started_records_that_task_and_starts_no_second()
    {
        await ProposedWithStartedTaskAsync(waiting: true, _world.Folder);

        var outcome = await AnswerAsync(Widgets.StartNow);

        Assert.False(outcome.Done);
        AssertWaitingProposalRecordedAsStarted();
    }

    [Fact]
    public async Task Drop_wait_on_a_waiting_proposal_whose_claimer_died_after_its_task_started_is_refused_as_started_not_dropped()
    {
        await ProposedWithStartedTaskAsync(waiting: true, _world.Folder);

        var outcome = await AnswerAsync(Widgets.DropWait);

        Assert.False(outcome.Done);
        Assert.Empty(_world.Log.OfType<ProposalDropped>());
        AssertWaitingProposalRecordedAsStarted();
    }

    [Fact]
    public async Task The_followers_start_of_a_waiting_proposal_whose_claimer_died_after_its_task_started_records_that_task_and_starts_no_second()
    {
        await ProposedWithStartedTaskAsync(waiting: true, _world.Folder);

        var outcome = await NeverStarting().StartWaitingProposalAsync(_world.Key, Id);

        Assert.False(outcome.Done);
        AssertWaitingProposalRecordedAsStarted();
    }

    [Fact]
    public async Task Approving_an_open_desk_proposal_whose_claimer_died_after_its_task_started_records_that_task_and_starts_no_second()
    {
        await ProposedWithStartedTaskAsync(waiting: false, _world.Folder);

        await AnswerAsync(Widgets.Approve);

        var decided = Assert.Single(_world.Log.OfType<ProposalDecided>());
        Assert.Equal(("started", true), (decided.TaskId, decided.Approved));
        AssertNoSecondTask();
    }

    [Fact]
    public async Task Approving_an_open_specialist_proposal_whose_claimer_died_after_its_task_started_records_that_task_and_starts_no_second()
    {
        var folder = SpecialistRoom.Folder(_world.Home, _world.Key, Specialist);
        await ProposedWithStartedTaskAsync(waiting: false, folder);

        await AnswerAsync(Widgets.Approve, WorldView.SpecialistNodeId(_world.Key, Specialist));

        var decided = Assert.Single(new EventStore(Path.Combine(folder, ConversationHost.LogFile)).ReadAll().OfType<ProposalDecided>());
        Assert.Equal(("started", true), (decided.TaskId, decided.Approved));
        AssertNoSecondTask();
    }
}
