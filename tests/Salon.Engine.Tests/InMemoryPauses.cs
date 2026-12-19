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

    public IReadOnlyList<PauseNode> PausedSpecialists(IRepository repository, IEnumerable<string> names) =>
        [.. names.Select(PauseNode.Specialist).Where(node => _paused.Contains((repository.MainRootFolder, node)))];

    public bool Pause(IRepository repository, PauseNode node) => _paused.Add((repository.MainRootFolder, node));

    public bool Resume(IRepository repository, PauseNode node) => _paused.Remove((repository.MainRootFolder, node));

    private readonly Dictionary<(string Root, PauseNode Node), string> _aborted = [];

    public void Abort(IRepository repository, PauseNode node) => _aborted[(repository.MainRootFolder, node)] = Guid.NewGuid().ToString("N");

    public string? Aborted(IRepository repository, PauseNode node) => _aborted.GetValueOrDefault((repository.MainRootFolder, node));
}
