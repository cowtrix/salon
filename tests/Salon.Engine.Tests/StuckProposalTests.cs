using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>An approved proposal that waits must not stay stuck: by a claim whose process died, or by a plan declined before it was approved.</summary>
public class StuckProposalTests
{
    private const string Id = "TST-PR-1";

    private static string DataFolder(SimulatedTestRepo repo) => Path.Combine(repo.Root, ".git", "data");

    private static ConversationSettings Desk(SimulatedTestRepo repo) => new(DeskRoom.Folder(DataFolder(repo), "repo"), repo.Root, "model", "");

    private static void Say(SimulatedTestRepo repo, params TaskEvent[] events)
    {
        foreach (var e in events)
        {
            TestEngine.Conversations().Record(Desk(repo), e);
        }
    }

    private static Proposal Proposal(SimulatedTestRepo repo) => Assert.Single(ConversationHost.Read(Desk(repo).Directory).Proposals);

    private static TaskArchive Archive(SimulatedTestRepo repo) => new(repo.Root, repo.Source);

    private static void Propose(SimulatedTestRepo repo, bool waiting, ProposalClaimed claim)
    {
        Say(repo, new TaskProposed { Id = Id, Name = "n", Description = "d", Workflow = "reviewed", After = ["TST-TK-1"] });
        if (waiting)
        {
            Say(repo, new ProposalDecided { Id = Id, Approved = true, Waiting = true });
        }

        Say(repo, claim);
    }

    private static ProposalClaimed Gone => new() { Id = Id, Process = int.MaxValue };

    private static async Task StartTaskFor(SimulatedTestRepo repo) =>
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "started", Proposal = Id });

    [Theory]
    [InlineData(int.MaxValue)]
    [InlineData(0)]
    public void A_waiting_proposal_whose_claim_names_a_process_that_is_gone_or_none_can_be_claimed_again(int process)
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, waiting: true, new ProposalClaimed { Id = Id, Process = process });
        Assert.True(Proposal(repo).Claimed);

        ProposalAnswers.Settle(TestEngine.Conversations(), Desk(repo), Archive(repo), Id);

        Assert.False(Proposal(repo).Claimed);
        Assert.True(Proposal(repo).Waiting);
        Assert.True(ProposalAnswers.ClaimWaiting(TestEngine.Conversations(), Desk(repo), Id));
    }

    [Fact]
    public void A_claim_whose_process_still_runs_holds_the_proposal()
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, waiting: true, new ProposalClaimed { Id = Id, Process = Environment.ProcessId, ProcessStarted = ProcessIdentity.StartOf(Environment.ProcessId) });

        ProposalAnswers.Settle(TestEngine.Conversations(), Desk(repo), Archive(repo), Id);

        Assert.True(Proposal(repo).Claimed);
        Assert.False(ProposalAnswers.ClaimWaiting(TestEngine.Conversations(), Desk(repo), Id));
    }

    private static ProposalClaimed Live => new() { Id = Id, Process = int.MaxValue, ChildProcess = Environment.ProcessId, ChildStarted = ProcessIdentity.StartOf(Environment.ProcessId) };

    [Fact]
    public void A_claim_whose_claimer_has_ended_but_whose_child_runs_is_left_and_no_second_task_is_started()
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, waiting: true, Live);

        ProposalAnswers.Settle(TestEngine.Conversations(), Desk(repo), Archive(repo), Id);

        Assert.True(Proposal(repo).Claimed);
        Assert.False(ProposalAnswers.ClaimWaiting(TestEngine.Conversations(), Desk(repo), Id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_claim_whose_child_runs_records_the_task_once_its_log_names_the_proposal(bool waiting)
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        await StartTaskFor(repo);
        Propose(repo, waiting, Live);

        ProposalAnswers.Settle(TestEngine.Conversations(), Desk(repo), Archive(repo), Id);

        var proposal = Proposal(repo);
        Assert.Equal(("started", false, false), (proposal.Decided!.TaskId, proposal.Waiting, proposal.Claimed));
    }

    [Fact]
    public void A_claim_whose_claimer_and_child_have_both_ended_with_no_task_is_released()
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, waiting: true, new ProposalClaimed { Id = Id, Process = int.MaxValue, ChildProcess = int.MaxValue - 1 });

        ProposalAnswers.Settle(TestEngine.Conversations(), Desk(repo), Archive(repo), Id);

        Assert.False(Proposal(repo).Claimed);
        Assert.True(ProposalAnswers.ClaimWaiting(TestEngine.Conversations(), Desk(repo), Id));
    }

    [Fact]
    public void A_child_is_named_on_this_processs_claim()
    {
        using var repo = new SimulatedTestRepo();
        Say(repo, new TaskProposed { Id = Id, Name = "n", Description = "d", Workflow = "reviewed" });
        Assert.True(ProposalAnswers.ClaimOpen(TestEngine.Conversations(), Desk(repo), Id));

        Assert.True(ProposalAnswers.Child(TestEngine.Conversations(), Desk(repo), Id, 4242, null));

        var claim = Proposal(repo).Claim!;
        Assert.Equal((Environment.ProcessId, 4242), (claim.Process, claim.ChildProcess));
    }

    [Fact]
    public void A_child_is_not_named_on_a_claim_that_is_not_this_processs_or_was_released()
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, waiting: true, Gone);
        Assert.False(ProposalAnswers.Child(TestEngine.Conversations(), Desk(repo), Id, 4242, null));
        Assert.Null(Proposal(repo).Claim!.ChildProcess);

        Say(repo, new ProposalClaimed { Id = Id, Released = true });
        Assert.False(ProposalAnswers.Child(TestEngine.Conversations(), Desk(repo), Id, 4242, null));
        Assert.False(Proposal(repo).Claimed);
    }

    [Fact]
    public void A_logged_claim_with_a_child_reads_as_one_without_apart_from_the_child()
    {
        using var repo = new SimulatedTestRepo();
        Say(repo, new TaskProposed { Id = Id, Name = "n", Description = "d", Workflow = "reviewed" });
        var log = Path.Combine(Desk(repo).Directory, ConversationHost.LogFile);

        File.AppendAllText(log, "{\"type\":\"proposalClaimed\",\"seq\":50,\"id\":\"TST-PR-1\",\"process\":123}\n");
        var without = Proposal(repo).Claim!;
        File.AppendAllText(log, "{\"type\":\"proposalClaimed\",\"seq\":51,\"id\":\"TST-PR-1\",\"process\":123,\"childProcess\":456,\"childStarted\":\"2026-12-23T10:00:00+00:00\"}\n");
        var with = Proposal(repo).Claim!;

        Assert.Equal((123, null, null), (without.Process, without.ChildProcess, without.ChildStarted));
        Assert.Equal((123, 456, DateTimeOffset.Parse("2026-12-23T10:00:00+00:00")), (with.Process, with.ChildProcess, with.ChildStarted));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_claim_that_ended_after_the_task_started_records_that_task_and_the_proposal_gets_no_second(bool waiting)
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        await StartTaskFor(repo);
        Propose(repo, waiting, Gone);

        ProposalAnswers.Settle(TestEngine.Conversations(), Desk(repo), Archive(repo), Id);

        var proposal = Proposal(repo);
        Assert.Equal(("started", false, false), (proposal.Decided!.TaskId, proposal.Waiting, proposal.Claimed));
        Assert.False(waiting
            ? ProposalAnswers.ClaimWaiting(TestEngine.Conversations(), Desk(repo), Id)
            : ProposalAnswers.ClaimOpen(TestEngine.Conversations(), Desk(repo), Id));
    }

    [Fact]
    public void An_open_proposal_whose_claim_ended_with_no_task_is_withdrawn_as_any_open_one_is()
    {
        using var repo = new SimulatedTestRepo();
        Propose(repo, waiting: false, Gone);

        var (done, _) = ProposalAnswers.Withdraw(TestEngine.Conversations(), Desk(repo), Archive(repo), null, Id);

        Assert.True(done);
        Assert.True(Proposal(repo).Withdrawn);
    }

    [Fact]
    public async Task An_open_proposal_whose_claim_ended_after_its_task_started_is_not_withdrawn_but_recorded_as_approved()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        await StartTaskFor(repo);
        Propose(repo, waiting: false, Gone);

        var (done, _) = ProposalAnswers.Withdraw(TestEngine.Conversations(), Desk(repo), Archive(repo), null, Id);

        Assert.False(done);
        Assert.Equal(("started", true), (Proposal(repo).Decided!.TaskId, Proposal(repo).Decided!.Approved));
    }

    private const string PlanFile = "docs/salon/plans/declined/TST-PL-1-waited-on.md";

    private static SimulatedTestRepo WithPlanDeclinedUnapproved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(PlanFile, "Territory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("Plan declined");
        return repo;
    }

    [Fact]
    public void A_step_of_a_plan_declined_before_it_was_approved_has_ended_unmerged_and_says_it_was_declined()
    {
        using var repo = WithPlanDeclinedUnapproved();

        var state = TestEngine.ProposalWaits(DataFolder(repo), "repo", repo.Root, repo.Source).StateOf("TST-PL-1a");

        Assert.Equal(AwaitedStanding.EndedUnmerged, state.Standing);
        Assert.Contains("declined", state.Reason);
    }

    [Fact]
    public void A_proposal_waiting_on_a_step_of_a_plan_declined_before_it_was_approved_is_held()
    {
        using var repo = WithPlanDeclinedUnapproved();
        Say(repo, new TaskProposed { Id = Id, Name = "n", Description = "d", Workflow = "reviewed", After = ["TST-PL-1b"] }, new ProposalDecided { Id = Id, Approved = true, Waiting = true });

        var held = Assert.Single(TestEngine.ProposalWaits(DataFolder(repo), "repo", repo.Root, repo.Source).Held());

        Assert.Equal((Id, "TST-PL-1b"), (held.Id, held.Awaited));
        Assert.Contains("declined", held.Why);
    }
}
