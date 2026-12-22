using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>The person's approval of a Desk proposal that names work in its `after`.</summary>
public sealed class ProposalApprovalTests : IDisposable
{
    private readonly SimulatedDesk _world = new();

    public void Dispose() => _world.Dispose();

    private ConversationSettings Desk => new(_world.Folder, _world.Repo.Root, "model", "");

    private Task<CommandOutcome> ApproveAsync(string id) =>
        new MachineCommands(new RepositoryList(_world.Home, _world.Repo.Source), null, _world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(_world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source), "never-started", [], null, _world.Home, new PauseFile(_world.Home), TimeProvider.System)
            .AnswerAsync(WorldView.DeskNodeId(_world.Key), id, Widgets.Approve, null);

    private void Propose(string id, params string[] after)
    {
        Directory.CreateDirectory(_world.Folder);
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Record(Desk, new TurnStarted { Turn = 1, SessionId = "s" });
        host.Record(Desk, new TaskProposed { Id = id, Name = "n", Description = "d", Workflow = "reviewed", After = after });
        host.Record(Desk, new TurnFinished { Turn = 1, Succeeded = true });
    }

    /// <summary>TST-TK-1 is "other", which waits at its gate until it is decided.</summary>
    private async Task RunOtherAsync(bool merge)
    {
        _world.Repo.ConfigureUserName("test");
        var driver = _world.Repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)));
        await driver.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "other" });
        if (merge)
        {
            await driver.DecideAsync("other", approve: true);
        }
    }

    [Fact]
    public async Task A_proposal_waiting_on_a_running_task_is_approved_as_waiting_with_no_task_and_the_Desk_is_told()
    {
        await RunOtherAsync(merge: false);
        Propose("TST-PR-1", "TST-TK-1");

        var outcome = await ApproveAsync("TST-PR-1");

        Assert.True(outcome.Done, outcome.Message);
        Assert.Contains("TST-TK-1", outcome.Message);
        Assert.Null(outcome.TaskId);
        var proposal = Assert.Single(_world.State.Proposals);
        Assert.True(proposal.Waiting);
        Assert.Null(proposal.Decided!.TaskId);
        Assert.Contains(_world.State.Lines, l => l.Text.Contains("proposal TST-PR-1", StringComparison.Ordinal) && l.Text.Contains("waits on TST-TK-1", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_proposal_whose_awaited_task_has_merged_is_not_approved_as_waiting()
    {
        await RunOtherAsync(merge: true);
        Propose("TST-PR-1", "TST-TK-1");

        // The program that would start the task is not there, so the start is refused; what matters is that no wait is recorded.
        var outcome = await ApproveAsync("TST-PR-1");

        Assert.DoesNotContain("waits on", outcome.Message);
        Assert.False(Assert.Single(_world.State.Proposals).Waiting);
    }

    [Fact]
    public async Task A_proposal_already_claimed_is_refused_and_nothing_is_recorded()
    {
        await RunOtherAsync(merge: false);
        Propose("TST-PR-1", "TST-TK-1");
        Assert.True(ProposalAnswers.Claim(new ConversationHost(provider: null, TimeProvider.System), Desk, "TST-PR-1"));
        var written = File.ReadAllBytes(Path.Combine(_world.Folder, ConversationHost.LogFile));

        var outcome = await ApproveAsync("TST-PR-1");

        Assert.False(outcome.Done);
        Assert.Equal(written, File.ReadAllBytes(Path.Combine(_world.Folder, ConversationHost.LogFile)));
    }
}
