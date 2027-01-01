using System.Collections.Concurrent;
using Salon.Core;

namespace Salon.UI.Components;

/// <summary>Where a link to work leads: a node, an archived task's page, or an item of an agent's conversation. Nowhere when all are null.</summary>
public readonly record struct WorkTarget(string? Node = null, string? Archived = null, string? Agent = null, string? Item = null);

/// <summary>
/// What every link to work on a reader's page goes by. A conversation holds hundreds of links, so they do not each
/// listen to the feeds and search the world: this listens once, and reads what there is once for each change.
/// </summary>
public sealed class WorkIndex : IDisposable
{
    private readonly WorldSession _session;
    private readonly ITaskFeed _tasks;
    private readonly IWorldFeed _world;
    private int _changes;
    private Reading? _reading;

    public WorkIndex(WorldSession session, ITaskFeed tasks, IWorldFeed world)
    {
        (_session, _tasks, _world) = (session, tasks, world);
        _session.Changed += OnSessionChanged;
        _tasks.Changed += OnFeedChanged;
        _world.Changed += OnFeedChanged;
    }

    /// <summary>Raised once what <see cref="Leads"/> answers may have changed, or the window's width has.</summary>
    public event Action? Changed;

    public void Dispose()
    {
        _session.Changed -= OnSessionChanged;
        _tasks.Changed -= OnFeedChanged;
        _world.Changed -= OnFeedChanged;
    }

    /// <summary>Where the task with the id leads, or without one the address.</summary>
    public WorkTarget Leads(string repository, string address, string? taskId)
    {
        var read = Current();
        if (taskId is not null)
        {
            return read.Tasks.TryGetValue((repository, taskId), out var ofTask) ? new(Node: ofTask)
                : read.Archived.Contains((repository, taskId)) ? new(Archived: taskId)
                : default;
        }

        // A part of a step has no node of its own: it is found in its step.
        if (read.Nodes.TryGetValue((repository, address), out var node)
            || (address.IndexOf('.') is var dot and > 0 && read.Nodes.TryGetValue((repository, address[..dot]), out node)))
        {
            return new(Node: node);
        }

        if (read.ArchivedAddresses.TryGetValue((repository, address), out var archived))
        {
            return new(Archived: archived);
        }

        return Addresses.Parse(address)?.Kind == Addresses.Proposal
            && read.Proposals.GetOrAdd((repository, address), key => _world.Opens(key.Repository, key.Address)) is { } opens
                ? new(Agent: opens.Agent, Item: opens.Item)
                : default;
    }

    private Reading Current()
    {
        var changes = Volatile.Read(ref _changes);
        if (_reading is { } read && read.Changes == changes)
        {
            return read;
        }

        var nodes = new Dictionary<(string, string), string>();
        var tasks = new Dictionary<(string, string), string>();
        foreach (var node in _world.World.Nodes)
        {
            if (node.Repository is not { } repository)
            {
                continue;
            }

            if (node is { Kind: NodeKind.Task or NodeKind.Plan or NodeKind.PlanStep, Address: { } address })
            {
                nodes.TryAdd((repository, address), node.Id);
            }

            if (node is { Kind: NodeKind.Task, TaskId: { } taskId })
            {
                tasks.TryAdd((repository, taskId), node.Id);
            }
        }

        var archived = new HashSet<(string, string)>();
        var archivedAddresses = new Dictionary<(string, string), string>();
        foreach (var task in _tasks.Archived)
        {
            archived.Add((task.Repository, task.TaskId));
            if (task.Address is { } address)
            {
                archivedAddresses.TryAdd((task.Repository, address), task.TaskId);
            }
        }

        return _reading = new Reading(changes, nodes, tasks, archived, archivedAddresses, new());
    }

    private void OnSessionChanged() => Changed?.Invoke();

    private void OnFeedChanged()
    {
        Interlocked.Increment(ref _changes);
        Changed?.Invoke();
    }

    private sealed record Reading(
        int Changes,
        Dictionary<(string, string), string> Nodes,
        Dictionary<(string, string), string> Tasks,
        HashSet<(string, string)> Archived,
        Dictionary<(string, string), string> ArchivedAddresses,
        ConcurrentDictionary<(string Repository, string Address), (string Agent, string Item)?> Proposals);
}
