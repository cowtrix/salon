namespace Salon.UI.Tests;

public class ConversationModelTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private static readonly ChoiceOption[] Options = [new("a", "A", "to a", "free"), new("b", "B", "to b", "a day")];

    private static AskWidget Ask(AskState state) => new("agent", At, "Q?", "why", "the build", state, []);

    private static ChooseWidget Choose(ChooseState state) => new("agent", At, "Fork?", Options, "a", "because", "", true, state, null, null);

    [Fact]
    public void A_conversation_has_the_messages_of_its_main_run_and_the_widgets_that_are_open()
    {
        var hello = new WorldMessage("you", "Hello", At, true);
        var again = new WorldMessage("agent", "Hi", At);
        var conversation = new Conversation(
        [
            new("m1", hello),
            new("w2", Widget: Ask(AskState.Open) with { Replies = [new WorldMessage("you", "inside", At, true)] }),
            new("w3", Widget: Choose(ChooseState.Chosen)),
            new("m4", again),
            new("w5", Widget: Choose(ChooseState.Open)),
            new("w6", Widget: new OtherWidget("estimate", "agent", At, [])),
            new("w7", Widget: Ask(AskState.Withdrawn)),
            new("w8", Widget: Ask(AskState.Answered)),
        ]);

        Assert.Equal([hello, again], conversation.Messages);
        Assert.Equal(["w2", "w5"], conversation.OpenWidgets.Select(i => i.Id));
        Assert.Empty(new Conversation([]).Messages);
        Assert.Empty(new Conversation([]).OpenWidgets);
    }

    [Fact]
    public void An_item_is_open_answered_or_ended_by_the_state_of_its_record()
    {
        Assert.Equal(
            [PendingState.Open, PendingState.Answered, PendingState.Ended],
            [Ask(AskState.Open).Pending, Ask(AskState.Answered).Pending, Ask(AskState.Withdrawn).Pending]);
        Assert.Equal(
            [PendingState.Open, PendingState.Answered, PendingState.Answered, PendingState.Ended],
            [Choose(ChooseState.Open).Pending, Choose(ChooseState.Chosen).Pending, Choose(ChooseState.Answered).Pending, Choose(ChooseState.Withdrawn).Pending]);
        var proposal = new ProposalWidget("agent", At, "Name", "Do it", "reviewed", 0, "alongside", "", ProposalState.Open, null, "");
        Assert.Equal(
            [PendingState.Open, PendingState.Answered, PendingState.Answered],
            [proposal.Pending, (proposal with { State = ProposalState.Approved }).Pending, (proposal with { State = ProposalState.Declined }).Pending]);
        var escalation = new EscalationWidget("agent", At, "Title", "Text", "Line", "r", new Salon.Core.Address("DEM", "PL", 1), "budget:1", null, null, null, EscalationState.Open);
        Assert.Equal(
            [PendingState.Open, PendingState.Ended],
            [escalation.Pending, (escalation with { State = EscalationState.Ended }).Pending]);
        Assert.Equal(PendingState.Ended, new OtherWidget("estimate", "agent", At, []).Pending);
    }

    [Fact]
    public void A_widget_says_what_to_call_it_and_what_to_say_of_it_in_one_line()
    {
        Assert.Equal(("Question", "Q?"), (Ask(AskState.Open).Label, Ask(AskState.Open).Summary));
        Assert.Equal(("Choice", "Fork?"), (Choose(ChooseState.Open).Label, Choose(ChooseState.Open).Summary));
        var other = new OtherWidget("estimate", "agent", At, [new("size", "small")]);
        Assert.Equal(("estimate", "estimate"), (other.Label, other.Summary));
    }
}
