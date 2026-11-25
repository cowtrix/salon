namespace Salon.UI.Tests;

public class ConversationModelTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private static readonly ChoiceOption[] Options = [new("a", "A", "to a", "free"), new("b", "B", "to b", "a day")];

    private static AskWidget Ask(AskState state) => new("agent", At, "Q?", "why", "the build", state, []);

    private static ChooseWidget Choose(ChooseState state) => new("agent", At, "Fork?", Options, "a", "because", "", true, state, null, null);

    [Theory]
    [InlineData(AskState.Open, true)]
    [InlineData(AskState.Answered, false)]
    [InlineData(AskState.Withdrawn, false)]
    public void A_thread_is_open_only_while_it_is_open(AskState state, bool open)
    {
        Assert.Equal((open, Widgets.Ask), (Ask(state).Open, Ask(state).Tool));
    }

    [Theory]
    [InlineData(ChooseState.Open, true)]
    [InlineData(ChooseState.Chosen, false)]
    public void Choices_are_open_only_while_they_are_open(ChooseState state, bool open)
    {
        Assert.Equal((open, Widgets.Choose), (Choose(state).Open, Choose(state).Tool));
    }

    [Fact]
    public void A_widget_of_a_tool_the_page_does_not_know_is_never_open()
    {
        var other = new OtherWidget("estimate", "agent", At, [new("size", "small")]);

        Assert.False(other.Open);
        Assert.Equal("estimate", other.Tool);
    }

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
        ]);

        Assert.Equal([hello, again], conversation.Messages);
        Assert.Equal(["w2", "w5"], conversation.OpenWidgets.Select(i => i.Id));
        Assert.Empty(new Conversation([]).Messages);
        Assert.Empty(new Conversation([]).OpenWidgets);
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
