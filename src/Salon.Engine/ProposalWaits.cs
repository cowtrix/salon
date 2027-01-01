using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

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

/// <summary>A proposal that mends a failed step or follow-up record, while it can still mend it.</summary>
/// <param name="Task">The proposal's task, by id, once one was started.</param>
/// <param name="Commit">The commit that merged the task; null while it is not merged.</param>
public sealed record Mend(MendedFailure Of, string Proposal, string? Task, string? Commit)
{
    /// <summary>Whether one of the mends is of the failure whose escalation has this key, which is then not the person's to answer.</summary>
    public static bool Holds(IReadOnlyList<Mend> mends, string key) =>
        Escalations.FailureKeyed(key) && mends.Any(mend => mend.Of.Failure == Escalations.FailedSeq(key));
}

/// <summary>
/// The waits of one repository's approved proposals, the Desk's and its Specialists', read from their conversations and
/// the tasks' logs alone. It writes nothing and starts nothing.
/// </summary>
public sealed class ProposalWaits(
    string dataFolder, string repository, string repositoryRoot, TaskArchiveFactory archives, ISourceControl sourceControl, OutsideMet outside,
    ForkHolds forks)
{
    private readonly TaskStates _tasks = new(repositoryRoot, archives);

    /// <summary>
    /// Waiting proposals whose every awaited address, if any, is done and which no fork holds: the Desk's in the order
    /// they were proposed, then each Specialist's.
    /// </summary>
    public IReadOnlyList<Proposal> Due()
    {
        var proposals = Waiting();
        var look = forks.Look();
        return [.. proposals.Where(p => p.Waiting
            && (p.Asked.After ?? []).Distinct(StringComparer.Ordinal).All(a => StateOf(a, proposals).Standing == AwaitedStanding.Done)
            && !look.Holds(p.Asked.Id))];
    }

    /// <summary>Waiting proposals not yet held, any of whose awaited addresses ended unmerged.</summary>
    public IReadOnlyList<ProposalToHold> Held()
    {
        var proposals = Waiting();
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

    /// <summary>
    /// Where the work a fork is about stands: as <see cref="StateOf(string)"/> judges it, and a whole plan too, which
    /// no proposal may wait on.
    /// </summary>
    /// <param name="own">The proposals of the conversation that put the fork, looked in beside the Desk's.</param>
    public AwaitedState StateOfAbout(string address, IReadOnlyList<Proposal> own) =>
        Addresses.ParseAfter(address) is { Letter: null, Thing.Kind: Addresses.Plan } plan
            ? OfWholePlan(plan.Thing)
            : StateOf(address, [.. own, .. Read()]);

    /// <summary>The address of the task that is a task's address or a proposal's; null for anything else, and a proposal with no task.</summary>
    public string? TaskOf(string address, IReadOnlyList<Proposal> own) => Addresses.Parse(address) switch
    {
        { Kind: Addresses.Task } => address,
        { Kind: Addresses.Proposal } proposal =>
            own.Concat(Read()).FirstOrDefault(p => Addresses.Parse(p.Asked.Id) == proposal)?.Decided?.TaskId is { } taskId
                ? _tasks.Archive.AddressOf(taskId)?.ToString()
                : null,
        _ => null,
    };

    private AwaitedState OfWholePlan(Address plan)
    {
        try
        {
            var state = new PlanLog(repositoryRoot, plan).State();
            if (state.Declined is not null)
            {
                return new AwaitedState(AwaitedStanding.EndedUnmerged, $"{plan} was declined.");
            }

            if (state.Plan is not null && PlanSideBySide.Ended(state))
            {
                return new AwaitedState(AwaitedStanding.Done, $"{plan} has landed.");
            }

            var repo = SourceRepositories.Open(sourceControl, repositoryRoot);
            var tip = state.Into is { } into && repo.BranchExists(into) ? repo.ResolveBranch(into) : repo.Head();
            // A plan declined before it was approved has no log: its document was moved to the declined folder.
            if (PlanFiles.PathsOf(repo.MainRootFolder, plan).Any(path => PlanFiles.IsDeclined(path) && repo.ReadFileAt(tip, path) is not null))
            {
                return new AwaitedState(AwaitedStanding.EndedUnmerged, $"{plan} was declined.");
            }

            return state.Plan is null && OutsideMet.TextAt(repo, tip, plan) is null
                ? Unknown($"No plan {plan} is found.")
                : new AwaitedState(AwaitedStanding.NotDone, $"{plan} has not landed yet.");
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException or JsonException)
        {
            return Unknown($"{plan} cannot be read: {e.Message}");
        }
    }

    /// <summary>
    /// The mends of a plan's failed steps that can still mend them: this checkout's Desk proposals that are open, or
    /// whose task is neither merged nor ended, or merged into <paramref name="into"/>, the branch the plan lands into.
    /// None where the Desk's log cannot be read, and none of a task whose log cannot be: a failure is never held for
    /// what cannot be seen.
    /// </summary>
    public IReadOnlyList<Mend> Mends(Address plan, string? into) => Mends(plan, into, ConversationHost.Read);

    /// <inheritdoc cref="Mends(Address, string?)"/>
    /// <param name="read">Reads the Desk's conversation, for a caller that keeps what it has read.</param>
    public IReadOnlyList<Mend> Mends(Address plan, string? into, Func<string, ConversationState> read) =>
        MendsWhere(of => Addresses.ParseStep(of)?.Plan == plan, into, read);

    /// <summary>
    /// The mends of a follow-up record's failures that can still mend them, as <see cref="Mends(Address, string?)"/>
    /// has those of a plan. <paramref name="into"/> is the repository's branch, which a record is read from.
    /// </summary>
    public IReadOnlyList<Mend> MendsOfRecord(Address record, string? into, Func<string, ConversationState> read) =>
        MendsWhere(of => of == record.ToString(), into, read);

    /// <inheritdoc cref="MendsOfRecord(Address, string?, Func{string, ConversationState})"/>
    public IReadOnlyList<Mend> MendsOfRecord(Address record, string? into) => MendsOfRecord(record, into, ConversationHost.Read);

    private IReadOnlyList<Mend> MendsWhere(Func<string, bool> mended, string? into, Func<string, ConversationState> read)
    {
        try
        {
            var desk = read(DeskRoom.Folder(dataFolder, repository)).ToldTo(GateSources.CheckoutOf(repositoryRoot));
            return [.. desk.Proposals.Where(proposal => proposal.Asked.Mends is { } of && mended(of.Step)).Select(proposal => MendOf(proposal, into)).OfType<Mend>()];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    /// <summary>The logs that <see cref="Mends"/> reads for a plan, for a reader that reads again only when one changed.</summary>
    public IReadOnlyList<string> MendLogs(Address plan, string? into) =>
    [
        Path.Combine(DeskRoom.Folder(dataFolder, repository), ConversationHost.LogFile),
        .. Mends(plan, into).Where(mend => mend.Task is not null).Select(mend => _tasks.Archive.Events(mend.Task!).Path),
    ];

    private sealed record TaskStanding(long LastSeq, bool IsMerged, bool EndedUnmerged, MergeStanding? Merge);

    /// <summary>An ended task's from its record, an open one's from its log.</summary>
    private TaskStanding? Standing(string taskId) =>
        new TaskRecords(_tasks.Archive, mayWrite: false).Kept(taskId) is { } record
            ? new(record.LastSeq, record.IsMerged, record.EndedUnmerged, record.Merge)
            : _tasks.Read(taskId) is { } task ? new(task.LastSeq, task.IsMerged, task.EndedUnmerged, task.Merge) : null;

    private Mend? MendOf(Proposal proposal, string? into)
    {
        if (proposal.Asked.Mends is not { } of || proposal.Dropped || proposal.Withdrawn || proposal.Decided is { Approved: false })
        {
            return null;
        }

        var mend = new Mend(of, proposal.Asked.Id, Task: null, Commit: null);
        if (proposal.Decided?.TaskId is not { } taskId)
        {
            return mend;
        }

        // A log with no event is a task whose record is gone.
        if (Standing(taskId) is not { LastSeq: > 0 } task || task.EndedUnmerged)
        {
            return null;
        }

        return !task.IsMerged ? mend with { Task = taskId }
            : task.Merge!.Into == into ? mend with { Task = taskId, Commit = task.Merge.Commit }
            : null;
    }

    private IReadOnlyList<Proposal> Read() =>
        ConversationHost.Read(DeskRoom.Folder(dataFolder, repository)).Proposals;

    /// <summary>The Desk's proposals and those of this checkout's Specialists. A Specialist whose log cannot be read starts nothing.</summary>
    private List<Proposal> Waiting()
    {
        List<Proposal> proposals = [.. Read()];
        var checkout = GateSources.CheckoutOf(repositoryRoot);
        foreach (var folder in SpecialistRoom.Folders(dataFolder, repository))
        {
            try
            {
                proposals.AddRange(ConversationHost.Read(folder).ToldTo(checkout).Proposals);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
            }
        }

        return proposals;
    }

    private AwaitedState StateOf(string address, IReadOnlyList<Proposal> proposals) =>
        Addresses.ParseAfter(address) is { Thing.Kind: Addresses.Plan } plan ? OfPlan(plan) : Addresses.Parse(address) switch
        {
            { Kind: Addresses.Task } task => OfTask(task),
            { Kind: Addresses.Proposal } proposal => OfProposal(proposal, proposals),
            _ => new AwaitedState(AwaitedStanding.Unknown, $"{address} is not work salon can read yet."),
        };

    /// <summary>
    /// A plan's step or gate. It is found in the plan's document where that is current, as <see cref="CurrentPlans"/> has
    /// it, and is done by the plan run's own rule for what a step of another plan waits on, against the last commit of the
    /// branch the plan lands into.
    /// </summary>
    private AwaitedState OfPlan(After after)
    {
        if (after.Letter is not { } letter)
        {
            return Unknown($"{after.Thing} is a whole plan, not one of its steps. Name a step, such as {after.Thing}a.");
        }

        try
        {
            var state = new PlanLog(repositoryRoot, after.Thing).State();
            if (state.Declined is not null)
            {
                return new AwaitedState(AwaitedStanding.EndedUnmerged, $"{after.Thing} was declined.");
            }

            var repo = SourceRepositories.Open(sourceControl, repositoryRoot);
            var tip = state.Into is { } into && repo.BranchExists(into) ? repo.ResolveBranch(into) : repo.Head();
            // A plan declined before it was approved has no log: its document was moved to the declined folder.
            if (PlanFiles.PathsOf(repo.MainRootFolder, after.Thing).Any(path => PlanFiles.IsDeclined(path) && repo.ReadFileAt(tip, path) is not null))
            {
                return new AwaitedState(AwaitedStanding.EndedUnmerged, $"{after.Thing} was declined.");
            }

            string? text;
            // While a plan runs, an approved change to it is on its own branch alone until a gate lands.
            if (state is { Approved: true, Branch: { } branch, Document: { } path } && !PlanSideBySide.Ended(state))
            {
                if (repo.ReadFileAt(repo.ResolveBranch(branch), path) is not { } current)
                {
                    return Unknown($"{after} cannot be read: {path} is not on {branch}.");
                }

                text = current.TrimStart('\uFEFF');
            }
            else
            {
                text = OutsideMet.TextAt(repo, tip, after.Thing);
            }

            if (text is null)
            {
                return state.Plan is null ? Unknown($"No plan {after.Thing} is found.")
                    : state.Approved ? new AwaitedState(AwaitedStanding.NotDone, $"The document of {after.Thing} cannot be read.")
                    : new AwaitedState(AwaitedStanding.NotDone, $"{after.Thing} is not approved yet.");
            }

            var document = Plans.Read(after.Thing, text);
            if (document.Find(letter) is not { } step)
            {
                return Unknown($"Plan {after.Thing} has no step {letter}.");
            }

            var tickedAtApproval = state.Steps.Any(s => s.Letter == letter && s.Ticked);
            if (!state.Approved)
            {
                return new AwaitedState(AwaitedStanding.NotDone, $"{after.Thing} is not approved yet.");
            }

            if (!tickedAtApproval && document.GateCarrying(letter) is null
                && !((step.Ticked && HumanSteps.IsHuman(document, step)) || HumanSteps.GivenUp(document, step)))
            {
                return Unknown($"{after} is carried by no gate of its plan, so nothing marks it done.");
            }

            var unmet = false;
            return outside.Holds(repo, tip, after, ref unmet)
                ? new AwaitedState(AwaitedStanding.Done, $"{after} is done.")
                : new AwaitedState(AwaitedStanding.NotDone, $"{after} is not done yet.");
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException or JsonException)
        {
            return Unknown($"{after} cannot be read: {e.Message}");
        }
    }

    private static AwaitedState Unknown(string reason) => new(AwaitedStanding.Unknown, reason);

    private AwaitedState OfTask(Address address)
    {
        if (_tasks.Archive.TaskIdOf(address) is not { } id || Standing(id) is not { } task)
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
        if (Standing(taskId) is not { } task)
        {
            return new AwaitedState(AwaitedStanding.Unknown, $"The task of {proposal} cannot be read.");
        }

        return task.IsMerged ? new AwaitedState(AwaitedStanding.Done, $"{proposal} was merged.")
            : task.EndedUnmerged ? new AwaitedState(AwaitedStanding.EndedUnmerged, $"{proposal} ended without being merged.")
            : new AwaitedState(AwaitedStanding.NotDone, $"{proposal} is not merged yet.");
    }
}
