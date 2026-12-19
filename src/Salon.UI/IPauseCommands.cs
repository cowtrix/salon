using Salon.Core;

namespace Salon.UI;

/// <summary>
/// The page's <c>salon pause</c>, <c>resume</c> and <c>abort</c>. The outcome holds the lines a command would say,
/// or why it refused; it is not done where something asked could not be done.
/// </summary>
public interface IPauseCommands
{
    Task<CommandOutcome> PauseAsync(string repository, PauseNode node);

    /// <summary>Lifts the node's own pause. A task is resumed by <see cref="ITaskCommands"/>.</summary>
    Task<CommandOutcome> ResumeAsync(string repository, PauseNode node);

    Task<CommandOutcome> AbortAsync(string repository, PauseNode node);
}
