using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host;

/// <summary>Makes a page's pauses, resumes and aborts with the engine's <see cref="PauseMoves"/>, as the commands do.</summary>
/// <param name="turns">Starts the tasks a resume sets going; null where the server resumes none.</param>
/// <param name="moved">Has the feeds read again.</param>
public sealed class PauseCommands(
    IRepositorySource repositories, ISourceControl sourceControl, string dataFolder, Func<IPlanCommands?>? turns, PauseMovesFactory moves, Action moved) : IPauseCommands
{
    public Task<CommandOutcome> PauseAsync(string repository, PauseNode node) =>
        MoveAsync(repository, node, pausing => Task.FromResult(pausing.Pause(node)));

    public Task<CommandOutcome> AbortAsync(string repository, PauseNode node) =>
        MoveAsync(repository, node, pausing => Task.FromResult(pausing.AbortInServer(node)));

    public Task<CommandOutcome> ResumeAsync(string repository, PauseNode node) =>
        MoveAsync(repository, node, pausing => pausing.ResumeAsync(node, async task =>
        {
            if (turns?.Invoke() is not { } resuming)
            {
                return (false, "this server cannot resume a task.");
            }

            var outcome = await resuming.ResumeTaskAsync(repository, task);
            return (outcome.Done, outcome.Message);
        }));

    /// <summary>Makes the move off the caller's thread. What goes wrong is answered, not thrown.</summary>
    private Task<CommandOutcome> MoveAsync(string repository, PauseNode node, Func<PauseMoves, Task<PauseMove>> move) => Task.Run(async () =>
    {
        try
        {
            var listed = repositories.Read().FirstOrDefault(r => r.Key == repository)
                ?? throw new InvalidOperationException($"No repository '{repository}' is listed.");
            var pausing = moves.For(dataFolder, PlanLandings.Open(listed.Path, sourceControl), listed.Key);

            // A target the command would not take is refused in its words. Every other node is named by the page itself.
            string[]? words = node.Kind switch
            {
                PauseKind.Task or PauseKind.Plan => [node.Name],
                PauseKind.Owner => ["owner", node.Name],
                _ => null,
            };
            if (words is not null && pausing.Resolve(words).Refusal is { } refused)
            {
                return new CommandOutcome(false, refused.Why);
            }

            var made = await move(pausing);
            moved();
            return made.Refusal is { } why
                ? new CommandOutcome(false, why)
                : new CommandOutcome(!made.Failed, string.Join(' ', made.Lines));
        }
        catch (Exception e)
        {
            return new CommandOutcome(false, e.Message);
        }
    });
}
