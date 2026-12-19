using Salon.Core;

namespace Salon.UI;

/// <summary>A move the page sent: what was sent, as its sender tells it, and what salon answered, null until it has.</summary>
public sealed record SentMove(object? What, CommandOutcome? Answer)
{
    public bool Waiting => Answer is null;

    /// <summary>Not refused. A move that was done is held only until the thing it is on is shown changed, where its sender says how that stands.</summary>
    public bool AsSent => Answer is not { Done: false };

    /// <summary>What salon said in refusing it; null where it did not.</summary>
    public string? Refusal => Answer is { Done: false } refused ? refused.Message : null;
}

/// <summary>An answer sent to a widget, with the words written for it where there were any.</summary>
public sealed record SentAnswer(string? Text);

/// <summary>A message sent to a node, and how many times its conversation already held those words from the person.</summary>
public sealed record SentMessage(string Text, int Before)
{
    /// <summary>It asks about a quotation: a refusal of it is its draft's to show, not an ordinary message's.</summary>
    public bool Question { get; init; }
}

/// <summary>
/// The moves one person's page has sent, each under a key that names what it is on, held apart from whatever draws
/// them. A key takes no second move while one waits. An answer is held until the next move on its key, or, where the
/// sender says how the thing stands, until the thing stands otherwise: a move that was done is measured from when it
/// was sent, so that its answer lasts until the change is shown, and a refused one from when it was answered.
/// </summary>
public sealed class SentMoves
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, Held> _moves = new(StringComparer.Ordinal);

    /// <summary>Raised on any thread when a move is sent, answered or let go of.</summary>
    public event Action? Changed;

    /// <summary>The move held under a key; null where there is none.</summary>
    public SentMove? On(string key)
    {
        Held? held;
        lock (_gate)
        {
            held = _moves.GetValueOrDefault(key);
        }

        if (held is null || held.Move.Waiting || held.Standing is null || Equals(held.Standing(), held.Stood))
        {
            return held?.Move;
        }

        lock (_gate)
        {
            if (_moves.GetValueOrDefault(key) == held)
            {
                _moves.Remove(key);
            }
        }

        return null;
    }

    public bool Waits(string key) => On(key) is { Waiting: true };

    /// <summary>
    /// Records a move and then makes it. Null, with nothing made, where one already waits under the key. A move that
    /// throws is answered as refused, with what it threw.
    /// </summary>
    public async Task<CommandOutcome?> SendAsync(string key, Func<Task<CommandOutcome>> move, object? what = null, Func<object?>? standing = null)
    {
        var sent = new Held(new SentMove(what, null), standing, standing?.Invoke());
        lock (_gate)
        {
            if (_moves.GetValueOrDefault(key) is { Move.Waiting: true })
            {
                return null;
            }

            _moves[key] = sent;
        }

        Changed?.Invoke();
        CommandOutcome answer;
        try
        {
            answer = await move();
        }
        catch (Exception e)
        {
            answer = new CommandOutcome(false, e.Message);
        }

        var stood = answer.Done ? sent.Stood : standing?.Invoke();
        lock (_gate)
        {
            _moves[key] = new Held(sent.Move with { Answer = answer }, standing, stood);
        }

        Changed?.Invoke();
        return answer;
    }

    /// <summary>Lets go of an answered move. One that waits is kept.</summary>
    public void Forget(string key)
    {
        lock (_gate)
        {
            if (_moves.GetValueOrDefault(key) is not { Move.Waiting: false })
            {
                return;
            }

            _moves.Remove(key);
        }

        Changed?.Invoke();
    }

    /// <summary>The key of the message sent to a node.</summary>
    public static string MessageTo(string nodeId) => $"say {nodeId}";

    /// <summary>Sends a message to a node, as <see cref="SendAsync"/> does a move.</summary>
    public Task<CommandOutcome?> SayAsync(ITaskCommands commands, string nodeId, string text, Conversation? conversation) =>
        SendAsync(MessageTo(nodeId), () => commands.SendAsync(nodeId, text), new SentMessage(text, TimesSaid(conversation, text)));

    /// <summary>Asks a repository's Desk about a quoted passage, as <see cref="SayAsync"/> sends it a message: one of either at a time.</summary>
    public Task<CommandOutcome?> AskAsync(ITaskCommands commands, Salon.Core.QuoteReference about, string question, Conversation? conversation) =>
        SendAsync(MessageTo(Salon.Core.WorldView.DeskNodeId(about.Repository)), () => commands.AskDeskAsync(about, question), new SentMessage(question, TimesSaid(conversation, question)) { Question = true });

    /// <summary>The message sent to a node that its conversation does not hold yet; null where there is none, or it was refused.</summary>
    public string? Unlisted(string nodeId, Conversation? conversation) =>
        On(MessageTo(nodeId)) is { AsSent: true, What: SentMessage message } && TimesSaid(conversation, message.Text) <= message.Before
            ? message.Text
            : null;

    /// <summary>How a task stands, as far as a move on it would change that.</summary>
    public static object? Standing(TaskView? task) => task is null
        ? null
        : (task.Outcome, task.Finished, task.MergeWaits, task.CurrentStep, task.DrivenBy is null, task.WaitsOnAnswers, task.Steps.Sum(s => s.Attempts.Count));

    /// <summary>How a widget stands, as far as an answer to it would change that.</summary>
    public static object? Standing(Widget? widget) => widget switch
    {
        AskWidget ask => (ask.State, ask.Replies.Count),
        ChooseWidget choose => (choose.State, choose.Replies.Count),
        ProposalWidget proposal => proposal.State,
        _ => widget?.Open,
    };

    private static int TimesSaid(Conversation? conversation, string text) =>
        conversation?.Items.Count(i => i.Message is { Mine: true } said && said.Text.Trim() == text.Trim()) ?? 0;

    private sealed record Held(SentMove Move, Func<object?>? Standing, object? Stood);
}
