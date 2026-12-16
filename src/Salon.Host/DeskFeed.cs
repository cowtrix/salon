using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>
/// The world as tasks give it, with each repository's Desk as its conversation gives it: what was said, what
/// it has proposed, and whether it is taking a turn; and the same of each plan's owner, with the note left for it.
/// It reads the conversations, and each repository's last commits, on a timer and writes nothing.
/// </summary>
public sealed class DeskFeed : BackgroundService, IWorldFeed
{
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    private readonly FolderTaskFeed _tasks;
    private readonly TaskWorldFeed _inner;
    private readonly string _dataFolder;
    private readonly ILogger<DeskFeed> _logger;
    private volatile IReadOnlyDictionary<string, ConversationState> _desks = new Dictionary<string, ConversationState>();
    private (WorldView Inner, IReadOnlyDictionary<string, ConversationState> Desks, WorldView World)? _mapped;

    private readonly Func<string, Task>? _wake;
    private readonly TimeProvider _time;
    private readonly CommitHistoryReader _commits;
    private readonly HashSet<(string Repository, string TaskId, string Standing, int Attempts)> _woken = [];

    /// <param name="wake">
    /// Has a repository's Desk take a turn, given its key. Called once for each escalation of a task the Desk
    /// dispatched, when the Desk is not taking a turn and has not been told of it. Without it nothing but the person gives a turn.
    /// </param>
    public DeskFeed(FolderTaskFeed tasks, string dataFolder, ILogger<DeskFeed> logger, TimeProvider time, CommitHistoryReader commits, Func<string, Task>? wake = null)
    {
        _time = time;
        _commits = commits;
        _wake = wake;
        _tasks = tasks;
        _inner = new TaskWorldFeed(tasks);
        _dataFolder = dataFolder;
        _logger = logger;
        _tasks.Changed += Raise;
        Refresh();
    }

    public event Action? Changed;

    public string? Notice => null;

    public WorldView World
    {
        get
        {
            var (inner, desks) = (_inner.World, _desks);
            if (_mapped is { } mapped && ReferenceEquals(mapped.Inner, inner) && ReferenceEquals(mapped.Desks, desks))
            {
                return mapped.World;
            }

            var world = new WorldView(inner.Nodes.Select(node => Shown(node, desks)), inner.Links);
            _mapped = (inner, desks, world);
            return world;
        }
    }

    /// <summary>What a Desk is doing is told in its conversation, where the person is looking.</summary>
    public DeskDetail? Desk(string nodeId) => null;

    public BoardDetail? Board(string nodeId) => null;

    /// <summary>
    /// A Desk's notes as the last <see cref="Refresh"/> read them (every <see cref="Interval"/> while the server runs).
    /// A notes file edited by hand shows at the next refresh, with no restart, and the page is told by <see cref="Changed"/>.
    /// </summary>
    public DeskNotesView? Notes(string nodeId) =>
        _tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == nodeId) is { Missing: false } repository
            ? _notes.GetValueOrDefault(repository.Key)
            : null;

    private volatile IReadOnlyDictionary<string, DeskNotesView> _notes = new Dictionary<string, DeskNotesView>();

    /// <summary>The most lines of the change log shown.</summary>
    public const int ChangesShown = 5;

    internal DeskNotesView ReadNotes(string folder)
    {
        var store = new DeskNotes(folder, _time);
        IReadOnlyList<DeskNoteEntry> entries;
        string? problem = null;
        try
        {
            entries = [.. store.Read().Select(n => new DeskNoteEntry(n.Id, n.Section, n.Text, n.At))];
        }
        catch (DeskNotesException e)
        {
            entries = [];
            problem = e.Message;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            entries = [];
            problem = $"The Desk's notes at {store.FilePath} could not be read: {e.Message}";
        }

        return new DeskNotesView(DeskNotes.Heading, entries, [.. store.ReadChanges(ChangesShown).Select(c => new DeskNoteChange(c.At, c.Kind, c.Id))], problem);
    }

    private static string Signature(DeskNotesView view) =>
        string.Join('\u0001', [view.Problem ?? "", .. view.Entries.Select(n => $"{n.Id}|{n.Section}|{n.At:o}|{n.Text}"), "--", .. view.Changes.Select(c => $"{c.At:o}|{c.Kind}|{c.Id}")]);

    /// <summary>The most commits of a repository's history given.</summary>
    public const int CommitsShown = 100;

    /// <summary>How long before a head is asked for again where none of the checkout's branch files has moved.</summary>
    public static readonly TimeSpan HeadLook = TimeSpan.FromSeconds(5);

    private volatile IReadOnlyDictionary<string, History> _histories = new Dictionary<string, History>();

    /// <summary>A repository's history as last read. <see cref="Head"/> and <see cref="Entries"/> are null until a reading succeeds.</summary>
    private sealed record History(string? Head, IReadOnlyList<CommitHistoryEntry>? Entries, string Stamp, long At, bool Failed);

    /// <summary>A repository's history as the last <see cref="Refresh"/> read it.</summary>
    public IReadOnlyList<CommitHistoryEntry>? CommitHistory(string nodeId) =>
        _tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == nodeId) is { Missing: false } repository
            ? _histories.GetValueOrDefault(repository.Key)?.Entries
            : null;

    /// <summary>Returns whether any repository's head has moved.</summary>
    private bool RefreshHistories()
    {
        var before = _histories;
        var histories = new Dictionary<string, History>(StringComparer.Ordinal);
        var changed = false;
        foreach (var repository in _tasks.Repositories.Where(r => !r.Missing))
        {
            var was = before.GetValueOrDefault(repository.Key);
            var history = ReadHistory(repository, was);
            histories[repository.Key] = history;
            changed |= history.Head != was?.Head;
        }

        _histories = histories;
        return changed;
    }

    /// <summary>A reading that fails leaves the one before it standing, and is tried again as a quiet repository is.</summary>
    private History ReadHistory(RepositoryView repository, History? was)
    {
        var stamp = "";
        try
        {
            stamp = FolderTaskFeed.RefsStamp(repository.Path);
            if (was is not null && was.Stamp == stamp && _time.GetElapsedTime(was.At) < HeadLook)
            {
                return was;
            }

            return _commits.Read(repository.Path, CommitsShown, was?.Head) is { } read
                ? new History(read.Head, [.. read.Commits.Select(Entry)], stamp, _time.GetTimestamp(), Failed: false)
                : was! with { Stamp = stamp, At = _time.GetTimestamp(), Failed = false };
        }
        catch (Exception e)
        {
            if (was is not { Failed: true })
            {
                _logger.LogWarning(e, "The history of {Repository} could not be read.", repository.Key);
            }

            return new History(was?.Head, was?.Entries, stamp, _time.GetTimestamp(), Failed: true);
        }
    }

    private static CommitHistoryEntry Entry(Salon.SourceControl.LogEntry commit) =>
        new(commit.Info.Subject, commit.Info.Author.Name, commit.Info.Time, Addresses.InSubject(commit.Info.Subject)?.ToString());

    /// <summary>The note left for a plan's owner as the last <see cref="Refresh"/> read it.</summary>
    public OwnerNoteView? OwnerNote(string nodeId) =>
        PlanOf(nodeId) is not null ? _ownerNotes.GetValueOrDefault(nodeId) : null;

    private volatile IReadOnlyDictionary<string, ConversationState> _owners = new Dictionary<string, ConversationState>();
    private volatile IReadOnlyDictionary<string, OwnerNoteView> _ownerNotes = new Dictionary<string, OwnerNoteView>();

    /// <summary>The escalations the Desks passed to the person that this server has drawn, by item id, so that one answered elsewhere is shown ended.</summary>
    private readonly Dictionary<string, EscalationWidget> _escalations = new(StringComparer.Ordinal);

    public Conversation? Conversation(string id)
    {
        var agent = "Desk";
        var state = Of(id);
        IReadOnlyList<ConversationItem> asked = [];
        if (state is null && PlanOf(id) is { Plan: { Unapproved: false } plan })
        {
            agent = "Owner";
            state = _owners.GetValueOrDefault(id, ConversationState.Initial);
            asked = [.. plan.Choices.Concat(plan.Landing?.Choices ?? []).Concat(plan.EndedChoices).Select(choice => Asking(choice, plan.Address))];
        }

        if (state is null)
        {
            return TaskOf(id) is { Questions.Count: > 0 } task ? new Conversation(QuestionWidgets.Of(task)) : null;
        }

        var items = state.Lines
            .Select(line => (line.Seq, Item: new ConversationItem($"m{line.Seq}", new WorldMessage(Who(line.From, agent), line.Text, line.At, line.From == ConversationState.Human, line.Report))))
            .Concat(state.Proposals.Select(p => (p.Asked.Seq, Item: new ConversationItem(p.Asked.Id, Widget: Widget(p)))))
            .Concat(state.Forks.Select(f => (f.Put.Seq, Item: new ConversationItem(f.Put.Id, Widget: QuestionWidgets.Of(f)))))
            .OrderBy(x => x.Seq)
            .Select(x => x.Item)
            .Concat(asked)
            .Concat(agent == "Desk" && _tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == id) is { } desk
                ? EscalationWidgets.Items(desk.Key, _tasks.Plans, _escalations, _time.GetUtcNow())
                : [])
            .ToList();
        return new Conversation(items)
        {
            Answering = state.OpenTurn is not null,
            Problem = state.OpenTurn is null ? state.LastProblem : null,
            Unanswered = Stale(state, _time.GetUtcNow()),
            ContextTokens = state.ContextTokens > 0 ? state.ContextTokens : null,
            TurnSince = state.OpenSince,
        };
    }

    private TaskView? TaskOf(string nodeId) =>
        _tasks.Tasks.FirstOrDefault(t => WorldView.TaskNodeId(t.Repository, t.TaskId) == nodeId);

    /// <summary>
    /// A plan's choice as the owner's conversation holds it, its id the choice's address. One that can no longer be
    /// answered and has no answer is ended, as a withdrawn question is.
    /// </summary>
    private static ConversationItem Asking(PlanChoiceView choice, Core.Address plan)
    {
        var widget = QuestionWidgets.Of(choice, plan);
        return new ConversationItem(widget.From, Widget: choice is { MayAnswer: false, Answer: null } ? widget with { State = ChooseState.Withdrawn } : widget);
    }

    /// <summary>The conversation of a repository's Desk as last read, or null when it has none.</summary>
    public ConversationState? State(string repository) => _desks.GetValueOrDefault(repository);

    /// <summary>
    /// Reads every listed repository's conversation again, and every plan's owner's and note, and each repository's
    /// history where its head moved. Returns whether any conversation had more in it, any note differed or any head moved.
    /// </summary>
    public bool Refresh()
    {
        var before = _desks;
        var desks = new Dictionary<string, ConversationState>(StringComparer.Ordinal);
        var changed = false;
        var notes = new Dictionary<string, DeskNotesView>(StringComparer.Ordinal);
        var notesBefore = _notes;
        var notesChanged = notesBefore.Count != _tasks.Repositories.Count;
        foreach (var repository in _tasks.Repositories)
        {
            var view = ReadNotes(DeskRoom.Folder(_dataFolder, repository.Key));
            notes[repository.Key] = view;
            notesChanged |= !notesBefore.TryGetValue(repository.Key, out var seen) || Signature(seen) != Signature(view);

            ConversationState state;
            try
            {
                state = ConversationHost.Read(DeskRoom.Folder(_dataFolder, repository.Key));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(e, "The conversation of the Desk of {Repository} could not be read.", repository.Key);
                state = before.GetValueOrDefault(repository.Key, ConversationState.Initial);
            }

            desks[repository.Key] = state;
            changed |= !before.TryGetValue(repository.Key, out var was) || was.LastSeq != state.LastSeq;

            // Going unanswered is a change the log does not show: it is told once, when it comes about.
            var stale = Stale(state, _time.GetUtcNow());
            changed |= stale ? _stale.Add(repository.Key) : _stale.Remove(repository.Key);
            Wake(repository.Key, state);
        }

        changed |= before.Count != desks.Count;
        if (notesChanged)
        {
            _notes = notes;
        }

        if (changed)
        {
            _desks = desks;
        }

        var ownersChanged = RefreshOwners();
        var headsMoved = RefreshHistories();
        if (changed || notesChanged || ownersChanged || headsMoved)
        {
            Raise();
        }

        return changed || notesChanged || ownersChanged || headsMoved;
    }

    /// <summary>Reads the note of every plan shown, and the conversation of the owner of every plan that goes on.</summary>
    private bool RefreshOwners()
    {
        var before = _owners;
        var notesBefore = _ownerNotes;
        var owners = new Dictionary<string, ConversationState>(StringComparer.Ordinal);
        var notes = new Dictionary<string, OwnerNoteView>(StringComparer.Ordinal);
        var changed = false;
        foreach (var (repository, plan) in _tasks.Plans)
        {
            var id = WorldView.PlanNodeId(repository, plan.Address);
            if (ReadOwnerNote(repository, plan.Address) is { } note)
            {
                notes[id] = note;
            }

            changed |= notesBefore.GetValueOrDefault(id) != notes.GetValueOrDefault(id);
            if (plan.Landed || plan.Declined || plan.Unapproved)
            {
                continue;
            }

            ConversationState state;
            try
            {
                state = ConversationHost.Read(OwnerRoom.Folder(_dataFolder, repository, plan.Address));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                _logger.LogWarning(e, "The conversation of the owner of {Plan} of {Repository} could not be read.", plan.Address, repository);
                state = before.GetValueOrDefault(id, ConversationState.Initial);
            }

            owners[id] = state;
            changed |= !before.TryGetValue(id, out var was) || was.LastSeq != state.LastSeq;
            changed |= Stale(state, _time.GetUtcNow()) ? _stale.Add(id) : _stale.Remove(id);
        }

        changed |= before.Count != owners.Count || notesBefore.Count != notes.Count;
        if (changed)
        {
            _owners = owners;
            _ownerNotes = notes;
        }

        return changed;
    }

    private OwnerNoteView? ReadOwnerNote(string repository, Core.Address plan)
    {
        try
        {
            return OwnerRoom.Note(_dataFolder, repository, plan) is { } text ? new OwnerNoteView(text) : null;
        }
        catch (PlanNoteException e)
        {
            return new OwnerNoteView(null, e.Message);
        }
    }

    /// <summary>The plan a node id names, in a repository that is there. Null for anything else.</summary>
    private RepositoryPlan? PlanOf(string nodeId) =>
        _tasks.Plans.FirstOrDefault(p => WorldView.PlanNodeId(p.Repository, p.Plan.Address) == nodeId) is { } found
        && _tasks.Repositories.Any(r => r.Key == found.Repository && !r.Missing)
            ? found
            : null;

    /// <summary>
    /// Gives the Desk a turn on an escalation of a task it dispatched, once for each. While a turn is open the
    /// escalation is left, and is given a turn when a later reading finds the Desk free and still untold.
    /// </summary>
    private void Wake(string repository, ConversationState state)
    {
        if (_wake is null || state.OpenTurn is not null || state.HeldAtLimit(_time.GetUtcNow()))
        {
            return;
        }

        var mine = _tasks.Tasks.Where(t => t.Repository == repository).ToList();
        var due = Core.Desk.EscalationsDue(mine, state)
            .Select(t => (repository, t.TaskId, Standing: Core.Desk.StandingOf(t)!, Attempts: Core.Desk.Attempts(t)))
            .Concat(Core.Desk.GatesDue(mine, state)
                .Select(t => (repository, t.TaskId, Standing: Core.Desk.GateStanding(t)!, Attempts: Core.Desk.Attempts(t))))
            .Where(key => _woken.Add(key))
            .ToList();
        if (due.Count == 0)
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await _wake(repository);
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "The Desk of {Repository} could not be given a turn on an escalation.", repository);
            }
        });
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    Refresh();
                }
                catch (Exception e)
                {
                    _logger.LogWarning(e, "Reading the Desks' conversations failed; trying again.");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    /// <summary>How long after the person speaks a turn may take to begin before the page says nothing is answering.</summary>
    public static readonly TimeSpan Grace = TimeSpan.FromSeconds(15);

    private readonly HashSet<string> _stale = new(StringComparer.Ordinal);

    private static bool Stale(ConversationState state, DateTimeOffset now) =>
        state is { OpenTurn: null, LastProblem: null, Asked: true }
        && state.Pending.Where(l => l.From == ConversationState.Human).Max(l => l.At) + Grace < now;

    private ConversationState? Of(string nodeId) =>
        _tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == nodeId) is { Missing: false } repository
            ? _desks.GetValueOrDefault(repository.Key, ConversationState.Initial)
            : null;

    /// <summary>A Desk whose repository is there may be talked to; it runs while it takes a turn and waits on the human while a proposal is open.</summary>
    private WorldNode Shown(WorldNode node, IReadOnlyDictionary<string, ConversationState> desks)
    {
        // A task with a question open is where the person is pointed to answer it; it takes no message.
        if (node is { Kind: NodeKind.Task, Repository: { } repository, TaskId: { } taskId } && _tasks.Find(repository, taskId) is { } asking && QuestionWidgets.Asks(asking))
        {
            return node with { MayBeTalkedTo = true };
        }

        // A plan's node is live until the plan is declined or has landed its last gate, which is when it has no owner.
        // A plan awaiting the user is one not yet approved, which has no owner either.
        if (node is { Kind: NodeKind.Plan, Live: true, State: not NodeState.AwaitingHuman })
        {
            return node with { MayBeTalkedTo = true };
        }

        if (node is not { Kind: NodeKind.Desk, Repository: { } key, State: not NodeState.Failed })
        {
            return node;
        }

        var state = desks.GetValueOrDefault(key, ConversationState.Initial);
        var proposes = state.Proposals.Any(p => p.Open);
        return node with
        {
            MayBeTalkedTo = true,
            WaitsOnHuman = proposes,
            State = proposes ? NodeState.AwaitingHuman : state.OpenTurn is not null ? NodeState.Running : NodeState.Waiting,
        };
    }

    private static ProposalWidget Widget(Proposal proposal) => new(
        "Desk",
        proposal.Asked.At,
        proposal.Asked.Name,
        proposal.Decided?.Description ?? proposal.Asked.Description,
        proposal.Asked.Workflow,
        proposal.Asked.Budget,
        proposal.Asked.Where,
        proposal.Asked.Why,
        proposal.Decided switch
        {
            null => ProposalState.Open,
            { Approved: true } => ProposalState.Approved,
            _ => ProposalState.Declined,
        },
        proposal.Decided?.TaskId,
        proposal.Decided?.Note ?? "",
        proposal.Asked.Assembled,
        proposal.Asked.Named,
        proposal.Asked.Builds,
        proposal.Asked.Rewrites,
        Addresses.Parse(proposal.Asked.Id) is { Kind: Addresses.Proposal } ? proposal.Asked.Id : null);

    private static string Who(string from, string agent) => from switch
    {
        ConversationState.Human => "you",
        ConversationState.Agent => agent,
        _ => "salon",
    };

    private void Raise()
    {
        foreach (var listener in Changed?.GetInvocationList() ?? [])
        {
            try
            {
                ((Action)listener)();
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "A listener to the Desks failed.");
            }
        }
    }
}
