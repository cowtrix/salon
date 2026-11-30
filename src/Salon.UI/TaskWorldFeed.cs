using Salon.Core;

namespace Salon.UI;

/// <summary>
/// The world as far as tasks give it: the mapping of <see cref="WorldView.Of"/> over what a task feed already
/// holds. It reads nothing itself, and nothing in it can be talked to.
/// </summary>
public sealed class TaskWorldFeed(ITaskFeed feed) : IWorldFeed
{
    private (IReadOnlyList<RepositoryView> Repositories, IReadOnlyList<TaskView> Tasks, IReadOnlyList<RepositoryPlan> Plans, WorldView World)? _mapped;

    public event Action? Changed
    {
        add => feed.Changed += value;
        remove => feed.Changed -= value;
    }

    public WorldView World
    {
        get
        {
            var (repositories, tasks, plans) = (feed.Repositories, feed.Tasks, feed.Plans);
            if (_mapped is { } mapped && ReferenceEquals(mapped.Repositories, repositories) && ReferenceEquals(mapped.Tasks, tasks) && ReferenceEquals(mapped.Plans, plans))
            {
                return mapped.World;
            }

            var world = WorldView.Of(repositories.Select(r => new WorldRepository(r.Key, r.Missing)), tasks, plans);
            _mapped = (repositories, tasks, plans, world);
            return world;
        }
    }

    public string? Notice => null;

    public DeskDetail? Desk(string nodeId) => null;

    public BoardDetail? Board(string nodeId) => null;

    public Conversation? Conversation(string id) => null;
}
