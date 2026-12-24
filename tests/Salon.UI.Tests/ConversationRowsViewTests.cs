using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>
/// Where the window is wide and the conversation is rowed, the bar draws each message with its actions beside it; where the
/// conversation is inline, it draws them inside their messages at every width.
/// </summary>
public class ConversationRowsViewTests : PlaneContext
{
    private const string Desk = "demo/@desk";
    private const string Owner = "demo/@plan/DEM-PL-2";

    private IReadOnlyList<ConversationItem> Items => World.Conversation(Desk)!.Items;

    /// <summary>The scene's Desk drawn as a real conversation is: rowed, and not inline.</summary>
    private void OpenLane()
    {
        Open("actions");
        World.Inline(Desk, false);
    }

    /// <summary>The message around an item. The search starts above the item, which is itself such a list entry where it is drawn loose.</summary>
    private static AngleSharp.Dom.IElement MessageOf(IRenderedComponent<ConversationView> cut, string item) => Li(cut, item).ParentElement!.Closest(".said > li")!;

    private async Task<IRenderedComponent<ConversationView>> DrawAsync(string id, bool spread, ITaskCommands? commands = null)
    {
        var cut = Render<ConversationView>(p => p
            .Add(x => x.Id, id)
            .Add(x => x.Node, World.World.Find(id)!)
            .Add(x => x.Commands, commands ?? World)
            .Add(x => x.Docked, true));
        if (spread)
        {
            await cut.InvokeAsync(() => cut.Instance.SetSpread(true));
        }

        return cut;
    }

    private static AngleSharp.Dom.IElement Li(IRenderedComponent<ConversationView> cut, string item) => cut.Find($"li[data-item={item}]");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Inline_every_open_action_stands_inside_a_message_in_one_column_at_every_width(bool spread)
    {
        Open("actions");
        // Neither has a message or says what it belongs to.
        var loose = World.Ask(Desk, "Desk", "Is this one drawn too?", "Nothing prompted it.", "DEM-TK-9");
        World.Draft(Desk, new DraftItem("d2", "demo", "main", DraftActs.Message, "DEM-TK-9", "A word.", MockWorld.Start, DraftState.Open));
        var open = Items.Where(i => i.Widget is { Open: true }).ToList();
        var drafts = World.Conversation(Desk)!.Drafts.Where(d => d.Live).ToList();

        var cut = await DrawAsync(Desk, spread);

        Assert.All(open, i => Assert.NotNull(MessageOf(cut, i.Id)));
        Assert.All(drafts, d => Assert.NotNull(MessageOf(cut, d.Id)));
        Assert.All(open.Where(i => i.Row is not null), i => Assert.Contains(Items.Single(m => m.Id == i.Row).Message!.Text.Split('\n')[0], MessageOf(cut, i.Id).TextContent));
        Assert.All(drafts.Where(d => d.Row is not null), d => Assert.Contains(Items.Single(m => m.Id == d.Row).Message!.Text, MessageOf(cut, d.Id).TextContent));
        Assert.Contains(loose, open.Select(i => i.Id));
        Assert.Empty(cut.FindAll(".actions-lane"));
        Assert.Empty(cut.FindAll("nav.waiting-strip"));
    }

    [Fact]
    public async Task Inline_a_gates_choices_share_one_message_under_its_words_and_a_time_that_is_not_known_is_not_shown()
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

        var cut = await DrawAsync(Owner, spread: false);

        Assert.Equal(3, gate.Count);
        var message = MessageOf(cut, gate[0].Id);
        Assert.All(gate, i => Assert.Same(message, MessageOf(cut, i.Id)));
        Assert.Contains("Gate b of DEM-PL-2", message.TextContent);
        Assert.Equal(Format.Time(gate[0].Widget!.At), message.QuerySelector(":scope > time")!.TextContent);
        Assert.Empty(MessageOf(cut, away.Id).QuerySelectorAll(":scope > time"));
    }

    [Fact]
    public async Task Inline_a_card_names_who_put_it_only_where_the_message_around_it_does_not()
    {
        Open("actions");
        var items = World.Conversation(Owner)!.Items.Where(i => i.Widget is { Open: true }).ToList();

        var cut = await DrawAsync(Owner, spread: false);

        var own = items.Where(i => i.Widget!.From == "Owner of DEM-PL-2").ToList();
        var others = items.Except(own).ToList();
        Assert.NotEmpty(own);
        Assert.NotEmpty(others);
        Assert.All(own, i => Assert.DoesNotContain(i.Widget!.From, Li(cut, i.Id).TextContent));
        Assert.All(others, i => Assert.Contains(i.Widget!.From, Li(cut, i.Id).TextContent));
    }

    [Fact]
    public async Task Inline_focus_goes_after_an_answer_to_the_next_action_of_the_message_without_the_window_being_wide()
    {
        Open("actions");
        var stack = Items.Where(i => i.Widget is { Open: true } && i.Row is not null)
            .GroupBy(i => i.Row).First(g => g.Count() >= 3).ToList();
        var cut = await DrawAsync(Desk, spread: false, new FakeCommands());

        Answer(cut, stack[0]);

        FocusedOn(cut, stack[1].Id);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Inline_the_markers_are_drawn_at_every_width(bool spread)
    {
        Open("actions");
        var cut = await DrawAsync(Desk, spread);

        await cut.InvokeAsync(() => cut.Instance.SetHidden(2, 1));

        Assert.Equal(["2 above", "1 below"], cut.FindAll("button[data-hidden]").Select(b => b.TextContent));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task In_rows_focus_moves_on_after_an_answer_that_was_taken_with_something_to_say_and_that_is_not_drawn_as_a_failure(bool inline)
    {
        if (inline)
        {
            Open("actions");
        }
        else
        {
            OpenLane();
        }

        IReadOnlyList<ConversationItem> stack = inline
            ? [.. Items.Where(i => i.Widget is { Open: true } && i.Row is not null).GroupBy(i => i.Row).First(g => g.Count() >= 3)]
            : LaneRows().First(r => r.Count >= 2);
        const string Said = "Answered. The Desk has not taken its turn: paused.";
        var cut = await DrawAsync(Desk, spread: !inline, new FakeCommands { Answer = new CommandOutcome(true, Said) });

        Answer(cut, stack[0]);

        FocusedOn(cut, stack[1].Id);
        Assert.Contains(Said, cut.Find("[role=status].answer-told").TextContent);
        Assert.DoesNotContain(cut.FindAll(".failed"), e => e.TextContent.Contains(Said));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_words_of_a_taken_answer_do_not_stay_beside_a_later_refusal(bool inline)
    {
        var (cut, commands, stack) = await ToldOfAnAnswerAsync(inline);

        commands.Answer = new CommandOutcome(false, "Not now.");
        Answer(cut, stack[1]);

        cut.WaitForAssertion(() => Assert.Contains("Not now.", Li(cut, stack[1].Id).TextContent));
        Assert.Empty(cut.FindAll(".answer-told"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_words_of_a_taken_answer_go_once_a_message_is_sent_from_elsewhere_on_the_page(bool inline)
    {
        var (cut, commands, _) = await ToldOfAnAnswerAsync(inline);

        await cut.InvokeAsync(() => Services.GetRequiredService<SentMoves>().SayAsync(commands, Desk, "And the footer?", World.Conversation(Desk)));

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll(".answer-told")));
    }

    /// <summary>The Desk in rows with a message already sent to it and one action answered since, with something said of it above the list.</summary>
    private async Task<(IRenderedComponent<ConversationView> Cut, FakeCommands Commands, IReadOnlyList<ConversationItem> Stack)> ToldOfAnAnswerAsync(bool inline)
    {
        if (inline)
        {
            Open("actions");
        }
        else
        {
            OpenLane();
        }

        var stack = LaneRows().First(r => r.Count >= 2);
        var commands = new FakeCommands { Answer = new CommandOutcome(true, "") };
        var cut = await DrawAsync(Desk, spread: !inline, commands);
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
    public void Inline_a_waiting_proposals_buttons_are_pressed_without_opening_its_line(string button, string option)
    {
        var commands = new FakeCommands();
        var cut = DrawInline(NodeKind.Desk, commands, [new("p1", Widget: Queued())]);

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
    public void Inline_a_refused_press_beside_a_shut_line_says_why()
    {
        var commands = new FakeCommands { Answer = new CommandOutcome(false, "The store is busy.") };
        var cut = DrawInline(NodeKind.Desk, commands, [new("p1", Widget: Queued())]);

        WaitMoves(cut)[0].Click();

        cut.WaitForAssertion(() => Assert.Contains("The store is busy.", Li(cut, "p1").QuerySelector("[role=alert]")!.TextContent));
        Assert.NotNull(Li(cut, "p1").QuerySelector("button[aria-expanded=false]"));
    }

    [Fact]
    public void Inline_a_waiting_proposal_has_no_buttons_on_a_page_that_may_not_write()
    {
        var cut = DrawInline(NodeKind.Desk, null, [new("p1", Widget: Queued())]);

        Assert.NotNull(Li(cut, "p1").QuerySelector("button[aria-expanded=false]"));
        Assert.Empty(WaitMoves(cut));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Inline_a_dismissed_draft_opens_to_the_text_as_edited(bool here)
    {
        var draft = new DraftItem("d1", "demo", "main", DraftActs.Message, "DEM-TK-9", "A word.", Then, DraftState.Open);
        var other = draft with { Id = "d2", Text = "Another.", State = DraftState.Dismissed };
        var feed = new AnsweringInConversationTests.ChangingConversationFeed(new Conversation([]) { Rowed = true, Inline = true, Drafts = [draft] });
        Open("actions", _ => feed);
        var node = new WorldNode { Id = "demo/n", Kind = NodeKind.Desk, Label = "Desk", Repository = "demo", MayBeTalkedTo = true };
        IRenderedComponent<ConversationView> Draw() => Render<ConversationView>(p => p
            .Add(x => x.Id, node.Id)
            .Add(x => x.Node, node)
            .Add(x => x.Commands, new DraftCommands())
            .Add(x => x.Docked, true));
        static string? Text(IRenderedComponent<ConversationView> cut, string id)
        {
            Li(cut, id).QuerySelector("button[aria-expanded=false]")?.Click();
            return Li(cut, id).QuerySelector("textarea.draft-text")!.GetAttribute("value");
        }

        var cut = Draw();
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
        Assert.Equal("My version.", Text(Draw(), "d1"));
    }

    /// <summary>An inline conversation of these items and drafts, of a node of this kind. With no commands the page may not write.</summary>
    private IRenderedComponent<ConversationView> DrawInline(NodeKind kind, ITaskCommands? commands, IReadOnlyList<ConversationItem> items, params DraftItem[] drafts)
    {
        Open("actions", _ => new OneConversationFeed(new Conversation(items) { Rowed = true, Inline = true, Drafts = drafts }));
        var node = new WorldNode { Id = "demo/n", Kind = kind, Label = "Desk", Repository = "demo", MayBeTalkedTo = true };
        return Render<ConversationView>(p => p
            .Add(x => x.Id, node.Id)
            .Add(x => x.Node, node)
            .Add(x => x.Commands, commands)
            .Add(x => x.Docked, true));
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
    public void Inline_an_answered_action_is_one_line_with_its_answer_which_one_press_opens_to_the_card(string how, string kind, string headline, string state, string answer)
    {
        var cut = DrawInline(NodeKind.Desk, new FakeCommands(), [new("w1", Widget: Ended(how))]);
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

    [Fact]
    public void Inline_a_tasks_answered_question_takes_a_follow_up_after_one_press_on_its_line()
    {
        var commands = new FakeCommands();
        var cut = DrawInline(NodeKind.Task, commands, [new("q1", Widget: Ended("question"))]);
        Assert.Empty(cut.FindAll("textarea[placeholder='Follow up']"));

        Li(cut, "q1").QuerySelector("button[aria-expanded=false]")!.Click();
        cut.Find("textarea[placeholder='Follow up']").Input("And the footer?");
        Li(cut, "q1").QuerySelectorAll("button").Single(b => b.TextContent == "Reply").Click();

        Assert.Equal(("demo/n", "q1", null, "And the footer?"), Assert.Single(commands.Answered));
    }

    [Fact]
    public void Inline_an_ended_draft_and_an_unknown_tool_are_lines_that_open()
    {
        var other = new OtherWidget("estimate", "Desk", Then, [new("size", "small")]);
        var draft = new DraftItem("d1", "demo", "main", DraftActs.Message, "DEM-TK-9", "A word.", Then, DraftState.Dismissed);

        var cut = DrawInline(NodeKind.Desk, new FakeCommands(), [new("w1", Widget: other)], draft);

        Assert.Empty(cut.FindAll("textarea.draft-text, dl.facts"));
        Assert.Contains("Dismissed", Li(cut, "d1").QuerySelector("button[aria-expanded=false]")!.TextContent);
        Assert.All(["estimate", "small"], words => Assert.Contains(words, Li(cut, "w1").QuerySelector("button[aria-expanded=false]")!.TextContent));

        Li(cut, "d1").QuerySelector("button[aria-expanded=false]")!.Click();
        Li(cut, "w1").QuerySelector("button[aria-expanded=false]")!.Click();

        Assert.Equal("A word.", cut.Find("textarea.draft-text").GetAttribute("value"));
        Assert.Contains("size", cut.Find("dl.facts").TextContent);
    }

    [Fact]
    public async Task An_open_action_stands_in_the_lane_of_the_row_of_the_message_that_prompted_it_and_not_above_the_list()
    {
        OpenLane();
        var open = Items.First(i => i.Widget is { Open: true } && i.Row is not null);
        var text = Items.Single(i => i.Id == open.Row).Message!.Text;

        var cut = await DrawAsync(Desk, spread: true);

        var li = Li(cut, open.Id);
        Assert.NotNull(li.Closest(".actions-lane"));
        Assert.Contains(text, li.Closest(".row")!.QuerySelector(".message-cell")!.TextContent);
        Assert.Empty(cut.FindAll(".said-scroll > ol.said > li[data-item]"));
        Assert.All(Items.Where(i => i.Widget is { Open: true }), i => Assert.NotNull(Li(cut, i.Id).Closest(".actions-lane")));
    }

    [Fact]
    public async Task An_action_no_message_prompted_heads_its_own_row_with_what_it_belongs_to()
    {
        OpenLane();
        var open = Items.Single(i => i.Widget is { Open: true } && i.Row is null && i.Belongs is not null);

        var cut = await DrawAsync(Desk, spread: true);

        var row = Li(cut, open.Id).Closest(".row")!;
        Assert.Equal(open.Belongs, row.QuerySelector(".row-belongs")!.TextContent);
        Assert.Empty(row.QuerySelectorAll(".message-cell li[data-item]"));
    }

    [Fact]
    public async Task An_action_in_the_lane_does_not_name_its_agent_above_its_card_where_its_row_has_a_message_or_a_heading()
    {
        OpenLane();
        var cut = await DrawAsync(Desk, spread: true);

        var open = Items.Where(i => i.Widget is { Open: true }).ToList();
        Assert.Contains(open, i => i.Row is not null);
        Assert.Contains(open, i => i.Row is null);
        Assert.All(open, i => Assert.Empty(Li(cut, i.Id).QuerySelectorAll(":scope > .who")));
        Assert.All(open.Where(i => i.Row is null), i => Assert.NotNull(Li(cut, i.Id).Closest(".row")!.QuerySelector(".row-belongs")));
    }

    [Fact]
    public async Task An_action_outside_the_lane_names_its_agent_above_its_card()
    {
        OpenLane();
        var cut = await DrawAsync(Desk, spread: false);

        var open = Items.Where(i => i.Widget is { Open: true }).ToList();
        Assert.NotEmpty(open);
        Assert.All(open, i => Assert.Single(Li(cut, i.Id).QuerySelectorAll(":scope > .who")));
    }

    [Fact]
    public async Task An_answered_action_is_one_line_under_its_message_and_not_in_the_lane()
    {
        OpenLane();
        var answered = Items.First(i => i.Widget is { Pending: PendingState.Answered } && i.Row is not null);
        var text = Items.Single(i => i.Id == answered.Row).Message!.Text;

        var cut = await DrawAsync(Desk, spread: true);

        Assert.Empty(cut.FindAll($"li[data-item={answered.Id}]"));
        var row = cut.FindAll(".row").Single(r => r.QuerySelector(".message-cell")!.TextContent.Contains(text));
        var line = Assert.Single(row.QuerySelectorAll(".action-lines li"), l => l.TextContent.Contains(answered.Widget!.Summary));
        Assert.Contains(answered.Widget!.Label, line.TextContent);
        Assert.Empty(row.QuerySelectorAll(".actions-lane li"));
    }

    [Fact]
    public async Task The_waiting_strip_is_not_drawn_where_the_conversation_is_in_rows()
    {
        OpenLane();

        var cut = await DrawAsync(Desk, spread: true);

        Assert.Empty(cut.FindAll("nav.waiting-strip"));
    }

    [Fact]
    public async Task Where_the_window_is_not_wide_the_open_actions_stand_first_and_the_strip_is_drawn()
    {
        OpenLane();
        var open = Items.Where(i => i.Widget is { Open: true }).ToList();

        var cut = await DrawAsync(Desk, spread: false);

        Assert.Empty(cut.FindAll(".actions-lane"));
        Assert.Equal(open.AsEnumerable().Reverse().Select(i => i.Id), cut.FindAll(".said > li[data-item]").Take(open.Count).Select(l => l.GetAttribute("data-item")));
        Assert.Equal(open.Count, cut.FindAll("nav.waiting-strip button").Count);
    }

    [Fact]
    public async Task A_conversation_that_is_not_rowed_is_drawn_as_before_even_where_an_item_carries_a_row()
    {
        Open("questions");
        var agent = World.World.Nodes.Single(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true }).Id;
        var said = World.Say(agent, "Agent", "A word.");
        World.Ask(agent, "Agent", "Is this drawn beside the word?", "No lane exists.", "nothing", row: said);
        Assert.Contains(World.Conversation(agent)!.Items, i => i.Row == said);

        var cut = await DrawAsync(agent, spread: true);

        await cut.InvokeAsync(() => cut.Instance.SetHidden(2, 1));

        Assert.Empty(cut.FindAll(".actions-lane"));
        Assert.Empty(cut.FindAll(".row"));
        Assert.Empty(cut.FindAll(".lane-marker button"));
        Assert.NotEmpty(cut.FindAll("nav.waiting-strip button"));
    }

    /// <summary>The open actions of the lane, in the order they are drawn, with the rows that hold them.</summary>
    private IReadOnlyList<IReadOnlyList<ConversationItem>> LaneRows() =>
    [
        .. ConversationRows.Of([.. Items.Reverse()], [])
            .Where(r => r.Message is not null || r.Belongs is not null)
            .Select(r => (IReadOnlyList<ConversationItem>)[.. r.OpenActions.Select(a => a.Item).OfType<ConversationItem>()])
            .Where(r => r.Count > 0),
    ];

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
                // Outside the lane a question's box is behind its thread.
                if (li.QuerySelector("textarea") is null)
                {
                    li.QuerySelector("button.thread-toggle")!.Click();
                    li = Li(cut, item.Id);
                }

                li.QuerySelector("textarea")!.Input("Yes.");
                Li(cut, item.Id).QuerySelectorAll("button").First(b => b.TextContent == "Reply").Click();
                break;
        }
    }

    private List<object?[]> Focuses => [.. Script.Of("focusAction")];

    /// <summary>The script was last asked to focus this item, or the box to write in where none is given.</summary>
    private void FocusedOn(IRenderedComponent<ConversationView> cut, string? item) =>
        cut.WaitForAssertion(() => Assert.Equal(item, Focuses.Last()[1]));

    [Fact]
    public async Task A_compact_action_in_the_lane_shows_its_title_line_and_buttons_and_keeps_its_body_behind_Details()
    {
        OpenLane();
        var item = Items.First(i => i.Widget is ChooseWidget { Open: true, Why.Length: > 0 } && i.Row is not null);
        var choose = (ChooseWidget)item.Widget!;
        var cut = await DrawAsync(Desk, spread: true);
        var li = Li(cut, item.Id);

        Assert.Equal(choose.Fork, li.QuerySelector(".compact-title")!.TextContent);
        Assert.Equal(Format.Cut(choose.Why, 100), li.QuerySelector(".compact-line")!.TextContent);
        Assert.Equal(choose.Options.Count, li.QuerySelectorAll("button[aria-label^='Take the option']").Length);
        Assert.Empty(li.QuerySelectorAll(".details"));
        Assert.DoesNotContain(choose.Options[0].LeadsTo, li.TextContent);
        var details = li.QuerySelectorAll("button").Single(b => b.TextContent == "Details");
        Assert.Equal("false", details.GetAttribute("aria-expanded"));

        details.Click();

        li = Li(cut, item.Id);
        Assert.Contains(choose.Options[0].LeadsTo, li.QuerySelector(".details")!.TextContent);
        Assert.Equal("true", li.QuerySelectorAll("button").Single(b => b.TextContent == "Details").GetAttribute("aria-expanded"));
        Assert.Equal(choose.Options.Count, li.QuerySelectorAll("button[aria-label^='Take the option']").Length);
    }

    [Fact]
    public async Task The_same_action_where_the_lane_is_not_drawn_is_not_compact()
    {
        OpenLane();
        var item = Items.First(i => i.Widget is ChooseWidget { Open: true } && i.Row is not null);
        var choose = (ChooseWidget)item.Widget!;

        var cut = await DrawAsync(Desk, spread: false);

        var li = Li(cut, item.Id);
        Assert.Empty(li.QuerySelectorAll(".compact-title, .details-toggle"));
        Assert.Contains(choose.Options[0].LeadsTo, li.TextContent);
    }

    [Fact]
    public async Task After_an_answer_focus_goes_to_the_next_action_of_the_row_then_of_the_lane_then_to_the_box()
    {
        OpenLane();
        var rows = LaneRows();
        var stack = rows.First(r => r.Count >= 3);
        var later = rows.SkipWhile(r => r != stack).Skip(1).First()[0];
        var last = rows[^1][^1];
        var commands = new FakeCommands();
        var cut = await DrawAsync(Desk, spread: true, commands);

        Answer(cut, stack[0]);
        FocusedOn(cut, stack[1].Id);

        Answer(cut, stack[1]);
        FocusedOn(cut, stack[2].Id);

        Answer(cut, stack[2]);
        FocusedOn(cut, later.Id);

        Answer(cut, last);
        FocusedOn(cut, null);
        Assert.Equal(4, commands.Answered.Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_refused_answer_leaves_the_focus_where_it_was(bool inline)
    {
        if (inline)
        {
            Open("actions");
        }
        else
        {
            OpenLane();
        }

        var stack = LaneRows().First(r => r.Count >= 2);
        var cut = await DrawAsync(Desk, spread: true, new FakeCommands { Answer = new CommandOutcome(false, "Not now.") });

        Answer(cut, stack[0]);

        cut.WaitForAssertion(() => Assert.Contains("Not now.", Li(cut, stack[0].Id).TextContent));
        Assert.Empty(Focuses);
    }

    [Fact]
    public async Task Where_in_rows_a_marker_says_how_many_open_actions_are_out_of_sight_and_a_marker_with_none_is_not_drawn()
    {
        OpenLane();
        var cut = await DrawAsync(Desk, spread: true);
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
    public async Task Where_the_conversation_is_not_in_rows_no_marker_is_drawn_and_the_strip_stays()
    {
        OpenLane();
        var cut = await DrawAsync(Desk, spread: false);

        await cut.InvokeAsync(() => cut.Instance.SetHidden(2, 1));

        Assert.Empty(cut.FindAll("button[data-hidden]"));
        Assert.NotEmpty(cut.FindAll("nav.waiting-strip button"));
    }

    [Fact]
    public async Task With_nothing_open_no_lane_is_drawn()
    {
        Open("questions");
        World.Rowed(Desk);
        World.Say(Desk, "Desk", "Nothing waits on you.");

        var cut = await DrawAsync(Desk, spread: true);

        Assert.NotEmpty(cut.FindAll(".row"));
        Assert.Empty(cut.FindAll(".actions-lane"));
    }
}
