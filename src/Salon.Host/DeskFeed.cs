using System.Collections.Concurrent;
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
    private ((WorldView, IReadOnlyDictionary<string, ConversationState>, IReadOnlyDictionary<string, ConversationState>,
        IReadOnlyDictionary<string, SpecialistReading>, IReadOnlyDictionary<string, ConversationState>, IReadOnlySet<string>,
        IReadOnlyList<RepositoryView>, IReadOnlyDictionary<string, IReadOnlyDictionary<string, ForkHolding>>) From, WorldView World)? _mapped;

    /// <summary>The node ids of the Desks and owners whose open turn no process gives.</summary>
    private volatile IReadOnlySet<string> _abandoned = new HashSet<string>();

    private readonly Func<string, Task>? _wake;
    private readonly SpecialistPictures? _specialists;

    /// <summary>How long before a repository's Specialists are read again.</summary>
    public static readonly TimeSpan SpecialistLook = TimeSpan.FromSeconds(3);

    private volatile IReadOnlyDictionary<string, SpecialistReading> _pictures = new Dictionary<string, SpecialistReading>();

    /// <summary>The Specialists of a repository as last read. A reading that fails leaves the one before standing.</summary>
    internal sealed record SpecialistReading(IReadOnlyList<SpecialistPicture> Pictures, bool Read = true);

    /// <summary>The name under which <see cref="ReadSources"/> gives a repository's Specialists.</summary>
    internal static string SpecialistSource(string repository) => $"{repository}/@specialists";

    /// <summary>How a conversation is named in what could not be read.</summary>
    internal static string TalkOf(string nodeId) => $"talk:{nodeId}";

    /// <summary>What the conversations are drawn from.</summary>
    /// <param name="Read">The conversations that were read, as <see cref="TalkOf"/> names them.</param>
    internal sealed record Chats(
        IReadOnlyDictionary<string, ConversationState> Desks, IReadOnlyDictionary<string, ConversationState> Owners,
        IReadOnlyDictionary<string, SpecialistReading> Pictures, IReadOnlyDictionary<string, ConversationState> Specialists,
        IReadOnlySet<string> Abandoned, IReadOnlySet<string> Read);

    /// <summary>Replaced once a reading is whole, so that no conversation is called read beside one of an earlier or later reading.</summary>
    private volatile Chats? _lastRead;

    /// <summary>What the last whole reading left; the constructor makes the first.</summary>
    internal Chats LastRead => _lastRead!;

    private static readonly IReadOnlySet<string> NoneAsked = new HashSet<string>();

    private IReadOnlyList<ReadSource> _sources = [];

    /// <summary>
    /// What has been read, of what the task feed holds now: each repository that was found, by its key, and its
    /// Specialists, each with what in it could not be or has not been yet. One not named may lack what it holds only
    /// because it has not been read.
    /// </summary>
    internal IReadOnlyList<ReadSource> ReadSources() => ReadSources(LastRead);

    internal IReadOnlyList<ReadSource> ReadSources(Chats chats)
    {
        // While the list cannot be read, conversations are not shown, so nothing says what they hold.
        if (_tasks.Problem is not null)
        {
            return [];
        }

        var (talks, pictures) = (chats.Read, chats.Pictures);
        var owned = _tasks.Plans.Where(p => OpenTurns.Owned(p.Plan))
            .ToLookup(p => p.Repository, p => WorldView.PlanNodeId(p.Repository, p.Plan.Address), StringComparer.Ordinal);
        List<ReadSource> sources = [];
        foreach (var (repository, unread) in _tasks.Found)
        {
            var reading = pictures.GetValueOrDefault(repository);
            List<string> specialists =
            [
                .. (reading?.Pictures ?? []).Select(p => (p.Problem, Talk: TalkOf(WorldView.SpecialistNodeId(repository, p.Name))))
                    .Where(p => p.Problem is not null || !talks.Contains(p.Talk))
                    .Select(p => p.Talk),
            ];
            // What its Specialists passed to its Desk is read from them.
            var whole = _specialists is null || reading is { Read: true } && specialists.Count == 0;
            sources.Add(new ReadSource(repository,
            [
                .. unread,
                .. owned[repository].Prepend(WorldView.DeskNodeId(repository)).Select(TalkOf).Where(talk => !talks.Contains(talk)),
                .. whole ? Array.Empty<string>() : [SpecialistSource(repository)],
            ]));
            if (reading is { Read: true })
            {
                sources.Add(new ReadSource(SpecialistSource(repository), specialists));
            }
        }

        return sources;
    }

    /// <summary>Takes which conversations the last reading read. Returns whether what has been read differs from before.</summary>
    private bool RefreshSources(IEnumerable<string> talks)
    {
        _lastRead = Now(talks.ToHashSet(StringComparer.Ordinal));
        var sources = ReadSources();
        var same = sources.Count == _sources.Count
            && sources.Zip(_sources).All(pair => pair.First.Source == pair.Second.Source && pair.First.Unread.SequenceEqual(pair.Second.Unread));
        _sources = sources;
        return !same;
    }
    private readonly TimeProvider _time;
    private readonly CommitHistoryReader _commits;
    private readonly HashSet<(string Repository, string TaskId, string Standing, int Attempts)> _woken = [];

    /// <param name="wake">
    /// Has a repository's Desk take a turn, given its key. Called once for each escalation of a task the Desk
    /// dispatched, when the Desk is not taking a turn and has not been told of it. Without it nothing but the person gives a turn.
    /// </param>
    /// <param name="specialists">
    /// Reads each repository's Specialists. Without it none are shown. They are read again every <see cref="SpecialistLook"/>,
    /// since a reading runs git.
    /// </param>
    public DeskFeed(
        FolderTaskFeed tasks, string dataFolder, ILogger<DeskFeed> logger, TimeProvider time, CommitHistoryReader commits,
        Func<string, Task>? wake = null, SpecialistPictures? specialists = null)
    {
        _specialists = specialists;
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
            // Each is replaced, never changed, so the same ones give the same world.
            var from = (inner: _inner.World, desks: _desks, owners: _owners, pictures: _pictures, spoken: _specialistConversations, abandoned: _abandoned,
                repositories: _tasks.Repositories, holding: _holding);
            if (_mapped is { } mapped && mapped.From == from)
            {
                return mapped.World;
            }

            var (inner, desks, owners, pictures, spoken, abandoned, _, holding) = from;
            var visible = desks.ToDictionary(d => d.Key, d => Visible(d.Key, d.Value));
            // The Desks on whose conversation a passed matter waits on the person.
            var unanswered = pictures
                .Where(p => PassedToDesk(p.Key, p.Value, visible.GetValueOrDefault(p.Key, ConversationState.Initial), !abandoned.Contains(WorldView.DeskNodeId(p.Key)))
                    .Any(item => item.Widget!.WaitsHere))
                .Select(p => WorldView.DeskNodeId(p.Key))
                .ToHashSet(StringComparer.Ordinal);
            var nodes = inner.Nodes.Select(node => Shown(node, visible, owners, abandoned, holding))
                .Select(node => unanswered.Contains(node.Id) && node.State != NodeState.Failed ? WaitRule.Asking(node) : node)
                .ToList();
            var specialists = pictures
                .Where(p => inner.Find(WorldView.DeskNodeId(p.Key)) is not null)
                .SelectMany(p => p.Value.Pictures.Select(picture =>
                    WorldView.SpecialistNode(p.Key, Linked(p.Key, picture), _tasks.Repositories.FirstOrDefault(r => r.Key == p.Key)?.Paused, inner.PausingSpecialists)))
                .Select(node => spoken.GetValueOrDefault(node.Id) is { } said && WaitRule.OpenItems(said, Stuck(holding, node.Id)) > 0 ? WaitRule.Asking(node) : node);
            var boards = inner.Nodes.Where(n => n.Kind == NodeKind.Repository && n.State != NodeState.Failed).Select(n => BoardNode(n.Id));
            var turning = OpenTurns.Of(desks, owners,
                pictures.SelectMany(p => p.Value.Pictures.Where(s => s is { Turning: true, Abandoned: false }).Select(s => WorldView.SpecialistNodeId(p.Key, s.Name))),
                abandoned);
            var world = new WorldView(WorldView.PausingOverTurns([.. nodes, .. boards, .. specialists], turning), inner.Links);
            _mapped = (from, world);
            return world;
        }
    }

    private volatile IReadOnlyDictionary<string, Models> _models = new Dictionary<string, Models>();

    /// <summary>The models of a repository's lasting agents, as its salon.json gave them when last read.</summary>
    private sealed record Models(string Stamp, AgentModel? Desk, AgentModel? Owner, AgentModel? Specialist, BoardConfig Board);

    public AgentModel? Model(string nodeId)
    {
        if (_tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == nodeId) is { } desk)
        {
            return _models.GetValueOrDefault(desk.Key)?.Desk;
        }

        if (PlanOf(nodeId) is { } plan)
        {
            return _models.GetValueOrDefault(plan.Repository)?.Owner;
        }

        return SpecialistOf(nodeId) is { } specialist ? _models.GetValueOrDefault(specialist.Repository)?.Specialist : null;
    }

    /// <summary>Reads again each salon.json that has been written to. Returns whether any model differs.</summary>
    private bool RefreshModels()
    {
        var before = _models;
        var models = new Dictionary<string, Models>(StringComparer.Ordinal);
        var changed = false;
        foreach (var repository in _tasks.Repositories.Where(r => !r.Missing))
        {
            var was = before.GetValueOrDefault(repository.Key);
            var stamp = SpendingLimit.Stamps([Path.Combine(repository.Path, SalonConfig.RelativePath)]);
            var read = was;
            if (read is null || read.Stamp != stamp)
            {
                var config = ConfigLoader.TryWeights(repository.Path);
                AgentModel? Of(string role) => config is null ? null : ModelSelection.ConversationModel(config, role);
                read = new Models(stamp, Of("desk"), Of("owner"), Of("specialist"), config?.Board ?? new BoardConfig());
            }

            models[repository.Key] = read;
            changed |= was is null || (was.Desk, was.Owner, was.Specialist) != (read.Desk, read.Owner, read.Specialist);
        }

        changed |= before.Count != models.Count;
        _models = models;
        return changed;
    }

    /// <summary>A Specialist's picture as last read, with the tasks it delegated, or null where the node is not one that is shown.</summary>
    public SpecialistPicture? Specialist(string nodeId)
    {
        foreach (var (key, reading) in _pictures)
        {
            foreach (var picture in reading.Pictures)
            {
                if (WorldView.SpecialistNodeId(key, picture.Name) == nodeId)
                {
                    return Linked(key, picture) with
                    {
                        Waiting = _specialistConversations.GetValueOrDefault(nodeId) is { } conversation ? WaitRule.OpenItems(conversation, Stuck(_holding, nodeId)) : 0,
                        Tasks = [.. _tasks.Tasks
                            .Where(t => t.Repository == key && string.Equals(t.Specialist, picture.Name, StringComparison.OrdinalIgnoreCase))
                            .Select(t => new SpecialistTaskLink(WorldView.TaskNodeId(t.Repository, t.TaskId), t.Name ?? (t.Description.Length > 0 ? t.Description : t.TaskId)))],
                    };
                }
            }
        }

        return null;
    }

    /// <summary>The picture with each waited task as the page names and selects it: by its node, its address and its name.</summary>
    private SpecialistPicture Linked(string repository, SpecialistPicture picture) => picture.WaitsOn.Count == 0 ? picture : picture with
    {
        WaitsOn = [.. picture.WaitsOn.Select(wait =>
        {
            var name = _tasks.Tasks.FirstOrDefault(t => t.Repository == repository && t.TaskId == wait.TaskId)?.Name is { Length: > 0 } given ? given : null;
            return new SpecialistTaskLink(WorldView.TaskNodeId(repository, wait.TaskId), name is null ? wait.Label : $"{wait.Label} {name}")
            {
                Address = wait.Label,
                Name = name,
            };
        })],
    };

    /// <summary>Reads each repository's Specialists again where they are due. Returns whether any differed.</summary>
    private bool RefreshSpecialists()
    {
        if (_specialists is null)
        {
            return false;
        }

        var before = _pictures;
        var readings = new Dictionary<string, SpecialistReading>(StringComparer.Ordinal);
        var changed = false;
        foreach (var repository in _tasks.Repositories.Where(r => !r.Missing))
        {
            var was = before.GetValueOrDefault(repository.Key);
            var looked = _looked.GetValueOrDefault(repository.Key);
            if (was is not null && !looked.Failed && _time.GetElapsedTime(looked.At) < SpecialistLook)
            {
                readings[repository.Key] = was;
                continue;
            }

            try
            {
                var read = _specialists.Read(_dataFolder, repository.Key, repository.Path);
                var same = was is { Read: true } && System.Text.Json.JsonSerializer.Serialize(was.Pictures) == System.Text.Json.JsonSerializer.Serialize(read);
                readings[repository.Key] = same ? was! : new SpecialistReading(read);
                _looked[repository.Key] = (_time.GetTimestamp(), false);
                changed |= !same;
            }
            catch (Exception e)
            {
                if (!looked.Failed)
                {
                    _logger.LogWarning(e, "The Specialists of {Repository} could not be read.", repository.Key);
                }

                readings[repository.Key] = was ?? new SpecialistReading([], Read: false);
                _looked[repository.Key] = (_time.GetTimestamp(), true);
            }
        }

        changed |= before.Count != readings.Count;
        if (changed)
        {
            _pictures = readings;
        }

        return changed;
    }

    private readonly Dictionary<string, (long At, bool Failed)> _looked = new(StringComparer.Ordinal);

    /// <summary>What a Desk is doing is told in its conversation, where the person is looking.</summary>
    public DeskDetail? Desk(string nodeId) => null;

    /// <summary>The name of each repository's one board, as its node id holds it.</summary>
    private const string BoardName = "project";

    private volatile IReadOnlyDictionary<string, BoardDetail> _boards = new Dictionary<string, BoardDetail>();

    /// <summary>A repository's board as the last <see cref="Refresh"/>, or the last post made here, read it.</summary>
    public BoardDetail? Board(string nodeId) =>
        BoardOf(nodeId) is { } repository ? _boards.GetValueOrDefault(repository.Key) ?? new BoardDetail([]) : null;

    private RepositoryView? BoardOf(string nodeId) =>
        _tasks.Repositories.FirstOrDefault(r => !r.Missing && WorldView.BoardNodeId(r.Key, BoardName) == nodeId);

    // A board never waits on the person, so nothing its posts hold is carried to its node.
    private static WorldNode BoardNode(string repository) => new()
    {
        Id = WorldView.BoardNodeId(repository, BoardName),
        Kind = NodeKind.Board,
        Label = "Board",
        State = NodeState.Waiting,
        Parent = repository,
        Repository = repository,
        MayBeTalkedTo = true,
    };

    private ProjectBoard Store(RepositoryView repository) =>
        new(_dataFolder, repository.Key, _models.GetValueOrDefault(repository.Key)?.Board ?? new BoardConfig(), _time);

    /// <summary>Posts to a repository's board as the person, with the default expiry and no tags.</summary>
    internal CommandOutcome Post(string nodeId, string text) =>
        OnBoard(nodeId, board => board.Post(new BoardDraft(BoardAgent.Person, text)));

    /// <summary>Withdraws a post of a repository's board as the person.</summary>
    internal CommandOutcome Withdraw(string nodeId, long post) =>
        OnBoard(nodeId, board => board.Withdraw(post, BoardAgent.Person));

    private CommandOutcome OnBoard(string nodeId, Action<ProjectBoard> act)
    {
        if (BoardOf(nodeId) is not { } repository)
        {
            return new CommandOutcome(false, "There is no such board.");
        }

        try
        {
            act(Store(repository));
        }
        catch (BoardException e)
        {
            return new CommandOutcome(false, e.Message);
        }

        RefreshBoards();
        Raise();
        return new CommandOutcome(true, "");
    }

    private readonly Lock _readingBoards = new();

    /// <summary>What was last read of each board, under <see cref="_readingBoards"/>.</summary>
    private readonly Dictionary<string, (BoardReading Reading, Receipted Receipts)> _readBoards = new(StringComparer.Ordinal);

    /// <summary>
    /// Each agent's history, and the agents each post was shown to: found once for the turns read, as the boards are
    /// drawn often and hold many turns.
    /// </summary>
    private sealed record Receipted(IReadOnlyDictionary<BoardAgent, BoardHistory> Histories, ILookup<long, BoardAgent> ShownTo)
    {
        public static Receipted Of(BoardReceipts receipts) => new(
            receipts.Turns.GroupBy(t => t.Agent).ToDictionary(g => g.Key, BoardHistory.Of),
            receipts.Turns.SelectMany(t => t.Posts.Select(p => (p.Id, t.Agent))).Distinct().ToLookup(p => p.Id, p => p.Agent));
    }

    /// <summary>Reads each repository's board again. Returns whether any differed. A board that cannot be read keeps what was read before.</summary>
    private bool RefreshBoards()
    {
        lock (_readingBoards)
        {
            var now = _time.GetUtcNow();
            var before = _boards;
            var boards = new Dictionary<string, BoardDetail>(StringComparer.Ordinal);
            var changed = false;
            foreach (var repository in _tasks.Repositories.Where(r => !r.Missing))
            {
                var was = before.GetValueOrDefault(repository.Key);
                BoardDetail read;
                try
                {
                    var last = _readBoards.GetValueOrDefault(repository.Key);
                    var reading = Store(repository).ReadingSince(last.Reading);
                    var receipts = ReferenceEquals(reading.Receipts, last.Reading?.Receipts) ? last.Receipts : Receipted.Of(reading.Receipts);
                    _readBoards[repository.Key] = (reading, receipts);
                    read = new BoardDetail([.. reading.Posts.Select(p => Entry(p, reading, receipts, now))]);
                }
                catch (BoardException e)
                {
                    read = new BoardDetail(was?.Posts ?? [], e.Message);
                }

                var same = was is not null && Signature(was) == Signature(read);
                boards[repository.Key] = same ? was! : read;
                changed |= !same;
            }

            changed |= before.Count != boards.Count;
            _boards = boards;
            return changed;
        }
    }

    private static BoardEntry Entry(StandingPost read, BoardReading reading, Receipted receipts, DateTimeOffset now)
    {
        var post = read.Post;
        var standing = read.Standing switch
        {
            PostStanding.Active => BoardStanding.Active,
            PostStanding.Expired => BoardStanding.Expired,
            _ => BoardStanding.Archived,
        };
        BoardReceipt Receipt(BoardAgent agent) =>
            new(agent.ToString(), BoardRules.Delivery(
                post, agent, receipts.Histories.GetValueOrDefault(agent, BoardHistory.None), reading.Mark(agent), now));
        BoardAgent[] tagged = [.. post.Tags.Where(t => t.Lasts && !t.Equals(post.Author)).Distinct()];
        var others = receipts.ShownTo[post.Id].Where(a => !a.Equals(post.Author) && !tagged.Contains(a));
        return new(
            post.Id, post.Author.ToString(), post.Text, post.At, post.Expires,
            [.. post.Tags.Select(t => t.ToString())], [.. post.Plans, .. post.Tasks, .. post.Paths],
            standing, post.Withdrawn?.By.ToString())
        {
            Tagged = [.. tagged.Select(Receipt)],
            Others = [.. others.Select(Receipt).OrderByDescending(r => r.Delivery.At)],
            Receipted = post.Receipted,
        };
    }

    private static string Signature(BoardDetail board) =>
        string.Join('\u0001', [board.Problem ?? "", .. board.Posts.Select(p => $"{p.Id}|{p.Standing}|{p.WithdrawnBy}|{p.At:o}|{p.Text}|{Signature(p.Tagged)}|{Signature(p.Others)}")]);

    private static string Signature(IReadOnlyList<BoardReceipt> receipts) =>
        string.Join(';', receipts.Select(r => $"{r.Agent},{r.Delivery.State},{r.Delivery.At:o},{r.Delivery.TurnsSince}"));

    /// <summary>
    /// A Desk's notes as the last <see cref="Refresh"/> read them (every <see cref="Interval"/> while the server runs).
    /// A notes file edited by hand shows at the next refresh, with no restart, and the page is told by <see cref="Changed"/>.
    /// </summary>
    public DeskNotesView? Notes(string nodeId) =>
        _tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == nodeId) is { Missing: false } repository
            ? _notes.GetValueOrDefault(repository.Key)
            : null;

    private volatile IReadOnlyDictionary<string, DeskNotesView> _notes = new Dictionary<string, DeskNotesView>();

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

        return new DeskNotesView(DeskNotes.Heading, entries, problem);
    }

    private static string Signature(DeskNotesView view) =>
        string.Join('\u0001', [view.Problem ?? "", .. view.Entries.Select(n => $"{n.Id}|{n.Section}|{n.At:o}|{n.Text}")]);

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

    private Chats Now(IReadOnlySet<string> read) => new(_desks, _owners, _pictures, _specialistConversations, _abandoned, read);

    public Conversation? Conversation(string id) => Conversation(id, Now(NoneAsked));

    internal Conversation? Conversation(string id, Chats chats)
    {
        var agent = "Desk";
        var ofSpecialist = false;
        var state = Of(id, chats.Desks);
        IReadOnlyList<ConversationItem> asked = [];
        string? ofWhom = null;
        RepositoryPlan? owned = null;
        if (state is null && PlanOf(id) is { Plan: { Unapproved: false } plan } found)
        {
            owned = found;
            agent = "Owner";
            ofWhom = plan.Address.ToString();
            state = chats.Owners.GetValueOrDefault(id, ConversationState.Initial);
            asked =
            [
                .. plan.Choices.Select(choice => Asking(choice, plan.Address, $"Choice {choice.Choice.Step} of {plan.Address}")),
                .. (plan.Landing?.Choices ?? []).Select(choice => Asking(choice, plan.Address, $"Gate {plan.Landing!.Gate} of {plan.Address}", plan.Landing.QuotedAt)),
                .. plan.EndedChoices.Select(choice => Asking(choice, plan.Address,
                    choice.Gate is { } gate ? $"Gate {gate} of {plan.Address}" : $"Choice {choice.Choice.Step} of {plan.Address}", choice.QuotedAt)),
            ];
        }

        if (state is null && SpecialistOf(id, chats.Pictures) is { } specialist)
        {
            agent = specialist.Picture.Name;
            ofWhom = agent;
            ofSpecialist = true;
            state = chats.Specialists.GetValueOrDefault(id, ConversationState.Initial);
        }

        if (state is null)
        {
            return TaskOf(id) is { Questions.Count: > 0 } task ? new Conversation(QuestionWidgets.Of(task)) : null;
        }

        var forked = Forked(id, state);
        var abandoned = chats.Abandoned.Contains(id) || SpecialistOf(id, chats.Pictures)?.Picture.Abandoned == true;
        // A Desk's state is already what may be shown; an owner's and a Specialist's are whole, and a note may not be.
        var of = owned?.Repository ?? SpecialistOf(id, chats.Pictures)?.Repository;
        var handed = of is null ? state : Visible(of, state);
        var questions = state.Lines.Where(l => l.About is not null).ToDictionary(l => l.Seq);
        string? RowOf(long seq) => state.TurnOf(seq) is { } turn && state.RowOf(turn) is { } row ? $"m{row.Seq}" : null;
        string Unrowed(string how) => $"{how} by {ofWhom ?? "the Desk"}";
        var items = state.Lines
            .Select(line => (line.Seq, Item: new ConversationItem($"m{line.Seq}",
                Message(line, agent) with { Sources = SourcesOf(line, questions), Evidence = EvidenceOf(line), ActOutcome = ActOutcomeOf(state, line), Prompt = PromptOf(state, line) })))
            .Concat(state.Proposals.Select(p => (p.Asked.Seq, Item: new ConversationItem(p.Asked.Id, Widget: Linked(Widget(p, agent), id, chats) with { Forks = forked.GetValueOrDefault(p.Asked.Id) })
                { Row = RowOf(p.Asked.Seq), Belongs = RowOf(p.Asked.Seq) is null ? Unrowed("Proposed") : null })))
            .Concat(state.Forks.Select(f => (f.Put.Seq, Item: new ConversationItem(f.Put.Id, Widget: QuestionWidgets.Of(f, agent, _holding.GetValueOrDefault(id)?.GetValueOrDefault(f.Put.Id)))
                { Row = RowOf(f.Put.Seq), Belongs = RowOf(f.Put.Seq) is null ? Unrowed("Asked") : null })))
            .Concat(HandoverItems(handed, agent, abandoned))
            .OrderBy(x => x.Seq)
            .Select(x => x.Item)
            .Concat(asked)
            .Concat(owned is null ? [] : ChangeWidgets.Items(owned.Repository, owned.Plan, RowOf))
            .Concat(agent == "Desk" && _tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == id) is { } desk
                ? EscalationWidgets.Items(desk.Key, _tasks.Plans, _escalations, _time.GetUtcNow(), state,
                    task => _tasks.Tasks.FirstOrDefault(t => t.Repository == desk.Key && t.TaskId == task)?.Reference ?? task)
                    .Concat(OfferWidgets.Items(desk.Key, _tasks.Plans, state))
                : [])
            .ToList();
        if (agent == "Desk" && _tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == id) is { } told
            && chats.Pictures.TryGetValue(told.Key, out var reading))
        {
            // Each stands before the first message later than it, so that rows are joined only where no message lies between.
            foreach (var passed in PassedToDesk(told.Key, reading, state, !chats.Abandoned.Contains(id)).OrderBy(item => item.Widget!.At))
            {
                var later = items.FindIndex(item => item.Message?.At > passed.Widget!.At);
                items.Insert(later < 0 ? items.Count : later, passed);
            }
        }

        return new Conversation(items)
        {
            Answering = state.OpenTurn is not null,
            Abandoned = state.OpenTurn is not null && abandoned,
            Problem = state.OpenTurn is null && state.LastProblem is { } problem ? (ofSpecialist ? SpecialistTurnLine.Reason(problem) : problem) : null,
            Unanswered = Stale(state, _time.GetUtcNow()),
            ContextTokens = state.ContextTokens > 0 ? state.ContextTokens : null,
            TurnSince = state.OpenSince,
            Drafts = agent == "Desk" && _tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == id) is { } owner ? DraftsOf(owner.Key, state, RowOf) : [],
            HandoverRefused = HandoverRefusal(id, state, owned, chats),
        };
    }

    /// <summary>
    /// Each hand-over as an item of the conversation, with the number that places it. The open request has the id its
    /// record will have, so that its line stays the same line when it ends.
    /// </summary>
    private static IEnumerable<(long Seq, ConversationItem Item)> HandoverItems(ConversationState state, string agent, bool abandoned)
    {
        static (long, ConversationItem) Line(long seq, HandoverWidget widget) => (seq, new ConversationItem($"handover-{seq}", Widget: widget));

        foreach (var record in state.Handovers)
        {
            yield return Line(record.Seq, new HandoverWidget(agent, record.At, record.Ended ? HandoverState.Done : HandoverState.Failed)
            {
                Note = record.Note,
                Reason = record.Reason,
            });
        }

        if (state.HandoverRequest is { } request)
        {
            var underWay = !abandoned && state.OpenTurn is { } turn && request.Turn == turn;
            yield return Line(request.Seq, new HandoverWidget(agent, request.At, underWay ? HandoverState.UnderWay : HandoverState.Waiting));
        }
    }

    /// <summary>
    /// Why `/handover` cannot act on an agent, judged from what the feed has already read; null where it can. The move
    /// judges again when asked, and also knows the models, the provider and what is spent.
    /// </summary>
    private string? HandoverRefusal(string id, ConversationState state, RepositoryPlan? owned, Chats chats)
    {
        var now = _time.GetUtcNow();
        string? Paused(string repository, PauseSubject subject) => PauseHold.Of(PauseHolds.Of(subject,
            node => _tasks.Repositories.FirstOrDefault(r => r.Key == repository)?.Paused?.Contains(node) == true))?.Why;

        // A turn whose process has gone is no turn under way, and the next one closes it.
        if (state.OpenTurn is not null && !(chats.Abandoned.Contains(id) || SpecialistOf(id, chats.Pictures)?.Picture.Abandoned == true))
        {
            return HandoverMoves.Answering;
        }

        var refused = (string?)null;
        if (owned is { } of)
        {
            refused = of.Plan.Declined || of.Plan.Landed
                ? $"Plan {of.Plan.Address} has ended, and has no owner."
                : Paused(of.Repository, PauseSubject.Owner(of.Plan.Address.ToString()));
        }
        else if (SpecialistOf(id, chats.Pictures) is var (repository, picture))
        {
            refused = picture.Phase is not (SpecialistPhase.Active or SpecialistPhase.Paused)
                ? $"Nothing may run on the Specialist {picture.Name} on this machine."
                : SpecialistRoom.HeldBack(picture.Name, picture.Phase == SpecialistPhase.Paused, state, retry: false,
                    () => Paused(repository, PauseSubject.Specialist(picture.Name)), now);
        }
        else if (_tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == id) is { } desk)
        {
            refused = Paused(desk.Key, PauseSubject.Desk);
        }

        return refused ?? HandoverMoves.Unready(state, state.SessionId, now);
    }

    /// <summary>
    /// The Desk's drafts as the page draws them. A draft whose subject is no longer the one that waits has ended on the page, whoever moved
    /// the subject on, the toolbar included. The state read is the checkout's own, so another checkout's draft is none.
    /// </summary>
    private IReadOnlyList<DraftItem> DraftsOf(string repository, ConversationState state, Func<long, string?> rowOf) => [.. state.Drafts.Select(d => new DraftItem(
        d.Made.Id, repository, d.Made.Checkout, d.Made.Act, d.Made.Target, d.Made.Text, d.Made.At,
        d.Sent is not null ? DraftState.Sent
            : d.Dismissed ? DraftState.Dismissed
            : d.Withdrawn ? DraftState.Withdrawn
            : d.Replaced ? DraftState.Replaced
            : !SubjectWaits(repository, d.Made) ? DraftState.Moved
            : d.Claim is not null ? DraftState.Sending
            : DraftState.Open)
    {
        Row = rowOf(d.Made.Seq),
        Belongs = rowOf(d.Made.Seq) is null ? $"Draft for {d.Made.Target}" : null,
        BySalon = d.Withdrawal?.By == DraftWithdrawn.Salon,
        Why = d.Withdrawal?.Reason is { Length: > 0 } why ? why : null,
    })];

    /// <summary>
    /// Whether what the draft was written for is still what waits, by <see cref="DraftSubjects"/> asked of what the page
    /// shows. A task or plan the page does not have says nothing of a message's problem, and ends any other draft on the page.
    /// </summary>
    private bool SubjectWaits(string repository, DraftMade made)
    {
        PlanView? Plan() => _tasks.Plans.FirstOrDefault(p => p.Repository == repository && p.Plan.Address.ToString() == made.Target)?.Plan;
        var judged = DraftSubjects.Judge(
            made,
            () => _tasks.Tasks.FirstOrDefault(t => t.Repository == repository && (t.TaskId == made.Target || t.Reference == made.Target)) is { } task
                ? new TaskFacts(task.Outcome, task.Finished, task.GivenUp, Merged: false, task.CurrentStep, task.GateRecord, task.EscalationRecord)
                : null,
            () => Plan() is { } plan
                ? new LandingFacts(plan.Landing is { Waits: true, Approved: false } landing ? DraftActs.LandingSubject(landing.Gate, landing.Commit) : null)
                : null,
            // A plan whose escalations the page has not read in full says nothing of the problem.
            problem => Plan() is { EscalationsRead: true } plan ? new ProblemFacts(plan.Escalations.Any(e => e.Key == problem && e.Open)) : null);
        return judged.Standing == SubjectStanding.Waits || judged.Standing == SubjectStanding.Unknown && made.Act == DraftActs.Message;
    }

    /// <summary>The names of the passages' sources, which a record never changes; kept only where the record was read.</summary>
    private readonly ConcurrentDictionary<QuoteReference, string> _sourceNames = new();

    private IReadOnlyList<MessageSource>? SourcesOf(Line line, IReadOnlyDictionary<long, Line> questions)
    {
        IReadOnlyList<long>? asked = line.About is null ? line.Answers : [line.Seq];
        var sources = asked?.Where(questions.ContainsKey).Select(seq =>
        {
            var (question, about) = (questions[seq], questions[seq].About!);
            if (!_sourceNames.TryGetValue(about, out var name) && _tasks.Sources.SourceOf(about) is { } read)
            {
                _sourceNames[about] = name = read;
            }

            return new MessageSource(seq, question.Text, name, about.Plan, about.Gate);
        }).ToList();
        return sources is { Count: > 0 } ? sources : null;
    }

    public QuoteResolution? Source(string conversationId, long question)
    {
        // The whole conversation, so that a page left open from before is told why its source is refused.
        var repository = _tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == conversationId);
        return repository is not null && _desks.GetValueOrDefault(repository.Key)?.Lines.FirstOrDefault(l => l.Seq == question)?.About is { } about
            && about.Repository == repository.Key
                ? _tasks.Sources.ForReading(about)
                : null;
    }

    /// <summary>The step and attempt of the starts linked, which a record never changes; kept only where the record was read.</summary>
    private readonly ConcurrentDictionary<RecordReference, StepStarted> _starts = new();

    private IReadOnlyList<MessageEvidence>? EvidenceOf(Line line) => line.Evidence?.Select((reference, link) =>
    {
        if (!_starts.TryGetValue(reference, out var start) && _tasks.Records.OfTask<StepStarted>(reference).Record is { } read)
        {
            _starts[reference] = start = read;
        }

        var task = _tasks.Tasks.FirstOrDefault(t => t.Repository == reference.Repository && t.TaskId == reference.Holder)?.Reference ?? reference.Holder;
        return new MessageEvidence(line.Seq, link, task, start?.StepId, start?.Attempt, reference.Record);
    }).ToList();

    private static MessageActOutcome? ActOutcomeOf(ConversationState state, Line line) =>
        state.ActOutcomes.Find(o => o.Reply == line.Seq && o.Outcome is ActOutcomeKind.Confirmed or ActOutcomeKind.Unanswered) is { Outcome: { } outcome } settled
            ? new MessageActOutcome(outcome, settled.Line)
            : null;

    public QuoteEvidence? Origins(QuoteReference about) => _tasks.Evidence.Read(about);

    public StartEvidence? Evidence(string conversationId, long message, int link)
    {
        // The whole conversation, so that a page left open from before is told why its evidence is refused.
        var repository = _tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == conversationId);
        return repository is not null && _desks.GetValueOrDefault(repository.Key)?.Lines.FirstOrDefault(l => l.Seq == message)?.Evidence is { } links
            && link >= 0 && link < links.Count && links[link].Repository == repository.Key
                ? _tasks.Evidence.Read(links[link])
                : null;
    }

    /// <summary>
    /// A conversation as the page may show it: without what may repeat a passage quoted to another checkout than the
    /// one that holds the repository's key, or to any where that cannot be told.
    /// </summary>
    private ConversationState Visible(string repository, ConversationState state) =>
        // While the list cannot be read, the repositories are those it last gave, and who holds a key is not known.
        state.ToldTo(_tasks.Problem is null ? _tasks.Repositories.FirstOrDefault(r => r.Key == repository)?.Checkout : null);

    private (string Repository, SpecialistPicture Picture)? SpecialistOf(string nodeId) => SpecialistOf(nodeId, _pictures);

    private static (string Repository, SpecialistPicture Picture)? SpecialistOf(string nodeId, IReadOnlyDictionary<string, SpecialistReading> pictures)
    {
        foreach (var (key, reading) in pictures)
        {
            if (reading.Pictures.FirstOrDefault(p => WorldView.SpecialistNodeId(key, p.Name) == nodeId) is { } picture)
            {
                return (key, picture);
            }
        }

        return null;
    }

    private volatile IReadOnlyDictionary<string, ConversationState> _specialistConversations = new Dictionary<string, ConversationState>();

    /// <summary>Reads the conversation of every Specialist shown, as <see cref="Refresh"/> reads a Desk's. Returns whether any had more in it.</summary>
    private bool RefreshSpecialistConversations(List<string> unread)
    {
        var before = _specialistConversations;
        var states = new Dictionary<string, ConversationState>(StringComparer.Ordinal);
        var changed = false;
        foreach (var (repository, reading) in _pictures)
        {
            foreach (var picture in reading.Pictures)
            {
                var id = WorldView.SpecialistNodeId(repository, picture.Name);
                var state = before.GetValueOrDefault(id, ConversationState.Initial);
                try
                {
                    var folder = SpecialistRoom.Folder(_dataFolder, repository, picture.Name);
                    if (Directory.Exists(folder))
                    {
                        state = ConversationHost.Read(folder);
                    }
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
                {
                    _logger.LogWarning(e, "The conversation of {Specialist} of {Repository} could not be read.", picture.Name, repository);
                    unread.Add(TalkOf(id));
                }

                states[id] = state;
                changed |= !before.TryGetValue(id, out var was) || was.LastSeq != state.LastSeq || (was.OpenTurn is null) != (state.OpenTurn is null);
            }
        }

        changed |= before.Count != states.Count;
        if (changed)
        {
            _specialistConversations = states;
        }

        return changed;
    }

    /// <summary>What the Specialists of a repository passed to its Desk, each as the Desk's conversation shows it.</summary>
    private IEnumerable<ConversationItem> PassedToDesk(string repository, SpecialistReading reading, ConversationState desk, bool held) =>
        reading.Pictures.SelectMany(picture => picture.Questions.Select(question => new ConversationItem(
            $"passed/{picture.Name.ToLowerInvariant()}/{question.Key}",
            Widget: Passed(repository, picture.Name, question, desk, held))
        { Belongs = $"Passed up by {picture.Name}" }));

    /// <summary>
    /// How a passed matter stands: as <see cref="Escalations.Standing"/> has it for the key the Desk is told of it
    /// under. One of a task or a plan that no longer waits, and that the Desk did not answer and has no turn coming for,
    /// has ended.
    /// </summary>
    /// <param name="desk">The Desk's conversation as the page is shown it, so that no button leads to a message it is not.</param>
    private PassedWidget Passed(string repository, string specialist, SpecialistQuestion question, ConversationState desk, bool held)
    {
        var matter = PassedMatter.Gap;
        var key = Escalations.GapDeskKey(specialist.ToLowerInvariant(), question.Key);
        var waits = true;
        if (!question.Key.StartsWith(Escalations.GapKeys, StringComparison.Ordinal))
        {
            // A task of no plan is passed up under the Desk's own key; a plan's task under its key alone, which names no plan.
            matter = question.Key.StartsWith(Escalations.SpecialistKeys, StringComparison.Ordinal) ? PassedMatter.Task : PassedMatter.Plan;
            var bare = matter == PassedMatter.Task ? question.Key[Escalations.SpecialistKeys.Length..] : question.Key;
            // An archived task still has its plan, which the key is made of, but no longer waits.
            var task = bare.Split(':') is [_, var taskId, ..] ? _tasks.Find(repository, taskId) : null;
            key = matter == PassedMatter.Plan && task?.Plan is { } plan && Addresses.Parse(plan) is { } address
                ? Escalations.DeskKey(address, bare)
                : question.Key;
            waits = task is not null && _tasks.Tasks.Any(t => t.Repository == repository && t.TaskId == task.TaskId)
                && Owner.Escalated(task) && Owner.TaskKey(task) == bare;
        }

        var standing = Escalations.Standing(desk, key, held);
        var state = standing.State switch
        {
            MatterState.Answered => PassedState.Answered,
            MatterState.BeingAnswered => PassedState.BeingAnswered,
            _ when !waits && (standing.State == MatterState.NotAnswered || !desk.Told.ContainsKey(key)) => PassedState.Ended,
            MatterState.NotAnswered => PassedState.NotAnswered,
            _ => PassedState.Waiting,
        };
        return new PassedWidget(specialist, question.At, question.Title, question.Line, state, matter)
        {
            Reason = state == PassedState.NotAnswered ? standing.Reason : null,
            Reply = standing.Turn is { } turn && desk.RowOf(turn) is { } row ? $"m{row.Seq}" : null,
        };
    }

    private TaskView? TaskOf(string nodeId) =>
        _tasks.Tasks.FirstOrDefault(t => WorldView.TaskNodeId(t.Repository, t.TaskId) == nodeId);

    /// <summary>
    /// A plan's choice as the owner's conversation holds it, its id the choice's address. One that can no longer be
    /// answered and has no answer is ended, as a withdrawn question is.
    /// </summary>
    private static ConversationItem Asking(PlanChoiceView choice, Core.Address plan, string belongs, DateTimeOffset? gateAt = null)
    {
        var widget = QuestionWidgets.Of(choice, plan, gateAt);
        return new ConversationItem(widget.From, Widget: choice is { MayAnswer: false, Answer: null } ? widget with { State = ChooseState.Withdrawn } : widget) { Belongs = belongs };
    }

    /// <summary>What prompted an agent's message, in a few words, from the cause and subject its turn began with. Null for the person's words and for a turn begun with neither.</summary>
    private string? PromptOf(ConversationState state, Line line)
    {
        if (line.From != ConversationState.Agent || line.Turn is not { } turn)
        {
            return null;
        }

        var (cause, subject) = state.StartOf(turn);
        if (subject is not null)
        {
            subject = _tasks.Tasks.FirstOrDefault(t => t.TaskId == subject)?.Reference ?? subject;
        }

        return cause switch
        {
            ActCauses.Escalation when subject is not null => $"Escalated by {subject}",
            ActCauses.Gate when subject is not null => $"Waiting at a gate of {subject}",
            ActCauses.Specialist => subject is null ? "Passed up by a Specialist" : $"Passed up about {subject}",
            _ => subject is null ? null : $"About {subject}",
        };
    }

    /// <summary>The conversation of a repository's Desk as last read, or null when it has none.</summary>
    public ConversationState? State(string repository) => _desks.GetValueOrDefault(repository);

    public IReadOnlyList<ShownRecommendation> Recommendations(string repository, string target) =>
        ShownRecommendations.Of(
            target,
            _tasks.Problem is null ? _tasks.Repositories.FirstOrDefault(r => r.Key == repository)?.Checkout : null,
            RecommendingLogs(repository),
            _tasks.Tasks.Where(t => t.Repository == repository),
            _tasks.Plans.Where(p => p.Repository == repository).Select(p => p.Plan),
            BranchStands);

    private IEnumerable<(string? Specialist, ConversationState Log)> RecommendingLogs(string repository)
    {
        if (_desks.TryGetValue(repository, out var desk))
        {
            yield return (null, desk);
        }

        foreach (var picture in _pictures.GetValueOrDefault(repository)?.Pictures ?? [])
        {
            if (_specialistConversations.TryGetValue(WorldView.SpecialistNodeId(repository, picture.Name), out var state))
            {
                yield return (picture.Name, state);
            }
        }
    }

    private sealed record BranchSeen(string Head, string Stamp, long At, bool Stands);

    private volatile IReadOnlyDictionary<(string Repository, string Task), BranchSeen> _branches = new Dictionary<(string Repository, string Task), BranchSeen>();

    // A commit made by hand moves neither the task's record nor its gate, so only the branch tells of it.
    private bool BranchStands(TaskView task) =>
        task.TaskBranch is null
        || (_branches.GetValueOrDefault((task.Repository, task.TaskId)) is { Stands: true } seen && seen.Head == task.Head);

    // Reading git for every task at every refresh would be costly: only a task that waits at a gate and has a recommendation is looked at.
    private bool RefreshRecommendedBranches()
    {
        var before = _branches;
        var branches = new Dictionary<(string Repository, string Task), BranchSeen>();
        var moved = false;
        foreach (var repository in _tasks.Repositories.Where(r => !r.Missing))
        {
            var recommended = RecommendingLogs(repository.Key).SelectMany(l => l.Log.Recommendations).Select(r => r.Target).ToHashSet(StringComparer.Ordinal);
            if (recommended.Count == 0)
            {
                continue;
            }

            var stamp = FolderTaskFeed.RefsStamp(repository.Path);
            foreach (var task in _tasks.Tasks.Where(t => t.Repository == repository.Key && t.Outcome == TaskOutcome.AwaitingGate && recommended.Contains(t.Reference)))
            {
                if (task is not { TaskBranch: { } branch, Head: { } head })
                {
                    continue;
                }

                var key = (repository.Key, task.TaskId);
                var was = before.GetValueOrDefault(key);
                if (was is not null && was.Head == head && was.Stamp == stamp && _time.GetElapsedTime(was.At) < HeadLook)
                {
                    branches[key] = was;
                    continue;
                }

                var stands = _tasks.BranchTip(repository.Path, branch) == head;
                branches[key] = new(head, stamp, _time.GetTimestamp(), stands);
                moved |= was is null || was.Head != head || was.Stands != stands;
            }
        }

        _branches = branches;
        return moved;
    }

    /// <summary>
    /// Reads every listed repository's conversation again, and every plan's owner's and note, and each repository's
    /// history where its head moved. Returns whether any conversation had more in it, any note differed or any head moved.
    /// </summary>
    public bool Refresh()
    {
        List<string> unread = [];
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
                unread.Add(TalkOf(WorldView.DeskNodeId(repository.Key)));
            }

            desks[repository.Key] = state;
            changed |= !before.TryGetValue(repository.Key, out var was) || was.LastSeq != state.LastSeq;

            // Going unanswered is a change the log does not show: it is told once, when it comes about.
            var stale = Stale(Visible(repository.Key, state), _time.GetUtcNow());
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

        bool ownersChanged, headsMoved, specialistsMoved, modelsMoved, boardsMoved, holdingMoved, branchesMoved;
        // Closed before the listeners are told.
        using (TaskListing.Open())
        {
            holdingMoved = RefreshHolding();
            ownersChanged = RefreshOwners(unread) | RefreshAbandoned();
            headsMoved = RefreshHistories();
            specialistsMoved = RefreshSpecialists();
            specialistsMoved |= RefreshSpecialistConversations(unread);
            branchesMoved = RefreshRecommendedBranches();
            modelsMoved = RefreshModels();
            boardsMoved = RefreshBoards();
        }

        var sourcesMoved = RefreshSources(desks.Keys.Select(WorldView.DeskNodeId).Concat(_owners.Keys).Concat(_specialistConversations.Keys)
            .Select(TalkOf).Except(unread, StringComparer.Ordinal));
        var moved = changed || notesChanged || ownersChanged || headsMoved || specialistsMoved || branchesMoved || modelsMoved || boardsMoved || sourcesMoved || holdingMoved;
        if (moved)
        {
            Raise();
        }

        return moved;
    }

    /// <summary>Reads the note of every plan shown, and the conversation of the owner of every plan that goes on.</summary>
    private bool RefreshOwners(List<string> unread)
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
            if (!OpenTurns.Owned(plan))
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
                unread.Add(TalkOf(id));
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

    /// <summary>A process that dies writes nothing, so each open turn is asked after at every reading.</summary>
    private bool RefreshAbandoned()
    {
        var abandoned = _desks
            .Where(d => ConversationHost.Abandoned(DeskRoom.Folder(_dataFolder, d.Key), d.Value))
            .Select(d => WorldView.DeskNodeId(d.Key))
            .ToHashSet(StringComparer.Ordinal);
        foreach (var (repository, plan) in _tasks.Plans)
        {
            var id = WorldView.PlanNodeId(repository, plan.Address);
            if (_owners.TryGetValue(id, out var state) && ConversationHost.Abandoned(OwnerRoom.Folder(_dataFolder, repository, plan.Address), state))
            {
                abandoned.Add(id);
            }
        }

        if (abandoned.SetEquals(_abandoned))
        {
            return false;
        }

        _abandoned = abandoned;
        return true;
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

        _ = TaskListing.Apart(() => Task.Run(async () =>
        {
            try
            {
                await _wake(repository);
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "The Desk of {Repository} could not be given a turn on an escalation.", repository);
            }
        }));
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

    private ConversationState? Of(string nodeId, IReadOnlyDictionary<string, ConversationState> desks)
    {
        if (_tasks.Repositories.FirstOrDefault(r => WorldView.DeskNodeId(r.Key) == nodeId) is not { Missing: false } repository)
        {
            return null;
        }

        var whole = desks.GetValueOrDefault(repository.Key, ConversationState.Initial);
        var shown = Visible(repository.Key, whole);
        // Where only what is not shown was waiting, a turn's failure is of nothing the person can see.
        return whole.Asked && !shown.Asked ? shown with { LastProblem = null } : shown;
    }

    /// <summary>A Desk whose repository is there may be talked to; it runs while it takes a turn. It and a plan's owner wait on the human by <see cref="WaitRule"/>.</summary>
    private static bool Asks(IReadOnlyDictionary<string, ConversationState> conversations, string key, IReadOnlyCollection<string> stuck) =>
        conversations.GetValueOrDefault(key) is { } conversation && WaitRule.OpenItems(conversation, stuck) > 0;

    private WorldNode Shown(WorldNode node, IReadOnlyDictionary<string, ConversationState> desks, IReadOnlyDictionary<string, ConversationState> owners,
        IReadOnlySet<string> abandoned, IReadOnlyDictionary<string, IReadOnlyDictionary<string, ForkHolding>> holding)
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
            var talked = node with { MayBeTalkedTo = true };
            return Asks(owners, node.Id, []) ? WaitRule.Asking(talked) : talked;
        }

        if (node is not { Kind: NodeKind.Desk, Repository: { } key, State: not NodeState.Failed })
        {
            return node;
        }

        var desk = node with
        {
            MayBeTalkedTo = true,
            State = desks.GetValueOrDefault(key)?.OpenTurn is null
                ? node.PausedBy is null ? NodeState.Waiting : NodeState.Paused
                : node.PausedBy is null ? NodeState.Running
                : abandoned.Contains(node.Id) ? NodeState.Paused : NodeState.Pausing,
        };
        return Asks(desks, key, Stuck(holding, node.Id)) ? WaitRule.Asking(desk) : desk;
    }

    /// <summary>By node, each answered fork that still holds work, by the fork's id: what the counts and the forks as drawn both go by.</summary>
    private volatile IReadOnlyDictionary<string, IReadOnlyDictionary<string, ForkHolding>> _holding = new Dictionary<string, IReadOnlyDictionary<string, ForkHolding>>();

    private readonly Dictionary<string, (string Stamp, long At)> _lookedForHolds = new(StringComparer.Ordinal);

    private static IReadOnlyCollection<string> Stuck(IReadOnlyDictionary<string, IReadOnlyDictionary<string, ForkHolding>> holding, string nodeId) =>
        holding.GetValueOrDefault(nodeId) is { } forks ? [.. forks.Where(f => f.Value.Stuck).Select(f => f.Key)] : [];

    // Why no turn is coming moves with no conversation, as when a Specialist is activated, so it is looked at again after a while.
    private bool RefreshHolding()
    {
        var before = _holding;
        var holding = new Dictionary<string, IReadOnlyDictionary<string, ForkHolding>>(StringComparer.Ordinal);
        foreach (var repository in _tasks.Repositories.Where(r => !r.Missing))
        {
            var holds = _tasks.Holds(_dataFolder, repository.Key, repository.Path);
            var stamp = holds.Stamp();
            var desk = WorldView.DeskNodeId(repository.Key);
            if (_lookedForHolds.TryGetValue(repository.Key, out var kept) && kept.Stamp == stamp && _time.GetElapsedTime(kept.At) < SpecialistLook)
            {
                foreach (var (node, forks) in before.Where(h => h.Key == desk || h.Key.StartsWith($"{repository.Key}/@specialist/", StringComparison.Ordinal)))
                {
                    holding[node] = forks;
                }

                continue;
            }

            foreach (var node in holds.Answered().GroupBy(h => h.Specialist is { } name ? WorldView.SpecialistNodeId(repository.Key, name) : desk))
            {
                holding[node.Key] = node.ToDictionary(h => h.Fork.Put.Id, h => new ForkHolding(ForkHoldWords.Still(h), h.Stuck));
            }

            _lookedForHolds[repository.Key] = (stamp, _time.GetTimestamp());
        }

        if (before.Count == holding.Count
            && holding.All(node => before.TryGetValue(node.Key, out var was) && was.Count == node.Value.Count && !was.Except(node.Value).Any()))
        {
            return false;
        }

        _holding = holding;
        return true;
    }

    /// <summary>What each conversation's proposals were last found held by, and when.</summary>
    private readonly ConcurrentDictionary<string, (ConversationState State, string Stamp, long At, IReadOnlyDictionary<string, IReadOnlyList<ForkWait>> Holds)> _forked = new();

    // The forks that hold each proposal that could still start, by its id. Why no turn is coming moves with no
    // conversation, so it is looked at again after a while.
    private IReadOnlyDictionary<string, IReadOnlyList<ForkWait>> Forked(string id, ConversationState state)
    {
        var pending = state.Proposals.Where(p => p is { Decided: null, Withdrawn: false } || p.Waiting).Select(p => p.Asked.Id).ToList();
        var repository = pending.Count == 0 ? null : _tasks.Repositories.FirstOrDefault(r => id.StartsWith($"{r.Key}/", StringComparison.Ordinal));
        if (repository is null)
        {
            return new Dictionary<string, IReadOnlyList<ForkWait>>();
        }

        var holds = _tasks.Holds(_dataFolder, repository.Key, repository.Path);
        var stamp = holds.Stamp();
        if (_forked.TryGetValue(id, out var kept) && ReferenceEquals(kept.State, state) && kept.Stamp == stamp && _time.GetElapsedTime(kept.At) < SpecialistLook)
        {
            return kept.Holds;
        }

        var look = holds.Look(stalls: true);
        var found = pending.Distinct().ToDictionary(proposal => proposal, proposal => ForkHoldWords.Waits(repository.Key, look.On(proposal)));
        _forked[id] = (state, stamp, _time.GetTimestamp(), found);
        return found;
    }

    private static ProposalWidget Widget(Proposal proposal, string agent) => new(
        agent,
        proposal.Asked.At,
        proposal.Asked.Name,
        proposal.Decided?.Description ?? proposal.Asked.Description,
        proposal.Asked.Workflow,
        proposal.Asked.Budget,
        proposal.Asked.Where,
        proposal.Asked.Why,
        proposal.Decided switch
        {
            null when proposal.Withdrawn => ProposalState.Withdrawn,
            null => ProposalState.Open,
            { Approved: true, Waiting: true, TaskId: null } when proposal.Dropped => ProposalState.Dropped,
            { Approved: true, Waiting: true, TaskId: null } => proposal.Held ? ProposalState.Held : ProposalState.Waiting,
            { Approved: true } => ProposalState.Approved,
            _ => ProposalState.Declined,
        },
        proposal.Decided?.TaskId,
        proposal.Decided?.Note ?? "",
        proposal.Asked.Assembled,
        proposal.Asked.Named,
        proposal.Asked.Builds,
        proposal.Asked.Rewrites,
        Addresses.Parse(proposal.Asked.Id) is { Kind: Addresses.Proposal } ? proposal.Asked.Id : null,
        proposal.Waiting || proposal.Dropped ? proposal.Asked.After : null,
        proposal.Waiting ? proposal.HeldFor?.Why : null,
        proposal.Asked.Mends?.Step);

    /// <summary>The widget with what its links need, for a proposal of the conversation with the node id given.</summary>
    private ProposalWidget Linked(ProposalWidget widget, string id, Chats chats)
    {
        if (_tasks.Repositories.FirstOrDefault(r => id.StartsWith($"{r.Key}/", StringComparison.Ordinal)) is not { Key: var repository })
        {
            return widget;
        }

        var task = widget.TaskId is { } started ? _tasks.Find(repository, started) : null;
        return widget with
        {
            Repository = repository,
            TaskAddress = task?.Address,
            Plan = task?.WritesPlan,
            Opens = widget.Waits is { Count: > 0 } waits ? [.. waits.Select(address => Opening(repository, address, chats)).OfType<AwaitedOpens>()] : null,
        };
    }

    /// <summary>
    /// What opens an awaited task's or proposal's address: the task, or the proposal in its agent's conversation while
    /// none has started. Null for an address salon has no record of.
    /// </summary>
    private AwaitedOpens? Opening(string repository, string address, Chats chats)
    {
        switch (Addresses.Parse(address)?.Kind)
        {
            case Addresses.Task:
                return _tasks.Tasks.Concat(_tasks.Archived).FirstOrDefault(t => t.Repository == repository && t.Address == address) is { } task
                    ? new AwaitedOpens(address, task.TaskId)
                    : null;

            case Addresses.Proposal:
                foreach (var (agent, state) in ConversationsOf(repository, chats))
                {
                    if (state.Proposals.FirstOrDefault(p => p.Asked.Id == address) is { } proposal)
                    {
                        return proposal.Decided?.TaskId is { } taskId
                            ? new AwaitedOpens(address, taskId)
                            : new AwaitedOpens(address, Agent: agent, Item: address);
                    }
                }

                return null;

            default:
                return null;
        }
    }

    /// <summary>The conversations of one repository's Desk, plan owners and Specialists, each by the id of its agent's node.</summary>
    private static IEnumerable<(string Agent, ConversationState State)> ConversationsOf(string repository, Chats chats) =>
        chats.Desks.Where(d => d.Key == repository).Select(d => (Agent: WorldView.DeskNodeId(repository), State: d.Value))
            .Concat(chats.Owners.Concat(chats.Specialists)
                .Where(c => c.Key.StartsWith($"{repository}/", StringComparison.Ordinal))
                .Select(c => (Agent: c.Key, State: c.Value)));

    public (string Agent, string Item)? Opens(string repository, string address)
    {
        foreach (var (agent, state) in ConversationsOf(repository, Now(NoneAsked)))
        {
            if (state.Proposals.Any(p => p.Asked.Id == address) || state.Forks.Any(f => f.Put.Id == address) || state.Drafts.Any(d => d.Made.Id == address))
            {
                return (agent, address);
            }

            if (state.Forks.FirstOrDefault(f => f.Put.Options.Any(o => o.Draft?.Id == address)) is { } carried)
            {
                return (agent, carried.Put.Id);
            }
        }

        return null;
    }

    /// <summary>The line as the page draws it: by who worded it, and where the line does not say, by whom it is from.</summary>
    private static WorldMessage Message(Line line, string agent)
    {
        var (from, voice) = (line.WordedBy, line.From) switch
        {
            (ConversationState.Salon, _) or (null, ConversationState.Salon) => ("salon", MessageVoice.Salon),
            ({ } another, _) => (another, MessageVoice.OtherAgent),
            (null, ConversationState.Human) => ("you", MessageVoice.Chat),
            _ => (agent, MessageVoice.Chat),
        };
        return new WorldMessage(from, line.Text, line.At, voice == MessageVoice.Chat && line.From == ConversationState.Human, line.Report) { Voice = voice };
    }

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
