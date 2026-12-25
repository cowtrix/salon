using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>Commands that write down the drafts asked of them, and answer as told.</summary>
internal sealed class DraftCommands : ITaskCommands
{
    public List<(string Id, string Text)> Sent { get; } = [];
    public List<string> Dismissed { get; } = [];
    public List<(string Id, string Text)> Returned { get; } = [];
    public List<string> Chosen { get; } = [];
    public CommandOutcome Reply { get; set; } = new(true, "");

    public IReadOnlyList<string> Workflows(string repository) => [];

    public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => Task.FromResult(Reply);

    public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => Task.FromResult(Reply);

    public Task<CommandOutcome> AddRepositoryAsync(string path) => Task.FromResult(Reply);

    public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Task.FromResult(Reply);

    public Task<CommandOutcome> SendAsync(string nodeId, string text) => Task.FromResult(Reply);

    public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text)
    {
        Chosen.Add($"{itemId}:{option}");
        return Task.FromResult(Reply);
    }

    public Task<CommandOutcome> SendDraftAsync(string nodeId, string draftId, string text)
    {
        Sent.Add((draftId, text));
        return Task.FromResult(Reply);
    }

    public Task<CommandOutcome> DismissDraftAsync(string nodeId, string draftId)
    {
        Dismissed.Add(draftId);
        return Task.FromResult(Reply);
    }

    public Task<CommandOutcome> ReturnDraftAsync(string nodeId, string draftId, string text)
    {
        Returned.Add((draftId, text));
        return Task.FromResult(Reply);
    }
}

public class DraftItemTests : BunitContext
{
    private static readonly DateTimeOffset Stamp = new(2026, 12, 22, 9, 0, 0, TimeSpan.Zero);
    private static readonly WorldNode DeskNode = new() { Id = "r/@desk", Kind = NodeKind.Desk, Label = "Desk", Repository = "r", MayBeTalkedTo = true };

    private readonly DraftCommands _commands = new();
    private readonly WorldSession _session = new();
    private readonly AnsweringInConversationTests.ChangingConversationFeed _feed = new(new Conversation([]));

    public DraftItemTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(_session);
        Services.AddSingleton<IWorldFeed>(_feed);
    }

    private static DraftItem Draft(string id = "d1", string act = DraftActs.SendBack, string text = "Say it plainly.", DraftState state = DraftState.Open, string checkout = "c1") =>
        new(id, "r", checkout, act, "SAL-TK-5", text, Stamp, state);

    private IRenderedComponent<ConversationView> Show(params DraftItem[] drafts)
    {
        _feed.Now = new Conversation([]) { Drafts = drafts };
        return Render<ConversationView>(p => p.Add(x => x.Id, "r/@desk").Add(x => x.Node, DeskNode).Add(x => x.Commands, _commands).Add(x => x.Docked, true).Add(x => x.Writes, false));
    }

    private static string[] Buttons(IRenderedComponent<ConversationView> cut) => [.. cut.FindAll(".widget.draft .commands button").Select(b => b.TextContent.Trim())];

    private static IElement Button(IRenderedComponent<ConversationView> cut, string name) =>
        cut.FindAll(".widget.draft .commands button").Single(b => b.TextContent.Trim() == name);

    private static string Value(IElement box) => box.GetAttribute("value") ?? "";

    private static string StoredKey(string id = "d1", string checkout = "c1") => $"salon draft r {checkout} {id}";

    [Theory]
    [InlineData(DraftActs.SendBack, "Send back")]
    [InlineData(DraftActs.SendBackLanding, "Send back")]
    [InlineData(DraftActs.Retry, "Retry with a note")]
    [InlineData(DraftActs.Message, "Send")]
    public void The_send_button_is_named_for_the_act_between_Return_to_Desk_and_Dismiss(string act, string label)
    {
        var cut = Show(Draft(act: act));

        Assert.Equal(["Return to Desk", label, "Dismiss"], Buttons(cut));
    }

    [Fact]
    public void Each_button_is_named_for_its_draft_so_that_two_open_drafts_have_no_two_buttons_alike()
    {
        var cut = Show(Draft("d1"), Draft("d2", DraftActs.Message));

        var names = cut.FindAll(".widget.draft .commands button").Select(b => b.GetAttribute("aria-label")).ToArray();

        Assert.Equal(names.Length, names.Distinct().Count());
        Assert.All(names, n => Assert.Contains("SAL-TK-5", n));
    }

    [Fact]
    public void Return_to_Desk_is_enabled_only_while_the_text_differs_from_the_Desks()
    {
        var cut = Show(Draft());
        Assert.True(Button(cut, "Return to Desk").HasAttribute("disabled"));

        cut.Find("textarea.draft-text").Input("Say it plainly, and kindly.");
        Assert.False(Button(cut, "Return to Desk").HasAttribute("disabled"));

        cut.Find("textarea.draft-text").Input("Say it plainly.");
        Assert.True(Button(cut, "Return to Desk").HasAttribute("disabled"));
    }

    [Fact]
    public void An_edited_text_is_what_is_sent()
    {
        var cut = Show(Draft());
        cut.Find("textarea.draft-text").Input("Changed.");

        Button(cut, "Send back").Click();

        cut.WaitForAssertion(() => Assert.Equal([("d1", "Changed.")], _commands.Sent));
        Assert.Empty(cut.FindAll(".widget.draft .commands button"));
    }

    [Theory]
    [InlineData(DraftState.Replaced)]
    [InlineData(DraftState.Moved)]
    [InlineData(DraftState.Dismissed)]
    [InlineData(DraftState.Withdrawn)]
    public void An_ended_draft_has_no_buttons_and_its_text_stays_to_copy(DraftState state)
    {
        var cut = Show(Draft(state: state));

        cut.Find("li[data-item=d1] button[aria-expanded=false]").Click();

        Assert.Empty(Buttons(cut));
        Assert.True(cut.Find("textarea.draft-text").HasAttribute("readonly"));
        Assert.Empty(_commands.Sent);
    }

    [Fact]
    public void A_sent_draft_is_one_line_with_no_text_area_or_buttons()
    {
        var cut = Show(Draft(state: DraftState.Sent));

        Assert.Empty(cut.FindAll("textarea"));
        Assert.Empty(Buttons(cut));
        Assert.Contains("Sent", cut.Find(".draft-sent").TextContent);
    }

    [Fact]
    public void A_refusal_is_shown_on_the_item_and_the_text_stays_as_edited()
    {
        _commands.Reply = new CommandOutcome(false, "The task's gate was opened again since the draft was written, so it is not sent.");
        var cut = Show(Draft());
        cut.Find("textarea.draft-text").Input("My version.");

        Button(cut, "Send back").Click();

        cut.WaitForAssertion(() => Assert.Contains("opened again", cut.Find(".widget.draft [role=alert]").TextContent));
        Assert.Equal("My version.", Value(cut.Find("textarea.draft-text")));
        Assert.Equal(["Return to Desk", "Send back", "Dismiss"], Buttons(cut));
    }

    [Fact]
    public void Enter_in_the_text_makes_a_new_line_and_sends_nothing()
    {
        var cut = Show(Draft());

        // The box has no key handler at all, so Enter is left to the browser, which makes a new line.
        Assert.Throws<MissingEventHandlerException>(() => cut.Find("textarea.draft-text").KeyDown(Key.Enter));
        cut.Find("textarea.draft-text").Input("one\ntwo");

        Assert.Empty(_commands.Sent);
        Assert.Equal("one\ntwo", Value(cut.Find("textarea.draft-text")));
        Assert.Empty(cut.FindAll("form textarea.draft-text"));
    }

    [Fact]
    public void An_edit_is_kept_over_a_new_selection_a_Desk_reply_and_a_reload()
    {
        var cut = Show(Draft());
        cut.Find("textarea.draft-text").Input("My version.");
        Assert.Contains(JSInterop.Invocations, i => i.Identifier == "localStorage.setItem" && (string)i.Arguments[0]! == StoredKey() && (string)i.Arguments[1]! == "My version.");

        // A reply from the Desk redraws the conversation.
        _feed.Now = new Conversation([new ConversationItem("m1", new WorldMessage("Desk", "Noted.", Stamp, false))]) { Drafts = [Draft()] };
        cut.Render();
        Assert.Equal("My version.", Value(cut.Find("textarea.draft-text")));

        // A change of selection takes the conversation off the page, and a later one draws it anew.
        cut.Dispose();
        var again = Show(Draft());
        Assert.Equal("My version.", Value(again.Find("textarea.draft-text")));

        // A reload holds nothing of the session; the browser's storage holds the edit.
        again.Dispose();
        _session.DraftEdits.Clear();
        JSInterop.Setup<string?>("localStorage.getItem", StoredKey()).SetResult("My version.");
        var reloaded = Show(Draft());
        reloaded.WaitForAssertion(() => Assert.Equal("My version.", Value(reloaded.Find("textarea.draft-text"))));
    }

    [Fact]
    public void A_new_draft_shows_the_Desks_new_text_and_the_replaced_one_keeps_the_edits()
    {
        _session.DraftEdits[StoredKey("d1")] = "My version of the first.";
        var cut = Show(Draft("d1", state: DraftState.Replaced), Draft("d2", text: "Second try."));
        cut.Find("li[data-item=d1] button[aria-expanded=false]").Click();

        var boxes = cut.FindAll("textarea.draft-text");
        Assert.Equal(["Second try.", "My version of the first."], boxes.Select(Value));
        Assert.Equal(["Return to Desk", "Send back", "Dismiss"], Buttons(cut));
    }

    [Fact]
    public void Another_checkouts_stored_edit_is_not_read_for_this_one()
    {
        JSInterop.Setup<string?>("localStorage.getItem", StoredKey(checkout: "c2")).SetResult("Their edit.");

        var cut = Show(Draft(checkout: "c1"));
        cut.WaitForAssertion(() => Assert.Contains(JSInterop.Invocations, i => i.Identifier == "localStorage.getItem" && (string)i.Arguments[0]! == StoredKey()));

        Assert.Equal("Say it plainly.", Value(cut.Find("textarea.draft-text")));
    }

    [Fact]
    public void Sending_or_dismissing_removes_the_stored_edit()
    {
        var cut = Show(Draft());
        cut.Find("textarea.draft-text").Input("Changed.");

        Button(cut, "Dismiss").Click();

        cut.WaitForAssertion(() => Assert.Contains(JSInterop.Invocations, i => i.Identifier == "localStorage.removeItem" && (string)i.Arguments[0]! == StoredKey()));
        Assert.DoesNotContain(StoredKey(), _session.DraftEdits.Keys);
    }

    [Fact]
    public void Taking_a_fork_option_that_carries_a_draft_says_so_and_opens_the_draft_with_focus_in_its_text()
    {
        var fork = new ChooseWidget("Desk", Stamp, "What should the gate do?",
            [new ChoiceOption("back", "Send it back", "The step runs again", "Cheap") { DraftId = "d1" }, new ChoiceOption("pass", "Pass it", "It merges", "A revert")],
            "back", "", "", false, ChooseState.Open, null, null);
        _feed.Now = new Conversation([new ConversationItem("f1", Widget: fork)]);
        var cut = Render<ConversationView>(p => p.Add(x => x.Id, "r/@desk").Add(x => x.Node, DeskNode).Add(x => x.Commands, _commands).Add(x => x.Docked, true).Add(x => x.Writes, false));
        Assert.Single(cut.FindAll(".option .tag"), t => t.TextContent == "Opens a draft");

        cut.Find("button[aria-label='Take the option Send it back']").Click();
        cut.WaitForAssertion(() => Assert.Equal(["f1:back"], _commands.Chosen));
        _feed.Now = new Conversation([]) { Drafts = [Draft()] };
        cut.Render();

        cut.WaitForAssertion(() => JSInterop.VerifyFocusAsyncInvoke());
        Assert.Null(_session.DraftToFocus);
    }
}
