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

    Task<CommandOutcome> PauseAsync(string repository, string specialist);

    Task<CommandOutcome> ResumeAsync(string repository, string specialist);

    Task<CommandOutcome> RescanAsync(string repository, string specialist);

    /// <summary>Checks again for running work, and is refused where some has begun.</summary>
    Task<CommandOutcome> ArchiveAsync(string repository, string specialist);
}
