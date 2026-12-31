using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>
/// The person's answers and the follower's hold beside another process that claims, withdraws or approves the same proposal. A claim made
/// directly passes by the gate, which holds within one process only, and names this process, so it stands as a live one.
/// </summary>
public sealed class ProposalAnswerRaceTests : IDisposable
{
    private const string Id = "TST-PR-1";

    private readonly SimulatedDesk _world = new();

    public void Dispose() => _world.Dispose();

    private ConversationSettings Desk => new(_world.Folder, _world.Repo.Root, "model", "");

    private static ConversationHost Host => new(provider: null, TimeProvider.System);

    private byte[] Written => File.ReadAllBytes(Path.Combine(_world.Folder, ConversationHost.LogFile));

    private MachineCommands NeverStarting(IRepositorySource? source = null) =>
        new(source ?? new RepositoryList(_world.Home, _world.Repo.Source), null, _world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(_world.Repo.Source), TestEngine.Of<DeskRoomFactory>(_world.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(_world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source), "never-started", [], null, _world.Home, new PauseFile(_world.Home), TimeProvider.System);

    private Task<CommandOutcome> AnswerAsync(MachineCommands machine, string option) =>
        machine.AnswerAsync(WorldView.DeskNodeId(_world.Key), Id, option, null);

    private void Propose(bool waiting)
    {
        Directory.CreateDirectory(_world.Folder);
        Host.Record(Desk, new TaskProposed { Id = Id, Name = "n", Description = "d", Workflow = "reviewed", After = ["TST-TK-1"] });
        if (waiting)
        {
            Host.Record(Desk, new ProposalDecided { Id = Id, Approved = true, Waiting = true });
        }
    }

    private void ClaimOpen() => Assert.True(ProposalAnswers.ClaimOpen(Host, Desk, Id));

    private void ClaimWaiting() => Assert.True(ProposalAnswers.ClaimWaiting(Host, Desk, Id));

    /// <summary>
    /// An answer reads the Desk's conversation and only then asks the list who holds the repository's key, so that
    /// <paramref name="meanwhile"/>, done at the list's second reading, falls between the answer's read and its write.
    /// </summary>
    private sealed class Meanwhile(IRepositorySource list, Action meanwhile) : IRepositorySource
    {
        private int _reads;

        public IReadOnlyList<ListedRepository> Read()
        {
            if (++_reads == 2)
            {
                meanwhile();
            }

            return list.Read();
        }
    }

    private MachineCommands Interrupted(Action meanwhile) => NeverStarting(new Meanwhile(new RepositoryList(_world.Home, _world.Repo.Source), meanwhile));

    [Fact]
    public async Task A_claimed_proposal_is_not_turned_down_and_the_approval_recorded_afterwards_stands()
    {
        Propose(waiting: false);
        ClaimOpen();
        var written = Written;

        var outcome = await AnswerAsync(NeverStarting(), Widgets.Decline);

        Assert.False(outcome.Done);
        Assert.Contains("task is starting", outcome.Message, StringComparison.Ordinal);
        Assert.Equal(written, Written);
        Host.Record(Desk, new ProposalDecided { Id = Id, Approved = true, TaskId = "started" });
        var decided = Assert.Single(_world.State.Proposals).Decided!;
        Assert.Equal((true, "started"), (decided.Approved, decided.TaskId));
    }

    [Fact]
    public async Task A_proposal_withdrawn_while_it_is_being_turned_down_is_refused_and_the_Desk_is_told_nothing()
    {
        Propose(waiting: false);
        byte[] written = [];
        var machine = Interrupted(() =>
        {
            Assert.True(ProposalAnswers.Withdraw(Host, Desk, _world.Repo.Source.ArchiveAt(_world.Repo.Root), null, Id).Done);
            written = Written;
        });

        var outcome = await AnswerAsync(machine, Widgets.Decline);

        Assert.Equal((false, "Proposal TST-PR-1 was withdrawn by the Desk."), (outcome.Done, outcome.Message));
        Assert.Equal(written, Written);
    }

    [Fact]
    public async Task A_wait_claimed_while_it_is_being_dropped_is_not_dropped_and_the_Desk_is_told_nothing()
    {
        Propose(waiting: true);
        byte[] written = [];
        var machine = Interrupted(() =>
        {
            ClaimWaiting();
            written = Written;
        });

        var outcome = await AnswerAsync(machine, Widgets.DropWait);

        Assert.False(outcome.Done);
        Assert.Contains("task is starting", outcome.Message, StringComparison.Ordinal);
        Assert.Equal(written, Written);
    }

    [Fact]
    public async Task A_proposal_approved_to_wait_while_it_is_being_approved_is_not_claimed_and_can_still_be_held_started_and_dropped()
    {
        Propose(waiting: false);
        byte[] written = [];
        var machine = Interrupted(() =>
        {
            Host.Record(Desk, new ProposalDecided { Id = Id, Approved = true, Waiting = true });
            written = Written;
        });

        var outcome = await AnswerAsync(machine, Widgets.Approve);

        Assert.Equal((false, "That proposal is approved and waits; start it now or drop its wait."), (outcome.Done, outcome.Message));
        Assert.Equal(written, Written);
        Assert.True((await HoldAsync()).Done);
        ClaimWaiting();
        ProposalAnswers.Release(Host, Desk, Id);
        Assert.True((await AnswerAsync(NeverStarting(), Widgets.DropWait)).Done);
    }

    [Fact]
    public void A_start_of_a_waiting_proposal_does_not_claim_one_that_is_only_open()
    {
        Propose(waiting: false);
        var written = Written;

        Assert.False(ProposalAnswers.ClaimWaiting(Host, Desk, Id));

        Assert.Equal(written, Written);
    }

    private Task<CommandOutcome> HoldAsync() => NeverStarting().HoldWaitingProposalAsync(_world.Key, Id, "TST-TK-1", "It was declined.");

    [Fact]
    public async Task A_claimed_proposal_is_not_held_and_is_held_when_asked_again_after_the_claim_is_released()
    {
        Propose(waiting: true);
        ClaimWaiting();
        var written = Written;

        var refused = await HoldAsync();

        Assert.False(refused.Done);
        Assert.Contains("task is starting", refused.Message, StringComparison.Ordinal);
        Assert.Equal(written, Written);
        ProposalAnswers.Release(Host, Desk, Id);
        Assert.True((await HoldAsync()).Done);
        Assert.True(Assert.Single(_world.State.Proposals).Held);
    }

    [Fact]
    public async Task A_proposal_whose_claimer_has_ended_with_no_task_is_held()
    {
        Propose(waiting: true);
        Host.Record(Desk, new ProposalClaimed { Id = Id, Process = int.MaxValue });

        var outcome = await HoldAsync();

        Assert.True(outcome.Done, outcome.Message);
        Assert.True(Assert.Single(_world.State.Proposals).Held);
    }

    [Fact]
    public async Task A_dropped_proposal_is_not_held()
    {
        Propose(waiting: true);
        Assert.True((await AnswerAsync(NeverStarting(), Widgets.DropWait)).Done);
        var written = Written;

        var outcome = await HoldAsync();

        Assert.Equal((false, "That is not a proposal that waits and is not held."), (outcome.Done, outcome.Message));
        Assert.Equal(written, Written);
    }
}
