using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>An escalation of a task the Desk dispatched gives the Desk a turn; nothing else salon alone has to tell does.</summary>
public sealed class DeskEscalationTests : IDisposable
{
    private readonly DeskFixture _desk = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _desk.Dispose();
        _sessions.Dispose();
    }

    private FakeProvider Fake(params FakeReply[] replies) => new(new FakeScript { Sessions = _sessions.Path, Replies = [.. replies] });

    // As `salon desk turn` gives a turn.
    private Task<bool> Turn(ConversationHost host) =>
        host.RunTurnAsync(_desk.Room.Settings, first: () => _desk.Room.ReportTasks(host), wakes: _desk.Room.EscalationDue);

    [Fact]
    public async Task An_escalation_of_a_task_the_desk_dispatched_gives_a_turn_that_begins_with_the_report()
    {
        await _desk.Start("t", DeskFixture.Breaks);
        var provider = Fake();

        Assert.True(await Turn(TestEngine.Conversations(provider)));

        var message = Assert.Single(provider.Turns).Message;
        Assert.Contains("[Salon]\n  Task `TST-TK-1`: escalated.", message);
        Assert.Equal([("t", "escalated")], _desk.State.Reported.Select(r => (r.TaskId, r.Standing)));
        Assert.Null(_desk.State.OpenTurn);
    }

    [Fact]
    public async Task An_escalation_of_a_task_the_human_started_gives_no_turn()
    {
        await _desk.Start("mine", DeskFixture.Breaks, dispatchedBy: "");
        var provider = Fake();

        Assert.False(await Turn(TestEngine.Conversations(provider)));

        Assert.Empty(provider.Turns);
        Assert.Empty(_desk.Log);
    }

    [Fact]
    public async Task A_task_that_stopped_for_budget_gives_no_turn()
    {
        await _desk.Start("poor", Passing with { InputTokens = 60, OutputTokens = 40 }, budget: 50);
        var provider = Fake();

        Assert.False(await Turn(TestEngine.Conversations(provider)));

        Assert.Empty(provider.Turns);
        Assert.Empty(_desk.Log);
    }

    [Fact]
    public async Task A_task_that_completed_gives_no_turn()
    {
        await _desk.Start("done", Passing);
        await _desk.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).DecideAsync("done", approve: true);
        var provider = Fake();

        Assert.False(await Turn(TestEngine.Conversations(provider)));

        Assert.Empty(provider.Turns);
        Assert.Empty(_desk.Log);
    }

    [Fact]
    public async Task The_same_escalation_is_not_given_twice_even_by_a_new_process()
    {
        await _desk.Start("t", DeskFixture.Breaks);
        var provider = Fake();
        Assert.True(await Turn(TestEngine.Conversations(provider)));

        Assert.False(await Turn(TestEngine.Conversations(provider)));
        Assert.False(await Turn(TestEngine.Conversations(Fake())));

        Assert.Single(provider.Turns);
        Assert.Single(_desk.State.Lines, l => l.From == ConversationState.Salon);
    }

    [Fact]
    public async Task A_second_escalation_after_a_send_back_is_given_a_turn()
    {
        var driver = _desk.Repo.DriverWithChecks(new FakeProvider(Script(DeskFixture.Breaks)));
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", DispatchedBy = Desk.Dispatcher });
        var provider = Fake();
        Assert.True(await Turn(TestEngine.Conversations(provider)));

        await driver.RetryAsync("t");

        Assert.True(await Turn(TestEngine.Conversations(provider)));
        Assert.Equal(2, provider.Turns.Count);
        Assert.Equal(2, _desk.State.Reported.Count);
    }

    [Fact]
    public async Task An_escalation_during_an_open_turn_waits_for_it_and_a_second_turn_at_once_is_refused()
    {
        await _desk.Start("t", DeskFixture.Breaks);
        Directory.CreateDirectory(_desk.Room.Settings.Directory);
        using (TaskLock.Take(_desk.Room.Settings.Directory, "conversation"))
        {
            await Assert.ThrowsAsync<SalonSetupException>(() => Turn(TestEngine.Conversations(Fake())));
            Assert.Empty(_desk.State.Reported);
        }

        var provider = Fake();
        Assert.True(await Turn(TestEngine.Conversations(provider)));
        Assert.Single(provider.Turns);
    }

    [Fact]
    public async Task A_failed_turn_on_an_escalation_is_not_tried_again_by_itself_and_the_next_message_tells_it()
    {
        await _desk.Start("t", DeskFixture.Breaks);
        var failing = Fake(new FakeReply { Say = "no answer", Succeeded = false });

        Assert.True(await Turn(TestEngine.Conversations(failing)));
        Assert.NotNull(_desk.State.LastProblem);

        Assert.False(await Turn(TestEngine.Conversations(failing)));
        Assert.Single(failing.Turns);

        _desk.Host.Say(_desk.Room.Settings, ConversationState.Human, "try again");
        var provider = Fake();
        Assert.True(await Turn(TestEngine.Conversations(provider)));
        Assert.Contains("Task `TST-TK-1`: escalated.", Assert.Single(provider.Turns).Message);
    }
}
