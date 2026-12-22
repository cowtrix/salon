using Salon.Core;

namespace Salon.Engine;

/// <summary>Where the work a proposal waits on stands.</summary>
public enum AwaitedStanding
{
    /// <summary>No such work is found, or salon does not read that kind of address yet.</summary>
    Unknown,
    NotDone,
    Done,
    EndedUnmerged,
}

/// <summary>Where one address stands, and why in words fit to show the person.</summary>
public sealed record AwaitedState(AwaitedStanding Standing, string Reason);

/// <summary>A waiting proposal that is to be held: the first address it awaits that ended unmerged, and why.</summary>
public sealed record ProposalToHold(string Id, string Awaited, string Why);

/// <summary>
/// The waits of one repository's approved Desk proposals, read from the Desk's log and the tasks' logs alone.
/// It writes nothing and starts nothing.
/// </summary>
public sealed class ProposalWaits(string dataFolder, string repository, string repositoryRoot, TaskArchiveFactory archives)
{
    private readonly TaskStates _tasks = new(repositoryRoot, archives);

    /// <summary>Waiting proposals whose every awaited address is done, in the order they were proposed.</summary>
    public IReadOnlyList<Proposal> Due()
    {
        var proposals = Read();
        return [.. proposals.Where(p => p.Waiting && p.Asked.After is { Count: > 0 } after
            && after.Distinct(StringComparer.Ordinal).All(a => StateOf(a, proposals).Standing == AwaitedStanding.Done))];
    }

    /// <summary>Waiting proposals not yet held, any of whose awaited addresses ended unmerged, in the order they were proposed.</summary>
    public IReadOnlyList<ProposalToHold> Held()
    {
        var proposals = Read();
        var held = new List<ProposalToHold>();
        foreach (var proposal in proposals.Where(p => p.Waiting && !p.Held && p.Asked.After is { Count: > 0 }))
        {
            foreach (var address in proposal.Asked.After!)
            {
                if (StateOf(address, proposals) is { Standing: AwaitedStanding.EndedUnmerged } ended)
                {
                    held.Add(new ProposalToHold(proposal.Asked.Id, address, ended.Reason));
                    break;
                }
            }
        }

        return held;
    }

    public AwaitedState StateOf(string address) => StateOf(address, Read());

    private IReadOnlyList<Proposal> Read() =>
        ConversationHost.Read(DeskRoom.Folder(dataFolder, repository)).Proposals;

    private AwaitedState StateOf(string address, IReadOnlyList<Proposal> proposals) => Addresses.Parse(address) switch
    {
        { Kind: Addresses.Task } task => OfTask(task),
        { Kind: Addresses.Proposal } proposal => OfProposal(proposal, proposals),
        _ => new AwaitedState(AwaitedStanding.Unknown, $"{address} is not work salon can read yet."),
    };

    private AwaitedState OfTask(Address address)
    {
        if (_tasks.Archive.TaskIdOf(address) is not { } id || _tasks.Read(id) is not { } task)
        {
            return new AwaitedState(AwaitedStanding.Unknown, $"No task {address} is found.");
        }

        return task.IsMerged ? new AwaitedState(AwaitedStanding.Done, $"{address} was merged.")
            : task.EndedUnmerged ? new AwaitedState(AwaitedStanding.EndedUnmerged, $"{address} ended without being merged.")
            : new AwaitedState(AwaitedStanding.NotDone, $"{address} is not merged yet.");
    }

    private AwaitedState OfProposal(Address address, IReadOnlyList<Proposal> proposals)
    {
        if (proposals.FirstOrDefault(p => Addresses.Parse(p.Asked.Id) == address) is not { } proposal)
        {
            return new AwaitedState(AwaitedStanding.Unknown, $"No proposal {address} is found.");
        }

        if (proposal.Dropped)
        {
            return new AwaitedState(AwaitedStanding.EndedUnmerged, $"{address} was dropped.");
        }

        if (proposal.Withdrawn)
        {
            return new AwaitedState(AwaitedStanding.EndedUnmerged, $"{address} was withdrawn.");
        }

        return proposal.Decided switch
        {
            { Approved: false } => new AwaitedState(AwaitedStanding.EndedUnmerged, $"{address} was declined."),
            { TaskId: { } taskId } => OfTaskId(address, taskId),
            _ => new AwaitedState(AwaitedStanding.NotDone, proposal.Open ? $"{address} is not decided yet." : $"{address} is waiting."),
        };
    }

    /// <summary>A proposal's task, by its id, as the proposal's address says it.</summary>
    private AwaitedState OfTaskId(Address proposal, string taskId)
    {
        if (_tasks.Read(taskId) is not { } task)
        {
            return new AwaitedState(AwaitedStanding.Unknown, $"The task of {proposal} cannot be read.");
        }

        return task.IsMerged ? new AwaitedState(AwaitedStanding.Done, $"{proposal} was merged.")
            : task.EndedUnmerged ? new AwaitedState(AwaitedStanding.EndedUnmerged, $"{proposal} ended without being merged.")
            : new AwaitedState(AwaitedStanding.NotDone, $"{proposal} is not merged yet.");
    }
}
