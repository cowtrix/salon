using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.Pages;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class SentMoveTests
{
    [Fact]
    public async Task A_key_takes_no_second_move_while_one_waits_and_other_keys_are_free()
    {
        var moves = new SentMoves();
        var held = new TaskCompletionSource<CommandOutcome>();
        var first = moves.SendAsync("one", () => held.Task);

        Assert.True(moves.Waits("one"));
        Assert.Null(await moves.SendAsync("one", () => throw new InvalidOperationException("made twice")));
        Assert.False(moves.Waits("two"));
        Assert.True((await moves.SendAsync("two", () => Task.FromResult(new CommandOutcome(true, ""))))!.Done);

        held.SetResult(new CommandOutcome(false, "No."));
        await first;
        Assert.Equal("No.", moves.On("one")!.Refusal);
    }

    [Fact]
    public async Task A_command_that_throws_is_held_as_refused_and_not_as_sent()
    {
        var moves = new SentMoves();

        await moves.SendAsync("one", () => Task.FromException<CommandOutcome>(new IOException("It broke.")));

        Assert.False(moves.Waits("one"));
        Assert.Equal("It broke.", moves.On("one")!.Refusal);
    }

    [Fact]
    public async Task A_done_move_is_held_until_the_thing_it_is_on_stands_otherwise()
    {
        var moves = new SentMoves();
        var stands = "before";

        await moves.SendAsync("one", () => Task.FromResult(new CommandOutcome(true, "")), standing: () => stands);
        Assert.True(moves.On("one")!.AsSent);

        stands = "after";
        Assert.Null(moves.On("one"));
    }
}

public class SentMoveComponentTests : BunitContext
{
    private readonly FakeFeed _feed = new();
    private readonly FakeCommands _commands = new() { Pending = new TaskCompletionSource<CommandOutcome>() };

    public SentMoveComponentTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
        Services.AddSingleton<ITaskCommands>(_commands);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static List<string> Sends<T>(IRenderedComponent<T> cut) where T : Microsoft.AspNetCore.Components.IComponent =>
        [.. cut.FindAll(".sent").Select(s => s.TextContent)];

    private static void Press<T>(IRenderedComponent<T> cut, string label) where T : Microsoft.AspNetCore.Components.IComponent =>
        cut.FindAll("button").Single(b => b.TextContent.Trim() == label).Click();

    private static bool Disabled<T>(IRenderedComponent<T> cut, string label) where T : Microsoft.AspNetCore.Components.IComponent =>
        cut.FindAll("button").Single(b => b.TextContent.Trim() == label).HasAttribute("disabled");

    private void Refuse(string message) => _commands.Pending!.SetResult(new CommandOutcome(false, message));

    private IRenderedComponent<Toolbar> Decide(TaskView task) => Render<Toolbar>(p => p.Add(x => x.Task, task));

    [Fact]
    public async Task A_decision_stays_sent_through_leaving_and_coming_back_and_shows_the_refusal()
    {
        var gate = Samples.AtGate();
        var other = Samples.AtGate("20261125-0901-reviewed");
        _feed.With(gate, other);
        var cut = Decide(gate);

        Press(cut, "Approve");
        Assert.Equal(["Sent"], Sends(cut));
        Assert.True(Disabled(cut, "Approve"));

        await DisposeComponentsAsync();
        var elsewhere = Decide(other);
        Assert.Empty(Sends(elsewhere));
        Assert.False(Disabled(elsewhere, "Approve"));

        var back = Decide(gate);
        Assert.Equal(["Sent"], Sends(back));
        Assert.True(Disabled(back, "Approve"));
        Assert.True(Disabled(back, "Send back"));
        Assert.Single(_commands.Decided);

        Refuse("The gate is closed.");
        back.WaitForAssertion(() => Assert.Equal("The gate is closed.", back.Find("[role=alert]").TextContent));
        Assert.Empty(Sends(back));
        Assert.False(Disabled(back, "Approve"));
    }

    /// <summary>The gate's next opening: a new record, and another attempt made since the last.</summary>
    private static TaskView NextOpening(TaskView gate) => gate with
    {
        GateRecord = gate.GateRecord + 5,
        Steps = [gate.Steps[0] with { Attempts = [.. gate.Steps[0].Attempts, gate.Steps[0].Attempts[^1]] }, .. gate.Steps.Skip(1)],
    };

    private void Reads(IRenderedComponent<Toolbar> cut, TaskView task)
    {
        _feed.Publish(task);
        cut.Render(p => p.Add(x => x.Task, task));
    }

    private static List<string> Alerts(IRenderedComponent<Toolbar> cut) => [.. cut.FindAll("[role=alert]").Select(a => a.TextContent)];

    private IRenderedComponent<Toolbar> Refused(TaskView gate, string message)
    {
        _feed.With(gate);
        var cut = Decide(gate);
        Press(cut, "Approve");
        Refuse(message);
        cut.WaitForAssertion(() => Assert.Equal([message], Alerts(cut)));
        return cut;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_refusal_for_changed_work_stays_over_the_next_opening_of_the_gate_until_another_decision(bool answeredFirst)
    {
        var first = Samples.AtGate() with { GateRecord = 7 };
        var next = NextOpening(first);
        IRenderedComponent<Toolbar> cut;
        if (answeredFirst)
        {
            cut = Refused(first, Refusals.WorkChanged);
            Reads(cut, next);
        }
        else
        {
            _feed.With(first);
            cut = Decide(first);
            Press(cut, "Approve");
            Reads(cut, next);
            Refuse(Refusals.WorkChanged);
        }

        cut.WaitForAssertion(() => Assert.Equal([Refusals.WorkChanged], Alerts(cut)));

        await DisposeComponentsAsync();
        var back = Decide(next);
        Assert.Equal([Refusals.WorkChanged], Alerts(back));
        Assert.False(Disabled(back, "Approve"));

        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        Press(back, "Approve");
        Assert.Empty(Alerts(back));
        Assert.Equal(["Sent"], Sends(back));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_refusal_for_changed_work_ends_when_the_task_leaves_the_gate_and_does_not_come_back(bool watched)
    {
        var next = NextOpening(Samples.AtGate() with { GateRecord = 7 });
        var cut = Refused(Samples.AtGate() with { GateRecord = 7 }, Refusals.WorkChanged);
        Reads(cut, next);
        var left = next with { Outcome = TaskOutcome.Running };

        if (watched)
        {
            Reads(cut, left);
            Assert.Empty(Alerts(cut));
        }
        else
        {
            await DisposeComponentsAsync();
            _feed.Publish(left);
        }

        var again = NextOpening(next);
        _feed.Publish(again);
        Assert.Empty(Alerts(Decide(again)));
    }

    [Fact]
    public void Another_refusal_of_a_decision_is_let_go_of_when_the_gate_is_read_anew()
    {
        var first = Samples.AtGate() with { GateRecord = 7 };
        var cut = Refused(first, "The gate is closed.");

        Reads(cut, NextOpening(first));

        Assert.Empty(Alerts(cut));
    }

    [Fact]
    public void A_refusal_for_changed_work_does_not_hide_a_later_refusal_of_another_move()
    {
        var first = Samples.AtGate() with { GateRecord = 7 };
        var cut = Refused(first, Refusals.WorkChanged);
        Reads(cut, NextOpening(first));

        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        Press(cut, "Archive");
        Press(cut, "Decline and archive");
        Refuse("Not now.");

        cut.WaitForAssertion(() => Assert.Equal([Refusals.WorkChanged, "Not now."], Alerts(cut)));
    }

    private IRenderedComponent<Toolbar> Intervene(TaskView task) => Render<Toolbar>(p => p.Add(x => x.Task, task));

    [Fact]
    public async Task An_intervention_stays_sent_through_leaving_and_coming_back_and_shows_the_refusal()
    {
        var task = Samples.Escalated();
        var other = Samples.Escalated("20261125-0601-reviewed");
        _feed.With(task, other);
        var cut = Intervene(task);

        Press(cut, "Retry");
        Assert.Equal(["Sent"], Sends(cut));

        await DisposeComponentsAsync();
        Assert.Empty(Sends(Intervene(other)));
        var back = Intervene(task);
        Assert.Equal(["Sent"], Sends(back));
        Assert.True(Disabled(back, "Retry"));
        Assert.True(Disabled(back, "Decline"));
        Assert.Single(_commands.Intervened);

        Refuse("Not now.");
        back.WaitForAssertion(() => Assert.Equal("Not now.", back.Find("[role=alert]").TextContent));
        Assert.Empty(Sends(back));
        Assert.False(Disabled(back, "Retry"));
    }

    /// <summary>A task that escalated, and the retry sent to it that stopped again before the step ran: the feed's first reading, then its repeat.</summary>
    private static (TaskView Escalated, TaskView Repeated) StoppedAgain(bool attempted)
    {
        const string id = "20261125-0700-reviewed";
        var start = Samples.ToTheGate(id)[0];
        TaskEvent[] first = attempted
            ?
            [
                start,
                new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "aaaaaaaa00000000" },
                new StepFinished { StepId = "implement", Attempt = 1, Succeeded = false },
                new Escalated { StepId = "implement", Reason = "The step failed." },
            ]
            : [start, new Escalated { StepId = "implement", Reason = "No search key is set.", BeforeRun = true }];
        TaskEvent[] again =
        [
            new Retried { StepId = "implement", From = "implement", BeforeRun = true },
            new Escalated { StepId = "implement", Reason = "No search key is set.", BeforeRun = true },
        ];
        return (Samples.Build(id, first), Samples.Build(id, [.. first, .. again]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_retry_stopped_again_before_its_step_runs_is_let_go_of_once_the_repeat_is_shown(bool attempted)
    {
        var (escalated, repeated) = StoppedAgain(attempted);
        _feed.With(escalated);
        var cut = Intervene(escalated);

        Press(cut, "Retry");
        _commands.Pending!.SetResult(new CommandOutcome(true, ""));
        cut.WaitForAssertion(() => Assert.Equal("Retrying", cut.Find(".toolbar .muted").TextContent));
        Assert.DoesNotContain(cut.FindAll("button"), b => b.TextContent.Trim() == "Retry");

        Reads(cut, repeated);

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".toolbar .muted")));
        Assert.Contains(cut.FindAll("button"), b => b.TextContent.Trim() == "Retry");
        Assert.Contains(cut.FindAll("button"), b => b.TextContent.Trim() == "Decline");
    }

    private sealed class Spending : ISpendingCommands
    {
        public TaskCompletionSource<string?> Held { get; } = new();

        public int Asked { get; private set; }

        public Task<string?> AllowAsync(string repository, long tokens)
        {
            Asked++;
            return Held.Task;
        }
    }

    [Fact]
    public async Task An_allowance_stays_sent_through_leaving_and_coming_back_and_shows_the_refusal()
    {
        var spending = new Spending();
        IRenderedComponent<AllowMore> Allow(string repository) => Render<AllowMore>(p => p.Add(x => x.Commands, spending).Add(x => x.Repository, repository));
        var cut = Allow("demo");

        cut.Find("input").Change("5000");
        cut.Find("button").Click();
        Assert.Equal(["Sent"], Sends(cut));

        await DisposeComponentsAsync();
        Assert.Empty(Sends(Allow("atlas")));
        var back = Allow("demo");
        Assert.Equal(["Sent"], Sends(back));
        Assert.True(back.Find("button").HasAttribute("disabled"));
        Assert.Equal(1, spending.Asked);

        spending.Held.SetResult("No limit is set.");
        back.WaitForAssertion(() => Assert.Equal("No limit is set.", back.Find("[role=alert]").TextContent));
        Assert.Empty(Sends(back));
        Assert.Equal("5000", back.Find("input").GetAttribute("value"));
    }

    [Fact]
    public async Task A_start_stays_sent_through_leaving_and_coming_back_and_shows_the_refusal()
    {
        var cut = Render<TasksPage>();
        cut.Find("button.new-task").Click();
        cut.Find("#start-description").Change("Do the thing");
        cut.Find("form.start").Submit();
        Assert.True(cut.Find("form.start button[type=submit]").HasAttribute("disabled"));
        Assert.Equal("Sent", cut.Find("form.start .sent").TextContent);

        await DisposeComponentsAsync();
        var back = Render<TasksPage>();
        // Every New task button of the repository says so.
        Assert.NotEmpty(Sends(back));
        back.Find("button.new-task").Click();
        Assert.Equal("Do the thing", back.Find("#start-description").GetAttribute("value"));
        back.Find("form.start").Submit();
        Assert.Single(_commands.Started);

        Refuse("Say what the task is.");
        back.WaitForAssertion(() => Assert.Equal("Say what the task is.", back.Find("form.start [role=alert]").TextContent));
        Assert.Empty(Sends(back));
        Assert.False(back.Find("form.start button[type=submit]").HasAttribute("disabled"));
    }

    private sealed class Archiving : ITaskCommands
    {
        public TaskCompletionSource<CommandOutcome> Held { get; } = new();

        public int Asked { get; private set; }

        public IReadOnlyList<string> Workflows(string repository) => [];

        public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive)
        {
            Asked++;
            return Held.Task;
        }

        public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => throw new NotSupportedException();

        public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => throw new NotSupportedException();

        public Task<CommandOutcome> AddRepositoryAsync(string path) => throw new NotSupportedException();

        public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => throw new NotSupportedException();

        public Task<CommandOutcome> SendAsync(string nodeId, string text) => throw new NotSupportedException();

        public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => throw new NotSupportedException();
    }

    [Fact]
    public async Task An_archive_stays_sent_through_leaving_and_coming_back_and_shows_the_refusal()
    {
        var archiving = new Archiving();
        Services.AddSingleton<ITaskCommands>(archiving);
        var task = Samples.Approved();
        var other = Samples.Approved("20261125-0801-reviewed");
        _feed.With(task, other);
        IRenderedComponent<Toolbar> Control(TaskView of) => Render<Toolbar>(p => p.Add(x => x.Task, of));

        Press(Control(task), "Archive");
        await DisposeComponentsAsync();
        Assert.Empty(Sends(Control(other)));
        var back = Control(task);
        Assert.Equal(["Sent"], Sends(back));
        Assert.True(Disabled(back, "Archive"));
        Assert.Equal(1, archiving.Asked);

        archiving.Held.SetException(new IOException("The archive cannot be written."));
        back.WaitForAssertion(() => Assert.Equal("The archive cannot be written.", back.Find("[role=alert]").TextContent));
        Assert.Empty(Sends(back));
        Assert.False(Disabled(back, "Archive"));
    }
}

public class SentMessageUiTests : PlaneContext
{
    private const string Desk = "demo/@desk";

    private IRenderedComponent<ConversationView> View(string id, ITaskCommands commands)
    {
        var node = World.World.Find(id)! with { MayBeTalkedTo = true };
        return Render<ConversationView>(p => p.Add(x => x.Id, id).Add(x => x.Node, node).Add(x => x.Commands, commands));
    }

    private static void Say(IRenderedComponent<ConversationView> cut, string text)
    {
        cut.Find("form.say textarea").Input(text);
        cut.Find("form.say").Submit();
    }

    [Fact]
    public async Task A_message_is_listed_at_once_as_sent_through_leaving_and_coming_back_and_shows_the_refusal()
    {
        Open("questions");
        var commands = new FakeCommands { Pending = new TaskCompletionSource<CommandOutcome>() };
        var cut = View(Desk, commands);

        Say(cut, "Are you there?");
        Assert.Equal("Are you there?", cut.Find("li.unlisted p").TextContent);
        Assert.Equal("Sent", cut.Find("li.unlisted .sent").TextContent);

        await DisposeComponentsAsync();
        var agent = World.World.Nodes.Single(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true }).Id;
        var elsewhere = View(agent, commands);
        Assert.Empty(elsewhere.FindAll("li.unlisted"));
        Assert.False(elsewhere.Find("form.say textarea").HasAttribute("disabled"));

        var back = View(Desk, commands);
        Assert.Equal("Are you there?", back.Find("li.unlisted p").TextContent);
        Assert.True(back.Find("form.say textarea").HasAttribute("disabled"));
        back.Find("form.say").Submit();
        Assert.Single(commands.Sent);

        commands.Pending.SetResult(new CommandOutcome(false, "That cannot be talked to."));
        back.WaitForAssertion(() => Assert.Equal("That cannot be talked to.", back.Find("[role=alert]").TextContent));
        Assert.Empty(back.FindAll("li.unlisted"));
        Assert.Equal("Are you there?", back.Find("form.say textarea").GetAttribute("value"));
    }

    [Fact]
    public async Task A_message_the_conversation_has_come_to_hold_is_not_listed_twice()
    {
        Open("questions");
        var commands = new FakeCommands { Pending = new TaskCompletionSource<CommandOutcome>() };
        var cut = View(Desk, commands);
        Say(cut, "Only once");

        await World.SendAsync(Desk, "Only once");
        cut.Render();

        Assert.Empty(cut.FindAll("li.unlisted"));
        Assert.Single(cut.FindAll("li.mine p"), p => p.TextContent == "Only once");
        Assert.Equal("Sent", cut.Find("form.say .sent").TextContent);
    }

    [Fact]
    public async Task A_message_salon_has_taken_is_listed_as_sent_until_the_conversation_holds_it()
    {
        Open("questions");
        var cut = View(Desk, new FakeCommands());

        Say(cut, "Hello");
        Assert.Equal("Hello", cut.Find("li.unlisted p").TextContent);

        await World.SendAsync(Desk, "Hello");
        cut.Render();

        Assert.Empty(cut.FindAll(".sent"));
        Assert.Single(cut.FindAll("li.mine p"), p => p.TextContent == "Hello");
    }

    [Fact]
    public async Task An_answer_stays_sent_through_leaving_and_coming_back_and_shows_the_refusal()
    {
        Open("questions");
        var (node, item) = World.World.Nodes
            .SelectMany(n => (World.Conversation(n.Id)?.Items ?? []).Select(i => (Node: n.Id, Item: i)))
            .First(one => one.Item.Widget is AskWidget { Open: true });
        var commands = new FakeCommands { Pending = new TaskCompletionSource<CommandOutcome>() };
        var held = $"li[data-item={item.Id}]";
        IRenderedComponent<ConversationView> Opened() => View(node, commands);

        var cut = Opened();
        cut.Find($"{held} textarea").Input("Yes");
        cut.Find($"{held} form").Submit();
        Assert.Equal("Sent", cut.Find($"{held} .sent").TextContent);

        await DisposeComponentsAsync();
        var back = Opened();
        Assert.Equal("Sent", back.Find($"{held} .sent").TextContent);
        Assert.True(back.Find($"{held} textarea").HasAttribute("disabled"));
        Assert.Single(back.FindAll(".sent"));
        back.Find($"{held} form").Submit();
        Assert.Single(commands.Answered);

        commands.Pending.SetResult(new CommandOutcome(false, "It was withdrawn."));
        back.WaitForAssertion(() => Assert.Equal("It was withdrawn.", back.Find($"{held} [role=alert]").TextContent));
        Assert.Empty(back.FindAll(".sent"));
        Assert.Equal("Yes", back.Find($"{held} textarea").GetAttribute("value"));
    }
}
