namespace Salon.UI.Components;

/// <summary>
/// The moves asked for on one plan, as <see cref="SentMoves"/> holds them: whether one is under way, and what the last
/// answered. Selecting something else and coming back neither loses the answer nor offers to send a move a second time.
/// </summary>
public sealed class PlanMoveState(SentMoves moves, string plan)
{
    private readonly string _key = $"plan {plan}";

    /// <summary>Raised on any thread when any held move changes.</summary>
    public event Action? Changed
    {
        add => moves.Changed += value;
        remove => moves.Changed -= value;
    }

    /// <summary>A move was asked for and is not answered; no other is sent meanwhile.</summary>
    public bool Busy => moves.Waits(_key);

    /// <summary>The button of the move that is under way; null where none is.</summary>
    public string? Pressed => moves.On(_key) is { Waiting: true, What: Move move } ? move.Button : null;

    /// <summary>What the last move answered; null before one has, and while one is under way.</summary>
    public CommandOutcome? Answer => moves.On(_key)?.Answer;

    /// <summary><see cref="Answer"/> where the last move decided a change; null after any other move.</summary>
    public CommandOutcome? ChangeAnswer => moves.On(_key) is { What: Move { Button: ApproveChange or DeclineChange } } move ? move.Answer : null;

    public const string ApproveChange = "approve change";

    public const string DeclineChange = "decline change";

    /// <summary>The last move was a decline that did not go through, so declining stays offered to finish it.</summary>
    public bool DeclineUnfinished => moves.On(_key) is { AsSent: false, What: Move { Decline: true } };

    /// <summary>The gate whose landing the last move decided, so that its answer outlasts the landing there; null after any other move.</summary>
    public string? LandingGate => (moves.On(_key)?.What as Move)?.LandingGate;

    /// <summary>The step whose toolbar the last move completed a step from, so that its answer stays there; null after any other move.</summary>
    public string? MarkedFrom => (moves.On(_key)?.What as Move)?.Step;

    public Task SendAsync(Func<Task<CommandOutcome>> move, string button, bool decline = false, string? landingGate = null, string? step = null) =>
        moves.SendAsync(_key, move, new Move(button, decline, landingGate, step));

    private sealed record Move(string Button, bool Decline, string? LandingGate, string? Step);
}
