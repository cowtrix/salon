namespace Salon.UI.Components;

/// <summary>
/// The moves asked for on one plan: whether one is under way, and what the last answered. It is kept apart from the
/// component that draws it, so that selecting something else and coming back neither loses the answer nor offers to
/// send a move a second time.
/// </summary>
public sealed class PlanMoveState
{
    public event Action? Changed;

    /// <summary>A move was asked for and is not answered; no other is sent meanwhile.</summary>
    public bool Busy { get; private set; }

    /// <summary>What the last move answered; null before one has, and while one is under way.</summary>
    public CommandOutcome? Answer { get; private set; }

    /// <summary>The last move was a decline that did not go through, so declining stays offered to finish it.</summary>
    public bool DeclineUnfinished { get; private set; }

    /// <summary>The gate whose landing the last move decided, so that its answer outlasts the landing there; null after any other move.</summary>
    public string? LandingGate { get; private set; }

    public async Task SendAsync(Func<Task<CommandOutcome>> move, bool decline = false, string? landingGate = null)
    {
        if (Busy)
        {
            return;
        }

        LandingGate = landingGate;
        Busy = true;
        Answer = null;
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

        Answer = answer;
        DeclineUnfinished = decline && !answer.Done;
        Busy = false;
        Changed?.Invoke();
    }
}
