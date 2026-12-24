using Salon.Core;

namespace Salon.UI.Tests;

public class ConversationRowsTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private static readonly ChoiceOption[] Options = [new("a", "A", "to a", "free"), new("b", "B", "to b", "a day")];

    private static ConversationItem Said(string id) => new(id, new WorldMessage("agent", "Hi", At));

    private static ConversationItem Ask(string id, AskState state = AskState.Open, string? row = null, string? belongs = null) =>
        new(id, Widget: new AskWidget("agent", At, "Q?", "why", "the build", state, [])) { Row = row, Belongs = belongs };

    private static ConversationItem Choose(string id, ChooseState state = ChooseState.Open, string? row = null) =>
        new(id, Widget: new ChooseWidget("agent", At, "Fork?", Options, "a", "because", "", true, state, null, null)) { Row = row };

    private static DraftItem Draft(string id, DraftState state = DraftState.Open, string? row = null, string? belongs = null) =>
        new(id, "demo", "main", DraftActs.Retry, "demo/t1", "Text", At, state) { Row = row, Belongs = belongs };

    private static string[] Ids(ConversationRow row) => [.. row.Actions.Select(a => a.Item?.Id ?? a.Draft!.Id)];

    [Fact]
    public void Three_actions_of_one_message_stack_in_its_row_in_order()
    {
        var rows = ConversationRows.Of([Said("m1"), Ask("w2", row: "m1"), Choose("w3", row: "m1"), Ask("w4", row: "m1")], []);

        var row = Assert.Single(rows);
        Assert.Equal("m1", row.Message!.Id);
        Assert.Equal(["w2", "w3", "w4"], Ids(row));
    }

    [Fact]
    public void A_draft_with_a_row_stands_in_that_messages_row()
    {
        var rows = ConversationRows.Of([Said("m1"), Ask("w2", row: "m1"), Said("m3")], [Draft("d1", row: "m1")]);

        Assert.Equal(["w2", "d1"], Ids(rows[0]));
        Assert.Empty(rows[1].Actions);
        Assert.Equal(2, rows.Count);
    }

    [Fact]
    public void An_action_with_no_message_has_a_row_of_its_own_headed_by_what_it_belongs_to()
    {
        var rows = ConversationRows.Of([Said("m1"), Ask("w2", belongs: "Gate b of SAL-PL-12")], [Draft("d1", belongs: "Task SAL-TK-3")]);

        Assert.Equal(3, rows.Count);
        Assert.Null(rows[1].Message);
        Assert.Equal("Gate b of SAL-PL-12", rows[1].Belongs);
        Assert.Equal(["w2"], Ids(rows[1]));
        Assert.Equal("Task SAL-TK-3", rows[2].Belongs);
        Assert.Equal(["d1"], Ids(rows[2]));
    }

    [Fact]
    public void An_action_whose_row_names_an_absent_message_is_not_lost()
    {
        var rows = ConversationRows.Of([Said("m1"), Ask("w2", row: "m9")], [Draft("d1", row: "m9")]);

        Assert.Equal(["w2", "d1"], rows.Skip(1).SelectMany(Ids));
        Assert.All(rows.Skip(1), r => Assert.Null(r.Message));
        Assert.Empty(rows[0].Actions);
    }

    [Fact]
    public void Answered_and_ended_actions_stay_in_their_row_and_only_open_ones_are_open()
    {
        var rows = ConversationRows.Of(
            [Said("m1"), Ask("w2", AskState.Answered, "m1"), Ask("w3", AskState.Withdrawn, "m1"), Choose("w4", row: "m1"), Choose("w5", ChooseState.Chosen, "m1")],
            [Draft("d1", row: "m1"), Draft("d2", DraftState.Sent, "m1")]);

        var row = Assert.Single(rows);
        Assert.Equal(["w2", "w3", "w4", "w5", "d1", "d2"], Ids(row));
        Assert.Equal(["w4", "d1"], row.OpenActions.Select(a => a.Item?.Id ?? a.Draft!.Id));
    }

    [Fact]
    public void An_empty_conversation_gives_no_rows()
    {
        Assert.Empty(ConversationRows.Of([], []));
    }
}
