using Salon.Core;

namespace Salon.UI.Tests;

public class ConversationRowsTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private static readonly ChoiceOption[] Options = [new("a", "A", "to a", "free"), new("b", "B", "to b", "a day")];

    private static ConversationItem Said(string id, DateTimeOffset? at = null) => new(id, new WorldMessage("agent", "Hi", at ?? At));

    private static ConversationItem Ask(
        string id, AskState state = AskState.Open, string? row = null, string? belongs = null, DateTimeOffset? at = null) =>
        new(id, Widget: new AskWidget("agent", at ?? At, "Q?", "why", "the build", state, [])) { Row = row, Belongs = belongs };

    private static ConversationItem Choose(
        string id, ChooseState state = ChooseState.Open, string? row = null, string? belongs = null, DateTimeOffset? at = null) =>
        new(id, Widget: new ChooseWidget("agent", at ?? At, "Fork?", Options, "a", "because", "", true, state, null, null))
        {
            Row = row,
            Belongs = belongs,
        };

    private static DraftItem Draft(
        string id, DraftState state = DraftState.Open, string? row = null, string? belongs = null, DateTimeOffset? at = null) =>
        new(id, "demo", "main", DraftActs.Retry, "demo/t1", "Text", at ?? At, state) { Row = row, Belongs = belongs };

    private static string[] Ids(ConversationRow row) => [.. row.Actions.Select(a => a.Item?.Id ?? a.Draft!.Id)];

    private static string[] Shown(IReadOnlyList<ConversationRow> rows) => [.. rows.Select(r => r.Message?.Id ?? string.Join(' ', Ids(r)))];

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
    public void Inline_a_gates_choices_share_one_row_in_the_plans_order()
    {
        var rows = ConversationRows.Of(
            [Choose("d", belongs: "Gate b of SAL-PL-12"), Choose("c", belongs: "Gate b of SAL-PL-12")], [], inline: true);

        Assert.Equal(["c d"], Shown(rows));
    }

    [Fact]
    public void Inline_each_gate_and_each_action_that_belongs_to_nothing_has_a_row_of_its_own()
    {
        var rows = ConversationRows.Of(
            [Choose("w4", belongs: "Gate c of SAL-PL-12"), Choose("w3", belongs: "Gate b of SAL-PL-12"), Ask("w2"), Ask("w1")],
            [],
            inline: true);

        Assert.Equal(["w4", "w3", "w2", "w1"], Shown(rows));
    }

    [Fact]
    public void Inline_a_message_between_two_actions_keeps_them_in_two_rows()
    {
        var rows = ConversationRows.Of(
            [Ask("w3", belongs: "Task SAL-TK-3", at: At.AddMinutes(2)), Said("m2", At.AddMinutes(1)), Ask("w1", belongs: "Task SAL-TK-3")],
            [],
            inline: true);

        Assert.Equal(["w3", "m2", "w1"], Shown(rows));
    }

    [Fact]
    public void Inline_a_messages_actions_stand_oldest_first_and_at_one_time_items_before_drafts_as_they_were_made()
    {
        var rows = ConversationRows.Of(
            [Choose("d", row: "m1"), Choose("c", row: "m1"), Ask("w9", row: "m1", at: At.AddMinutes(5)), Said("m1")],
            [Draft("d3", row: "m1"), Draft("d2", row: "m1"), Draft("d1", row: "m1", at: At.AddMinutes(-1))],
            inline: true);

        Assert.Equal(["d1", "c", "d", "d2", "d3", "w9"], Ids(Assert.Single(rows)));
    }

    [Fact]
    public void Inline_a_gates_choices_stand_by_their_time_among_the_messages()
    {
        var rows = ConversationRows.Of(
            [
                Choose("d", belongs: "Gate b of SAL-PL-12", at: At.AddMinutes(1)),
                Choose("c", belongs: "Gate b of SAL-PL-12", at: At.AddMinutes(1)),
                Said("m2", At.AddMinutes(2)),
                Said("m1"),
            ],
            [],
            inline: true);

        Assert.Equal(["m2", "c d", "m1"], Shown(rows));
    }

    [Fact]
    public void Inline_a_row_has_the_oldest_known_time_and_rows_with_none_stand_first()
    {
        var rows = ConversationRows.Of(
            [
                Said("m1"),
                Ask("w2", at: default(DateTimeOffset)),
                Ask("w3", belongs: "Task SAL-TK-3", at: At.AddMinutes(2)),
                Ask("w4", belongs: "Task SAL-TK-3", at: default(DateTimeOffset)),
                Ask("w5", belongs: "Task SAL-TK-3", at: At.AddMinutes(1)),
                Said("m6", default(DateTimeOffset)),
            ],
            [],
            inline: true);

        Assert.Equal([null, null, At.AddMinutes(1), At], rows.Select(r => r.At));
        Assert.Equal(["w2", "m6"], Shown(rows).Take(2));
    }

    [Fact]
    public void An_empty_conversation_gives_no_rows()
    {
        Assert.Empty(ConversationRows.Of([], []));
    }
}
