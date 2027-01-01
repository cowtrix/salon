using System.Globalization;
using System.Text;
using Salon.Core;
using Salon.UI;

namespace Salon.Mock;

/// <summary>
/// A made-up world: everything a page reads and everything it may ask for, with nothing behind it. It changes
/// only when a command is sent or when <see cref="Advance"/> is given a later time; it reads no clock itself.
/// </summary>
public sealed partial class MockWorld : ITaskFeed, IWorldFeed, ITaskCommands, IPlanMoves, IFolders, IUnchangedPassFeed, IFrictionFeed, IUsageFeed, ISearchFiguresFeed, ISpecialistCommands
{
    public Task<CommandOutcome> ApproveChangeAsync(string repository, Address plan, int number) =>
        DecideChange(repository, plan, number, ChangeOutcomeKind.Approved, "");

    public Task<CommandOutcome> RejectChangeAsync(string repository, Address plan, int number, string reason) =>
        DecideChange(repository, plan, number, ChangeOutcomeKind.Declined, reason);

    private Task<CommandOutcome> DecideChange(string repository, Address plan, int number, ChangeOutcomeKind outcome, string reason) => Do(() =>
    {
        var at = _plans.FindIndex(p => p.Repository == repository && p.Plan.Address == plan);
        if (at < 0)
        {
            return CannotDo();
        }

        var view = _plans[at].Plan;
        if (view.Change is not { } change || change.Number != number)
        {
            return NotDone($"Change {number} of {plan} is not waiting to be decided.");
        }

        if (outcome == ChangeOutcomeKind.Approved && change.Refusals.Count > 0)
        {
            return NotDone(change.Refusals[0]);
        }

        _plans[at] = _plans[at] with
        {
            Plan = view with { Change = null, PastChanges = [.. view.PastChanges, new PastChange(number, change.Put, change.Ask, outcome, Now) { Reason = reason }] },
        };
        var verdict = outcome == ChangeOutcomeKind.Approved ? "Approved" : "Declined";
        return new CommandOutcome(true, $"Change {number} of {plan} is {verdict.ToLowerInvariant()}.") { Plan = new PlanResult(verdict, PlanStanding.Done) };
    });

    private readonly List<UnchangedPass> _passes = [];
    private readonly List<(string Repository, UnreadTask Task)> _unread = [];
    private readonly Dictionary<string, long> _limits = [];
    private readonly Dictionary<string, List<Spent>> _deskSpent = [];

    DateTimeOffset IUsageFeed.Now => Now;

    TimeZoneInfo IUsageFeed.Zone => UsageZone;

    IReadOnlyList<Spent> IUsageFeed.Desk(string repository) => _deskSpent.GetValueOrDefault(repository) ?? [];

    SalonConfig? IUsageFeed.Config(string repository) => _limits.TryGetValue(repository, out var tokens)
        ? MockOutput.Config with { Limit = new LimitConfig { Tokens = tokens } }
        : MockOutput.Config;

    /// <summary>Tavily's made-up figures, null where the world is as a server with no key.</summary>
    public SearchCredits? SearchCredits { get; internal set; }

    SearchFigures ISearchFiguresFeed.Figures => new(SearchCredits, Failed: false);

    void ISearchFiguresFeed.Opened()
    {
    }

    /// <summary>The zone the periods of spending are counted in.</summary>
    internal TimeZoneInfo UsageZone { get; set; } = TimeZoneInfo.Utc;

    /// <summary>A repository has no limit until one is set.</summary>
    internal void Limit(string repository, long tokens) => _limits[repository] = tokens;

    /// <summary>Tokens the repository's Desk used, that long before the scene begins.</summary>
    internal void DeskSpends(string repository, string model, long input, long output, TimeSpan ago)
    {
        if (!_deskSpent.TryGetValue(repository, out var spent))
        {
            _deskSpent[repository] = spent = [];
        }

        spent.Add(new Spent(Start - ago, "fake", model, input, output, 0));
    }

    TimeZoneInfo IFrictionFeed.Zone => TimeZoneInfo.Utc;

    SalonConfig? IFrictionFeed.Config(string repository) => MockOutput.Config;

    FrictionShown? IFrictionFeed.OfRepository(string repository) => FrictionOf(repository, null);

    FrictionShown? IFrictionFeed.OfTask(string repository, string taskId) => FrictionOf(repository, taskId);

    private FrictionShown FrictionOf(string repository, string? taskId)
    {
        lock (_gate)
        {
            return new FrictionShown(
                [.. _tasks.Where(t => t.Repository == repository && (taskId is null || t.TaskId == taskId))
                    .SelectMany(t => t.FrictionItems())
                    .OrderByDescending(shown => shown.Item.At)],
                [.. _unread.Where(u => u.Repository == repository && (taskId is null || u.Task.TaskId == taskId)).Select(u => u.Task)]);
        }
    }

    /// <summary>A task whose log is not read, so that its friction is not known.</summary>
    internal void AddUnread(string repository, string taskId, string why) => _unread.Add((repository, new UnreadTask(taskId, why)));

    public IReadOnlyList<UnchangedPass>? Passes() => _passes;

    /// <summary>A test that failed a check and passed unchanged, that long before the scene begins.</summary>
    internal void AddUnchangedPass(string repository, string check, string test, TimeSpan ago) =>
        _passes.Add(new(repository, check, test, "4f2a9c1d7e3b5a8806c4", Start - ago));

    /// <summary>The moment every scene begins at.</summary>
    public static readonly DateTimeOffset Start = new(2026, 11, 25, 9, 0, 0, TimeSpan.Zero);

    internal const string Home = "/home/you";
    internal const string Projects = "/home/you/projects";

    private static readonly TimeSpan BeatLength = TimeSpan.FromSeconds(2);

    private readonly Lock _gate = new();
    private readonly List<RepositoryView> _repositories = [];
    private readonly List<MockTask> _tasks = [];
    private readonly Dictionary<string, int> _minted = [];
    private readonly List<WorldNode> _extras = [];
    private readonly List<RepositoryPlan> _plans = [];
    private readonly List<(string Repository, FollowUpRecord Record, DateTimeOffset Arrived)> _records = [];
    private readonly Dictionary<string, string> _doing = [];
    private readonly Dictionary<string, IReadOnlyList<CommitHistoryEntry>> _commits = [];
    private readonly Dictionary<string, OwnerNoteView> _ownerNotes = [];
    private readonly Dictionary<string, DeskNotesView> _notes = [];
    private readonly List<WorldLink> _links = [];
    private readonly HashSet<string> _talkable = new(StringComparer.Ordinal);
    private readonly HashSet<(string Repository, string TaskId)> _archived = [];
    private readonly Dictionary<string, List<ConversationItem>> _said = [];
    private readonly List<Timed> _timeline = [];
    private readonly Dictionary<string, (long Context, DateTimeOffset? Since)> _turns = new(StringComparer.Ordinal);
    private readonly SortedSet<string> _folders = new(StringComparer.Ordinal) { "/", "/home", Home, Projects, $"{Home}/documents", $"{Home}/documents/notes", $"{Projects}/orchard", $"{Projects}/scratch" };
    private readonly HashSet<string> _repositoryFolders = new(StringComparer.Ordinal) { $"{Projects}/orchard" };
    private DateTimeOffset? _origin;
    private TimeSpan _elapsed;
    private volatile Shown _shown = new([], [], [], [], [], WorldView.Empty);

    internal MockWorld(string scene, string about, bool proposal)
    {
        Scene = scene;
        About = about;
        Proposal = proposal;
    }

    public event Action? Changed;

    /// <summary>The scene has checks that claim the machine: it reports who holds it and who waits. Otherwise the machine is idle.</summary>
    internal bool ShowsMachine { get; set; }

    /// <summary>The command line each held claim of the machine shows; null for none.</summary>
    internal string? ClaimCommand { get; set; }

    /// <summary>What the first in line lacks, where the scene has a line.</summary>
    internal Lack? LineHeldBy { get; set; }

    /// <summary>A check of a plan's branch waits last in the line.</summary>
    internal bool BranchCheckWaits { get; set; }

    private volatile MachineView _machine = MachineView.Empty;

    /// <summary>The machine's budget as the scene plays it.</summary>
    public MachineView Machine => _machine;

    /// <summary>The scene's own moment: where its events are dated, for reckoning what the page shows as elapsed.</summary>
    public DateTimeOffset Moment => Now;

    public string Scene { get; }

    public string About { get; }

    /// <summary>The scene shows a part of the design that is not built.</summary>
    public bool Proposal { get; }

    /// <summary>The page over this world is the one a paired device is given.</summary>
    public bool Paired { get; internal set; }

    public IReadOnlyList<RepositoryView> Repositories => _shown.Repositories;

    public string? Problem => null;

    public IReadOnlyList<TaskView> Tasks => _shown.Tasks;

    public IReadOnlyList<TaskView> Archived => _shown.Archived;

    public IReadOnlyList<RepositoryPlan> Plans => _shown.Plans;

    public IReadOnlyList<RepositoryFollowUp> FollowUps => _shown.FollowUps;

    /// <summary>A follow-up record of a repository, whose work arrived that long before the scene begins.</summary>
    internal void AddRecord(string repository, FollowUpRecord record, TimeSpan ago) => _records.Add((repository, record, Start - ago));

    public WorldView World => _shown.World;

    public string Notice => Proposal
        ? $"A made-up world: {About}. It shows a part of the design that is still a proposal."
        : $"A made-up world: {About}.";

    private DateTimeOffset Now => Start + _elapsed;

    /// <summary>
    /// Plays every change that is due by <paramref name="now"/>. The first reading is where the scene's own time
    /// begins, and a reading earlier than the last does nothing. The same readings give the same worlds.
    /// </summary>
    public void Advance(DateTimeOffset now)
    {
        var changed = false;
        lock (_gate)
        {
            _origin ??= now;
            var until = now - _origin.Value;
            if (until <= _elapsed)
            {
                return;
            }

            while (_timeline.Where(t => t.At <= until).MinBy(t => t.At) is { } due)
            {
                _elapsed = due.At;
                var keep = due.Do(due.Count++);
                if (keep && due.Every is { } every)
                {
                    due.At += every;
                }
                else
                {
                    _timeline.Remove(due);
                }

                changed = true;
            }

            _elapsed = until;
            if (changed)
            {
                Show();
            }
        }

        if (changed)
        {
            Changed?.Invoke();
        }
    }

    public TaskView? Find(string repository, string taskId) =>
        Tasks.Concat(Archived).FirstOrDefault(t => t.Repository == repository && t.TaskId == taskId);

    public Task<TaskView?> WholeAsync(string repository, string taskId) => Task.FromResult(Find(repository, taskId));

    private readonly Dictionary<(string Repository, string TaskId), string> _changes = [];

    /// <summary>The task's change is this diff, rather than one made up from the files its attempts report.</summary>
    internal void Changes(string repository, string taskId, string diff) => _changes[(repository, taskId)] = diff;

    private readonly Dictionary<(string Repository, string TaskId), (string Path, string Text)> _written = [];

    /// <summary>The plan the task wrote is this document, rather than one made up from the files its attempts report.</summary>
    internal void Writes(string repository, string taskId, string path, string text) => _written[(repository, taskId)] = (path, text);

    public Task<WrittenPlan?> PlanAsync(string repository, string taskId) => Task.FromResult(Written(repository, taskId));

    private WrittenPlan? Written(string repository, string taskId)
    {
        if (Find(repository, taskId) is not { WritesPlan: { } plan, WorkHead: { } commit } task)
        {
            return null;
        }

        if (_written.TryGetValue((repository, taskId), out var written))
        {
            return new WrittenPlan(written.Path, written.Text, commit);
        }

        var path = task.Steps.SelectMany(s => s.Attempts).SelectMany(a => a.Files).FirstOrDefault(file => file.StartsWith($"{Core.Plans.Folder}/{plan}", StringComparison.Ordinal));
        return path is null
            ? null
            : new WrittenPlan(path, $"# {task.Description}\n\nA made-up plan.\n\n## Steps\n\n- [ ] [[a]] **Do it.** The work is done.\n- [ ] [[b]] {{after a; gate}} **It lands.**\n", commit);
    }

    private readonly Dictionary<(string Repository, string TaskId, string Name), FeedbackPicture> _looks = [];

    /// <summary>The picture a made-up <c>look</c> call of the task kept; one recorded and not given here is gone.</summary>
    internal void Keeps(string repository, string taskId, string name, byte[] picture) =>
        _looks[(repository, taskId, name)] = new FeedbackPicture("image/png", picture);

    public Task<FeedbackPicture?> PictureAsync(string repository, string taskId, string name) =>
        Task.FromResult(_looks.GetValueOrDefault((repository, taskId, name)));

    public Task<string?> ChangeAsync(string repository, string taskId) => Task.FromResult(Diff(repository, taskId));

    private readonly Dictionary<(string Repository, Address Plan, string Gate), (IReadOnlyList<LandingTask>? Tasks, string? Diff)> _landings = [];

    /// <summary>The landing at the gate brings these tasks and this diff. Where either is null, it cannot be read.</summary>
    internal void Lands(string repository, Address plan, string gate, IReadOnlyList<LandingTask>? tasks, string? diff) =>
        _landings[(repository, plan, gate)] = (tasks, diff);

    private (IReadOnlyList<LandingTask>? Tasks, string? Diff) Landing(string repository, Address plan, string gate) =>
        _landings.TryGetValue((repository, plan, gate), out var set) ? set : ([], "diff --git a/docs/notes.md b/docs/notes.md\n--- a/docs/notes.md\n+++ b/docs/notes.md\n@@ -1 +1 @@\n-Notes.\n+Notes, landed.\n");

    public Task<IReadOnlyList<LandingTask>?> LandingTasksAsync(string repository, Address plan, PlanLanding landing) =>
        Task.FromResult(Landing(repository, plan, landing.Gate).Tasks);

    public Task<LandingDiff?> LandingDiffAsync(string repository, Address plan, PlanLanding landing) =>
        Task.FromResult(Landing(repository, plan, landing.Gate).Diff is { } diff ? new LandingDiff(ChangeSize.Of(diff), diff) : null);

    public Task<ChangeSize?> ChangeSizeAsync(string repository, string taskId) =>
        Task.FromResult(Diff(repository, taskId) is { } diff ? ChangeSize.Of(diff) : null);

    private string? Diff(string repository, string taskId)
    {
        if (_changes.TryGetValue((repository, taskId), out var written))
        {
            return written;
        }

        var files = Find(repository, taskId)?.Steps.SelectMany(s => s.Attempts).SelectMany(a => a.Files).Distinct().ToList() ?? [];
        if (files.Count == 0)
        {
            return null;
        }

        var diff = new StringBuilder();
        foreach (var file in files)
        {
            diff.Append(CultureInfo.InvariantCulture, $"diff --git a/{file} b/{file}\n--- a/{file}\n+++ b/{file}\n@@ -1,2 +1,3 @@\n namespace Made.Up;\n-// before\n+// after\n+// a made-up change to {file}\n");
        }

        return diff.ToString();
    }

    public Task<string?> RecordAsync(string repository, string taskId, string fileName) => Task.FromResult(Find(repository, taskId) switch
    {
        { SummaryRecorded: true } task when fileName == ITaskFeed.Summary =>
            $"---\ntask: {task.TaskId}\n---\n\n# Summary\n\nA made-up summary of \"{task.Description}\".\n\n## Friction\n\nNone: nothing happened.\n",
        { OutcomeRecorded: true } task when fileName == ITaskFeed.Outcome =>
            $"# Outcome\n\n{task.Outcome}: a made-up outcome of \"{task.Description}\".\n",
        _ => null,
    });

    public AgentModel? Model(string nodeId)
    {
        var role = World.Find(nodeId)?.Kind switch
        {
            NodeKind.Desk => "desk",
            NodeKind.Plan => "owner",
            NodeKind.Specialist => "specialist",
            _ => null,
        };
        return role is null ? null : ModelSelection.ConversationModel(MockOutput.Config, role);
    }

    public DeskDetail? Desk(string nodeId)
    {
        lock (_gate)
        {
            return _doing.TryGetValue(nodeId, out var doing) ? new DeskDetail(doing) : null;
        }
    }

    public IReadOnlyList<CommitHistoryEntry>? CommitHistory(string nodeId)
    {
        lock (_gate)
        {
            return _commits.GetValueOrDefault(nodeId);
        }
    }

    public DeskNotesView? Notes(string nodeId)
    {
        lock (_gate)
        {
            return _notes.GetValueOrDefault(nodeId);
        }
    }

    /// <summary>What the repository's Desk has noted.</summary>
    internal void Note(string repository, params DeskNoteEntry[] notes) =>
        _notes[WorldView.DeskNodeId(repository)] = new DeskNotesView("The Desk's own notes:", notes);

    public OwnerNoteView? OwnerNote(string nodeId)
    {
        lock (_gate)
        {
            return _ownerNotes.GetValueOrDefault(nodeId);
        }
    }

    /// <summary>The note left for the owner of the plan of that address.</summary>
    internal void LeaveOwnerNote(string repository, string address, string text) =>
        _ownerNotes[WorldView.PlanNodeId(repository, Addresses.Parse(address)!.Value)] = new OwnerNoteView(text);

    public BoardDetail? Board(string nodeId)
    {
        lock (_gate)
        {
            return World.Find(nodeId) is { Kind: NodeKind.Board } ? new BoardDetail([.. _posts.GetValueOrDefault(nodeId) ?? []]) : null;
        }
    }

    private readonly Dictionary<string, List<BoardEntry>> _posts = [];

    /// <summary>
    /// A post on a board, made at the scene's present moment less <paramref name="age"/>. One that is not active says
    /// where it stands, and who withdrew it where someone did. Without <paramref name="tagged"/> each agent tagged
    /// has no record of it, and without <paramref name="receipted"/> the post claims nothing of who was given it.
    /// </summary>
    internal void Post(
        string board, string author, string text, TimeSpan age = default, BoardStanding standing = BoardStanding.Active,
        string? withdrawnBy = null, BoardAgent[]? tags = null, string[]? about = null,
        BoardReceipt[]? tagged = null, BoardReceipt[]? others = null, bool receipted = false)
    {
        if (!_posts.TryGetValue(board, out var posts))
        {
            _posts[board] = posts = [];
        }

        var at = Now - age;
        posts.Add(new BoardEntry(
            posts.Count + 1, author, text, at, at + TimeSpan.FromDays(14), [.. (tags ?? []).Select(t => t.ToString())], about ?? [], standing, withdrawnBy)
        {
            Tagged = tagged ?? [.. (tags ?? []).Where(t => t.Lasts && t.ToString() != author)
                .Select(t => new BoardReceipt(t, new BoardDelivery(BoardDeliveryState.NoRecord)))],
            Others = others ?? [],
            Receipted = receipted,
        });
    }

    public Task<CommandOutcome> WithdrawPostAsync(string nodeId, long post) => Do(() =>
    {
        var posts = _posts.GetValueOrDefault(nodeId) ?? [];
        var at = posts.FindIndex(p => p.Id == post);
        if (at < 0 || posts[at].WithdrawnBy is not null)
        {
            return new CommandOutcome(false, "There is no such post to withdraw.");
        }

        var standing = posts[at].Standing == BoardStanding.Archived ? BoardStanding.Archived : BoardStanding.Expired;
        posts[at] = posts[at] with { Standing = standing, WithdrawnBy = BoardAgent.Person.ToString() };
        return new CommandOutcome(true, "");
    });

    public Conversation? Conversation(string id)
    {
        lock (_gate)
        {
            // A task's own conversation holds what its agents put to the person.
            if (_shown.Tasks.FirstOrDefault(t => WorldView.TaskNodeId(t.Repository, t.TaskId) == id) is { Questions.Count: > 0 } asking)
            {
                return new Conversation(QuestionWidgets.Of(asking));
            }

            var conversation = _said.TryGetValue(id, out var items) && World.Find(id)?.Kind != NodeKind.Board ? new Conversation([.. items])
                : _talkable.Contains(id) && World.Find(id)?.Kind != NodeKind.Board ? new Conversation([])
                : null;
            if (conversation is not null && PlanOf(id) is { } owned)
            {
                // As the owner's conversation holds them: the choices of the plan, ended where they can no longer be answered.
                var plan = owned.Plan;
                ConversationItem Asked(PlanChoiceView choice, string belongs, DateTimeOffset? gateAt = null)
                {
                    var widget = QuestionWidgets.Of(choice, plan.Address, gateAt);
                    return new ConversationItem(widget.From, Widget: choice is { MayAnswer: false, Answer: null } ? widget with { State = ChooseState.Withdrawn } : widget) { Belongs = belongs };
                }

                conversation = new Conversation(
                [
                    .. conversation.Items,
                    .. plan.Choices.Select(choice => Asked(choice, $"Choice {choice.Choice.Step} of {plan.Address}")),
                    .. (plan.Landing?.Choices ?? []).Select(choice => Asked(choice, $"Gate {plan.Landing!.Gate} of {plan.Address}", plan.Landing.QuotedAt)),
                    .. plan.EndedChoices.Select(choice => Asked(choice,
                        choice.Gate is { } gate ? $"Gate {gate} of {plan.Address}" : $"Choice {choice.Choice.Step} of {plan.Address}", choice.QuotedAt)),
                    // A change asked for with a message here sits beside it, the ask's number being the message's.
                    .. ChangeWidgets.Items(owned.Repository, plan, ask => conversation.Items.Any(i => i.Id == $"m{ask}") ? $"m{ask}" : null),
                ]);
            }

            // As the Desk's conversation holds the escalations that wait on the person.
            if (conversation is not null && World.Find(id) is { Kind: NodeKind.Desk, Repository: { } repository })
            {
                conversation = new Conversation([.. conversation.Items, .. EscalationWidgets.Items(repository, _shown.Plans, _escalations, Now),
                .. _offered.GetValueOrDefault(id) is { } offered ? OfferWidgets.Items(repository, _shown.Plans, offered) : []]);
            }

            // A paused Desk takes no turn, so what was last said to it waits.
            if (conversation is { Items: [.., { Message.Mine: true }] } && World.Find(id) is { Kind: NodeKind.Desk, Repository: { } waiting }
                && _repositories.Any(r => r.Key == waiting && r.Paused.Contains(PauseNode.Repository)))
            {
                conversation = conversation with { Unanswered = true };
            }

            if (conversation is not null && _drafts.TryGetValue(id, out var drafts))
            {
                conversation = conversation with { Drafts = [.. drafts] };
            }

            return conversation is not null && _talkable.Contains(id) ? Handing(id, WithTurn(id, conversation)) : conversation;
        }
    }

    public (string Agent, string Item)? Opens(string repository, string address)
    {
        lock (_gate)
        {
            bool Ours(KeyValuePair<string, List<DraftItem>> held) => held.Key.StartsWith($"{repository}/", StringComparison.Ordinal);
            if (_drafts.Where(Ours).FirstOrDefault(c => c.Value.Any(d => d.Id == address)).Key is { } drafting)
            {
                return (drafting, address);
            }

            foreach (var (agent, items) in _said.Where(c => c.Key.StartsWith($"{repository}/", StringComparison.Ordinal)))
            {
                // A draft a fork's option still holds has no item of its own: the fork carries it.
                if (items.FirstOrDefault(i => (i.Widget is ProposalWidget p && p.Address == address) || i.Id == address
                    || (i.Widget is ChooseWidget fork && fork.Options.Any(o => o.DraftId == address))) is { } item)
                {
                    return (agent, item.Id);
                }
            }

            return null;
        }
    }

    /// <summary>The made-up agents that have handed over and been told nothing since, so that they have no session.</summary>
    private readonly HashSet<string> _handedOver = new(StringComparer.Ordinal);

    /// <summary>Whether a hand-over can be asked: the mock has a turn, a pause and whether anything was said to judge by.</summary>
    private Conversation Handing(string id, Conversation conversation) =>
        World.Find(id) is not { Kind: NodeKind.Desk or NodeKind.Plan or NodeKind.Specialist } node ? conversation
        : conversation with
        {
            HandoverRefused = conversation.Answering || _turns.GetValueOrDefault(id).Since is not null ? "The agent is answering. Ask when it has finished."
                : (node.Kind == NodeKind.Plan ? node.OwnerPausedBy : node.PausedBy) is not null ? "The agent is paused."
                : _handedOver.Contains(id) || !conversation.Items.Any(item => item.Message is not null) ? "There is nothing to hand over: the agent has no session."
                : null,
        };

    public Task<CommandOutcome> HandOverAsync(string nodeId, string keep) => Later(SendsAnswerAfter, () =>
    {
        if (!_talkable.Contains(nodeId) || Conversation(nodeId) is not { } conversation)
        {
            return new CommandOutcome(false, "That cannot be talked to.");
        }

        if (conversation.HandoverRefused is { } refused)
        {
            return new CommandOutcome(false, refused);
        }

        BeginTurn(nodeId);
        At(_elapsed + BeatLength, () =>
        {
            _turns[nodeId] = (0, null);
            _handedOver.Add(nodeId);
        });
        return new CommandOutcome(true, "Asked to hand over.");
    });

    private readonly Dictionary<string, EscalationWidget> _escalations = new(StringComparer.Ordinal);

    private readonly Dictionary<string, ConversationState> _offered = new(StringComparer.Ordinal);

    /// <summary>
    /// The made-up turns of an agent: a task's agent has its step's attempts, its context standing for the tokens
    /// the latest to report any used; any other agent has what it said, and the reply it has under way.
    /// </summary>
    private Conversation WithTurn(string id, Conversation conversation)
    {
        var turn = _turns.GetValueOrDefault(id);
        var (task, step) = _shown.Tasks
            .SelectMany(t => t.Steps.Select(s => (Task: t, Step: s)))
            .FirstOrDefault(x => WorldView.StepNodeId(x.Task.Repository, x.Task.TaskId, x.Step.Step.Id) == id);
        var attempt = step?.Attempts.Count > 0 ? step.Attempts[^1] : null;
        var running = task?.DrivenBy is not null && step?.Status == StepStatus.Running && attempt is { FinishedAt: null, Interrupted: false };
        var used = step?.Attempts.LastOrDefault(a => a.InputTokens > 0)?.InputTokens;
        return conversation with
        {
            Answering = conversation.Answering || (turn.Since is not null && World.Find(id)?.Kind == NodeKind.Plan),
            ContextTokens = used ?? (turn.Context > 0 ? turn.Context : null),
            TurnSince = turn.Since ?? (running ? attempt!.StartedAt : null),
        };
    }

    public IReadOnlyList<string> Workflows(string repository) =>
        Repositories.Any(r => r.Key == repository) ? [.. MockWorkflows.Offered.Select(w => w.Id)] : [];

    public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => Do(() =>
    {
        if (_repositories.All(r => r.Key != repository))
        {
            return new CommandOutcome(false, $"No repository '{repository}' is listed.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            return new CommandOutcome(false, "Say what the task is.");
        }

        if (MockWorkflows.Offered.FirstOrDefault(w => w.Id == workflow) is not { } found)
        {
            return new CommandOutcome(false, $"There is no workflow '{workflow}'.");
        }

        var task = AddTask(repository, found, description.Trim(), Scripts.Of(found), 1, TimeSpan.Zero - _elapsed, budget ?? 0);
        Play(task);
        return new CommandOutcome(true, "", task.TaskId);
    });

    public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => Do(() =>
        _tasks.FirstOrDefault(t => t.Repository == repository && t.TaskId == taskId) is not { } task
            ? new CommandOutcome(false, $"There is no task '{taskId}' in '{repository}'.")
            : task.Decide(approve, "you", reason, Now)
                ? new CommandOutcome(true, "", taskId)
                : new CommandOutcome(false, $"Task '{taskId}' is not waiting at a gate."));

    public Task<CommandOutcome> InterveneAsync(string repository, string taskId, Intervention what, string note = "", long tokens = 0, long? gate = null) => Do(() =>
        _tasks.FirstOrDefault(t => t.Repository == repository && t.TaskId == taskId) is not { } task
            ? new CommandOutcome(false, $"There is no task '{taskId}' in '{repository}'.")
            // A person's resume of a paused task lifts its pause.
            : what == Intervention.Resume && _repositories.Any(r => r.Key == repository && r.Paused.Contains(PauseNode.Task(taskId)))
                ? SetPaused(repository, PauseNode.Task(taskId), false, "is resumed.") with { TaskId = taskId }
            : task.Intervene(what, "you", note.Trim(), tokens, Now) is { } why
                ? new CommandOutcome(false, why)
                : new CommandOutcome(true, "", taskId));

    public Task<CommandOutcome> RetryAfterAsync(string repository, string taskId, string after, string note = "") => Do(() =>
        _tasks.FirstOrDefault(t => t.Repository == repository && t.TaskId == taskId) is not { } task
            ? new CommandOutcome(false, $"There is no task '{taskId}' in '{repository}'.")
            : task.RetryAfter(after.Trim(), "you", note.Trim(), Now) is { } why
                ? new CommandOutcome(false, why)
                : new CommandOutcome(true, "", taskId));

    public Task<CommandOutcome> AddRepositoryAsync(string path) => Do(() =>
    {
        var folder = Clean(path);
        while (folder != "/" && !_repositoryFolders.Contains(folder))
        {
            folder = Above(folder)!;
        }

        if (folder == "/" || !_folders.Contains(Clean(path)))
        {
            return new CommandOutcome(false, $"'{path}' is not inside a repository.");
        }

        if (_repositories.Any(r => r.Path == folder))
        {
            return new CommandOutcome(false, $"'{folder}' is already listed.");
        }

        _repositories.Add(new RepositoryView(Name(folder), folder) { Prefix = Prefix(Name(folder)) });
        return new CommandOutcome(true, "");
    });

    public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Do(() =>
        _repositories.RemoveAll(r => r.Key == repository) > 0
            ? new CommandOutcome(true, "")
            : new CommandOutcome(false, $"No repository '{repository}' is listed."));

    /// <summary>The plan shown whose node has the id, where it is one that may be talked to.</summary>
    private RepositoryPlan? PlanOf(string nodeId) =>
        _talkable.Contains(nodeId) ? _plans.FirstOrDefault(p => WorldView.PlanNodeId(p.Repository, p.Plan.Address) == nodeId) : null;

    public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text)
    {
        // A choice of a plan is answered in its owner's conversation as `salon plan answer` answers it.
        RepositoryPlan? owner;
        lock (_gate)
        {
            owner = PlanOf(nodeId);
        }

        if (owner is { } owned && itemId.StartsWith(owned.Plan.Address.ToString(), StringComparison.Ordinal))
        {
            return AnswerChoiceAsync(owned.Repository, owned.Plan.Address, itemId[owned.Plan.Address.ToString().Length..], option, text);
        }

        // A task's questions are made-up threads; the mock records no answer to them.
        if (World.Find(nodeId) is { Kind: NodeKind.Task })
        {
            return Task.FromResult(new CommandOutcome(false, "This server cannot do that."));
        }

        return AnswerInConversationAsync(nodeId, itemId, option, text);
    }

    private Task<CommandOutcome> AnswerInConversationAsync(string nodeId, string itemId, string? option, string? text) => Do(() =>
    {
        if (!_talkable.Contains(nodeId) || World.Find(nodeId) is null)
        {
            return new CommandOutcome(false, "That cannot be talked to.");
        }

        var items = _said.GetValueOrDefault(nodeId) ?? [];
        var at = items.FindIndex(i => i.Id == itemId);
        if (at < 0)
        {
            return new CommandOutcome(false, "There is nothing here with that id.");
        }

        // A proposal approved to wait is not open, and its two buttons are still answered.
        if (items[at].Widget is ProposalWidget { State: ProposalState.Waiting or ProposalState.Held } queued && option is Widgets.StartNow or Widgets.DropWait)
        {
            items[at] = items[at] with { Widget = queued with { State = option == Widgets.StartNow ? ProposalState.Approved : ProposalState.Dropped } };
            return new CommandOutcome(true, "");
        }

        var said = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        var dismissal = said is null ? "Dismissed by you" : $"Dismissed by you: {said}";
        Widget? aside = (option, items[at].Widget) switch
        {
            (Widgets.Dismiss, AskWidget { Open: true } ask) => ask with { State = AskState.Withdrawn, Dismissed = true, Withdrawal = dismissal },
            (Widgets.Dismiss, ChooseWidget { Open: true } choose) => choose with { State = ChooseState.Withdrawn, Dismissed = true, Withdrawal = dismissal },
            (Widgets.Release, AskWidget { Holding: not null } ask) => ask with { Holding = null },
            (Widgets.Release, ChooseWidget { Holding: not null } choose) => choose with { Holding = null },
            _ => null,
        };
        if (aside is not null)
        {
            items[at] = items[at] with { Widget = aside };
            return new CommandOutcome(true, "");
        }

        if (items[at].Widget is not { Open: true } widget)
        {
            return new CommandOutcome(false, "That is not waiting for an answer.");
        }

        if (option is null && said is null)
        {
            return new CommandOutcome(false, "Choose an option or say something.");
        }

        if (option is not null && said is not null)
        {
            return new CommandOutcome(false, "Choose an option or say something, not both.");
        }

        switch (widget)
        {
            case AskWidget when option is not null:
                return new CommandOutcome(false, "A question is answered with words.");
            case ChooseWidget choose when option is not null:
                if (choose.Options.All(o => o.Id != option))
                {
                    return new CommandOutcome(false, "That is not one of the options.");
                }

                items[at] = items[at] with { Widget = choose with { State = ChooseState.Chosen, Taken = option, TakenBy = "you" } };
                if (choose.Options.First(o => o.Id == option).DraftId is { } opened)
                {
                    Release(nodeId, opened);
                }

                return new CommandOutcome(true, "");
            case ChooseWidget choose:
                items[at] = items[at] with { Widget = choose with { State = ChooseState.Answered } };
                Reply(nodeId, itemId, "you", said!, mine: true);
                At(_elapsed + BeatLength, () => Reply(nodeId, itemId, choose.From, "Thanks, that settles it. This agent is made up."));
                return new CommandOutcome(true, "");
        }

        Reply(nodeId, itemId, "you", said!, mine: true);
        var agent = ((AskWidget)items[at].Widget!).From;
        At(_elapsed + BeatLength, () =>
        {
            if (_said[nodeId].Find(i => i.Id == itemId)?.Widget is AskWidget { Open: true })
            {
                Reply(nodeId, itemId, agent, "Thanks, that settles it. This agent is made up.");
                Settle(nodeId, itemId);
            }
        });
        return new CommandOutcome(true, "");
    });

    public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive) => Do(() =>
    {
        if (Find(repository, taskId) is not { } task)
        {
            return new CommandOutcome(false, $"There is no task '{taskId}' in a repository '{repository}'.");
        }

        if (archive && !ITaskCommands.MayArchive(task))
        {
            return new CommandOutcome(false, ITaskCommands.ArchiveRefusal(task));
        }

        _ = archive ? _archived.Add((repository, taskId)) : _archived.Remove((repository, taskId));
        return new CommandOutcome(true, "");
    });

    /// <summary>Has a task of the scene begin put away.</summary>
    internal void PutAway(MockTask task) => _archived.Add((task.Repository, task.TaskId));

    /// <summary>How long, in the scene's own time, a message waits to be answered and listed; nothing where it is answered at once.</summary>
    internal TimeSpan SendsAnswerAfter { get; set; }

    /// <summary>Makes a command when the scene's time has run on by <paramref name="after"/>, and answers it then.</summary>
    private Task<CommandOutcome> Later(TimeSpan after, Func<CommandOutcome> command)
    {
        if (after == TimeSpan.Zero)
        {
            return Do(command);
        }

        var answer = new TaskCompletionSource<CommandOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            At(_elapsed + after, () => answer.SetResult(command()));
        }

        return answer.Task;
    }

    private readonly Dictionary<string, List<DraftItem>> _drafts = new(StringComparer.Ordinal);

    /// <summary>A draft the Desk of the conversation made, for the person to edit and send.</summary>
    internal void Draft(string conversationId, DraftItem draft)
    {
        lock (_gate)
        {
            if (!_drafts.TryGetValue(conversationId, out var list))
            {
                _drafts[conversationId] = list = [];
            }

            list.Add(draft);
        }

        Changed?.Invoke();
    }

    private readonly Dictionary<string, DraftItem> _held = new(StringComparer.Ordinal);

    /// <summary>A draft that appears in the conversation only when the option that carries it is taken.</summary>
    internal void HoldDraft(DraftItem draft)
    {
        lock (_gate)
        {
            _held[draft.Id] = draft;
        }
    }

    private void Release(string conversationId, string draftId)
    {
        lock (_gate)
        {
            if (!_held.Remove(draftId, out var draft))
            {
                return;
            }

            if (!_drafts.TryGetValue(conversationId, out var list))
            {
                _drafts[conversationId] = list = [];
            }

            list.Add(draft);
        }
    }

    /// <summary>Moves a draft that may still be sent to <paramref name="state"/>; refused for one that may not.</summary>
    private CommandOutcome Settle(string draftId, DraftState state)
    {
        foreach (var list in _drafts.Values)
        {
            if (list.FindIndex(d => d.Id == draftId) is >= 0 and var at)
            {
                if (!list[at].Sendable)
                {
                    return new CommandOutcome(false, "That draft cannot be used now.");
                }

                list[at] = list[at] with { State = state };
                return new CommandOutcome(true, "");
            }
        }

        return new CommandOutcome(false, "That draft is not one you may send from here.");
    }

    public Task<CommandOutcome> SendDraftAsync(string nodeId, string draftId, string text) => Later(SendsAnswerAfter, () =>
        string.IsNullOrWhiteSpace(text) ? new CommandOutcome(false, "Give the words to send: an empty text cannot be sent.") : Settle(draftId, DraftState.Sent));

    public Task<CommandOutcome> DismissDraftAsync(string nodeId, string draftId) => Later(SendsAnswerAfter, () => Settle(draftId, DraftState.Dismissed));

    public Task<CommandOutcome> ReturnDraftAsync(string nodeId, string draftId, string text) => Later(SendsAnswerAfter, () =>
        string.IsNullOrWhiteSpace(text) ? new CommandOutcome(false, "Say something first.") : new CommandOutcome(true, ""));

    public Task<CommandOutcome> SendAsync(string nodeId, string text) => Later(SendsAnswerAfter, () =>
    {
        if (!_talkable.Contains(nodeId) || World.Find(nodeId) is not { } node)
        {
            return new CommandOutcome(false, "That cannot be talked to.");
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return new CommandOutcome(false, "Say something first.");
        }

        if (node.Kind == NodeKind.Board)
        {
            Post(nodeId, BoardAgent.Person.ToString(), text.Trim());
            return new CommandOutcome(true, "");
        }

        Say(nodeId, "you", text.Trim(), mine: true);
        _handedOver.Remove(nodeId);
        BeginTurn(nodeId);
        At(_elapsed + BeatLength, () => Say(nodeId, node.Label, node.Kind == NodeKind.Desk
            ? "Noted. This Desk is made up, so nothing was started."
            : "Understood. This agent is made up, so nothing changes."));
        return new CommandOutcome(true, "");
    });

    /// <summary>What each made-up question about a quotation was asked about, by its conversation and number.</summary>
    private readonly Dictionary<(string Conversation, long Question), (QuoteReference About, QuoteResolution Read)> _asked = [];

    private bool _quotesAgain;

    public Task<CommandOutcome> AskDeskAsync(QuoteReference about, string question) => Later(SendsAnswerAfter, () =>
    {
        var desk = WorldView.DeskNodeId(about.Repository);
        var at = _plans.FindIndex(p => p.Repository == about.Repository && p.Plan.Address == about.Plan);
        if (at < 0 || _plans[at].Plan.Landing is not { Record: { } record } landing || !_talkable.Contains(desk))
        {
            return new CommandOutcome(false, QuoteSources.NotSent(QuoteRefusal.NotShown));
        }

        if (_quotesAgain)
        {
            _quotesAgain = false;
            landing = landing with { Record = record with { Seq = record.Seq + 1 } };
            _plans[at] = _plans[at] with { Plan = _plans[at].Plan with { Landing = landing } };
            // A refusal publishes nothing of itself, and the page has to be shown the new quotation.
            At(_elapsed, () => { });
        }

        if (landing.ReferenceTo(about.Repository, about.Plan, about.Position) != about)
        {
            return new CommandOutcome(false, QuoteSources.NotSent(QuoteRefusal.Replaced));
        }

        if (!landing.Quotes[about.Position].Found)
        {
            return new CommandOutcome(false, QuoteSources.NotSent(QuoteRefusal.NotFound));
        }

        var source = Question(about, question.Trim());
        if (_repositories.Any(r => r.Key == about.Repository && r.Paused.Contains(PauseNode.Repository)))
        {
            return new CommandOutcome(true, "Said. The Desk has not taken its turn: it is paused.");
        }

        BeginTurn(desk);
        At(_elapsed + BeatLength, () => Say(desk, "Desk", "This Desk is made up, so it says nothing about the passage you asked about.", sources: [source]));
        return new CommandOutcome(true, "");
    });

    /// <summary>
    /// The person's question about a quotation of a landing, said to the repository's Desk. Where <paramref name="refused"/>
    /// is given, its source cannot be read back, for that reason.
    /// </summary>
    internal MessageSource Question(QuoteReference about, string words, QuoteRefusal? refused = null)
    {
        var desk = WorldView.DeskNodeId(about.Repository);
        var landing = _plans.First(p => p.Repository == about.Repository && p.Plan.Address == about.Plan).Plan.Landing!;
        var quote = landing.Quotes[about.Position];
        var source = new MessageSource(Items(desk).Count + 1, words, quote.Source, about.Plan, about.Gate);
        _asked[(desk, source.Question)] = (about, refused is { } why
            ? QuoteResolution.Refused(why)
            : new(new QuotedPassage(quote.Source, quote.Text, about.Commit, quote.Left, true), null));
        Say(desk, "you", words, mine: true, sources: [source]);
        return source;
    }

    private readonly Dictionary<(string Conversation, long Message, int Link), StartEvidence> _evidenceRead = [];

    private readonly Dictionary<(string Repository, Address Plan, int Position), QuoteEvidence> _origins = [];

    public StartEvidence? Evidence(string conversationId, long message, int link) =>
        _evidenceRead.GetValueOrDefault((conversationId, message, link));

    public QuoteEvidence? Origins(QuoteReference about) =>
        _origins.GetValueOrDefault((about.Repository, about.Plan, about.Position));

    /// <summary>What the landing's quotation at a place was taken from, as its "Evidence" button opens it.</summary>
    internal void TakenFrom(QuoteReference about, QuoteEvidence read) => _origins[(about.Repository, about.Plan, about.Position)] = read;

    public QuoteResolution? Source(string conversationId, long question)
    {
        lock (_gate)
        {
            if (!_asked.TryGetValue((conversationId, question), out var asked))
            {
                return null;
            }

            var current = _plans.Any(p => p.Repository == asked.About.Repository && p.Plan.Address == asked.About.Plan
                && p.Plan.Landing?.Record?.Seq == asked.About.Seq);
            return asked.Read.Passage is { } passage ? new(passage with { Current = current }, null) : asked.Read;
        }
    }

    /// <summary>
    /// The quotations of the last plan's landing may be asked about. With <paramref name="quotesAgain"/>, the landing is
    /// quoted again as the first question is sent. Returns the reference to the quotation at a place in the landing.
    /// </summary>
    internal Func<int, QuoteReference> Askable(bool quotesAgain = false)
    {
        const string Checkout = "made-up";
        var (repository, plan) = (_plans[^1].Repository, _plans[^1].Plan);
        var landing = plan.Landing! with { Record = new QuoteRecord(1, plan.Landing!.Commit), Checkout = Checkout, Log = "made-up" };
        _plans[^1] = _plans[^1] with { Plan = plan with { Landing = landing } };
        var at = _repositories.FindIndex(r => r.Key == repository);
        _repositories[at] = _repositories[at] with { Checkout = Checkout };
        _quotesAgain = quotesAgain;
        return position => landing.ReferenceTo(repository, plan.Address, position)!;
    }

    public Task<FolderListing> ListAsync(string? path)
    {
        lock (_gate)
        {
            var folder = path is null ? Home : Clean(path);
            if (!_folders.Contains(folder))
            {
                return Task.FromResult(new FolderListing(folder, null, [], Problem: $"There is no folder '{folder}'."));
            }

            FolderEntry[] inside =
            [
                .. _folders.Where(f => f != "/" && Above(f) == folder).Select(f => new FolderEntry(Name(f), f, _repositoryFolders.Contains(f), Listed(f))),
            ];
            return Task.FromResult(new FolderListing(folder, Above(folder), inside, _repositoryFolders.Contains(folder), Listed(folder)));
        }

        bool Listed(string folder) => _repositories.Any(r => r.Path == folder);
    }

    internal void AddRepository(string key)
    {
        var folder = $"{Projects}/{key}";
        _folders.Add(folder);
        _folders.Add($"{folder}/src");
        _repositoryFolders.Add(folder);
        _repositories.Add(new RepositoryView(key, folder) { Prefix = Prefix(key) });
    }

    /// <summary>A merge queue of the repository, head first, and what its head is doing.</summary>
    internal void Queue(string repository, string branch, string doing, params string[] holders)
    {
        var at = _repositories.FindIndex(r => r.Key == repository);
        _repositories[at] = _repositories[at] with { Queues = [.. _repositories[at].Queues, new ShownQueue(branch, holders, doing)] };
    }

    /// <summary>The repository's merge queues cannot be read.</summary>
    internal void FailQueues(string repository, string problem)
    {
        var at = _repositories.FindIndex(r => r.Key == repository);
        _repositories[at] = _repositories[at] with { QueueProblem = problem };
    }

    /// <summary>The repository's pauses have this node recorded.</summary>
    internal void Pause(string repository, PauseNode node)
    {
        var at = _repositories.FindIndex(r => r.Key == repository);
        _repositories[at] = _repositories[at] with { Paused = [.. _repositories[at].Paused, node] };
    }

    /// <summary>
    /// A task begun <paramref name="age"/> before the scene's start, with the first <paramref name="played"/>
    /// beats of its script behind it, twenty seconds apart.
    /// </summary>
    internal MockTask AddTask(string repository, Workflow workflow, string description, List<Beat> script, int played, TimeSpan age, long budget = 0)
    {
        var begun = Start - age;
        var number = _minted[repository] = _minted.GetValueOrDefault(repository) + 1;
        var id = $"{begun.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture)}-{workflow.Id}";
        if (_tasks.Any(t => t.Repository == repository && t.TaskId == id))
        {
            id = string.Create(CultureInfo.InvariantCulture, $"{id}-{number}");
        }

        var task = new MockTask(repository, id, string.Create(CultureInfo.InvariantCulture, $"{Prefix(repository)}-TK-{number}"), workflow, description, script, budget);
        for (var i = 0; i < played && task.Step(begun.AddSeconds(20 * i)); i++)
        {
        }

        _tasks.Add(task);
        return task;
    }

    /// <summary>
    /// An approved plan of the repository, numbered in the order added. Each step names the tasks that did it.
    /// <paramref name="budget"/> is that of a plan that runs, with what its owner's turns have used of it in weighted
    /// tokens, and is null for a finished one. What its tasks have used is counted from them as they are shown.
    /// </summary>
    internal void AddPlan(string repository, string title, bool finished, (long Owner, long Budget)? budget, params PlanStepView[] steps)
    {
        var number = 1 + _plans.Count(p => p.Repository == repository);
        _plans.Add(new RepositoryPlan(repository, Placed(new PlanView
        {
            Address = new Address(Prefix(repository), Addresses.Plan, number),
            Title = title,
            Runs = !finished,
            Finished = finished,
            EndedAt = finished ? PlanEnd(number) : null,
            Spent = budget is { } given ? new PlanSpent(0, given.Owner, given.Budget) : null,
            Steps = steps,
            Landing = steps.FirstOrDefault(s => s.State == PlanStepState.AtGate) is { } gate
                ? new PlanLandingView(gate.Letter, gate.Text, "0a1b2c3d4e5f", true, false) { Unticks = steps.Count(s => s.State == PlanStepState.Done), QuotedAt = Start }
                : null,
            TasksUnderWay = finished ? 0 : steps.Count(s => s.State == PlanStepState.Running),
            LandedGates = [.. steps.Where(s => s.Gate && s.State == PlanStepState.Done).Select(s => s.Letter)],
        })));
    }

    // The scenes write a plan's steps by hand, so the gate of each is read as PlanView.Of reads it from a document.
    private static PlanView Placed(PlanView plan)
    {
        var document = new PlanDocument(plan.Address,
            [.. plan.Steps.SelectMany(step => step.Parts.Select(part => Written(part, step.Letter)).Prepend(Written(step, null)))], []);
        return plan with
        {
            Steps = [.. plan.Steps.Select(step => step with
            {
                LandsAt = document.GateCarrying(step.Letter)?.Letter,
                Follows = PlanView.GateFollowed(document, document.Find(step.Letter)!),
            })],
        };

        PlanStep Written(PlanStepView step, string? of) => new()
        {
            Letter = step.Letter,
            Of = of,
            Gate = step.Gate,
            Human = step.Human,
            Dropped = step.Dropped,
            After = [.. step.After.Select(letter => new After(plan.Address, letter))],
        };
    }

    /// <summary>Forks hold the landing of the last plan added.</summary>
    internal void HoldLanding(params ForkWait[] forks)
    {
        var plan = _plans[^1];
        _plans[^1] = plan with { Plan = plan.Plan with { Landing = plan.Plan.Landing! with { Forks = forks } } };
    }

    /// <summary>
    /// The last plan added has landed, and the human steps of those letters wait on the person, their turn come; one
    /// given with a failure that stands and no mend has failed.
    /// </summary>
    internal void LeftToYou(params string[] letters)
    {
        var plan = _plans[^1];
        PlanStepView Left(PlanStepView s) => letters.Contains(s.Letter)
            ? s with { Human = true, YourTurn = !s.Failed, MayMark = true }
            : s with { Parts = [.. s.Parts.Select(Left)] };
        _plans[^1] = plan with
        {
            Plan = Placed(plan.Plan with
            {
                Runs = false,
                Landed = true,
                Finished = false,
                EndedAt = plan.Plan.EndedAt ?? PlanEnd(plan.Plan.Address.Number),
                LeftToYou = letters,
                TasksUnderWay = 0,
                Steps = [.. plan.Plan.Steps.Select(Left)],
            }),
        };
    }

    /// <summary>The last plan added is shown as <paramref name="change"/> makes it. One it declines has an end.</summary>
    internal void ShownAs(Func<PlanView, PlanView> change)
    {
        var shown = Placed(change(_plans[^1].Plan));
        _plans[^1] = _plans[^1] with { Plan = shown.Declined ? shown with { EndedAt = shown.EndedAt ?? PlanEnd(shown.Address.Number) } : shown };
    }

    // Later numbers end later, among the finished tasks of a scene.
    private static DateTimeOffset PlanEnd(long number) => Start - TimeSpan.FromMinutes(500 - number);

    /// <summary>The waiting landing of the last plan added asks these.</summary>
    internal void AskingAtGate(params GateChoice[] choices)
    {
        var plan = _plans[^1];
        _plans[^1] = plan with { Plan = plan.Plan with { Landing = plan.Plan.Landing! with { Choices = [.. choices.Select(c => new PlanChoiceView(c, null, true))] } } };
    }

    /// <summary>The waiting landing of the last plan added carries these findings of its owner, and this choice, which holds the steps of those letters.</summary>
    internal void Found(IReadOnlyList<string> findings, GateChoice choice, params string[] holds)
    {
        var plan = _plans[^1];
        var landing = plan.Plan.Landing!;
        _plans[^1] = plan with
        {
            Plan = plan.Plan with { Landing = landing with { Findings = findings, Choices = [.. landing.Choices, new PlanChoiceView(choice, null, true) { Holds = holds }] } },
        };
    }

    /// <summary>The last plan added asks this away from a gate, and the steps of those letters wait on it.</summary>
    internal void Asking(GateChoice choice, params string[] holds)
    {
        var plan = _plans[^1];
        _plans[^1] = plan with { Plan = plan.Plan with { Choices = [.. plan.Plan.Choices, new PlanChoiceView(choice, null, true) { Holds = holds }] } };
    }

    public Task<CommandOutcome> AnswerChoiceAsync(string repository, Address plan, string choice, string? option, string? words) => Do(() =>
    {
        var at = _plans.FindIndex(p => p.Repository == repository && p.Plan.Address == plan);
        var view = at < 0 ? null : _plans[at].Plan;
        if (view?.Choices.Concat(view.Landing?.Choices ?? []).FirstOrDefault(c => c.Choice.Step == choice && c.MayAnswer) is not { } asked)
        {
            return new CommandOutcome(false, $"{plan}{choice} is not asked.");
        }

        var ticks = asked.Choice.Does.Count > 0;
        IReadOnlyList<string>? picked = ticks ? [.. (option ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Where(letter => letter != "none")] : null;
        var answer = new ChoiceAnswered { Choice = asked.Choice, Option = ticks ? null : option, Picked = picked, Words = words?.Trim() ?? "", By = "you", At = Now };
        IReadOnlyList<PlanChoiceView> Answered(IReadOnlyList<PlanChoiceView> choices) =>
            [.. choices.Select(c => c.Choice.Step == choice ? c with { Answer = answer } : c)];
        _plans[at] = _plans[at] with
        {
            Plan = view with { Choices = Answered(view.Choices), Landing = view.Landing is { } landing ? landing with { Choices = Answered(landing.Choices) } : null },
        };
        return new CommandOutcome(true, $"{plan}{choice} is answered: {answer.Said()}");
    });

    private readonly Dictionary<(string Repository, Address Plan), string> _refusals = [];
    private readonly HashSet<(string Repository, Address Plan)> _landsAtOnce = [];

    /// <summary>Approving the last plan added is refused for this, as where its document changed under the page.</summary>
    internal void RefusingApproval(string why) => _refusals[(_plans[^1].Repository, _plans[^1].Plan.Address)] = why;

    /// <summary>The landing of the last plan added merges as it is approved; any other is left for the server.</summary>
    internal void LandingAtOnce() => _landsAtOnce.Add((_plans[^1].Repository, _plans[^1].Plan.Address));

    public Task<CommandOutcome> ApprovePlanAsync(string repository, Address plan, long? budget) => Do(() =>
    {
        var at = _plans.FindIndex(p => p.Repository == repository && p.Plan.Address == plan);
        if (at < 0)
        {
            return CannotDo();
        }

        if (_plans[at].Plan is not { Unapproved: true } view)
        {
            return NotDone($"{plan} is not waiting to be approved.");
        }

        if (_refusals.TryGetValue((repository, plan), out var why))
        {
            return NotDone(why);
        }

        var given = budget ?? view.Budget ?? view.WorkedOut?.Total ?? 0;
        var steps = view.Steps.Count(s => !s.Dropped);
        string[] account =
        [
            "The budget is the one the document's `Budget:` line names. Worked out from the steps:",
            .. view.Steps.Select(s => $"  {s.Letter}: 6,000 weighted tokens, as the past tasks of its workflow used"),
            "  A sixth more for what goes round again.",
        ];
        _plans[at] = _plans[at] with { Plan = view with { Unapproved = false, Runs = true, Spent = new PlanSpent(0, 0, given) } };
        return new CommandOutcome(true, string.Join("\n", [$"{plan} approved: {steps} steps, {given} weighted tokens, on branch {plan.Branch}. Its tasks may write: {string.Join(", ", view.Territory)}", .. account]))
        {
            Plan = new PlanResult("Approved", PlanStanding.Done),
        };
    });

    /// <summary>Only a plan not approved is declined here; any other is refused as by a server that makes no moves.</summary>
    public Task<CommandOutcome> DeclineAsync(string repository, Address plan, string reason) => Do(() =>
    {
        var at = _plans.FindIndex(p => p.Repository == repository && p.Plan.Address == plan);
        if (at < 0 || _plans[at].Plan is not { Unapproved: true })
        {
            return CannotDo();
        }

        _plans.RemoveAt(at);
        return new CommandOutcome(true, $"{plan} declined. Its document is moved to docs/salon/plans/declined/.");
    });

    public Task<CommandOutcome> ApproveLandingAsync(string repository, Address plan, string? shown = null) => Do(() =>
    {
        var at = _plans.FindIndex(p => p.Repository == repository && p.Plan.Address == plan);
        if (at < 0)
        {
            return CannotDo();
        }

        if (_plans[at].Plan is not { Landing: { Waits: true } landing } view)
        {
            return NotDone($"No landing of {plan} waits.");
        }

        if (_landsAtOnce.Contains((repository, plan)))
        {
            _plans[at] = _plans[at] with
            {
                Plan = view with { Landing = null, LandedGates = [.. view.LandedGates, landing.Gate], Steps = [.. view.Steps.Select(s => s.Letter == landing.Gate ? s with { State = PlanStepState.Done } : s)] },
            };
            return new CommandOutcome(true, $"{plan} landed at gate {landing.Gate}: main is at 4f2a9c1d7e3b.")
            {
                Plan = new PlanResult("Landed", PlanStanding.Done) { Facts = [new("Gate", landing.Gate), new("Branch", "main"), new("Commit", "4f2a9c1d7e3b")] },
            };
        }

        _plans[at] = _plans[at] with { Plan = view with { Landing = landing with { Approved = true, Waits = false } } };
        const string Next = "Where main has moved since the gate was shown, the server takes it in and runs the checks, and lands the plan if they pass.";
        return new CommandOutcome(true, $"Approved, and not merged yet. {Next}")
        {
            Plan = new PlanResult("Approved, merge pending", PlanStanding.Pending) { Warnings = [Next] },
        };
    });

    // A plan the made-up world does not hold is refused as a server that makes no moves refuses it.
    private static CommandOutcome CannotDo() => new(false, "This server cannot do that.");

    private static CommandOutcome NotDone(string why) =>
        new(false, why) { Plan = new PlanResult("Not done", PlanStanding.Failed) { Warnings = [why] } };

    /// <summary>The waiting landing of the last plan added quotes these.</summary>
    internal void Quoting(params GateQuote[] quotes)
    {
        var plan = _plans[^1];
        _plans[^1] = plan with { Plan = plan.Plan with { Landing = plan.Plan.Landing! with { Quotes = quotes } } };
    }

    /// <summary>The checks of the last plan added are under way at a gate, its landing having gone round again.</summary>
    internal void CheckingLanding(string gate, bool awaitsTurn)
    {
        var plan = _plans[^1];
        var under = new ChecksBegun { Commit = "867d7771a2b3", Checks = ["build", "process"], Passed = ["build"], Why = BranchFailure.ForLanding, Gate = gate, At = Start.AddMinutes(-3), AwaitsTurn = awaitsTurn };
        var restarted = new LandingRestart(gate, LandingRestartCause.TookIn, "fa03c1490d2e", under.Commit).Said("main");
        _plans[^1] = plan with { Plan = plan.Plan with { Checks = new PlanChecksView(gate, under, restarted, null) } };
        Doing(new(awaitsTurn ? PlanDoingKind.Waiting : PlanDoingKind.Checking, $"Checking the landing at {gate}")
        {
            State = awaitsTurn ? "Waiting its turn" : "Checking",
            Check = "process",
            AwaitsTurn = awaitsTurn,
            Since = under.At,
            Gate = gate,
            Tip = "Commit 867d777",
        });
    }

    /// <summary>The latest run of checks of the last plan added.</summary>
    internal void ShowRun(PlanChecksRun run)
    {
        var plan = _plans[^1];
        _plans[^1] = plan with { Plan = plan.Plan with { ChecksRun = run } };
    }

    /// <summary>What the last plan added is doing between its steps.</summary>
    internal void Doing(PlanDoing doing)
    {
        var plan = _plans[^1];
        _plans[^1] = plan with { Plan = plan.Plan with { Doing = doing } };
    }

    /// <summary>An escalation of the last plan added stands with its owner, not yet passed up.</summary>
    internal void Escalate(string key, string about, string text, string with = Escalations.Owner, string title = "", SuggestedAct? suggestion = null, string? step = null)
    {
        var plan = _plans[^1];
        var escalation = new PlanEscalationView(key, about, text, with) { Open = true, Title = title, Suggestion = suggestion, Step = step };
        _plans[^1] = plan with { Plan = plan.Plan with { Escalations = [.. plan.Plan.Escalations, escalation] } };
    }

    /// <summary>The repository's folder is no longer there.</summary>
    internal void Lose(string repository)
    {
        var at = _repositories.FindIndex(r => r.Key == repository);
        _repositories[at] = _repositories[at] with { Missing = true };
    }

    /// <summary>The repository's Desk, which may be talked to.</summary>
    internal string AddDesk(string repository, string doing, NodeState state = NodeState.Waiting)
    {
        var id = WorldView.DeskNodeId(repository);
        _extras.Add(new WorldNode
        {
            Id = id,
            Kind = NodeKind.Desk,
            Address = $"{Prefix(repository)}-DK-1",
            Label = "Desk",
            State = state,
            Parent = repository,
            MayBeTalkedTo = true,
            Repository = repository,
        });
        _doing[id] = doing;
        _talkable.Add(id);
        return id;
    }

    private readonly Dictionary<string, SpecialistPicture> _specialists = new(StringComparer.Ordinal);

    public SpecialistPicture? Specialist(string nodeId)
    {
        lock (_gate)
        {
            return _specialists.GetValueOrDefault(nodeId) is { } picture
                ? picture with { Waiting = (_said.GetValueOrDefault(nodeId) ?? []).Count(i => i.Widget is { WaitsHere: true }) }
                : null;
        }
    }

    /// <summary>
    /// A Specialist of the repository, inside its Desk. One that is active or paused may be talked to. Returns its node's id.
    /// </summary>
    internal string AddSpecialist(string repository, SpecialistPicture picture)
    {
        var node = WorldView.SpecialistNode(repository, picture);
        _extras.Add(node);
        _specialists[node.Id] = picture;
        if (node.MayBeTalkedTo)
        {
            _talkable.Add(node.Id);
        }

        return node.Id;
    }

    /// <summary>A commit newer than those the repository already has.</summary>
    internal void Commit(string repository, string subject, string author, string? address)
    {
        var id = WorldView.DeskNodeId(repository);
        _commits[id] = [new CommitHistoryEntry(subject, author, Now, address), .. _commits.GetValueOrDefault(id) ?? []];
        Changed?.Invoke();
    }

    /// <summary>A board inside a repository, or inside a task when one is named.</summary>
    internal string AddBoard(string repository, string name, MockTask? task = null)
    {
        var parent = task is null ? repository : WorldView.TaskNodeId(repository, task.TaskId);
        var id = task is null ? WorldView.BoardNodeId(repository, name) : $"{parent}/@board/{name}";
        _extras.Add(new WorldNode { Id = id, Kind = NodeKind.Board, Label = name, State = NodeState.Waiting, Parent = parent, Repository = repository, MayBeTalkedTo = true });
        _talkable.Add(id);
        return id;
    }

    internal void SetState(string nodeId, NodeState state, string? doing = null)
    {
        var at = _extras.FindIndex(n => n.Id == nodeId);
        _extras[at] = _extras[at] with { State = state, ChangedAt = Now };
        if (doing is not null)
        {
            _doing[nodeId] = doing;
        }
    }

    /// <summary>Adds the link, or replaces the one with the same ends and kind.</summary>
    internal WorldLink Link(string from, string to, LinkKind kind, LinkState state)
    {
        var link = new WorldLink(from, to, kind, state, ChangedAt: Now);
        _links.RemoveAll(l => l.Id == link.Id);
        _links.Add(link);
        return link;
    }

    internal void MayTalkTo(string nodeId) => _talkable.Add(nodeId);

    /// <summary>The agent with the id given is gone, as a plan's owner is once the plan is finished, and the world is drawn again.</summary>
    internal void MayNotTalkTo(string nodeId)
    {
        lock (_gate)
        {
            _talkable.Remove(nodeId);
            Show();
        }
    }

    /// <summary>The agent with the id given is taking a turn, until it next says something.</summary>
    internal void BeginTurn(string id) => _turns[id] = (_turns.GetValueOrDefault(id).Context, Now);

    /// <summary>Takes a task out of the world, so that a scene that plays without end does not grow without end.</summary>
    internal void Forget(MockTask task) => _tasks.Remove(task);

    /// <summary>Something said in the conversation or on the board with the id given. Returns the item's id.</summary>
    internal string Say(string id, string from, string text, bool mine = false, MessageReport? report = null, IReadOnlyList<MessageSource>? sources = null, IReadOnlyList<StartEvidence>? evidence = null, MessageActOutcome? outcome = null, string? prompt = null, MessageVoice voice = MessageVoice.Chat)
    {
        var number = Items(id).Count + 1;
        var links = evidence?.Select((read, link) =>
        {
            _evidenceRead[(id, number, link)] = read;
            return new MessageEvidence(number, link, read.Evidence!.Task, read.Evidence.Step, read.Evidence.Attempt, read.Start!.Seq);
        }).ToList();
        Append(id, $"m{number}", new WorldMessage(from, text, Now, mine, report) { Sources = sources, Evidence = links, ActOutcome = outcome, Prompt = prompt, Voice = voice }, null, null, null);

        // What an agent says ends a turn of its own, with a made-up context that grows with the conversation.
        if (!mine && voice == MessageVoice.Chat)
        {
            _turns[id] = (8_000 + (400 * Items(id).Count), null);
        }

        return $"m{number}";
    }

    /// <summary>A thread an agent opens in the conversation with the id given. Returns the item's id.</summary>
    internal string Ask(string conversationId, string from, string question, string background, string blocks, string? row = null, string? belongs = null) =>
        Raise(conversationId, new AskWidget(from, Now, question, background, blocks, AskState.Open, []), row, belongs);

    /// <summary>Choices an agent offers in the conversation with the id given. Returns the item's id.</summary>
    internal string Offer(string conversationId, string from, string fork, IReadOnlyList<ChoiceOption> options, string? elevated, string why, string stake, bool proceedsMeanwhile, string? row = null, string? belongs = null, bool advice = false) =>
        Raise(conversationId, new ChooseWidget(from, Now, fork, options, elevated, why, stake, proceedsMeanwhile, ChooseState.Open, null, null) { Advice = advice }, row, belongs);

    /// <summary>A call to a tool the page does not know. Returns the item's id.</summary>
    internal string Raise(string conversationId, string from, string tool, IReadOnlyList<KeyValuePair<string, string>> arguments, string? row = null, string? belongs = null) =>
        Raise(conversationId, new OtherWidget(tool, from, Now, arguments), row, belongs);

    /// <summary>A matter a Specialist passed up to the Desk. Returns the item's id.</summary>
    internal string Passed(string conversationId, PassedWidget matter) => Raise(conversationId, matter, row: null, $"Passed up by {matter.From}");

    /// <summary>Gives the passed matter <paramref name="itemId"/> the Desk's message that answered it.</summary>
    internal void Replied(string conversationId, string itemId, string reply) =>
        Change(conversationId, itemId, w => w is PassedWidget matter ? matter with { Reply = reply } : w);

    /// <summary>
    /// An offer the Desk made with its message <paramref name="row"/>, recorded as its conversation holds one: its item is
    /// then built as the page builds a real Desk's.
    /// </summary>
    internal void Offered(string conversationId, string row, PassedOffer offer, string title, string line)
    {
        var seq = int.Parse(row[1..], System.Globalization.CultureInfo.InvariantCulture);
        _offered[conversationId] = (_offered.GetValueOrDefault(conversationId) ?? ConversationState.Initial)
            .Apply(new TurnStarted { Turn = seq, SessionId = "s", Seq = seq, At = Now })
            .Apply(new Said { From = ConversationState.Agent, Text = "", Seq = seq, At = Now })
            .Apply(new PassedUp
            {
                Key = offer.Key,
                Line = line,
                Title = title,
                Suggestion = new SuggestedAct(offer.Commit is null ? "complete step" : "approve", null, ""),
                Seq = seq,
                At = Now,
            });
    }

    /// <summary>A task the agent proposes, with the <c>SAL-PR-n</c> address given. Returns the item's id.</summary>
    internal string Propose(string conversationId, string from, string name, string address, ProposalState state, string? taskId = null, IReadOnlyList<string>? waits = null, string? heldWhy = null, string? row = null, string? belongs = null,
        Workflow? assembled = null, string why = "", string? rewrites = null)
    {
        // What the links need is filled as a server fills it, from the tasks and proposals the scene has by now.
        var repository = conversationId.Split('/')[0];
        var task = _tasks.FirstOrDefault(t => t.Repository == repository && t.TaskId == taskId);
        var opens = (waits ?? []).Select(awaited =>
        {
            if (_tasks.FirstOrDefault(t => t.Repository == repository && t.Shortcode == awaited) is { } other)
            {
                return new AwaitedOpens(awaited, other.TaskId);
            }

            var proposed = _said.Where(c => c.Key.StartsWith($"{repository}/", StringComparison.Ordinal))
                .SelectMany(c => c.Value.Select(item => (Agent: c.Key, Item: item)))
                .FirstOrDefault(x => x.Item.Widget is ProposalWidget p && p.Address == awaited);
            return proposed.Item?.Widget is ProposalWidget found
                ? found.TaskId is { } started ? new AwaitedOpens(awaited, started) : new AwaitedOpens(awaited, Agent: proposed.Agent, Item: proposed.Item.Id)
                : null;
        }).OfType<AwaitedOpens>().ToList();
        return Raise(
            conversationId,
            new ProposalWidget(from, Now, name, "Make the export resume where it stopped.", assembled?.Id ?? "reviewed", 0, Salon.Core.Desk.Alongside, why, state, taskId, "", assembled,
                Named: assembled is null ? MockWorkflows.Reviewed : null,
                Rewrites: rewrites, Address: address, Waits: waits, HeldWhy: heldWhy, Repository: repository, TaskAddress: task?.Shortcode, Plan: task?.View.WritesPlan, Opens: opens),
            row,
            belongs);
    }

    /// <summary>Gives a fork the address it is told by. Returns that.</summary>
    internal string Addressed(string conversationId, string itemId, string address)
    {
        var items = Items(conversationId);
        var at = items.FindIndex(item => item.Id == itemId);
        items[at] = items[at] with { Id = address };
        return address;
    }

    /// <summary>Makes the widget of the item <paramref name="itemId"/> another, for a state no move of the mock leads to.</summary>
    internal void Redraw(string conversationId, string itemId, Func<Widget, Widget> redraw) => Change(conversationId, itemId, redraw);

    /// <summary>Puts on a proposal the forks that hold it.</summary>
    internal void Holds(string conversationId, string itemId, params ForkWait[] forks) =>
        Change(conversationId, itemId, w => w is ProposalWidget proposal ? proposal with { Forks = forks } : w);

    /// <summary>The sources an agent cites for the question or choices <paramref name="itemId"/>.</summary>
    internal void Sources(string conversationId, string itemId, params string[] sources) =>
        Change(conversationId, itemId, w => w switch
        {
            AskWidget ask => ask with { Sources = sources },
            ChooseWidget choose => choose with { Sources = sources },
            _ => w,
        });

    /// <summary>A reply inside the thread <paramref name="itemId"/>.</summary>
    internal void Reply(string conversationId, string itemId, string from, string text, bool mine = false) =>
        Change(conversationId, itemId, w => w switch
        {
            AskWidget ask => ask with { Replies = [.. ask.Replies, new WorldMessage(from, text, Now, mine)] },
            ChooseWidget choose => choose with { Replies = [.. choose.Replies, new WorldMessage(from, text, Now, mine)] },
            _ => w,
        });

    /// <summary>Marks the thread <paramref name="itemId"/> answered.</summary>
    internal void Settle(string conversationId, string itemId) =>
        Change(conversationId, itemId, w => w is AskWidget ask ? ask with { State = AskState.Answered } : w);

    /// <summary>Marks the choices <paramref name="itemId"/> taken, by <paramref name="by"/>, with the option given.</summary>
    internal void Take(string conversationId, string itemId, string option, string by) =>
        Change(conversationId, itemId, w => w is ChooseWidget choose ? choose with { State = ChooseState.Chosen, Taken = option, TakenBy = by } : w);

    /// <summary>Ends the question or the choices <paramref name="itemId"/> as withdrawn, saying who by and why.</summary>
    internal void Withdraw(string conversationId, string itemId, string withdrawal) =>
        Change(conversationId, itemId, w => w switch
        {
            AskWidget ask => ask with { State = AskState.Withdrawn, Withdrawal = withdrawal },
            ChooseWidget choose => choose with { State = ChooseState.Withdrawn, Withdrawal = withdrawal },
            _ => w,
        });

    private List<ConversationItem> Items(string id)
    {
        if (!_said.TryGetValue(id, out var items))
        {
            _said[id] = items = [];
        }

        return items;
    }

    /// <summary>The line of a hand-over in the conversation with the id given.</summary>
    internal void ShowHandover(string conversationId, string from, HandoverState state, string note = "", string reason = "") =>
        Raise(conversationId, new HandoverWidget(from, Now, state) { Note = note, Reason = reason }, null, null);

    private string Raise(string conversationId, Widget widget, string? row, string? belongs)
    {
        var id = $"w{Items(conversationId).Count + 1}";
        Append(conversationId, id, null, widget, row, belongs);
        return id;
    }

    private void Append(string conversationId, string id, WorldMessage? message, Widget? widget, string? row, string? belongs) =>
        Items(conversationId).Add(new ConversationItem(id, message, widget) { Row = row, Belongs = belongs });

    private void Change(string conversationId, string itemId, Func<Widget, Widget> change)
    {
        var items = Items(conversationId);
        var at = items.FindIndex(i => i.Id == itemId && i.Widget is not null);
        items[at] = items[at] with { Widget = change(items[at].Widget!) };
    }

    internal void At(TimeSpan at, Action change) => _timeline.Add(new Timed
    {
        At = at,
        Do = _ =>
        {
            change();
            return false;
        },
    });

    /// <summary>A change made again and again from <paramref name="first"/> on, given how many times it has been made, until it answers false.</summary>
    internal void Every(TimeSpan period, TimeSpan first, Func<int, bool> change) => _timeline.Add(new Timed { At = first, Every = period, Do = change });

    /// <summary>Plays the rest of a task's script, a beat at a time from now on.</summary>
    internal void Play(MockTask task, TimeSpan? beat = null) =>
        Every(beat ?? BeatLength, _elapsed + (beat ?? BeatLength), _ => task.Step(Now) && task.BeatsLeft > 0);

    internal MockTask TaskAt(int index) => _tasks[index];

    internal string StepNode(MockTask task, string stepId) => WorldView.StepNodeId(task.Repository, task.TaskId, stepId);

    internal TimeSpan Elapsed => _elapsed;

    internal DateTimeOffset Clock => Now;

    /// <summary>Replaces what the feeds show with the world as it now is.</summary>
    internal void Show()
    {
        var codes = _tasks.ToDictionary(t => WorldView.TaskNodeId(t.Repository, t.TaskId), t => t.Shortcode);
        var listed = _repositories.Select(r => r.Key).ToHashSet();
        // Those behind the head of a queue the scene made wait for it, as the feed marks them.
        var queued = _repositories
            .SelectMany(r => r.Queues.SelectMany(queue => queue.Holders.Skip(1).Select((holder, at) => (Key: (r.Key, holder), Place: new MergeWait(queue.Branch, at + 2, queue.Holders.Count)))))
            .ToDictionary(q => q.Key, q => q.Place);
        TaskView[] all = [.. _tasks.Where(t => listed.Contains(t.Repository)).Select(t => queued.TryGetValue((t.Repository, t.TaskId), out var place) ? t.View with { Queued = place } : t.View).OrderByDescending(t => t.StartedAt)];
        TaskView[] tasks = [.. all.Where(t => !_archived.Contains((t.Repository, t.TaskId)))];
        RepositoryPlan[] plans = [.. _plans.Select(p => Counted(p, all))
            .Select(p => queued.TryGetValue((p.Repository, p.Plan.Address.ToString()), out var place) ? p with { Plan = PlanActivity.Queued(p.Plan, place) } : p)];
        RepositoryFollowUp[] followUps = [.. _records
            .Select(one => Core.FollowUps.Of(one.Record, one.Arrived, Now) is { } open ? new RepositoryFollowUp(one.Repository, open) : null)
            .OfType<RepositoryFollowUp>()];
        var mapped = WorldView.Of(_repositories.Select(r => r.World), tasks, plans, followUps);
        // A Desk the scene made stands in place of the plain one every repository has.
        var made = _extras.Select(n => n.Id).ToHashSet();
        WorldNode[] nodes =
        [
            .. mapped.Nodes.Where(n => !made.Contains(n.Id)).Select(n => n.TaskId is { } id && n.Address is { } address
                ? n with { Address = codes[WorldView.TaskNodeId(n.Repository!, id)] + address[id.Length..], MayBeTalkedTo = _talkable.Contains(n.Id) || (n.Kind == NodeKind.Task && all.FirstOrDefault(t => t.Repository == n.Repository && t.TaskId == id) is { } asking && QuestionWidgets.Asks(asking)) }
                : n.Kind == NodeKind.Plan && _talkable.Contains(n.Id) ? n with { MayBeTalkedTo = true }
                : n),
            // A pause holds a Desk the scene made as it holds the plain one.
            .. _extras.Where(n => listed.Contains(n.Repository!)).Select(n => n.Kind == NodeKind.Desk && mapped.Find(n.Id) is { PausedBy: { } by } held
                ? n with { PausedBy = by, State = held.State }
                : n),
        ];
        var world = new WorldView(nodes, [.. mapped.Links, .. _links]);
        var waiting = _said.Where(c => _talkable.Contains(c.Key) && c.Value.Any(i => i.Widget is { WaitsHere: true })).Select(c => c.Key).ToHashSet();
        if (waiting.Count > 0)
        {
            var tasksAsking = nodes.Where(n => waiting.Contains(n.Id) && n.TaskId is not null).Select(n => WorldView.TaskNodeId(n.Repository!, n.TaskId!)).ToHashSet();
            nodes = [.. WaitRule.Inside([.. nodes.Select(n => waiting.Contains(n.Id) || tasksAsking.Contains(n.Id) ? WaitRule.Asking(n) : n)], [])];
        }

        _shown = new Shown([.. _repositories], tasks, [.. all.Except(tasks).Select(t => t with { Address = codes[WorldView.TaskNodeId(t.Repository, t.TaskId)] })], [.. plans.Where(p => listed.Contains(p.Repository))], [.. followUps.Where(one => listed.Contains(one.Repository))], new WorldView(nodes, world.Links.Where(l => world.Find(l.From) is not null && world.Find(l.To) is not null)));
        _machine = MachineOf(ShowsMachine ? tasks : [], codes, ClaimCommand, LineHeldBy, BranchCheckWaits);
    }

    /// <summary>Whose checks hold the machine's budget and whose wait for it, read from the tasks as they are shown.</summary>
    private static MachineView MachineOf(IEnumerable<TaskView> tasks, Dictionary<string, string> codes, string? command, Lack? lacks, bool branchCheckWaits)
    {
        List<MachineEntry> held = [];
        List<MachineEntry> waiting = [];
        foreach (var task in tasks)
        {
            var code = codes.GetValueOrDefault(WorldView.TaskNodeId(task.Repository, task.TaskId));
            foreach (var step in task.Steps.Where(s => s.Step.Kind == StepKind.Check && s.Status == StepStatus.Running && s.Attempts.Count > 0))
            {
                var attempt = step.Attempts[^1];
                var queued = attempt.QueuedCheck;
                (queued is null ? held : waiting).Add(new MachineEntry(task.TaskId, step.Step.Id, Scenes.ClaimMemoryMb, Scenes.ClaimCpus, queued?.Since ?? attempt.StartedAt, task.Repository, code, task.Name,
                    queued is null ? Scenes.ClaimHoldsMb : null, queued is null ? command : null));
            }
        }

        MachineEntry[] claims = [.. held.OrderBy(e => e.Since)];
        List<MachineEntry> line = [.. waiting.OrderBy(e => e.Since)];
        if (branchCheckWaits && claims.Length + line.Count > 0)
        {
            line.Add(new MachineEntry("DEM-PL-1", "branch check", Scenes.ClaimMemoryMb, Scenes.ClaimCpus, claims.Concat(line).Max(e => e.Since), "demo", BranchCheck: true));
        }

        MachineEntry[] waiters = [.. line];
        return new MachineView(Scenes.BudgetMemoryMb, Scenes.BudgetCpus, claims.Sum(e => e.MemoryMb), claims.Sum(e => e.Cpus), claims, waiters)
        {
            Lacks = lacks,
            MemoryLoad = new(Scenes.MachineMemoryMb, Scenes.OtherMemoryMb + claims.Sum(e => e.HoldsMb ?? 0), Scenes.OtherMemoryMb),
            CpuLoad = new(Scenes.MachineCpus, Scenes.OtherCpus + claims.Sum(e => e.Cpus), Scenes.OtherCpus),
        };
    }

    private Task<CommandOutcome> Do(Func<CommandOutcome> command)
    {
        CommandOutcome outcome;
        lock (_gate)
        {
            outcome = command();
            if (outcome.Done)
            {
                Show();
            }
        }

        if (outcome.Done)
        {
            Changed?.Invoke();
        }

        return Task.FromResult(outcome);
    }

    private static string Prefix(string repository)
    {
        var letters = new string([.. repository.Where(char.IsAsciiLetterOrDigit).Take(3)]).ToUpperInvariant();
        return letters.Length == 0 ? "REP" : letters;
    }

    private static string Clean(string path) => path.Trim() is { Length: > 1 } text ? text.TrimEnd('/') : "/";

    private static string? Above(string folder) =>
        folder == "/" ? null : folder.LastIndexOf('/') is > 0 and var slash ? folder[..slash] : "/";

    private static string Name(string folder) => folder[(folder.LastIndexOf('/') + 1)..];

    /// <summary>The plan with what the tasks of its steps have used, as their own views count it.</summary>
    private static RepositoryPlan Counted(RepositoryPlan plan, IReadOnlyList<TaskView> tasks)
    {
        if (plan.Plan.Spent is not { } spent)
        {
            return plan;
        }

        var ids = plan.Plan.Steps.SelectMany(s => s.TaskIds).ToHashSet();
        var address = plan.Plan.Address.ToString();
        var used = tasks.Where(t => t.Repository == plan.Repository && (ids.Contains(t.TaskId) || t.Mends == address)).Sum(t => t.WeightedTokens ?? 0);
        return plan with { Plan = plan.Plan with { Spent = spent with { Tasks = used } } };
    }

    private sealed record Shown(IReadOnlyList<RepositoryView> Repositories, IReadOnlyList<TaskView> Tasks, IReadOnlyList<TaskView> Archived, IReadOnlyList<RepositoryPlan> Plans, IReadOnlyList<RepositoryFollowUp> FollowUps, WorldView World);

    private sealed class Timed
    {
        public TimeSpan At;
        public TimeSpan? Every;
        public int Count;
        public required Func<int, bool> Do;
    }
}
