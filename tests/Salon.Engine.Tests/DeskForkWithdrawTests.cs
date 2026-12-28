using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class DeskForkWithdrawTests
{
    private static ConversationState State(NoteDesk desk) => ConversationHost.Read(desk.Folder);

    private static async Task<string> Put(NoteDesk desk, object? draft = null)
    {
        var options = System.Text.Json.JsonSerializer.Serialize(new object[]
        {
            new { label = "one", leadsTo = "x", costToUndo = "none", draft },
            new { label = "two", leadsTo = "y", costToUndo = "none" },
        });
        var put = await desk.Result(Questions.Choose, "Which?", options, "", "", "");
        Assert.False(put.Refused, put.Text);
        return State(desk).Forks[^1].Put.Id;
    }

    private static (bool Done, string Message) Answer(NoteDesk desk, string id) =>
        ForkAnswers.Record(desk.Host, desk.Room.Settings, id, "a", null, ConversationState.Human);

    [Fact]
    public async Task A_withdrawn_fork_no_longer_waits_takes_no_answer_and_opens_no_draft()
    {
        using var desk = new NoteDesk();
        var gated = await desk.Repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });
        Assert.Equal(TaskOutcome.AwaitingGate, gated.Outcome);
        var id = await Put(desk, new { act = "send_back", target = "TST-TK-1", text = "Add a test." });

        var unexplained = await desk.Result(SpecialistAgent.Withdraw, id, "  ");
        var withdrawn = await desk.Result(SpecialistAgent.Withdraw, $" {id} ", "The task settled it.");
        var answered = Answer(desk, id);

        // The person reads why on the ended item, so a fork is not taken back without saying.
        Assert.True(unexplained.Refused);
        Assert.False(withdrawn.Refused, withdrawn.Text);
        Assert.False(answered.Done);
        var fork = Assert.Single(State(desk).Forks);
        Assert.False(fork.Open);
        Assert.Equal(("desk", "The task settled it."), (fork.Withdrawal?.By, fork.Withdrawal?.Reason));
        Assert.Empty(State(desk).Drafts);
    }

    [Fact]
    public async Task A_desk_takes_back_its_own_open_fork_and_is_refused_any_other_with_the_reason()
    {
        using var desk = new NoteDesk();
        Directory.CreateDirectory(desk.Folder);
        var log = new EventStore(Path.Combine(desk.Folder, ConversationHost.LogFile));
        // A fork is put under the checkout of the session, which a turn's start names. Only the conversation writes that, so it is appended here.
        async Task<string> PutUnder(string? checkout)
        {
            log.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, Quoting = checkout, Seq = log.ReadAll().Count + 1, At = DateTimeOffset.UnixEpoch });
            return await Put(desk);
        }

        var mine = await PutUnder(GateSources.CheckoutOf(desk.Repo.Root));
        var theirs = await PutUnder("elsewhere");
        var answered = await PutUnder(null);
        Assert.True(Answer(desk, answered).Done);

        var taken = await desk.Result(SpecialistAgent.Withdraw, mine, "Settled.");

        Assert.False(taken.Refused, taken.Text);
        foreach (var (id, reason) in new[]
        {
            (mine, "withdrawn already"), (theirs, "another checkout"), (answered, "is answered"), ("TST-PR-999", "no question or choice"),
        })
        {
            var refused = await desk.Result(SpecialistAgent.Withdraw, id, "Settled.");
            Assert.True(refused.Refused, id);
            Assert.Contains(reason, refused.Text, StringComparison.Ordinal);
        }

        Assert.True(State(desk).Forks.Single(f => f.Put.Id == theirs).Open);
    }
}
