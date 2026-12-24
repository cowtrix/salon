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

    private async Task<IRenderedComponent<ConversationView>> DrawAsync(string id, bool spread)
    {
        var cut = Render<ConversationView>(p => p
            .Add(x => x.Id, id)
            .Add(x => x.Node, World.World.Find(id)!)
            .Add(x => x.Commands, World)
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

        Assert.Empty(cut.FindAll(".actions-lane"));
        Assert.Empty(cut.FindAll(".row"));
        Assert.NotEmpty(cut.FindAll("nav.waiting-strip button"));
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
