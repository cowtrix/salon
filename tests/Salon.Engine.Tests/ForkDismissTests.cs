using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>What the person's "Dismiss" and "Release" lift, and which answered forks then wait on the person.</summary>
public sealed class ForkDismissTests : IDisposable
{
    private const string Key = "atlas";
    private const string Options = """[{"label":"one","leadsTo":"x","costToUndo":"none"},{"label":"two","leadsTo":"y","costToUndo":"none"}]""";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly NoteDesk _desk = new();

    public void Dispose() => _desk.Dispose();

    private ConversationState State => ConversationHost.Read(_desk.Folder);

    private static ConversationHost Host => new(null, TimeProvider.System);

    private ForkHolds Holds() => TestEngine.SimulatedForkHolds(_desk.Data, Key, _desk.Repo.Root, _desk.Repo.Source);

    private bool Stuck() => Holds().Answered().Any(hold => hold.Stuck);

    private int Waiting() => WaitRule.OpenItems(State, [.. Holds().Answered().Where(hold => hold.Stuck).Select(hold => hold.Fork.Put.Id)]);

    private async Task<string> HoldAStep()
    {
        var document = $"docs/salon/plans/{One}-a-plan.md";
        _desk.Repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _desk.Repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_desk.Repo.Root, _desk.Repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var put = await _desk.Result(Questions.Choose, "Which?", Options, "", "", "", "", "", "TST-PL-1a", "");
        Assert.False(put.Refused, put.Text);
        return State.Forks[^1].Put.Id;
    }

    private void Answer(string id) => Assert.True(ForkAnswers.Record(Host, _desk.Room.Settings, id, "a", null, ConversationState.Human, desk: true).Done);

    private void Append(TaskEvent e) => new EventStore(Path.Combine(_desk.Folder, ConversationHost.LogFile)).Append(e with { Seq = State.LastSeq + 1 });

    private void Start(int turn) => Append(new TurnStarted { Turn = turn, SessionId = "s", UpTo = State.LastSeq });

    private void Fail(int turn)
    {
        Start(turn);
        Append(new TurnFinished { Turn = turn, Succeeded = false });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("The export is dropped.")]
    public async Task A_dismissed_fork_holds_nothing_and_takes_no_answer_and_the_agent_has_a_line_to_be_told(string? reason)
    {
        var id = await HoldAStep();

        var (done, message) = ForkAnswers.Dismiss(Host, _desk.Room.Settings, id, reason);

        Assert.True(done, message);
        Assert.Empty(Holds().On("TST-PL-1a"));
        var fork = Assert.Single(State.Forks);
        Assert.Equal((ForkWithdrawn.Person, reason ?? ""), (fork.Withdrawal?.By, fork.Withdrawal?.Reason));
        Assert.False(ForkAnswers.Record(Host, _desk.Room.Settings, id, "a", null, ConversationState.Human, desk: true).Done);
        var line = Assert.Single(State.Pending, l => l.Text.Contains(id, StringComparison.Ordinal));
        Assert.Equal(ConversationState.Salon, line.From);
        // No key under which the server gives a turn of its own accord.
        Assert.DoesNotContain(State.Told, told => told.Value == line.Seq && Escalations.Wakes(told.Key));
    }

    [Fact]
    public async Task Released_work_is_no_longer_held_and_the_answer_stays_to_be_told()
    {
        var id = await HoldAStep();
        Answer(id);
        var answer = ForkHolds.AnswerLine(State, State.Forks[0]);

        var (done, message) = ForkAnswers.Release(Host, _desk.Room.Settings, id);

        Assert.True(done, message);
        Assert.Empty(Holds().On("TST-PL-1a"));
        Assert.Empty(Holds().Answered());
        Assert.Contains(State.Pending, line => line.Seq == answer);
    }

    [Fact]
    public async Task A_fork_whose_turn_failed_waits_on_the_person_until_it_is_released()
    {
        var id = await HoldAStep();
        Answer(id);
        Assert.Equal(0, Waiting());

        Fail(1);

        Assert.True(Stuck());
        Assert.Equal(1, Waiting());

        Assert.True(ForkAnswers.Release(Host, _desk.Room.Settings, id).Done);
        Assert.Equal(0, Waiting());
    }

    [Fact]
    public async Task A_turn_that_stopped_with_its_process_twice_leaves_the_fork_waiting_on_the_person()
    {
        var id = await HoldAStep();
        Answer(id);

        // The first was closed as failed by the turn that followed, which stopped in its turn.
        Fail(1);
        Start(2);

        Assert.True(Stuck());
    }

    [Fact]
    public async Task A_paused_Desk_leaves_nothing_waiting_on_the_person()
    {
        var id = await HoldAStep();
        Answer(id);

        new PauseFile(_desk.Data).Pause(_desk.Repo.Source.Open(_desk.Repo.Root, new("test", "test@localhost")), PauseNode.Desk);

        Assert.Single(Holds().Answered());
        Assert.False(Stuck());
    }
}
