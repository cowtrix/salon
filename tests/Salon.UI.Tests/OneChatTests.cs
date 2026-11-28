using System.Reflection;
using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Layout;
using Salon.UI.World;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

/// <summary>A world feed that holds the conversations a test gives it, and counts who listens.</summary>
internal sealed class ChattyFeed : IWorldFeed
{
    public event Action? Changed;

    public WorldView World { get; set; } = BarWorld.Of();

    public string? Notice => null;

    public Dictionary<string, Conversation> Conversations { get; } = [];

    public int Listeners => Changed?.GetInvocationList().Length ?? 0;

    public DeskDetail? Desk(string nodeId) => null;

    public BoardDetail? Board(string nodeId) => null;

    public Conversation? Conversation(string id) => Conversations.GetValueOrDefault(id);

    public void Raise() => Changed?.Invoke();
}

internal static class OneChat
{
    public static readonly DateTimeOffset At = new(2026, 11, 27, 9, 0, 0, TimeSpan.Zero);

    public static Conversation Said(params string[] texts) =>
        new([.. texts.Select((t, n) => new ConversationItem($"m{n + 1}", new WorldMessage("them", t, At)))]);

    public static ProposalWidget Proposal(string name = "Fix the login") =>
        new("Desk", At, name, "Do the thing", "direct", 50_000, "alongside", "nothing else is near", ProposalState.Open, null, "");

    public static AskWidget Ask(string question) => new("a", At, question, "", "", AskState.Open, []);

    public static int Handlers(object owner, string eventName) =>
        ((Delegate?)owner.GetType().GetField(eventName, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(owner))?.GetInvocationList().Length ?? 0;
}

/// <summary>The bar's panel: what it holds, what it shows beside the box, and what it will not do twice.</summary>
public class OneChatBarTests : BunitContext
{
    private readonly ArchiveFeed _tasks = new();
    private readonly ChattyFeed _feed = new();
    private readonly FakeCommands _commands = new();
    private readonly WorldSession _session = new();

    public OneChatBarTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(_tasks);
        Services.AddSingleton(_session);
        _session.Show(_feed.World);
        _feed.Conversations["r/@desk"] = OneChat.Said("desk words");
        _feed.Conversations["r/t1/a"] = OneChat.Said("agent words", "more agent words");
    }

    private IRenderedComponent<CommandBar> Open(bool feed = true, bool commands = true)
    {
        if (feed)
        {
            Services.AddSingleton<IWorldFeed>(_feed);
        }

        if (commands)
        {
            Services.AddSingleton<ITaskCommands>(_commands);
        }

        return Render<CommandBar>();
    }

    private static void Type(IRenderedComponent<CommandBar> cut, string text) => cut.Find("textarea.bar-input").Input(text);

    private static void Submit(IRenderedComponent<CommandBar> cut) => cut.Find("form.bar").Submit();

    private static string Box(IRenderedComponent<CommandBar> cut) => cut.Find("textarea.bar-input").GetAttribute("value") ?? "";

    private static string[] Chips(IRenderedComponent<CommandBar> cut) => [.. cut.FindAll(".bar-chips button code").Select(c => c.TextContent)];

    private static string Panel(IRenderedComponent<CommandBar> cut) => cut.Find(".bar-panel").TextContent;

    // A1

    [Fact]
    public void The_wrap_holds_a_stand_in_and_a_sibling_panel_with_the_form_in_it_and_no_form_is_inside_the_form()
    {
        _feed.Conversations["r/@desk"] = new Conversation([new ConversationItem("P1", Widget: OneChat.Proposal())]);
        var cut = Open();

        var wrap = cut.Find("div.bar-wrap");
        Assert.Equal(["button", "div"], wrap.Children.Select(c => c.LocalName));
        Assert.Equal(["bar-fake", "bar-panel"], wrap.Children.Select(c => c.ClassList.First()));
        Assert.True(wrap.Children[0].HasAttribute("data-bar-open"));
        Assert.Equal("button", wrap.Children[0].GetAttribute("type"));
        Assert.NotNull(cut.Find(".bar-panel > form.bar"));
        Assert.Empty(cut.FindAll("form.bar form"));
        Assert.Empty(cut.FindAll("form.bar .bar-panel"));
        Assert.Empty(cut.FindAll("form.bar form.say"));
        Assert.NotEmpty(cut.FindAll(".bar-panel li[data-item=P1] form"));
        Assert.Single(cut.FindAll("form.bar"));
        Assert.Empty(cut.FindAll(".bar-panel section.conversation > form.say"));
    }

    [Fact]
    public void The_panel_holds_the_listeners_conversation_with_no_box_of_its_own_and_a_log()
    {
        var cut = Open();

        var section = cut.Find(".bar-panel section.conversation.docked");
        Assert.Equal("Conversation with Desk", section.GetAttribute("aria-label"));
        Assert.Equal("log", section.QuerySelector(".said-scroll")!.GetAttribute("role"));
        Assert.Contains("desk words", section.TextContent);
        Assert.Empty(cut.FindAll("form.say"));
        Assert.Equal("Desk", cut.Find(".bar-panel-head .bar-target li[aria-current]").TextContent);
        Assert.Single(cut.FindAll(".bar-panel-head .bar-target button"));
    }

    [Fact]
    public void The_panel_shows_the_conversation_of_the_new_listener_after_the_selection_changes()
    {
        var cut = Open();
        Assert.Contains("desk words", Panel(cut));

        _session.Select("r/t1/a");

        cut.WaitForAssertion(() => Assert.Equal("Conversation with a", cut.Find(".bar-panel section.conversation").GetAttribute("aria-label")));
        Assert.Contains("agent words", Panel(cut));
        Assert.DoesNotContain("desk words", Panel(cut));
        Assert.Equal(2, cut.FindAll(".bar-panel ol.said li").Count);
        Assert.Equal("a", cut.Find(".bar-panel-head .bar-target li[aria-current]").TextContent);
        Assert.Equal(2, cut.FindAll(".bar-panel-head .bar-target button").Count);

        _session.Select("r/@desk");

        cut.WaitForAssertion(() => Assert.Contains("desk words", Panel(cut)));
        Assert.DoesNotContain("agent words", Panel(cut));
    }

    [Fact]
    public void With_no_listener_the_panel_says_to_select_one_and_holds_no_conversation()
    {
        _session.Select("q/t");
        var cut = Open();

        Assert.Equal("Select an agent or a Desk", cut.Find(".bar-fake > .bar-to").GetAttribute("data-tip"));
        Assert.Empty(cut.FindAll(".bar-panel section.conversation"));
        Assert.Equal("", cut.Find(".bar-panel-head .bar-target").TextContent.Trim());
    }

    [Fact]
    public void Without_a_world_feed_the_bar_still_draws_and_sends_but_holds_no_conversation()
    {
        var cut = Open(feed: false);

        Assert.Empty(cut.FindAll(".bar-panel section.conversation"));
        Assert.Empty(cut.FindAll(".bar-state"));
        Assert.Equal("To Desk in r", cut.Find(".bar-to").TextContent.Trim());

        Type(cut, "hello");
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Equal([("r/@desk", "hello")], _commands.Sent));
        _session.Select("r/t1/a");
        cut.WaitForAssertion(() => Assert.Equal("To a in r", cut.Find(".bar-to").TextContent.Trim()));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/fi")]
    [InlineData("/help")]
    public void A_line_that_begins_with_a_stroke_gives_the_panel_to_the_commands_and_not_the_conversation(string line)
    {
        var cut = Open();
        Type(cut, line);

        Assert.Empty(cut.FindAll(".bar-panel section.conversation"));
        Assert.NotEmpty(cut.FindAll(".bar-panel ul.commands-offered li"));
        Assert.Empty(cut.FindAll("form.bar ul"));
        Assert.Equal("Commands", cut.Find(".bar-panel-head .bar-target").TextContent.Trim());

        Type(cut, "");

        Assert.NotNull(cut.Find(".bar-panel section.conversation"));
        Assert.Empty(cut.FindAll("ul.commands-offered"));
    }

    [Fact]
    public void What_a_find_found_is_listed_in_the_panel_and_picking_it_goes_there()
    {
        var cut = Open();
        Type(cut, "/find t1");

        Assert.Empty(cut.FindAll(".bar-panel section.conversation"));
        Assert.Empty(cut.FindAll("ul.commands-offered"));
        Assert.NotEmpty(cut.FindAll(".bar-panel ul.found li"));
        Assert.Empty(cut.FindAll("form.bar ul"));
    }

    [Fact]
    public void Choosing_a_command_from_the_list_fills_the_box_and_runs_nothing()
    {
        var cut = Open();
        Type(cut, "/");

        cut.FindAll("ul.commands-offered li button").First(b => b.TextContent.Contains("/find")).Click();

        Assert.Equal("/find ", Box(cut));
        Assert.Empty(_commands.Sent);
    }

    [Fact]
    public void A_command_run_from_the_panel_is_said_in_the_panel_and_a_close_empties_the_selection_and_the_box()
    {
        _session.Select("r/t1/a");
        var cut = Open();

        Type(cut, "/nonsense");
        Submit(cut);

        Assert.Equal("There is no command /nonsense. /help lists them.", cut.Find(".bar-panel .bar-said.failed").TextContent);
        Assert.Empty(cut.FindAll("form.bar .bar-said"));
        Assert.Equal("/nonsense", Box(cut));

        Type(cut, "/close");
        Submit(cut);

        Assert.Null(_session.Selected);
        Assert.Equal("", Box(cut));
        Assert.Empty(_commands.Sent);
    }

    [Fact]
    public void A_message_sent_is_not_said_in_the_panel_and_a_refusal_is_and_keeps_the_text()
    {
        var cut = Open();

        Type(cut, "hello");
        Submit(cut);
        cut.WaitForAssertion(() => Assert.Equal("", Box(cut)));
        Assert.Empty(cut.FindAll(".bar-said"));

        _commands.Answer = new CommandOutcome(false, "Not now.");
        Type(cut, "again");
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Equal("Not now.", cut.Find(".bar-panel .bar-said.failed").TextContent));
        Assert.Equal("again", Box(cut));
    }

    // A2

    [Fact]
    public void The_server_draws_the_panel_without_deciding_whether_it_is_open_and_only_the_pin_is_its_own()
    {
        var cut = Open();

        var wrap = cut.Find(".bar-wrap");
        Assert.False(wrap.HasAttribute("data-open"));
        Assert.DoesNotContain("pinned", wrap.ClassList);
        Assert.Equal("false", cut.Find("button.pin").GetAttribute("aria-pressed"));
        Assert.Equal("button", cut.Find("button.pin").GetAttribute("type"));
        var shut = cut.Find(".bar-panel > .bar-panel-head button.shut");
        Assert.True(shut.HasAttribute("data-bar-close"));
        Assert.Equal("button", shut.GetAttribute("type"));
        Assert.Equal("Close", shut.GetAttribute("aria-label"));

        cut.Find("button.pin").Click();

        Assert.Contains("pinned", cut.Find(".bar-wrap").ClassList);
        Assert.Equal("true", cut.Find("button.pin").GetAttribute("aria-pressed"));
        Assert.False(cut.Find(".bar-wrap").HasAttribute("data-open"));

        Type(cut, "typing");
        _feed.Raise();
        Assert.Contains("pinned", cut.Find(".bar-wrap").ClassList);

        cut.Find("button.pin").Click();
        Assert.DoesNotContain("pinned", cut.Find(".bar-wrap").ClassList);

        cut.Find("button.pin").Click();
        cut.Find("button.shut").Click();
        Assert.DoesNotContain("pinned", cut.Find(".bar-wrap").ClassList);
        Assert.Equal("false", cut.Find("button.pin").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void The_stylesheet_shows_the_panel_only_while_open_or_pinned_and_never_by_focus_within()
    {
        var css = Sources.Wwwroot("salon.css");

        var base_ = Regex.Match(css, @"(?m)^\.bar-panel \{([^}]*)\}");
        Assert.True(base_.Success);
        Assert.Contains("display: none;", base_.Groups[1].Value);

        var shown = Regex.Matches(css, @"(?m)^([^{}\n]*\.bar-panel[^{}\n]*)\{([^}]*display:\s*flex[^}]*)\}").Where(m => m.Groups[1].Value.Contains("data-open", StringComparison.Ordinal)).ToList();
        var rule = Assert.Single(shown);
        var selectors = rule.Groups[1].Value.Split(',').Select(s => s.Trim()).ToList();
        Assert.Equal([".bar-wrap[data-open] .bar-panel", ".bar-wrap.pinned .bar-panel"], selectors);
        Assert.DoesNotContain(".bar-wrap:focus-within .bar-panel", css);
        Assert.DoesNotContain(css.Split((char)10), l => l.Contains(":focus-within", StringComparison.Ordinal) && l.Contains(".bar-panel", StringComparison.Ordinal));
        Assert.DoesNotContain("hover", css[css.IndexOf(".bar-wrap[data-open]", StringComparison.Ordinal)..].Split('\n')[0]);
    }

    // A3

    [Fact]
    public void The_commands_that_apply_are_buttons_in_the_panels_toolbar_whatever_is_in_the_box()
    {
        var cut = Open();

        Assert.Equal(["/find", "/unarchive", "/view"], Chips(cut));
        Assert.All(cut.FindAll(".bar-chips button"), b => Assert.Equal("button", b.GetAttribute("type")));
        Assert.NotNull(cut.Find(".bar-panel > .bar-panel-head > .bar-chips"));

        Type(cut, "hello");
        Assert.Equal(["/find", "/unarchive", "/view"], Chips(cut));

        Type(cut, "");
        Assert.Equal(["/find", "/unarchive", "/view"], Chips(cut));
    }

    [Theory]
    [InlineData("r/@desk", new[] { "/find", "/unarchive", "/view", "/close" })]
    [InlineData("r", new[] { "/find", "/unarchive", "/view", "/close" })]
    [InlineData("r/t1", new[] { "/find", "/archive", "/unarchive", "/view", "/close" })]
    [InlineData("r/t1/a", new[] { "/find", "/archive", "/unarchive", "/view", "/close" })]
    [InlineData("r/t1/b/1", new[] { "/find", "/archive", "/unarchive", "/view", "/close" })]
    public void The_chips_follow_the_selection(string selected, string[] expected)
    {
        _session.Select(selected);
        var cut = Open();

        Assert.Equal(expected, Chips(cut));
        Assert.DoesNotContain("/help", Chips(cut));
    }

    [Fact]
    public void The_chips_follow_the_selection_as_it_changes()
    {
        var cut = Open();
        Assert.DoesNotContain("/close", Chips(cut));

        _session.Select("r/t1");
        cut.WaitForAssertion(() => Assert.Contains("/archive", Chips(cut)));

        _session.Select("r/@desk");
        cut.WaitForAssertion(() => Assert.DoesNotContain("/archive", Chips(cut)));
        Assert.Contains("/close", Chips(cut));
    }

    [Fact]
    public void A_chip_fills_the_box_with_its_command_and_a_space_and_sends_nothing()
    {
        _session.Select("r/t1");
        var cut = Open();

        foreach (var name in new[] { "find", "archive", "view" })
        {
            Type(cut, "");
            cut.FindAll(".bar-chips button").First(b => b.TextContent == $"/{name}").Click();

            Assert.Equal($"/{name} ", Box(cut));
            Assert.Empty(_commands.Sent);
            Assert.Equal("r/t1", _session.Selected);
        }
    }

    [Theory]
    [InlineData(false, false, new[] { "find", "unarchive", "view" })]
    [InlineData(false, true, new[] { "find", "unarchive", "view", "close" })]
    [InlineData(true, false, new[] { "find", "archive", "unarchive", "view" })]
    [InlineData(true, true, new[] { "find", "archive", "unarchive", "view", "close" })]
    public void Offered_leaves_out_help_and_what_cannot_apply(bool task, bool selection, string[] expected)
    {
        Assert.Equal(expected, Bar.Offered(task, selection).Select(c => c.Name));
    }

    // A4

    [Fact]
    public void The_box_is_a_textarea_that_sends_on_enter_has_a_send_button_and_is_enabled_while_no_one_answers()
    {
        var cut = Open();

        var box = cut.Find("form.bar > textarea.bar-input");
        Assert.True(box.HasAttribute("data-enter-sends"));
        Assert.False(box.HasAttribute("disabled"));
        Assert.False(box.HasAttribute("readonly"));
        var send = cut.Find("form.bar > button.bar-send");
        Assert.Equal("submit", send.GetAttribute("type"));
        Assert.Equal("Send", send.GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll("form.bar input.bar-input"));
    }

    [Fact]
    public void A_second_submit_while_a_send_is_under_way_is_refused_and_the_box_stays_enabled()
    {
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        var cut = Open();

        Type(cut, "hello");
        Submit(cut);
        Submit(cut);
        Type(cut, "hello again");
        Submit(cut);

        Assert.Equal([("r/@desk", "hello")], _commands.Sent);
        Assert.False(cut.Find("textarea.bar-input").HasAttribute("disabled"));
        Assert.Empty(cut.FindAll("[disabled]"));

        _commands.Pending.SetResult(new CommandOutcome(true, ""));

        cut.WaitForAssertion(() => Assert.Equal("hello again", Box(cut)));
        Assert.Single(_commands.Sent);
        _commands.Pending = null;
        Submit(cut);
        cut.WaitForAssertion(() => Assert.Equal(2, _commands.Sent.Count));
        Assert.Equal(("r/@desk", "hello again"), _commands.Sent[1]);
        cut.WaitForAssertion(() => Assert.Equal("", Box(cut)));
    }

    [Fact]
    public void Text_typed_while_a_send_is_under_way_survives_it_and_an_unchanged_box_is_cleared()
    {
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        var cut = Open();
        Type(cut, "first");
        Submit(cut);
        Type(cut, "newer");
        _commands.Pending.SetResult(new CommandOutcome(true, ""));

        cut.WaitForAssertion(() => Assert.Equal([("r/@desk", "first")], _commands.Sent));
        Assert.Equal("newer", Box(cut));

        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        Type(cut, "second");
        Submit(cut);
        _commands.Pending.SetResult(new CommandOutcome(true, ""));

        cut.WaitForAssertion(() => Assert.Equal("", Box(cut)));
    }

    [Fact]
    public void Choosing_from_the_typed_command_list_puts_the_focus_in_the_box()
    {
        var cut = Open();
        Type(cut, "/");

        cut.FindAll("ul.commands-offered li button").First(b => b.TextContent.Contains("/view")).Click();

        Assert.Equal("/view ", Box(cut));
        cut.WaitForAssertion(() => JSInterop.VerifyFocusAsyncInvoke());
    }

    [Fact]
    public void The_panel_is_a_region_the_box_controls_and_the_two_lists_of_commands_are_told_apart()
    {
        var cut = Open();

        var panel = cut.Find("div.bar-wrap > div.bar-panel");
        Assert.Equal("bar-panel", panel.Id);
        Assert.Equal("region", panel.GetAttribute("role"));
        Assert.Equal("bar-panel", cut.Find("button.bar-fake").GetAttribute("aria-controls"));
        Assert.Equal("Commands that apply", cut.Find(".bar-chips").GetAttribute("aria-label"));

        Type(cut, "/");
        Assert.Equal("Commands", cut.Find("ul.commands-offered").GetAttribute("aria-label"));
    }

    [Fact]
    public void A_send_that_fails_in_the_host_frees_the_bar_for_another()
    {
        _commands.Pending = new TaskCompletionSource<CommandOutcome>();
        var cut = Open();
        Type(cut, "hello");
        Submit(cut);

        _commands.Pending.SetResult(new CommandOutcome(false, "No."));
        cut.WaitForAssertion(() => Assert.Equal("No.", cut.Find(".bar-said").TextContent));
        _commands.Pending = null;
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Equal(2, _commands.Sent.Count));
    }

    [Fact]
    public void A_blank_or_empty_message_sends_nothing_and_says_nothing()
    {
        var cut = Open();

        Submit(cut);
        Type(cut, "  \n ");
        Submit(cut);

        Assert.Empty(_commands.Sent);
        Assert.Empty(cut.FindAll(".bar-said"));
    }

    [Fact]
    public void A_message_with_a_new_line_in_it_is_sent_whole()
    {
        var cut = Open();

        Type(cut, "line one\nline two");
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Equal([("r/@desk", "line one\nline two")], _commands.Sent));
    }

    [Fact]
    public void A_message_goes_to_the_listener_named_beside_the_box_when_the_selection_changed_after_typing()
    {
        var cut = Open();
        Type(cut, "hello");

        _session.Select("r/t1/a");
        cut.WaitForAssertion(() => Assert.Equal("To a in r", cut.Find(".bar-to").TextContent.Trim()));
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Equal([("r/t1/a", "hello")], _commands.Sent));
    }

    [Fact]
    public void A_listener_that_changed_without_the_bar_being_told_is_refused_and_the_text_kept()
    {
        var cut = Open();
        Type(cut, "hello");
        var changed = (Action?)typeof(WorldSession).GetField("Changed", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_session);
        foreach (var handler in changed!.GetInvocationList().Where(d => ReferenceEquals(d.Target, cut.Instance)))
        {
            _session.Changed -= (Action)handler;
        }

        _session.Select("r/t1/a");
        Submit(cut);

        Assert.Empty(_commands.Sent);
        Assert.Contains("has just changed", cut.Find(".bar-panel .bar-said.failed").TextContent);
        Assert.Equal("hello", Box(cut));
        Assert.False(cut.Find("textarea.bar-input").HasAttribute("disabled"));
    }

    // A5

    [Fact]
    public void Beside_the_box_and_outside_the_panel_the_bar_says_who_listens()
    {
        var cut = Open();

        Assert.Equal("To Desk in r", cut.Find(".bar-fake > .bar-to").TextContent.Trim());
        Assert.Empty(cut.FindAll(".bar-panel .bar-to"));
    }

    [Fact]
    public void The_bar_says_it_is_answering_while_the_conversation_is_and_stops_when_it_is_not()
    {
        var cut = Open();
        Assert.Empty(cut.FindAll(".bar-state"));

        _feed.Conversations["r/@desk"] = OneChat.Said("desk words") with { Answering = true };
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.Equal("Answering", cut.Find(".bar-fake > .bar-state.answering").TextContent));
        Assert.Equal("status", cut.Find(".bar-state.answering").GetAttribute("role"));
        Assert.Single(cut.FindAll(".bar-panel p.answering"));

        _feed.Conversations["r/@desk"] = OneChat.Said("desk words", "reply");
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".bar-state")));
        Assert.Empty(cut.FindAll(".bar-panel p.answering"));
    }

    [Fact]
    public void While_the_listener_answers_the_box_and_send_are_disabled_and_a_command_line_is_not()
    {
        var cut = Open();
        Type(cut, "hello");

        _feed.Conversations["r/@desk"] = OneChat.Said("desk words") with { Answering = true };
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.True(cut.Find("textarea.bar-input").HasAttribute("disabled")));
        Assert.True(cut.Find("button.bar-send").HasAttribute("disabled"));
        Assert.Equal("Desk is answering", cut.Find("textarea.bar-input").GetAttribute("placeholder"));
        Assert.Equal("hello", Box(cut));

        cut.FindAll(".bar-chips button")[0].Click();

        Assert.False(cut.Find("textarea.bar-input").HasAttribute("disabled"));
        Assert.False(cut.Find("button.bar-send").HasAttribute("disabled"));

        _feed.Conversations["r/@desk"] = OneChat.Said("desk words", "reply");
        Type(cut, "hello");
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.False(cut.Find("textarea.bar-input").HasAttribute("disabled")));
    }

    [Fact]
    public void A_message_sent_while_the_listener_answers_is_refused_and_kept()
    {
        _feed.Conversations["r/@desk"] = OneChat.Said("desk words") with { Answering = true };
        var cut = Open();
        cut.Find("textarea.bar-input").Input("hello");
        Submit(cut);

        Assert.Empty(_commands.Sent);
        Assert.Contains("still answering", cut.Find(".bar-said.failed").TextContent);
        Assert.Equal("hello", Box(cut));
    }

    [Fact]
    public void A_crumb_in_the_toolbar_selects_what_the_listener_sits_inside()
    {
        _session.Select("r/t1/a");
        var cut = Open();

        cut.FindAll(".bar-target button")[^1].Click();

        Assert.Equal("r/t1", _session.Selected);
    }

    [Fact]
    public void Answering_is_that_of_the_listeners_own_conversation_and_not_of_another()
    {
        _feed.Conversations["r/t1/a"] = OneChat.Said("x") with { Answering = true };
        var cut = Open();
        Assert.Empty(cut.FindAll(".bar-state"));

        _session.Select("r/t1/a");

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".bar-state.answering")));
        _session.Select("r/@desk");
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".bar-state")));
    }

    [Fact]
    public void The_bar_counts_the_widgets_that_wait_and_the_count_follows_the_feed()
    {
        var cut = Open();
        Assert.Empty(cut.FindAll(".bar-state.awaiting"));

        _feed.Conversations["r/@desk"] = new Conversation(
        [
            new ConversationItem("P1", Widget: OneChat.Proposal()),
            new ConversationItem("A1", Widget: OneChat.Ask("Which one?")),
            new ConversationItem("P2", Widget: OneChat.Proposal("Done") with { State = ProposalState.Approved }),
        ]);
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.Equal("2", cut.Find(".bar-fake > .bar-state.awaiting").TextContent));

        _feed.Conversations["r/@desk"] = new Conversation([new ConversationItem("P1", Widget: OneChat.Proposal() with { State = ProposalState.Declined })]);
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".bar-state.awaiting")));
    }

    [Fact]
    public void While_the_line_is_a_command_the_bar_says_neither_answering_nor_waiting()
    {
        _feed.Conversations["r/@desk"] = new Conversation([new ConversationItem("P1", Widget: OneChat.Proposal())]) { Answering = true };
        var cut = Open();
        Assert.Equal(2, cut.FindAll(".bar-state").Count);

        Type(cut, "/find");

        Assert.Empty(cut.FindAll(".bar-state"));
        Assert.Equal("Command", cut.Find(".bar-to").TextContent.Trim());

        Type(cut, "a message");
        Assert.Equal(2, cut.FindAll(".bar-state").Count);
    }

    // The widgets, answered from the panel

    [Fact]
    public void A_proposal_is_approved_from_the_panel_with_no_box_of_its_own()
    {
        _feed.Conversations["r/@desk"] = new Conversation([new ConversationItem("P1", Widget: OneChat.Proposal())]);
        var cut = Open();

        cut.Find(".bar-panel li[data-item=P1] form").Submit();

        Assert.Equal([("r/@desk", "P1", "approve", "Do the thing")], _commands.Answered);
        Assert.Empty(cut.FindAll("section.conversation > form.say"));
    }

    [Fact]
    public void A_proposal_is_declined_from_the_panel_of_the_agent_selected()
    {
        _feed.Conversations["r/t1/a"] = new Conversation([new ConversationItem("P7", Widget: OneChat.Proposal())]);
        _session.Select("r/t1/a");
        var cut = Open();

        cut.FindAll(".bar-panel li[data-item=P7] form button").Single(b => b.TextContent == "Decline").Click();

        cut.WaitForAssertion(() => Assert.Single(_commands.Answered));
        Assert.Equal("r/t1/a", _commands.Answered[0].NodeId);
        Assert.Equal("P7", _commands.Answered[0].ItemId);
        Assert.Equal("decline", _commands.Answered[0].Option);
    }

    [Fact]
    public void Without_commands_a_widget_in_the_panel_cannot_be_answered_and_the_conversation_is_still_read()
    {
        _feed.Conversations["r/@desk"] = new Conversation([new ConversationItem("P1", Widget: OneChat.Proposal())]);
        var cut = Open(commands: false);

        Assert.Equal("Conversation with Desk", cut.Find(".bar-panel section.conversation").GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll(".bar-panel li[data-item=P1] form button:not([disabled])"));
        Assert.Empty(_commands.Answered);
    }

    // The bar follows what changes

    [Fact]
    public void The_bar_draws_again_when_the_feed_changes_and_the_session_changes()
    {
        var cut = Open();

        _feed.Conversations["r/@desk"] = OneChat.Said("desk words", "a late one");
        _feed.Raise();

        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".bar-panel ol.said li").Count));
    }

    // Lifetime

    [Fact]
    public async Task Disposing_the_bar_unsubscribes_it_from_everything_and_later_events_do_nothing()
    {
        var cut = Open();
        Assert.Equal((1, 1), (_feed.Listeners, _tasks.Listeners));
        Assert.Equal((1, 1), (OneChat.Handlers(_session, "Changed"), OneChat.Handlers(_session, "TalkAsked")));

        await DisposeComponentsAsync();

        Assert.Equal((0, 0), (_feed.Listeners, _tasks.Listeners));
        Assert.Equal((0, 0), (OneChat.Handlers(_session, "Changed"), OneChat.Handlers(_session, "TalkAsked")));
        var raised = Record.Exception(() =>
        {
            _feed.Raise();
            _tasks.Publish();
            _session.Select("r/t1/a");
            _session.Talk();
            _session.Clear();
        });
        Assert.Null(raised);
    }

    [Fact]
    public async Task Disposing_a_bar_whose_script_is_gone_does_not_throw()
    {
        var module = JSInterop.SetupModule("./_content/Salon.UI/bar.js");
        module.SetupVoid("start", _ => true);
        module.SetupVoid("stop", _ => true).SetException(new JSDisconnectedException("gone"));
        var cut = Open();

        var thrown = await Record.ExceptionAsync(DisposeComponentsAsync);

        Assert.Null(thrown);
        Assert.NotNull(cut);
    }

    [Fact]
    public async Task The_module_is_imported_from_the_content_path_and_started_and_stopped_with_the_wrap()
    {
        var module = JSInterop.SetupModule("./_content/Salon.UI/bar.js");
        module.Mode = JSRuntimeMode.Loose;
        var cut = Open();

        cut.WaitForAssertion(() => Assert.Single(module.Invocations["start"]));
        Assert.IsType<ElementReference>(Assert.Single(module.Invocations["start"][0].Arguments));

        await DisposeComponentsAsync();

        Assert.Single(module.Invocations["stop"]);
    }
}

/// <summary>The bar and the column with the made-up world: the focus a Message button asks for, and what it lists.</summary>
public class OneChatColumnTests : PlaneContext
{
    private string Agent => World.World.Nodes.Single(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true }).Id;

    private string TaskNode => World.World.Nodes.Single(n => n.Kind == NodeKind.Task).Id;

    public OneChatColumnTests() => Open("questions");

    private IRenderedComponent<WorldColumn> Column()
    {
        WithCommands();
        return Render<WorldColumn>(p => p.Add(x => x.Session, Session));
    }

    // B1, B2

    [Fact]
    public void An_agent_with_open_widgets_has_a_message_button_and_one_button_for_each_that_waits()
    {
        Session.Select(Agent);
        var column = Column();

        var talk = column.Find("aside.column .talk");
        Assert.Equal("Message", talk.QuerySelector("button.message")!.TextContent);
        var waits = talk.QuerySelectorAll("button.waits").ToList();
        Assert.Equal(World.Conversation(Agent)!.OpenWidgets.Count(), waits.Count);
        Assert.Equal(2, waits.Count);
        Assert.All(waits, w => Assert.Equal("button", w.GetAttribute("type")));
        Assert.All(waits, w => Assert.Contains(" · ", w.TextContent));
        Assert.Empty(column.FindAll("section.conversation, form.say, textarea, li[data-item], nav.waiting-strip"));
    }

    [Fact]
    public void A_task_names_the_agent_it_would_message_and_lists_that_agents_open_widgets()
    {
        Session.Select(TaskNode);
        var column = Column();

        Assert.Equal($"Message {World.World.Find(Agent)!.Label}", column.Find(".talk button.message").TextContent);
        Assert.Equal(2, column.FindAll(".talk button.waits").Count);
    }

    [Fact]
    public void Each_button_asks_the_session_to_talk_and_nothing_else_changes()
    {
        Session.Select(Agent);
        var column = Column();
        var asked = 0;
        Session.TalkAsked += () => asked++;

        column.Find(".talk button.message").Click();
        foreach (var waits in column.FindAll(".talk button.waits"))
        {
            waits.Click();
        }

        Assert.Equal(3, asked);
        Assert.Equal(Agent, Session.Selected);
        Assert.Empty(column.FindAll("form"));
    }

    [Fact]
    public async Task An_answered_widget_leaves_the_list_of_what_waits()
    {
        WithCommands();
        var column = RenderList();
        Session.Select(Agent);
        var choose = Assert.IsType<ChooseWidget>(World.Conversation(Agent)!.Items.Single(i => i.Id == "w4").Widget);

        await World.AnswerAsync(Agent, "w4", choose.Options[0].Id, null);

        column.WaitForAssertion(() => Assert.Single(column.FindAll(".talk button.waits")));
    }

    [Fact]
    public void Something_that_may_not_be_talked_to_has_no_talk_part()
    {
        var worker = World.World.Nodes.First(n => n.Kind == NodeKind.Agent && !n.MayBeTalkedTo);
        Session.Select(worker.Id);

        Assert.Empty(Column().FindAll(".talk"));
    }

    [Fact]
    public void Without_commands_there_is_no_talk_part_even_for_an_agent()
    {
        Session.Select(Agent);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        Assert.Empty(column.FindAll(".talk"));
    }

    [Fact]
    public void A_link_has_no_talk_part()
    {
        var link = World.World.Links.First();
        Session.Select(link.Id);

        Assert.Empty(Column().FindAll(".talk"));
    }

    // The focus

    [Fact]
    public void The_bar_takes_the_focus_in_its_box_when_the_session_asks_to_talk()
    {
        WithCommands();
        var bar = Render<CommandBar>();
        var before = Script.Direct.Count(c => c.Name == "Blazor._internal.domWrapper.focus");

        Session.Talk();

        bar.WaitForAssertion(() => Assert.Equal(before + 1, Script.Direct.Count(c => c.Name == "Blazor._internal.domWrapper.focus")));
        var focused = Script.Direct.Last(c => c.Name == "Blazor._internal.domWrapper.focus");
        var box = bar.Find("textarea.bar-input");
        Assert.Equal(((ElementReference)focused.Arguments[0]!).Id, box.GetAttribute("blazor:elementreference"));
    }

    [Fact]
    public void Pressing_a_chip_puts_the_focus_in_the_box_as_well()
    {
        WithCommands();
        var bar = Render<CommandBar>();
        var before = Script.Direct.Count(c => c.Name == "Blazor._internal.domWrapper.focus");

        bar.Find(".bar-chips button").Click();

        bar.WaitForAssertion(() => Assert.Equal(before + 1, Script.Direct.Count(c => c.Name == "Blazor._internal.domWrapper.focus")));
    }

    [Fact]
    public void Talking_with_no_bar_on_the_page_does_nothing_and_does_not_throw()
    {
        Session.Select(Agent);
        var column = Column();

        var thrown = Record.Exception(() =>
        {
            column.Find(".talk button.message").Click();
            Session.Talk();
        });

        Assert.Null(thrown);
        Assert.Equal(0, Script.Direct.Count(c => c.Name == "Blazor._internal.domWrapper.focus"));
    }

    [Fact]
    public async Task A_bar_that_has_gone_does_not_take_the_focus()
    {
        WithCommands();
        var bar = Render<CommandBar>();
        await DisposeComponentsAsync();
        var before = Script.Direct.Count(c => c.Name == "Blazor._internal.domWrapper.focus");

        Session.Talk();
        await Task.Delay(50);

        Assert.Equal(before, Script.Direct.Count(c => c.Name == "Blazor._internal.domWrapper.focus"));
        Assert.NotNull(bar);
    }
}

/// <summary>The full-width task page: the bar's listener is the task's agent.</summary>
public class OneChatTaskPageTests : PlaneContext
{
    private WorldNode TaskNode => World.World.Nodes.First(n => n.Kind == NodeKind.Task);

    private WorldNode Plan => World.World.Nodes.First(n => n.Kind == NodeKind.Agent && n.MayBeTalkedTo);

    public OneChatTaskPageTests() => Open("swarm", show: false);

    private IRenderedComponent<Salon.UI.Pages.TaskPage> Page() =>
        Render<Salon.UI.Pages.TaskPage>(p => p.Add(x => x.Repository, TaskNode.Repository!).Add(x => x.TaskId, TaskNode.TaskId!));

    [Fact]
    public void Rendering_the_page_selects_the_task_and_makes_its_agent_the_listener()
    {
        WithCommands();
        Page();

        Assert.Equal(TaskNode.Id, Session.Selected);
        Assert.Equal(Plan.Id, Session.Listener!.Id);
    }

    [Fact]
    public void The_conversation_has_no_box_of_its_own_and_a_message_button_asks_the_session_to_talk()
    {
        WithCommands();
        var page = Page();
        var asked = 0;
        Session.TalkAsked += () => asked++;

        Assert.Empty(page.FindAll("section.conversation > form.say"));
        var button = page.Find("button.message");
        Assert.Equal($"Message {Plan.Label}", button.TextContent);
        button.Click();

        Assert.Equal(1, asked);
    }

    [Fact]
    public void Without_commands_there_is_no_message_button_but_the_conversation_is_read()
    {
        var page = Page();

        Assert.Empty(page.FindAll("button.message"));
        Assert.NotEmpty(page.FindAll("section.conversation ol.said li"));
    }

    [Fact]
    public async Task The_message_button_is_gone_when_the_listener_is_someone_else()
    {
        WithCommands();
        var page = Page();
        Assert.NotEmpty(page.FindAll("button.message"));

        Session.Select(WorldView.DeskNodeId(TaskNode.Repository!));
        await World.SendAsync(Plan.Id, "change");

        page.WaitForAssertion(() => Assert.Empty(page.FindAll("button.message")));
    }

    [Fact]
    public void The_bar_and_the_page_show_the_same_conversation_and_a_message_from_the_bar_goes_to_the_agent()
    {
        var commands = new FakeCommands();
        WithCommands(commands);
        var page = Page();
        var bar = Render<CommandBar>();

        Assert.Equal(
            page.FindAll("section.conversation ol.said li").Select(li => li.TextContent),
            bar.FindAll(".bar-panel ol.said li").Select(li => li.TextContent));
        Assert.NotEmpty(bar.FindAll(".bar-panel ol.said li"));

        bar.Find("textarea.bar-input").Input("hello agent");
        bar.Find("form.bar").Submit();

        bar.WaitForAssertion(() => Assert.Equal([(Plan.Id, "hello agent")], commands.Sent));
    }
}

/// <summary>A task page for a task the world does not hold.</summary>
public class OneChatTaskPageEdgeTests : PlaneContext
{
    public OneChatTaskPageEdgeTests() => Open("three-repositories", show: false);

    [Fact]
    public void A_task_the_world_does_not_hold_selects_its_repository_and_the_listener_is_that_repositorys_desk()
    {
        WithCommands();
        Session.Show(World.World);
        Session.Select("atlas/@desk");
        Assert.Equal("atlas/@desk", Session.Listener!.Id);

        var thrown = Record.Exception(() => Render<Salon.UI.Pages.TaskPage>(p => p.Add(x => x.Repository, "demo").Add(x => x.TaskId, "no-such-task")));

        Assert.Null(thrown);
        Assert.Equal("demo", Session.Selected);
        Assert.Equal("demo/@desk", Session.Listener!.Id);
    }

    [Fact]
    public void A_repository_the_world_does_not_hold_either_selects_nothing_and_does_not_throw()
    {
        WithCommands();
        Session.Show(World.World);
        Session.Select("atlas/@desk");

        var thrown = Record.Exception(() => Render<Salon.UI.Pages.TaskPage>(p => p.Add(x => x.Repository, "nowhere").Add(x => x.TaskId, "no-such-task")));

        Assert.Null(thrown);
        Assert.Null(Session.Selected);
    }
}

/// <summary>A task page open while the world or the session changes under it.</summary>
public class OneChatTaskPageFollowTests : BunitContext
{
    private readonly ArchiveFeed _tasks = new();
    private readonly ChattyFeed _feed = new();
    private readonly WorldSession _session = new();

    public OneChatTaskPageFollowTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _tasks.Tasks = [new TaskView { TaskId = "t1", Description = "first", Repository = "r" }];
        _feed.Conversations["r/t1/a"] = OneChat.Said("a words");
        _feed.Conversations["r/t1/b"] = OneChat.Said("b words");
        Services.AddSingleton<ITaskFeed>(_tasks);
        Services.AddSingleton<IWorldFeed>(_feed);
        Services.AddSingleton<ITaskCommands>(new FakeCommands());
        Services.AddSingleton(_session);
    }

    private IRenderedComponent<Salon.UI.Pages.TaskPage> Page() =>
        Render<Salon.UI.Pages.TaskPage>(p => p.Add(x => x.Repository, "r").Add(x => x.TaskId, "t1"));

    private static WorldView AgentBTalks()
    {
        var of = BarWorld.Of();
        return new WorldView([.. of.Nodes.Select(n => n.Id switch
        {
            "r/t1/a" => n with { MayBeTalkedTo = false },
            "r/t1/b" => n with { MayBeTalkedTo = true },
            _ => n,
        })], of.Links);
    }

    [Fact]
    public void When_the_worlds_talkable_agent_changes_the_listener_and_the_button_follow()
    {
        var page = Page();
        Assert.Equal("r/t1/a", _session.Listener!.Id);
        Assert.Equal("Message a", page.Find("button.message").TextContent);

        _feed.World = AgentBTalks();
        _feed.Raise();

        page.WaitForAssertion(() => Assert.Equal("Message b", page.Find("button.message").TextContent));
        Assert.Equal("r/t1/b", _session.Listener!.Id);
        Assert.Same(_feed.World, _session.World);
    }

    [Fact]
    public void A_session_change_alone_removes_and_restores_the_message_button()
    {
        var page = Page();
        Assert.NotEmpty(page.FindAll("button.message"));

        _session.Clear();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll("button.message")));

        _session.Select("r/t1");
        page.WaitForAssertion(() => Assert.Equal("Message a", page.Find("button.message").TextContent));

        _session.Select("r/@desk");
        page.WaitForAssertion(() => Assert.Empty(page.FindAll("button.message")));
    }

    private static WorldView WithoutTheTask()
    {
        var of = BarWorld.Of();
        return new WorldView([.. of.Nodes.Where(n => n.Id != "r/t1" && !n.Id.StartsWith("r/t1/", StringComparison.Ordinal))], []);
    }

    [Fact]
    public void A_world_that_comes_to_hold_the_task_takes_the_selection_from_the_repository_and_the_listener_follows()
    {
        _feed.World = WithoutTheTask();
        var page = Page();
        Assert.Equal("r", _session.Selected);
        Assert.Equal("r/@desk", _session.Listener!.Id);
        Assert.Empty(page.FindAll("button.message"));

        _feed.World = BarWorld.Of();
        _feed.Raise();

        page.WaitForAssertion(() => Assert.Equal("Message a", page.Find("button.message").TextContent));
        Assert.Equal("r/t1", _session.Selected);
        Assert.Equal("r/t1/a", _session.Listener!.Id);
    }

    [Theory]
    [InlineData("q/t")]
    [InlineData(null)]
    public void A_world_that_comes_to_hold_the_task_leaves_a_selection_the_person_made(string? chosen)
    {
        _feed.World = WithoutTheTask();
        var page = Page();
        _session.Select(chosen);

        _feed.World = BarWorld.Of();
        _feed.Raise();

        page.WaitForAssertion(() => Assert.Same(_feed.World, _session.World));
        Assert.Equal(chosen, _session.Selected);
    }

    [Fact]
    public async Task After_disposal_both_events_fire_without_throwing_and_the_handlers_are_gone()
    {
        var feedBefore = _feed.Listeners;
        var sessionBefore = OneChat.Handlers(_session, "Changed");
        var tasksBefore = _tasks.Listeners;
        Page();
        Assert.True(_feed.Listeners > feedBefore);
        Assert.True(OneChat.Handlers(_session, "Changed") > sessionBefore);

        await DisposeComponentsAsync();

        Assert.Equal((feedBefore, sessionBefore, tasksBefore), (_feed.Listeners, OneChat.Handlers(_session, "Changed"), _tasks.Listeners));
        var thrown = Record.Exception(() =>
        {
            _feed.World = AgentBTalks();
            _feed.Raise();
            _session.Clear();
            _session.Select("r/t1");
            _tasks.Publish();
        });
        Assert.Null(thrown);
    }
}

/// <summary>A pick under way does not swallow what was typed meanwhile.</summary>
public class OneChatPickTests : BunitContext
{
    private readonly ArchiveFeed _feed = new();
    private readonly RecordingCommands _commands = new();
    private readonly WorldSession _session = new();

    public OneChatPickTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _feed.Archived = [new TaskView { TaskId = "old-2", Description = "another old thing", Repository = "r" }];
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton<ITaskCommands>(_commands);
        Services.AddSingleton(_session);
        _session.Show(BarWorld.Of());
    }

    private static string Box(IRenderedComponent<CommandBar> cut) => cut.Find("textarea.bar-input").GetAttribute("value") ?? "";

    private static void Pick(IRenderedComponent<CommandBar> cut, bool byEnter)
    {
        cut.Find("textarea.bar-input").Input("/unarchive another");
        if (byEnter)
        {
            cut.Find("form.bar").Submit();
        }
        else
        {
            cut.Find("ul.found li button").Click();
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Text_typed_while_an_unarchive_is_under_way_survives_it(bool byEnter)
    {
        _commands.Gate = new TaskCompletionSource<CommandOutcome>();
        var cut = Render<CommandBar>();
        Pick(cut, byEnter);

        cut.Find("textarea.bar-input").Input("newer");
        _commands.Gate.SetResult(new CommandOutcome(true, ""));

        cut.WaitForAssertion(() => Assert.Contains("Unarchived old-2", cut.Find(".bar-said").TextContent));
        Assert.Equal([("r", "old-2", false)], _commands.Archives);
        Assert.Equal("newer", Box(cut));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_unchanged_box_is_cleared_when_the_unarchive_is_done(bool byEnter)
    {
        var cut = Render<CommandBar>();
        Pick(cut, byEnter);

        cut.WaitForAssertion(() => Assert.Equal("", Box(cut)));
        Assert.Single(_commands.Archives);
    }
}

/// <summary>B1 and the seams that the one chat relies on, read from the sources that bUnit cannot run.</summary>
public class OneChatSourceTests
{
    [Fact]
    public void The_stylesheet_has_nothing_left_of_the_docked_chat_in_the_column()
    {
        var css = Sources.Wwwroot("salon.css");

        Assert.DoesNotContain("chat-with", css);
        Assert.DoesNotContain("has-chat", css);
        Assert.Matches(@"(?m)^\.bar-wrap \{[^}]*grid-column: 2;", css);
    }

    [Fact]
    public void The_column_no_longer_names_a_conversation_view_for_its_speaker()
    {
        var column = File.ReadAllText(Path.Combine(Source.UI, "World", "WorldColumn.razor"));

        Assert.DoesNotContain("has-chat", column);
        Assert.DoesNotContain("chat-with", column);
        Assert.DoesNotContain("Docked=\"true\"", column);
    }
}
