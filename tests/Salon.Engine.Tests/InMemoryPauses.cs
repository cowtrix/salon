using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>Pauses kept in memory, for a test that needs no file.</summary>
internal sealed class InMemoryPauses : IPauses
{
    private readonly HashSet<(string Root, PauseNode Node)> _paused = [];

    public PauseHolds Look(IRepository repository, PauseSubject subject) =>
        PauseHolds.Of(subject, node => _paused.Contains((repository.MainRootFolder, node)));

    public IReadOnlyList<PauseNode> Recorded(IRepository repository) =>
        [.. _paused.Where(p => p.Root == repository.MainRootFolder).Select(p => p.Node)];

    public bool Pause(IRepository repository, PauseNode node) => _paused.Add((repository.MainRootFolder, node));

    public bool Resume(IRepository repository, PauseNode node) => _paused.Remove((repository.MainRootFolder, node));
}
