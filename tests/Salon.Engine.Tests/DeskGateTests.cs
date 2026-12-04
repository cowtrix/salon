using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>A task the Desk dispatched that waits at a gate that goes to the Desk gives the Desk a turn. The gate stays the user's to decide.</summary>
[Trait("Tier", "process")]
public sealed class DeskGateTests : IDisposable
{
    private readonly DeskFixture _desk = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _desk.Dispose();
        _sessions.Dispose();
    }

    private static Workflow WithDeskGate()
    {
        var direct = Templates.Load("direct");
        return direct with
        {
            Id = "deskgate",
            Steps = [.. direct.Steps.Take(3), new Step { Id = "look", Kind = StepKind.HumanGate, GoesTo = GateTo.Desk }, .. direct.Steps.Skip(3)],
        };
    }

    private Driver Driver() => _desk.Repo.Driver(new FakeProvider(Script(Passing)));

    private async Task<Driver> Start(string id, string dispatchedBy = Desk.Dispatcher)
    {
        var driver = Driver();
        await driver.StartAsync(WithDeskGate(), new TaskOptions { TaskId = id, DispatchedBy = dispatchedBy });
        return driver;
    }

    private FakeProvider Fake() => new(new FakeScript { Sessions = _sessions.Path });

    private Task<bool> Turn(ConversationHost host) =>
        host.RunTurnAsync(_desk.Room.Settings, first: () => _desk.Room.ReportTasks(host), wakes: _desk.Room.EscalationDue);

    [Fact]
    public async Task A_desk_dispatched_task_at_a_gate_that_goes_to_the_desk_gives_a_turn_that_begins_with_salons_line()
    {
        await Start("t");
        var provider = Fake();

        Assert.True(await Turn(new ConversationHost(provider)));

        var message = Assert.Single(provider.Turns).Message;
        Assert.Contains("[Salon]\n  Task `TST-TK-1` waits at gate `look`, which goes to you.", message);
        Assert.Single(_desk.State.Reported, r => r.TaskId == "t" && r.Standing == "waiting at gate `look`");
        Assert.Null(_desk.State.OpenTurn);
    }

    [Fact]
    public async Task A_task_the_user_started_at_the_same_gate_gives_no_turn()
    {
        await Start("mine", dispatchedBy: "");
        var provider = Fake();

        Assert.False(await Turn(new ConversationHost(provider)));

        Assert.Empty(provider.Turns);
        Assert.Empty(_desk.Log);
    }

    [Fact]
    public async Task A_gate_that_goes_to_the_user_gives_no_turn_even_on_a_desk_task()
    {
        await _desk.Start("t", Passing);
        var provider = Fake();

        Assert.False(await Turn(new ConversationHost(provider)));
        Assert.Empty(provider.Turns);
    }

    [Fact]
    public async Task The_same_arrival_is_not_given_twice_even_by_a_new_process()
    {
        await Start("t");
        var provider = Fake();
        Assert.True(await Turn(new ConversationHost(provider)));

        Assert.False(await Turn(new ConversationHost(provider)));
        Assert.False(await Turn(new ConversationHost(Fake())));

        Assert.Single(provider.Turns);
        Assert.Single(_desk.State.Lines, l => l.From == ConversationState.Salon);
    }

    [Fact]
    public async Task A_task_sent_back_and_arriving_again_is_a_new_arrival()
    {
        var driver = await Start("t");
        var provider = Fake();
        Assert.True(await Turn(new ConversationHost(provider)));

        await driver.SendBackAsync("t", "again please");

        Assert.True(await Turn(new ConversationHost(provider)));
        Assert.Equal(2, provider.Turns.Count);
        Assert.Equal(2, _desk.State.Reported.Count);
    }

    [Fact]
    public async Task An_open_turn_makes_the_gate_wait_for_it()
    {
        await Start("t");
        Directory.CreateDirectory(_desk.Room.Settings.Directory);
        using (TaskLock.Take(_desk.Room.Settings.Directory, "conversation"))
        {
            await Assert.ThrowsAsync<SalonSetupException>(() => Turn(new ConversationHost(Fake())));
            Assert.Empty(_desk.State.Reported);
        }

        var provider = Fake();
        Assert.True(await Turn(new ConversationHost(provider)));
        Assert.Single(provider.Turns);
    }

    [Fact]
    public async Task A_failed_turn_on_a_gate_is_not_tried_again_by_itself()
    {
        await Start("t");
        var failing = new FakeProvider(new FakeScript { Sessions = _sessions.Path, Replies = [new FakeReply { Say = "no", Succeeded = false }] });

        Assert.True(await Turn(new ConversationHost(failing)));
        Assert.False(await Turn(new ConversationHost(failing)));

        Assert.Single(failing.Turns);
    }

    [Fact]
    public async Task The_gate_still_waits_on_the_user_and_the_user_decides_it()
    {
        var driver = await Start("t");
        Assert.True(await Turn(new ConversationHost(Fake())));

        var view = _desk.Room.Tasks().Single();
        Assert.Equal(TaskOutcome.AwaitingGate, view.Outcome);
        Assert.Equal("look", view.CurrentStep);
        Assert.Equal(["list_tasks", "task_status", "task_changes", "list_friction", "propose_task", "hand_over", "note", "repository_state", "pass_up", "add_plan_budget"], Desk.Tools);

        await driver.DecideAsync("t", approve: true);

        Assert.Equal("approve", _desk.Room.Tasks().Single().CurrentStep);
    }
}
