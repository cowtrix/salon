using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>Pauses kept in memory, for a test that needs no file. Nothing outlasts the process.</summary>
public sealed class InMemoryPauses : IPauses
{
    private readonly HashSet<(string Root, PauseNode Node)> _paused = [];

    /// <summary>The Specialists paused, standing in for their activations.</summary>
    public HashSet<string> PausedSpecialists { get; } = new(StringComparer.OrdinalIgnoreCase);

    public PauseHolds Look(IRepository repository, PauseSubject subject) =>
        PauseHolds.Of(subject, node => node.Kind == PauseKind.Specialist
            ? PausedSpecialists.Contains(node.Name)
            : _paused.Contains((repository.MainRootFolder, node)));

    public bool Pause(IRepository repository, PauseNode node) => _paused.Add((repository.MainRootFolder, Kept(node)));

    public bool Resume(IRepository repository, PauseNode node) => _paused.Remove((repository.MainRootFolder, Kept(node)));

    private static PauseNode Kept(PauseNode node) => node.Kind != PauseKind.Specialist
        ? node
        : throw new ArgumentException("A Specialist's pause is kept with its activation.", nameof(node));
}
