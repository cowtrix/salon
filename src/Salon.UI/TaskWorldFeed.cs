using Salon.Core;

namespace Salon.UI;

/// <summary>
/// The world as far as tasks give it: the mapping of <see cref="WorldView.Of"/> over what a task feed already
/// holds. It reads nothing itself, and nothing in it can be talked to.
/// </summary>
public sealed class TaskWorldFeed(ITaskFeed feed) : IWorldFeed
{
    private (IReadOnlyList<RepositoryView> Repositories, IReadOnlyList<TaskView> Tasks, IReadOnlyList<RepositoryPlan> Plans,
        IReadOnlyList<RepositoryFollowUp> FollowUps, WorldView World)? _mapped;

    public event Action? Changed
    {
        add => feed.Changed += value;
        remove => feed.Changed -= value;
    }

    public WorldView World
    {
        get
        {
            var (repositories, tasks, plans, followUps) = (feed.Repositories, feed.Tasks, feed.Plans, feed.FollowUps);
            if (_mapped is { } mapped && ReferenceEquals(mapped.Repositories, repositories) && ReferenceEquals(mapped.Tasks, tasks) && ReferenceEquals(mapped.Plans, plans)
                && ReferenceEquals(mapped.FollowUps, followUps))
            {
                return mapped.World;
            }

            var world = WorldView.Of(repositories.Select(r => r.World), tasks, plans, followUps);
            _mapped = (repositories, tasks, plans, followUps, world);
            return world;
        }
    }

    /// <summary>How a quotation's origins are read; null where the host reads none.</summary>
    public Func<QuoteReference, QuoteEvidence?>? ReadOrigins { get; init; }

    public QuoteEvidence? Origins(QuoteReference about) => ReadOrigins?.Invoke(about);

    public string? Notice => null;

    public DeskDetail? Desk(string nodeId) => null;

    public BoardDetail? Board(string nodeId) => null;

    public Conversation? Conversation(string id) => null;
}
