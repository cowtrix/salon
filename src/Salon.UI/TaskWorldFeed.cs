using Salon.Core;

namespace Salon.UI;

/// <summary>
/// The world as far as tasks give it: the mapping of <see cref="WorldView.Of"/> over what a task feed already
/// holds. It reads nothing itself, and nothing in it can be talked to.
/// </summary>
public sealed class TaskWorldFeed(ITaskFeed feed) : IWorldFeed
{
    private (IReadOnlyList<RepositoryView> Repositories, IReadOnlyList<TaskView> Tasks, WorldView World)? _mapped;

    public event Action? Changed
    {
        add => feed.Changed += value;
        remove => feed.Changed -= value;
    }

    public WorldView World
    {
        get
        {
            var (repositories, tasks) = (feed.Repositories, feed.Tasks);
            if (_mapped is { } mapped && ReferenceEquals(mapped.Repositories, repositories) && ReferenceEquals(mapped.Tasks, tasks))
            {
                return mapped.World;
            }

            var world = WorldView.Of(repositories.Select(r => new WorldRepository(r.Key, r.Missing)), tasks);
            _mapped = (repositories, tasks, world);
            return world;
        }
    }

    public string? Notice => null;

    public DeskDetail? Desk(string nodeId) => null;

    public BoardDetail? Board(string nodeId) => null;

    public Conversation? Conversation(string id) => null;
}
