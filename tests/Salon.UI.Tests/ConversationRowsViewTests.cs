using Bunit;
using Salon.Core;
using Salon.Mock;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>Where the window is wide and the conversation is rowed, the bar draws each message with its actions beside it.</summary>
public class ConversationRowsViewTests : PlaneContext
{
    private const string Desk = "demo/@desk";

    private IReadOnlyList<ConversationItem> Items => World.Conversation(Desk)!.Items;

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

    [Fact]
    public async Task An_open_action_stands_in_the_lane_of_the_row_of_the_message_that_prompted_it_and_not_above_the_list()
    {
        Open("actions");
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
        Open("actions");
        var open = Items.Single(i => i.Widget is { Open: true } && i.Row is null && i.Belongs is not null);

        var cut = await DrawAsync(Desk, spread: true);

        var row = Li(cut, open.Id).Closest(".row")!;
        Assert.Equal(open.Belongs, row.QuerySelector(".row-belongs")!.TextContent);
        Assert.Empty(row.QuerySelectorAll(".message-cell li[data-item]"));
    }

    [Fact]
    public async Task An_action_in_the_lane_does_not_name_its_agent_above_its_card_where_its_row_has_a_message_or_a_heading()
    {
        Open("actions");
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
        Open("actions");
        var cut = await DrawAsync(Desk, spread: false);

        var open = Items.Where(i => i.Widget is { Open: true }).ToList();
        Assert.NotEmpty(open);
        Assert.All(open, i => Assert.Single(Li(cut, i.Id).QuerySelectorAll(":scope > .who")));
    }

    [Fact]
    public async Task An_answered_action_is_one_line_under_its_message_and_not_in_the_lane()
    {
        Open("actions");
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
        Open("actions");

        var cut = await DrawAsync(Desk, spread: true);

        Assert.Empty(cut.FindAll("nav.waiting-strip"));
    }

    [Fact]
    public async Task Where_the_window_is_not_wide_the_open_actions_stand_first_and_the_strip_is_drawn()
    {
        Open("actions");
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
        Open("actions");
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
        Open("actions");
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
        Open("actions");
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

    [Fact]
    public async Task A_refused_answer_leaves_the_focus_where_it_was()
    {
        Open("actions");
        var stack = LaneRows().First(r => r.Count >= 2);
        var cut = await DrawAsync(Desk, spread: true, new FakeCommands { Answer = new CommandOutcome(false, "Not now.") });

        Answer(cut, stack[0]);

        cut.WaitForAssertion(() => Assert.Contains("Not now.", Li(cut, stack[0].Id).TextContent));
        Assert.Empty(Focuses);
    }

    [Fact]
    public async Task Where_in_rows_a_marker_says_how_many_open_actions_are_out_of_sight_and_a_marker_with_none_is_not_drawn()
    {
        Open("actions");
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
        Open("actions");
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
