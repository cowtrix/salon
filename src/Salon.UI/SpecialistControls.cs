using Salon.Core;

namespace Salon.UI;

/// <summary>
/// The person's moves on the Specialists of the listed repositories. Archive is called once the person has
/// confirmed it with the Specialist named; a cancelled confirmation calls nothing.
/// </summary>
public interface ISpecialistCommands
{
    /// <summary>How the Specialist stands, what of it is running and why a move is unavailable; or why that cannot be said.</summary>
    Task<(SpecialistControlState? State, string? Problem)> LookAsync(string repository, string specialist);

    /// <summary>The listeners in effect with where each comes from, the local edits and what promotion would change; or why that cannot be said.</summary>
    Task<(ListenerView? View, string? Problem)> ListenersAsync(string repository, string specialist);

    /// <summary>Activates with the difference the person was shown. Refused, with the reason, where the definition changed since.</summary>
    Task<CommandOutcome> ActivateAsync(string repository, string specialist, SpecialistDifference shown);

    /// <summary>Accepts the difference shown on an active Specialist, as <see cref="ActivateAsync"/> does.</summary>
    Task<CommandOutcome> ConfirmAsync(string repository, string specialist, SpecialistDifference shown);

    /// <summary>Declines the difference shown. What was withdrawn stays withdrawn.</summary>
    Task<CommandOutcome> DeclineAsync(string repository, string specialist, SpecialistDifference shown);

    /// <summary>Sets a local listener, within the Specialist's scope. A refusal is the engine's own words.</summary>
    Task<CommandOutcome> SetListenerAsync(string repository, string specialist, SpecialistListener listener);

    Task<CommandOutcome> RemoveListenerAsync(string repository, string specialist, string listener);

    /// <summary>Proposes the named local edits as shared defaults through the definition workflow, which lands only at its gate.</summary>
    Task<CommandOutcome> PromoteAsync(string repository, string specialist, IReadOnlyList<string> listeners);

    /// <summary>What a rescan would find, one line for each reason, without running a model; or why nothing can be said.</summary>
    Task<(IReadOnlyList<string> Lines, string? Problem)> PreviewAsync(string repository, string specialist, string? since);

    /// <summary>Gives the turn again after one that failed or was refused, as <c>salon specialist retry</c> does. Refused where the last turn did not fail.</summary>
    Task<CommandOutcome> RetryTurnAsync(string repository, string specialist);

    Task<CommandOutcome> PauseAsync(string repository, string specialist);

    Task<CommandOutcome> ResumeAsync(string repository, string specialist);

    Task<CommandOutcome> AbortAsync(string repository, string specialist);

    Task<CommandOutcome> RescanAsync(string repository, string specialist);

    /// <summary>Checks again for running work, and is refused where some has begun.</summary>
    Task<CommandOutcome> ArchiveAsync(string repository, string specialist);
}
