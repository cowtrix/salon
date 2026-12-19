using Salon.Core;

namespace Salon.UI.Tests;

public sealed class AskDeskTests
{
    private static readonly QuoteReference About = new("atlas", "checkout", new("TST", "PL", 1), "b", "commit", 1, 0);

    [Fact]
    public async Task A_question_is_not_submitted_while_another_message_to_that_Desk_is_in_flight()
    {
        var waiting = new TaskCompletionSource<CommandOutcome>();
        var moves = new SentMoves();
        var first = moves.SendAsync(SentMoves.MessageTo(WorldView.DeskNodeId("atlas")), () => waiting.Task, "Hello.");

        var second = await moves.AskAsync(new RecordingCommands(), About, "Why?", null);

        Assert.Null(second);
        waiting.SetResult(new(true, ""));
        await first;
    }

    [Fact]
    public async Task A_server_without_the_command_says_it_cannot_send_the_question()
    {
        var outcome = await new SentMoves().AskAsync(new RecordingCommands(), About, "Why?", null);

        Assert.Equal((false, "This server cannot do that."), (outcome!.Done, outcome.Message));
    }
}
