using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>The person's answers to an approved Desk proposal that waits: start it now, or drop its wait.</summary>
public sealed class WaitingProposalAnswerTests : IDisposable
{
    private readonly SimulatedDesk _world = new();

    public void Dispose() => _world.Dispose();

    private ConversationSettings Desk => new(_world.Folder, _world.Repo.Root, "model", "");

    private MachineCommands Commands(string program, IReadOnlyList<string> leading) =>
        new(new RepositoryList(_world.Home, _world.Repo.Source), null, _world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(_world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source), program, leading, null, _world.Home, new PauseFile(_world.Home), TimeProvider.System);

    private Task<CommandOutcome> AnswerAsync(MachineCommands commands, string option) =>
        commands.AnswerAsync(WorldView.DeskNodeId(_world.Key), "TST-PR-1", option, null);

    /// <summary>TST-PR-1 waits on TST-TK-1, "other", which waits at its gate; the wait is then held.</summary>
    private async Task<MachineCommands> HeldWaitingProposalAsync(MachineCommands commands)
    {
        _world.Repo.ConfigureUserName("test");
        var driver = _world.Repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)));
        await driver.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "other" });
        Directory.CreateDirectory(_world.Folder);
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Record(Desk, new TaskProposed { Id = "TST-PR-1", Name = "n", Description = "d", Workflow = "reviewed", After = ["TST-TK-1"] });
        var approved = await AnswerAsync(commands, Widgets.Approve);
        Assert.True(approved.Done, approved.Message);
        host.Record(Desk, new ProposalHeld { Id = "TST-PR-1", Awaited = "TST-TK-1", Why = "It was declined." });
        return commands;
    }

    [Fact]
    public async Task A_dropped_wait_makes_no_task_ends_the_wait_and_tells_the_Desk()
    {
        var commands = await HeldWaitingProposalAsync(Commands("never-started", []));

        var outcome = await AnswerAsync(commands, Widgets.DropWait);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Null(outcome.TaskId);
        Assert.Single(_world.Log.OfType<ProposalDropped>());
        Assert.Empty(_world.Log.OfType<WaitingProposalStarted>());
        var proposal = Assert.Single(_world.State.Proposals);
        Assert.False(proposal.Waiting);
        Assert.Null(proposal.Decided!.TaskId);
        Assert.Contains(_world.State.Lines, l => l.Text.Contains("TST-PR-1", StringComparison.Ordinal) && l.Text.Contains("dropped", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_dropped_proposal_is_refused_both_options()
    {
        var commands = await HeldWaitingProposalAsync(Commands("never-started", []));
        Assert.True((await AnswerAsync(commands, Widgets.DropWait)).Done);
        var written = File.ReadAllBytes(Path.Combine(_world.Folder, ConversationHost.LogFile));

        Assert.False((await AnswerAsync(commands, Widgets.StartNow)).Done);
        Assert.False((await AnswerAsync(commands, Widgets.DropWait)).Done);
        Assert.Equal(written, File.ReadAllBytes(Path.Combine(_world.Folder, ConversationHost.LogFile)));
    }

    [Fact]
    public async Task A_claimed_proposal_is_refused_both_options()
    {
        var commands = await HeldWaitingProposalAsync(Commands("never-started", []));
        Assert.True(ProposalAnswers.Claim(new ConversationHost(provider: null, TimeProvider.System), Desk, "TST-PR-1"));
        var written = File.ReadAllBytes(Path.Combine(_world.Folder, ConversationHost.LogFile));

        Assert.False((await AnswerAsync(commands, Widgets.StartNow)).Done);
        Assert.False((await AnswerAsync(commands, Widgets.DropWait)).Done);
        Assert.Equal(written, File.ReadAllBytes(Path.Combine(_world.Folder, ConversationHost.LogFile)));
    }

    [Fact]
    public async Task Approve_and_decline_are_refused_for_a_waiting_proposal_with_a_message_that_it_waits()
    {
        var commands = await HeldWaitingProposalAsync(Commands("never-started", []));
        var written = File.ReadAllBytes(Path.Combine(_world.Folder, ConversationHost.LogFile));

        foreach (var option in new[] { Widgets.Approve, Widgets.Decline })
        {
            var outcome = await AnswerAsync(commands, option);
            Assert.False(outcome.Done);
            Assert.Contains("waits", outcome.Message, StringComparison.Ordinal);
        }

        Assert.Equal(written, File.ReadAllBytes(Path.Combine(_world.Folder, ConversationHost.LogFile)));
        Assert.True(Assert.Single(_world.State.Proposals).Waiting);
    }

    /// <summary>
    /// A process test: the start hands over to the stand-in program, which is the one thing the simulated repository
    /// cannot do inside the test.
    /// </summary>
    [Fact]
    [Trait("Tier", "process")]
    public async Task A_held_proposal_started_now_makes_its_task_and_records_that_it_started_anyway()
    {
        using var standIn = new StandIn();
        var commands = await HeldWaitingProposalAsync(Commands(standIn.FileName, standIn.Leading));

        var outcome = await AnswerAsync(commands, Widgets.StartNow);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Single(standIn.Launches);
        var started = Assert.Single(_world.Log.OfType<WaitingProposalStarted>());
        Assert.True(started.Anyway);
        Assert.False(Assert.Single(_world.State.Proposals).Waiting);
        Assert.Contains(_world.State.Lines, l => l.Text.Contains("started proposal TST-PR-1 now", StringComparison.Ordinal));
    }
}
