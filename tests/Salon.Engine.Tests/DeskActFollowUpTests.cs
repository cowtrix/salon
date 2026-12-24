using System.Runtime.CompilerServices;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A Desk turn that salon gave on its own word and that ends well with no way for the person to act is warned of once, in the same call.</summary>
public sealed class DeskActFollowUpTests : IDisposable
{
    private readonly DeskFixture _desk = new();

    public void Dispose() => _desk.Dispose();

    private ConversationSettings Settings => _desk.Room.Settings;

    private static async IAsyncEnumerable<AgentEvent> Reply(string text, Func<Task>? beforehand = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (beforehand is not null)
        {
            await beforehand();
        }

        yield return new AgentText(text);
        yield return new AgentFinished("", true);
    }

    private Func<Task> Calling(IStepTools tools, string tool, params string[] select) => async () => await tools.CallAsync(tool, select, CancellationToken.None);

    /// <summary>Gives one turn as the server does for an escalation, and returns the provider, whose turns the script answers in order.</summary>
    private async Task<Talk.Scripted> Given(string? cause, params Func<IStepTools, TurnRequest, IAsyncEnumerable<AgentEvent>>[] turns)
    {
        IStepTools? tools = null;
        Talk.Scripted? provider = null;
        provider = new Talk.Scripted(request => turns[provider!.Turns.Count - 1](tools!, request));
        var host = TestEngine.Conversations(provider);
        tools = _desk.Room.Tools(host);
        await host.RunTurnAsync(Settings, tools, first: () => host.Say(Settings, ConversationState.Salon, "Task escalated."), wakes: () => true, needsAct: () => cause);
        return provider;
    }

    private IReadOnlyList<TaskEvent> Log => _desk.Log;

    [Fact]
    public async Task An_escalation_turn_that_ends_in_words_gets_a_second_turn_in_the_same_call_that_carries_the_warning()
    {
        var provider = await Given(ActCauses.Escalation, (_, _) => Reply("I see."), (_, _) => Reply("Still nothing."));

        Assert.Equal(2, provider.Turns.Count);
        Assert.Contains(Desk.ActWarning(), provider.Turns[1].Message);
        Assert.Equal([ActCauses.Escalation, ActCauses.Nudge], Log.OfType<TurnStarted>().Select(t => t.Cause));
        Assert.Equal(1, Log.OfType<ActNudged>().Single().Turn);
        Assert.Contains(Log.OfType<Said>(), s => s.From == ConversationState.Salon && s.Text == Desk.ActWarning());
    }

    [Fact]
    public async Task A_second_turn_that_proposes_a_task_is_offered_and_gets_no_third_turn()
    {
        var provider = await Given(ActCauses.Gate, (_, _) => Reply("Fine."), (tools, _) => Reply("Here.", Calling(tools, Desk.ProposeTask, DeskFixture.Propose())));

        Assert.Equal(2, provider.Turns.Count);
        Assert.Equal(ActOutcomeKind.Offered, _desk.State.ActOutcomes.Single().Outcome);
    }

    [Fact]
    public async Task A_second_turn_that_calls_no_action_needed_is_confirmed_with_its_line_and_gets_no_third_turn()
    {
        var provider = await Given(ActCauses.Specialist, (_, _) => Reply("Fine."), (tools, _) => Reply("Done.", Calling(tools, Desk.NoActionNeeded, "It is already merged.")));

        Assert.Equal(2, provider.Turns.Count);
        var outcome = _desk.State.ActOutcomes.Single();
        Assert.Equal((ActOutcomeKind.Confirmed, "It is already merged."), (outcome.Outcome, outcome.Line));
    }

    [Fact]
    public async Task A_second_turn_in_words_only_is_unanswered_and_gets_no_third_turn()
    {
        var provider = await Given(ActCauses.Escalation, (_, _) => Reply("Fine."), (_, _) => Reply("Still fine."));

        Assert.Equal(2, provider.Turns.Count);
        Assert.Equal(ActOutcomeKind.Unanswered, _desk.State.ActOutcomes.Single().Outcome);
        Assert.Null(_desk.State.ActGap);
    }

    [Theory]
    [InlineData(Desk.ProposeTask)]
    [InlineData(Desk.NoActionNeeded)]
    public async Task A_turn_that_already_offered_a_way_to_act_or_said_none_is_needed_gets_no_second_turn(string tool)
    {
        var provider = await Given(
            ActCauses.Escalation,
            (tools, _) => Reply("Done.", Calling(tools, tool, tool == Desk.ProposeTask ? DeskFixture.Propose() : ["Nothing to do."])));

        Assert.Single(provider.Turns);
        Assert.Empty(Log.OfType<ActNudged>());
    }

    [Fact]
    public async Task A_turn_on_the_persons_words_gets_no_second_turn()
    {
        var provider = new Talk.Scripted(_ => Reply("Hello."));
        var host = TestEngine.Conversations(provider);
        host.Say(Settings, ConversationState.Human, "hello");

        await host.RunTurnAsync(Settings, _desk.Room.Tools(host), needsAct: () => null);

        Assert.Single(provider.Turns);
        Assert.Empty(Log.OfType<ActNudged>());
    }

    [Fact]
    public async Task A_failed_turn_gets_no_second_turn_with_the_warning()
    {
        var provider = new Talk.Scripted(_ => Talk.Events(new AgentFinished("boom", false)));
        var host = TestEngine.Conversations(provider);

        await host.RunTurnAsync(Settings, _desk.Room.Tools(host), first: () => host.Say(Settings, ConversationState.Salon, "Task escalated."), wakes: () => true, needsAct: () => ActCauses.Escalation);

        Assert.Empty(Log.OfType<ActNudged>());
        Assert.DoesNotContain(Log.OfType<TurnStarted>(), t => t.Cause == ActCauses.Nudge);
    }

    [Fact]
    public async Task A_refused_no_action_needed_leaves_the_gap_and_the_follow_up_runs()
    {
        var provider = await Given(ActCauses.Escalation, (tools, _) => Reply("Done.", Calling(tools, Desk.NoActionNeeded, "  ")), (_, _) => Reply("Still."));

        Assert.Equal(2, provider.Turns.Count);
        Assert.Empty(Log.OfType<NoActionNeeded>());
    }

    [Fact]
    public async Task No_action_needed_is_refused_where_no_turn_is_open()
    {
        var result = await _desk.Result(Desk.NoActionNeeded, "Nothing to do.");

        Assert.True(result.Refused);
        Assert.Empty(Log.OfType<NoActionNeeded>());
    }

    [Fact]
    public async Task A_rerun_after_the_warning_was_written_does_not_warn_again()
    {
        var host = TestEngine.Conversations(new Talk.Scripted(_ => Reply("Fine.")));
        host.Say(Settings, ConversationState.Salon, "Task escalated.");
        var store = new EventStore(Path.Combine(Settings.Directory, ConversationHost.LogFile));
        var events = new TaskEvent[]
        {
            new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, UpTo = 1, Cause = ActCauses.Escalation },
            new TurnFinished { Turn = 1, Succeeded = true },
            new ActNudged { Turn = 1, FollowUp = 2 },
            new Said { From = ConversationState.Salon, Text = Desk.ActWarning() },
        };
        foreach (var e in events)
        {
            store.Append(e with { Seq = store.ReadAll().Count + 1, At = DateTimeOffset.UnixEpoch });
        }

        var provider = new Talk.Scripted(_ => Reply("Fine."));
        await TestEngine.Conversations(provider).RunTurnAsync(Settings, _desk.Room.Tools(host), first: () => { }, wakes: () => true, needsAct: () => null);

        Assert.Single(Log.OfType<ActNudged>());
        Assert.Single(Log.OfType<Said>(), s => s.Text == Desk.ActWarning());
        Assert.Single(provider.Turns);
    }

    [Fact]
    public async Task A_gap_left_by_an_older_turn_is_not_warned_at_a_later_turn()
    {
        var host = TestEngine.Conversations(new Talk.Scripted(_ => Reply("Fine.")));
        host.Say(Settings, ConversationState.Salon, "Task escalated.");
        var store = new EventStore(Path.Combine(Settings.Directory, ConversationHost.LogFile));
        foreach (var e in new TaskEvent[]
        {
            new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, UpTo = 1, Cause = ActCauses.Escalation },
            new TurnFinished { Turn = 1, Succeeded = true },
        })
        {
            store.Append(e with { Seq = store.ReadAll().Count + 1, At = DateTimeOffset.UnixEpoch });
        }

        Assert.Equal(1, _desk.State.ActGap?.Turn);
        host.Say(Settings, ConversationState.Human, "and now?");
        var provider = new Talk.Scripted(_ => Reply("Hello."));
        await TestEngine.Conversations(provider).RunTurnAsync(Settings, _desk.Room.Tools(host), needsAct: () => null);

        Assert.Single(provider.Turns);
        Assert.Empty(Log.OfType<ActNudged>());
    }

    [Fact]
    public async Task The_cause_of_a_turn_is_by_what_salon_has_to_tell()
    {
        Assert.Null(_desk.Room.ActCause());

        // A report of a task alone.
        await _desk.Start("done", Passing);
        await _desk.Repo.DriverWithChecks(new Salon.Providers.Fake.FakeProvider(Script(Passing))).DecideAsync("done", approve: true);
        Assert.Null(_desk.Room.ActCause());

        // The person's word, and a word held by a pause.
        _desk.Host.Say(Settings, ConversationState.Human, "hello");
        _desk.Host.Record(Settings, new OwnerTold { Key = $"{Escalations.HeldKeys}1", Line = 1 });
        Assert.Null(_desk.Room.ActCause());

        var told = _desk.Host.Say(Settings, ConversationState.Salon, "A Specialist's task waits.");
        _desk.Host.Record(Settings, new OwnerTold { Key = $"{Escalations.SpecialistKeys}x", Line = told });
        Assert.Equal(ActCauses.Specialist, _desk.Room.ActCause());

        await _desk.Start("broken", DeskFixture.Breaks);
        Assert.Equal(ActCauses.Escalation, _desk.Room.ActCause());
    }

    [Fact]
    public async Task A_gate_that_goes_to_the_desk_is_the_cause_where_nothing_escalated()
    {
        var direct = Templates.Load("direct");
        var gated = direct with
        {
            Id = "deskgate",
            Steps = [.. direct.Steps.Take(3), new Step { Id = "look", Kind = StepKind.HumanGate, GoesTo = GateTo.Desk }, .. direct.Steps.Skip(3)],
        };
        await _desk.Repo.DriverWithChecks(new Salon.Providers.Fake.FakeProvider(Script(Passing))).StartAsync(gated, new TaskOptions { TaskId = "t", DispatchedBy = Desk.Dispatcher });

        Assert.Equal(ActCauses.Gate, _desk.Room.ActCause());
    }
}
