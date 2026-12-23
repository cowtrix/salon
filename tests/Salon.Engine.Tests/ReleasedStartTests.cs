using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>A start that fails or times out gives up its proposal's claim only where no child process that may yet start the task runs.</summary>
public class ReleasedStartTests
{
    private const string Id = "TST-PR-1";

    private static ConversationSettings Desk(SimulatedTestRepo repo) => new(DeskRoom.Folder(Path.Combine(repo.Root, ".git", "data"), "repo"), repo.Root, "model", "");

    private static Proposal Proposal(SimulatedTestRepo repo) => Assert.Single(ConversationHost.Read(Desk(repo).Directory).Proposals);

    private static void Propose(SimulatedTestRepo repo, ProposalClaimed? claim)
    {
        TestEngine.Conversations().Record(Desk(repo), new TaskProposed { Id = Id, Name = "n", Description = "d", Workflow = "reviewed" });
        if (claim is not null)
        {
            TestEngine.Conversations().Record(Desk(repo), claim);
        }
    }

    private static ProposalClaimed WithChild(int child, DateTimeOffset? started) =>
        new() { Id = Id, Process = int.MaxValue, ChildProcess = child, ChildStarted = started };

    [Fact]
    public void A_claim_whose_child_runs_is_kept_by_the_release_of_a_failed_start_and_is_refused_a_second_claim()
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, WithChild(Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId)));

        Assert.False(ProposalAnswers.Release(TestEngine.Conversations(), Desk(repo), Id));

        Assert.True(Proposal(repo).Claimed);
        Assert.False(ProposalAnswers.Claim(TestEngine.Conversations(), Desk(repo), Id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_claim_whose_child_has_ended_or_that_has_none_is_released(bool hasChild)
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, hasChild ? WithChild(int.MaxValue, null) : new ProposalClaimed { Id = Id, Process = int.MaxValue });

        Assert.True(ProposalAnswers.Release(TestEngine.Conversations(), Desk(repo), Id));

        Assert.False(Proposal(repo).Claimed);
        Assert.True(ProposalAnswers.Claim(TestEngine.Conversations(), Desk(repo), Id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_approval_whose_start_fails_after_naming_a_live_child_keeps_the_claim(bool throws)
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, null);
        var host = TestEngine.Conversations();

        Task<(bool Done, string Message)> Decide() => ProposalAnswers.DecideAsync(host, Desk(repo), "specialist", Id, true, null, (_, _) =>
        {
            Assert.True(ProposalAnswers.Child(host, Desk(repo), Id, Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId)));
            return throws ? throw new InvalidOperationException("boom") : Task.FromResult(new ProposalStarted(false, "It may still be starting.", null, null));
        }, new BoardPosts(Path.Combine(repo.Root, ".git", "data"), repo.Source, TimeProvider.System));

        if (throws)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(Decide);
        }
        else
        {
            var (done, message) = await Decide();
            Assert.False(done);
            Assert.Contains("stays claimed", message);
        }

        Assert.True(Proposal(repo).Claimed);
    }
}
