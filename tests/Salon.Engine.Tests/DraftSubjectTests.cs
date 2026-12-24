using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A send from a Desk's draft, or a decision from the page, through the driver: each is checked in the move that appends.</summary>
public class DraftSubjectTests
{
    private const string Several = "First line.\nSecond line.\n\nFourth line.";
    private static readonly Workflow Reviewed = Templates.Load("reviewed");
    private static readonly Workflow Late = Templates.Load("direct") with
    {
        Steps =
        [
            .. Templates.Load("direct").Steps.Take(3),
            new Step { Id = "mid", Kind = StepKind.HumanGate },
            new Step { Id = "late", Kind = StepKind.Check, Checks = ["build"] },
            Templates.Load("direct").Steps[3],
        ],
    };

    private static string GateNow(SimulatedTestRepo repo)
    {
        var events = repo.Events("r");
        var gate = TaskState.Fold(events).CurrentStep!;
        return DraftActs.GateSubject(gate, events.OfType<GateOpened>().Last(g => g.StepId == gate).Seq);
    }

    private static string EscalationNow(SimulatedTestRepo repo) => DraftActs.EscalationSubject(repo.Events("r").OfType<Escalated>().Last().Seq);

    [Fact]
    public async Task A_send_back_with_the_subject_of_the_gate_that_waits_records_the_draft_and_the_edit_and_a_second_send_of_it_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing, Writes("src/ok.txt", "pass again"))));
        await driver.StartAsync(Late, new TaskOptions { TaskId = "r" });
        var send = new DraftActs.Send(GateNow(repo), "TST-DR-1", true);

        var result = await driver.SendBackAsync("r", Several, draft: send);

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var sent = Assert.Single(repo.Events("r").OfType<GateSentBack>());
        Assert.Equal((Several, "TST-DR-1", true), (sent.Note, sent.Draft, sent.Edited));
        // The gate opened again, so the same draft names a gate that is no longer the one that waits.
        var again = await Assert.ThrowsAsync<SalonSetupException>(() => driver.SendBackAsync("r", Several, draft: send));
        Assert.Equal(DraftActs.AlreadySent, again.Message);
        Assert.Single(repo.Events("r").OfType<GateSentBack>());
    }

    [Fact]
    public async Task A_note_written_for_one_gate_opening_is_refused_at_the_next_and_leaves_the_log_as_it_was()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing, Writes("src/ok.txt", "pass again"))));
        await driver.StartAsync(Late, new TaskOptions { TaskId = "r" });
        var old = GateNow(repo);
        await driver.SendBackAsync("r", "one");
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.SendBackAsync("r", Several, draft: new DraftActs.Send(old, "TST-DR-2", false)));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(before, repo.Events("r").Count);
        Assert.Single(repo.Events("r").OfType<GateSentBack>());
        Assert.True((await driver.SendBackAsync("r", Several, draft: new DraftActs.Send(GateNow(repo), "TST-DR-2", false))).Outcome == TaskOutcome.AwaitingGate);
    }

    [Fact]
    public async Task A_decision_from_the_page_on_an_earlier_gate_opening_is_refused_and_one_on_the_opening_that_waits_goes_through()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing, Writes("src/ok.txt", "pass again"))));
        await driver.StartAsync(Late, new TaskOptions { TaskId = "r" });
        long Opened() => repo.Events("r").OfType<GateOpened>().Last().Seq;
        var shown = Opened();
        await driver.SendBackAsync("r", "one");
        var before = repo.Events("r").Count;

        foreach (var decide in new Func<Task>[]
        {
            () => driver.DecideAsync("r", approve: true, shown: shown),
            () => driver.DecideAsync("r", approve: false, "no", shown: shown),
            () => driver.SendBackAsync("r", "two", shown: shown),
        })
        {
            var refused = await Assert.ThrowsAsync<SalonSetupException>(decide);
            Assert.Equal((SetupError.NothingToActOn, SalonSetupException.WorkChanged), (refused.Error, refused.Message));
        }

        Assert.Equal(before, repo.Events("r").Count);

        await driver.DecideAsync("r", approve: true, shown: Opened());

        Assert.Single(repo.Events("r").OfType<GateDecided>());
        // The next gate waits now, and a decision that names none, as from a terminal, is taken for it.
        Assert.Equal(TaskOutcome.Approved, (await driver.DecideAsync("r", approve: true)).Outcome);
    }

    [Fact]
    public async Task A_retry_with_the_subject_of_the_escalation_that_waits_records_the_draft_and_one_for_an_earlier_escalation_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "r" });
        var first = EscalationNow(repo);
        await driver.RetryAsync("r", "toolbar");
        Assert.Equal(2, repo.Events("r").OfType<Escalated>().Count());
        var before = repo.Events("r").Count;

        await Assert.ThrowsAsync<SalonSetupException>(() => driver.RetryAsync("r", Several, draft: new DraftActs.Send(first, "TST-DR-1", false)));
        Assert.Equal(before, repo.Events("r").Count);

        await driver.RetryAsync("r", Several, draft: new DraftActs.Send(EscalationNow(repo), "TST-DR-1", true));

        var retried = repo.Events("r").OfType<Retried>().Last();
        Assert.Equal((Several, "TST-DR-1", true), (retried.Note, retried.Draft, retried.Edited));
        await Assert.ThrowsAsync<SalonSetupException>(() => driver.RetryAsync("r", Several, draft: new DraftActs.Send(EscalationNow(repo), "TST-DR-1", true)));
    }

    [Fact]
    public async Task A_toolbar_send_back_and_retry_record_no_draft_and_no_edit()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "r" });

        await driver.RetryAsync("r", "once more");

        var retried = repo.Events("r").OfType<Retried>().Single();
        Assert.Equal((null, false), (retried.Draft, retried.Edited));
    }
}
