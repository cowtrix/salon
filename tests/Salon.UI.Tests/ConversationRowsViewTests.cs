using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>A conversation draws each action inside its message, newest first, at every width and wherever it stands.</summary>
public class ConversationRowsViewTests : PlaneContext
{
    private const string Desk = "demo/@desk";
    private const string Owner = "demo/@plan/DEM-PL-2";

    private IReadOnlyList<ConversationItem> Items => World.Conversation(Desk)!.Items;

    /// <summary>The message around an item. The search starts above the item, which is itself such a list entry where it is a message.</summary>
    private static AngleSharp.Dom.IElement MessageOf(IRenderedComponent<ConversationView> cut, string item) => Li(cut, item).ParentElement!.Closest(".said > li")!;

    private IRenderedComponent<ConversationView> Draw(string id, ITaskCommands? commands = null) => Render<ConversationView>(p => p
        .Add(x => x.Id, id)
        .Add(x => x.Node, World.World.Find(id)!)
        .Add(x => x.Commands, commands ?? World)
        .Add(x => x.Docked, true));

    private static AngleSharp.Dom.IElement Li(IRenderedComponent<ConversationView> cut, string item) => cut.Find($"li[data-item={item}]");

    /// <summary>The open cards, in the order they are drawn.</summary>
    private static List<string> OpenCards(IRenderedComponent<ConversationView> cut) =>
        [.. cut.FindAll("[data-open-action]").Select(e => e.GetAttribute("data-item")!)];

    [Fact]
    public void Only_salons_and_another_agents_long_messages_fold_and_no_action_folds_with_them()
    {
        Open("senders");
        var drawn = new[] { Desk, "demo/@plan/DEM-PL-1" }.SelectMany(id =>
        {
            var cut = Draw(id);
            var rows = cut.FindAll(".said > li");
            // A folded message shows only its start.
            return World.Conversation(id)!.Items.Where(i => i.Message is not null)
                .Select(i => (Item: i, Li: rows.Single(row => row.TextContent.Contains(i.Message!.Text[..20], StringComparison.Ordinal))));
        }).ToList();
        var quiet = drawn.Where(d => d.Item.Message!.Voice != MessageVoice.Chat).ToList();
        var chat = drawn.Except(quiet).ToList();
        static bool Long(ConversationItem item) => item.Message!.Text.Length > 200 || item.Message.Text.Contains('\n');

        Assert.Contains(chat, d => d.Item.Message!.Mine && Long(d.Item));
        Assert.Contains(chat, d => !d.Item.Message!.Mine && Long(d.Item));
        Assert.All(chat, d => Assert.Empty(d.Li.QuerySelectorAll(".long-preview")));
        Assert.All(quiet, d => Assert.Equal(Long(d.Item) ? 1 : 0, d.Li.QuerySelectorAll(".long-preview").Length));
        Assert.All(quiet, d => Assert.Equal(d.Item.Message!.From, d.Li.QuerySelector(".who")!.TextContent));
        Assert.Contains(quiet, d => d.Item.Message!.From == "Exports");
        // The two quiet looks differ by their icon, not by colour alone.
        Assert.Equal(2, quiet.Select(d => (d.Item.Message!.Voice, d.Li.QuerySelector(".icon use")!.GetAttribute("href")!.Split('#')[1])).Distinct().Count());

        var held = quiet.Single(d => d.Li.QuerySelector("[data-open-action]") is not null);
        Assert.NotEmpty(held.Li.QuerySelectorAll(".long-preview"));
        Assert.Empty(held.Li.QuerySelectorAll(".long-text [data-open-action]"));
    }

    [Fact]
    public void Every_open_action_stands_inside_a_message_in_one_column()
    {
        Open("actions");
        // Neither has a message or says what it belongs to.
        var loose = World.Ask(Desk, "Desk", "Is this one drawn too?", "Nothing prompted it.", "DEM-TK-9");
        World.Draft(Desk, new DraftItem("d2", "demo", "main", DraftActs.Message, "DEM-TK-9", "A word.", MockWorld.Start, DraftState.Open));
        var open = Items.Where(i => i.Widget is { Open: true }).ToList();
        var drafts = World.Conversation(Desk)!.Drafts.Where(d => d.Live).ToList();

        var cut = Draw(Desk);

        Assert.All(open, i => Assert.NotNull(MessageOf(cut, i.Id)));
        Assert.All(drafts, d => Assert.NotNull(MessageOf(cut, d.Id)));
        Assert.All(open.Where(i => i.Row is not null), i => Assert.Contains(Items.Single(m => m.Id == i.Row).Message!.Text.Split('\n')[0], MessageOf(cut, i.Id).TextContent));
        Assert.All(drafts.Where(d => d.Row is not null), d => Assert.Contains(Items.Single(m => m.Id == d.Row).Message!.Text, MessageOf(cut, d.Id).TextContent));
        Assert.Contains(loose, open.Select(i => i.Id));
        Assert.Equal(open.Select(i => i.Id).Concat(drafts.Select(d => d.Id)).Order(), OpenCards(cut).Order());
    }

    [Fact]
    public void An_answered_action_is_one_line_inside_its_message()
    {
        Open("actions");
        var answered = Items.First(i => i.Widget is { Pending: PendingState.Answered } && i.Row is not null);
        var text = Items.Single(i => i.Id == answered.Row).Message!.Text;

        var cut = Draw(Desk);

        Assert.Contains(text, MessageOf(cut, answered.Id).TextContent);
        Assert.Contains(answered.Widget!.Summary, Li(cut, answered.Id).QuerySelector("button[aria-expanded=false]")!.TextContent);
        Assert.DoesNotContain(answered.Id, OpenCards(cut));
    }

    [Fact]
    public void A_conversation_outside_the_bar_is_drawn_the_same_way_and_draws_no_draft()
    {
        Open("actions");
        var drafts = World.Conversation(Desk)!.Drafts;
        var open = Items.Where(i => i.Widget is { Open: true } && i.Row is not null).ToList();
        Assert.NotEmpty(drafts);

        var cut = Render<ConversationView>(p => p.Add(x => x.Id, Desk).Add(x => x.Node, World.World.Find(Desk)!).Add(x => x.Commands, World));

        Assert.All(open, i => Assert.NotNull(MessageOf(cut, i.Id)));
        Assert.All(drafts, d => Assert.Empty(cut.FindAll($"li[data-item={d.Id}]")));
    }

    [Fact]
    public void A_gates_choices_share_one_message_under_its_words_and_a_time_that_is_not_known_is_not_shown()
    {
        Open("actions");
        World.Asking(
            new GateChoice("f", "Where is the list kept?",
            [
                new("a", false, "In a file", "The list is read from it", "A move"),
                new("b", false, "Nowhere", "It is made each time", "A cache to add"),
            ])
            {
                Text = "**Where is the list kept?**",
            });
        var choices = World.Conversation(Owner)!.Items.Where(i => i.Widget is ChooseWidget { Open: true }).ToList();
        var gate = choices.Where(i => i.Belongs == "Gate b of DEM-PL-2").ToList();
        var away = choices.Except(gate).Single();

        var cut = Draw(Owner);

        Assert.Equal(3, gate.Count);
        var message = MessageOf(cut, gate[0].Id);
        Assert.All(gate, i => Assert.Same(message, MessageOf(cut, i.Id)));
        Assert.Contains("Gate b of DEM-PL-2", message.TextContent);
        Assert.Equal(gate[0].Widget!.At, DateTimeOffset.Parse(message.QuerySelector(":scope > time")!.GetAttribute("datetime")!, CultureInfo.InvariantCulture));
        Assert.Empty(MessageOf(cut, away.Id).QuerySelectorAll(":scope > time"));
    }

    [Fact]
    public void A_card_names_who_put_it_only_where_the_message_around_it_does_not()
    {
        Open("actions");
        var items = World.Conversation(Owner)!.Items.Where(i => i.Widget is { Open: true }).ToList();

        var cut = Draw(Owner);

        var own = items.Where(i => i.Widget!.From == "Owner of DEM-PL-2").ToList();
        var others = items.Except(own).ToList();
        Assert.NotEmpty(own);
        Assert.NotEmpty(others);
        Assert.All(own, i => Assert.DoesNotContain(i.Widget!.From, Li(cut, i.Id).TextContent));
        Assert.All(others, i => Assert.Contains(i.Widget!.From, Li(cut, i.Id).TextContent));
    }

    /// <summary>The open widgets of one message that has three or more, in the order they are drawn.</summary>
    private List<ConversationItem> Stack() =>
        [.. Items.Where(i => i.Widget is { Open: true } && i.Row is not null).GroupBy(i => i.Row).First(g => g.Count() >= 3)];

    [Fact]
    public async Task A_marker_says_how_many_open_actions_are_out_of_sight_and_a_marker_with_none_is_not_drawn()
    {
        Open("actions");
        var cut = Draw(Desk);
        Assert.Empty(cut.FindAll("button[data-hidden]"));

        await cut.InvokeAsync(() => cut.Instance.SetHidden(2, 0));

        var above = Assert.Single(cut.FindAll("button[data-hidden]"));
        Assert.Equal("above", above.GetAttribute("data-hidden"));
        Assert.Equal("2 above", above.TextContent);
        Assert.Equal("2 open actions above", above.GetAttribute("aria-label"));

        await cut.InvokeAsync(() => cut.Instance.SetHidden(0, 1));

        var below = Assert.Single(cut.FindAll("button[data-hidden]"));
        Assert.Equal("1 below", below.TextContent);
        Assert.Equal("1 open action below", below.GetAttribute("aria-label"));
    }

    [Fact]
    public void Focus_moves_on_after_an_answer_that_was_taken_with_something_to_say_and_that_is_not_drawn_as_a_failure()
    {
        Open("actions");
        var stack = Stack();
        const string Said = "Answered. The Desk has not taken its turn: paused.";
        var cut = Draw(Desk, new FakeCommands { Answer = new CommandOutcome(true, Said) });

        Answer(cut, stack[0]);

        FocusedOn(cut, stack[1].Id);
        Assert.Contains(Said, cut.Find("[role=status].answer-told").TextContent);
        Assert.DoesNotContain(cut.FindAll(".failed"), e => e.TextContent.Contains(Said));
    }

    [Fact]
    public async Task The_words_of_a_taken_answer_do_not_stay_beside_a_later_refusal()
    {
        var (cut, commands, stack) = await ToldOfAnAnswerAsync();

        commands.Answer = new CommandOutcome(false, "Not now.");
        Answer(cut, stack[1]);

        cut.WaitForAssertion(() => Assert.Contains("Not now.", Li(cut, stack[1].Id).TextContent));
        Assert.Empty(cut.FindAll(".answer-told"));
    }

    [Fact]
    public async Task The_words_of_a_taken_answer_go_once_a_message_is_sent_from_elsewhere_on_the_page()
    {
        var (cut, commands, _) = await ToldOfAnAnswerAsync();

        await cut.InvokeAsync(() => Services.GetRequiredService<SentMoves>().SayAsync(commands, Desk, "And the footer?", World.Conversation(Desk)));

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".answer-told")));
    }

    /// <summary>The Desk with a message already sent to it and one action answered since, with something said of it above the list.</summary>
    private async Task<(IRenderedComponent<ConversationView> Cut, FakeCommands Commands, IReadOnlyList<ConversationItem> Stack)> ToldOfAnAnswerAsync()
    {
        Open("actions");
        var stack = Stack();
        var commands = new FakeCommands { Answer = new CommandOutcome(true, "") };
        var cut = Draw(Desk, commands);
        await cut.InvokeAsync(() => Services.GetRequiredService<SentMoves>().SayAsync(commands, Desk, "Before the answer.", World.Conversation(Desk)));

        commands.Answer = new CommandOutcome(true, "The Desk has not taken its turn: paused.");
        Answer(cut, stack[0]);

        cut.WaitForAssertion(() => Assert.Contains("paused", cut.Find("[role=status].answer-told").TextContent));
        return (cut, commands, stack);
    }

    private static readonly DateTimeOffset Then = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private static ProposalWidget Queued() =>
        new("Desk", Then, "Retry a refused upload", "Make it resume.", "reviewed", 0, Salon.Core.Desk.Alongside, "", ProposalState.Waiting, null, "", Waits: ["SAL-PR-1"]);

    private static List<AngleSharp.Dom.IElement> WaitMoves(IRenderedComponent<ConversationView> cut) =>
        [.. Li(cut, "p1").QuerySelectorAll("button").Where(b => b.TextContent is "Start now" or "Drop wait")];

    [Theory]
    [InlineData("Start now", Widgets.StartNow)]
    [InlineData("Drop wait", Widgets.DropWait)]
    public void A_waiting_proposals_buttons_are_pressed_without_opening_its_line(string button, string option)
    {
        var commands = new FakeCommands();
        var cut = DrawOf(NodeKind.Desk, commands, [new("p1", Widget: Queued())]);

        Assert.NotNull(Li(cut, "p1").QuerySelector("button[aria-expanded=false]"));
        Assert.Equal(["Start now", "Drop wait"], WaitMoves(cut).Select(b => b.TextContent));
        Assert.All(WaitMoves(cut), b => Assert.Null(b.ParentElement!.Closest("button")));

        WaitMoves(cut).Single(b => b.TextContent == button).Click();

        Assert.Equal(("demo/n", "p1", option, null), Assert.Single(commands.Answered));

        Li(cut, "p1").QuerySelector("button[aria-expanded=false]")!.Click();

        Assert.NotNull(Li(cut, "p1").QuerySelector("dl.facts"));
        Assert.Equal(["Start now", "Drop wait"], WaitMoves(cut).Select(b => b.TextContent));
    }

    [Fact]
    public void A_refused_press_beside_a_shut_line_says_why()
    {
        var commands = new FakeCommands { Answer = new CommandOutcome(false, "The store is busy.") };
        var cut = DrawOf(NodeKind.Desk, commands, [new("p1", Widget: Queued())]);

        WaitMoves(cut)[0].Click();

        cut.WaitForAssertion(() => Assert.Contains("The store is busy.", Li(cut, "p1").QuerySelector("[role=alert]")!.TextContent));
        Assert.NotNull(Li(cut, "p1").QuerySelector("button[aria-expanded=false]"));
    }

    [Theory]
    [InlineData(HandoverState.Done, "Where things stand.", "begins a new session", true)]
    [InlineData(HandoverState.Done, "", "begins a new session", false)]
    [InlineData(HandoverState.Failed, "Where things stand.", "Not handed over. The turn failed.", false)]
    public void Only_a_hand_over_that_ended_the_session_says_so_and_opens_its_note(HandoverState state, string note, string says, bool opens)
    {
        var line = new HandoverWidget("Desk", DateTimeOffset.UnixEpoch, state) { Note = note, Reason = state == HandoverState.Failed ? "The turn failed." : "" };
        var cut = DrawOf(NodeKind.Desk, null, [new("h1", Widget: line)]);

        Assert.Contains(says, Li(cut, "h1").TextContent);
        Assert.Equal(state == HandoverState.Done, Li(cut, "h1").TextContent.Contains("Handed over.", StringComparison.Ordinal));
        if (!opens)
        {
            Assert.Null(Li(cut, "h1").QuerySelector("button"));
            return;
        }

        Li(cut, "h1").QuerySelector("button")!.Click();

        Assert.Contains("Where things stand.", cut.Find("[role=dialog]").TextContent);
    }

    [Theory]
    [InlineData(HandoverState.Waiting, "waiting for the agent's turn")]
    [InlineData(HandoverState.UnderWay, "Handing over")]
    public void A_hand_over_that_has_not_ended_says_neither_outcome_and_has_no_note_to_open(HandoverState state, string says)
    {
        var line = new HandoverWidget("Desk", DateTimeOffset.UnixEpoch, state) { Note = "Where things stand.", Reason = "The turn failed." };
        var cut = DrawOf(NodeKind.Desk, null, [new("h1", Widget: line)]);

        var text = Li(cut, "h1").TextContent;
        Assert.Contains(says, text);
        Assert.DoesNotContain("Handed over.", text);
        Assert.DoesNotContain("Not handed over.", text);
        Assert.Null(Li(cut, "h1").QuerySelector("button"));
    }

    [Fact]
    public void A_waiting_proposal_has_no_buttons_on_a_page_that_may_not_write()
    {
        var cut = DrawOf(NodeKind.Desk, null, [new("p1", Widget: Queued())]);

        Assert.NotNull(Li(cut, "p1").QuerySelector("button[aria-expanded=false]"));
        Assert.Empty(WaitMoves(cut));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_dismissed_draft_opens_to_the_text_as_edited(bool here)
    {
        var draft = new DraftItem("d1", "demo", "main", DraftActs.Message, "DEM-TK-9", "A word.", Then, DraftState.Open);
        var other = draft with { Id = "d2", Text = "Another.", State = DraftState.Dismissed };
        var feed = new AnsweringInConversationTests.ChangingConversationFeed(new Conversation([]) { Drafts = [draft] });
        Open("actions", _ => feed);
        var node = new WorldNode { Id = "demo/n", Kind = NodeKind.Desk, Label = "Desk", Repository = "demo", MayBeTalkedTo = true };
        IRenderedComponent<ConversationView> Drawn() => Render<ConversationView>(p => p
            .Add(x => x.Id, node.Id)
            .Add(x => x.Node, node)
            .Add(x => x.Commands, new DraftCommands())
            .Add(x => x.Docked, true));
        static string? Text(IRenderedComponent<ConversationView> cut, string id)
        {
            Li(cut, id).QuerySelector("button[aria-expanded=false]")?.Click();
            return Li(cut, id).QuerySelector("textarea.draft-text")!.GetAttribute("value");
        }

        var cut = Drawn();
        cut.Find("textarea.draft-text").Input("My version.");
        if (here)
        {
            Li(cut, "d1").QuerySelectorAll("button").Single(b => b.TextContent == "Dismiss").Click();
        }

        feed.Now = feed.Now with { Drafts = [draft with { State = DraftState.Dismissed }, other] };
        cut.Render();

        Assert.Equal("My version.", Text(cut, "d1"));
        Assert.Equal("Another.", Text(cut, "d2"));

        cut.Dispose();
        Assert.Equal("My version.", Text(Drawn(), "d1"));
    }

    /// <summary>A conversation of these items and drafts, of a node of this kind. With no commands the page may not write.</summary>
    private IRenderedComponent<ConversationView> DrawOf(NodeKind kind, ITaskCommands? commands, IReadOnlyList<ConversationItem> items, params DraftItem[] drafts)
    {
        return DrawFed(new OneConversationFeed(new Conversation(items) { Drafts = drafts }), kind, commands);
    }

    /// <param name="taskPage">As a task's own page draws it: the list does not scroll and there is no box to write in.</param>
    private IRenderedComponent<ConversationView> DrawFed(IWorldFeed feed, NodeKind kind, ITaskCommands? commands, bool taskPage = false)
    {
        Open("actions", _ => feed);
        var node = new WorldNode { Id = "demo/n", Kind = kind, Label = "Desk", Repository = "demo", MayBeTalkedTo = true };
        return Render<ConversationView>(p => p
            .Add(x => x.Id, node.Id)
            .Add(x => x.Node, node)
            .Add(x => x.Commands, commands)
            .Add(x => x.Docked, !taskPage)
            .Add(x => x.Writes, !taskPage));
    }

    private static ChooseWidget Answered(ChooseState state, string? taken = null, string? takenBy = null) =>
        new("Desk", Then, "How should it resume?", [new ChoiceOption("a", "From the record", "A short run", "A revert")], null, "", "", false, state, taken, takenBy);

    private static Widget Ended(string how) => how switch
    {
        "option" => Answered(ChooseState.Chosen, "a", "you"),
        "ticks" => Answered(ChooseState.Answered, takenBy: "you") with { Options = [], Ticks = [], Picked = ["a", "c"] },
        "no ticks" => Answered(ChooseState.Answered, takenBy: "you") with { Options = [], Ticks = [], Picked = [] },
        // A task's choice answered in words names no taker: only the reply says who.
        "words" => Answered(ChooseState.Answered) with { Replies = [new WorldMessage("you", "Start again", Then, Mine: true)] },
        "words not held" => Answered(ChooseState.Answered, takenBy: "you"),
        _ => new AskWidget("Desk", Then, "Is the heading kept?", "", "", AskState.Answered, [new WorldMessage("you", "Yes, keep it", Then, Mine: true)]),
    };

    [Theory]
    [InlineData("option", "Choice", "How should it resume?", "Chosen", "From the record by you")]
    [InlineData("ticks", "Choice", "How should it resume?", "Answered", "a, c by you")]
    [InlineData("no ticks", "Choice", "How should it resume?", "Answered", "none by you")]
    [InlineData("words", "Choice", "How should it resume?", "Answered", "Start again by you")]
    [InlineData("words not held", "Choice", "How should it resume?", "Answered", "by you")]
    [InlineData("question", "Question", "Is the heading kept?", "Answered", "you: Yes, keep it")]
    public void An_answered_action_is_one_line_with_its_answer_which_one_press_opens_to_the_card(string how, string kind, string headline, string state, string answer)
    {
        var cut = DrawOf(NodeKind.Desk, new FakeCommands(), [new("w1", Widget: Ended(how))]);
        var li = Li(cut, "w1");
        var line = li.QuerySelector("button[aria-expanded=false]")!;

        Assert.All([kind, headline, state, answer], words => Assert.Contains(words, line.TextContent));
        Assert.Equal(line.TextContent, li.QuerySelector("article")!.TextContent.Trim().Replace("\r", ""), ignoreAllWhiteSpace: true);
        Assert.False(li.HasAttribute("data-open-action"));

        line.Click();

        li = Li(cut, "w1");
        Assert.NotNull(li.QuerySelector("button[aria-expanded=true]"));
        Assert.NotNull(li.QuerySelector(how == "question" ? ".ask-question" : ".fork"));
    }

    [Theory]
    [InlineData("question")]
    [InlineData("option")]
    public void A_tasks_answered_question_or_choice_takes_a_follow_up_after_one_press_on_its_line(string how)
    {
        var commands = new FakeCommands();
        var cut = DrawOf(NodeKind.Task, commands, [new("q1", Widget: Ended(how))]);
        Assert.Empty(cut.FindAll("textarea[placeholder='Follow up']"));

        Li(cut, "q1").QuerySelector("button[aria-expanded=false]")!.Click();
        cut.Find("textarea[placeholder='Follow up']").Input("And the footer?");
        Li(cut, "q1").QuerySelectorAll("button").Single(b => b.TextContent == "Reply").Click();

        Assert.Equal(("demo/n", "q1", null, "And the footer?"), Assert.Single(commands.Answered));
    }

    [Fact]
    public void An_ended_draft_and_an_unknown_tool_are_lines_that_open()
    {
        var other = new OtherWidget("estimate", "Desk", Then, [new("size", "small")]);
        var draft = new DraftItem("d1", "demo", "main", DraftActs.Message, "DEM-TK-9", "A word.", Then, DraftState.Dismissed);

        var cut = DrawOf(NodeKind.Desk, new FakeCommands(), [new("w1", Widget: other)], draft);

        Assert.Empty(cut.FindAll("textarea.draft-text, dl.facts"));
        Assert.Contains("Dismissed", Li(cut, "d1").QuerySelector("button[aria-expanded=false]")!.TextContent);
        Assert.All(["estimate", "small"], words => Assert.Contains(words, Li(cut, "w1").QuerySelector("button[aria-expanded=false]")!.TextContent));

        Li(cut, "d1").QuerySelector("button[aria-expanded=false]")!.Click();
        Li(cut, "w1").QuerySelector("button[aria-expanded=false]")!.Click();

        Assert.Equal("A word.", cut.Find("textarea.draft-text").GetAttribute("value"));
        Assert.Contains("size", cut.Find("dl.facts").TextContent);
    }

    private static void Answer(IRenderedComponent<ConversationView> cut, ConversationItem item)
    {
        var li = Li(cut, item.Id);
        switch (item.Widget)
        {
            case ChooseWidget:
                li.QuerySelector("button[aria-label^='Take the option']")!.Click();
                break;
            case ProposalWidget:
                li.QuerySelectorAll("button").First(b => b.TextContent == "Approve").Click();
                break;
            default:
                li.QuerySelector("textarea")!.Input("Yes.");
                Li(cut, item.Id).QuerySelectorAll("button").First(b => b.TextContent == "Reply").Click();
                break;
        }
    }

    private List<object?[]> Focuses => [.. Script.Of("focusAction")];

    [Fact]
    public void Reply_goes_to_the_desks_message_and_a_tasks_matter_left_unanswered_is_not_marked_as_waiting()
    {
        var matter = new PassedWidget("Exports", DateTimeOffset.UnixEpoch, "Export file format", "Two formats?", PassedState.Answered, PassedMatter.Gap) { Reply = "m2" };
        var cut = DrawOf(NodeKind.Desk, new FakeCommands(),
        [
            new("a1", Widget: matter),
            new("m2", new("Desk", "Keep the one format.", DateTimeOffset.UnixEpoch, false, null)),
            new("t1", Widget: matter with { State = PassedState.NotAnswered, Matter = PassedMatter.Task, Reply = null }),
        ]);

        Li(cut, "a1").QuerySelector("button.reply")!.Click();

        FocusedOn(cut, "m2");
        Assert.Equal("-1", cut.Find("li[data-message=m2]").GetAttribute("tabindex"));
        Assert.Empty(OpenCards(cut));
    }

    /// <summary>The script was last asked to focus this item, or the box to write in where none is given.</summary>
    private void FocusedOn(IRenderedComponent<ConversationView> cut, string? item) =>
        cut.WaitForAssertion(() => Assert.Equal(item, Focuses.Last()[1]));

    [Fact]
    public void After_an_answer_focus_goes_to_the_next_open_card_on_the_page_and_after_the_last_to_the_box()
    {
        Open("actions");
        var commands = new FakeCommands();
        var cut = Draw(Desk, commands);
        var drawn = OpenCards(cut);
        var stack = Stack();
        var last = Items.Single(i => i.Id == drawn[^1]);
        // The third of the stack is followed by a card of a later message.
        Assert.NotEqual(stack[2].Id, drawn[^1]);

        foreach (var item in stack.Take(3))
        {
            Answer(cut, item);
            FocusedOn(cut, drawn[drawn.IndexOf(item.Id) + 1]);
        }

        Answer(cut, last);
        FocusedOn(cut, null);
        Assert.Equal(4, commands.Answered.Count);
    }

    [Theory]
    [InlineData(ProposalState.Waiting, "Start now", ProposalState.Approved)]
    [InlineData(ProposalState.Waiting, "Drop wait", ProposalState.Dropped)]
    [InlineData(ProposalState.Held, "Start now", ProposalState.Approved)]
    public void After_a_waiting_or_held_proposal_is_moved_on_focus_goes_to_its_own_line(ProposalState before, string button, ProposalState after)
    {
        var proposal = Queued() with { State = before };
        var feed = new AnsweringInConversationTests.ChangingConversationFeed(new Conversation([new("p1", Widget: proposal)]));
        var cut = DrawFed(feed, NodeKind.Desk, new FakeCommands());

        WaitMoves(cut).Single(b => b.TextContent == button).Click();
        FocusedOn(cut, "p1");

        // The change is read only after the answer. A held proposal's card gives way to a new line then.
        feed.Now = new Conversation([new("p1", Widget: proposal with { State = after })]);
        cut.Render();

        cut.WaitForAssertion(() => Assert.Equal(before == ProposalState.Held ? 2 : 1, Focuses.Count));
        FocusedOn(cut, "p1");
    }

    [Theory]
    [InlineData("Dismiss")]
    [InlineData("Release")]
    public void After_a_fork_is_dismissed_or_released_focus_goes_to_its_own_line(string button)
    {
        var fork = button == "Dismiss" ? Answered(ChooseState.Open) : Answered(ChooseState.Chosen, "a", "you") with { Holding = new ForkHolding("still held", false) };
        var commands = new FakeCommands();
        // Another open fork, which is where focus goes after an answer.
        var cut = DrawOf(NodeKind.Desk, commands, [new("w1", Widget: fork), new("w2", Widget: Answered(ChooseState.Open))]);
        AngleSharp.Dom.IElement Button(string name) => Li(cut, "w1").QuerySelectorAll("button").Single(b => b.TextContent == name);

        Button(button).Click();
        if (button == "Dismiss")
        {
            Li(cut, "w1").QuerySelector("form.dismiss-why")!.Submit();
        }

        FocusedOn(cut, "w1");
        Assert.Single(commands.Answered);
    }

    [Fact]
    public void After_the_last_answer_on_a_page_with_no_box_focus_goes_to_the_answered_items_line()
    {
        var asked = new ConversationItem("w1", Widget: Answered(ChooseState.Open));
        var feed = new AnsweringInConversationTests.ChangingConversationFeed(new Conversation([asked]));
        var cut = DrawFed(feed, NodeKind.Task, new FakeCommands(), taskPage: true);

        Answer(cut, asked);
        FocusedOn(cut, "w1");

        feed.Now = new Conversation([asked with { Widget = Ended("option") }]);
        cut.Render();

        cut.WaitForAssertion(() => Assert.Equal(2, Focuses.Count));
        FocusedOn(cut, "w1");
    }

    [Fact]
    public void The_words_of_a_taken_answer_go_once_a_draft_is_sent()
    {
        var draft = new DraftItem("d1", "demo", "main", DraftActs.Message, "DEM-TK-9", "A word.", Then, DraftState.Open);
        var asked = new ConversationItem("w1", Widget: Answered(ChooseState.Open));
        var commands = new DraftCommands { Reply = new CommandOutcome(true, "The Desk has not taken its turn: paused.") };
        var cut = DrawOf(NodeKind.Desk, commands, [asked], draft);
        Answer(cut, asked);
        cut.WaitForAssertion(() => Assert.Contains("paused", cut.Find("[role=status].answer-told").TextContent));

        Li(cut, "d1").QuerySelector("button.primary")!.Click();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".answer-told")));
        Assert.Single(commands.Sent);
    }

    [Fact]
    public void A_refused_answer_leaves_the_focus_where_it_was()
    {
        Open("actions");
        var stack = Stack();
        var cut = Draw(Desk, new FakeCommands { Answer = new CommandOutcome(false, "Not now.") });

        Answer(cut, stack[0]);

        cut.WaitForAssertion(() => Assert.Contains("Not now.", Li(cut, stack[0].Id).TextContent));
        Assert.Empty(Focuses);
    }
}
