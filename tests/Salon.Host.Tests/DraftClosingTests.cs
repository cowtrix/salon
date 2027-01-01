using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>
/// Which of a Desk's open drafts the server's round withdraws, on real task and plan logs: one that can never be sent,
/// and no other.
/// </summary>
public sealed class DraftClosingTests : IDisposable
{
    private const string Id = "TST-DR-1";

    private readonly SimulatedDesk _world = new();
    private readonly ConversationHost _host = new(provider: null, TimeProvider.System);
    private DraftClosings? _closings;

    public void Dispose() => _world.Dispose();

    private async Task StartAtGate()
    {
        var direct = Templates.Load("direct");
        var workflow = direct with
        {
            Steps = [.. direct.Steps.Take(3), new Step { Id = "look", Kind = StepKind.HumanGate }, .. direct.Steps.Skip(3)],
        };
        await _world.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(workflow, new TaskOptions { TaskId = "t" });
    }

    private void Draft(string act, string target, string subject, string id = Id, string? checkout = null) =>
        _host.Record(new ConversationSettings(_world.Folder, _world.Repo.Root, "model-a", ""), new DraftMade
        {
            Id = id, Act = act, Target = target, Subject = subject, Text = "Original.", Checkout = checkout ?? GateSources.CheckoutOf(_world.Repo.Root),
        });

    /// <summary>One look of the server's round, after which the draft is as given.</summary>
    private Draft Round(string id = Id)
    {
        _closings ??= TestEngine.Of<ProposalWaitsFactory>(_world.Repo.Source)
            .Drafts(_world.Home, _world.Key, _world.Repo.Root, _world.Repo.Source, TestEngine.Of<SpendingLimitFactory>(_world.Repo.Source), TimeProvider.System, TestEngine.TaskStates(_world.Repo.Root, _world.Repo.Source));
        _closings.Close();
        return ConversationHost.Read(_world.Folder).Drafts.Single(d => d.Made.Id == id);
    }

    private void Append(TaskEvent e, string task = "t")
    {
        var store = new EventStore(Path.Combine(_world.Repo.TasksDirectory, task, "events.jsonl"));
        store.Append(e with { Seq = store.ReadAll()[^1].Seq + 1 });
    }

    private long Last<T>() where T : TaskEvent => _world.Repo.Events("t").OfType<T>().Last().Seq;

    private async Task<string> EscalatedDraft()
    {
        await StartAtGate();
        Append(new Escalated { StepId = "implement", Reason = "The checks failed." });
        var subject = DraftActs.EscalationSubject(Last<Escalated>());
        Draft(DraftActs.Retry, "t", subject);
        return subject;
    }

    [Fact]
    public async Task A_retry_draft_left_open_after_its_task_merged_is_closed_by_salon_and_one_that_waits_is_not()
    {
        await EscalatedDraft();
        Assert.True(Round().Sendable);

        Append(new Retried { StepId = "implement", From = "implement", By = "person" });
        Append(new Merged { Into = "main", Commit = "c" });
        Append(new TaskFinished { Outcome = TaskOutcome.Approved });

        var closed = Round().Withdrawal;
        Assert.Equal((DraftWithdrawn.Salon, "The task has merged."), (closed?.By, closed?.Reason));
    }

    [Fact]
    public async Task A_live_draft_is_not_closed_while_its_task_cannot_be_read()
    {
        await EscalatedDraft();
        Draft(DraftActs.Retry, "no-such-task", DraftActs.EscalationSubject(1), id: "TST-DR-2");
        File.AppendAllText(Path.Combine(_world.Repo.TasksDirectory, "t", "events.jsonl"), "garbage\n");

        Assert.True(Round().Sendable);
        Assert.True(Round("TST-DR-2").Sendable);
    }

    [Fact]
    public async Task A_draft_being_sent_and_one_of_another_checkout_are_not_closed_though_their_gate_is_decided()
    {
        await StartAtGate();
        var subject = DraftActs.GateSubject("look", Last<GateOpened>());
        Draft(DraftActs.SendBack, "t", subject);
        Draft(DraftActs.SendBack, "t", subject, id: "TST-DR-2", checkout: "elsewhere");
        _host.Record(new ConversationSettings(_world.Folder, _world.Repo.Root, "model-a", ""), new DraftClaimed
        {
            Id = Id, Holder = GateSources.CheckoutOf(_world.Repo.Root), Text = "Original.", Process = Environment.ProcessId,
            ProcessStarted = ProcessIdentity.StartOf(Environment.ProcessId),
        });
        Append(new GateDecided { StepId = "look", Approved = true, By = "person" });

        Assert.False(Round().Ended);
        Assert.False(Round("TST-DR-2").Ended);
    }

    [Fact]
    public async Task A_landing_draft_is_kept_while_its_checks_fail_as_the_same_commit_may_pass_and_closed_once_the_plan_is_declined()
    {
        var about = await ClaimLogs.Landing(_world.Repo, _world.Key);
        var log = new PlanLog(_world.Repo.Root, ClaimLogs.One);
        var subject = DraftActs.LandingSubject("b", about.Commit);
        Draft(DraftActs.SendBackLanding, ClaimLogs.One.ToString(), subject);
        Assert.True(Round().Sendable);

        log.Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = about.Commit, Failed = "build" });
        Assert.True(Round().Sendable);
        log.Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = about.Commit });
        Assert.True(Round().Sendable);

        log.Append(TimeProvider.System, _ => new PlanDeclined { By = "person", Commit = about.Commit, Tag = "declined" });
        Assert.Equal("The plan was declined.", Round().Withdrawal?.Reason);
    }

    [Fact]
    public async Task A_tied_message_is_closed_once_its_problem_is_gone_and_an_untied_one_never()
    {
        var plan = ClaimLogs.One.ToString();
        var document = $"docs/salon/plans/{plan}-a-plan.md";
        _world.Repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _world.Repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_world.Repo.Root, _world.Repo.Source, ClaimLogs.One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await _world.Repo.DriverWithChecks(new FakeProvider(Script(Failing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "u", Steps = [$"{plan}a"] });
        var log = new PlanLog(_world.Repo.Root, ClaimLogs.One);
        var key = PlanEscalations.Current(_world.Repo.Source.ArchiveAt(_world.Repo.Root), log.State(), spent: null).Single().Key;
        Draft(DraftActs.Message, plan, DraftActs.RecipientSubject(plan, key));
        Draft(DraftActs.Message, "other", DraftActs.RecipientSubject("other"), id: "untied");
        Assert.True(Round().Sendable);

        var step = _world.Repo.Events("u").OfType<Escalated>().Last().StepId;
        Append(new Retried { StepId = step, From = "implement", By = "person" }, "u");

        Assert.Equal(DraftWithdrawn.Salon, Round().Withdrawal?.By);
        Assert.True(Round("untied").Sendable);
    }
}
