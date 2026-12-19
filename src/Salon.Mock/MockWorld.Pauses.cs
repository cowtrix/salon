using Salon.Core;
using Salon.UI;

namespace Salon.Mock;

/// <summary>The page's pauses over the made-up world: only the record of who is paused changes.</summary>
public sealed partial class MockWorld : IPauseCommands
{
    Task<CommandOutcome> IPauseCommands.PauseAsync(string repository, PauseNode node) => Do(() => SetPaused(repository, node, true, "is paused."));

    Task<CommandOutcome> IPauseCommands.ResumeAsync(string repository, PauseNode node) => Do(() => SetPaused(repository, node, false, "is resumed."));

    Task<CommandOutcome> IPauseCommands.AbortAsync(string repository, PauseNode node) => Do(() => SetPaused(repository, node, true, "is paused."));

    private CommandOutcome SetPaused(string repository, PauseNode node, bool paused, string done)
    {
        var at = _repositories.FindIndex(r => r.Key == repository);
        if (at < 0)
        {
            return new CommandOutcome(false, $"No repository '{repository}' is listed.");
        }

        IReadOnlyList<PauseNode> others = [.. _repositories[at].Paused.Where(one => one != node)];
        _repositories[at] = _repositories[at] with { Paused = paused ? [.. others, node] : others };
        var told = node.Describe();
        return new CommandOutcome(true, $"{char.ToUpperInvariant(told[0])}{told[1..]} {done}");
    }
}
