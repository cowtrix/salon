using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Salon.Core;
using Salon.UI.Layout;

namespace Salon.UI.Tests;

public class BarSaysWhoTheMessageIsForTests : BunitContext
{
    private readonly ArchiveFeed _feed = new();
    private readonly RecordingCommands _commands = new();
    private readonly WorldSession _session = new();

    public BarSaysWhoTheMessageIsForTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _feed.Archived =
        [
            new TaskView { TaskId = "old-1", Description = "an old thing", Repository = "r" },
            new TaskView { TaskId = "old-2", Description = "another old thing", Repository = "r" },
        ];
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton(_session);
        Services.AddSingleton<ITaskCommands>(_commands);
        _session.Show(BarWorld.Of());
    }

    private static void Type(IRenderedComponent<CommandBar> cut, string text) => cut.Find("textarea.bar-input").Input(text);

    private static void Enter(IRenderedComponent<CommandBar> cut) => cut.Find("form.bar").Submit();

    private static string To(IRenderedComponent<CommandBar> cut) => cut.Find(".bar-to").TextContent.Trim();

    private static string Value(IRenderedComponent<CommandBar> cut) => cut.Find("textarea.bar-input").GetAttribute("value") ?? "";

    private void StopListening(IRenderedComponent<CommandBar> cut)
    {
        var field = typeof(WorldSession).GetField("Changed", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        foreach (var handler in ((Action?)field.GetValue(_session))!.GetInvocationList().Where(d => ReferenceEquals(d.Target, cut.Instance)))
        {
            _session.Changed -= (Action)handler;
        }
    }

    [Fact]
    public void Enter_on_unarchive_with_no_words_brings_nothing_back_says_so_and_still_offers_the_list()
    {
        var cut = Render<CommandBar>();
        Type(cut, "/unarchive");

        Enter(cut);

        Assert.Empty(_commands.Archives);
        Assert.Contains("failed", cut.Find(".bar-said").ClassList);
        Assert.Equal("/unarchive", Value(cut));
        Assert.Equal(2, cut.FindAll("ul.found li button").Count);

        cut.FindAll("ul.found li button")[0].Click();

        cut.WaitForAssertion(() => Assert.Equal([("r", "old-1", false)], _commands.Archives));
    }

    [Fact]
    public void A_message_is_not_sent_when_who_it_goes_to_has_changed_since_the_bar_last_named_them()
    {
        var cut = Render<CommandBar>();
        Type(cut, "hello");
        Assert.Equal("To Desk in r", To(cut));
        StopListening(cut);

        _session.Select("r/t1/a");
        Assert.Equal("To Desk in r", To(cut));
        Enter(cut);

        Assert.Empty(_commands.Sent);
        Assert.Contains("failed", cut.Find(".bar-said").ClassList);
        Assert.Equal("hello", Value(cut));
        Assert.Equal("To a in r", To(cut));

        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal([("r/t1/a", "hello")], _commands.Sent));
    }
}

public class HandOverFromTheBarTests : BunitContext
{
    private const string Desk = "r/@desk";
    private readonly ChattyFeed _feed = new();
    private readonly RecordingCommands _commands = new();
    private readonly WorldSession _session = new();

    public HandOverFromTheBarTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _feed.World = new(
            [
                .. BarWorld.Of().Nodes,
                BarWorld.Node("r/@plan", NodeKind.Plan, "r", talk: true),
                BarWorld.Node("r/@specialist", NodeKind.Specialist, "r", talk: true),
                BarWorld.Node("r/t1/board", NodeKind.Board, "r/t1", talk: true),
            ],
            []);
        Services.AddSingleton<ITaskFeed>(new ArchiveFeed());
        Services.AddSingleton<IWorldFeed>(_feed);
        Services.AddSingleton<ITaskCommands>(_commands);
        Services.AddSingleton(_session);
        _session.Show(_feed.World);
    }

    private static void Type(IRenderedComponent<CommandBar> cut, string text) => cut.Find("textarea.bar-input").Input(text);

    private static void Enter(IRenderedComponent<CommandBar> cut) => cut.Find("form.bar").Submit();

    private static bool Offers(IRenderedComponent<CommandBar> cut) => cut.FindAll("ul.commands-offered li code").Any(c => c.TextContent.StartsWith("/handover", StringComparison.Ordinal));

    private static bool HasButton(IRenderedComponent<CommandBar> cut) => cut.FindAll(".bar-chips button").Any(b => b.TextContent == "/handover");

    private void CanAct(string node) => _feed.Conversations[node] = new([]) { HandoverRefused = null };

    [Theory]
    [InlineData(Desk)]
    [InlineData("r/@plan")]
    [InlineData("r/@specialist")]
    public void Each_agent_that_can_hand_over_is_offered_it_and_asked_without_being_sent_a_message(string node)
    {
        CanAct(node);
        _session.Select(node);
        var cut = Render<CommandBar>();

        Assert.True(HasButton(cut));
        Type(cut, "/");
        Assert.True(Offers(cut));
        Type(cut, "/help");
        Assert.True(Offers(cut));
        Type(cut, "/handover keep the plan");
        Assert.StartsWith("To ", cut.Find(".bar-to").TextContent.Trim());
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal([(node, "keep the plan")], _commands.HandedOver));
        Assert.Empty(_commands.Sent);
    }

    private const string NotOne = "Only a Desk, a plan's owner or a Specialist hands over.";

    // A task's agent's and a board's conversation is one that nobody said can hand over.
    [Theory]
    [InlineData(Desk, Desk, "The agent has no session.", "The agent has no session.")]
    [InlineData("r/t1", "r/t1/a", null, NotOne)]
    [InlineData("r/t1/board", "r/t1/board", null, NotOne)]
    public void Where_it_cannot_act_it_is_not_offered_and_typed_it_gives_the_reason_and_spends_nothing(string selected, string listener, string? reason, string said)
    {
        _feed.Conversations[listener] = reason is null ? new([]) : new([]) { HandoverRefused = reason };
        _session.Select(selected);
        var cut = Render<CommandBar>();

        Assert.False(HasButton(cut));
        Type(cut, "/");
        Assert.False(Offers(cut));
        Type(cut, "/help");
        Assert.False(Offers(cut));
        Type(cut, "/handover");
        Enter(cut);

        Assert.Equal(said, cut.Find(".bar-said").TextContent.Trim());
        Assert.Empty(_commands.HandedOver);
        Assert.Empty(_commands.Sent);
    }

    [Fact]
    public void While_the_agent_answers_it_says_so_and_asks_for_nothing()
    {
        _feed.Conversations[Desk] = new([]) { Answering = true, HandoverRefused = null };
        _session.Select(Desk);
        var cut = Render<CommandBar>();

        Assert.False(HasButton(cut));
        Type(cut, "/");
        Assert.False(Offers(cut));
        Type(cut, "/handover");
        Enter(cut);

        Assert.Equal("Desk is still answering.", cut.Find(".bar-said").TextContent.Trim());
        Assert.Empty(_commands.HandedOver);
        Assert.Empty(_commands.Sent);
    }

    [Fact]
    public void It_is_not_asked_when_the_listener_has_changed_since_the_bar_last_named_them()
    {
        CanAct(Desk);
        CanAct("r/t1/a");
        _session.Select(Desk);
        var cut = Render<CommandBar>();
        Type(cut, "/handover");
        var field = typeof(WorldSession).GetField("Changed", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        foreach (var handler in ((Action?)field.GetValue(_session))!.GetInvocationList().Where(d => ReferenceEquals(d.Target, cut.Instance)))
        {
            _session.Changed -= (Action)handler;
        }

        _session.Select("r/t1/a");
        Enter(cut);

        Assert.Empty(_commands.HandedOver);
        Assert.Contains("failed", cut.Find(".bar-said").ClassList);
    }
}

/// <summary>A feed with archived tasks of its own, and a count of who listens.</summary>
internal sealed class ArchiveFeed : ITaskFeed
{
    public event Action? Changed;

    public IReadOnlyList<RepositoryView> Repositories { get; set; } = [new("r", @"C:\work\r")];

    public string? Problem => null;

    public IReadOnlyList<TaskView> Tasks { get; set; } = [];

    public IReadOnlyList<TaskView> Archived { get; set; } = [];

    public IReadOnlyList<RepositoryPlan> Plans { get; set; } = [];

    public int Listeners => Changed?.GetInvocationList().Length ?? 0;

    public TaskView? Find(string repository, string taskId) =>
        Tasks.Concat(Archived).FirstOrDefault(t => t.Repository == repository && t.TaskId == taskId);

    public Task<string?> ChangeAsync(string repository, string taskId) => Task.FromResult<string?>(null);

    public Task<string?> RecordAsync(string repository, string taskId, string fileName) => Task.FromResult<string?>(null);

    public void Publish() => Changed?.Invoke();
}

/// <summary>Commands that only write down what was asked of them.</summary>
internal sealed class RecordingCommands : ITaskCommands
{
    public List<(string Node, string Text)> Sent { get; } = [];

    public List<(string Repository, string TaskId, bool Archive)> Archives { get; } = [];

    public CommandOutcome Reply { get; set; } = new(true, "");

    public TaskCompletionSource<CommandOutcome>? Gate { get; set; }

    public IReadOnlyList<string> Workflows(string repository) => [];

    public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => Task.FromResult(Reply);

    public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => Task.FromResult(Reply);

    public Task<CommandOutcome> AddRepositoryAsync(string path) => Task.FromResult(Reply);

    public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Task.FromResult(Reply);

    /// <summary>Set, a message stays on its way until this is answered.</summary>
    public TaskCompletionSource<CommandOutcome>? Saying { get; set; }

    public List<(string Node, string Keep)> HandedOver { get; } = [];

    public Task<CommandOutcome> HandOverAsync(string nodeId, string keep)
    {
        HandedOver.Add((nodeId, keep));
        return Task.FromResult(Reply);
    }

    public Task<CommandOutcome> SendAsync(string nodeId, string text)
    {
        Sent.Add((nodeId, text));
        return Saying?.Task ?? Task.FromResult(Reply);
    }

    public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => Task.FromResult(Reply);

    public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive)
    {
        Archives.Add((repository, taskId, archive));
        return Gate?.Task ?? Task.FromResult(Reply);
    }
}

/// <summary>
/// A page's script runtime and every module it imports: it writes down what was asked of them. bUnit's own lists
/// calls by name, so what storage holds after them cannot be read from it.
/// </summary>
internal sealed class Calls : IJSRuntime, IJSObjectReference
{
    public List<(string Name, object?[] Args)> Made { get; } = [];

    /// <summary>The browser's storage.</summary>
    public Dictionary<string, string> Kept { get; } = [];

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        Made.Add((identifier, args ?? []));
        switch (identifier)
        {
            case "localStorage.getItem":
                return ValueTask.FromResult((TValue)(object)Kept.GetValueOrDefault((string)args![0]!)!);
            case "localStorage.setItem":
                Kept[(string)args![0]!] = (string)args[1]!;
                break;
            case "localStorage.removeItem":
                Kept.Remove((string)args![0]!);
                break;
        }

        return ValueTask.FromResult(typeof(TValue) == typeof(IJSObjectReference) ? (TValue)(object)this : default!);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
        InvokeAsync<TValue>(identifier, args);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

public class CommandBarTests : BunitContext
{
    private readonly ArchiveFeed _feed = new();
    private readonly RecordingCommands _commands = new();
    private readonly WorldSession _session = new();

    public CommandBarTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _feed.Tasks = [Task("t1", "first task"), Task("t2", "second task")];
        _feed.Archived = [Task("old-1", "an old thing\nmore"), Task("old-2", "another old thing")];
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton(_session);
        _session.Show(BarWorld.Of());
    }

    private static TaskView Task(string id, string description) => new() { TaskId = id, Description = description, Repository = "r" };

    private BunitNavigationManager Navigation => (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<CommandBar> Bar(bool commands = true)
    {
        if (commands)
        {
            Services.AddSingleton<ITaskCommands>(_commands);
        }

        return Render<CommandBar>();
    }

    private static void Type(IRenderedComponent<CommandBar> cut, string text) => cut.Find("textarea.bar-input").Input(text);

    private static void Enter(IRenderedComponent<CommandBar> cut) => cut.Find("form.bar").Submit();

    private static string To(IRenderedComponent<CommandBar> cut) => cut.Find(".bar-to").TextContent.Trim();

    private static string Said(IRenderedComponent<CommandBar> cut) => cut.Find(".bar-said").TextContent.Trim();

    /// <summary>A browser whose storage holds what it is given, over a reload too.</summary>
    private Calls Storage()
    {
        var browser = new Calls();
        Services.AddSingleton<IJSRuntime>(browser);
        return browser;
    }

    [Fact]
    public async Task A_half_written_line_is_back_after_a_reload()
    {
        Storage();
        var cut = Bar();
        Type(cut, "Half a li");

        await DisposeComponentsAsync();
        var reloaded = Render<CommandBar>();

        reloaded.WaitForAssertion(() => Assert.Equal("Half a li", Value(reloaded)));
    }

    [Fact]
    public void A_line_typed_before_storage_answers_stands()
    {
        var read = JSInterop.Setup<string?>("localStorage.getItem", "salon bar line");
        var cut = Bar();
        Type(cut, "Newer");

        read.SetResult("Older");

        cut.WaitForAssertion(() => Assert.Equal("Newer", Value(cut)));
    }

    [Fact]
    public async Task A_line_is_no_longer_stored_while_it_is_on_its_way_and_a_refused_one_is_stored_again()
    {
        var answer = new TaskCompletionSource<CommandOutcome>();
        _commands.Saying = answer;
        _session.Select("r/@desk");
        var browser = Storage();
        var cut = Bar();
        Type(cut, "Ship it");

        Enter(cut);
        Assert.Empty(browser.Kept);

        await cut.InvokeAsync(() => answer.SetResult(new CommandOutcome(false, "No.")));
        cut.WaitForAssertion(() => Assert.Equal("Ship it", Assert.Single(browser.Kept).Value));
    }

    [Fact]
    public async Task A_line_that_was_sent_is_not_back_after_a_reload()
    {
        _session.Select("r/@desk");
        var browser = Storage();
        var cut = Bar();
        Type(cut, "Ship it");
        Enter(cut);
        Assert.Single(_commands.Sent);
        Assert.Empty(browser.Kept);

        await DisposeComponentsAsync();
        var reloaded = Render<CommandBar>();

        Assert.Equal("", Value(reloaded));
    }

    [Fact]
    public async Task Words_typed_while_held_wait_for_the_next_hold_after_a_reload()
    {
        Storage();
        var cut = Bar();
        await cut.InvokeAsync(() => _session.HoldOnDesk("r"));
        Type(cut, "And the keyb");

        // As a reload leaves it: a new session, and the browser still has the words.
        await DisposeComponentsAsync();
        _session.Keep("r/@desk", "");
        _session.ReleaseHold();
        var reloaded = Render<CommandBar>();

        reloaded.WaitForAssertion(() => Assert.Equal("And the keyb", _session.KeptFor("r/@desk")));
        Assert.Null(_session.Held);
        Assert.Equal("", Value(reloaded));
        await reloaded.InvokeAsync(() => _session.HoldOnDesk("r"));
        reloaded.WaitForAssertion(() => Assert.Equal("And the keyb", Value(reloaded)));
    }

    [Fact]
    public async Task A_held_line_is_not_stored_while_it_is_on_its_way_or_once_sent_and_a_refused_one_is()
    {
        var browser = Storage();
        var cut = Bar();
        await cut.InvokeAsync(() => _session.HoldOnDesk("r"));
        var answer = _commands.Saying = new TaskCompletionSource<CommandOutcome>();
        Type(cut, "And the keyboard?");
        Enter(cut);
        Assert.Empty(browser.Kept);

        await cut.InvokeAsync(() => answer.SetResult(new CommandOutcome(false, "No.")));
        cut.WaitForAssertion(() => Assert.Equal("And the keyboard?", Assert.Single(browser.Kept).Value));

        _commands.Saying = null;
        Enter(cut);
        cut.WaitForAssertion(() => Assert.Empty(browser.Kept));
    }

    private static string Value(IRenderedComponent<CommandBar> cut) => cut.Find("textarea.bar-input").GetAttribute("value") ?? "";

    private static string[] Offered(IRenderedComponent<CommandBar> cut) => [.. cut.FindAll("ul.commands-offered li code").Select(c => c.TextContent)];

    private static string[] Found(IRenderedComponent<CommandBar> cut) =>
        [.. cut.FindAll("ul.found li button").Select(b => $"{b.QuerySelector(".kind")!.TextContent}|{b.QuerySelector("bdi")!.TextContent}|{b.QuerySelector(".muted")!.TextContent}")];

    private sealed class OldServer : IMachineFeed
    {
        public MachineView Machine => MachineView.Empty with { Older = new("aaaaaaaaaaaa", "bbbbbbbbbbbb") };

        public event Action? Changed
        {
            add { }
            remove { }
        }
    }

    [Fact]
    public void An_old_server_is_told_in_one_line_where_a_gate_or_a_decision_waits()
    {
        var world = new ChattyFeed();
        Services.AddSingleton<IWorldFeed>(world);
        Services.AddSingleton<IMachineFeed>(new OldServer());
        var cut = Bar();
        Assert.Empty(cut.FindAll(".older-server"));

        var at = DateTimeOffset.UnixEpoch;
        var gate = new ChooseWidget("Desk", at, "What should the gate do?", [new ChoiceOption("a", "Pass it", "It merges", "A revert")], null, "", "", false, ChooseState.Open, null, null);
        void Says(Conversation conversation, int lines)
        {
            world.Conversations["r/@desk"] = conversation;
            world.Raise();
            cut.WaitForAssertion(() => Assert.Equal(lines, cut.FindAll(".older-server").Count));
        }

        Says(new([new ConversationItem("f1", Widget: gate)]), 1);
        Says(new([new ConversationItem("f1", Widget: gate with { State = ChooseState.Chosen, Taken = "a" })]), 0);
        Says(new([]) { Drafts = [new DraftItem("d1", "r", "main", DraftActs.Message, "TST-TK-1", "A word.", at, DraftState.Open)] }, 1);
    }

    [Theory]
    [InlineData(false, false, 1)]
    [InlineData(false, true, 1)]
    [InlineData(true, false, 0)]
    public void An_old_server_is_told_to_a_plans_owner_while_its_gate_waits(bool approved, bool choiceAnswered, int lines)
    {
        var address = new Address("TST", Addresses.Plan, 1);
        var landing = new PlanLandingView("d", "The moves land.", "abcdef0123456789", Waits: true, Approved: approved);
        _feed.Plans = [new RepositoryPlan("r", new PlanView { Address = address, Title = "T", Runs = true, Landing = landing })];
        var owner = WorldView.PlanNodeId("r", address);
        var seen = WorldView.Of([new("r")], [], _feed.Plans);
        _session.Show(new WorldView([.. seen.Nodes.Select(n => n.Id == owner ? n with { MayBeTalkedTo = true } : n)], seen.Links));
        _session.Select(owner);
        var world = new ChattyFeed { World = _session.World };
        var chosen = new ChooseWidget("Owner", DateTimeOffset.UnixEpoch, "What should the gate do?", [new ChoiceOption("a", "Pass it", "It merges", "A revert")], null, "", "", false, ChooseState.Chosen, "a", null);
        world.Conversations[owner] = new(choiceAnswered ? [new ConversationItem("f1", Widget: chosen)] : []);
        Services.AddSingleton<IWorldFeed>(world);
        Services.AddSingleton<IMachineFeed>(new OldServer());

        Assert.Equal(lines, Bar().FindAll(".older-server").Count);
    }

    [Fact]
    public void An_old_server_is_told_where_the_selected_task_is_at_its_gate()
    {
        _feed.Tasks = [Task("t1", "first task") with { Outcome = TaskOutcome.AwaitingGate }];
        Services.AddSingleton<IWorldFeed>(new ChattyFeed());
        Services.AddSingleton<IMachineFeed>(new OldServer());
        var cut = Bar();
        Assert.Empty(cut.FindAll(".older-server"));

        cut.InvokeAsync(() => _session.Select("r/t1"));

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".older-server")));
    }

    [Fact]
    public void It_names_the_listener_before_anything_is_sent()
    {
        var cut = Bar();

        Assert.Equal("To Desk in r", To(cut));
        Assert.DoesNotContain("none", cut.Find(".bar-to").ClassList);

        _session.Select("r/t1");
        cut.WaitForAssertion(() => Assert.Equal("To a in r", To(cut)));
    }

    [Fact]
    public void It_says_so_when_there_is_no_listener()
    {
        _session.Select("q/t");
        var cut = Bar();

        Assert.Contains("none", cut.Find(".bar-to").ClassList);
        // A screen reader names the box from this, so it says there is no listener too.
        Assert.Contains("no one", cut.Find("textarea.bar-input").GetAttribute("aria-label"));
    }

    [Fact]
    public void A_message_goes_to_the_listener_by_its_id_and_the_bar_is_emptied()
    {
        _session.Select("r/t1/c");
        var cut = Bar();

        Type(cut, "  hello there  ");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal([("r/t1/a", "hello there")], _commands.Sent));
        Assert.Equal("", Value(cut));
        Assert.Empty(cut.FindAll(".bar-said"));
    }

    [Fact]
    public void A_message_that_is_taken_with_something_to_say_shows_it_not_as_failed_and_empties_the_bar()
    {
        _commands.Reply = new CommandOutcome(true, "Said. The Desk has not taken its turn: no model");
        var cut = Bar();

        Type(cut, "hello");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal("Said. The Desk has not taken its turn: no model", Said(cut)));
        Assert.DoesNotContain("failed", cut.Find(".bar-said").ClassList);
        Assert.Equal("", Value(cut));
    }

    [Fact]
    public void With_nothing_selected_a_message_goes_to_the_desk_of_the_current_repository()
    {
        var cut = Bar();

        Type(cut, "to the desk");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal([("r/@desk", "to the desk")], _commands.Sent));
    }

    [Fact]
    public void With_no_listener_nothing_is_sent_it_says_so_and_the_text_is_kept()
    {
        _session.Select("q/t");
        var cut = Bar();

        Type(cut, "anyone?");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Contains("failed", cut.Find(".bar-said").ClassList));
        Assert.Empty(_commands.Sent);
        Assert.Equal("anyone?", Value(cut));
    }

    [Fact]
    public void A_message_the_commands_refuse_is_shown_as_failed_and_kept()
    {
        _commands.Reply = new CommandOutcome(false, "That agent is not listening.");
        var cut = Bar();

        Type(cut, "hi");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal("That agent is not listening.", Said(cut)));
        Assert.Contains("failed", cut.Find(".bar-said").ClassList);
        Assert.Equal("hi", Value(cut));
    }

    [Fact]
    public void With_no_commands_on_the_host_it_says_it_only_shows()
    {
        var cut = Bar(commands: false);

        Type(cut, "hi");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Contains("failed", cut.Find(".bar-said").ClassList));
        Assert.Empty(_commands.Sent);
    }

    [Theory]
    [InlineData("    ")]
    public void An_empty_line_sends_nothing_and_says_nothing(string text)
    {
        var cut = Bar();

        Type(cut, text);
        Enter(cut);

        Assert.Empty(_commands.Sent);
        Assert.Empty(cut.FindAll(".bar-said"));
    }

    [Fact]
    public async Task The_bar_listens_for_changes_and_stops_when_it_goes()
    {
        var cut = Bar();
        Assert.Equal(1, _feed.Listeners);

        _session.Select("q/t");
        cut.WaitForAssertion(() => Assert.Contains("none", cut.Find(".bar-to").ClassList));

        await DisposeComponentsAsync();
        Assert.Equal(0, _feed.Listeners);
    }

    [Fact]
    public void A_stroke_lists_every_command_and_more_typed_narrows_them()
    {
        var cut = Bar();

        Type(cut, "/");
        Assert.Equal(Salon.UI.Bar.Listed().Select(c => c.Usage), Offered(cut));

        // Enter on the stroke alone is not an unknown command.
        Enter(cut);
        Assert.Empty(cut.FindAll(".bar-said"));
        Assert.Equal(Salon.UI.Bar.Listed().Select(c => c.Usage), Offered(cut));
        Assert.Equal("/", Value(cut));

        Type(cut, "/u");
        Assert.Equal(Salon.UI.Bar.Matching("/u").Select(c => c.Usage), Offered(cut));

        Type(cut, "/zz");
        Assert.Empty(Offered(cut));

        Type(cut, "plain");
        Assert.Empty(cut.FindAll("ul.bar-list"));
    }

    [Fact]
    public void Choosing_an_offered_command_writes_it_into_the_bar()
    {
        var cut = Bar();
        Type(cut, "/f");

        cut.Find("ul.commands-offered button").Click();

        Assert.Equal("/find ", Value(cut));
    }

    [Fact]
    public void Help_lists_every_command_and_keeps_the_line()
    {
        var cut = Bar();
        Type(cut, "/help");

        Assert.Equal(Salon.UI.Bar.Listed().Count, Offered(cut).Length);
        Enter(cut);

        Assert.Equal(Salon.UI.Bar.Listed().Count, Offered(cut).Length);
        Assert.Empty(_commands.Sent);
    }

    [Fact]
    public void Close_selects_nothing_and_empties_the_bar()
    {
        _session.Select("r/t1");
        var cut = Bar();

        Type(cut, "/close");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Null(_session.Selected));
        Assert.Equal("", Value(cut));
    }

    [Fact]
    public void An_unknown_command_is_refused_by_name_and_nothing_is_run()
    {
        var cut = Bar();

        Type(cut, "/bogus with words");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Contains("/bogus", Said(cut)));
        Assert.Contains("failed", cut.Find(".bar-said").ClassList);
        Assert.Empty(_commands.Sent);
        Assert.Empty(_commands.Archives);
        Assert.Equal("/bogus with words", Value(cut));
    }

    [Theory]
    [InlineData("/view list", "http://localhost/list")]
    [InlineData("/view LIST", "http://localhost/list")]
    [InlineData("/view plane", "http://localhost/plane")]
    public void View_changes_skin_by_its_name_or_its_label(string line, string uri)
    {
        var cut = Bar();

        Type(cut, line);
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal(uri, Navigation.Uri));
        Assert.Equal("", Value(cut));
    }

    // A wide window shows the column whatever is closed, so only a narrow one's address says it.
    [Theory]
    [InlineData(false, "")]
    [InlineData(true, "&column=closed")]
    public void View_keeps_the_selection_in_the_address_and_on_a_phone_a_closed_column(bool narrow, string closed)
    {
        _session.SetNarrow(narrow);
        _session.Select("r/t1");
        _session.CloseColumn();
        var cut = Bar();

        Type(cut, "/view list");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal($"http://localhost/list?at=r%2Ft1{closed}", Navigation.Uri));
    }

    [Fact]
    public void View_with_a_name_that_is_not_a_skin_is_refused_and_lists_those_there_are()
    {
        var cut = Bar();
        var before = Navigation.Uri;

        Type(cut, "/view nothing");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Contains("'nothing'", Said(cut)));
        Assert.Contains("plane", Said(cut));
        Assert.Contains("list", Said(cut));
        Assert.Equal(before, Navigation.Uri);
    }

    [Theory]
    [InlineData("r/t1")]
    [InlineData("r/t1/b/1")]
    public void Archive_archives_the_task_the_selection_is_in(string selected)
    {
        _session.Select(selected);
        _feed.Tasks = [Task("t1", "first task")];
        var cut = Bar();

        Type(cut, "/archive");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal([("r", "t1", true)], _commands.Archives));
        Assert.Contains("t1", Said(cut));
        // The person types the command that undoes it.
        Assert.Contains("/unarchive", Said(cut));
        Assert.Equal("", Value(cut));
    }

    [Fact]
    public void Archive_with_a_link_selected_archives_the_task_of_the_link_start()
    {
        _session.Select(BarWorld.Of().Links[0].Id);
        var cut = Bar();

        Type(cut, "/archive");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal([("r", "t1", true)], _commands.Archives));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("r")]
    [InlineData("r/@desk")]
    public void Archive_without_a_task_in_the_selection_asks_for_one_and_archives_nothing(string? selected)
    {
        if (selected is not null)
        {
            _session.Select(selected);
        }

        var cut = Bar();

        Type(cut, "/archive");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Contains("failed", cut.Find(".bar-said").ClassList));
        Assert.Empty(_commands.Archives);
    }

    [Fact]
    public void Archive_of_a_task_the_feed_does_not_know_archives_nothing()
    {
        _session.Select("r/t2");
        _feed.Tasks = [];
        var cut = Bar();

        Type(cut, "/archive");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Contains("failed", cut.Find(".bar-said").ClassList));
        Assert.Empty(_commands.Archives);
    }

    [Fact]
    public void A_refused_archive_is_shown_as_failed_and_the_line_kept()
    {
        _session.Select("r/t1");
        _commands.Reply = new CommandOutcome(false, "A task that is running cannot be archived.");
        var cut = Bar();

        Type(cut, "/archive");
        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal("A task that is running cannot be archived.", Said(cut)));
        Assert.Contains("failed", cut.Find(".bar-said").ClassList);
        Assert.Equal("/archive", Value(cut));
    }

    [Fact]
    public void Find_lists_what_matches_with_archived_tasks_after_the_nodes()
    {
        var cut = Bar();

        Type(cut, "/find t1");
        Assert.Equal(["Task|t1|r", "Agent|a|r", "Agent|b|r", "Attempt|1|r", "Check|c|r"], Found(cut));

        Type(cut, "/find old");
        Assert.Equal(["Archived task|an old thing|r", "Archived task|another old thing|r"], Found(cut));

        Type(cut, "/find OLD ANOTHER");
        Assert.Equal(["Archived task|another old thing|r"], Found(cut));

        Type(cut, "/find zzz");
        Assert.Empty(cut.FindAll("ul.found"));
    }

    [Fact]
    public void Picking_a_found_node_goes_to_it_on_the_skin_in_use()
    {
        var cut = Bar();
        Type(cut, "/find a");

        cut.FindAll("ul.found li button").First(b => b.QuerySelector(".kind")!.TextContent == "Agent").Click();

        Assert.Equal("http://localhost/plane?at=r%2Ft1%2Fa", Navigation.Uri);
        Assert.Equal("", Value(cut));

        Navigation.NavigateTo("/list");
        Type(cut, "/find t2");

        cut.Find("ul.found li button").Click();

        Assert.Equal("http://localhost/list?at=r%2Ft2", Navigation.Uri);
    }

    [Fact]
    public void Entering_a_find_goes_to_the_first_thing_found_and_with_nothing_found_says_so()
    {
        var cut = Bar();

        Type(cut, "/find t2");
        Enter(cut);
        Assert.Equal("http://localhost/plane?at=r%2Ft2", Navigation.Uri);

        Type(cut, "/find nothing like it");
        Enter(cut);
        cut.WaitForAssertion(() => Assert.Contains("'nothing like it'", Said(cut)));

        // With no words there is nothing to name, and it is refused all the same.
        Type(cut, "/find");
        Enter(cut);
        cut.WaitForAssertion(() => Assert.DoesNotContain("''", Said(cut)));
        Assert.Contains("failed", cut.Find(".bar-said").ClassList);
    }

    [Fact]
    public void Picking_an_archived_task_opens_its_own_page_and_does_not_unarchive_it()
    {
        var cut = Bar();
        Type(cut, "/find old-2");

        cut.Find("ul.found li button").Click();

        Assert.Equal("http://localhost/r/r/tasks/old-2", Navigation.Uri);
        Assert.Empty(_commands.Archives);
    }

    [Fact]
    public void Unarchive_lists_only_archived_tasks_and_every_one_with_no_words()
    {
        var cut = Bar();

        Type(cut, "/unarchive");
        Assert.Equal(["Archived task|an old thing|r", "Archived task|another old thing|r"], Found(cut));

        Type(cut, "/unarchive t1");
        Assert.Empty(cut.FindAll("ul.found"));

        Type(cut, "/unarchive another");
        Assert.Equal(["Archived task|another old thing|r"], Found(cut));
    }

    [Fact]
    public void Picking_under_unarchive_brings_the_task_back_and_goes_nowhere()
    {
        var cut = Bar();
        Type(cut, "/unarchive another");
        var before = Navigation.Uri;

        cut.Find("ul.found li button").Click();

        cut.WaitForAssertion(() => Assert.Equal([("r", "old-2", false)], _commands.Archives));
        Assert.Contains("old-2", Said(cut));
        Assert.Equal(before, Navigation.Uri);
        Assert.Equal("", Value(cut));
    }

    [Fact]
    public void Entering_an_unarchive_brings_back_the_first_match_and_with_none_says_so()
    {
        var cut = Bar();

        Type(cut, "/unarchive old");
        Enter(cut);
        cut.WaitForAssertion(() => Assert.Equal([("r", "old-1", false)], _commands.Archives));

        Type(cut, "/unarchive nothing");
        Enter(cut);
        cut.WaitForAssertion(() => Assert.Contains("'nothing'", Said(cut)));
        Assert.Single(_commands.Archives);
    }

    [Fact]
    public void An_unarchive_with_no_commands_on_the_host_says_it_archives_nothing()
    {
        var cut = Bar(commands: false);

        Type(cut, "/unarchive another");
        cut.Find("ul.found li button").Click();

        cut.WaitForAssertion(() => Assert.Contains("failed", cut.Find(".bar-said").ClassList));
    }
}
