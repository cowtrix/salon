using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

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

    private static TaskArchive Archive(SimulatedTestRepo repo) => new(repo.Root, repo.Source);

    private static ProposalClaimed WithChild(int child, DateTimeOffset? started) =>
        new() { Id = Id, Process = int.MaxValue, ChildProcess = child, ChildStarted = started };

    [Fact]
    public void A_claim_whose_child_runs_is_kept_by_the_release_of_a_failed_start_and_is_refused_a_second_claim()
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, WithChild(Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId)));

        Assert.True(ProposalAnswers.Release(TestEngine.Conversations(), Desk(repo), Id));

        Assert.True(Proposal(repo).Claimed);
        Assert.False(ProposalAnswers.ClaimOpen(TestEngine.Conversations(), Desk(repo), Id));
    }

    [Fact]
    public async Task A_claim_kept_by_a_claimer_that_runs_on_is_recorded_as_the_task_once_the_childs_log_names_the_proposal()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "started", Proposal = Id });
        Propose(repo, null);
        Assert.True(ProposalAnswers.ClaimOpen(TestEngine.Conversations(), Desk(repo), Id));
        Assert.True(ProposalAnswers.Child(TestEngine.Conversations(), Desk(repo), Id, Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId)));

        Assert.True(ProposalAnswers.Release(TestEngine.Conversations(), Desk(repo), Id));
        ProposalAnswers.Settle(TestEngine.Conversations(), Desk(repo), Archive(repo), Id);

        var proposal = Proposal(repo);
        Assert.Equal(("started", false), (proposal.Decided!.TaskId, proposal.Claimed));
    }

    [Fact]
    public void A_claim_kept_by_a_claimer_that_runs_on_is_released_once_the_child_has_ended_with_no_task()
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, null);
        Assert.True(ProposalAnswers.ClaimOpen(TestEngine.Conversations(), Desk(repo), Id));
        Assert.True(ProposalAnswers.Child(TestEngine.Conversations(), Desk(repo), Id, Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId)));
        Assert.True(ProposalAnswers.Release(TestEngine.Conversations(), Desk(repo), Id));
        Assert.True(Proposal(repo).Claimed);

        // The child ends: the kept claim names it no longer alive, and no claimer of this process stands in the way.
        TestEngine.Conversations().Record(Desk(repo), new ProposalClaimed { Id = Id, Process = 0, ChildProcess = int.MaxValue });
        ProposalAnswers.Settle(TestEngine.Conversations(), Desk(repo), Archive(repo), Id);

        Assert.False(Proposal(repo).Claimed);
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task A_claim_kept_through_release_names_no_claimer_and_is_released_by_settle_once_the_real_child_has_ended()
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, null);
        var host = TestEngine.Conversations();
        Assert.True(ProposalAnswers.ClaimOpen(host, Desk(repo), Id));
        var info = OperatingSystem.IsWindows()
            ? new System.Diagnostics.ProcessStartInfo("cmd.exe", "/c ping -n 60 127.0.0.1 > nul")
            : new System.Diagnostics.ProcessStartInfo("sh", ["-c", "sleep 60; true"]);
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        using var child = System.Diagnostics.Process.Start(info)!;
        try
        {
            Assert.True(ProposalAnswers.Child(host, Desk(repo), Id, child.Id, ProcessIdentity.StartOf(child.Id)));

            Assert.True(ProposalAnswers.Release(host, Desk(repo), Id));

            Assert.Equal(0, Proposal(repo).Claim!.Process);
            Assert.True(Proposal(repo).Claimed);
            child.Kill(entireProcessTree: true);
            await child.WaitForExitAsync();
            ProposalAnswers.Settle(host, Desk(repo), Archive(repo), Id);
            Assert.False(Proposal(repo).Claimed);
        }
        finally
        {
            if (!child.HasExited)
            {
                child.Kill(entireProcessTree: true);
            }
        }
    }

    [Fact]
    public void A_proposal_decided_meanwhile_is_not_reported_as_kept()
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, WithChild(Environment.ProcessId, ProcessIdentity.StartOf(Environment.ProcessId)));
        TestEngine.Conversations().Record(Desk(repo), new ProposalDecided { Id = Id, Approved = false });

        Assert.False(ProposalAnswers.Release(TestEngine.Conversations(), Desk(repo), Id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_claim_whose_child_has_ended_or_that_has_none_is_released(bool hasChild)
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, hasChild ? WithChild(int.MaxValue, null) : new ProposalClaimed { Id = Id, Process = int.MaxValue });

        Assert.False(ProposalAnswers.Release(TestEngine.Conversations(), Desk(repo), Id));

        Assert.False(Proposal(repo).Claimed);
        Assert.True(ProposalAnswers.ClaimOpen(TestEngine.Conversations(), Desk(repo), Id));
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
