using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>
/// Follows the list of repositories, the task folders of each and the list of archived tasks by reading them on
/// a timer, and when asked. It writes nothing but the records of ended tasks, through <see cref="TaskRecords"/>.
/// </summary>
public sealed class FolderTaskFeed : BackgroundService, ITaskFeed
{
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    /// <summary>How long a repository found missing is left before it is looked for again.</summary>
    public static readonly TimeSpan MissingInterval = TimeSpan.FromSeconds(10);

    /// <summary>How often the timer looks at the tasks that have ended. Every other reading looks at them all.</summary>
    public static readonly TimeSpan EndedInterval = TimeSpan.FromSeconds(5);

    /// <summary>How long a reading asked for by a command waits for repositories being looked for.</summary>
    public static readonly TimeSpan SeekPatience = TimeSpan.FromSeconds(5);

    private readonly IRepositorySource _source;
    private readonly ILogger<FolderTaskFeed> _logger;
    private readonly TimeProvider _time;
    private readonly IPauses? _pauses;
    private readonly IMergeQueues? _queues;
    private readonly Func<string, TaskArchive?> _open;
    private readonly ArchivedTasks? _archive;
    private readonly string? _dataFolder;
    private readonly SpendingLimitFactory _limits;
    private readonly Salon.SourceControl.ISourceControl _sourceControl;
    private readonly ReadingRepositoryFactory _readers;
    private readonly OutsideMet _outside;
    private readonly TaskRecordsFactory _records;
    private readonly BuildWork? _builds;
    private readonly PlanActivityReading _activity;
    private readonly Func<string, bool> _isRepository;
    private IReadOnlyList<ArchivedTask> _archived = [];
    private readonly Lock _gate = new();
    private readonly Dictionary<string, Watched> _watched = [];
    private IReadOnlyList<string> _order = [];
    private string? _problem;
    private bool _looked;
    private long? _endedLooked;
    private readonly TaskListing.WholeFolders _whole = new();
    private readonly Lock _requests = new();
    private bool _requested;
    private bool _answering;
    private volatile Snapshot _snapshot = new([], [], [], new Dictionary<(string, string), TaskView>(), null);

    /// <param name="open">Opens the repository at a path, or gives null when it is not there. Asked outside the feed's lock.</param>
    /// <param name="archive">Which tasks are archived. Without it none are.</param>
    /// <param name="dataFolder">Salon's data folder, where plans' owners keep their conversations. Without it a plan's spending counts its tasks alone.</param>
    /// <param name="sourceControl">The source control the plans are read through.</param>
    /// <param name="isRepository">Whether a folder is a repository. Without it, whether it holds a <c>.git</c>.</param>
    /// <param name="readers">The program's one factory of readers, through which plans are read.</param>
    /// <param name="builds">Says whether the running build holds a human step's work. Without it nothing is said of that.</param>
    public FolderTaskFeed(IRepositorySource source, ILogger<FolderTaskFeed> logger, Salon.SourceControl.ISourceControl sourceControl, OutsideMet outside, PlanActivityReading activity,
        TimeProvider time, string? dataFolder, SpendingLimitFactory spending, PausesMaker pauses, MergeQueuesMaker queues, ReadingRepositoryFactory readers, TaskRecordsFactory records, Func<string, TaskArchive?>? open = null, ArchivedTasks? archive = null, Func<string, bool>? isRepository = null,
        BuildWork? builds = null)
    {
        _builds = builds;
        _pauses = dataFolder is null ? null : pauses(dataFolder);
        _queues = dataFolder is null ? null : queues(dataFolder);
        _sourceControl = sourceControl;
        _readers = readers;
        _records = records;
        _outside = outside;
        _activity = activity;
        _isRepository = isRepository ?? (folder => System.IO.Path.Exists(System.IO.Path.Combine(folder, ".git")));
        _dataFolder = dataFolder;
        _archive = archive;
        _source = source;
        _logger = logger;
        _time = time;
        _limits = spending;
        _open = open ?? (path => RepositoryList.IsPresent(path, sourceControl) ? new TaskArchive(path, sourceControl) : null);
    }

    public event Action? Changed;

    /// <summary>Reads recorded quotations from the repositories listed now.</summary>
    internal GateSources Sources => new(_source, _sourceControl);

    internal RecordReader Records => new(_source);

    internal EvidenceReader Evidence => new(_source, _sourceControl);

    /// <summary>Reads what of a repository is paused. Returns whether that, or why it could not be read, has changed.</summary>
    private bool ReadPauses(Watched repository)
    {
        if (_pauses is null || repository.Tasks is null)
        {
            return false;
        }

        IReadOnlyList<PauseNode> paused = repository.Paused;
        string? problem = null;
        try
        {
            var opened = repository.Opened ??= PlanLandings.Open(repository.Path, _sourceControl);
            var recorded = _pauses.Recorded(opened);
            // What is recorded is shown also where the Specialists' pauses cannot be read.
            paused = [.. recorded, .. repository.Paused.Where(node => node.Kind == PauseKind.Specialist)];
            var named = repository.Tasks.Views.Select(v => v.Specialist).OfType<string>()
                .Where(name => name.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase);
            paused = [.. recorded, .. _pauses.PausedSpecialists(opened, named)];
        }
        catch (Exception e) when (e is SalonSetupException or GitException or Salon.SourceControl.SourceControlException)
        {
            problem = e.Message;
        }

        if (problem == repository.PauseProblem && paused.SequenceEqual(repository.Paused))
        {
            return false;
        }

        (repository.Paused, repository.PauseProblem) = (paused, problem);
        return true;
    }

    /// <summary>
    /// Reads the merge queues of a repository that someone waits in. Returns whether who waits where, or why it could
    /// not be read, has changed.
    /// </summary>
    private bool ReadQueues(Watched repository)
    {
        if (_queues is null || repository.Tasks is null)
        {
            return false;
        }

        // What cannot be read is never taken to be empty: the last reading stands.
        var read = repository.Queues;
        string? problem = null;
        try
        {
            read = _queues.ReadWaited(repository.Opened ??= PlanLandings.Open(repository.Path, _sourceControl));
        }
        catch (Exception e) when (e is MergeQueueUnavailableException or SalonSetupException or GitException or Salon.SourceControl.SourceControlException)
        {
            problem = e.Message;
        }

        IReadOnlyList<MergeQueue> waited =
        [
            .. read.Where(queue => queue.Places.Count > 1)
                .OrderBy(queue => queue.Branch, StringComparer.Ordinal),
        ];

        static IEnumerable<string> Said(IReadOnlyList<MergeQueue> queues) => queues.SelectMany(queue => queue.Places.Select(place => $"{queue.Branch}\n{place.Holder}"));

        if (problem == repository.QueueProblem && Said(waited).SequenceEqual(Said(repository.Queues)))
        {
            return false;
        }

        (repository.Queues, repository.QueueProblem) = (waited, problem);
        return true;
    }

    /// <summary>Where the holder waits behind the head of a queue; null where it does not.</summary>
    private static MergeWait? PlaceOf(Watched repository, string holder) => repository.Queues
        .SelectMany(queue => queue.Places.Select((place, at) => (place.Holder, Stands: new MergeWait(queue.Branch, at + 1, queue.Places.Count))))
        .FirstOrDefault(found => found.Stands.Place > 1 && string.Equals(found.Holder, holder, StringComparison.OrdinalIgnoreCase)).Stands;

    // A place says nothing of a task that has asked, ended or merged: it is on its way out of the queue.
    private static TaskView Marked(Watched repository, TaskView task) =>
        task is { Outcome: TaskOutcome.Running or TaskOutcome.Approved, GivenUp: false, WaitsOnAnswers: false, Merge: not { Done: true } }
            && PlaceOf(repository, task.TaskId) is { } place
            ? task with { Queued = place }
            : task;

    private static RepositoryPlan Marked(Watched repository, RepositoryPlan plan) =>
        PlaceOf(repository, plan.Plan.Address.ToString()) is { } place ? plan with { Plan = PlanActivity.Queued(plan.Plan, place) } : plan;

    /// <summary>The queues as shown, with what each head is doing as its own state tells it.</summary>
    // With no queue it is the one empty list, so that a repository read again is equal to what it was.
    private static IReadOnlyList<ShownQueue> Shown(Watched repository, IReadOnlyList<TaskView> tasks, IReadOnlyList<RepositoryPlan> plans) => repository.Queues.Count == 0 ? [] :
    [
        .. repository.Queues.Select(queue =>
        {
            var head = queue.Places[0].Holder;
            var plan = plans.FirstOrDefault(p => p.Repository == repository.Key && string.Equals(p.Plan.Address.ToString(), head, StringComparison.OrdinalIgnoreCase));
            var doing = plan is not null
                ? plan.Plan.HeadDoing
                : tasks.FirstOrDefault(t => t.Repository == repository.Key && string.Equals(t.TaskId, head, StringComparison.OrdinalIgnoreCase))?.HeadDoing(queue.Branch);
            return new ShownQueue(queue.Branch, [.. queue.Places.Select(place => place.Holder)], doing);
        }),
    ];

    private volatile RefreshTimes _times = new();

    /// <summary>What the feed has read of the tasks' files so far.</summary>
    internal FeedReads Reads { get; } = new();

    /// <summary>Where the last reading spent its time.</summary>
    internal RefreshTimes LastTimes => _times;

    /// <summary>
    /// How long a reading spent on each phase, summed over the repositories and tasks. <c>Total</c> is the whole
    /// reading; <c>Wait</c> is the time spent waiting for repositories being looked for, which is where a first
    /// reading opens them. Phases are not disjoint: <c>Head</c> is within <c>Unapproved</c>.
    /// </summary>
    internal sealed record RefreshTimes
    {
        public TimeSpan Total { get; init; }
        public TimeSpan Wait { get; init; }
        public TimeSpan Icon { get; init; }
        public TimeSpan DrivenBy { get; init; }
        public TimeSpan Identity { get; init; }
        public TimeSpan Workflow { get; init; }
        public TimeSpan LogRead { get; init; }
        public TimeSpan Kept { get; init; }
        public TimeSpan Build { get; init; }

        /// <summary>Opening the repository to resolve branches in.</summary>
        public TimeSpan Open { get; init; }

        /// <summary><c>ResolveBranch</c> and <c>BranchExists</c> of the approved plans.</summary>
        public TimeSpan Resolves { get; init; }

        public TimeSpan Escalations { get; init; }
        public TimeSpan Unapproved { get; init; }
        public TimeSpan Head { get; init; }
    }

    /// <summary>Ticks of <see cref="Stopwatch"/> spent on each phase of one reading.</summary>
    private sealed class Clock
    {
        public long Icon, DrivenBy, Identity, Workflow, LogRead, Kept, Build, Open, Resolves, Escalations, Unapproved, Head;

        public RefreshTimes Of(TimeSpan total, TimeSpan wait) => new()
        {
            Total = total, Wait = wait, Icon = Span(Icon), DrivenBy = Span(DrivenBy), Identity = Span(Identity), Workflow = Span(Workflow),
            LogRead = Span(LogRead), Kept = Span(Kept), Build = Span(Build), Open = Span(Open), Resolves = Span(Resolves),
            Escalations = Span(Escalations), Unapproved = Span(Unapproved), Head = Span(Head),
        };

        private static TimeSpan Span(long ticks) => Stopwatch.GetElapsedTime(0, ticks);
    }

    public IReadOnlyList<RepositoryView> Repositories => _snapshot.Repositories;

    public string? Problem => _snapshot.Problem;

    public IReadOnlyList<TaskView> Tasks => _snapshot.Tasks;

    public IReadOnlyList<TaskView> Archived => _snapshot.Archived;

    public IReadOnlyList<RepositoryPlan> Plans => _snapshot.PlansOf ?? [];

    public IReadOnlyList<RepositoryFollowUp> FollowUps => _snapshot.FollowUpsOf ?? [];

    public TaskView? Find(string repository, string taskId) => _snapshot.ById.GetValueOrDefault((repository, taskId));

    /// <summary>
    /// A task that is not stripped is answered from memory. A stripped one is read from its log, apart from the last few so
    /// read. Null where it cannot be read.
    /// </summary>
    public Task<TaskView?> WholeAsync(string repository, string taskId)
    {
        var found = Find(repository, taskId);
        if (found is not { Stripped: true })
        {
            return Task.FromResult(found);
        }

        return Task.Run(() =>
        {
            try
            {
                return _snapshot.RepositoryTasksOf?.GetValueOrDefault(repository)?.ReadWhole(taskId) is { } whole ? whole with { Queued = found.Queued } : null;
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Reading task {TaskId} again from its log failed.", taskId);
                return null;
            }
        });
    }

    public Task<string?> ChangeAsync(string repository, string taskId) =>
        Find(repository, taskId) is { BaseCommit: { } from, WorkHead: { } to } && Archive(repository) is { } archive
            ? Task.Run(() => Quietly(() => archive.Change(from, to)))
            : Task.FromResult<string?>(null);

    public Task<ChangeSize?> ChangeSizeAsync(string repository, string taskId) =>
        Find(repository, taskId) is { BaseCommit: { } from, WorkHead: { } to } && Archive(repository) is { } archive
            ? Task.Run(() => Quietly(() => archive.Size(from, to)))
            : Task.FromResult<ChangeSize?>(null);

    public Task<IReadOnlyList<LandingTask>?> LandingTasksAsync(string repository, Address plan, PlanLanding landing) =>
        _snapshot.Repositories.FirstOrDefault(r => r.Key == repository) is { Path: var path }
            ? Task.Run(() => Quietly(() => GateQuoting.LandingTasks(PlanLandings.Open(path, _sourceControl), new PlanLog(path, plan), landing)))
            : Task.FromResult<IReadOnlyList<LandingTask>?>(null);

    public Task<LandingDiff?> LandingDiffAsync(string repository, Address plan, PlanLanding landing) =>
        _snapshot.Repositories.FirstOrDefault(r => r.Key == repository) is { Path: var path }
            ? Task.Run(() => Quietly(() => PlanLandings.ReadDiff(PlanLandings.Open(path, _sourceControl), new PlanLog(path, plan), landing)))
            : Task.FromResult<LandingDiff?>(null);

    public Task<WrittenPlan?> PlanAsync(string repository, string taskId) =>
        Find(repository, taskId) is { WritesPlan: { } plan, BaseCommit: { } from, WorkHead: { } to } task && Archive(repository) is { } archive
            ? Task.Run(() => Quietly(() => archive.Plan(task.RewrittenDocument, plan, from, to)))
            : Task.FromResult<WrittenPlan?>(null);

    public Task<string?> RecordAsync(string repository, string taskId, string fileName)
    {
        if (Find(repository, taskId) is not { } task || Archive(repository) is not { } archive)
        {
            return Task.FromResult<string?>(null);
        }

        var commit = fileName == ITaskFeed.Summary ? task.SummaryCommit : task.OutcomeCommit;
        return Task.Run(() => Quietly(() => archive.Record(taskId, fileName, commit)));
    }

    /// <summary>The name is matched against what the log records before any path is made of it.</summary>
    public async Task<FeedbackPicture?> PictureAsync(string repository, string taskId, string name)
    {
        if (Archive(repository) is not { } archive || await WholeAsync(repository, taskId) is not { } task)
        {
            return null;
        }

        var kept = task.Steps
            .SelectMany(step => step.Attempts)
            .SelectMany(attempt => attempt.Transcript)
            .SelectMany(item => item.Call?.Pictures ?? [])
            .Any(picture => picture.NotKept is null && string.Equals(picture.Name, name, StringComparison.Ordinal));
        return !kept
            ? null
            : await Task.Run(() => Quietly(() => archive.PlainFolder(taskId) is { } folder && new LookStore(folder).Read(name) is { } bytes
                ? new FeedbackPicture("image/png", bytes)
                : null));
    }

    /// <summary>The forks that hold work in a listed checkout, for a page that shows what they hold.</summary>
    internal ForkHolds Holds(string dataFolder, string repository, string path) =>
        ForkHoldsFactory.Of(_sourceControl, _time).For(dataFolder, repository, path);

    /// <summary>Reads the list and what is new in every task folder, waiting for repositories being looked for. Returns whether anything changed.</summary>
    public bool Refresh() => Refresh(wait: true);

    /// <summary>
    /// Asks for what <see cref="Refresh()"/> reads to be read on another thread, and returns at once. A request made
    /// during such a reading leads to one more after it. A repository still being looked for is read once found.
    /// </summary>
    public void RequestRefresh()
    {
        lock (_requests)
        {
            _requested = true;
            if (_answering)
            {
                return;
            }

            _answering = true;
        }

        _ = TaskListing.Apart(() => Task.Run(AnswerRequests));
    }

    private void AnswerRequests()
    {
        while (true)
        {
            lock (_requests)
            {
                if (!_requested)
                {
                    _answering = false;
                    return;
                }

                _requested = false;
            }

            try
            {
                // Waiting here for a repository that does not answer would hold up the requests that follow.
                Refresh(wait: false, requested: true);
            }
            catch (Exception e)
            {
                _logger.LogWarning(e, "Reading the task folders failed; trying again.");
            }
        }
    }

    /// <summary>Taken from the last reading, so that a page asking for text does not wait for the next.</summary>
    private TaskArchive? Archive(string repository) => _snapshot.Archives?.GetValueOrDefault(repository);

    /// <summary>The commit a branch of the checkout stands at; null where it cannot be read, as where the branch is gone.</summary>
    internal string? BranchTip(string path, string branch)
    {
        try
        {
            return PlanLandings.Open(path, _sourceControl).ResolveBranch(branch);
        }
        catch (Exception e) when (e is SalonSetupException or GitException or Salon.SourceControl.SourceControlException)
        {
            return null;
        }
    }

    /// <summary>A page asking for what it cannot have is given none, not an error that would end the page.</summary>
    private T? Quietly<T>(Func<T?> read)
        where T : class
    {
        try
        {
            return read();
        }
        catch (Exception e)
        {
            _logger.LogWarning(e, "Reading from the repository failed.");
            return null;
        }
    }

    /// <summary>The timer's reading.</summary>
    internal bool Tick() => Refresh(wait: false);

    private bool Refresh(bool wait, bool requested = false)
    {
        var changed = false;
        var started = Stopwatch.GetTimestamp();
        var clock = new Clock();
        var waited = TimeSpan.Zero;
        Task[] seeking;
        lock (_gate)
        {
            // Both lists are read under the lock, so that of two readings at once the older is never kept over the newer.
            IReadOnlyList<ListedRepository>? listed = null;
            string? problem = null;
            try
            {
                listed = _source.Read();
            }
            catch (RepositoryListException e)
            {
                problem = e.Message;
            }

            // A list of archived tasks that cannot be read leaves the last reading of it standing.
            IReadOnlyList<ArchivedTask>? archived = null;
            try
            {
                archived = _archive?.Read();
            }
            catch (ArchivedTasksException e)
            {
                _logger.LogWarning("{Message}", e.Message);
            }

            if (problem != _problem)
            {
                _problem = problem;
                changed = true;
            }

            if (archived is not null && !archived.SequenceEqual(_archived))
            {
                _archived = archived;
                changed = true;
            }

            if (listed is not null)
            {
                changed |= Follow(listed);
            }

            foreach (var repository in _watched.Values.Where(w => w.Tasks is null && w.Seeking is null && (!w.Sought || _time.GetElapsedTime(w.SoughtAt) >= MissingInterval)))
            {
                repository.Seeking = TaskListing.Apart(() => Task.Run(() => Seek(repository)));
            }

            if (requested)
            {
                foreach (var repository in _watched.Values.Where(w => w.Seeking is not null))
                {
                    repository.Awaited = true;
                }
            }

            seeking = [.. _watched.Values.Select(w => w.Seeking).OfType<Task>()];
        }

        if (wait)
        {
            var waitedAt = Stopwatch.GetTimestamp();
            Task.WaitAll(seeking, SeekPatience);
            waited = Stopwatch.GetElapsedTime(waitedAt);
        }

        lock (_gate)
        {
            // Closed with this block, before the listeners are told.
            // It writes to no task's log, so its readers may share each record.
            var ended = wait || requested || _endedLooked is not { } endedAt || _time.GetElapsedTime(endedAt) >= EndedInterval;
            if (ended)
            {
                _endedLooked = _time.GetTimestamp();
                _whole.Forget();
            }

            using var look = TaskListing.Open(sharingRecords: true, _whole);
            foreach (var repository in _watched.Values)
            {
                if (repository.Tasks is null)
                {
                    continue;
                }

                if (!_isRepository(repository.Path))
                {
                    repository.Tasks = null;
                    repository.Plans = null;
                    repository.Records = null;
                    repository.SoughtAt = _time.GetTimestamp();
                    changed = true;
                    continue;
                }

                var iconAt = Stopwatch.GetTimestamp();
                var icon = RepositoryIcon.DataAddress(repository.Path);
                clock.Icon += Stopwatch.GetTimestamp() - iconAt;
                if (icon != repository.Icon)
                {
                    repository.Icon = icon;
                    changed = true;
                }

                changed |= repository.Tasks.Refresh(clock, ended);
                changed |= repository.Plans?.Refresh(_logger, clock, ended) ?? false;
                changed |= repository.Records?.Refresh(_logger, _time.GetUtcNow()) ?? false;
                changed |= ReadPauses(repository);
                changed |= ReadQueues(repository);
            }

            _times = clock.Of(Stopwatch.GetElapsedTime(started), waited);

            changed |= _looked;
            _looked = false;
            if (changed)
            {
                var tasks = _watched.Values.SelectMany(w => (w.Tasks?.Views ?? []).Select(task => Marked(w, task)))
                    .OrderByDescending(v => v.StartedAt ?? DateTimeOffset.MinValue)
                    .ThenByDescending(v => v.TaskId, StringComparer.Ordinal)
                    .ThenBy(v => v.Repository, StringComparer.Ordinal)
                    .ToList();
                IReadOnlyList<RepositoryPlan> plans = [.. _order.Select(key => _watched[key]).SelectMany(w => (w.Plans?.Plans ?? []).Select(plan => Marked(w, plan)))];
                var repositories = _order.Select(key => _watched[key]).Select(w => new RepositoryView(w.Key, w.Path, w.Sought && w.Tasks is null, w.Tasks is null ? null : w.Icon)
                {
                    Paused = w.Paused, PauseProblem = w.PauseProblem, Queues = Shown(w, tasks, plans), QueueProblem = w.QueueProblem, Checkout = GateSources.CheckoutOf(w.Path),
                    Prefix = w.Tasks?.Prefix,
                }).ToList();
                var apart = tasks.ToLookup(v => ArchivedTasks.Holds(_archived, _watched[v.Repository].Path, v.TaskId));
                _snapshot = new Snapshot(repositories, [.. apart[false]], [.. apart[true]], tasks.ToDictionary(v => (v.Repository, v.TaskId)),
                    _problem,
                    plans,
                    _watched.Values.Where(w => w.Tasks is not null).ToDictionary(w => w.Key, w => w.Tasks!.Archive),
                    _watched.Values.Where(w => w.Tasks is not null).ToDictionary(w => w.Key, w => w.Tasks!),
                    _watched.Values.Where(w => w.Tasks is not null).ToDictionary(w => w.Key, Unread),
                    [.. _order.SelectMany(key => _watched[key].Records?.FollowUps ?? [])]);
            }
        }

        if (changed)
        {
            foreach (var listener in Changed?.GetInvocationList() ?? [])
            {
                try
                {
                    ((Action)listener)();
                }
                catch (Exception e)
                {
                    _logger.LogWarning(e, "A listener to the task feed failed.");
                }
            }
        }

        return changed;
    }

    /// <summary>What a found repository holds that could not be read, by node id; a plan's escalations are named apart from the plan.</summary>
    private static IReadOnlyList<string> Unread(Watched repository) =>
    [
        .. repository.Tasks!.Unread.Select(id => WorldView.TaskNodeId(repository.Key, id)),
        .. (repository.Plans?.Unread ?? []).Select(plan => WorldView.PlanNodeId(repository.Key, plan)),
        .. (repository.Plans?.Unread ?? []).Concat(repository.Plans?.UnreadEscalations ?? [])
            .Select(plan => EscalationsOf(WorldView.PlanNodeId(repository.Key, plan))),
        .. (repository.Plans?.UnreadAfter ?? []).Select(plan => AfterOf(WorldView.PlanNodeId(repository.Key, plan))),
        .. repository.Plans is { UnapprovedUnread: true } ? [UnapprovedOf(repository.Key)] : Array.Empty<string>(),
        .. repository.Records?.Unread ?? [],
    ];

    /// <summary>How all of a repository's follow-up records are named in what could not be read.</summary>
    internal static string RecordsOf(string repository) => $"records:{repository}";

    /// <summary>How a plan's escalations are named in what could not be read.</summary>
    internal static string EscalationsOf(string planNodeId) => $"escalations:{planNodeId}";

    /// <summary>How what a plan comes after outside itself is named in what could not be read.</summary>
    internal static string AfterOf(string planNodeId) => $"after:{planNodeId}";

    /// <summary>How a repository's plans that are not approved are named in what could not be read.</summary>
    internal static string UnapprovedOf(string repository) => $"unapproved:{repository}";

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> NothingFound = new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>
    /// The repositories that have been found and read, each with what in it could not be. It is another instance after
    /// each change of what the feed holds.
    /// </summary>
    internal IReadOnlyDictionary<string, IReadOnlyList<string>> Found => _snapshot.UnreadOf ?? NothingFound;

    /// <summary>Brings what is watched in line with the list. Returns whether the list differs from the last one followed.</summary>
    private bool Follow(IReadOnlyList<ListedRepository> listed)
    {
        var changed = false;
        foreach (var gone in _watched.Values.Where(w => !listed.Any(l => l.Key == w.Key && l.Path == w.Path)).ToList())
        {
            _watched.Remove(gone.Key);
            changed = true;
        }

        foreach (var repository in listed)
        {
            if (!_watched.ContainsKey(repository.Key))
            {
                _watched[repository.Key] = new Watched(repository.Key, repository.Path);
                changed = true;
            }
        }

        var order = listed.Select(l => l.Key).ToList();
        changed |= !order.SequenceEqual(_order);
        _order = order;
        return changed;
    }

    private void Seek(Watched repository)
    {
        TaskArchive? archive = null;
        try
        {
            archive = _open(repository.Path);
        }
        catch (Exception e)
        {
            _logger.LogWarning(e, "Looking for the repository at {Path} failed.", repository.Path);
        }

        bool awaited;
        lock (_gate)
        {
            _looked |= !repository.Sought || archive is not null;
            repository.Seeking = null;
            repository.Sought = true;
            repository.SoughtAt = _time.GetTimestamp();
            repository.Tasks = archive is null ? null : new RepositoryTasks(repository.Key, archive, _records.Over(archive), Reads,
                _dataFolder is null ? null : Holds(_dataFolder, repository.Key, repository.Path), _time, _logger);
            repository.Plans = repository.Tasks is null ? null : new RepositoryPlans(repository.Key, repository.Path, _dataFolder, _sourceControl, _readers.Reader(), _outside, _activity, Reads, repository.Tasks, _limits, _builds, _time);
            repository.Records = repository.Tasks is null ? null : new RepositoryRecords(repository.Key, repository.Path, _sourceControl, _builds,
                _dataFolder is null ? null : new RecordsDesk(DeskRoom.Folder(_dataFolder, repository.Key), new ProposalWaits(
                    _dataFolder, repository.Key, repository.Path, new TaskStates(repository.Path, new TaskArchiveFactory(_sourceControl)), _sourceControl, _outside,
                    ForkHoldsFactory.Of(_sourceControl, _time).For(_dataFolder, repository.Key, repository.Path))));
            (awaited, repository.Awaited) = (repository.Awaited, false);
        }

        if (awaited)
        {
            RequestRefresh();
        }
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
                    Tick();
                }
                catch (Exception e)
                {
                    _logger.LogWarning(e, "Reading the task folders failed; trying again.");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private sealed record Snapshot(
        IReadOnlyList<RepositoryView> Repositories,
        IReadOnlyList<TaskView> Tasks,
        IReadOnlyList<TaskView> Archived,
        IReadOnlyDictionary<(string Repository, string TaskId), TaskView> ById,
        string? Problem,
        IReadOnlyList<RepositoryPlan>? PlansOf = null,
        IReadOnlyDictionary<string, TaskArchive>? Archives = null,
        IReadOnlyDictionary<string, RepositoryTasks>? RepositoryTasksOf = null,
        IReadOnlyDictionary<string, IReadOnlyList<string>>? UnreadOf = null,
        IReadOnlyList<RepositoryFollowUp>? FollowUpsOf = null);

    /// <summary>
    /// How the checkout's branch files stand, so that a branch made, moved or deleted by git, or a checkout changed,
    /// is not hidden by an answer held from before. Empty where the checkout has no <c>.git</c> folder.
    /// </summary>
    internal static string RefsStamp(string checkout)
    {
        var git = System.IO.Path.Combine(checkout, ".git");
        if (!Directory.Exists(git))
        {
            return "";
        }

        var heads = System.IO.Path.Combine(git, "refs", "heads");
        // Git replaces a ref file or packed-refs by renaming over it, which moves its folder's time.
        var folders = (Directory.Exists(heads) ? Directory.EnumerateDirectories(heads, "*", SearchOption.AllDirectories) : [])
            .Concat([git, heads])
            .Select(folder => $"{folder}:{Directory.GetLastWriteTimeUtc(folder).Ticks}")
            .Order(StringComparer.Ordinal);
        return string.Join("|", folders);
    }

    /// <summary>
    /// The approved plans of one repository, read from their logs and documents. A plan is read again only when its log
    /// or its branch's tip has changed; otherwise the view last made stands, so a quiet repository costs a look at each
    /// log file's size and time and a resolve of each branch. What a running plan has used, and what stands escalated,
    /// also move with the logs of the plan's tasks and of its owner, which is what its spending is counted from: when
    /// one of those changes in size or time, those two alone are read again.
    /// </summary>
    private sealed class RepositoryPlans(string key, string path, string? dataFolder, Salon.SourceControl.ISourceControl sourceControl, RepositoryReader reader, OutsideMet outside, PlanActivityReading activity,
        FeedReads reads, RepositoryTasks tasks, SpendingLimitFactory limits, BuildWork? builds, TimeProvider time)
    {
        private readonly Dictionary<string, Read> _read = [];

        /// <summary>The stamp of each log whose plan is not approved or has no branch or document, which is not opened again until it moves.</summary>
        private readonly Dictionary<string, (long, DateTime)> _notShown = [];

        private Salon.SourceControl.IRepository? _repository;
        private TaskArchive? _tasks;

        private readonly UnfinishedTasks _underWay = new();
        private SpendingLimit? _spending;
        private ProposalWaits? _waits;
        private readonly ForkHolds? _forks = dataFolder is null ? null : ForkHoldsFactory.Of(sourceControl, time).For(dataFolder, key, path);
        private (string Stamp, string Standing) _forked = ("", "");

        // A fork put, answered, acted on or withdrawn moves nothing of a plan's.
        private bool ForksMoved()
        {
            try
            {
                if (_forks?.Stamp() is not { } stamp || stamp == _forked.Stamp)
                {
                    return false;
                }

                var standing = _forks.Standing();
                var moved = standing != _forked.Standing;
                _forked = (stamp, standing);
                return moved;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return false;
            }
        }

        // Why no turn is coming for an answered fork comes and goes with its standing the same: a failed turn, a pause, a limit.
        private static bool Answered(IReadOnlyList<PlanStepView> steps) =>
            steps.Any(step => step.Forks.Any(fork => fork.Still.Length > 0) || Answered(step.Parts));

        private static bool Answered(PlanView plan) =>
            Answered(plan.Steps) || plan.Landing?.Forks.Any(fork => fork.Still.Length > 0) == true;

        /// <summary>That of the reading under way, which the methods it calls add to.</summary>
        private Clock? _clock;

        public IReadOnlyList<RepositoryPlan> Plans { get; private set; } = [];

        private readonly HashSet<Address> _unread = [];

        /// <summary>The plans the last reading left off the page because they could not be read.</summary>
        public IEnumerable<Address> Unread => _unread;

        /// <summary>The plans whose last judging could not read something they come after outside themselves.</summary>
        public IEnumerable<Address> UnreadAfter => _read.Values.Where(r => r.AfterUnread).Select(r => r.Plan.Plan.Address);

        /// <summary>Whether the last reading left the plans that are not approved off the page because they could not be read.</summary>
        public bool UnapprovedUnread { get; private set; }

        /// <summary>The approved plans whose escalations the last reading did not have in full.</summary>
        public IEnumerable<Address> UnreadEscalations =>
            Plans.Where(p => p.Plan is { Unapproved: false, EscalationsRead: false }).Select(p => p.Plan.Address);

        /// <summary>Returns whether the plans differ from the last reading.</summary>
        /// <param name="ended">Whether to ask about the tasks that have ended, and those of plans that do not run, too.</param>
        public bool Refresh(ILogger logger, Clock clock, bool ended)
        {
            _clock = clock;
            reader.Forget();
            _unread.Clear();
            var forksMoved = ForksMoved();

            var runs = System.IO.Path.Combine(path, PlanRuns.Folder.Replace('/', System.IO.Path.DirectorySeparatorChar));
            var names = Directory.Exists(runs) ? Directory.GetDirectories(runs).Select(System.IO.Path.GetFileName).OfType<string>().ToList() : [];
            var changed = false;
            // The plans found here to have a log, and those whose log could not be asked about.
            var logged = new HashSet<Address>();
            var unasked = new List<Address>();
            // Judged only once all their documents have been asked for together.
            var due = new List<Due>();

            void LeftOff(string name, Exception e)
            {
                Warn(name, $"{e.GetType().Name}|{e.Message}", () => logger.LogWarning(e, "Plan {Plan} of {Path} is left off the page: it could not be read: {Reason}", name, path, e.Message));
                changed |= _read.Remove(name);
                if (Addresses.Parse(name) is { } left)
                {
                    _unread.Add(left);
                }
            }

            foreach (var gone in _read.Keys.Except(names).ToList())
            {
                _read.Remove(gone);
                changed = true;
            }

            foreach (var gone in _notShown.Keys.Except(names).ToList())
            {
                _notShown.Remove(gone);
            }

            foreach (var name in names)
            {
                if (Addresses.Parse(name) is not { Kind: Addresses.Plan } plan)
                {
                    if (_read.Remove(name))
                    {
                        changed = true;
                    }

                    continue;
                }

                var asked = false;
                try
                {
                    var log = new PlanLog(path, plan);
                    var before = _read.GetValueOrDefault(name);
                    var taken = StampOf(log);
                    asked = true;
                    if (taken is not { } found)
                    {
                        _notShown.Remove(name);
                        changed |= _read.Remove(name);
                        continue;
                    }

                    logged.Add(plan);
                    (long, DateTime) stamp = (found.Length, found.Written);
                    if (_notShown.TryGetValue(name, out var left) && left == stamp)
                    {
                        continue;
                    }

                    string identity;
                    PlanState state;
                    if (before is not null && before.Stamp == stamp)
                    {
                        (identity, state) = (before.Identity, before.State);
                    }
                    else
                    {
                        reads.CountPlanLog();
                        var (fresh, events) = log.ReadIdentified();
                        (identity, state) = (fresh, PlanState.Fold(events));
                    }

                    if (state is not { Approved: true, Branch: { } branch, Document: { } document })
                    {
                        _notShown[name] = stamp;
                        changed |= _read.Remove(name);
                        continue;
                    }

                    _notShown.Remove(name);

                    var openAt = Stopwatch.GetTimestamp();
                    _repository ??= PlanLandings.Open(path, reader);
                    var resolveAt = Stopwatch.GetTimestamp();
                    var opened = _repository;
                    // A finished plan has landed, so where its branch has been deleted the repository's branch holds all it did.
                    var landedIn = state.Into is { } target && !opened.BranchExists(branch)
                        && PlanFiles.PathsOf(path, plan).Any(PlanFiles.IsFinished) ? target : null;
                    var readFrom = landedIn ?? branch;
                    var tip = opened.ResolveBranch(readFrom);
                    clock.Open += resolveAt - openAt;
                    clock.Resolves += Stopwatch.GetTimestamp() - resolveAt;
                    var now = Environment.TickCount64;
                    // What ran checks may be gone with nothing of the log moved.
                    if (before is not null && before.Stamp == stamp && before.Tip == tip && !(forksMoved && before.Plan.Plan.Runs)
                        && (before.Plan.Plan.Checks?.UnderWay is not { } under || RunningChecks.Lives(under))
                        // A brief, a free place and a checkout move nothing of the plan's.
                        && (!before.Plan.Plan.Runs || (before.Plan.Plan.TasksUnderWay > 0 && before.Plan.Plan.Steps.All(step => step.Next is null)) || now - before.At < UnmetLook)
                        && (!before.Unmet || now - before.At < UnmetLook)
                        && (!Answered(before.Plan.Plan) || time.GetElapsedTime(before.Looked) < TimeSpan.FromMilliseconds(UnmetLook)))
                    {
                        // What could not be read or counted is also tried again with nothing moved.
                        var lately = now - before.Escalations.At < UnmetLook;
                        if (before.Escalations.Failed ? lately
                            // The logs of a plan that does not run are asked about as ended tasks' are.
                            : (!ended && !before.Plan.Plan.Runs || before.Escalations.Logs == SpendingLimit.Stamps(before.Escalations.Paths)) && (!before.Escalations.Partial || lately))
                        {
                            continue;
                        }

                        var again = ReadEscalations(logger, name, plan, state, before.Document, before.Escalations);
                        var updated = With(before.Plan.Plan, again);
                        var moved = !Same(before.Plan.Plan, updated);
                        _read[name] = before with { Escalations = again, Plan = moved ? new RepositoryPlan(key, updated) : before.Plan };
                        changed |= moved;
                        continue;
                    }

                    var fromAt = Stopwatch.GetTimestamp();
                    var onBranch = state.Into is { } into && opened.BranchExists(into) ? opened.ResolveBranch(into) : null;
                    clock.Resolves += Stopwatch.GetTimestamp() - fromAt;

                    // Every file the plan is judged from: where its branch is gone, or on the branch it lands into, it may be in done/.
                    var finished = PlanFiles.Finished(document);
                    List<(string Commit, string Path)> files = [(tip, document)];
                    if (landedIn is not null)
                    {
                        files.Add((tip, finished));
                    }

                    if (onBranch is not null)
                    {
                        files.AddRange([(onBranch, document), (onBranch, finished)]);
                    }

                    due.Add(new Due(name, plan, stamp, identity, state, before, document, readFrom, landedIn is not null, tip, onBranch ?? tip, now, files));
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    if (!asked)
                    {
                        unasked.Add(plan);
                    }

                    LeftOff(name, e);
                }
            }

            var texts = ReadTogether(logger, [.. due.SelectMany(plan => plan.Files).Distinct()]);
            foreach (var (name, plan, stamp, identity, state, before, document, readFrom, landed, tip, from, now, _) in due)
            {
                try
                {
                    var repository = _repository!;
                    // A file that was not answered with the others is read by itself, and what stops that is said of its plan.
                    string? ReadOne(string commit, string file) =>
                        texts.TryGetValue((commit, file), out var held) ? held : repository.ReadFileAt(commit, file);

                    var text = landed ? PlanFiles.ReadAt(ReadOne, tip, document) : ReadOne(tip, document);
                    if (text is null)
                    {
                        Warn(name, $"{stamp}|{tip}|document", () => logger.LogWarning("Plan {Plan} of {Path} is left off the page: its document {Document} is not on branch {Branch}.", name, path, document, readFrom));
                        changed |= _read.Remove(name);
                        _unread.Add(plan);
                        continue;
                    }

                    text = state.WithAdded(text);
                    var unmet = false;
                    var afterUnread = false;
                    bool Met(After after)
                    {
                        var here = outside.Look(repository, tip, after);
                        var there = here is true ? here : outside.Look(repository, from, after);
                        var held = there is true;
                        unmet |= !held;
                        afterUnread |= !held && (here is null || there is null);
                        return held;
                    }

                    var read = ReadPlan(plan, text);
                    var onInto = PlanMarksDone.OnInto(repository, plan, state, ReadOne);
                    // Which failed steps stand is told from the document as ticked.
                    var ticked = HumanSteps.Ticked(read, state, onInto);
                    var escalations = ReadEscalations(logger, name, plan, state, ticked, before?.Escalations);
                    var view = With(PlanView.Of(read, RunningChecks.Standing(state), PlanView.TitleOf(text), Met, tip, onInto: onInto), escalations);
                    view = view with { Specialist = SpecialistAgent.Named(text).FirstOrDefault() };
                    if (view.Landing is { } landing)
                    {
                        view = view with { Landing = landing with { Checkout = GateSources.CheckoutOf(path), Log = identity } };
                    }

                    view = PlanLandings.WithTicks(repository, tip, view);
                    view = activity.Tell(repository, view, read,RunningChecks.Standing(state), Met, tip, from, dataFolder, key);
                    view = builds?.With(repository, ticked, state, view) ?? view;
                    // A tick by hand on the repository's branch moves neither the log nor the plan's tip.
                    unmet |= view.LeftToYou.Count > 0;
                    _warned.Remove(name);
                    var unread = $"{name} document";
                    if (read.Problems is [var first, ..])
                    {
                        Warn(unread, first.Message, () => logger.LogWarning("{Plan} on {Branch} ({Path}), errors: {Count}. {Error}", name, readFrom, path, read.Problems.Count, first.Message));
                    }
                    else
                    {
                        _warned.Remove(unread);
                    }

                    var differs = before is null || !Same(before.Plan.Plan, view);
                    changed |= differs || before!.AfterUnread != afterUnread;
                    var shown = differs ? new RepositoryPlan(key, view) : before!.Plan;
                    _read[name] = new Read(stamp, tip, shown, ticked, escalations)
                    {
                        State = state, Identity = identity, Unmet = unmet, AfterUnread = afterUnread, At = now, Looked = time.GetTimestamp(),
                    };
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    LeftOff(name, e);
                }
            }

            var unapprovedAt = Stopwatch.GetTimestamp();
            changed |= RefreshUnapproved(logger, logged, unasked, ended);
            clock.Unapproved += Stopwatch.GetTimestamp() - unapprovedAt;
            if (changed)
            {
                Plans = [.. _read.Values.Select(r => r.Plan).Concat(_unapproved)
                    .OrderBy(p => p.Plan.Address.Number).ThenBy(p => p.Plan.Address.ToString(), StringComparer.Ordinal)];
            }

            return changed;
        }

        private (long Length, DateTime Written)? StampOf(PlanLog log)
        {
            reads.CountPlanLogStat();
            return log.Stamp();
        }

        private string _unapprovedStamp = "";
        private IReadOnlyList<RepositoryPlan> _unapproved = [];

        /// <summary>No budget could be worked out for them, since <c>salon.json</c> could not be read.</summary>
        private bool _unpriced;

        /// <summary>
        /// The plans with an address in the checkout that have no log, so were never approved, and are not finished,
        /// judged among the plans as <see cref="CurrentPlans"/> reads them. Read again only when a plan's
        /// document, the logs there are, <c>salon.json</c>, the commit checked out, an approved plan's
        /// branch or whether that plan has ended has changed, a task starts or ends, or <c>salon.json</c> can be read
        /// again; with no plan's document, git is not asked. Each poll stats the task logs and folds only those that
        /// have moved.
        /// </summary>
        /// <param name="logged">The plans whose log this reading has found.</param>
        /// <param name="unasked">The plans whose log it could not ask about, which are asked about here.</param>
        /// <param name="ended">Whether to ask about the tasks that have ended too.</param>
        private bool RefreshUnapproved(ILogger logger, HashSet<Address> logged, IReadOnlyList<Address> unasked, bool ended)
        {
            const string warning = "unapproved plans";
            try
            {
                logged.UnionWith(unasked.Where(p => StampOf(new PlanLog(path, p)) is not null));
                _repository ??= PlanLandings.Open(path, reader);
                var files = PlanFiles.Stamp(path);
                var headAt = Stopwatch.GetTimestamp();
                var repository = _repository;
                var head = files.Contains(".md:", StringComparison.Ordinal) ? repository.Head() : "";
                _clock!.Head += Stopwatch.GetTimestamp() - headAt;
                var branches = _read.OrderBy(r => r.Key, StringComparer.Ordinal).Select(r => $"{r.Key}:{r.Value.Tip}:{PlanSideBySide.Ended(r.Value.State)}");
                // The tasks under way are read once; the stamp holds what they are for, so it moves when one starts or ends, not as a log grows.
                var tasks = _tasks ??= new TaskArchive(repository.MainRootFolder, sourceControl);
                var underWay = _underWay.Read(tasks, finished: ended);
                var working = underWay.Select(t => $"{t.Name}>{t.Task.WritesPlan}>{t.Task.Plan}>{string.Join(",", t.Task.RewrittenPlans.Select(p => p.Plan))}>{string.Join(",", t.Task.PlanSteps)}").Order(StringComparer.Ordinal);
                var stamp = string.Join("|", [files, .. logged.Select(p => p.ToString()).Order(StringComparer.Ordinal), head, .. branches, .. working]);
                // A file that was only held open reads again with its stamp unmoved.
                if (stamp == _unapprovedStamp && !(_unpriced && ConfigLoader.TryWeights(path) is not null))
                {
                    return false;
                }

                var current = CurrentPlans.Read(path, () => _repository);
                var plans = current.Documents;
                IReadOnlyList<string> guarded;
                try
                {
                    guarded = Policy.ProtectedPaths(ConfigLoader.Weights(path));
                }
                catch (SalonSetupException)
                {
                    guarded = Policy.ProtectedPaths(ConfigLoader.Registered);
                }

                var unapproved = current.Plans.Where(r => !r.Document.Finished && !r.Document.Declined && !logged.Contains(r.Document.Address)).ToList();
                const string figures = "worked-out budgets";
                PlanPricing? pricing = null;
                _unpriced = false;
                if (unapproved.Count > 0)
                {
                    try
                    {
                        pricing = PlanPricing.Read(_repository);
                        _warned.Remove(figures);
                    }
                    catch (SalonSetupException e)
                    {
                        _unpriced = true;
                        Warn(figures, e.Message, () => logger.LogWarning("No budget is worked out for the plans of {Path} that are not approved: {Reason}", path, e.Message));
                    }
                }

                IReadOnlySet<Address> drafted;
                try
                {
                    drafted = DraftedPlans.Read(_repository);
                }
                catch (SalonSetupException)
                {
                    // No prefix without salon.json; the plans stay on the page, as they do with its protected paths.
                    drafted = new HashSet<Address>();
                }

                _unapproved = [.. unapproved.Select(r =>
                {
                    var committed = _repository.ReadFileAt(head, r.Path);
                    var uncommitted = committed is null || committed.TrimStart('﻿').ReplaceLineEndings("\n") != r.Text.TrimStart('﻿').ReplaceLineEndings("\n");
                    var view = PlanView.OfUnapproved(r.Document, plans, PlanView.TitleOf(r.Text), guarded, uncommitted, pricing?.Of(r.Document), PlanTasks.Unfinished(underWay, r.Document.Address).Count, drafted);
                    return new RepositoryPlan(key, view with
                    {
                        Refusals = [.. view.Refusals, .. current.Refusals(r.Document.Address, plans)],
                        Specialist = SpecialistAgent.Named(r.Text).FirstOrDefault(),
                        ApprovalHolds = Recommendable.Plan(false, view.Declined, view.Finished, r.Text),
                    });
                })];
                _unapprovedStamp = stamp;
                UnapprovedUnread = false;
                _warned.Remove(warning);
                return true;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                Warn(warning, $"{e.GetType().Name}|{e.Message}", () => logger.LogWarning(e, "The plans of {Path} that are not approved are left off the page: {Reason}", path, e.Message));
                var moved = _unapproved.Count > 0 || !UnapprovedUnread;
                (_unapproved, _unapprovedStamp) = ([], "");
                UnapprovedUnread = true;
                return moved;
            }
        }

        private static PlanView With(PlanView plan, EscalationRead read) =>
            plan with { Escalations = read.Views, EscalationsRead = !read.Failed && !read.Partial, Spent = plan.Runs ? read.Spent : null };

        /// <summary>
        /// What the plan has used and what stands escalated, read as <c>salon plan show</c> reads them. Where they cannot
        /// be read the last reading stands, the plan stays on the page, and it is tried again after <see cref="UnmetLook"/>.
        /// Where only the weights in <c>salon.json</c> cannot be read, what was used is unknown and the budget raises
        /// nothing, and the rest is read as ever.
        /// </summary>
        /// <param name="document">The plan as <see cref="HumanSteps.Ticked"/> gives it.</param>
        private EscalationRead ReadEscalations(ILogger logger, string name, Address plan, PlanState state, PlanDocument document, EscalationRead? last)
        {
            var warning = $"{name} escalations";
            var started = Stopwatch.GetTimestamp();
            try
            {
                var root = _repository!.MainRootFolder;
                _tasks ??= new TaskArchive(root, sourceControl);
                _spending ??= limits.ForPlans(root, dataFolder, key);
                // A failed step is held back while the Desk's proposal to mend it, or its task, is under way.
                var waits = dataFolder is null || state.Failures.Count == 0 ? null
                    : _waits ??= new ProposalWaits(dataFolder, key, root, new TaskStates(root, new TaskArchiveFactory(sourceControl)), sourceControl, outside,
                        ForkHoldsFactory.Of(sourceControl, time).For(dataFolder, key, root));
                IReadOnlyList<string> paths = [.. _spending.PlanLogs(plan, state), _spending.WeightsFile, .. waits?.MendLogs(plan, state.Into) ?? []];

                // Looked at before the files are read, so that what is written meanwhile is seen next time.
                var stamps = SpendingLimit.StampsAsRead(paths);
                PlanSpent? spent = null;
                try
                {
                    spent = _spending.Plan(plan, state);
                    _warned.Remove(warning);
                }
                catch (SalonSetupException e)
                {
                    Warn(warning, e.Message, () => logger.LogWarning("What plan {Plan} of {Path} has used could not be counted: {Reason}", name, path, e.Message));
                }

                var waiting = Waiting(name, _tasks, state, out var unread);
                var mends = waits?.Mends(plan, state.Into) ?? [];
                IReadOnlyList<PlanEscalation> standing = [.. Owner.Escalations(state, document, waiting, spent).Where(escalation => !Mend.Holds(mends, escalation.Key))];
                // A budget that could not be counted raises nothing, which is not to say it is within bounds.
                var partial = unread || spent is null;
                return new EscalationRead(PlanView.EscalationsOf(document, state, standing), paths, stamps) { Spent = spent, Partial = partial, At = Environment.TickCount64 };
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                Warn(warning, $"{e.GetType().Name}|{e.Message}", () => logger.LogWarning(e, "What waits of plan {Plan} of {Path} could not be read: {Reason}", name, path, e.Message));
                return new EscalationRead(last?.Views ?? [], [], "") { Spent = last?.Spent, Failed = true, At = Environment.TickCount64 };
            }
            finally
            {
                _clock!.Escalations += Stopwatch.GetTimestamp() - started;
            }
        }

        /// <summary>
        /// A plan's tasks' views as <see cref="PlanEscalations.Waiting"/> builds them, each kept beside the stamp of its log
        /// and the weights' file, and built again only when its log or that file has moved. A log that cannot be read is
        /// left out and read again next time.
        /// </summary>
        private IReadOnlyList<TaskView> Waiting(string name, TaskArchive archive, PlanState state, out bool unread)
        {
            unread = false;
            var weightsStamp = SpendingLimit.Stamps([_spending!.WeightsFile]);
            var held = _views.GetValueOrDefault(name);
            var reuse = held is not null && held.Weights == weightsStamp;
            var kept = new Dictionary<string, (string Stamp, TaskView? View)>();
            var views = new List<TaskView>();
            SalonConfig? weights = null;
            var weighed = false;
            foreach (var task in state.Tasks.Where(task => !task.Dropped && task.Merged is null))
            {
                var log = archive.Events(task.TaskId).Path;
                var stamp = SpendingLimit.Stamps([log]);
                if (!(kept.TryGetValue(task.TaskId, out var last) || (reuse && held!.Tasks.TryGetValue(task.TaskId, out last))) || last.Stamp != stamp)
                {
                    try
                    {
                        if (!weighed)
                        {
                            weights = ConfigLoader.TryWeights(archive.Root);
                            weighed = true;
                        }

                        if (tasks.Records.Kept(task.TaskId, out var before) is { } record)
                        {
                            last = (before is { } shared ? SpendingLimit.Stamp(shared) : stamp, record.ViewWith(weights));
                        }
                        else if (tasks.TryShare(task.TaskId, log, stamp, out var flow, out var shared))
                        {
                            reads.CountPlanTaskLogs(1);
                            last = (stamp, TaskView.Build(task.TaskId, flow, shared, weights: weights));
                        }
                        else
                        {
                            reads.CountPlanTaskLogs(1);
                            reads.CountLogOpen();
                            var read = archive.Events(task.TaskId).ReadFrom(0);
                            last = (stamp, read.Problem is null ? TaskView.Build(task.TaskId, archive.Workflow(task.TaskId), read.Events, weights: weights) : null);
                        }
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
                    {
                        unread |= !task.NeverBegan;
                        continue;
                    }
                }

                kept[task.TaskId] = last;
                if (last.View is { } view)
                {
                    views.Add(view);
                }
                else
                {
                    unread |= !task.NeverBegan;
                }
            }

            _views[name] = new PlanViews(weightsStamp, kept);
            return views;
        }

        private readonly Dictionary<string, PlanViews> _views = [];

        private sealed record PlanViews(string Weights, Dictionary<string, (string Stamp, TaskView? View)> Tasks);

        /// <summary>Milliseconds before a plan with something unmet outside it is looked at again with nothing of its own moved.</summary>
        internal const long UnmetLook = 5000;

        private readonly Dictionary<string, string> _warned = [];

        /// <summary>Warns once for each plan and reason; a reason that changes warns again.</summary>
        private void Warn(string plan, string reason, Action log)
        {
            if (_warned.TryGetValue(plan, out var last) && last == reason)
            {
                return;
            }

            _warned[plan] = reason;
            log();
        }

        private static bool Same(PlanView a, PlanView b) =>
            a.Address == b.Address && a.Title == b.Title && a.Heading == b.Heading && a.Runs == b.Runs && a.Landed == b.Landed && a.Finished == b.Finished && a.Declined == b.Declined && a.EndedAt == b.EndedAt
            && a.LeftToYou.SequenceEqual(b.LeftToYou)
            && a.Territory.SequenceEqual(b.Territory)
            && a.LandedGates.SequenceEqual(b.LandedGates) && a.LandingsSentBack.SequenceEqual(b.LandingsSentBack)
            && PlanChoiceView.Same(a.Choices, b.Choices) && PlanChoiceView.Same(a.EndedChoices, b.EndedChoices)
            && (a.Landing is null ? b.Landing is null : b.Landing is not null && a.Landing.Same(b.Landing)) && a.Change?.Number == b.Change?.Number && (a.Change?.Refusals ?? []).SequenceEqual(b.Change?.Refusals ?? []) && a.TasksUnderWay == b.TasksUnderWay
            && a.Change?.Put == b.Change?.Put && a.Change?.Ask == b.Change?.Ask && a.PastChanges.SequenceEqual(b.PastChanges)
            && a.AsksAgain == b.AsksAgain && a.Specialist == b.Specialist && a.ApprovalHolds == b.ApprovalHolds
            && (a.Checks is null ? b.Checks is null : b.Checks is not null && a.Checks.Same(b.Checks))
            && (a.Doing is null ? b.Doing is null : b.Doing is not null && a.Doing.Same(b.Doing)) && a.HeadDoing == b.HeadDoing
            && a.FailedChecks.SequenceEqual(b.FailedChecks) && a.PassedUnchanged.SequenceEqual(b.PassedUnchanged)
            && a.Spent == b.Spent
            && a.Steps.Count == b.Steps.Count
            && a.Steps.Zip(b.Steps).All(p => p.First.Same(p.Second))
            && a.EscalationsRead == b.EscalationsRead
            && a.Escalations.Count == b.Escalations.Count
            && a.Escalations.Zip(b.Escalations).All(p => p.First.Same(p.Second));

        private static PlanDocument ReadPlan(Address plan, string text) => Salon.Core.Plans.Read(plan, text);

        /// <summary>
        /// The files by one question. None where that failed: each plan then reads its own, so that a failure is not
        /// taken for documents that are not there.
        /// </summary>
        private Dictionary<(string Commit, string Path), string?> ReadTogether(ILogger logger, List<(string Commit, string Path)> files)
        {
            const string warning = "documents";
            var texts = new Dictionary<(string Commit, string Path), string?>();
            if (files.Count == 0)
            {
                return texts;
            }

            try
            {
                foreach (var (file, text) in files.Zip(_repository!.ReadFilesAt(files)))
                {
                    texts[file] = text;
                }

                _warned.Remove(warning);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                Warn(warning, $"{e.GetType().Name}|{e.Message}", () => logger.LogWarning(e, "The documents of the plans of {Path} could not be read together: {Reason}", path, e.Message));
            }

            return texts;
        }

        /// <summary>A plan to be judged: what the first pass found out about it, and the files it is judged from.</summary>
        private sealed record Due(
            string Name, Address Plan, (long, DateTime) Stamp, string Identity, PlanState State, Read? Before, string Document,
            string ReadFrom, bool Landed, string Tip, string From, long Now, IReadOnlyList<(string Commit, string Path)> Files);

        /// <summary>Unmet: something the plan comes after outside it was not held, which moves with no log or branch of this plan moving.</summary>
        private sealed record Read((long, DateTime) Stamp, string Tip, RepositoryPlan Plan, PlanDocument Document, EscalationRead Escalations)
        {
            /// <summary>The plan's state as its log had it when <see cref="Document"/> was read.</summary>
            public required PlanState State { get; init; }

            /// <summary>The identity of the log's bytes as <see cref="State"/> was folded from them.</summary>
            public required string Identity { get; init; }

            /// <summary>The registered clock's timestamp of the reading.</summary>
            public required long Looked { get; init; }

            public bool Unmet { get; init; }

            /// <summary>Something it comes after outside it could not be read, so what it asks of the person is not known whole.</summary>
            public bool AfterUnread { get; init; }

            public long At { get; init; }
        }

        /// <param name="Paths">The files the reading depends on, the logs and <c>salon.json</c>, and <paramref name="Logs"/> how they stood before it.</param>
        private sealed record EscalationRead(IReadOnlyList<PlanEscalationView> Views, IReadOnlyList<string> Paths, string Logs)
        {
            /// <summary>Some of what may stand escalated could not be read or counted.</summary>
            public bool Partial { get; init; }

            /// <summary>What the plan had used and its budget; null where never read or not to be counted.</summary>
            public PlanSpent? Spent { get; init; }

            /// <summary>It could not be read; <see cref="At"/> is when that was found.</summary>
            public bool Failed { get; init; }

            public long At { get; init; }
        }
    }

    /// <summary>Where a repository's Desk keeps what it was told and proposed of failed records.</summary>
    private sealed record RecordsDesk(string Folder, ProposalWaits Waits);

    /// <summary>
    /// The follow-up records of one repository, read from the commit its checkout is at and again only when that moves,
    /// and what each is to the person at the time of the reading: one comes due with no file written.
    /// </summary>
    private sealed class RepositoryRecords(string key, string path, Salon.SourceControl.ISourceControl sourceControl, BuildWork? builds, RecordsDesk? desk)
    {
        private string? _branch;
        private Salon.SourceControl.IRepository? _repository;
        private string _stamp = "";
        private string _head = "";
        private IReadOnlyList<ReadFollowUp> _records = [];
        private IReadOnlyList<Address> _unreadable = [];
        private readonly Dictionary<Address, (string Branch, string Commit, DateTimeOffset At)> _arrived = [];
        private bool _failed;

        public IReadOnlyList<RepositoryFollowUp> FollowUps { get; private set; } = [];

        /// <summary>What could not be read, by the names of <see cref="Found"/>.</summary>
        public IEnumerable<string> Unread =>
            _unreadable.Concat(_failed ? _records.Select(read => read.Record.Address) : [])
                .Select(address => WorldView.FollowUpNodeId(key, address.ToString()))
                .Concat(_failed ? [RecordsOf(key)] : []);

        /// <summary>Returns whether they differ from the last reading.</summary>
        public bool Refresh(ILogger logger, DateTimeOffset now)
        {
            var changed = false;
            try
            {
                var stamp = RefsStamp(path);
                // A checkout with no folder of records, from which none was read before, is asked nothing.
                var any = _records.Count > 0 || _unreadable.Count > 0 || Directory.Exists(System.IO.Path.Combine(path, FollowUpRecord.Folder));
                if (any && (stamp.Length == 0 || stamp != _stamp || _failed))
                {
                    _repository ??= PlanLandings.Open(path, sourceControl);
                    var head = _repository.Head();
                    // A mend is of the branch checked out, which can change with the commit the same.
                    _branch = _repository.CheckedOutBranch();
                    if (head != _head)
                    {
                        var (records, unreadable) = FollowUpRecords.Read(_repository, head, _arrived);
                        changed = !records.Select(Written).SequenceEqual(_records.Select(Written)) || !unreadable.SequenceEqual(_unreadable);
                        (_records, _unreadable, _head) = (records, unreadable, head);
                    }

                    _stamp = stamp;
                }

                changed |= _failed;
                _failed = false;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                if (!_failed)
                {
                    logger.LogWarning(e, "The follow-up records of {Path} could not be read: {Reason}", path, e.Message);
                    (_failed, changed) = (true, true);
                }
            }

            IReadOnlyList<RepositoryFollowUp> followUps =
            [
                .. _records.Select(read => Salon.Core.FollowUps.Of(read.Record, read.Arrived, now)).OfType<FollowUp>()
                    .Select(followUp => new RepositoryFollowUp(key, Told(followUp))),
            ];
            changed |= !followUps.Select(Shown).SequenceEqual(FollowUps.Select(Shown));
            if (changed)
            {
                FollowUps = followUps;
            }

            return changed;
        }

        private static string Written(ReadFollowUp read) => $"{read.Arrived}\n{read.Record.Write()}";

        // What can differ while a record's text stays the same.
        private static (string, FollowUpState, string?, string, BuildHolding?) Shown(RepositoryFollowUp one) =>
            (one.FollowUp.Address, one.FollowUp.State, one.FollowUp.Mending, one.FollowUp.Line, one.FollowUp.Build);

        /// <summary>A follow-up with what the Desk and the running build say of it. What cannot be read is left unsaid.</summary>
        private FollowUp Told(FollowUp followUp)
        {
            if (followUp.State != FollowUpState.Failed)
            {
                return builds is null || _repository is null ? followUp : builds.With(_repository, followUp);
            }

            if (desk is null || followUp.Record is not { Standing: { } failure } record)
            {
                return followUp;
            }

            try
            {
                var mend = desk.Waits.MendsOfRecord(record.Address, _branch).FirstOrDefault(mend => mend.Of.Failure == failure);
                var line = ConversationHost.Read(desk.Folder).Passed.GetValueOrDefault(Escalations.RecordKey(record.Address, failure)) ?? "";
                return followUp with { Mending = mend?.Task, Line = line };
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                return followUp;
            }
        }
    }

    private sealed class Watched(string key, string path)
    {
        public string Key => key;
        public string Path => path;

        /// <summary>Null until the repository has been found, and again once its folder has gone.</summary>
        public RepositoryTasks? Tasks;
        public RepositoryPlans? Plans;
        public RepositoryRecords? Records;
        public string? Icon;
        public Task? Seeking;

        /// <summary>Opened only to say which repository a pause or a merge queue is of.</summary>
        public Salon.SourceControl.IRepository? Opened;

        /// <summary>As last read: the queues someone waits in, of those whose process lives.</summary>
        public IReadOnlyList<MergeQueue> Queues = [];
        public string? QueueProblem;

        /// <summary>As last read: kept while the file cannot be understood.</summary>
        public IReadOnlyList<PauseNode> Paused = [];
        public string? PauseProblem;

        /// <summary>A requested reading found it being looked for, so another is requested when the look ends.</summary>
        public bool Awaited;

        public bool Sought;
        public long SoughtAt;
    }

    /// <summary>The tasks of one repository as last read.</summary>
    private sealed class RepositoryTasks(string key, TaskArchive archive, TaskRecords records, FeedReads reads, ForkHolds? forks, TimeProvider time, ILogger logger)
    {
        private Dictionary<string, IReadOnlyList<ForkWait>> _held = [];

        // What was last asked about, how the conversations then stood, and when.
        private string _forksRead = "";
        private long _forksLooked;
        public TaskRecords Records => records;

        private readonly Dictionary<string, Followed> _followed = [];

        /// <summary>
        /// The repository's salon.json, whose weights the views are counted with; null while it cannot be read. A listed
        /// repository is its own main checkout.
        /// </summary>
        private SalonConfig? _weights;

        /// <summary>The same as it last could be read, which names the readers of check output.</summary>
        private SalonConfig? _readers;

        private string? _configStamp;

        /// <summary>How many stripped tasks' whole views are kept.</summary>
        private const int WholesKept = 4;

        /// <summary>The whole views last read back, the least recently used first, each with the stamp of the log it was read from.</summary>
        private readonly List<(string Id, string Stamp, TaskView View)> _wholes = [];

        private readonly Lock _readBack = new();

        /// <summary>That of the reading under way.</summary>
        private Clock _clock = new();

        public TaskArchive Archive => archive;

        /// <summary>The repository's prefix, which a short address in a message takes; null until its salon.json has been read.</summary>
        public string? Prefix => _readers is { } config ? Addresses.PrefixFor(config.Prefix, System.IO.Path.GetFileName(archive.Root)) : null;

        public IReadOnlyList<TaskView> Views { get; private set; } = [];

        /// <summary>The tasks whose log the last reading could not read in full.</summary>
        public IEnumerable<string> Unread => _followed.Where(task => task.Value.ReadProblem is not null).Select(task => task.Key);

        /// <summary>
        /// What a task's reading holds of its log, where that was read from a log standing as <paramref name="stamp"/> and
        /// without fault: the workflow and the events, so that the log need not be read again.
        /// </summary>
        public bool TryShare(string id, string log, string stamp, out Workflow workflow, out IReadOnlyList<TaskEvent> events)
        {
            if (_followed.TryGetValue(id, out var task) && !task.Stripped && task.ReadProblem is null && task.Workflow is { } held && task.LogStamp == stamp
                && string.Equals(archive.Events(id).Path, log, StringComparison.Ordinal))
            {
                (workflow, events) = (held, [.. task.Events]);
                return true;
            }

            (workflow, events) = (null!, []);
            return false;
        }

        /// <summary>Reads what is new in every task folder. Returns whether anything was.</summary>
        /// <param name="ended">Whether to look at the tasks that have ended too.</param>
        public bool Refresh(Clock clock, bool ended)
        {
            _clock = clock;
            var ids = archive.TaskIds();
            var changed = false;
            var reconfigured = ReadConfig();
            if (reconfigured)
            {
                lock (_readBack)
                {
                    _wholes.Clear();
                }
            }

            foreach (var gone in _followed.Keys.Except(ids).ToList())
            {
                _followed.Remove(gone);
                changed = true;
            }

            foreach (var id in ids)
            {
                if (!_followed.TryGetValue(id, out var task))
                {
                    _followed[id] = task = new Followed();
                    changed = true;
                }

                if (ended || reconfigured || !task.Stripped)
                {
                    changed |= Read(id, task, reconfigured);
                }
            }

            changed |= ReadForks(changed);
            if (changed)
            {
                Views = [.. _followed.Values.Select(r => _held.TryGetValue(r.View!.TaskId, out var held) ? r.View with { Forks = held } : r.View)];
            }

            return changed;
        }

        /// <summary>
        /// Reads which forks hold each task that one can hold, at one reading of the conversations. It reads again
        /// where those tasks or the conversations moved and, while a fork is answered and not acted on, every so often,
        /// as why no turn is coming moves neither. Returns whether what is held differs.
        /// </summary>
        private bool ReadForks(bool tasksMoved)
        {
            if (forks is null)
            {
                return false;
            }

            var asked = _followed.Values.Select(r => r.View!)
                .Where(view => view is { Finished: false, GivenUp: false, Outcome: not TaskOutcome.Approved })
                .Select(view => view.TaskId)
                .ToList();
            try
            {
                var read = asked.Count == 0 ? "" : $"{forks.Stamp()}|{string.Join('|', asked)}";
                var answered = _held.Values.Any(held => held.Any(fork => fork.Still.Length > 0))
                    && time.GetElapsedTime(_forksLooked) >= TimeSpan.FromMilliseconds(RepositoryPlans.UnmetLook);
                if (!tasksMoved && !answered && read == _forksRead)
                {
                    return false;
                }

                var held = new Dictionary<string, IReadOnlyList<ForkWait>>();
                var unread = false;
                if (asked.Count > 0)
                {
                    var look = forks.TaskLook(stalls: true);
                    foreach (var id in asked.Where(look.Holds))
                    {
                        // Held with none to name is what cannot be read, which leaves what was last read standing.
                        if (look.On(id) is { Count: > 0 } holds)
                        {
                            held[id] = ForkHoldWords.Waits(key, holds);
                            continue;
                        }

                        unread |= !look.ConversationsRead;
                        if (_held.TryGetValue(id, out var before))
                        {
                            held[id] = before;
                        }
                    }
                }

                // Not kept where the conversations could not be read, so that the next look reads again though nothing
                // more is written. A task's log that cannot be read is looked at again once something is written.
                (_forksRead, _forksLooked) = (unread ? "" : read, time.GetTimestamp());
                if (held.Count == _held.Count && held.All(one => _held.TryGetValue(one.Key, out var before) && before.SequenceEqual(one.Value)))
                {
                    return false;
                }

                _held = held;
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or SalonSetupException)
            {
                logger.LogWarning(e, "What forks hold could not be read.");
                return false;
            }
        }

        /// <summary>
        /// Reads salon.json again when it has been written to, and while it cannot be read. Returns whether the views
        /// are to be built again.
        /// </summary>
        private bool ReadConfig()
        {
            // Looked at before it is read, so that what is written meanwhile is seen next time.
            var stamp = SpendingLimit.Stamps([Path.Combine(archive.Root, SalonConfig.RelativePath)]);
            if (stamp == _configStamp && _weights is not null)
            {
                return false;
            }

            var weights = ConfigLoader.TryWeights(archive.Root);
            var changed = stamp != _configStamp || weights is not null;
            (_weights, _configStamp) = (weights, stamp);
            _readers = weights ?? _readers;
            return changed;
        }

        private static string LineIdentity(string line) =>
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(line)));

        private bool FirstEventIs(string id, string line)
        {
            reads.CountLogOpen();
            var events = archive.Events(id).ReadFrom(0).Events;
            return events.Count > 0 && SalonJson.SerializeEvent(events[0]) == line;
        }

        /// <summary>Brings one task up to date. Whatever goes wrong is shown on that task and tried again next time.</summary>
        private bool Read(string id, Followed task, bool reconfigured)
        {
            if (task.Stripped)
            {
                if (!reconfigured && Unmoved(id, task))
                {
                    return false;
                }

                // Followed as a task not seen before, so that its log is read whole and one task's events are held at a time.
                (task.Stripped, task.Workflow, task.Offset, task.Identity, task.FirstLine, task.Seen) = (false, null, 0, "", null, false);
            }

            var events = task.Events.Count;
            var problem = task.ReadProblem;
            var drivenBy = task.DrivenBy;
            var replaced = false;
            try
            {
                task.LogStamp = null;
                var at = Stopwatch.GetTimestamp();
                // Listed before the files are read, so that what is written meanwhile is seen next time.
                reads.CountFolderListing();
                var files = archive.Files(id);
                (task.Replies, task.RaisesListed) = (files.Replies, files.Raises);
                task.DrivenBy = files.Owned ? DrivenBy(id) : null;
                var drivenAt = Stopwatch.GetTimestamp();
                // With nothing driving it, a task not read before is taken from its record, and its log is not opened.
                if (!task.Seen && task.DrivenBy is null && TakeRecord(id, task, files))
                {
                    _clock.DrivenBy += drivenAt - at;
                    return true;
                }

                // A task not seen before has no identity to compare with, so its log is opened once, to read its lines.
                // Its identity is set by the next reading, which checks it against the first event this one read.
                var first = !task.Seen;
                var identity = "";
                if (!first)
                {
                    reads.CountIdentity();
                    reads.CountLogOpen();
                    identity = archive.Identity(id);
                }

                task.Seen = true;
                var identifiedAt = Stopwatch.GetTimestamp();
                _clock.DrivenBy += drivenAt - at;
                _clock.Identity += identifiedAt - drivenAt;
                if (task.FirstLine is { } firstLine)
                {
                    // Taken from the first reading's events, not from the log's bytes, so that a log written otherwise than
                    // salon writes it differs here: it is the same log still where its first event reads the same.
                    task.Identity = identity;
                    task.FirstLine = null;
                    if (identity != LineIdentity(firstLine) && !FirstEventIs(id, firstLine))
                    {
                        replaced = true;
                        task.Workflow = null;
                        task.Events.Clear();
                        task.Offset = 0;
                    }
                }
                else if (task.Identity.Length > 0 && identity != task.Identity)
                {
                    replaced = true;
                    task.Workflow = null;
                    task.Events.Clear();
                    task.Offset = 0;
                }

                task.Identity = identity;
                var workflowAt = Stopwatch.GetTimestamp();
                task.Workflow ??= archive.Workflow(id);
                var readAt = Stopwatch.GetTimestamp();
                _clock.Workflow += readAt - workflowAt;
                // Looked at before the log is read, so that what is written meanwhile is seen next time.
                var stamp = StampOfLog(id);
                reads.CountLogOpen();
                var read = archive.Events(id).ReadFrom(task.Offset);
                if (read.Offset < task.Offset)
                {
                    replaced = true;
                    task.Events.Clear();
                    reads.CountLogOpen();
                    read = archive.Events(id).ReadFrom(0);
                }

                _clock.LogRead += Stopwatch.GetTimestamp() - readAt;

                task.Events.AddRange(read.Events);
                task.Offset = read.Offset;
                task.ReadProblem = read.Problem;
                task.LogStamp = stamp;
                if (first && task.Events.Count > 0)
                {
                    task.FirstLine = SalonJson.SerializeEvent(task.Events[0]);
                }

                var keptAt = Stopwatch.GetTimestamp();
                var kept = files.Replies is null ? [] : Kept(id);
                var raises = files.Raises is null ? [] : Raises(id);
                _clock.Kept += Stopwatch.GetTimestamp() - keptAt;
                replaced |= kept.Count != task.Kept.Count || raises.Count != task.Raises.Count;
                (task.Kept, task.Raises) = (kept, raises);
            }
            catch (Exception e)
            {
                task.ReadProblem = e.Message;
            }

            if (task.View is { Stripped: false } && !reconfigured && !replaced && task.Events.Count == events && task.ReadProblem == problem && task.DrivenBy == drivenBy)
            {
                return false;
            }

            var buildAt = Stopwatch.GetTimestamp();
            try
            {
                task.View = Make(id, task.Workflow, task.Events, task.ReadProblem, task.DrivenBy, task.Kept, task.Raises);
                if (task.ReadProblem is null && task.LogStamp is not null && task.DrivenBy is null && Ended(task.View))
                {
                    // So that the next reader need not open the log.
                    records.Keep(id);
                    task.View = task.View.WithoutLogs();
                    (task.Stripped, task.Events, task.Workflow) = (true, [], null);
                }
            }
            catch (Exception e)
            {
                task.View = new TaskView { TaskId = id, Repository = key, Problem = e.Message };
            }

            _clock.Build += Stopwatch.GetTimestamp() - buildAt;

            return true;
        }

        /// <summary>Merged, or as <see cref="TaskRecord.HasEnded"/>: nothing more is to come of the task but what moves its log.</summary>
        private static bool Ended(TaskView view) => view.GivenUp || view.Merge is { Done: true } || (view.Finished && !view.MergeWaits);

        private bool TakeRecord(string id, Followed task, TaskFiles files)
        {
            // Looked at before the record is read, so that what is written meanwhile is seen next time.
            var stamp = StampOfLog(id);
            if (records.Kept(id, out var before) is not { } record)
            {
                return false;
            }

            // A record another reader of this look read first is older than the stamp just taken.
            stamp = before is { } shared ? SpendingLimit.Stamp(shared) : stamp;

            var kept = files.Replies is null ? [] : Kept(id);
            var raises = files.Raises is null ? [] : Raises(id);
            var view = record.ViewWith(_weights) with { Repository = key, LastWords = archive.LastWords(id) };
            task.View = view.WithKept(kept).WithKept(raises);
            (task.Stripped, task.Seen, task.LogStamp, task.ReadProblem, task.Kept, task.Raises, task.Events, task.Workflow) = (true, true, stamp, null, kept, raises, [], null);
            return true;
        }

        /// <summary>
        /// Whether a stripped task's log, its driver and its kept moves stand as they did, so that nothing of it need be read.
        /// The stamp is taken before the rest is looked at, so that what is written meanwhile is seen next time.
        /// </summary>
        private bool Unmoved(string id, Followed task)
        {
            try
            {
                // Asked of the file: the listing of its folder says nothing new of a log that a driver holds open.
                if (task.LogStamp is null || StampOfLog(id) != task.LogStamp)
                {
                    return false;
                }

                reads.CountFolderListing();
                var files = archive.Files(id);
                // Whether the process written down still lives is in no file.
                if (files.Owned && DrivenBy(id) is not null)
                {
                    return false;
                }

                return files.RepliesLinked
                    ? Kept(id).Count == task.Kept.Count && Raises(id).Count == task.Raises.Count
                    : files.Replies == task.Replies && files.Raises == task.RaisesListed;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private string StampOfLog(string id)
        {
            reads.CountLogStat();
            return SpendingLimit.Stamps([archive.Events(id).Path]);
        }

        private int? DrivenBy(string id)
        {
            reads.CountDrivenAsk();
            return archive.DrivenBy(id);
        }

        private IReadOnlyList<QuestionMove> Kept(string id)
        {
            reads.CountKept();
            return archive.Kept(id);
        }

        private IReadOnlyList<BudgetAdded> Raises(string id)
        {
            reads.CountKept();
            return archive.KeptRaises(id);
        }

        private TaskView Make(string id, Workflow? workflow, IReadOnlyList<TaskEvent> events, string? problem, int? drivenBy, IReadOnlyList<QuestionMove> kept, IReadOnlyList<BudgetAdded> raises)
        {
            var view = TaskView.Build(id, workflow ?? new Workflow { Id = "" }, events, _readers, _weights) with { Repository = key, Problem = problem, DrivenBy = drivenBy, Worktree = drivenBy is null ? null : archive.Worktree(id), LastWords = drivenBy is null ? archive.LastWords(id) : null };
            return view.WithKept(kept).WithKept(raises);
        }

        /// <summary>
        /// A stripped task's whole view, read from its log. The last few so read are kept, each until its log moves or the
        /// views are built again. Null where the log cannot be read to its end.
        /// </summary>
        public TaskView? ReadWhole(string id)
        {
            var stamp = SpendingLimit.Stamps([archive.Events(id).Path]);
            lock (_readBack)
            {
                var at = _wholes.FindIndex(held => held.Id == id);
                if (at >= 0)
                {
                    var held = _wholes[at];
                    _wholes.RemoveAt(at);
                    if (held.Stamp == stamp)
                    {
                        _wholes.Add(held);
                        return held.View;
                    }
                }
            }

            reads.CountLogOpen();
            var read = archive.Events(id).ReadFrom(0);
            if (read.Problem is not null)
            {
                return null;
            }

            var view = Make(id, archive.Workflow(id), read.Events, null, null, archive.Kept(id), archive.KeptRaises(id));
            lock (_readBack)
            {
                _wholes.RemoveAll(held => held.Id == id);
                _wholes.Add((id, stamp, view));
                if (_wholes.Count > WholesKept)
                {
                    _wholes.RemoveAt(0);
                }
            }

            return view;
        }
    }

    private sealed class Followed
    {
        public Workflow? Workflow;

        /// <summary>Empty, and not a list that was ever filled, while <see cref="Stripped"/>.</summary>
        public List<TaskEvent> Events = [];
        public long Offset;

        /// <summary>
        /// The task is finished and driven by none: <see cref="View"/> is without logs and the events are let go. Read again
        /// where its log moves, where it is driven or where the views are built again.
        /// </summary>
        public bool Stripped;
        public string Identity = "";

        /// <summary>The first event as the first reading had it, serialised, until the next reading sets <see cref="Identity"/>.</summary>
        public string? FirstLine;

        /// <summary>Whether the task has been read before.</summary>
        public bool Seen;

        /// <summary>How the log stood just before <see cref="Events"/> was last read from it; null where that read did not end.</summary>
        public string? LogStamp;

        public string? ReadProblem;
        public int? DrivenBy;
        public IReadOnlyList<QuestionMove> Kept = [];

        /// <summary><see cref="TaskFiles.Replies"/> as listed just before <see cref="Kept"/> was last read.</summary>
        public (long Length, DateTime Written)? Replies;

        /// <summary>The same of the kept raises of the budget.</summary>
        public IReadOnlyList<BudgetAdded> Raises = [];
        public (long Length, DateTime Written)? RaisesListed;
        public TaskView? View;
    }
}
