using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine;

public sealed record TaskOptions
{
    public string? TaskId { get; init; }

    /// <summary>What the task is asked to do. Placed in every prompt.</summary>
    public string Description { get; init; } = "";

    /// <summary>Overrides the configured budget for this task.</summary>
    public long? Budget { get; init; }

    /// <summary>Who dispatched the task: empty for the human themselves.</summary>
    public string DispatchedBy { get; init; } = "";

    /// <summary>The Specialist that delegates the task, by name; null for any other task.</summary>
    public string? Specialist { get; init; }

    /// <summary>The steps of a plan the task is for, as they were given. Empty for a task that has no plan.</summary>
    public IReadOnlyList<string> Steps { get; init; } = [];

    /// <summary>
    /// The steps of a plan that is not approved which the task builds, as they were given. The task is of no plan:
    /// it is merged as any task is, and ticks them itself.
    /// </summary>
    public IReadOnlyList<string> Builds { get; init; } = [];

    /// <summary>The plan, not approved, that a task of the <c>plan</c> workflow rewrites in place, or several as a comma-separated list, the first the lead, as given. Null for any other task.</summary>
    public string? Rewrites { get; init; }

    /// <summary>The plans the task splits or rewrites, as <c>SAL-PL-4</c>, which salon's posts of the task name. The person was told of them; they change nothing else.</summary>
    public IReadOnlyList<string> Reshapes { get; init; } = [];

    /// <summary>The proposal the task is started for, as <c>SAL-PR-3</c>, so that a start cut off before it was recorded can be found. Null for any other task.</summary>
    public string? Proposal { get; init; }

    /// <summary>The plan whose branch the task mends the conflict of, as <c>SAL-PL-1</c>. Null for any other task.</summary>
    public string? Mend { get; init; }

    /// <summary>
    /// The kind of a new address the task is to have as it starts, beyond what its workflow gives it anyway:
    /// <see cref="Addresses.Concept"/> for a task that writes a new concept. Null asks for none.
    /// </summary>
    public string? NewAddress { get; init; }

    /// <summary>Stored in task.json so a later process can rebuild the same provider.</summary>
    public string ProviderName { get; init; } = "";

    public IReadOnlyDictionary<string, string> ProviderOptions { get; init; } = new Dictionary<string, string>();

    /// <summary>The build of salon that starts the task. Stored in task.json.</summary>
    public string? Version { get; init; }
}

internal static class TaskInfoJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public static string Write(TaskInfo info) => JsonSerializer.Serialize(info, Options);

    public static TaskInfo Read(string json) =>
        JsonSerializer.Deserialize<TaskInfo>(json, Options) ?? throw new JsonException("The task document is empty.");
}

/// <summary>A task that runs, as <see cref="Driver.RunningIn"/> finds it.</summary>
/// <param name="Step">The step under way; null between steps.</param>
/// <param name="StepStarted">When <paramref name="Step"/> started; <see cref="TaskOwner.StartedAt"/> is when the driving process did.</param>
public sealed record TaskToStop(TaskOwner Owner, string? Address, string? Step, DateTimeOffset? StepStarted);

public sealed record TaskResult(string TaskId, TaskOutcome Outcome, string TaskDirectory, string TaskBranch)
{
    /// <summary>Where an approved task's branch stands; null when no merge was tried.</summary>
    public MergeStanding? Merge { get; init; }

    /// <summary>Why libraries' branches were not set once the task was merged. The merge stands all the same.</summary>
    public IReadOnlyList<string> LibraryBranchesLeft { get; init; } = [];

    /// <summary>A person ended the task without its work being accepted.</summary>
    public bool Declined { get; init; }

    /// <summary>The record that paused the task; null where it is not paused.</summary>
    public TaskPaused? Paused { get; init; }

    /// <summary>The addresses of the forks that held the task where it was last paused; null where it is not paused or none did.</summary>
    public IReadOnlyList<string>? Forks => Paused?.Forks;

    /// <summary>Why the catalogue's file was left uncommitted when the task was given its addresses, where that is to be told.</summary>
    public string? CatalogueUncommitted { get; init; }

    /// <summary>Why the task escalated, where it did for a check that was a fault both times; null otherwise.</summary>
    public string? Fault { get; init; }

    /// <summary>The task branch commit that holds the summary, when it was committed there.</summary>
    public string? SummaryCommit { get; init; }

    /// <summary>Set where a reply or a raise was kept and not yet recorded, another process holding the task: who holds it.</summary>
    public string? KeptFor { get; init; }

    /// <summary>Set where a raise added to the budget and drove nothing: the bound the task has now.</summary>
    public long? BoundNow { get; init; }

    /// <summary>The checks not run, since nothing they read changed.</summary>
    public IReadOnlyList<string> SkippedChecks { get; init; } = [];

    /// <summary>Why the checks of the task's merge into its plan's branch could not be run, where they could not.</summary>
    public string? Unchecked { get; init; }

    /// <summary>The task waits after stopping at twice its step's estimate.</summary>
    public bool StepStop { get; init; }
}

internal enum DriverPoint
{
    AfterStepStarted,
    AfterProvider,
    AfterCommit,
    DuringToolCall,

    /// <summary>A start has written the task's files and not yet recorded that the task started.</summary>
    BeforeStartRecorded,

    /// <summary>The task's branch holds the merge of its plan's branch, and nothing says so yet.</summary>
    AfterConflictBranch,

    /// <summary>The task's branch holds a reply written into the plan, and nothing says so yet.</summary>
    AfterRecordCommit,

    /// <summary>The driver has done all it will and not yet let the task go.</summary>
    BeforeLetGo,

    /// <summary>A move of the human's is worked out on the open task and not yet recorded.</summary>
    BeforeMoveRecorded,
}

internal sealed class DriverInterruptedException() : Exception("The driver was interrupted by a test probe.");

/// <summary>A pause ended a check step's wait for the machine, so that the check was not run.</summary>
internal sealed class WaitReleasedException() : Exception("A pause ended a wait for the machine.");

public sealed class Driver
{
    private readonly IRepository _repo;
    private readonly ISourceControl _sourceControl;
    private readonly IAgentProvider _provider;
    private readonly TimeProvider _time;
    private readonly IToolServer? _toolServer;

    private readonly TaskArchiveFactory _archives;
    private readonly CatalogueFactory _catalogues;
    private readonly RunningTasksFactory _running;
    private readonly StepToolsFactory _tools;
    private readonly PlanTasks _planTasks;
    private readonly PlanNoteFolders _noteFolders;

    private readonly IProcessEnder _processes;
    private readonly string? _searchKey;
    private readonly TaskRecordsFactory _records;
    private readonly LookSweep _looks;

    internal Driver(
        string repositoryPath, IAgentProvider provider, ISourceControl sourceControl, TimeProvider time, IToolServer? toolServer,
        SpendingLimitFactory spending, TaskArchiveFactory archives, CatalogueFactory catalogues, RunningTasksFactory running, StepToolsFactory tools,
        ICommandRunner runner, IPageLooker looker, PlanTasks planTasks, PlanNoteFolders noteFolders, IMachineReadings readings, IResourceQueue? resources, string? dataFolder, IPauses? pauses, IProcessEnder processes, string? searchKey, TaskRecordsFactory records, LookSweep looks,
        ForkHoldsFactory forks, IMergeQueues? mergeQueues)
    {
        _looks = looks;
        _forks = forks;
        _records = records;
        _searchKey = string.IsNullOrWhiteSpace(searchKey) ? null : searchKey;
        Searcher = new WebSearcher(new HttpWebSearchTransport(), time);
        _processes = processes;
        Pauses = pauses;
        MergeQueues = mergeQueues;
        Readings = readings;
        Resources = resources;
        DataFolder = dataFolder;
        _planTasks = planTasks;
        _noteFolders = noteFolders;
        _repo = Open(sourceControl, repositoryPath);
        _sourceControl = sourceControl;
        _provider = provider;
        _time = time;
        _toolServer = toolServer;
        _archives = archives;
        _catalogues = catalogues;
        _running = running;
        _tools = tools;
        Limit = spending.OfFolder(_repo.RootFolder, dataFolder);
        Commands = runner;
        Looker = looker;
    }

    private BoardPosts Posts => new(DataFolder, _sourceControl, _time);

    private readonly ForkHoldsFactory _forks;

    private ForkHolds? Forks => DataFolder is null ? null : _forks.OfListed(DataFolder, _repo.MainRootFolder);

    /// <summary>What the repository may spend. Without a data folder it counts tasks alone; with one, its Desk and what was allowed.</summary>
    public SpendingLimit Limit { get; set; }

    /// <summary>Salon's data folder on this machine, where what belongs to no repository is kept. Without one, a plan's note has nowhere to go, and no check takes turns.</summary>
    public string? DataFolder { get; set; }

    /// <summary>What is paused on this machine; null without a data folder.</summary>
    internal IPauses? Pauses { get; set; }

    /// <summary>
    /// Where merges into one branch take turns; null without a data folder, and then a task merges as it ends.
    /// Waiting behind the head is polled at <see cref="RunningPoll"/>.
    /// </summary>
    internal IMergeQueues? MergeQueues { get; set; }

    /// <summary>The version of the build this driver is part of, which the engine cannot tell for itself; empty where none is known.</summary>
    public string BuildVersion { get; set; } = "";

    private readonly Dictionary<string, IAgentProvider> _others = new();

    public void RegisterProvider(IAgentProvider provider) => _others.Add(provider.Name, provider);

    private IAgentProvider ProviderFor(Step step)
    {
        var name = step.Assignment?.Provider ?? _provider.Name;
        return name == _provider.Name ? _provider : _others.GetValueOrDefault(name)
            ?? throw new SalonSetupException(SetupError.UnmappedModel, $"Step '{step.Id}' needs '{name}'. This task is restricted to '{_provider.Name}'.");
    }

    /// <summary>The machine's queue for memory and processors. Without one, tool calls start at once.</summary>
    public IResourceQueue? Resources { get; set; }

    /// <summary>What runs checks and an agent's tool commands. Tests give one that answers from a table and starts no process.</summary>
    internal ICommandRunner Commands { get; set; }

    /// <summary>What is read of the machine to tell what other work took while a check ran.</summary>
    internal IMachineReadings Readings { get; set; }

    internal IPageLooker Looker { get; set; }

    /// <summary>What sends a step's searches. Tests give one that reaches no service.</summary>
    internal WebSearcher Searcher { get; set; }

    /// <summary>Called with the task id and task folder once this driver holds the task and is about to carry it on.</summary>
    public Action<string, string>? Driving { get; set; }

    /// <summary>Tests return true to stop the driver dead at a point, as a crash would.</summary>
    internal Func<DriverPoint, string, int, bool>? Probe { get; set; }

    /// <summary>Tests shorten the longest a tool call may run, which the configuration gives in whole minutes.</summary>
    internal TimeSpan? ToolTimeout { get; set; }

    /// <summary>How often a driver at work looks for replies kept since it last looked.</summary>
    internal TimeSpan KeptPoll { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>How often a task that waits its turn to run looks again.</summary>
    internal TimeSpan RunningPoll { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>Tests shorten the longest a check may run, which the configuration gives in whole minutes.</summary>
    internal TimeSpan? CheckTimeout { get; set; }

    public static string TasksDirectory(string repositoryRoot) => Path.Combine(repositoryRoot, "docs", "salon", "tasks");

    /// <summary>Repository-relative path of a task's committed record, such as summary.md.</summary>
    public static string RecordPath(string taskId, string fileName) => $"docs/salon/tasks/{taskId}/{fileName}";

    /// <summary>Opens the repository a folder is in. A folder in none throws <see cref="GitException"/>, as it always did.</summary>
    private static IRepository Open(ISourceControl sourceControl, string folder)
    {
        try
        {
            return sourceControl.Open(folder, new Signature(SalonAuthor.Name, SalonAuthor.Email));
        }
        catch (SourceControlException e)
        {
            throw new GitException(e.Message);
        }
    }

    /// <summary>The same git failure as ever: salon's callers know <see cref="GitException"/>.</summary>
    private static void Advance(IRepository repository, string branch, string commit, string expected)
    {
        try
        {
            repository.AdvanceBranch(branch, commit, expected);
        }
        catch (SourceControlException e)
        {
            throw new GitException(e.Message);
        }
    }

    public static TaskInfo ReadTaskInfo(string repositoryPath, string taskId, ISourceControl sourceControl)
    {
        var path = Path.Combine(TasksDirectory(Open(sourceControl, repositoryPath).RootFolder), taskId, "task.json");
        if (!File.Exists(path))
        {
            throw new SalonSetupException(SetupError.TaskNotFound, $"Task '{taskId}' was not found.");
        }

        return TaskReading.Read(Path.GetDirectoryName(path)!, taskId, "task.json", TaskInfoJson.Read);
    }

    public async Task<TaskResult> StartAsync(Workflow workflow, TaskOptions options, CancellationToken cancellationToken = default)
    {
        var config = ConfigLoader.Load(_repo.RootFolder) with { Provider = _provider.Name };
        if (options is { Mend: not null, Steps.Count: > 0 })
        {
            throw new SalonSetupException(SetupError.NothingToActOn, "A task is for steps of a plan or mends its branch, not both.");
        }

        if (options.Builds.Count > 0 && (options.Steps.Count > 0 || options.Mend is not null))
        {
            throw new SalonSetupException(SetupError.NothingToActOn, "A task builds steps of a plan that is not approved, or is a task of an approved plan; not both.");
        }

        var plan = options.Mend is { } mend ? PlanTasks.ForMend(_repo, mend)
            : options.Steps.Count > 0 ? _planTasks.ForStart(_repo, options.Steps, Addresses.PrefixFor(config.Prefix, Path.GetFileName(_repo.RootFolder)))
            : null;
        workflow = ConfigLoader.Bind(workflow, config);
        if (plan is not null)
        {
            workflow = Templates.WithOrdinaryChecks(workflow, config);
        }

        ConfigLoader.RequireAtStart(workflow, config, plan?.State.Territory, delegated: options.Specialist is not null);
        foreach (var step in workflow.Steps.Where(s => s.RunsOnProvider))
        {
            ProviderFor(step);
        }

        if (UnfitModel.Refusal(ModelSelection.Unfit(config, _provider.Name, workflow)) is { } unfit)
        {
            throw new SalonSetupException(SetupError.UnmappedModel, unfit);
        }

        if (plan is not null)
        {
            workflow = workflow.WithoutLastUsersGate();
        }

        DelegatedAuthority? authority = null;
        if (options.Specialist is { } delegator)
        {
            if (Limit.StandingRefusal(delegator) is { } unable)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, unable);
            }

            var (granted, gone) = Delegation(delegator, plan?.State.Territory, Policy.ProtectedPaths(config));
            authority = granted ?? throw new SalonSetupException(SetupError.NothingToActOn, gone!);
            if (authority.Refusals(workflow, workflow.GrantName) is { Count: > 0 } barred)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, string.Join(" ", barred));
            }
        }

        if (Limit.Refusal(config, options.Specialist) is { } refusal)
        {
            throw new SalonSetupException(SetupError.LimitReached, refusal);
        }

        var taskId = options.TaskId ?? NewTaskId(workflow.Id);
        if (!Validator.IsValidTaskId(taskId) || Addresses.Parse(taskId) is not null)
        {
            throw new SalonSetupException(SetupError.InvalidTaskId, $"'{taskId}' is not a usable task id.");
        }

        if (Pauses?.Look(_repo, PauseSubject.Task(taskId, plan?.State.Plan, options.Specialist)) is { Held: true } paused)
        {
            throw new SalonSetupException(SetupError.NothingToActOn,
                $"No task can start: it would be held by {string.Join(" and ", paused.Parents.Select(p => p.Describe()).DefaultIfEmpty(PauseNode.Task(taskId).Describe()))}, which is paused. Resume that first.");
        }

        var task = new Work(this, taskId, authority is null ? workflow.WithinTerritory(plan?.State.Territory) : workflow, config);
        // A delegated start is repeated under the same id, so what a cut-off one left does not stand in its way.
        if (HoldsMore(task.Directory) && !(options.Specialist is not null && CutOffStart(task.Directory)))
        {
            throw new SalonSetupException(SetupError.TaskExists, $"Task '{taskId}' already exists. Use resume to continue it.");
        }

        // Before anything is made or numbered: a request the workflow does not allow spends nothing.
        var plansAnew = workflow.Id == Plans.Workflow && plan is null && Plans.Named(options.Rewrites).Count == 0;
        if (options.NewAddress is { } asked
            && AddressRequests.Refusal(
                asked,
                authority is null
                    ? workflow.WithinTerritory(plan?.State.Territory).Steps
                    : workflow.Steps.Where(s => authority.Writes(s, AddressRequests.NewConceptFile(config))),
                config, plansAnew) is { } notGiven)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, notGiven);
        }

        var head = plan?.Tip ?? _repo.Head();
        var list = DataFolder is null ? null : new RepositoryList(DataFolder, _sourceControl);
        var shared = SharedSubmodules.Resolve(config.SharedSubmodules, _repo.MainRootFolder, list, () => _repo.ReadFileAt(head, ".gitmodules"));
        if (shared is SharedSubmodules.Unresolved unresolved)
        {
            throw new SalonSetupException(SetupError.ConfigInvalid, unresolved.Reason);
        }

        var builds = options.Builds.Count > 0 ? PlanTasks.ForBuilding(_repo, options.Builds, Addresses.PrefixFor(config.Prefix, Path.GetFileName(_repo.RootFolder)), head, _archives.For(_repo.RootFolder)) : null;
        IReadOnlyList<(Address Plan, string Document)>? rewrites = options.Rewrites is not null ? PlanTasks.ForRewriting(_repo, options.Rewrites, workflow.Id, Addresses.PrefixFor(config.Prefix, Path.GetFileName(_repo.RootFolder)), head, _archives.For(_repo.RootFolder)) : null;
        (Address Plan, string Document)? rewrite = rewrites?[0];
        // Read before this task holds a file of its own among the past tasks' folders.
        var expectedCost = plan is null ? null : ExpectedCost(plan, head);
        Directory.CreateDirectory(task.Directory);
        using var held = TaskLock.Take(task.Directory, taskId);

        // Another start of this id may have finished between the look above and the lock.
        if (options.Specialist is not null && CutOffStart(task.Directory))
        {
            foreach (var file in StartFiles)
            {
                File.Delete(Path.Combine(task.Directory, file));
            }
        }

        if (HoldsMore(task.Directory))
        {
            throw new SalonSetupException(SetupError.TaskExists, $"Task '{taskId}' already exists. Use resume to continue it.");
        }

        // A number that was given and then not used, because the start failed after this, is not given again.
        Address address;
        var writes = rewrite?.Plan;
        Address? concept = null;
        string? uncommitted;
        try
        {
            var prefix = Addresses.PrefixFor(config.Prefix, Path.GetFileName(_repo.RootFolder));
            var catalogue = _catalogues.For(_repo.RootFolder, prefix);
            var archive = _archives.For(_repo.RootFolder);
            address = catalogue.Mint(Addresses.Task, archive.HighestAddress(prefix, Addresses.Task));
            if (workflow.Id == Plans.Workflow && plan is null && rewrite is null)
            {
                writes = catalogue.Mint(Addresses.Plan, Math.Max(archive.HighestAddress(prefix, Addresses.Plan), PlanFiles.HighestNumber(_repo.RootFolder, prefix)));
            }

            uncommitted = catalogue.LeftUncommitted;
            if (options.NewAddress == Addresses.Concept)
            {
                // Claimed only for an id the caller gave: they alone can start it again after being cut off.
                (concept, var left) = MintConcept(prefix, options.TaskId);
                uncommitted = left ?? uncommitted;
            }
        }
        catch (Exception e) when (e is CatalogueException or IOException or UnauthorizedAccessException)
        {
            held.Dispose();
            Directory.Delete(task.Directory, recursive: true);
            throw new SalonSetupException(SetupError.ConfigInvalid, e.Message);
        }

        // The task starts with the catalogue's commit in it, so that its merge need not make one of its own for that.
        if (plan is null)
        {
            head = _repo.Head();
        }

        var info = new TaskInfo
        {
            TaskId = taskId,
            WorkflowId = workflow.Id,
            TaskBranch = address.Branch,
            ProviderName = options.ProviderName,
            OtherProviders = [.. _others.Keys],
            ProviderOptions = options.ProviderOptions,
            Version = options.Version,
            Address = address.ToString(),
            WritesPlan = writes?.ToString(),
        };

        try
        {
            // Under the plan's lock, so that of two starts for one step at the same moment one is refused.
            if (plan is not null)
            {
                _planTasks.DropCutOff(plan.Log, TasksDirectory(_repo.RootFolder));
                plan.Log.Append(_time, state => PlanTasks.Dispatch(state, plan, taskId, address));
            }
        }
        catch
        {
            held.Dispose();
            Directory.Delete(task.Directory, recursive: true);
            throw;
        }

        try
        {
            _repo.RemoveWorkingCopiesUnder(task.WorktreeRoot);
            try
            {
                _repo.CreateBranch(info.TaskBranch, head);
            }
            catch (SourceControlException e)
            {
                throw new SalonSetupException(SetupError.TaskExists,
                    $"Branch '{info.TaskBranch}' could not be made for {address}: it exists already, or another branch's name stands in its way, as '{address.Prefix.ToLowerInvariant()}' would. Rename or delete that branch and start again. ({e.Message})");
            }
        }
        catch
        {
            held.Dispose();
            Directory.Delete(task.Directory, recursive: true);
            _planTasks.Drop(plan?.Log, taskId, "It could not be started.", neverBegan: true);
            throw;
        }

        try
        {
            File.WriteAllText(Path.Combine(task.Directory, "workflow.json"), SalonJson.Serialize(workflow));
            File.WriteAllText(Path.Combine(task.Directory, "task.json"), TaskInfoJson.Write(info));
            if (Probe?.Invoke(DriverPoint.BeforeStartRecorded, taskId, 0) == true)
            {
                throw new DriverInterruptedException();
            }

            task.Append(new TaskStarted
            {
                TaskId = taskId,
                WorkflowId = workflow.Id,
                WorkflowGrantName = workflow.GrantName,
                BaseCommit = head,
                TaskBranch = info.TaskBranch,
                Description = options.Description,
                DispatchedBy = options.DispatchedBy,
                Specialist = options.Specialist,
                Proposal = options.Proposal,
                Steps = plan is { Mend: null, Fix: false } ? plan.Steps : builds,
                Plan = plan?.State.Plan,
                Territory = plan?.State.Territory,
                Mend = plan?.Mend?.From,
                Libraries = LibrariesAt(shared, head),
                Address = address.ToString(),
                WritesPlan = writes?.ToString(),
                Concept = concept?.ToString(),
                RewrittenDocument = rewrite?.Document,
                RewrittenPlans = rewrites?.Select(r => new RewrittenPlanStart(r.Plan.ToString(), r.Document)).ToList(),
                Reshapes = options.Reshapes.Count > 0 ? options.Reshapes : null,
                CatalogueUncommitted = uncommitted,
                Models = ModelSelection.Ids(workflow, config),
                Budget = options.Budget ?? config.Budget,
                ExpectedCost = expectedCost,
                Provider = _provider.Name,
            });
        }
        // A crash runs no clean-up, so the one a test stages runs none either.
        catch (Exception e) when (e is not DriverInterruptedException)
        {
            held.Dispose();
            Directory.Delete(task.Directory, recursive: true);
            _repo.DeleteBranch(info.TaskBranch, head);
            _planTasks.Drop(plan?.Log, taskId, "It could not be started.", neverBegan: true);
            throw;
        }

        // Repairs a landing cut off before its libraries' branches were set. The branch is asked for only with the
        // setting, so that a repository without it starts the same git calls.
        if (plan is null && config.SharedSubmodules is { Count: > 0 } && _repo.CheckedOutBranch() is { } from)
        {
            LibraryBranches.OfTask(_repo, from, e => task.Append(e));
        }

        held.BeginDriving();
        Driving?.Invoke(taskId, task.Directory);
        task.Holding(held);
        return await task.LoopAsync(cancellationToken);
    }

    /// <summary>The libraries a starting task is given, each with its pointer at <paramref name="head"/>; null where it is given none.</summary>
    private IReadOnlyList<TaskLibrary>? LibrariesAt(SharedSubmodules? shared, string head)
    {
        if (shared is not SharedSubmodules.Resolved resolved)
        {
            return null;
        }

        var pointers = _repo.SubmodulesAt(head, [.. resolved.Libraries.Select(library => library.Path)]);
        return [.. resolved.Libraries.Select(library =>
            new TaskLibrary(library.Path, library.Folder, pointers.FirstOrDefault(pointer => pointer.Path == library.Path)?.Commit))];
    }

    /// <summary>
    /// The expected cost of a task of an approved plan, its steps' sizes as the plan's document has them at the
    /// task's base. Null where it has none, or where what past tasks used cannot be read: that refuses no start.
    /// </summary>
    private long? ExpectedCost(PlanStart start, string head)
    {
        var built = start.Steps.Select(s => Addresses.ParseStep(s)!.Value).ToList();
        if (built.Count == 0)
        {
            return null;
        }

        try
        {
            if (_repo.ReadFileAt(head, start.State.Document!) is not { } text)
            {
                return null;
            }

            var document = Plans.Read(built[0].Plan, start.State.WithAdded(text));
            return PlanPricing.Read(_repo).Of(document).ExpectedCost(document, built);
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// A new concept's address, from the catalogue of the main checkout whatever branch is checked out there, and
    /// why it could not be committed where it was to be. A <paramref name="taskId"/> makes it the task's claim,
    /// which gives the same address again.
    /// </summary>
    private (Address Address, string? LeftUncommitted) MintConcept(string prefix, string? taskId)
    {
        var main = _repo.MainRootFolder;
        var concepts = Path.Combine(main, "docs", "salon", "concepts");
        var written = !Directory.Exists(concepts) ? 0 : Directory.EnumerateFiles(concepts, "*.md")
            .Select(file => Path.GetFileName(file).Split('-') is [var of, Addresses.Concept, var number, ..] && of == prefix && long.TryParse(number, out var n) ? n : 0)
            .DefaultIfEmpty(0)
            .Max();
        var catalogue = _catalogues.For(main, prefix);
        var address = catalogue.Mint(Addresses.Concept, written, taskId is null ? null : $"{taskId}/{Addresses.Concept}");
        return (address, catalogue.LeftUncommitted);
    }

    /// <param name="liftPause">True where a person resumes the task by name, which lifts a pause of its own first.</param>
    public async Task<TaskResult> ResumeAsync(string taskId, CancellationToken cancellationToken = default, bool liftPause = false)
    {
        TaskLock taken;
        try
        {
            taken = Hold(taskId);
        }
        catch (SalonSetupException e) when (e.Error == SetupError.TaskBusy && liftPause)
        {
            if (ResumeWaitingToMerge(taskId) is { } lifted)
            {
                return lifted;
            }

            throw;
        }

        using var held = taken;
        return await OnAsync(taskId, held, async task =>
        {
            var announced = false;

            // First, so that no fork is passed and no pause lifted on the way. A task that has merged has nothing left to hold.
            if (task.State is not { Finished: true, Merge.Done: true } && task.ForkedBy(stalls: true) is { Count: > 0 } forks)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' is not resumed. {ForkHoldWords.HeldBy(forks)}");
            }

            if (task.PausedBy() is { } holds)
            {
                // Refused before anything is lifted or recorded: a child is not resumed alone while a parent holds it.
                if (holds.ResumeRefusal is { } parent)
                {
                    throw new SalonSetupException(SetupError.NothingToActOn, parent);
                }

                if (!liftPause)
                {
                    throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' is paused. Resume it with: salon resume {taskId}");
                }

                Pauses!.Resume(_repo, PauseNode.Task(taskId));
            }

            if (task.State is { Outcome: TaskOutcome.Paused, Finished: false, GivenUp: false })
            {
                task.Append(new TaskResumed { By = _repo.UserName() });
            }

            if (task.State is { Outcome: TaskOutcome.BudgetExceeded, LimitUntil: not null, Finished: false, GivenUp: false })
            {
                if (Limit.Refusal(ConfigLoader.Load(_repo.RootFolder), task.State.Specialist) is { } refusal)
                {
                    throw new SalonSetupException(SetupError.LimitReached, refusal);
                }

                task.Append(new BudgetRaised { Tokens = 0, By = _repo.UserName() });
            }
            else if (task.State is { Outcome: TaskOutcome.BudgetExceeded, PlanStop: true, Finished: false, GivenUp: false })
            {
                // Where the weights cannot be read nothing is held to a plan's budget, and the task goes on.
                var spent = task.PlanSpent(out var unweighed);
                if (spent is null && !unweighed)
                {
                    throw new SalonSetupException(SetupError.LimitReached,
                        $"What plan {task.State.Plan} has used of its budget could not be read just now, and task '{taskId}' stopped at that budget. Resume it again.");
                }

                if (spent is { Out: true })
                {
                    throw new SalonSetupException(SetupError.LimitReached,
                        $"Plan {task.State.Plan} has used {spent.Used} weighted tokens of its budget of {spent.Budget}. Its tasks go on once it has more: salon plan budget {task.State.Plan} <weighted tokens>");
                }

                task.Append(new BudgetRaised { Tokens = 0, By = _repo.UserName() });
            }
            else if (task.State is { Outcome: TaskOutcome.ProviderLimit, Finished: false, GivenUp: false })
            {
                // Allowed before the reset too: the provider is the judge of that, and a step still refused stops here again.
                task.Append(new ProviderLimitResumed { By = _repo.UserName() });
            }
            else if (task.State is { Finished: true, Outcome: TaskOutcome.Approved, GivenUp: false, OutcomeRecorded: true, Merge.Done: false })
            {
                // Tried again; where it still conflicts, the loop opens the task again to resolve that.
                if (await task.WaitToMergeAsync(Announce, cancellationToken))
                {
                    task.MergeBack();
                }
            }

            _repo.RemoveWorkingCopiesUnder(task.WorktreeRoot);
            Announce();
            return await task.LoopAsync(cancellationToken);

            void Announce()
            {
                if (!announced)
                {
                    announced = true;
                    Driving?.Invoke(taskId, task.Directory);
                }
            }
        });
    }

    /// <summary>
    /// A paused task that waits in a merge queue is still driven, as a pause does not end that wait. Resuming it
    /// lifts its own pause and leaves that process to go on. Null where the task does not stand so.
    /// </summary>
    private TaskResult? ResumeWaitingToMerge(string taskId)
    {
        var directory = Folder(taskId);
        TaskReading.Require(directory, taskId);
        var state = TaskState.Fold(new EventStore(Path.Combine(directory, "events.jsonl")).ReadFrom(0).Events);
        if (state.MergeWaitsFor is null
            || Pauses?.Look(_repo, PauseSubject.Task(taskId, state.Plan, state.Specialist)) is not { Held: true } holds)
        {
            return null;
        }

        if (Forks?.StoppingTask(taskId, state, stalls: true) is { Count: > 0 } forks)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' is not resumed. {ForkHoldWords.HeldBy(forks)}");
        }

        if (holds.ResumeRefusal is { } parent)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, parent);
        }

        Pauses.Resume(_repo, PauseNode.Task(taskId));
        return new TaskResult(taskId, state.Outcome, directory, state.TaskBranch ?? "") { KeptFor = $"It waits to merge into {state.MergeWaitsFor}, and the process driving it goes on." };
    }

    /// <param name="shown">The record that opened the gate the decision was made on; null where the decision names none.</param>
    public async Task<TaskResult> DecideAsync(string taskId, bool approve, string? reason = null, CancellationToken cancellationToken = default, long? shown = null)
    {
        using var held = Hold(taskId);
        return await OnAsync(taskId, held, async task =>
        {
            task.RequireShownGate(shown);
            if (task.State.Outcome != TaskOutcome.AwaitingGate)
            {
                throw new SalonSetupException(SetupError.NoOpenGate, $"Task '{taskId}' has no open gate.");
            }

            // A decision is recorded only against the branch the task produced, so a refusal here can be retried.
            _repo.RemoveWorkingCopiesUnder(task.WorktreeRoot);
            while (true)
            {
                task.Settle();
                task.RequireBranchAtHead();
                if (approve)
                {
                    if (task.ForkedBy(stalls: true) is { Count: > 0 } forks)
                    {
                        throw new SalonSetupException(SetupError.NothingToActOn,
                            $"Task '{taskId}' is not approved. {ForkHoldWords.HeldBy(forks)} It can still be sent back or declined.");
                    }

                    task.RequireRepliesInPlan();

                    // Refused before it is recorded, so the gate stays open to be sent back.
                    // Refused here, the gate stays open, and the work may still be rejected.
                    if ((task.DraftRefusal() ?? task.Unauthorised()) is { } refused)
                    {
                        throw new SalonSetupException(SetupError.NothingToActOn, refused);
                    }
                }

                if (task.AppendPastKept(new GateDecided { StepId = task.State.CurrentStep!, Approved = approve, By = _repo.UserName(), Reason = reason ?? "" }))
                {
                    break;
                }

                task.TakeIn();
            }

            Driving?.Invoke(taskId, task.Directory);
            return await task.LoopAsync(cancellationToken);
        });
    }

    /// <summary>
    /// Records the person's reply to question <paramref name="question"/> of a task, or with <paramref name="withdraw"/>
    /// their withdrawal of it, and for a task that writes a plan writes it into the plan where salon can. Where the task
    /// waited on its answers and now waits on none, it is driven on: the step that asked runs again. So it is where the
    /// task stands at its gate with a reply that is not in the plan and no choice the plan was written on still open:
    /// the work is sent back to the step that asked. While a process holds the task the move is only kept
    /// (<see cref="KeptReplies"/>), which <see cref="TaskResult.KeptFor"/> says, and that process records it.
    /// </summary>
    public async Task<TaskResult> AnswerAsync(string taskId, long question, string text, string? option = null, bool withdraw = false, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var directory = Folder(taskId);
        TaskReading.Require(directory, taskId);
        var log = new EventStore(Path.Combine(directory, "events.jsonl"));
        var kept = new KeptReplies(directory);
        text = text.ReplaceLineEndings("\n").Trim();
        TaskLock? taken = null;
        TaskResult? onlyKept = null;
        using (kept.Gate())
        {
            var state = TaskState.Fold(log.ReadFrom(0).Events);
            var counted = state.WithKept(kept.All());
            if ((withdraw ? Questions.WithdrawRefusal(counted, question) : Questions.ReplyRefusal(counted, question, text, option)) is { } refusal)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, refusal);
            }

            QuestionMove move = withdraw
                ? new QuestionWithdrawn { Question = question }
                : new QuestionReplied { Question = question, Text = text, Option = option };
            kept.Keep(move with { By = _repo.UserName(), At = _time.GetLocalNow(), KeptAs = Guid.NewGuid().ToString("N") });

            // Tried while the gate is held: whoever holds the task has yet to take its last look, and will find this.
            try
            {
                taken = TaskLock.Take(directory, taskId);
            }
            catch (SalonSetupException e) when (e.Error == SetupError.TaskBusy)
            {
                onlyKept = new TaskResult(taskId, state.Outcome, directory, state.TaskBranch ?? "") { KeptFor = e.Message };
            }
        }

        if (onlyKept is not null)
        {
            return onlyKept;
        }

        using var held = taken!;
        return await OnAsync(taskId, held, async task =>
        {
            _repo.RemoveWorkingCopiesUnder(task.WorktreeRoot);
            // What cannot be committed stays in the log, and approving the gate says why.
            task.WriteTakenIn();
            return await task.LeaveAsync(cancellationToken);
        });
    }

    /// <summary>
    /// Merges an approved task's branch into the branch the repository is on, or for a task of a plan into the
    /// plan's branch, where an earlier try did not, and finds a branch merged since by hand to be merged.
    /// </summary>
    public async Task<TaskResult> MergeAsync(string taskId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var held = Hold(taskId);
        return await OnAsync(taskId, held, async task =>
        {
            if (task.State is not { Finished: true, Outcome: TaskOutcome.Approved })
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' is not approved, and only an approved task is merged.");
            }

            if (task.State.GivenUp)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' was declined after it was approved, and is not merged.");
            }

            var tried = task.State.Merge;
            var announced = false;
            void Announce()
            {
                if (!announced)
                {
                    announced = true;
                    Driving?.Invoke(taskId, task.Directory);
                }
            }

            // A merge takes its turn, and both Settle and MergeBack make one. A wait that a fork ends records why.
            if (task.State.Merge is not { Done: true })
            {
                await task.WaitToMergeAsync(Announce, cancellationToken);
            }

            task.Settle();
            if (!task.State.OutcomeRecorded)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' has no outcome on its branch yet, and is not merged without it.");
            }

            // Settling merges a task whose outcome it has just committed; anything else is tried here.
            if (task.State.Merge is not { Done: true } && ReferenceEquals(task.State.Merge, tried))
            {
                task.MergeBack();
            }

            _repo.RemoveWorkingCopiesUnder(task.WorktreeRoot);

            // Announced only where there is more to run: a caller handed this off otherwise hears how the merge ended.
            if (task.ReopenForConflict() || task.PlanBranchUnchecked)
            {
                Announce();
            }

            return await task.LoopAsync(cancellationToken);
        });
    }

    /// <summary>
    /// Sends the work at an open gate back to <paramref name="to"/>, or else to the last authoring step before
    /// the gate, with a note for that step's agent.
    /// </summary>
    public Task<TaskResult> SendBackAsync(string taskId, string note, string? to = null, CancellationToken cancellationToken = default, DraftActs.Send? draft = null, long? shown = null) =>
        ActAsync(taskId, atGate: true, cancellationToken, task =>
        {
            task.RequireShownGate(shown);
            if (task.State is not { Outcome: TaskOutcome.AwaitingGate, CurrentStep: { } gate })
            {
                throw new SalonSetupException(SetupError.NoOpenGate, $"Task '{taskId}' has no open gate.");
            }

            task.RequireDraftSubject(draft, escalation: false);

            if (string.IsNullOrWhiteSpace(note))
            {
                throw new SalonSetupException(SetupError.NothingToActOn, "Say what is to change: work is sent back with a note.");
            }

            // Refused here, the gate stays open to be approved or declined.
            if (task.State.Specialist is { } delegator && Limit.ArchivedRefusal(delegator) is { } retired)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"{retired} No more work is done for it: approve or decline the gate.");
            }

            var before = task.Workflow.Steps.Take(task.Workflow.IndexOf(gate)).ToList();
            var back = to is null
                ? before.LastOrDefault(s => s.Kind == StepKind.Author)
                : before.FirstOrDefault(s => s.Id == to && s.Kind != StepKind.HumanGate);
            if (back is null)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, to is null
                    ? $"No step before gate '{gate}' writes, so there is nowhere to send the work back to."
                    : $"'{to}' is not a step before gate '{gate}' that work can be sent back to.");
            }

            return new GateSentBack { StepId = gate, BackTo = back.Id, Note = note.Trim(), By = _repo.UserName(), Draft = draft?.Id, Edited = draft?.Edited ?? false };
        });

    /// <summary>
    /// Has an escalated task go on: the step <see cref="TaskState.RetryStep"/> names runs again, with those after it,
    /// and every loop has its limit once more. Where the finish escalated (<see cref="Escalated.OfFinish"/>) and no
    /// note is given, no author runs (<see cref="Work.Retry"/>). Marks of a merge left in files are not such an
    /// escalation: while they are still there, an author takes them out, with a note or without. Once they are gone,
    /// passed work that was brought up to date since is retried as a finish is.
    /// </summary>
    public Task<TaskResult> RetryAsync(string taskId, string? note = null, CancellationToken cancellationToken = default, DraftActs.Send? draft = null) =>
        ActAsync(taskId, atGate: false, cancellationToken, task =>
        {
            if (task.State is not { Outcome: TaskOutcome.Escalated, Finished: false, GivenUp: false, CurrentStep: { } failed })
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' is not waiting after escalating.");
            }

            task.RequireDraftSubject(draft, escalation: true);
            return task.Retry(failed, (note ?? "").Trim(), _repo.UserName()) with { Draft = draft?.Id, Edited = draft?.Edited ?? false };
        });

    /// <summary>
    /// Records that an escalated task is to be retried after the task at <paramref name="after"/> is merged. The task
    /// stays escalated and nothing is run. A wait it had is replaced.
    /// </summary>
    public async Task<TaskResult> RetryAfterAsync(string taskId, string after, string? note = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var held = Hold(taskId);
        return await OnAsync(taskId, held, task =>
        {
            if (task.State is not { Outcome: TaskOutcome.Escalated, Finished: false, GivenUp: false })
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' is not waiting after escalating.");
            }

            if (Addresses.Parse(after) is not { Kind: Addresses.Task } address)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"'{after}' is not the address of a task. Only a task's address can be waited on, such as SAL-TK-7.");
            }

            var archive = _archives.For(_repo.RootFolder);
            if (archive.TaskIdOf(address) is not { } otherId)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"No task of this repository has the address {address}.");
            }

            if (otherId == taskId)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' cannot wait on itself, {address}.");
            }

            if (TaskState.Fold(archive.Events(otherId).ReadFrom(0).Events).EndedUnmerged)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Task {address} ended without being merged, so nothing waits on it.");
            }

            task.Append(new WaitSet { Address = address.ToString(), Note = (note ?? "").Trim(), By = _repo.UserName() });
            return Task.FromResult(task.Result());
        });
    }

    /// <summary>
    /// Brings a task that waits after escalating up to the commit the repository is on, or for a task of a plan
    /// the commit the plan's branch is at, which is its base from then on. A task that has changed nothing has its branch moved there; one with work of its own has that
    /// commit merged into its branch, unless that would conflict. A branch already moved to a merge of such a commit
    /// into the task's work, made by hand or by salon, is recorded as it is. So is a commit made by hand that takes
    /// out the marks the task waits over (<c>TakesOut</c>), after which the commit above is taken in as into any work.
    /// The task goes on waiting either way.
    /// </summary>
    public async Task<TaskResult> BringUpToDateAsync(string taskId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var held = Hold(taskId);
        return await OnAsync(taskId, held, task =>
        {
            if (task.State is not { Outcome: TaskOutcome.Escalated, Finished: false, GivenUp: false })
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' is not waiting after escalating.");
            }

            _repo.RemoveWorkingCopiesUnder(task.WorktreeRoot);
            if (task.BringUpToDate() is { } nothing)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, nothing.Why);
            }

            return Task.FromResult(task.Result());
        });
    }

    /// <summary>
    /// Does what the wait of a task of no plan is for, once the task at <paramref name="after"/> is merged: brings
    /// the waiting task up to date and has its failed work run again, with the wait's note. Where the awaited task
    /// ended unmerged, or the waiting one cannot be brought up to date, the wait is ended with the reason and nothing
    /// is run. Refused where the task no longer waits for that address, or the awaited task has not ended yet.
    /// </summary>
    public async Task<TaskResult> FollowWaitAsync(string taskId, string after, CancellationToken cancellationToken = default)
    {
        using var held = Hold(taskId);
        return await OnAsync(taskId, held, async task =>
        {
            if (task.State is not { Outcome: TaskOutcome.Escalated, Finished: false, GivenUp: false, Plan: null, CurrentStep: { } failed }
                || Addresses.Parse(after) is not { } address || Addresses.Parse(task.State.WaitsOn) != address)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' is not a task of no plan that waits for {after}.");
            }

            var archive = _archives.For(_repo.RootFolder);
            if (archive.TaskIdOf(address) is not { } otherId)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"No task of this repository has the address {address}.");
            }

            var awaited = TaskState.Fold(archive.Events(otherId).ReadFrom(0).Events);
            if (awaited.EndedUnmerged)
            {
                return End($"Task {address} ended without being merged.");
            }

            if (!awaited.IsMerged)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Task {address} is not merged yet.");
            }

            _repo.RemoveWorkingCopiesUnder(task.WorktreeRoot);

            // Having everything already is no obstacle: the person, or a follow cut off before the retry, brought it up.
            var why = task.BringUpToDate() is { } nothing ? nothing.HasAll ? null : nothing.Why : task.State.NotUpToDate;
            if (why is not null)
            {
                return End($"Task {address} was merged, but this task could not be brought up to date: {why}");
            }

            var note = new EventStore(Path.Combine(task.Directory, "events.jsonl")).ReadAll().OfType<WaitSet>().Last().Note;
            task.Append(task.Retry(failed, note, _repo.UserName()));
            Driving?.Invoke(taskId, task.Directory);
            return await task.LoopAsync(cancellationToken);

            TaskResult End(string reason)
            {
                task.Append(new WaitEnded { Address = address.ToString(), Reason = reason });
                return task.Result();
            }
        });
    }

    /// <summary>
    /// Adds to the budget shown of a task that is open, whatever it waits for. One that stopped at a bound of its own
    /// goes on; of any other nothing else changes and nothing is driven, which <see cref="TaskResult.BoundNow"/> says.
    /// While a process holds the task the raise is kept for that process to record, as a reply is, which
    /// <see cref="TaskResult.KeptFor"/> says.
    /// </summary>
    public async Task<TaskResult> RaiseBudgetAsync(string taskId, long tokens, CancellationToken cancellationToken = default)
    {
        var directory = Folder(taskId);
        TaskReading.Require(directory, taskId);
        var log = new EventStore(Path.Combine(directory, "events.jsonl"));
        var kept = new KeptReplies(directory);
        TaskLock? taken = null;
        using (kept.Gate())
        {
            var recorded = TaskState.Fold(log.ReadFrom(0).Events);
            var state = recorded.WithKept(kept.Raises());
            RequireRaise(taskId, state, tokens);
            var raise = new BudgetAdded { Tokens = tokens, By = _repo.UserName(), At = _time.GetLocalNow() };
            try
            {
                taken = TaskLock.Take(directory, taskId);
            }
            catch (SalonSetupException e) when (e.Error == SetupError.TaskBusy)
            {
                // Kept under the gate: whoever holds the task has yet to take its last look, and will find this.
                kept.Keep(raise with { KeptAs = Guid.NewGuid().ToString("N") });
                return new TaskResult(taskId, state.Outcome, directory, state.TaskBranch ?? "") { KeptFor = e.Message };
            }

            // Recorded here, with no driver opened: the task's marks and everything it waits for stay as they are.
            if (!recorded.StoppedAtBound)
            {
                using var recording = taken;
                var now = RecordRaises(directory, raise);
                return new TaskResult(taskId, now.Outcome, directory, now.TaskBranch ?? "") { BoundNow = now.BoundingBudget };
            }
        }

        using var held = taken!;
        return await OnAsync(taskId, held, async task =>
        {
            _repo.RemoveWorkingCopiesUnder(task.WorktreeRoot);
            while (!task.AppendPastKept(task.State.Raise(tokens, _repo.UserName())))
            {
                task.TakeIn();
            }

            Driving?.Invoke(taskId, task.Directory);
            return await task.LoopAsync(cancellationToken);
        });
    }

    /// <summary>
    /// <see cref="RaiseBudgetAsync"/> for a plan's owner and the Desk, who add only to a task that stopped at a budget
    /// of its own and that nothing holds.
    /// </summary>
    public Task<TaskResult> RaiseStoppedBudgetAsync(string taskId, long tokens, CancellationToken cancellationToken = default) =>
        ActAsync(taskId, atGate: false, cancellationToken, task =>
        {
            if (task.State is not { Outcome: TaskOutcome.BudgetExceeded, Finished: false, GivenUp: false })
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' is not waiting after stopping for its budget.");
            }

            if (task.State.LimitUntil is not null)
            {
                throw new SalonSetupException(SetupError.NothingToActOn,
                    $"Task '{taskId}' stopped at the repository's limit or a Specialist's cap for the period, not at a budget of its own. Resume it once more may be spent.");
            }

            if (task.State.PlanStop)
            {
                throw new SalonSetupException(SetupError.NothingToActOn,
                    $"Task '{taskId}' stopped because plan {task.State.Plan} has used its budget, not at a budget of its own. Add to the plan's with 'salon plan budget {task.State.Plan} <weighted tokens>', then resume the task.");
            }

            RequireRaise(taskId, task.State, tokens);
            return new BudgetRaised { Tokens = tokens, By = _repo.UserName() };
        });

    /// <summary>Refuses a raise the task, standing as <paramref name="state"/> says, cannot take.</summary>
    private void RequireRaise(string taskId, TaskState state, long tokens)
    {
        if (state.GivenUp)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' was given up, so nothing is added to its budget.");
        }

        if (state.Finished || state.Outcome == TaskOutcome.Rejected)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' has ended, so nothing is added to its budget.");
        }

        var bound = state.BoundingBudget;
        if (bound <= 0)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, $"Task '{taskId}' has no budget to add to.");
        }

        // What the task has used now, under the weights now, whatever the log's stop recorded.
        var used = state.WeightedTokens(ConfigLoader.Weights(Limit.MainRoot));
        // A sum past the largest number wraps below what is used, and is refused with the rest.
        if (tokens <= 0 || bound + tokens <= used)
        {
            var of = state.StepStop ? $"and stopped at twice its step's estimate, now {bound}" : $"of a budget of {bound}";
            throw new SalonSetupException(SetupError.NothingToActOn,
                $"Task '{taskId}' has used {used} weighted tokens {of}. Raise it by more than {Math.Max(0, used - bound)} weighted tokens.");
        }
    }

    /// <summary>
    /// Records in a task's log the raises kept for it and not there, then <paramref name="more"/>. Only the holder of
    /// the task's lock may.
    /// </summary>
    private TaskState RecordRaises(string directory, params BudgetAdded[] more)
    {
        var log = new EventStore(Path.Combine(directory, "events.jsonl"));
        var state = TaskState.Fold(log.ReadAll());
        state = state with { LastSeq = Math.Max(state.LastSeq, log.HighestSkippedSeq()) };
        foreach (var raise in new KeptReplies(directory).PendingRaises(state).Concat(more))
        {
            var stamped = state.Raise(raise.Tokens, raise.By, raise.KeptAs) with { Seq = state.LastSeq + 1, At = _time.GetLocalNow() };
            log.Append(stamped);
            state = state.Apply(stamped);
        }

        return state;
    }

    /// <summary>
    /// Ends a task that waits after escalating or stopping for budget, with the outcome it waited with. A task
    /// that is running is stopped first, with whatever its driver started, and ends as escalated, as does one
    /// that waits at a gate. An approved task whose merge was held stays approved and is not merged after.
    /// </summary>
    public Task<TaskResult> GiveUpAsync(string taskId, string? reason = null, CancellationToken cancellationToken = default)
    {
        // Before anything is stopped: a task this build cannot read is left as it is.
        if (Validator.IsValidTaskId(taskId))
        {
            TaskReading.Require(Path.Combine(TasksDirectory(_repo.RootFolder), taskId), taskId);
        }

        StopDriver(taskId);
        return ActAsync(taskId, atGate: false, cancellationToken, task =>
        {
            var given = new GivenUp { By = _repo.UserName(), Reason = (reason ?? "").Trim() };
            switch (task.State)
            {
                case { Outcome: TaskOutcome.Escalated or TaskOutcome.BudgetExceeded or TaskOutcome.ProviderLimit, Finished: false }:
                case { Outcome: TaskOutcome.Approved, Finished: true, GivenUp: false, Merge: { Done: false } }:
                    return given;
                case { Outcome: TaskOutcome.AwaitingGate, CurrentStep: { } gate }:
                    task.Append(new Escalated { StepId = gate, Reason = given.By.Length > 0 ? $"Declined at the gate, by {given.By}." : "Declined at the gate." });
                    return given;
                case { WaitsOnAnswers: true, CurrentStep: { } asking }:
                    task.Append(new Escalated { StepId = asking, Reason = $"Declined while it waited on answers, by {given.By}." });
                    return given;
                case { Outcome: TaskOutcome.Running or TaskOutcome.Paused, Finished: false }:
                    var how = task.State.Outcome == TaskOutcome.Paused ? "Declined while it was paused" : "Stopped while it ran";
                    if (task.State is { Phase: StepPhase.InProgress, CurrentStep: { } under })
                    {
                        var unanswered = task.Workflow.Steps.Any(s => s.Id == under && s.RunsOnProvider);
                        task.Append(new StepFinished { StepId = under, Attempt = task.State.CurrentAttempt, Succeeded = false, NoAnswer = unanswered, Declined = true, Result = $"{how}, by {given.By}." });
                    }

                    task.Append(new Escalated { StepId = task.State.CurrentStep ?? task.Workflow.Steps[0].Id, Reason = $"{how}, by {given.By}." });
                    return given;
                default:
                    throw new SalonSetupException(SetupError.NothingToActOn,
                        $"Task '{taskId}' is not running and does not wait on anyone.");
            }
        });
    }

    /// <summary>
    /// Ends the process driving a task that is running, if another one is, and everything that process started.
    /// A task that waits is left alone: what holds it then is someone's move on it.
    /// </summary>
    private void StopDriver(string taskId)
    {
        if (Running(taskId) is not { } running)
        {
            return;
        }

        // Where it cannot be ended, or is this process, taking the task's lock says so.
        _ = _processes.End(running.Owner, []);
    }

    /// <summary>The task where <see cref="GiveUpAsync"/> would stop it; null where it would not.</summary>
    public TaskToStop? Running(string taskId) =>
        Validator.IsValidTaskId(taskId) ? RunningIn(Path.Combine(TasksDirectory(_repo.RootFolder), taskId)) : null;

    /// <summary>
    /// The task in <paramref name="directory"/> where it runs, which declining it would stop; null where it waits,
    /// has ended or its driver has died.
    /// </summary>
    public static TaskToStop? RunningIn(string directory)
    {
        var log = Path.Combine(directory, "events.jsonl");
        if (!File.Exists(log))
        {
            return null;
        }

        var events = new EventStore(log).ReadFrom(0).Events;
        if (TaskState.Fold(events) is not { Outcome: TaskOutcome.Running, Finished: false } state
            || TaskLock.Driver(directory) is not { } owner)
        {
            return null;
        }

        var step = state.Phase == StepPhase.InProgress ? state.CurrentStep : null;
        var started = step is null ? null : events.OfType<StepStarted>().LastOrDefault(s => s.StepId == step)?.At;
        return new TaskToStop(owner, state.Address, step, started);
    }

    /// <summary>Records one move of the human's on a task that waits, then drives the task on from there.</summary>
    /// <param name="atGate">
    /// Whether the move is made at a gate, as a decision is: what the gate was owed is settled first, and the
    /// move is refused when the task's branch was moved outside salon.
    /// </param>
    private async Task<TaskResult> ActAsync(string taskId, bool atGate, CancellationToken cancellationToken, Func<Work, TaskEvent> move)
    {
        using var held = Hold(taskId);
        return await OnAsync(taskId, held, async task =>
        {
            var made = move(task);
            _repo.RemoveWorkingCopiesUnder(task.WorktreeRoot);
            if (atGate)
            {
                task.Settle();
                task.RequireBranchAtHead();
            }

            Probe?.Invoke(DriverPoint.BeforeMoveRecorded, taskId, 0);
            while (!task.AppendPastKept(made))
            {
                task.TakeIn();
            }

            Driving?.Invoke(taskId, task.Directory);
            return await task.LoopAsync(cancellationToken);
        });
    }

    /// <summary>
    /// Opens a task that is held and does <paramref name="move"/> on it. A move that ends by an error leaves the task
    /// marked as one whose driver did not finish. A refusal does not: salon refuses with these two exceptions, and
    /// what git itself fails at is a <see cref="SourceControlException"/>.
    /// </summary>
    private async Task<TaskResult> OnAsync(string taskId, TaskLock held, Func<Work, Task<TaskResult>> move)
    {
        await using var task = Open(taskId, held);
        try
        {
            task.OwnPlaces();
            return await move(task);
        }
        catch (Exception e) when (e is not (SalonSetupException or GitException))
        {
            task.Failed();
            throw;
        }
    }

    /// <summary>
    /// Whether salon may put the paths a step may not keep back and keep the rest of its work. Not where one is
    /// protected, nor for a step that may write nothing, whose verdict would be on files it had changed, nor for the
    /// plan's document, where putting it back would take the task's ticks with it.
    /// </summary>
    private static bool MayBePutBack(Step step, IReadOnlyList<string> protectedPaths, IReadOnlyList<string> outside, PlanDocumentChange? document) =>
        step is { Kind: StepKind.Author, WriteScope.Count: > 0 }
        && !outside.Any(path => Policy.IsProtected(protectedPaths, path) || document?.Holds(path) == true);

    /// <summary>Shortens a file to <paramref name="limit"/> bytes and says at its end how much went.</summary>
    internal static void CutTo(string path, int limit)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite);
        var removed = file.Length - limit;
        if (removed <= 0)
        {
            return;
        }

        file.SetLength(limit);
        file.Seek(0, SeekOrigin.End);
        file.Write(Encoding.UTF8.GetBytes($"\n[{removed} more bytes removed]\n"));
    }

    /// <summary>The folder a task's worktrees are made under: one for each attempt of a step, but one for all attempts of a step whose session is kept. Task ids are only unique within a repository, so it is keyed by repository too.</summary>
    public static string WorktreeRootOf(string repositoryRoot, string taskId) =>
        Path.Combine(WorktreesFolder(Environment.GetEnvironmentVariable(WorktreesVariable), Path.GetTempPath()), RepositoryKey(repositoryRoot), taskId);

    public const string WorktreesVariable = "SALON_WORKTREES";

    /// <summary>The folder every repository's worktrees are made under: the one the variable names, else one in the temporary folder.</summary>
    internal static string WorktreesFolder(string? set, string temporary) =>
        set is { Length: > 0 } ? Path.GetFullPath(set) : Path.Combine(temporary, "salon", "worktrees");

    /// <summary>A short name for a repository on this machine, from where it is.</summary>
    internal static string RepositoryKey(string repositoryRoot)
    {
        var normalized = Path.GetFullPath(repositoryRoot).TrimEnd(Path.DirectorySeparatorChar).ToUpperInvariant();
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)))[..12];
    }

    /// <summary>True when a task folder holds anything but the lock and its owner: a task, or someone's notes.</summary>
    private static bool HoldsMore(string taskDirectory) =>
        Directory.Exists(taskDirectory)
        && Directory.EnumerateFileSystemEntries(taskDirectory).Any(e => Path.GetFileName(e) is not (TaskLock.LockFile or TaskLock.OwnerFile));

    private static readonly string[] StartFiles = ["workflow.json", "task.json", "events.jsonl"];

    /// <summary>True for a folder a start was cut off in: it holds only what a start writes, and no record that the task started.</summary>
    private static bool CutOffStart(string taskDirectory) =>
        HoldsMore(taskDirectory)
        && Directory.EnumerateFileSystemEntries(taskDirectory)
            .All(e => Path.GetFileName(e) is TaskLock.LockFile or TaskLock.OwnerFile || StartFiles.Contains(Path.GetFileName(e)))
        && TaskState.Fold(new EventStore(Path.Combine(taskDirectory, "events.jsonl")).ReadAll()).TaskBranch is null;

    private string Folder(string taskId)
    {
        var directory = Path.Combine(TasksDirectory(_repo.RootFolder), taskId);
        if (!Validator.IsValidTaskId(taskId) || !File.Exists(Path.Combine(directory, "workflow.json")))
        {
            throw new SalonSetupException(SetupError.TaskNotFound, $"Task '{taskId}' was not found.");
        }

        return directory;
    }

    private TaskLock Hold(string taskId) => TaskLock.Take(Folder(taskId), taskId);

    /// <summary>Records in a task's log what is kept for it and not there. Only the holder of the task's lock may.</summary>
    private static void RecordKept(string directory)
    {
        var log = new EventStore(Path.Combine(directory, "events.jsonl"));
        var state = TaskState.Fold(log.ReadAll());
        state = state with { LastSeq = Math.Max(state.LastSeq, log.HighestSkippedSeq()) };
        var kept = new KeptReplies(directory);
        foreach (var move in kept.Pending(state))
        {
            var stamped = move with { Seq = state.LastSeq + 1 };
            log.Append(stamped);
            state = state.Apply(stamped);
        }

        foreach (var raise in kept.PendingRaises(state))
        {
            var stamped = state.Raise(raise.Tokens, raise.By, raise.KeptAs) with { Seq = state.LastSeq + 1, At = raise.At };
            log.Append(stamped);
            state = state.Apply(stamped);
        }
    }

    private Work Open(string taskId, TaskLock held)
    {
        var directory = Path.Combine(TasksDirectory(_repo.RootFolder), taskId);
        var workflowPath = Path.Combine(directory, "workflow.json");
        if (!Validator.IsValidTaskId(taskId) || !File.Exists(workflowPath))
        {
            throw new SalonSetupException(SetupError.TaskNotFound, $"Task '{taskId}' was not found.");
        }

        TaskReading.Require(directory, taskId);
        var workflow = SalonJson.ParseWorkflow(File.ReadAllText(workflowPath));
        var state = TaskState.Fold(new EventStore(Path.Combine(directory, "events.jsonl")).ReadAll());
        if (state.TaskBranch is null)
        {
            throw new SalonSetupException(SetupError.TaskNotFound, $"Task '{taskId}' has no readable start event and cannot be continued.");
        }

        SalonConfig config;
        try
        {
            if (_repo.CheckedOutBranch() == state.TaskBranch)
            {
                throw new SalonSetupException(SetupError.TaskBranchCheckedOut,
                    $"Branch '{state.TaskBranch}' is checked out here. Switch to another branch before continuing the task.");
            }

            // The pin is for models only: those a task started with are the ones it finishes with, whatever salon.json
            // says now. Its territory is not pinned; a continue takes the plan's.
            config = ConfigLoader.Load(_repo.RootFolder);
            ConfigLoader.Require(workflow, config, inPlan: state.Plan is not null, pinned: state.Models);
        }
        catch (SalonSetupException)
        {
            RecordKept(directory);
            throw;
        }

        // A continued task of a plan runs under the territory the plan holds now; the task's own is kept where the
        // plan's log cannot be read or holds none.
        var territory = PlanTerritoryNow(state) is { Count: > 0 } now ? now : state.Territory;
        var task = new Work(this, taskId, state.Specialist is null ? workflow.WithinTerritory(territory) : workflow, config);
        task.Holding(held);
        task.Replay();
        if (state.Plan is not null && territory is not null && !(state.Territory ?? []).SequenceEqual(territory))
        {
            task.Append(new TerritoryTaken { Territory = territory, Previous = state.Territory ?? [] });
        }

        if (held.Unfinished)
        {
            // A driver an abort set out to end did not die, though the abort may not have recorded what it cut.
            if (!held.Aborted)
            {
                task.Append(new DriverDied());
            }
            else if (task.State is { Outcome: TaskOutcome.Running, Finished: false, GivenUp: false, WaitsOnAnswers: false })
            {
                task.Append(new TaskPaused { Held = [], Aborted = true });
            }
        }

        held.BeginDriving();
        task.TakeUpRecord();
        task.TakeIn();
        return task;
    }

    /// <summary>The territory of the plan the task is of, as its log holds it now; null where the task has no plan or the log cannot be read.</summary>
    private IReadOnlyList<string>? PlanTerritoryNow(TaskState state)
    {
        if (Addresses.Parse(state.Plan) is not { } address)
        {
            return null;
        }

        try
        {
            return new PlanLog(_repo.MainRootFolder, address).State().Territory;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>The bounds of a task a Specialist delegated, under its grant as it stands now; or why there is none.</summary>
    private (DelegatedAuthority? Authority, string? Refused) Delegation(string specialist, IReadOnlyList<string>? territory, IReadOnlyList<string> protectedPaths)
    {
        var (grant, problem) = Limit.Grant(specialist);
        return grant is null ? (null, problem) : (new DelegatedAuthority(grant, territory, protectedPaths), null);
    }

    private string NewTaskId(string workflowId)
    {
        var stem = $"{_time.GetLocalNow():yyyyMMdd-HHmm}-{workflowId}";
        var id = stem;
        for (var n = 2; Directory.Exists(Path.Combine(TasksDirectory(_repo.RootFolder), id)) || _repo.BranchExists($"salon/{id}"); n++)
        {
            id = $"{stem}-{n}";
        }

        return id;
    }

    private sealed class Work(Driver driver, string taskId, Workflow workflow, SalonConfig config) : IAsyncDisposable
    {
        private readonly KeptReplies _kept = new(Path.Combine(TasksDirectory(driver._repo.RootFolder), taskId));
        private TaskLock? _held;

        /// <summary>The driver stopped short, as a crash would: what is kept waits for the next holder.</summary>
        private bool _broken;

        /// <summary>A move ended by an error: the task is let go with its mark left for the next holder.</summary>
        private bool _failed;

        private bool _unwritten;
        private bool _took;
        private bool _answered;

        /// <summary>A kept raise was recorded after the task had stopped at its bound, so the task is to go on.</summary>
        private bool _resumed;

        /// <summary>Why the checks of the task's merge into its plan's branch could not be run.</summary>
        private string? _unchecked;

        public void Holding(TaskLock held) => _held = held;

        public void Failed() => _failed = true;

        /// <summary>
        /// A place the task already has in a merge queue, such as one a server claimed for its resume, is this
        /// drive's: it names this process, so that it goes with it, and is given up as the drive ends.
        /// </summary>
        public void OwnPlaces()
        {
            if (driver.MergeQueues is not { } queues)
            {
                return;
            }

            bool Mine(MergePlace place) => string.Equals(place.Holder, taskId, StringComparison.OrdinalIgnoreCase);
            try
            {
                var branches = queues.Read(Repo).Where(queue => queue.Places.Any(Mine)).Select(queue => queue.Branch).ToList();
                if (branches.Count == 0)
                {
                    return;
                }

                _places.UnionWith(branches);
                using var self = Process.GetCurrentProcess();
                queues.Name(Repo, Mine, self.Id, ProcessIdentity.StartOf(self));
            }
            catch (MergeQueueUnavailableException)
            {
            }
        }

        /// <summary>Records what has been kept since the log was last added to.</summary>
        public void TakeIn()
        {
            lock (_store)
            {
                var waited = State.WaitsOnAnswers;
                foreach (var move in _kept.Pending(State))
                {
                    Append(move);
                    _took = _unwritten = true;
                }

                _answered |= waited && !State.WaitsOnAnswers;
                foreach (var raise in _kept.PendingRaises(State))
                {
                    var record = State.Raise(raise.Tokens, raise.By, raise.KeptAs);
                    _resumed |= record is BudgetRaised;
                    Append(record);
                }
            }
        }

        /// <summary>Appends <paramref name="e"/> only where nothing kept is unrecorded, so that no reply made before it is passed.</summary>
        public bool AppendPastKept(TaskEvent e)
        {
            using (_kept.Gate())
            {
                if (_kept.AnyPending(State))
                {
                    return false;
                }

                Append(e);
            }

            // A declined task's plans will not be split or rewritten after all. Told outside the gate.
            if (e is GivenUp or GateDecided { Approved: false } && State.Reshapes.Count > 0)
            {
                driver.Posts.Reshaping(Repo, State.Reshapes, taskId, State.Address, State.BaseCommit, Reshape.Dropped);
            }

            return true;
        }

        /// <summary>Writes into the plan what was taken in, once no attempt is under way whose start the commit would move.</summary>
        public void WriteTakenIn()
        {
            if (_unwritten && State is not { Phase: StepPhase.InProgress, Outcome: not TaskOutcome.AwaitingGate })
            {
                _unwritten = false;
                RecordReplies();
            }
        }

        /// <summary>Lets the task go, unless something kept is unrecorded: seen and done under the gate, so that no move falls between.</summary>
        private bool LetGo()
        {
            using (_kept.Gate())
            {
                if (_kept.AnyPending(State))
                {
                    return false;
                }

                if (!_failed)
                {
                    _held?.EndDriving();
                }

                if (_held is { Released: false } && (State.GivenUp || State.Finished))
                {
                    // While the lock is held, so that the line it was made from is the log's last.
                    try
                    {
                        driver._records.For(driver._repo.RootFolder).WriteHeld(taskId);
                    }
                    catch (Exception)
                    {
                        // Whatever it was, a missing record fails no task: the next reader writes it.
                    }

                    driver._looks.SweepHeld(driver._repo.RootFolder, taskId);
                }

                _held?.Dispose();
                return true;
            }
        }

        /// <summary>
        /// For a reply to a task nobody held: drives it on where what was taken in leaves it waiting on no answer,
        /// or due back from its gate, and otherwise lets it go.
        /// </summary>
        public async Task<TaskResult> LeaveAsync(CancellationToken cancellationToken)
        {
            while (true)
            {
                if (_answered || _resumed || (_took && State.Outcome == TaskOutcome.AwaitingGate && DueBack(State.CurrentStep!) is not null))
                {
                    Repo.RemoveWorkingCopiesUnder(WorktreeRoot);
                    driver.Driving?.Invoke(taskId, Directory);
                    return await LoopAsync(cancellationToken);
                }

                RemoveEmptyWorktreeFolders();
                var result = Result();
                if (LetGo())
                {
                    return result;
                }

                TakeIn();
                WriteTakenIn();
            }
        }

        /// <summary>
        /// Records what is kept and lets go a task still held: its move was refused, or drives nothing. It is not
        /// driven on here, where a refusal would not be heard until the drive ended.
        /// </summary>
        public async ValueTask DisposeAsync()
        {
            // Here too for a drive that ended by an exception, and for a move that merged without driving on.
            await LeaveQueuesAsync();
            while (!_broken && _held is { Released: false } && !LetGo())
            {
                TakeIn();
                WriteTakenIn();
            }

            RemoveEmptyWorktreeFolders();
        }

        /// <summary>Does <paramref name="work"/>, which may take long, taking in meanwhile what is kept.</summary>
        private async Task TakingInAsync(Func<Task> work)
        {
            using var done = new CancellationTokenSource();
            var watch = WatchAsync(done.Token);
            try
            {
                await work();
            }
            finally
            {
                await done.CancelAsync();
                await watch;
            }
        }

        private async Task WatchAsync(CancellationToken done)
        {
            while (true)
            {
                try
                {
                    await Task.Delay(driver.KeptPoll, done);
                    TakeIn();
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    // Still kept: the next look, or the one before the task is let go, finds it.
                }
            }
        }

        private readonly EventStore _store = new(Path.Combine(TasksDirectory(driver._repo.RootFolder), taskId, "events.jsonl"));
        private IReadOnlyList<string>? _guarded;

        // The repository's, and for each library the task started with, those of the commit its pointer named then.
        private IReadOnlyList<string> Guarded => _guarded ??= State.Libraries.Aggregate(
            (IReadOnlyList<string>)SpecialistDrafting.Guarding(Policy.ProtectedPaths(config), SpecialistDrafting.Is(workflow)),
            (patterns, library) => Policy.ProtectedPathsWithLibrary(patterns, library.Path, ConfigAt(library), config.Registered));

        // The text of the library's configuration at the task's start, never as its checkout has it now. Null protects the whole library.
        private string? ConfigAt(TaskLibrary library) => FileAt(library, SalonConfig.RelativePath);

        private string? FileAt(TaskLibrary library, string path)
        {
            if (library.Start is not { } start)
            {
                return null;
            }

            try
            {
                return driver._sourceControl.Open(library.Folder, new Signature(SalonAuthor.Name, SalonAuthor.Email)).ReadFileAt(start, path);
            }
            catch (Exception e) when (e is GitException or SourceControlException or IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        private IReadOnlyList<SubmoduleLibrary> GivenLibraries() =>
            driver.DataFolder is { } data ? LibrarySourceControl.Given(Repo, driver._sourceControl, data)?.Libraries ?? [] : [];

        /// <summary>The libraries the task may write in: those it started with, and none for a task of a plan.</summary>
        private IReadOnlyList<TaskLibrary> WritableLibraries => Plan is null ? State.Libraries : [];

        /// <summary>
        /// The writable libraries that the step's write scope reaches inside. A step that writes nothing has the scopes
        /// of the steps that do, whose work it reads. A library of which every path is protected is none of them, so
        /// that no prompt calls it writable.
        /// </summary>
        private IEnumerable<TaskLibrary> Reached(Step step)
        {
            var scopes = step.Kind == StepKind.Author
                ? step.WriteScope
                : [.. workflow.Steps.Where(other => other.Kind == StepKind.Author).SelectMany(other => other.WriteScope)];
            // A scope that is the submodule's own path is the pointer's and no file's.
            return WritableLibraries.Where(library => scopes.Any(scope => Globs.Normalize(scope) != library.Path && Globs.Overlaps(scope, $"{library.Path}/**"))
                && !Policy.ProtectedPathsWithLibrary([], library.Path, ConfigAt(library), config.Registered).Contains($"{library.Path}/**"));
        }

        /// <summary>The <c>contextFiles</c> of each library, as they were at the task's start, under its submodule's path.</summary>
        private IEnumerable<ContextFile> LibraryContext(IEnumerable<TaskLibrary> libraries)
        {
            foreach (var library in libraries)
            {
                if (ConfigAt(library) is not { } text)
                {
                    continue;
                }

                IReadOnlyList<string> files;
                try
                {
                    files = SalonJson.ParseConfig(text, config.Registered).ContextFiles;
                }
                catch (Exception)
                {
                    // Whatever the parser refuses it for, what the library gives its agents is not known.
                    continue;
                }

                foreach (var file in files.Select(path => path.Replace('\\', '/')))
                {
                    if (FileAt(library, file) is { } content)
                    {
                        yield return new ContextFile($"{library.Path}/{file}", content);
                    }
                }
            }
        }

        /// <summary>Why the task cannot go on: it started with libraries and would now be given others. Null otherwise.</summary>
        private string? OtherLibraries()
        {
            if (State.Libraries.Count == 0)
            {
                return null;
            }

            var given = GivenLibraries();
            var started = State.Libraries.Select(library => (library.Path, library.Folder)).ToHashSet();
            return started.SetEquals(given.Select(library => (library.Path, library.Folder)))
                ? null
                : $"The task started with the libraries {Desk.Paths([.. State.Libraries.Select(library => library.Path)])}, and the repository now gives it "
                    + $"{(given.Count == 0 ? "none" : "others")}. Put back the setting sharedSubmodules in {SalonConfig.RelativePath} and the list that 'salon repos' shows, then retry the task.";
        }

        /// <summary>
        /// What landing's check says of the draft in a step's working copy: what differs there from the task's base,
        /// committed or not. A path an earlier attempt committed and this one undid is not changed, as at landing.
        /// The configuration and workflows are those committed in the main checkout.
        /// </summary>
        private string CheckDefinition(WorkingCopy worktree, string head)
        {
            string? Read(string path) =>
                Path.Combine(worktree.Folder, path) is var file && File.Exists(file) ? File.ReadAllText(file) : null;

            var changed = Repo.PathsChanged(State.BaseCommit!, head)
                .Union(Repo.ChangedPaths(worktree), StringComparer.Ordinal)
                .Where(path => Read(path) != Repo.ReadFileAt(State.BaseCommit!, path))
                .ToList();
            var refusal = SpecialistLoader.Refusal(Repo, changed, Read);
            return refusal is null ? "The draft passes the check landing applies." : $"Landing would refuse the draft. {refusal}";
        }

        /// <summary>Why a drafting task's work may not be landed as things stand now, or null; null for every other task.</summary>
        public string? DraftRefusal() =>
            SpecialistDrafting.Is(workflow) ? SpecialistLoader.Landing(Repo, State.BaseCommit!, State.Head!) : null;

        /// <summary>
        /// Why the task may not go on or land as things stand now: its libraries are not those it started with, or a
        /// delegated task's workflow, rights or changes are beyond what every bound on it allows. Null when it may.
        /// </summary>
        public string? Unauthorised() =>
            OtherLibraries() ?? (State.Specialist is { } specialist
                ? DelegatedWork.Refusal(driver.Limit, Repo, specialist, taskId, State, workflow, Guarded, Plan?.State().Document)
                : null);

        /// <summary>
        /// <see cref="WriteDecision.Outside"/> for this task, under its grant as it stands now, and with the files of a
        /// library that the task may not write in.
        /// </summary>
        private IReadOnlyList<string> Outside(Step step, IEnumerable<string> changedPaths, PlanDocumentChange? document)
        {
            var changed = changedPaths.ToList();
            var outside = WriteDecision.Outside(
                step, Guarded, changed, State.Territory, State.Specialist is not null,
                State.Specialist is { } specialist ? driver.Delegation(specialist, State.Territory, Guarded).Authority : null,
                document);
            var closed = GivenLibraries().Select(library => library.Path)
                .Union(State.Libraries.Select(library => library.Path), StringComparer.Ordinal)
                .Except(WritableLibraries.Select(library => library.Path), StringComparer.Ordinal)
                .ToList();
            return closed.Count == 0
                ? outside
                : [.. outside.Union(changed.Where(path => closed.Any(library => path.StartsWith(library + "/", StringComparison.OrdinalIgnoreCase))), StringComparer.Ordinal)];
        }

        public string Directory { get; } = Path.Combine(TasksDirectory(driver._repo.RootFolder), taskId);

        public string WorktreeRoot { get; } = WorktreeRootOf(driver._repo.RootFolder, taskId);

        public TaskState State { get; private set; } = TaskState.Initial;

        public Workflow Workflow => workflow;

        private IRepository Repo => driver._repo;

        /// <summary>The log of the plan the task is of; null for a task that has no plan.</summary>
        private PlanLog? Plan => Addresses.Parse(State.Plan) is { } plan ? new PlanLog(Repo.MainRootFolder, plan) : null;

        /// <summary>The next event is numbered above any passable line of an unknown type that the read skips.</summary>
        public void Replay()
        {
            var state = TaskState.Fold(_store.ReadAll());
            State = state with { LastSeq = Math.Max(state.LastSeq, _store.HighestSkippedSeq()) };
        }

        /// <summary>Safe to call from any thread: tool calls arrive on their own while the driver records the agent's output.</summary>
        public TaskEvent Append(TaskEvent e)
        {
            lock (_store)
            {
                // With this machine's offset, so that the record holds the date it was here, wherever it is read.
                // A kept move holds when it was made.
                var stamped = e with { Seq = State.LastSeq + 1, At = e is QuestionMove { KeptAs: not null } ? e.At : driver._time.GetLocalNow() };
                _store.Append(stamped);
                State = State.Apply(stamped);
                return stamped;
            }
        }

        /// <summary>
        /// What holds the task's next agent step: the repository's limit, or its Specialist's cap. A configuration
        /// that cannot be read just now holds nothing.
        /// </summary>
        private SpendingHold? HeldNow()
        {
            try
            {
                return driver.Limit.Held(ConfigLoader.Load(Repo.RootFolder), State.Specialist);
            }
            catch (SalonSetupException)
            {
                return null;
            }
        }

        /// <summary>
        /// How the task's plan stands against its budget. Null for a task of no plan, and where the plan's log or
        /// the weights it is counted with cannot be read just now.
        /// </summary>
        public PlanSpent? PlanSpent() => PlanSpent(out _);

        /// <param name="unweighed">It is null for the weights: the main checkout's salon.json cannot be read.</param>
        public PlanSpent? PlanSpent(out bool unweighed)
        {
            unweighed = false;
            try
            {
                if (Plan is not { } log || log.State() is not { Approved: true } state)
                {
                    return null;
                }

                var spent = driver.Limit.TryPlan(log.Plan, state);
                unweighed = spent is null;
                return spent;
            }
            catch (Exception e) when (e is System.Text.Json.JsonException or IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        public async Task<TaskResult> LoopAsync(CancellationToken cancellationToken)
        {
            try
            {
                return await DriveAsync(cancellationToken);
            }
            catch
            {
                _broken = true;
                throw;
            }
        }

        /// <summary>
        /// The pauses that hold the task, or null where none does. A pauses file that cannot be read throws, and is
        /// never taken to hold nothing.
        /// </summary>
        public PauseHolds? PausedBy() =>
            driver.Pauses?.Look(Repo, PauseSubject.Task(taskId, State.Plan, State.Specialist)) is { Held: true } holds ? holds : null;

        /// <summary>The forks that hold the task. Conversations that cannot be read throw, and are never taken to hold nothing.</summary>
        /// <param name="stalls">Whether the holds are shown to a person, who is then told why no turn is coming.</param>
        public IReadOnlyList<ForkHold> ForkedBy(bool stalls = false) => driver.Forks?.StoppingTask(taskId, State, stalls) ?? [];

        /// <summary>The queues the task has a place in, by branch.</summary>
        private readonly HashSet<string> _places = new(StringComparer.Ordinal);

        /// <summary>
        /// Takes the task's place in the queue of the branch its merge goes to, its plan's or the one the repository
        /// is on, and says whether it may merge now: it is the head, or no queue orders this merge. That is so without
        /// a data folder and, for a task not yet waiting, where the merge is held for another reason. The branch is
        /// read at every look. A wait is recorded as it begins and as the turn comes, and no place is ever taken to be
        /// the head while the queue cannot be read. A wait does not end at the head while a fork holds the task:
        /// <see cref="WaitBehindAsync"/> then stops it.
        /// </summary>
        private bool TurnToMerge()
        {
            if (driver.MergeQueues is not { } queues)
            {
                return true;
            }

            var plan = Plan;
            string? into;
            try
            {
                // A task that waits stays in its queue while there is no target, as the head's own merge leaves none for a moment.
                into = plan is not null
                    ? PlanTarget(plan) ?? State.MergeWaitsFor
                    : MergeTarget() ?? State.MergeWaitsFor ?? MergingUnderWay(queues);
            }
            catch (Exception e) when (e is GitException or SourceControlException or SalonSetupException or IOException or UnauthorizedAccessException or JsonException)
            {
                // The merge reads the same, and says why it was not made.
                return true;
            }

            if (into is null)
            {
                return true;
            }

            TryLeave(except: into);
            var head = false;
            try
            {
                bool Join() => queues.Join(Repo, into, taskId, gate: null).Head;
                // A taking in asks about the plan's branch's queue under the plan's log's lock. Joined under it too,
                // so that the branch is not moved after this task, as its head, has read its tip.
                head = plan is null ? Join() : plan.Between(Join);
                _places.Add(into);
            }
            catch (Exception e) when (e is MergeQueueUnavailableException or IOException or UnauthorizedAccessException)
            {
            }

            if (!head)
            {
                if (State.MergeWaitsFor != into)
                {
                    Append(new MergeQueued { Branch = into });
                }
            }
            else if (State.MergeWaitsSince is { } since)
            {
                // Asked after the look that found the turn: a fork put during the wait holds the merge too.
                if (ForkedBy().Count > 0)
                {
                    return false;
                }

                Append(new MergeTurnCame { WaitedMs = (long)(driver._time.GetUtcNow() - since).TotalMilliseconds });
            }

            return head;
        }

        /// <summary>
        /// Whether a mend of a plan's conflict at a gate may run: its plan's place is the head of the queue. It takes
        /// the place again where the mend had let it go. A mend for a step, with no gate reached, takes none.
        /// </summary>
        private bool PlanTurn()
        {
            if (driver.MergeQueues is not { } queues || State.Mend is null || Plan?.State() is not { Into: { } into } plan
                || Wanted(plan) is not { } gate)
            {
                return true;
            }

            return queues.AtHeadAsLogged(Repo, into, Plan, gate.Gate);
        }

        /// <summary>Whether this is the mend of a plan that holds a place, after <see cref="PlanTurn"/> let it go on.</summary>
        private bool HeadsPlan() =>
            driver.MergeQueues is not null && State.Mend is not null && Plan?.State() is { Into: not null } plan && Wanted(plan) is not null;

        private MergeGate? Wanted(PlanState plan)
        {
            try
            {
                MergeGate? gate = null;
                if (plan.Approving is { } approved)
                {
                    gate = new MergeGate(approved.Gate, true);
                }
                else if (Repo.ReadFileAt(Repo.ResolveBranch(plan.Branch!), plan.Document!) is { } text)
                {
                    // What another plan's step is waited on for is the scheduler's to ask: it started this mend.
                    var document = Plans.Read(Plan!.Plan, plan.WithAdded(text));
                    if (PlanSchedule.Reached(plan with { Conflict = null, TookInEscalation = null }, document, _ => true) is { } reached
                        && !plan.Tasks.Any(task => !task.Dropped && task.Merged is null && task.Mend is null))
                    {
                        gate = new MergeGate(reached.Letter, false);
                    }
                }

                // The scheduler gives such a plan's place up, so the mend does not take it back.
                return gate is not null && PlanScheduler.AwaitsPerson(plan, gate.Gate, TaskHeld) ? null : gate;
            }
            catch (Exception e) when (e is GitException or SourceControlException or SalonSetupException or IOException or UnauthorizedAccessException or JsonException)
            {
                return null;
            }
        }

        /// <summary>Whether a pause or a fork holds another task of this task's plan.</summary>
        private bool TaskHeld(string task) =>
            driver.Pauses?.Look(Repo, PauseSubject.Task(task, State.Plan, null)).Held == true || driver.Forks?.StoppingTask(task).Count > 0;

        /// <summary>
        /// Waits out one look's time behind the head. A pause does not end the wait; a fork's hold does, and then
        /// this is false: the task is recorded as paused for the forks alone, so that the server resumes it, or,
        /// where it has finished already, its merge as held.
        /// </summary>
        private async Task<bool> WaitBehindAsync(CancellationToken cancellationToken)
        {
            var holds = ForkedBy();
            if (holds.Count > 0)
            {
                var forks = holds.Select(hold => hold.Fork.Put.Id).ToList();
                Append(State.Finished
                    ? new MergeHeld { Into = State.MergeWaitsFor, Reason = ForkHoldWords.HeldBy(holds) }
                    : new TaskPaused { Held = forks, Forks = forks });
                return false;
            }

            await TakingInAsync(() => Task.Delay(driver.RunningPoll, cancellationToken));
            return true;
        }

        /// <summary>For a task that has finished: waits until it may merge, and says whether it may.</summary>
        /// <param name="behind">Called when it is found that there is a wait.</param>
        public async Task<bool> WaitToMergeAsync(Action behind, CancellationToken cancellationToken)
        {
            while (!TurnToMerge())
            {
                behind();
                if (!await WaitBehindAsync(cancellationToken))
                {
                    return false;
                }

                TakeIn();
                WriteTakenIn();
            }

            return true;
        }

        /// <summary>Gives up every place but that in the queue of <paramref name="except"/>. One whose queue cannot be written is kept, to be tried again.</summary>
        private void TryLeave(string? except = null)
        {
            foreach (var branch in _places.Where(branch => branch != except).ToList())
            {
                try
                {
                    driver.MergeQueues!.Leave(Repo, branch, taskId);
                    _places.Remove(branch);
                }
                catch (MergeQueueUnavailableException)
                {
                }
            }
        }

        /// <summary>Gives up every place, trying again for as long as the process lives: the next to ask drops only the places of processes that have ended.</summary>
        private async Task LeaveQueuesAsync()
        {
            for (TryLeave(); _places.Count > 0; TryLeave())
            {
                await Task.Delay(driver.RunningPoll);
            }
        }

        /// <summary>The record of what stops the task at its next safe point, pauses and forks alike; null where nothing does.</summary>
        private TaskPaused? Stopped()
        {
            var pauses = PausedBy()?.Reasons ?? [];
            var forks = ForkedBy().Select(hold => hold.Fork.Put.Id).ToList();
            return pauses.Count + forks.Count == 0 ? null : new TaskPaused { Held = [.. pauses, .. forks], Forks = forks.Count > 0 ? forks : null };
        }

        private async Task<TaskResult> DriveAsync(CancellationToken cancellationToken)
        {
            _answered = _resumed = false;
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                TakeIn();
                WriteTakenIn();
                switch (Planner.Next(State, workflow, ConfigLoader.TryWeights(driver.Limit.MainRoot)))
                {
                    // First: a held task starts nothing, and is not stopped at a budget or for anything else it would have started.
                    case RunStep when Stopped() is { } stopped:
                        Append(stopped);
                        break;
                    // Asked with the task already held, so that an archive either counts it as running or is seen here.
                    case RunStep step when step.Step.RunsOnProvider && State.Specialist is { } delegator && driver.Limit.ArchivedRefusal(delegator) is { } retired:
                        Append(new Escalated { StepId = step.Step.Id, Reason = retired, BeforeRun = true });
                        break;
                    case RunStep step when step.Step.RunsOnProvider && HeldNow() is { } held:
                        Append(new BudgetExceeded { Used = held.Spent, Budget = held.May, Until = held.Until, Specialist = held.Specialist });
                        break;
                    case RunStep step when step.Step.RunsOnProvider && PlanSpent() is { Out: true } spent:
                        Append(new BudgetExceeded { Used = spent.Used, Budget = spent.Budget, Plan = State.Plan });
                        break;
                    case RunStep step when Unauthorised() is { } barred:
                        Append(new Escalated { StepId = step.Step.Id, Reason = barred, BeforeRun = true });
                        break;
                    case RunStep step when driver._searchKey is null && Rights.SearchGrant(config, step.Step) is not null:
                        Append(new Escalated
                        {
                            StepId = step.Step.Id,
                            Reason = $"Step '{step.Step.Id}' holds the right '{Rights.Search}', and no search key is set. Set {Rights.SearchKeyVariable} and restart the server, then retry.",
                            BeforeRun = true,
                        });
                        break;
                    // A mend of an approved task's conflict is run at the head alone, so one cut off takes its place again first.
                    case RunStep when State.MendsApproved && !TurnToMerge():
                        await WaitBehindAsync(cancellationToken);
                        break;
                    case RunStep when !PlanTurn():
                        await WaitBehindAsync(cancellationToken);
                        break;
                    // The head's mend waits for no running limit: every task behind it waits for it.
                    case RunStep when !_admitted && !(State.MendsApproved && _places.Count > 0) && !HeadsPlan():
                        await TakingInAsync(() => AdmitAsync(cancellationToken));
                        break;
                    case RunStep step:
                        await TakingInAsync(() => RunStepAsync(step, cancellationToken));
                        break;
                    case OpenGate gate when SendBackForReplies(gate.Step.Id):
                        break;
                    case OpenGate gate:
                        AppendPastKept(new GateOpened { StepId = gate.Step.Id });
                        break;
                    case WaitForGate wait when SendBackForReplies(wait.StepId):
                        break;
                    case LoopBack back:
                        Append(new LoopIteration { From = back.Loop.From, BackTo = back.Loop.BackTo, Count = back.Count });
                        break;
                    case Escalate escalate:
                        // A task of no plan has nothing else that says what it was resolving.
                        var resolving = State is { Plan: null, ResolvingConflict: true, Conflict: { } met }
                            ? $" This was while resolving its conflict with {met.With} in {string.Join(", ", met.Files)}."
                            : "";
                        Append(new Escalated { StepId = escalate.StepId, Reason = escalate.Reason + resolving });
                        break;
                    case StopForBudget stop:
                        // Not past a kept raise: it is taken in and the bound looked at again.
                        AppendPastKept(new BudgetExceeded { Used = stop.Used, Budget = stop.Budget, Step = stop.Step });
                        break;
                    case Finish { Outcome: TaskOutcome.Approved } when MarksLeft() is { } marks:
                        // Not OfFinish: a retry that finds the marks still left, by asking again, is to run an author.
                        Append(new Escalated { StepId = workflow.LastOfTheWork(), Reason = marks });
                        break;
                    case Finish { Outcome: TaskOutcome.Approved } when Unauthorised() is { } barred:
                        Append(new Escalated { StepId = workflow.Steps[^1].Id, Reason = barred });
                        break;
                    // Taken here, so that a conflict is looked for at the head alone, against a target no queued task is about to move.
                    case Finish { Outcome: TaskOutcome.Approved } when !TurnToMerge():
                        await WaitBehindAsync(cancellationToken);
                        break;
                    case Finish { Outcome: TaskOutcome.Approved } when TakeInConflict():
                        break;
                    case Finish finish:
                        AppendPastKept(new TaskFinished { Outcome = finish.Outcome });
                        break;
                    default:
                        // A task that only waits keeps its sessions. All of them are removed, each time a finished
                        // one is reached here: that finishes a removal a crash cut off, and one reopened for a
                        // conflict begins fresh in any case.
                        if (State.Finished)
                        {
                            foreach (var begun in State.BegunSessions)
                            {
                                await RemoveSessionAsync(begun);
                            }
                        }

                        // Cut off between the end and the merge: the merge Settle is about to make takes its turn too.
                        if (State is { Finished: true, Outcome: TaskOutcome.Approved, OutcomeRecorded: false, Merge: null } && !TurnToMerge())
                        {
                            await WaitBehindAsync(cancellationToken);
                            break;
                        }

                        Settle();
                        if (ReopenForConflict())
                        {
                            break;
                        }

                        // Whatever the task stopped for, and before it is let go: the process that takes it up next asks anew.
                        // And before the checks of a plan's branch: the place ends with the merge, and nothing waits for them.
                        await LeaveQueuesAsync();
                        await TakingInAsync(() => CheckPlanBranchAsync(cancellationToken));
                        RemoveEmptyWorktreeFolders();
                        var result = Result();
                        driver.Probe?.Invoke(DriverPoint.BeforeLetGo, State.CurrentStep ?? "", State.CurrentAttempt);
                        if (LetGo())
                        {
                            return result;
                        }

                        break;
                }
            }
        }

        public void RemoveEmptyWorktreeFolders()
        {
            RemoveIfEmpty(WorktreeRoot);
            RemoveIfEmpty(Path.GetDirectoryName(WorktreeRoot)!);
        }

        /// <summary>
        /// Writes into the plan's document on the task's branch each first reply and withdrawal that code can move
        /// there and no earlier try did. Returns why one could not be committed; null where none failed.
        /// </summary>
        public string? RecordReplies()
        {
            // An interrupted attempt is rewound to where it began, which would drop the commit.
            if (State is { Phase: StepPhase.InProgress, Outcome: not TaskOutcome.AwaitingGate })
            {
                return null;
            }

            try
            {
                foreach (var thread in Unwritten())
                {
                    var head = State.Head!;
                    if (TaskArchive.PlanPath(Repo, State.RewrittenDocument, State.WritesPlan, State.BaseCommit!, head) is not { } document
                        || Repo.ReadFileAt(head, document) is not { } text
                        || PlanQuestions.Move(text, TaskAddress!.Value, thread) is var moved && moved == text)
                    {
                        continue;
                    }

                    RequireBranchAtHead();
                    var commit = Written(head, document, moved, RecordMessage(thread));
                    Advance(Repo, State.TaskBranch!, commit, head);
                    if (driver.Probe?.Invoke(DriverPoint.AfterRecordCommit, State.CurrentStep ?? "", State.CurrentAttempt) == true)
                    {
                        _broken = true;
                        throw new DriverInterruptedException();
                    }

                    Append(new QuestionRecorded { Question = thread.Number, Commit = commit });
                }

                return null;
            }
            catch (Exception e) when (e is GitException or SourceControlException or IOException or UnauthorizedAccessException)
            {
                return e.Message;
            }
        }

        /// <summary>Records a reply's commit that the task's branch holds and the log does not, left by a try cut off between the two.</summary>
        public void TakeUpRecord()
        {
            try
            {
                if (!Unwritten().Any() || !Repo.BranchExists(State.TaskBranch!))
                {
                    return;
                }

                var tip = Repo.ResolveBranch(State.TaskBranch!);
                if (tip != State.Head && Repo.IsSalonChildOf(tip, State.Head!)
                    && Unwritten().FirstOrDefault(thread => Repo.Carries(tip, RecordMessage(thread))) is { } written)
                {
                    Append(new QuestionRecorded { Question = written.Number, Commit = tip });
                }
            }
            catch (Exception e) when (e is GitException or SourceControlException)
            {
                // Left unrecorded: whatever needs the branch next says what is wrong with it.
            }
        }

        /// <summary>The threads whose first reply or withdrawal is not in the plan, and that salon might yet write there.</summary>
        private IEnumerable<QuestionThread> Unwritten()
        {
            if (TaskAddress is null || State.Head is null)
            {
                return [];
            }

            var left = State.NotInPlan;
            return State.Threads.Where(thread =>
                thread.Put is ChoicesOffered { ProceedsMeanwhile: true, Elevated: not null }
                && !State.Recorded.Contains(thread.Number)
                && ((QuestionMove?)thread.Replies.FirstOrDefault() ?? thread.Withdrawn) is { } first
                && left.Contains(first));
        }

        private CommitMessage RecordMessage(QuestionThread thread) =>
            TaskMessage(CommitKind.Record, $"choice {thread.Number}, option {((ChoicesOffered)thread.Put).Elevated}")
                with { Plan = Addresses.Parse(State.WritesPlan) };

        /// <summary>Refuses to go on while a question of the plan the task writes is open, or a reply is not in it.</summary>
        public void RequireRepliesInPlan()
        {
            if (RecordReplies() is { } failure)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Not approved: a reply could not be committed to the plan. {failure}");
            }

            if (State.OpenForPlan is { Count: > 0 } open)
            {
                throw new SalonSetupException(SetupError.NothingToActOn,
                    $"Not approved: {(open.Count == 1 ? "question" : "questions")} {string.Join(", ", open)} {(open.Count == 1 ? "is" : "are")} unanswered. Answer with: salon answer {taskId} <question> <text>, or --option <letter> for a choice, or --withdraw.");
            }

            if (State.NotInPlan is [var first, ..])
            {
                throw new SalonSetupException(SetupError.NothingToActOn,
                    $"Not approved: question {first.Question} has a reply that is not in the plan. To send the work back now: salon decide {taskId} revise --reason \"...\"");
            }
        }

        /// <summary>
        /// The send-back that is due at <paramref name="gate"/>: a reply is not in the plan, salon cannot write it
        /// there, and no choice the plan was written on is still open. Null where none is due.
        /// </summary>
        public GateSentBack? DueBack(string gate)
        {
            if (RecordReplies() is not null
                || State.NotInPlan is not { Count: > 0 } left
                || State.Threads.Any(t => t.Open && t.Put is ChoicesOffered { ProceedsMeanwhile: true }))
            {
                return null;
            }

            var asked = State.Questions.Where(q => left.Any(move => move.Question == q.Seq)).Select(q => q.StepId).ToHashSet();
            if (workflow.Steps.Take(workflow.IndexOf(gate)).FirstOrDefault(s => s.Kind == StepKind.Author && asked.Contains(s.Id)) is not { } back)
            {
                return null;
            }

            try
            {
                RequireBranchAtHead();
            }
            catch (Exception e) when (e is GitException or SourceControlException)
            {
                return null;
            }

            return new GateSentBack { StepId = gate, BackTo = back.Id, Note = Questions.SendBackNote(State, left), By = left[^1].By, ForReplies = true };
        }

        private bool SendBackForReplies(string gate)
        {
            if (DueBack(gate) is not { } back)
            {
                return false;
            }

            Append(back);
            return true;
        }

        private bool _admitted;

        /// <summary>
        /// Waits until fewer of the repository's tasks are running than may at once, the task that has waited
        /// longest going first. A configuration that cannot be read just now keeps the number the task began with.
        /// </summary>
        private async Task AdmitAsync(CancellationToken cancellationToken)
        {
            var running = driver._running.For(Repo.RootFolder);
            while (true)
            {
                // Left unadmitted, so that the loop records the pause and lets go.
                if (Stopped() is not null)
                {
                    return;
                }

                var limit = config.RunningOrDefault;
                try
                {
                    limit = ConfigLoader.Load(Repo.RootFolder).RunningOrDefault;
                }
                catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException)
                {
                }

                try
                {
                    _admitted = Ask(running, limit);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException or SourceControlException or GitException)
                {
                    // The count could not be had. The task goes on: one too many running is less harm than a task nothing drives.
                    _admitted = true;
                }

                if (_admitted)
                {
                    return;
                }

                await Task.Delay(driver.RunningPoll, cancellationToken);
            }
        }

        private bool Ask(RunningTasks running, int limit) =>
            running.Locked(() =>
                {
                    var others = running.Others(taskId);
                    if (!RunningTasks.MayRun(others, taskId, State.QueuedSince, limit))
                    {
                        if (State.QueuedSince is null)
                        {
                            Append(new StartQueued { Running = others.Running, Limit = limit });
                        }

                        return false;
                    }

                    if (State.QueuedSince is { } since)
                    {
                        Append(new StartAdmitted { WaitedMs = (long)(driver._time.GetUtcNow() - since).TotalMilliseconds });
                    }

                    return true;
                });

        public TaskResult Result() => new(taskId, State.Outcome, Directory, State.TaskBranch!)
        {
            SummaryCommit = _store.ReadAll().OfType<SummaryRecorded>().LastOrDefault()?.Commit,
            Merge = State.Merge,
            // After the merge's record only: those of the task's start are not the merge's.
            LibraryBranchesLeft = [.. _store.ReadAll().SkipWhile(e => e is not Merged).OfType<LibraryBranchLeft>().Select(left => left.Reason)],
            Declined = State.GivenUp,
            Paused = State.Outcome == TaskOutcome.Paused ? _store.ReadAll().OfType<TaskPaused>().LastOrDefault() : null,
            StepStop = State.StepStop,
            Unchecked = _unchecked,
            SkippedChecks = [.. State.SkippedChecks],
            CatalogueUncommitted = State.CatalogueUncommitted,
            Fault = State is { Outcome: TaskOutcome.Escalated, Faulted: true, CurrentStep: { } step } ? State.Results.GetValueOrDefault(step) : null,
        };

        /// <summary>
        /// Merges what was approved into the branch the repository is on, and records that or why it was not
        /// begun. A merge that would conflict is not begun, nor one into a checkout with a merge or rebase of
        /// its own under way, and git begins none that would overwrite uncommitted changes.
        /// </summary>
        public void MergeBack()
        {
            if (Plan is { } plan)
            {
                MergeIntoPlan(plan);
                return;
            }

            var into = Repo.CheckedOutBranch();
            try
            {
                if (_store.ReadAll().OfType<SquashMade>().LastOrDefault(made => Repo.IsAncestor(made.Commit, Repo.Head())) is { } landed)
                {
                    RecordMergedOfNoPlan(new Merged { Into = landed.Into, Commit = landed.Commit, Squashed = true });
                    return;
                }

                var tip = Repo.ResolveBranch(State.TaskBranch!);
                if (into is null)
                {
                    Append(new MergeHeld { Reason = "The repository is on no branch." });
                }
                else if (tip != State.Head)
                {
                    Append(new MergeHeld { Into = into, Reason = $"Branch {State.TaskBranch} was moved after the task ended: it is at {tip[..12]}, and what was approved is {State.Head![..12]}." });
                }
                else if (Repo.IsAncestor(tip, Repo.Head()))
                {
                    RecordMergedByHand(into);
                }
                else if (Repo.UnderWay() is { } already)
                {
                    Append(new MergeHeld { Into = into, Reason = $"The repository has {already} under way." });
                }
                else if ((DraftRefusal() ?? Unauthorised()) is { } refused)
                {
                    Append(new MergeHeld { Into = into, Reason = refused });
                }
                else if (Repo.Conflicts(Repo.Head(), tip) is not { } conflicts)
                {
                    Append(new MergeHeld { Into = into, Reason = "git could not say whether the merge would be clean. It needs git 2.38 or later, and a history shared with the branch." });
                }
                else if (conflicts.Count > 0)
                {
                    Append(new MergeHeld { Into = into, Reason = $"Conflicts with {into} in {string.Join(", ", conflicts)}." });
                }
                else if (ConfigLoader.Load(Repo.RootFolder).SquashesLandings)
                {
                    Squash(into, tip);
                }
                else
                {
                    MergeAsItStands(into, tip);
                }
            }
            catch (Exception e) when (e is GitException or SourceControlException or SalonSetupException or CatalogueException or IOException or UnauthorizedAccessException)
            {
                Append(new MergeHeld { Into = into, Reason = e.Message });
            }
        }

        /// <summary>
        /// The record of the follow-up the task left; null where it left none. Its address is committed on the branch
        /// that is checked out, so a head that the record is to go on top of is read after this.
        /// </summary>
        private FollowUpRecord? FollowUpToRecord()
        {
            if (State.FollowUp is not { } left || TaskAddress is not { } task)
            {
                return null;
            }

            var catalogue = driver._catalogues.For(Repo.MainRootFolder, task.Prefix);
            return new FollowUpRecord
            {
                // Claimed, so that a merge tried again writes the same record and no second one.
                Address = FollowUpRecords.Mint(catalogue, Repo, $"{taskId}/{Addresses.FollowUp}"),
                Title = left.Title,
                Follows = task,
                Commits = [State.Head!],
                Days = left.Days,
                Try = left.Try,
                Judge = left.Judge,
            };
        }

        private string WithRecord(string commit, FollowUpRecord record) =>
            Written(commit, FollowUpRecord.PathOf(record.Address), record.Write(), TaskMessage(CommitKind.Tick, $"{record.Address} left"));

        /// <summary>Work that is on the branch already has no commit left to hold its record, which is then a commit of its own.</summary>
        private void RecordMergedByHand(string into)
        {
            if (State.FollowUp is not null)
            {
                if (Repo.UnderWay() is { } already)
                {
                    Append(new MergeHeld { Into = into, Reason = $"The repository has {already} under way." });
                    return;
                }

                var record = FollowUpToRecord();
                var head = Repo.Head();
                // The record is there where salon merged the work and was cut off before saying so.
                if (record is not null && Repo.ReadFileAt(head, FollowUpRecord.PathOf(record.Address)) is null
                    && Repo.FastForward(WithRecord(head, record)) is { } said)
                {
                    HoldNotMerged(into, said);
                    return;
                }
            }

            RecordMergedOfNoPlan(new Merged { Into = into, Commit = Repo.Head() });
        }

        /// <summary>The merge of a repository that lands with merge commits. The branch moves once, to the work and its record together.</summary>
        private void MergeAsItStands(string into, string tip)
        {
            var message = TaskMessage(CommitKind.Merge, $"into {into}");
            var said = FollowUpToRecord() is not { } record ? Repo.Merge(tip, message)
                : Repo.MergeCommits(Repo.Head(), tip, message) is not { } merged ? "the two could not be merged."
                : Repo.FastForward(WithRecord(merged, record));
            if (said is not null)
            {
                HoldNotMerged(into, said);
                return;
            }

            RecordMergedOfNoPlan(new Merged { Into = into, Commit = Repo.Head() });
        }

        /// <summary>A plan's own task is merged by <see cref="MergeIntoPlan"/>, and the board is not told of it.</summary>
        private void RecordMergedOfNoPlan(Merged merged)
        {
            Append(merged);
            LibraryBranches.OfTask(Repo, merged.Into, e => Append(e));
            if (State.BaseCommit is { } began)
            {
                StrandedWaits.Landed(Repo, driver._time, driver.Posts, began, merged.Commit);
            }

            if (State.Reshapes.Count > 0)
            {
                driver.Posts.Reshaping(Repo, State.Reshapes, taskId, State.Address, State.BaseCommit, Reshape.Landed);
            }
            else
            {
                driver.Posts.TaskMerged(Repo, taskId, State.Address, State.Name ?? State.Description);
            }
        }

        /// <summary>
        /// Lands the work at <paramref name="tip"/> as one commit on <paramref name="into"/>, whose files are those
        /// merging it would give. Where they are the branch's own already, records it as merged with no commit.
        /// </summary>
        private void Squash(string into, string tip)
        {
            var record = FollowUpToRecord();
            var head = Repo.Head();
            if (Repo.MergeCommits(head, tip, TaskMessage(CommitKind.Merge, $"into {into}")) is not { } files)
            {
                HoldNotMerged(into, "the two could not be merged.");
                return;
            }

            // With its record, work with no change of its own still gives a commit: one that holds the record alone.
            if (record is not null)
            {
                files = WithRecord(files, record);
            }

            if (Repo.PathsChanged(head, files).Count == 0)
            {
                RecordMergedOfNoPlan(new Merged { Into = into, Commit = head, Squashed = true });
                return;
            }

            var commit = Repo.CommitAs(files, [head], TaskMessage(CommitKind.Change, TitleText()));
            Append(new SquashMade { Into = into, Commit = commit });
            if (Repo.FastForward(commit) is { } said)
            {
                HoldNotMerged(into, said);
            }
            else
            {
                RecordMergedOfNoPlan(new Merged { Into = into, Commit = commit, Squashed = true });
            }
        }

        private void HoldNotMerged(string into, string said) =>
            Append(new MergeHeld { Into = into, Reason = $"git would not merge it: {(said.Length > 400 ? $"{said[..400]}…" : said).ReplaceLineEndings(" ")}" });

        /// <summary>How often a task sets out to resolve its own conflict, over its whole life.</summary>
        private const int ConflictsResolved = 2;

        /// <summary>
        /// The branch to queue for where the checkout is in the middle of a merge and that branch's queue is held,
        /// as the head's own merge leaves it for a moment; null otherwise.
        /// </summary>
        private string? MergingUnderWay(IMergeQueues queues)
        {
            if (Repo.UnderWay() is null || Repo.CheckedOutBranch() is not { } into || into == State.TaskBranch || (DraftRefusal() ?? Unauthorised()) is not null)
            {
                return null;
            }

            try
            {
                return queues.Read(Repo).Any(queue => queue.Branch == into && queue.Places.Count > 0) ? into : null;
            }
            catch (MergeQueueUnavailableException)
            {
                return into;
            }
        }

        /// <summary>
        /// The plan's branch, where the task would be merged into it as things stand; null where the merge would be
        /// held for another reason than a conflict, or is made already.
        /// </summary>
        private string? PlanTarget(PlanLog log)
        {
            var plan = log.State();
            return plan is { Approved: true, Declined: null, Rejected: null, Branch: { } branch }
                && plan.Tasks.LastOrDefault(t => t.TaskId == taskId) is { Dropped: false, Merged: null }
                && Repo.CheckedOutBranch() != branch && Unauthorised() is null
                    ? branch
                    : null;
        }

        /// <summary>
        /// The branch the repository is on, where a task of no plan would be merged into it as things stand; null
        /// where the merge would be held for another reason than a conflict.
        /// </summary>
        private string? MergeTarget() =>
            Repo.CheckedOutBranch() is { } into && into != State.TaskBranch && Repo.UnderWay() is null && (DraftRefusal() ?? Unauthorised()) is null
                ? into
                : null;

        /// <summary>
        /// Opens again a finished task of no plan whose held merge would conflict, so that the conflict is resolved.
        /// False, with nothing recorded, for any other.
        /// </summary>
        public bool ReopenForConflict()
        {
            if (State is not { Finished: true, Outcome: TaskOutcome.Approved, GivenUp: false, Plan: null, Merge.Done: false })
            {
                return false;
            }

            try
            {
                // A branch moved since the approval holds work that was not approved, which the merge refuses.
                if (MergeTarget() is not { } into || Repo.ResolveBranch(State.TaskBranch!) != State.Head
                    || Repo.Conflicts(State.Head!, Repo.ResolveBranch(into)) is not { Count: > 0 })
                {
                    return false;
                }
            }
            catch (Exception e) when (e is GitException or SourceControlException or SalonSetupException or IOException or UnauthorizedAccessException)
            {
                // The merge stays held, with why.
                return false;
            }

            Append(new MergeReopened());
            return true;
        }

        /// <summary>
        /// Where the work of a task about to end approved conflicts with the branch it is to be merged into, its
        /// plan's or the one the repository is on: merges that branch into the task's with the marks left and has an
        /// author run again, or escalates the task saying why it cannot. A conflict in the plan's document alone
        /// salon merges by itself, where it can write the document. False where there is no conflict, and the task
        /// may end.
        /// </summary>
        private bool TakeInConflict()
        {
            string? branch;
            string? document = null;
            var ofPlan = false;
            try
            {
                if (Plan is { } log)
                {
                    var plan = log.State();
                    (ofPlan, branch, document) = (true, plan.Branch, plan.Document);
                }
                else
                {
                    branch = MergeTarget();
                }
            }
            catch (Exception e) when (e is GitException or SourceControlException or SalonSetupException or IOException or UnauthorizedAccessException or JsonException)
            {
                // The merge reads the same, and says why it was not made.
                return false;
            }

            if (branch is null)
            {
                return false;
            }

            var step = workflow.Steps[^1].Id;
            bool Escalates(string reason)
            {
                Append(new Escalated { StepId = step, Reason = reason, OfFinish = true });
                return true;
            }

            try
            {
                var head = State.Head!;
                var tip = Repo.ResolveBranch(State.TaskBranch!);
                if (tip != head)
                {
                    if (TakeUpTickMerge(tip, branch, document))
                    {
                        return true;
                    }

                    // Cut off between moving the branch and saying so. A branch moved by anyone else is the merge's to refuse.
                    if (ConflictMergeAt(tip, head, branch) is not { } begun || ConflictsOfMade(head, begun) is not { Count: > 0 } found || AuthorToResolve() is not { } again)
                    {
                        return false;
                    }

                    Append(Begun(again.Id, branch, begun, tip, found, document));
                    return true;
                }

                var at = Repo.ResolveBranch(branch);
                if (Repo.Conflicts(head, at) is not { } conflicts)
                {
                    // Of no plan, the merge is held and says so, as it did before the task could resolve anything.
                    return ofPlan && Escalates($"git could not say whether its work conflicts with {branch}. It needs git 2.38 or later, and a history shared with the branch.");
                }

                if (conflicts.Count == 0)
                {
                    return false;
                }

                // Ahead of the limit and the author, neither of which this needs.
                if (MergeTicks(branch, document, head, at, conflicts))
                {
                    return true;
                }

                bool Unresolved(string why) => Escalates(
                    $"Its work conflicts with {branch} in {string.Join(", ", conflicts)}. {why} It may be merged by hand: merge {branch} into {State.TaskBranch} in one merge commit, record that with 'salon update {State.Address ?? taskId}', then retry the task. {AfterHandMerge()}");

                // No author can merge a library's commits, and a conflicted pointer shows no marks.
                if (PlanBranches.PointersAmong(Repo, head, at, conflicts) is { Count: > 0 } pointers)
                {
                    return Unresolved(PointerConflict.Told(pointers, State.TaskBranch!, branch));
                }

                if (State.ConflictsBegun >= ConflictsResolved)
                {
                    return Unresolved("It has set out to resolve its own conflict twice already, and does not a third time.");
                }

                if (AuthorToResolve() is not { } author)
                {
                    return Unresolved("The last step of its work has no loop to an author, so no step can resolve them.");
                }

                var theirs = conflicts.Where(path => path != document).ToList();
                if (Outside(author, theirs, document: null) is { Count: > 0 } barred)
                {
                    return Unresolved($"Its author may not write {string.Join(", ", barred)}.");
                }

                string? rewritten = null;
                if (document is not null && (conflicts.Contains(document) || NumberedTwice(document, head, at)))
                {
                    var (text, why) = DocumentAgain(document, head, at);
                    if (text is null)
                    {
                        return Unresolved($"The plan's document cannot be written as the branch has it with the task's ticks and splits made again: {why}");
                    }

                    rewritten = text;
                }

                if (MergeIn(branch, head, at, document, rewritten) is not { } merged)
                {
                    return Unresolved("git could not say how to merge them with the marks left.");
                }

                if (driver.Probe?.Invoke(DriverPoint.AfterConflictBranch, author.Id, State.ConflictsBegun + 1) == true)
                {
                    throw new DriverInterruptedException();
                }

                Append(Begun(author.Id, branch, at, merged, conflicts, document));
                return true;
            }
            catch (UnresolvedLibrariesException)
            {
                // The merge is refused all the same where it is made, and holds the task with why.
                return false;
            }
            catch (Exception e) when (e is GitException or SourceControlException or IOException or UnauthorizedAccessException)
            {
                return Escalates($"git could not say whether its work conflicts with {branch}, or merge it: {e.Message}");
            }
        }

        /// <summary>
        /// Merges <paramref name="at"/>, where <paramref name="branch"/> is, into the task's branch with the marks
        /// left where there are any, writes the plan's document as <paramref name="rewritten"/> where that is given,
        /// and moves the task's branch to it. Null, with nothing moved, where git could not say how to merge.
        /// </summary>
        private string? MergeIn(string branch, string head, string at, string? document, string? rewritten)
        {
            if ((Repo.MergeMarked(head, at, ConflictMessage(branch)) ?? Repo.MergeCommits(head, at, ConflictMessage(branch))) is not { } merged)
            {
                return null;
            }

            if (rewritten is not null && rewritten != Repo.ReadFileAt(merged, document!))
            {
                merged = Written(merged, document!, rewritten, ConflictMessage(branch));
            }

            Advance(Repo, State.TaskBranch!, merged, head);
            return merged;
        }

        /// <summary>
        /// Where the plan's document is all there is to merge by hand and salon can write it with what both sides
        /// ticked and split, makes the merge and records it: no step has anything to do in it. False, with nothing
        /// done, otherwise.
        /// </summary>
        private bool MergeTicks(string branch, string? document, string head, string at, IReadOnlyList<string> conflicts)
        {
            if (document is null || !DocumentAlone(document, head, at, conflicts)
                || DocumentAgain(document, head, at).Text is not { } text
                || MergeIn(branch, head, at, document, text) is not { } merged)
            {
                return false;
            }

            if (driver.Probe?.Invoke(DriverPoint.AfterConflictBranch, State.CurrentStep ?? "", State.CurrentAttempt) == true)
            {
                throw new DriverInterruptedException();
            }

            Append(new BroughtUpToDate { With = branch, Base = at, Head = merged });
            return true;
        }

        /// <summary>
        /// Records the merge <see cref="MergeTicks"/> left on the task's branch at <paramref name="tip"/>, where a run
        /// was cut off before saying so. False where the tip is not such a merge.
        /// </summary>
        private bool TakeUpTickMerge(string tip, string branch, string? document)
        {
            if (tip == State.Head || document is null || ConflictMergeAt(tip, State.Head!, branch) is not { } at
                || ConflictsOfMade(State.Head!, at) is not { } conflicts || !DocumentAlone(document, State.Head!, at, conflicts))
            {
                return false;
            }

            Append(new BroughtUpToDate { With = branch, Base = at, Head = tip });
            return true;
        }

        /// <summary>Whether the merge is salon's: the document alone conflicts, or none does and it would number a part twice.</summary>
        private bool DocumentAlone(string document, string head, string at, IReadOnlyList<string> conflicts) =>
            conflicts is [var only] ? only == document : conflicts.Count == 0 && NumberedTwice(document, head, at);

        private bool NumberedTwice(string document, string head, string at) =>
            Addresses.Parse(State.Plan) is { } plan
            && Repo.ReadFileAt(State.BaseCommit!, document) is { } before
            && Repo.ReadFileAt(head, document) is { } after
            && Repo.ReadFileAt(at, document) is { } theirs
            && TaskPlanChanges.NumberedTwice(plan, before, after, theirs);

        /// <summary>
        /// Refuses a send from a draft where the log already holds the draft's id, or where the gate or escalation that waits is not
        /// the one the draft was written for. Run inside the move that appends, which holds the task, so no record comes between.
        /// </summary>
        public void RequireDraftSubject(DraftActs.Send? draft, bool escalation)
        {
            if (draft is null)
            {
                return;
            }

            var events = _store.ReadAll();
            if (events.OfType<GateSentBack>().Any(e => e.Draft == draft.Id) || events.OfType<Retried>().Any(e => e.Draft == draft.Id))
            {
                throw new SalonSetupException(SetupError.NothingToActOn, DraftActs.AlreadySent);
            }

            var now = escalation
                ? events.OfType<Escalated>().LastOrDefault() is { } escalated ? DraftActs.EscalationSubject(escalated.Seq) : null
                : State.CurrentStep is { } gate && events.OfType<GateOpened>().LastOrDefault(g => g.StepId == gate) is { } opened ? DraftActs.GateSubject(gate, opened.Seq) : null;
            if (now != draft.Subject)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, escalation
                    ? "The task escalated again since the draft was written, so it is not sent."
                    : "The task's gate was opened again since the draft was written, so it is not sent.");
            }
        }

        /// <summary>
        /// Refuses a decision that names the gate it was made on where no gate waits or another record opened the one that does.
        /// Run while the task is held and before anything is recorded.
        /// </summary>
        public void RequireShownGate(long? shown)
        {
            if (shown is not { } record)
            {
                return;
            }

            if (State is not { Outcome: TaskOutcome.AwaitingGate, CurrentStep: { } gate }
                || _store.ReadAll().OfType<GateOpened>().LastOrDefault(g => g.StepId == gate)?.Seq != record)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, SalonSetupException.WorkChanged);
            }
        }

        /// <summary>
        /// The retry of an escalated task. A finish that escalated found nothing wrong with the work, so with no note
        /// the finish alone is tried again; or, the task brought up to date since, the steps that have not seen what
        /// it was brought up to, short of any author.
        /// </summary>
        public Retried Retry(string failed, string note, string by)
        {
            if (State.StoppedBeforeRun)
            {
                return new() { StepId = failed, From = failed, Note = note, By = by, BeforeRun = true };
            }

            // The work had passed: the finish escalated, or marks or a Specialist's grant refused it there.
            var passed = State.Phase == StepPhase.Succeeded;

            // A branch moved with nothing recording it holds work no step has seen, which a step run again from
            // the log's head would pass over on the way to an approved end.
            if (passed)
            {
                try
                {
                    RequireBranchAtHead();
                }
                catch (GitException e)
                {
                    var records = WaitsOverMarks().Count > 0 ? "a fix or a merge" : "a merge";
                    throw new GitException($"{e.Message} 'salon update {State.Address ?? taskId}' records {records} made by hand.");
                }
            }

            // What was taken into passed work since, a merge by hand too, no check has seen. It is retried as a finish
            // is, unless marks are still left.
            var asFinish = State.FinishEscalated || passed && State.BroughtUpSinceEscalated && MarksLeft() is null;
            if (note.Length == 0 && asFinish)
            {
                if (!State.BroughtUpSinceEscalated)
                {
                    return new() { StepId = failed, From = failed, By = by, FinishOnly = true };
                }

                if (FirstAfterAuthors() is { } first)
                {
                    return new() { StepId = first, From = failed, By = by };
                }
            }

            var back = State.RetryStep(workflow, failed, note.Length > 0, asFinish, marksLeft: MarksLeft() is not null);
            return new() { StepId = back, From = failed, Note = note, By = by };
        }

        /// <summary>
        /// Where the steps run again from after the last author: its first check, or where it has none the step next
        /// after that author. Null where the workflow ends with an author.
        /// </summary>
        private string? FirstAfterAuthors()
        {
            var after = workflow.Steps.Reverse().TakeWhile(s => s.Kind != StepKind.Author).Reverse().ToList();
            return (after.FirstOrDefault(s => s.Kind == StepKind.Check) ?? after.FirstOrDefault())?.Id;
        }

        /// <summary>What a retry does of a task whose conflict was merged by hand and recorded, in words.</summary>
        private string AfterHandMerge()
        {
            var back = State.RetryStep(workflow, workflow.LastOfTheWork(), noted: true, ofFinish: true, marksLeft: false);
            var noted = workflow.FindStep(back) is { Kind: StepKind.Author } ? "goes back to the author" : $"runs {back} again";
            return FirstAfterAuthors() is { } first
                ? $"A retry with no note then runs {first} and any step after it, and no author; a retry with a note {noted}."
                : $"A retry then {noted}.";
        }

        /// <summary>The author the loop from the last step of the work goes back to; null where there is none.</summary>
        private Step? AuthorToResolve() =>
            workflow.Loops.FirstOrDefault(l => l.From == workflow.LastOfTheWork()) is { } loop
                ? workflow.Steps.FirstOrDefault(s => s.Id == loop.BackTo && s.Kind == StepKind.Author)
                : null;

        private static ConflictBegun Begun(string author, string branch, string at, string head, IReadOnlyList<string> files, string? document) =>
            new() { StepId = author, With = branch, Base = at, Head = head, Files = files, Marked = [.. files.Where(path => path != document)] };

        /// <summary>
        /// The message of the merge of <paramref name="branch"/> for a conflict of this task's, and of the commit that
        /// writes the plan's document on it: their parents tell the two apart.
        /// </summary>
        private CommitMessage ConflictMessage(string branch) =>
            TaskMessage(CommitKind.BeginMerge, $"of {branch}") with { Plan = TaskAddress is null ? Addresses.Parse(State.Plan) : null };

        /// <summary>
        /// The commit that was merged into <paramref name="head"/> where <paramref name="tip"/> is salon's merge for
        /// a conflict of this task's, with or without the plan's document written on it; null where it is not.
        /// </summary>
        private string? ConflictMergeAt(string tip, string head, string branch)
        {
            var message = ConflictMessage(branch);
            var (top, merge) = (tip, Repo.Describe(tip));
            if (merge.Parents.Count == 1 && Repo.Carries(tip, message))
            {
                top = merge.Parents[0];
                merge = Repo.Describe(top);
            }

            return merge.Parents.Count == 2 && merge.Parents[0] == head && Repo.Carries(top, message) ? merge.Parents[1] : null;
        }

        /// <summary>The plan's document as the plan's branch has it, with the task's ticks and splits made again; or why there is none.</summary>
        private (string? Text, string? Why) DocumentAgain(string document, string head, string at)
        {
            if (Addresses.Parse(State.Plan) is not { } plan
                || Repo.ReadFileAt(State.BaseCommit!, document) is not { } before
                || Repo.ReadFileAt(head, document) is not { } after
                || Repo.ReadFileAt(at, document) is not { } theirs)
            {
                return (null, "it is not there on every side.");
            }

            var letters = State.PlanSteps.Select(Addresses.ParseStep).Where(s => s?.Plan == plan).Select(s => s!.Value.Letter).ToList();
            return TaskPlanChanges.Redo(plan, before, after, theirs, letters, Addresses.Parse(State.Address));
        }

        /// <summary>
        /// Which files salon began a merge in still hold a mark of it, in words, or that they could not be read; null
        /// when none does, or where salon began none for the task.
        /// </summary>
        private string? MarksLeft()
        {
            if (State.Mend is null && State.ConflictMarked.Count == 0)
            {
                return null;
            }

            try
            {
                var left = Marked(State.Head!, MergedByMark());
                return left.Count > 0 ? $"The marks of the merge are still in {string.Join(", ", left)}." : null;
            }
            catch (Exception e) when (e is GitException or SourceControlException or IOException or JsonException)
            {
                return $"The files of the merge could not be read for its marks: {e.Message}";
            }
        }

        /// <summary>The files of the merges salon began for the task with marks left.</summary>
        private IEnumerable<string> MergedByMark() =>
            (State.Mend is null ? [] : Plan?.State().Tasks.LastOrDefault(t => t.TaskId == taskId)?.Marked ?? [])
                .Union(State.ConflictMarked, StringComparer.Ordinal);

        /// <summary>
        /// The files that still hold marks, where the escalated task waits because of them: its work had passed, and the
        /// finish was refused for the marks. Empty where it waits for anything else.
        /// </summary>
        private List<string> WaitsOverMarks() =>
            State is { Phase: StepPhase.Succeeded, FinishEscalated: false } ? Marked(State.Head!, MergedByMark()) : [];

        /// <summary>Which of the files hold a mark of a merge in the commit; one that is not there holds none.</summary>
        private List<string> Marked(string commit, IEnumerable<string> paths) =>
            [.. paths.Where(path => Repo.ReadFileAt(commit, path) is { } text
                && text.Split('\n').Any(line => line.StartsWith("<<<<<<< ", StringComparison.Ordinal) || line.StartsWith(">>>>>>> ", StringComparison.Ordinal)))];

        /// <summary>
        /// Merges the task's work into its plan's branch, ticks its steps in the plan's document there, and moves
        /// the branch once to hold both, as no other write to the plan can come between. Nothing is checked out.
        /// A conflict in that document alone is first merged into the task's branch (<see cref="MergeTicks"/>).
        /// </summary>
        private void MergeIntoPlan(PlanLog log)
        {
            string? into = null;
            string? commit = null;
            string? held = null;
            try
            {
                // The mend's merge carries an approval with it, which a branch moved by hand under the mend ends first.
                log.Append(driver._time, plan => plan.Mending is { Merged: null } mend && mend.TaskId == taskId
                    ? PlanBranches.MovedUnderMend(Repo, plan, State.Head)
                    : null);
                log.AppendAfterLanding(Repo, driver._time, driver.Posts, driver._looks, plan =>
                {
                    into = plan.Branch;
                    if (plan is not { Approved: true, Branch: { } branch, Document: { } document })
                    {
                        held = $"Plan {State.Plan} is not approved.";
                        return null;
                    }

                    if (plan.Declined is not null)
                    {
                        held = $"Plan {State.Plan} was declined.";
                        return null;
                    }

                    if (plan.Rejected is not null)
                    {
                        held = $"The landing of plan {State.Plan} was reverted, and nothing is merged into its branch while that stands.";
                        return null;
                    }

                    // Cut off between the plan's log and the task's: the merge is made and recorded there.
                    var mine = plan.Tasks.LastOrDefault(t => t.TaskId == taskId);
                    if (mine?.Merged is { } already)
                    {
                        commit = already;
                        return null;
                    }

                    if (mine is not { Dropped: false })
                    {
                        held = $"Plan {State.Plan} no longer has this task for its steps.";
                        return null;
                    }

                    var tip = Repo.ResolveBranch(State.TaskBranch!);
                    var at = Repo.ResolveBranch(branch);
                    TakeUpTickMerge(tip, branch, document);
                    var head = State.Head!;

                    // In the branch already when a merge was cut off before it was recorded.
                    var within = Repo.IsAncestor(tip, at);
                    var conflicts = within ? [] : Repo.Conflicts(at, tip);
                    if (tip == head && !within && conflicts is not null && Repo.CheckedOutBranch() != branch && MergeTicks(branch, document, head, at, conflicts))
                    {
                        (tip, head, conflicts) = (State.Head!, State.Head!, []);
                    }

                    if (tip != head)
                    {
                        held = $"Branch {State.TaskBranch} was moved after the task ended: it is at {tip[..Math.Min(12, tip.Length)]}, and what was reviewed is {head[..Math.Min(12, head.Length)]}.";
                    }
                    else if (Repo.CheckedOutBranch() == branch)
                    {
                        held = $"Branch {branch} is checked out, and salon moves a plan's branch only where no checkout holds it. Switch to another branch.";
                    }
                    else if (!within && Unauthorised() is { } barred)
                    {
                        held = barred;
                    }
                    else if (conflicts is null)
                    {
                        held = "git could not say whether the merge would be clean. It needs git 2.38 or later, and a history shared with the branch.";
                    }
                    else if (conflicts.Count > 0)
                    {
                        held = $"Conflicts with {branch} in {string.Join(", ", conflicts)}.";
                    }
                    else if (!within && NumberedTwice(document, head, at))
                    {
                        held = $"Merged with {branch}, {document} would give one number to two parts, and salon cannot write it again: {DocumentAgain(document, head, at).Why}";
                    }
                    else if ((within ? at : Repo.MergeCommits(at, tip, TaskMessage(CommitKind.Merge, $"into {branch}"))) is not { } merged)
                    {
                        held = $"The task's work could not be merged into {branch}.";
                    }
                    else if (Repo.ReadFileAt(merged, document) is not { } text)
                    {
                        held = $"The plan's document, {document}, is not on {branch} with the task's work merged.";
                    }
                    else
                    {
                        var address = Addresses.Parse(State.Plan)!.Value;
                        var letters = State.PlanSteps.Select(s => Addresses.ParseStep(s)!.Value.Letter).ToList();
                        var ticked = Addresses.Parse(State.Address) is { } task ? Plans.TickBy(address, text, letters, task) : Plans.Tick(address, text, letters);
                        commit = Ticked(merged, document, text, ticked);
                        if (commit != at)
                        {
                            Advance(Repo, branch, commit, at);
                        }

                        // Read from the task's own work, so that a merge found made already says the same. Where salon
                        // wrote the document again, the base and head are those of that merge, with its numbers.
                        var parts = Repo.ReadFileAt(head, document) is { } done ? TaskPlanChanges.Split(address, Repo.ReadFileAt(State.BaseCommit!, document), done) : [];
                        return new TaskMerged { TaskId = taskId, Commit = commit, Parts = parts.Count == 0 ? null : parts };
                    }

                    return null;
                }, why => (into, held) = (log.State().Branch, why));
            }
            catch (Exception e) when (e is GitException or SourceControlException or IOException or UnauthorizedAccessException or JsonException)
            {
                (commit, held) = (null, e.Message);
            }

            Append(commit is not null ? new Merged { Into = into!, Commit = commit } : new MergeHeld { Into = into, Reason = held ?? "The merge was not made." });
        }

        /// <summary>
        /// The document of the plan the task builds steps of, as it was where the task began and as the step's
        /// worktree holds it; null for a task that builds none. The plan is the task's own, or one not approved.
        /// </summary>
        private PlanDocumentChange? PlanDocumentIn(WorkingCopy worktree)
        {
            if (PlanStepTool.Built(State) is not var (plan, letters))
            {
                return null;
            }

            return new(plan, letters, Addresses.Parse(State.Address),
                path => Repo.ReadFileAt(State.BaseCommit!, path),
                path => Path.Combine(worktree.Folder, path) is var file && File.Exists(file) ? File.ReadAllText(file) : null);
        }

        /// <summary>
        /// The paths the plan's <c>Files:</c> items list for the steps the task builds, as the worktree's copy of the
        /// plan's document has them; null where the task builds no step, or none of its steps lists any.
        /// </summary>
        private IReadOnlyList<string>? ListedFiles(WorkingCopy worktree)
        {
            if (PlanStepTool.Built(State) is not var (plan, letters))
            {
                return null;
            }

            var text = PlanFiles.PathsOf(worktree.Folder, plan).Where(path => path.StartsWith($"{Plans.Folder}/", StringComparison.Ordinal))
                .Select(path => Path.Combine(worktree.Folder, path)).Where(File.Exists).Select(File.ReadAllText).FirstOrDefault();
            if (text is null)
            {
                return null;
            }

            var listed = Plans.Read(plan, text).Steps.Where(s => letters.Contains(s.Letter)).SelectMany(s => s.Files).Distinct(StringComparer.Ordinal).ToList();
            return listed.Count == 0 ? null : listed;
        }

        /// <summary>A commit on top of <paramref name="commit"/> that holds the plan's document as ticked; the commit itself when nothing was ticked.</summary>
        private string Ticked(string commit, string document, string text, string ticked) =>
            ticked == text ? commit : Written(commit, document, ticked,
                CommitLines.Message(CommitKind.Tick, $"{string.Join(", ", State.PlanSteps)} by {State.Address ?? taskId}") with { Plan = Addresses.Parse(State.Plan) });

        /// <summary>A commit on top of <paramref name="commit"/> that holds the plan's document as given.</summary>
        private string Written(string commit, string document, string text, CommitMessage message)
        {
            var worktree = Repo.AddWorkingCopy(Path.Combine(WorktreeRoot, $"tick-{Guid.NewGuid():N}"[..13]), commit);
            try
            {
                var file = Path.Combine(worktree.Folder, document);
                System.IO.Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file, text);
                return Repo.CommitFile(worktree, document, message);
            }
            finally
            {
                Repo.RemoveWorkingCopy(worktree.Folder);
            }
        }

        /// <summary>The task's merge into its plan's branch has checks of that branch still to run.</summary>
        public bool PlanBranchUnchecked =>
            Plan is { } log && State.Merge is { Commit: { } commit } && !Checked(log, commit)
            && workflow.Steps.Any(s => s.Kind == StepKind.Check && s.Checks.Count > 0);

        /// <summary>
        /// Runs the checks of the task's workflow on the plan's branch as the task's merge left it, once, and
        /// records what they said in the plan's log. A check that fails is an escalation about the branch.
        /// </summary>
        public async Task CheckPlanBranchAsync(CancellationToken cancellationToken)
        {
            // Of this run: an earlier one's reason does not stand over a result recorded since.
            _unchecked = null;
            if (Plan is not { } log || State.Merge is not { Commit: { } commit } || Checked(log, commit))
            {
                return;
            }

            var names = workflow.Steps.Where(s => s.Kind == StepKind.Check).SelectMany(s => s.Checks).Distinct(StringComparer.Ordinal).ToList();
            if (names.Count == 0)
            {
                return;
            }

            try
            {
                // Held until the run is ended: a run that never had it must not record the other as cut off.
                using var atCommit = await WaitForCommitAsync(log, commit, cancellationToken);
                // The run it waited for may have recorded the result.
                if (atCommit is null || Checked(log, commit))
                {
                    return;
                }

                await CheckPlanCommitAsync(log, commit, names, cancellationToken);
            }
            catch (Exception e) when (e is GitException or SourceControlException or IOException or UnauthorizedAccessException or JsonException)
            {
                // Not recorded, so `salon merge` runs them again.
                _unchecked = $"the checks of the plan's branch could not be run: {e.Message}";
            }
        }

        // Once a commit, and only where a result could end it: a landing sent back has undone the merge.
        private void HoldChecks(PlanLog log, string commit) => log.Append(driver._time, plan =>
            plan.Checked.Contains(commit) || plan.HeldChecks.Any(held => held.Commit == commit)
            || plan.Rejected is not null || plan.Declined is not null || plan.Tasks.Any(task => task.TaskId == taskId && task.Discarded)
                ? null
                : new ChecksHeld { Commit = commit, TaskId = taskId });

        /// <summary>
        /// The lock of a commit of the plan's branch, waited for while another run has it; null where a pause ends
        /// the wait, which is recorded as the checks held.
        /// </summary>
        private async Task<IDisposable?> WaitForCommitAsync(PlanLog log, string commit, CancellationToken cancellationToken)
        {
            var worktrees = WorktreeRootOf(Repo.MainRootFolder, log.Plan.ToString());
            IDisposable? taken;
            while ((taken = ChecksLock.TryTakeAt(worktrees, commit)) is null)
            {
                // An abort pauses too, and cancels rather than holds.
                cancellationToken.ThrowIfCancellationRequested();
                if (HoldsNow())
                {
                    HoldChecks(log, commit);
                    return null;
                }

                await Task.Delay(driver.RunningPoll, driver._time, cancellationToken);
            }

            return taken;
        }

        private async Task CheckPlanCommitAsync(PlanLog log, string commit, List<string> names, CancellationToken cancellationToken)
        {
            try
            {
                string? failed = null;
                var said = "";
                FailureReport? report = null;
                CheckRerun? rerun = null;
                IReadOnlyList<string>? failedTests = null;
                var notRun = PlanBranches.NotRun(Repo, log, false, config, names, commit, taskId, TaskRuns());
                var remaining = names.Where(name => !notRun.Has(name)).ToList();
                var begun = PlanBranches.Resumed(log, config, remaining, new ChecksBegun
                {
                    Commit = commit,
                    Checks = remaining,
                    Marks = PlanBranches.Marks(config, remaining),
                    Carried = notRun.Carried.Count > 0 ? notRun.Carried : null,
                    Skipped = notRun.Skipped,
                    Why = BranchFailure.AfterTask,
                    TaskId = taskId,
                });
                List<string> passed = [.. begun.Passed];
                List<CheckTook> took = [.. begun.Took ?? []];
                var toRun = remaining.Where(name => !passed.Contains(name)).ToList();
                void Begin(bool waits = false) => RunningChecks.Begin(log, driver._time, begun with { Passed = [.. passed], Took = [.. took], AwaitsTurn = waits });
                // Looked at before the run is recorded as begun, so that one that starts nothing records no beginning.
                if (toRun.Count > 0 && HoldsNow())
                {
                    HoldChecks(log, commit);
                    return;
                }

                // With all of them kept none begins, and the record says what the result stands on.
                if (toRun.Count == 0 && remaining.Count > 0)
                {
                    Begin();
                }

                var held = false;

                var worktree = toRun.Count == 0 ? null : Repo.AddWorkingCopy(Path.Combine(WorktreeRoot, $"plan-{Guid.NewGuid():N}"[..13]), commit);
                try
                {
                    if (worktree is not null)
                    {
                        Repo.FillSubmodules(worktree.Folder, commit);
                    }

                    foreach (var name in toRun)
                    {
                        // An abort pauses too, and cancels rather than holds.
                        cancellationToken.ThrowIfCancellationRequested();
                        // Recorded before the look, so that what the check before it passed is in the log to be kept.
                        Begin();
                        if (HoldsNow())
                        {
                            held = true;
                            break;
                        }

                        CheckOutcome outcome;
                        var started = driver._time.GetTimestamp();
                        var wait = new CheckWait(driver._time);
                        var timing = CheckTiming.In(driver.DataFolder, driver.Readings);
                        using (var turn = new CheckTurn(driver.DataFolder, () => Begin(true), () => Begin()))
                        {
                            try
                            {
                                var runs = 0;
                                outcome = await CheckReruns.RunAsync(
                                    config,
                                    name,
                                    selected => RunCheckAsync(name, worktree!.Folder, log.Plan.ToString(), null, turn, timing, cancellationToken, selected, pausable: runs++ == 0, wait: wait),
                                    () => CheckReruns.Changed(Repo, log.State(), commit));
                            }
                            catch (WaitReleasedException)
                            {
                                held = true;
                                break;
                            }
                        }

                        took.Add(wait.Took(name, outcome.ExitCode, started));
                        if (outcome.ExitCode != 0)
                        {
                            report = FailureReport.Of(config, name, outcome.Output);
                            (failed, said, rerun) = (name, CheckOutput.Kept(outcome.Output), outcome.Rerun);
                            failedTests = outcome.Tests.Count > 0 ? outcome.Tests : null;
                            break;
                        }

                        if (outcome.PassedUnchanged)
                        {
                            log.Append(driver._time, _ => new CheckPassedUnchanged { Commit = commit, Rerun = outcome.Rerun! });
                            KeepPasses(name, outcome, commit);
                        }

                        passed.Add(name);
                    }
                }
                finally
                {
                    if (worktree is not null)
                    {
                        Repo.RemoveWorkingCopy(worktree.Folder);
                    }
                }

                if (held)
                {
                    HoldChecks(log, commit);
                    return;
                }

                // Checks of two merges may end in either order: what a later commit's checks said is not undone by an earlier commit's.
                // Each commit a merge leaves the branch at descends from the one before.
                log.Append(driver._time, plan => plan.Checked.Contains(commit) ? null : new BranchChecked
                {
                    Commit = commit,
                    TaskId = taskId,
                    Failed = failed,
                    Passed = passed,
                    Carried = notRun.Carried,
                    Skipped = notRun.Skipped,
                    Kept = begun.Kept,
                    Output = said,
                    Report = report,
                    Rerun = rerun,
                    FailedTests = failedTests,
                    Took = took,
                    Overtaken = plan.Checked.Any(later => later != commit && Repo.IsAncestor(commit, later)),
                });
            }
            finally
            {
                RunningChecks.End(log, driver._time, commit);
            }
        }

        /// <summary>The task's own check results that say how a check stood at a commit: a pass of no rerun, or a failure. One run for each commit.</summary>
        private List<PlanBranches.CheckRun> TaskRuns()
        {
            var at = new Dictionary<string, (List<string> Passed, string? Failed)>(StringComparer.Ordinal);
            foreach (var result in _store.ReadAll().OfType<CheckResult>().Where(r => r.Commit is not null && (r.ExitCode != 0 || r.Rerun is null)))
            {
                var (passed, failed) = at.GetValueOrDefault(result.Commit!, ([], null));
                passed.Remove(result.Name);
                if (result.ExitCode == 0)
                {
                    passed.Add(result.Name);
                    failed = failed == result.Name ? null : failed;
                }
                else
                {
                    failed = result.Name;
                }

                at[result.Commit!] = (passed, failed);
            }

            return [.. at.Select(run => new PlanBranches.CheckRun(run.Key, run.Value.Passed, run.Value.Failed))];
        }

        /// <summary>Whether the plan's log has the checks of a commit. A log that cannot be read is left alone, as if it had.</summary>
        private static bool Checked(PlanLog log, string commit)
        {
            try
            {
                return log.State().Checked.Contains(commit);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                return true;
            }
        }

        /// <summary>
        /// Brings the task up to date, or records why not. Where there is nothing to do it records nothing and says
        /// why, and whether that is because the task has everything already; null where it did either of the others.
        /// </summary>
        public (string Why, bool HasAll)? BringUpToDate()
        {
            var plan = Plan?.State().Branch;
            if (State.Plan is not null && plan is null)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Plan {State.Plan} has no branch on record, so there is nothing to bring its task up to.");
            }

            var with = plan ?? Repo.CheckedOutBranch()
                ?? throw new SalonSetupException(SetupError.NothingToActOn, "The repository is on no branch, so there is nothing to bring a task up to.");
            var by = Repo.UserName();
            var recorded = "";
            void Held(string why) => Append(new UpToDateHeld { With = with, Reason = recorded + why });
            try
            {
                var branch = State.TaskBranch!;
                var (head, target, tip) = (State.Head!, plan is null ? Repo.Head() : Repo.ResolveBranch(plan), Repo.ResolveBranch(branch));
                var unchanged = head == State.BaseCommit;
                var left = tip == head ? [] : WaitsOverMarks();
                if (left.Count > 0 && TakesOut(tip, head, left))
                {
                    // Recorded first, with the base where it was; what the branch is at is then taken in as into any work.
                    Append(new BroughtUpToDate { With = with, Base = State.BaseCommit!, Head = tip, By = by, MarksTakenOut = true });
                    recorded = $"The commit {Short(tip)}, which takes the marks out, is recorded, but what {with} is at was not taken in. ";
                    (head, unchanged) = (tip, false);
                    if (Repo.IsAncestor(target, head))
                    {
                        return null;
                    }
                }
                else if (tip != head)
                {
                    // Moved by hand, or by salon when it was cut off before saying so.
                    if (unchanged && Repo.IsAncestor(tip, target))
                    {
                        Append(new BroughtUpToDate { With = with, Base = tip, Head = tip, By = by });
                    }
                    else if (MergeUnder(tip, UpToDateMessage(with)) is [var first, var second] && first == head
                        && Repo.IsAncestor(second, target) && !Repo.IsAncestor(second, head))
                    {
                        RecordMerge(with, tip, head, second, by);
                    }
                    else
                    {
                        Held(Unrecorded(with, head, tip, left));
                    }

                    return null;
                }

                if (unchanged ? target == head : Repo.IsAncestor(target, head))
                {
                    return ($"Task '{taskId}' already has everything {with} is at.", true);
                }

                if (!unchanged && Repo.IsAncestor(head, target))
                {
                    var there = $"The work of task '{taskId}' is in {with} already.";
                    if (recorded.Length == 0)
                    {
                        return (there, false);
                    }

                    Held(there);
                    return null;
                }

                if (unchanged)
                {
                    Advance(Repo, branch, target, head);
                    Append(new BroughtUpToDate { With = with, Base = target, Head = target, By = by });
                }
                else if (Repo.Conflicts(head, target) is not { } conflicts)
                {
                    Held("git could not say whether the merge would be clean. It needs git 2.38 or later, and a history shared with the branch.");
                }
                else if (conflicts.Count > 0)
                {
                    Held($"Conflicts with {with} in {string.Join(", ", conflicts)}.");
                }
                else if (Repo.MergeCommits(head, target, UpToDateMessage(with)) is not { } merged)
                {
                    Held($"What {with} is at could not be merged into the task's work.");
                }
                else
                {
                    if (Plan?.State().Document is { } document && NumberedTwice(document, head, target))
                    {
                        var (text, why) = DocumentAgain(document, head, target);
                        if (text is null)
                        {
                            Held($"Merged with {with}, {document} would give one number to two parts, and salon cannot write it again: {why}");
                            return null;
                        }

                        if (text != Repo.ReadFileAt(merged, document))
                        {
                            merged = Written(merged, document, text, UpToDateMessage(with));
                        }
                    }

                    Advance(Repo, branch, merged, head);
                    Append(new BroughtUpToDate { With = with, Base = target, Head = merged, By = by });
                }
            }
            catch (Exception e) when (e is GitException or SourceControlException or IOException or UnauthorizedAccessException or JsonException)
            {
                Held(e.Message);
            }

            return null;
        }

        /// <summary>Whether <paramref name="tip"/> is one commit on <paramref name="head"/> that changes only the marked files and leaves no mark in them.</summary>
        private bool TakesOut(string tip, string head, IReadOnlyList<string> marked) =>
            Repo.Describe(tip).Parents is [var only] && only == head
            && !Repo.PathsChanged(head, tip).Except(marked, StringComparer.Ordinal).Any()
            && Marked(tip, marked).Count == 0;

        /// <summary>
        /// Why a branch moved by hand is not recorded, and what would be. <paramref name="marked"/> are the files whose
        /// marks the task waits over; empty where it waits for anything else.
        /// </summary>
        private string Unrecorded(string with, string head, string tip, IReadOnlyList<string> marked)
        {
            var branch = State.TaskBranch!;
            var moved = $"Branch {branch} was moved outside salon: it is at {Short(tip)}, and the task expects {Short(head)}.";
            var merge = $"A merge by hand is recorded where {branch} is at one merge commit whose first parent is {Short(head)} and whose second is a commit that {with} holds and the task did not.";
            if (marked.Count == 0)
            {
                return $"{moved} {merge}";
            }

            var parents = Repo.Describe(tip).Parents;
            var elsewhere = $"The branch was moved elsewhere: {Short(tip)} does not come after {Short(head)}.";
            string why;
            if (parents is [var only] && only == head)
            {
                why = Repo.PathsChanged(head, tip).Except(marked, StringComparer.Ordinal).ToList() is { Count: > 0 } others
                    ? $"Its commit changes {string.Join(", ", others)}, which had no marks left."
                    : $"Its commit leaves the marks of the merge in {string.Join(", ", Marked(tip, marked))}.";
            }
            else if (!Repo.IsAncestor(head, tip))
            {
                why = elsewhere;
            }
            else
            {
                why = parents.Count > 1 ? merge : "It holds several commits since, and salon records only one.";
            }

            return $"{moved} {why} Move {branch} back to {Short(head)}. Then either commit there, in one commit, changes to {string.Join(", ", marked)} alone that leave no mark, and run 'salon update {State.Address ?? taskId}'; or retry the task, and an author takes the marks out.";
        }

        private CommitMessage UpToDateMessage(string with) => TaskMessage(CommitKind.UpToDate, $"with {with}");

        /// <summary>The parents of the merge the branch is at, beneath the commit that writes the plan's document on it where there is one.</summary>
        private IReadOnlyList<string> MergeUnder(string tip, CommitMessage message)
        {
            var parents = Repo.Describe(tip).Parents;
            return parents is [var merge] && Repo.Carries(tip, message) ? Repo.Describe(merge).Parents : parents;
        }

        /// <summary>
        /// Records that the task's branch is at a merge of <paramref name="second"/> into its work, which is its base
        /// from then on; or why not, where a file the two conflicted in still has a mark.
        /// </summary>
        private void RecordMerge(string with, string tip, string head, string second, string by)
        {
            var at = $"Branch {State.TaskBranch} is at the merge {Short(tip)}";
            if (ConflictsOfMade(head, second) is not { } conflicts)
            {
                Append(new UpToDateHeld { With = with, Reason = $"{at}, and git could not say which files conflicted in it, so they cannot be read for marks. It needs git 2.38 or later, and a history shared with the branch." });
            }
            else if (Marked(tip, conflicts) is { Count: > 0 } left)
            {
                Append(new UpToDateHeld { With = with, Reason = $"{at}, and the marks of the merge are still in {string.Join(", ", left)}." });
            }
            else
            {
                Append(new BroughtUpToDate { With = with, Base = second, Head = tip, By = by });
            }
        }

        /// <summary>
        /// The files a merge already made conflicted in: a setting that broke since says nothing against it. A pointer is
        /// then left out, which holds no marks.
        /// </summary>
        private IReadOnlyList<string>? ConflictsOfMade(string head, string second)
        {
            try
            {
                return Repo.Conflicts(head, second);
            }
            catch (UnresolvedLibrariesException)
            {
                var plain = Repo.WithLibraries(() => null);
                return plain.Conflicts(head, second) is { } found
                    ? [.. found.Except(plain.SubmodulesAt(head, found).Select(pointer => pointer.Path))]
                    : null;
            }
        }

        private static string Short(string commit) => commit[..Math.Min(12, commit.Length)];

        /// <summary>The task's address as a commit's field; null where it has none.</summary>
        private Address? TaskAddress => Addresses.Parse(State.Address) is { Kind: Addresses.Task } task ? task : null;

        private CommitMessage TaskMessage(CommitKind kind, string line, string suffix = "") =>
            CommitLines.Message(kind, line, suffix) with { Task = TaskAddress };

        private CommitMessage AuthorMessage(Step step, int attempt, string suffix = "")
        {
            var kind = step.Id switch
            {
                "implement" => CommitKind.Implement,
                "write" => CommitKind.Write,
                "plan" => CommitKind.Plan,
                _ => CommitKind.Work,
            };
            List<StepAddress> steps = [.. State.PlanSteps.Select(Addresses.ParseStep).OfType<StepAddress>().Distinct()];
            return TaskMessage(kind, TitleText(), suffix) with { Steps = [.. steps.Where(s => s.Plan == steps[0].Plan)], Attempt = attempt, Body = State.ChangeOf(step.Id, attempt) };
        }

        /// <summary>
        /// What the line of a commit of the task's own work is made of: the written title of its one plan step, where
        /// there is one, ahead of its description.
        /// </summary>
        private string TitleText() => $"{StepTitle()}\n{State.Description}\ntask {taskId}";

        private string? StepTitle()
        {
            if (State.PlanSteps is not [var only] || Addresses.ParseStep(only) is not { } step || State.BaseCommit is not { } at)
            {
                return null;
            }

            try
            {
                var document = (Addresses.Parse(State.Plan) == step.Plan ? Plan?.State().Document : null)
                    ?? (PlanFiles.PathsOf(Repo.RootFolder, step.Plan) is [var path] ? path : null);
                return document is not null && Repo.ReadFileAt(at, document) is { } text && Plans.Read(step.Plan, text).Find(step.Letter) is { } found
                    ? StepTitles.Written(found.Text)
                    : null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
                return null;
            }
        }

        private async Task RunStepAsync(RunStep action, CancellationToken cancellationToken)
        {
            var step = action.Step;
            var head = State.Head!;
            if (action.RewindTo is not null)
            {
                head = action.RewindTo;
                Repo.RewindBranch(State.TaskBranch!, head);
            }

            var model = step.RunsOnProvider ? State.Models[step.SelectedModel] : null;
            var before = State.AuthorSessions.GetValueOrDefault(step.Id);
            WorkingCopy? worktree = null;
            var session = step.Kind == StepKind.Author ? NextSession(step, model!, head, out worktree) : null;
            var scratch = "";
            var crashed = false;
            try
            {
                Append(new StepStarted
                {
                    StepId = step.Id,
                    Attempt = action.Attempt,
                    BaseCommit = head,
                    Model = model,
                    Provider = step.Assignment?.Provider,
                    Effort = step.Assignment?.Effort,
                    RoleMark = step.RunsOnProvider ? TextMarks.OfRole(step.Role) : "",
                    TextsMark = TextMarks.OfBuiltInTemplates,
                    BuildVersion = driver.BuildVersion,
                    Session = session,
                    Arm = step.Kind == StepKind.Author && config.TrialsAuthorSessions ? StepSessions.Arm(taskId) : null,
                });
                if (before is not null && before.Id != session?.Id)
                {
                    await RemoveSessionAsync(new(before.Id, before.Provider));
                }

                if (Rights.HeldBy(step) is { Count: > 0 } rights)
                {
                    // Only what the approved workflow's step carries; a right is never added here.
                    Append(new RightsGranted { StepId = step.Id, Attempt = action.Attempt, Rights = rights });
                }

                Check(DriverPoint.AfterStepStarted, action);

                worktree ??= Repo.AddWorkingCopy(Path.Combine(WorktreeRoot, $"{step.Id}-{action.Attempt}-{Guid.NewGuid():N}"[..^24]), head);
                scratch = $"{worktree.Folder}-scratch";
                // Before anything reads the folder: an agent without file tools of its own is given its text as it is now.
                var submodules = Repo.FillSubmodules(worktree.Folder, head);
                if (step.Kind == StepKind.Check)
                {
                    await RunChecks(step, action.Attempt, worktree.Folder, cancellationToken);
                }
                else
                {
                    // A kept session's attempts share the folder's name, so one cut off may have left its scratch here.
                    Folders.Discard(scratch);
                    System.IO.Directory.CreateDirectory(scratch);
                    // What the session holds ends at the commit its last attempt left.
                    var heldTo = session is { WentOn: true } ? before!.Left!.Commit : null;
                    var compressing = heldTo is not null && StepSessions.Compresses(before!, StepSessions.For(taskId, config)) ? before : null;
                    await RunOnProviderAsync(action, model!, head, heldTo, compressing, worktree, submodules, scratch, cancellationToken);
                }
            }
            catch (DriverInterruptedException)
            {
                crashed = true;
                throw;
            }
            finally
            {
                if (!crashed && worktree is not null)
                {
                    Repo.RemoveWorkingCopy(worktree.Folder);
                    if (scratch.Length > 0)
                    {
                        Folders.Discard(scratch);
                    }
                }
            }
        }

        /// <summary>
        /// The session an author's attempt is to keep, or null where it keeps none. Where it keeps one,
        /// <paramref name="worktree"/> is made here, in the step's one folder, so that the start can say truly whether
        /// the session is gone on in.
        /// </summary>
        private AttemptSession? NextSession(Step step, string model, string head, out WorkingCopy? worktree)
        {
            worktree = null;
            // Asked for first, so that without the setting nothing here can fail or is logged otherwise than before.
            var settings = StepSessions.For(taskId, config);
            if (!settings.KeepsAuthorSessions)
            {
                return null;
            }

            var provider = driver.ProviderFor(step);
            if (!StepSessions.Keeps(step, settings, provider.Capabilities.HasFlag(ProviderCapabilities.Resume)))
            {
                return null;
            }

            var fresh = StepSessions.Decide(State, step.Id, provider.Name, model, driver._time.GetLocalNow());
            try
            {
                worktree = Repo.AddWorkingCopy(Path.Combine(WorktreeRoot, $"{step.Id}-session"), head);
            }
            catch (SourceControlException)
            {
                // Taken: the attempt has another folder, and what it begins there cannot be gone on in from this one.
                fresh ??= FreshBecause.FolderTaken;
            }

            var wentOn = fresh is null;
            return new()
            {
                Id = wentOn ? State.AuthorSessions[step.Id].Id : Guid.NewGuid().ToString(),
                Provider = provider.Name,
                WentOn = wentOn,
                Fresh = fresh,
                Elsewhere = worktree is null,
            };
        }

        /// <summary>Removes a session through the provider that made it. One that cannot be removed stays, and the task goes on.</summary>
        private async Task RemoveSessionAsync(BegunSession session)
        {
            var maker = session.Provider == driver._provider.Name ? driver._provider : driver._others.GetValueOrDefault(session.Provider);
            if (maker is not ISessionRemover remover)
            {
                return;
            }

            try
            {
                await remover.RemoveSessionAsync(session.Id, CancellationToken.None);
            }
            catch (Exception)
            {
                // What is left behind costs disk and nothing else.
            }
        }

        /// <summary>Cancels <paramref name="release"/> if a pause or a fork comes to hold the task while it waits for the machine.</summary>
        private async Task WatchWaitAsync(CancellationTokenSource release, CancellationToken waiting)
        {
            try
            {
                while (Stopped() is null)
                {
                    await Task.Delay(driver.RunningPoll, waiting);
                }

                release.Cancel();
            }
            catch (OperationCanceledException)
            {
            }
            catch (SalonSetupException)
            {
                // The loop reads the pauses again, and stops with the reason.
                release.Cancel();
            }
        }

        /// <summary><see cref="ResourceRequest.Head"/> of a command run for <paramref name="holder"/>.</summary>
        private Func<bool> HeadOf(string? holder)
        {
            // What it reads is taken now: the queue asks it while this run goes on changing.
            var (queues, repository) = (driver.MergeQueues, Repo);
            return () => queues.HeadsAQueue(repository, holder);
        }

        /// <summary>
        /// Runs one check in a folder, in <paramref name="turn"/> where it takes turns, with its claim on the machine
        /// where it has one. <paramref name="of"/> is the step and attempt a wait for the claim is recorded against;
        /// with none, nothing is recorded. With <paramref name="pausable"/>, a pause that comes while the turn or the
        /// claim is waited for ends the wait, and <see cref="WaitReleasedException"/> says so; a command under way is
        /// never cancelled by it. <paramref name="holder"/> is whose place in a merge queue the run is for, as
        /// <see cref="TaskState.WorksFor"/> says of a task.
        /// </summary>
        private async Task<(int ExitCode, string Output, CommandUsage? Usage)> RunCheckAsync(string name, string worktree, string? holder, (string StepId, int Attempt)? of, CheckTurn turn, CheckTiming? timing, CancellationToken cancellationToken, string? selected = null,
            bool pausable = false, CheckWait? wait = null)
        {
            var waitingSince = 0L;
            // For the waits alone: the command runs under the caller's token.
            using var release = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            using var watched = new CancellationTokenSource();
            var watch = pausable ? WatchWaitAsync(release, watched.Token) : Task.CompletedTask;
            try
            {
                return await CheckRuns.RunAsync(
                    config, name, worktree, Repo.MainRootFolder, () => Repo, driver.Commands, driver.Resources, driver.CheckTimeout, timing, taskId, of?.StepId ?? CheckRuns.BranchCheckStep,
                    HeadOf(holder),
                    (place, claim) =>
                    {
                        waitingSince = Stopwatch.GetTimestamp();
                        wait?.Queued(place, claim);
                        if (of is { } step)
                        {
                            Append(new ResourceQueued { StepId = step.StepId, Attempt = step.Attempt, Check = name, Claim = claim, Place = place.Place, Total = place.Total });
                        }
                    },
                    (claim, shares) =>
                    {
                        wait?.Granted(claim, shares);
                        if (waitingSince != 0 && of is { } waited)
                        {
                            Append(new ResourceGranted
                            {
                                StepId = waited.StepId,
                                Attempt = waited.Attempt,
                                Check = name,
                                Claim = claim,
                                WaitedMs = (long)Stopwatch.GetElapsedTime(waitingSince).TotalMilliseconds,
                                Shares = shares,
                            });
                        }
                    },
                    cancellationToken,
                    State.RewrittenPlans.Count > 0 ? [.. State.RewrittenPlans.Select(p => Addresses.Parse(p.Plan)!.Value)]
                        : Addresses.Parse(State.WritesPlan) is { } written ? [written] : null,
                    State.RewrittenPlans.Count > 0
                        ? [.. State.RewrittenPlans.Select(p => new RewrittenPlan(Addresses.Parse(p.Plan)!.Value, p.Document, Repo.ReadFileAt(State.BaseCommit!, p.Document)))]
                        : null,
                    selected,
                    Addresses.Parse(State.Address) is { } own ? (own, State.ThreadsSeen) : null,
                    turn,
                    () => driver._archives.For(Repo.MainRootFolder),
                    watched.Cancel,
                    release.Token);
            }
            catch (OperationCanceledException) when (release.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                throw new WaitReleasedException();
            }
            finally
            {
                // A wait can end with no command; the watch must not outlive the call, which disposes release.
                watched.Cancel();
                await watch;
            }
        }

        private async Task RunChecks(Step step, int attempt, string worktree, CancellationToken cancellationToken)
        {
            var head = State.Head!;
            var result = "checks passed";
            var succeeded = true;
            var faulted = false;
            var baseFailed = false;
            var changed = ChangedFromBase(head);
            bool Skips(string name) => changed is not null && config.CheckIgnores.TryGetValue(name, out var ignores) && ignores.Count > 0
                && changed.All(path => Globs.MatchesAny(ignores, path));
            List<string> skipped = [];
            // All recorded again before anything is run or waited for, so that another pause keeps them too.
            var kept = KeptOverPause(step, attempt, head).Where(before => !Skips(before.Name)).ToList();
            kept.ForEach(before => Append(before with { Kept = true }));
            // Not judged: a resume runs the attempt again, which takes what is recorded and runs the rest.
            void Hold() => Append(new StepHeld { StepId = step.Id, Attempt = attempt });
            foreach (var name in step.Checks)
            {
                // Before its turn is taken, so that a check not run waits for nothing.
                if (Skips(name))
                {
                    Append(new CheckSkipped { StepId = step.Id, Attempt = attempt, Name = name });
                    skipped.Add(name);
                    continue;
                }

                var ended = kept.FirstOrDefault(before => before.Name == name);
                if (ended is null)
                {
                    // No check starts under a pause, whether or not it would wait for anything.
                    if (HoldsNow())
                    {
                        Hold();
                        return;
                    }

                    CheckOutcome outcome;
                    var timing = CheckTiming.In(driver.DataFolder, driver.Readings);
                    try
                    {
                        using var turn = new CheckTurn(driver.DataFolder);
                        var runs = 0;
                        outcome = await CheckReruns.RunAsync(
                            config,
                            name,
                            // A second run belongs to a check that is running, so no pause ends its wait.
                            selected => RunCheckAsync(name, worktree, State.WorksFor, (step.Id, attempt), turn, timing, cancellationToken, selected, pausable: runs++ == 0),
                            () => ChangedUpTo(head));
                    }
                    catch (WaitReleasedException)
                    {
                        Hold();
                        return;
                    }
                    catch (ResourceQueueException e)
                    {
                        // Not the work's fault, and unrecorded it would end the driver with the step still running.
                        succeeded = false;
                        faulted = true;
                        result = $"check {name} could not be run: {e.Message}";
                        break;
                    }

                    // What a run of named tests used is not what the check uses.
                    var usage = outcome.Rerun is { Tests.Count: > 0 } ? null : outcome.Usage;
                    ended = new CheckResult
                    {
                        StepId = step.Id,
                        Attempt = attempt,
                        Name = name,
                        ExitCode = outcome.ExitCode,
                        Output = outcome.Output,
                        PeakMemoryMb = usage?.PeakMemoryMb,
                        ProcessorMs = usage?.ProcessorMs,
                        Rerun = outcome.Rerun,
                        Commit = head,
                        Slower = timing?.Slower,
                        Mark = PlanBranches.Mark(config, name),
                        Folder = outcome.ExitCode != 0 ? worktree : null,
                    };
                    Append(ended);
                    if (outcome.PassedUnchanged)
                    {
                        KeepPasses(name, outcome, head);
                    }
                }

                if (ended.ExitCode != 0)
                {
                    succeeded = false;
                    faulted = ended.Rerun is { FaultAgain: not null };
                    result = faulted
                        ? FailedCheckText.Faulted(ended.Rerun!)
                        : $"check failed: {name}{(ReportText.Of(config, name, ended.Output) is { } report ? $": {ReportText.Line(report)}" : "")}";
                    SharedFailures? shared = null;
                    try
                    {
                        shared = faulted ? null : await SharedWithBaseAsync(name, ended.Output, ended.Folder ?? worktree, (step.Id, attempt), cancellationToken);
                    }
                    catch (WaitReleasedException)
                    {
                        Hold();
                        return;
                    }

                    if (shared is not null)
                    {
                        baseFailed = shared.All;
                        result = shared.All
                            ? FailedCheckText.AllOfBase(name, State.BaseCommit!, shared.Named)
                            : $"{result}\n{FailedCheckText.SomeOfBase(State.BaseCommit!, shared.Named)}";
                    }

                    break;
                }
            }

            if (succeeded && skipped.Count > 0)
            {
                var said = $"{string.Join(", ", skipped)} skipped: {CheckSkipped.Why}";
                result = skipped.Count == step.Checks.Count ? said : $"{result}; {said}";
            }

            Append(new StepFinished
            {
                StepId = step.Id,
                Attempt = attempt,
                Succeeded = succeeded,
                Result = result,
                Faulted = faulted,
                BaseFailed = baseFailed,
            });
        }

        /// <summary>
        /// The results this start of a check step's attempt takes as they stand: those recorded by the start before it,
        /// where a pause held that one, of the same attempt, on the same commit and with the check as it is now. Salon's
        /// own check of the plans is run again: its rule is part of salon's build and reads other plans' branches. This is
        /// the one place the rule lives.
        /// </summary>
        private List<CheckResult> KeptOverPause(Step step, int attempt, string head)
        {
            List<CheckResult> before = [];
            var held = false;
            foreach (var e in _store.ReadAll().TakeWhile(e => e.Seq < State.BeganAt(step.Id)))
            {
                switch (e)
                {
                    case StepStarted x when x.StepId == step.Id:
                        before.Clear();
                        held = false;
                        break;
                    case CheckResult x when x.StepId == step.Id && x.Attempt == attempt:
                        before.Add(x);
                        break;
                    case StepHeld x when x.StepId == step.Id && x.Attempt == attempt:
                        held = true;
                        break;
                }
            }

            return held
                ? [.. before.Where(x => x.Name != Plans.CheckName && step.Checks.Contains(x.Name) && x.Commit == head && x.Mark == PlanBranches.Mark(config, x.Name))]
                : [];
        }

        // The files the task's branch changed from its base; null where that cannot be told, so that every check runs.
        private IReadOnlyList<string>? ChangedFromBase(string head)
        {
            try
            {
                return PlanBranches.BearingOnChecks(Repo.PathsChanged(State.BaseCommit!, head));
            }
            catch (Exception e) when (e is GitException or SourceControlException or IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>
        /// The failures of a failed check that the same check has on the commit of the base the task last took in, run
        /// there where no result of the last hour is kept. Null where it has none, or nothing can be told: the run names
        /// no failure, or the base's run is a fault or cannot be made. Where a pause keeps the base's run from starting,
        /// <see cref="WaitReleasedException"/> says so.
        /// </summary>
        /// <param name="worktree">The folder the failed check ran in.</param>
        private async Task<SharedFailures?> SharedWithBaseAsync(string name, string output, string worktree, (string StepId, int Attempt) of, CancellationToken cancellationToken)
        {
            if (BaseFailures.Of(config, name, output, worktree) is not { } failed)
            {
                return null;
            }

            var commit = State.BaseCommit!;
            var command = config.Checks[name];
            var store = driver.DataFolder is { } folder ? new BaseResultStore(folder, driver._time) : null;
            var bases = store?.Of(Repo.MainRootFolder, name, command, commit);
            if (bases is null)
            {
                if (HoldsNow())
                {
                    throw new WaitReleasedException();
                }

                bases = await RunOnBaseAsync(name, commit, of, cancellationToken);
                if (bases is null)
                {
                    return null;
                }

                store?.Keep(Repo.MainRootFolder, name, command, commit, bases);
            }

            return BaseFailures.Shared(failed, bases);
        }

        // Not the task's check: no result is recorded, its time is not kept, and it is never run again.
        private async Task<IReadOnlyList<NamedFailure>?> RunOnBaseAsync(string name, string commit, (string StepId, int Attempt) of, CancellationToken cancellationToken)
        {
            try
            {
                var copy = Repo.AddWorkingCopy(Path.Combine(WorktreeRoot, $"base-{Guid.NewGuid():N}"[..13]), commit);
                try
                {
                    Repo.FillSubmodules(copy.Folder, commit);
                    using var turn = new CheckTurn(driver.DataFolder);
                    var (exitCode, output, _) = await RunCheckAsync(name, copy.Folder, State.WorksFor, of, turn, null, cancellationToken, pausable: true);
                    return exitCode == 0 ? [] : BaseFailures.Of(config, name, output, copy.Folder)?.Named;
                }
                finally
                {
                    Repo.RemoveWorkingCopy(copy.Folder);
                }
            }
            catch (Exception e) when (e is GitException or SourceControlException or IOException or UnauthorizedAccessException
                or ResourceQueueException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                return null;
            }
        }

        private void KeepPasses(string check, CheckOutcome outcome, string commit) =>
            UnchangedPassStore.Keep(driver.DataFolder, Repo.MainRootFolder, check, outcome.Tests, commit, taskId, driver._time);

        // The files the task changed up to a commit, with anything it was brought up to date with; null where that
        // cannot be told.
        private IReadOnlyList<string>? ChangedUpTo(string commit)
        {
            try
            {
                // The files the task wrote in a library are named even where its later commits put them back.
                return State.StartCommit is { } start && Repo.IsAncestor(start, commit) && Repo.PathsChangedWithLibraries(start, commit) is { } changed
                    ? [.. changed, .. State.LibraryFiles]
                    : null;
            }
            catch (Exception e) when (e is GitException or SourceControlException or IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>How long one compression may take, apart from the step's own time.</summary>
        private static readonly TimeSpan CompressionTime = TimeSpan.FromMinutes(10);

        private static SessionCompressed Recorded(string stepId, int attempt, AgentSessionCompressed compressed) => new()
        {
            StepId = stepId,
            Attempt = attempt,
            Trigger = compressed.Trigger == CompressionTrigger.Auto ? "auto" : "requested",
            TokensBefore = compressed.TokensBefore,
            TokensAfter = compressed.TokensAfter,
        };

        /// <summary>
        /// Has the session of <paramref name="request"/> compressed, and records what the call used and, where it failed, why.
        /// Nothing the call gives is the step's own: how it ended finishes no attempt.
        /// </summary>
        /// <param name="before">What the session had used in all when its run before ended; null where that is not known.</param>
        /// <returns>Whether the session now holds a summary of itself, however the run then ended.</returns>
        private async Task<bool> CompressAsync(ISessionCompressor compressor, StepRequest request, SessionTotals? before, CancellationToken cancellationToken)
        {
            var done = false;
            AgentUsage? used = null;
            string? said = null;
            try
            {
                var words = Texts.Fill("keep-on-compression", new Dictionary<string, string>());
                await foreach (var e in compressor.CompressAsync(request, words, cancellationToken))
                {
                    switch (e)
                    {
                        case AgentSessionCompressed compressed:
                            done |= compressed.Trigger == CompressionTrigger.Requested;
                            Append(Recorded(request.StepId, request.Attempt, compressed));
                            break;
                        case AgentUsage usage:
                            used = usage;
                            break;
                        case AgentFinished finished:
                            said = finished.Result;
                            break;
                    }
                }
            }
            catch (Exception e) when (e is not (OperationCanceledException or DriverInterruptedException))
            {
                said = $"the provider failed: {e.Message}";
            }

            // A run cut off before it could count may still have used tokens, so it is recorded whatever it gave.
            Append(CompressionUsage(request.StepId, request.Attempt, used ?? new AgentUsage(0, 0), before));

            if (!done)
            {
                Append(new SessionCompressionFailed
                {
                    StepId = request.StepId,
                    Attempt = request.Attempt,
                    Reason = string.IsNullOrWhiteSpace(said) ? "the run compressed nothing" : $"the run compressed nothing: {said}",
                });
            }

            return done;
        }

        private static SessionTotals? Totalled(AgentSessionTotals? said) =>
            said is null ? null : new(said.Input, said.CacheWritten, said.CacheRead, said.Output);

        /// <summary>
        /// A compression's own line counts no tokens, so its use is what the session's totals grew by. Where either end is
        /// not known, only what the run itself counted is given, as a lower bound: never the totals.
        /// </summary>
        private static UsageReported CompressionUsage(string stepId, int attempt, AgentUsage used, SessionTotals? before)
        {
            var report = new UsageReported { StepId = stepId, Attempt = attempt, Compression = true, Totals = Totalled(used.Totals) };
            if (before is { } from && report.Totals is { } to
                && to.Input >= from.Input && to.CacheWritten >= from.CacheWritten && to.CacheRead >= from.CacheRead && to.Output >= from.Output)
            {
                var written = to.CacheWritten - from.CacheWritten;
                var read = to.CacheRead - from.CacheRead;
                return report with
                {
                    InputTokens = to.Input - from.Input + written + read,
                    CachedInputTokens = read,
                    OutputTokens = to.Output - from.Output,
                    FiveMinuteWriteTokens = written,
                    HourWriteTokens = 0,
                };
            }

            return report with
            {
                InputTokens = used.InputTokens,
                CachedInputTokens = used.CachedInputTokens,
                OutputTokens = used.OutputTokens,
                AtLeast = true,
                FiveMinuteWriteTokens = used.FiveMinuteWriteTokens,
                HourWriteTokens = used.HourWriteTokens,
            };
        }

        /// <param name="heldTo">Where the attempt goes on in its session, the commit that the attempt before left; otherwise null.</param>
        /// <param name="compressing">The session as the attempt before left it, where it is to be compressed first; otherwise null.</param>
        private async Task RunOnProviderAsync(RunStep action, string model, string head, string? heldTo, AuthorSession? compressing, WorkingCopy worktree, IReadOnlyList<Submodule> submodules, string scratch, CancellationToken cancellationToken)
        {
            var step = action.Step;
            var provider = driver.ProviderFor(step);
            string? diffPath = null;
            ChangeSinceReview? since = null;
            if (step.Kind == StepKind.Verify)
            {
                diffPath = Path.Combine(scratch, PromptBuilder.DiffFileName);
                Repo.WriteDiff(State.BaseCommit!, head, diffPath);
                CutTo(diffPath, PromptBuilder.DiffLimit);

                if (State.ReviewsBy(step.Id) is [.., { BaseCommit: { } reviewed }])
                {
                    var path = Path.Combine(scratch, PromptBuilder.SinceFileName);
                    Repo.WriteDiff(reviewed, head, path);
                    var empty = new FileInfo(path).Length == 0;
                    CutTo(path, PromptBuilder.DiffLimit);
                    // Bringing a task up to date and a conflict's merge both move its base to what they merged in.
                    since = new(path, empty, MergedIn: !Repo.IsAncestor(State.BaseCommit!, reviewed));
                }
            }

            // Read as committed on the task branch, so the agent is told what the branch says, not the main checkout.
            var context = config.ContextFiles
                .Select(path => (path, text: Repo.ReadFileAt(head, path.Replace('\\', '/'))))
                .Where(file => file.text is not null)
                .Select(file => new ContextFile(file.path, file.text!))
                .Concat(LibraryContext(Reached(step)))
                .ToList();

            var toolTimeout = driver.ToolTimeout ?? TimeSpan.FromMinutes(config.ToolTimeoutMinutes);

            // The first agent of a task names it, on its first attempt.
            var naming = Rights.NamingOffered(step, workflow, action.Attempt, State.Name is not null);
            await using var tools = driver._tools.For(
                config, step, action.Attempt, worktree, Repo,
                toolTimeout,
                paths => Outside(step, paths, PlanDocumentIn(worktree)),
                Append,
                driver.Commands,
                driver._time,
                driver.Looker,
                () => Check(DriverPoint.DuringToolCall, action),
                naming,
                Rights.ChecksOffered(step, workflow),
                driver.Resources,
                HeadOf(State.WorksFor),
                taskId,
                planNotes: driver.DataFolder is { } data && PlanNotes.OfferedTo(step) ? driver._noteFolders.For(data, Repo.MainRootFolder) : null,
                scratch: scratch,
                asking: Questions.OfferedTo(step, workflow),
                planDocument: PlanDocumentIn(worktree),
                followUps: LeaveFollowUp.OfferedTo(State),
                fetched: State.Fetches.GetValueOrDefault(step.Id),
                reported: State.FrictionReports.GetValueOrDefault((step.Id, action.Attempt)),
                description: State.Description,
                searcher: driver.Searcher,
                searched: State.Searches.GetValueOrDefault(step.Id),
                searchKey: driver._searchKey,
                found: State.FoundUrls.GetValueOrDefault(step.Id, []),
                sourceSteps: Rights.WebStepsVerified(step, workflow),
                runChecks: new StepChecks(ToolCommands.Runnable(config, workflow), driver.DataFolder),
                spared: () => State.ChosenPictures.Values.SelectMany(chosen => chosen).Select(picture => picture.Name).ToHashSet(StringComparer.Ordinal),
                budget: () => State.BoundingBudget,
                files: StepFiles.For(provider.Capabilities, step.Kind, worktree.Folder, diffPath, since?.Path,
                    worktree.PrivateEntry, cancellationToken),
                address: kind => RequestAddress(step, action.Attempt, kind),
                definition: SpecialistDrafting.Is(workflow) ? () => CheckDefinition(worktree, head) : null,
                submodules: submodules,
                libraries: new StepLibraries([.. State.Libraries.Select(library => library.Path)], Plan is not null, Guarded));
            var board = step.Kind == StepKind.Author ? new StepBoard(driver.DataFolder, config, Repo, driver._sourceControl, driver._time) : null;
            tools.Board = board;
            tools.Posted = State.BoardPosts.GetValueOrDefault((step.Id, action.Attempt));
            tools.WatchPause(HoldsNow, driver.RunningPoll);
            // Cut also by a pause that a waiting job has given way to, which is not the driver's own cancellation.
            using var run = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, tools.EndedByPause);
            var capabilities = provider.Capabilities;
            ToolEndpoint? endpoint = null;
            var result = "the provider ended without a result";
            var succeeded = false;
            var timedOut = false;
            ProviderLimit? limit = null;
            var noAnswer = true;
            try
            {
                endpoint = tools.Names.Count > 0 && ToolTransport.Serves(capabilities, driver._toolServer is not null)
                    ? driver._toolServer!.Register(tools)
                    : null;
                IReadOnlyList<string> offered = ToolTransport.Carries(capabilities, endpoint is not null) ? tools.Names : [];
                var kept = State.AuthorSessions.GetValueOrDefault(step.Id);
                // The task's own records are left out: salon commits them, and they are no change to the work.
                var records = RecordPath(taskId, "");
                IReadOnlyList<string>? differing = heldTo is null
                    ? null
                    : Repo.PathsChanged(heldTo, head).Where(path => !path.StartsWith(records, StringComparison.Ordinal)).ToList();
                var request = new StepRequest
                {
                    TaskId = taskId,
                    Session = kept is null ? null : new StepSession(kept.Id, First: heldTo is null),
                    Tools = offered.Count > 0 ? tools : null,
                    ToolEndpoint = endpoint,
                    // A call may wait in the machine's line before its command is given the tool's time, and before that for a
                    // check's turn.
                    ToolTimeout = toolTimeout + (driver.Resources is null ? TimeSpan.Zero : ResourceQueue.CallWait)
                        + (tools.Names.Contains(ToolCommands.RunCheck) && ToolCommands.Runnable(config, workflow).Any(config.TakesTurns) ? ResourceQueue.CallWait : TimeSpan.Zero),
                    StepId = step.Id,
                    Attempt = action.Attempt,
                    Role = step.Role,
                    // Every step runs in a working copy made for it.
                    // Built below, as a compression changes what the author is to be told.
                    Prompt = "",
                    Model = model,
                    Effort = step.Assignment?.Effort,
                    Kind = step.Kind == StepKind.Verify ? AgentStepKind.Verify : AgentStepKind.Author,
                    WorkingDirectory = worktree.Folder,
                    ScratchDirectory = scratch,
                    CompressAt = config.CompressAt,
                    Timeout = TimeSpan.FromMinutes(config.StepTimeoutMinutes),
                    Waits = new StepWaits(driver._time, () => tools.Waited),
                    WriteScope = step.WriteScope,
                    Inputs = step.Inputs.Where(State.Results.ContainsKey).ToDictionary(id => id, id => State.Results[id]),
                };

                var compressed = compressing is not null && provider is ISessionCompressor compressor
                    && await CompressAsync(compressor, request with { Timeout = CompressionTime }, compressing.Totals, cancellationToken);
                request = request with
                {
                    Prompt = Prompted(step, action.Attempt, context, diffPath, offered, since,
                        board?.Unread(BoardAgent.TaskStep(taskId, step.Id)), ListedFiles(worktree), submodules, differing, compressed),
                };

                await foreach (var e in RunningAsync(provider, request, () => Prompted(step, action.Attempt, context, diffPath, offered, since,
                    board?.Unread(BoardAgent.TaskStep(taskId, step.Id)), ListedFiles(worktree), submodules, differing: null, compressed: false), run.Token))
                {
                    switch (e)
                    {
                        case AgentText text:
                            Append(new AgentOutput { StepId = step.Id, Attempt = action.Attempt, Kind = "text", Text = text.Text });
                            break;
                        case AgentToolCall call:
                            Append(new AgentOutput { StepId = step.Id, Attempt = action.Attempt, Kind = "toolCall", Text = $"{call.Name} {call.Input}" });
                            break;
                        case AgentFileChanged file:
                            tools.AgentWrote(Globs.Normalize(file.Path));
                            Append(new FileChanged { StepId = step.Id, Attempt = action.Attempt, Path = Globs.Normalize(file.Path) });
                            break;
                        case AgentModels ran:
                            Append(new ModelsReported { StepId = step.Id, Attempt = action.Attempt, Models = ran.Models });
                            break;
                        case AgentProviderVersion version:
                            Append(new ProviderVersionReported { StepId = step.Id, Attempt = action.Attempt, Version = version.Version });
                            break;
                        case AgentUsage usage:
                            Append(new UsageReported { StepId = step.Id, Attempt = action.Attempt, InputTokens = usage.InputTokens, OutputTokens = usage.OutputTokens, CachedInputTokens = usage.CachedInputTokens, AtLeast = usage.AtLeast, FiveMinuteWriteTokens = usage.FiveMinuteWriteTokens, HourWriteTokens = usage.HourWriteTokens, SessionTokens = usage.SessionTokens > 0 ? usage.SessionTokens : null, KeptFor = usage.KeptFor, FirstCallFresh = usage.FirstCallFresh, Totals = Totalled(usage.Totals) });
                            break;
                        case AgentSessionCompressed shortened:
                            Append(Recorded(step.Id, action.Attempt, shortened));
                            break;
                        case AgentFinished finished:
                            result = finished.Result;
                            succeeded = finished.Succeeded;
                            timedOut = finished.TimedOut;
                            limit = finished.Limit;
                            noAnswer = finished.NoAnswer;
                            break;
                    }
                }
            }
            catch (OperationCanceledException) when (tools.EndedByPause.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception e) when (e is not (OperationCanceledException or DriverInterruptedException))
            {
                result = $"the provider failed: {e.Message}";
                succeeded = false;
                noAnswer = true;
            }
            finally
            {
                // Before anything looks at the worktree, so no build is still writing into it.
                if (endpoint is not null)
                {
                    driver._toolServer!.Unregister(endpoint);
                }

                await tools.DisposeAsync();
            }

            Check(DriverPoint.AfterProvider, action);
            // Decided before the tools were disposed. However the agent's run then ended, the attempt is not judged.
            var held = tools.EndedByPause.IsCancellationRequested;
            if (held)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            var ranOut = !held && timedOut && !succeeded;

            // A reviewer's findings are what it reported, where it answered at all. An author's result is its own account.
            if (step.Kind == StepKind.Verify && !noAnswer && State.ReportOf(step.Id, action.Attempt) is { } findings)
            {
                result = AgentReports.Result(findings, succeeded, result);
            }

            if (tools.Cannot is { } why)
            {
                Append(new StepFinished { StepId = step.Id, Attempt = action.Attempt, Succeeded = false, Blocked = true, NoAnswer = noAnswer, StoppedAtTime = ranOut, Result = why });
                return;
            }

            // Nothing is judged and the attempt is not finished, so it uses no loop count and cannot escalate. Resumed,
            // it is run again from its base: what it had written goes with its working copy, and what it asked stays.
            if (limit is not null && !held)
            {
                Append(new ProviderLimitReached { StepId = step.Id, Attempt = action.Attempt, Provider = provider.Name, Until = limit.ResetsAt, Said = result });
                return;
            }

            void Violated(IReadOnlyList<string> paths, string why)
            {
                Append(new ScopeViolation { StepId = step.Id, Attempt = action.Attempt, Paths = paths });
                Append(new StepFinished { StepId = step.Id, Attempt = action.Attempt, Succeeded = false, NoAnswer = noAnswer, StoppedAtTime = ranOut, Result = why });
            }

            // The whole of the task's work counts, not this attempt's alone: a second file in a later attempt is refused too.
            bool Reaches(string made)
            {
                if (!SpecialistDrafting.Is(workflow))
                {
                    return false;
                }

                var changed = Repo.PathsChanged(State.BaseCommit!, made);
                if (SpecialistDrafting.Reaches(changed) is not { } why)
                {
                    return false;
                }

                Violated(SpecialistDrafting.Drafted(changed), $"scope violation: {why}");
                return true;
            }

            // Without its library, what was written there would be left out of the commit without a word.
            if (OtherLibraries() is { } lost)
            {
                Append(new StepFinished { StepId = step.Id, Attempt = action.Attempt, Succeeded = false, Blocked = true, NoAnswer = noAnswer, StoppedAtTime = ranOut, Result = lost });
                return;
            }

            // Before either commit below: what may not be kept is put back, or the attempt fails.
            var changedPaths = Repo.ChangedPaths(worktree);
            var putBack = new List<string>();
            var byCommand = new List<string>();
            while (true)
            {
                var left = tools.LeftByCommands(changedPaths);
                if (left.Ends.Count > 0)
                {
                    Violated(
                        left.Paths,
                        "files left behind by tool calls: " + string.Join("; ", left.Calls.Select(call => $"{call.Tool} (call {call.Call}) left {string.Join(", ", call.Paths.Keys)}"))
                            + ". Salon cannot put these back and keep the rest: " + string.Join("; ", left.Ends.Select(end => $"{end.Key}, as {end.Value}"))
                            + ". Nothing a tool call writes may be kept; the project's .gitignore should cover build and test output.");
                    return;
                }

                var document = PlanDocumentIn(worktree);
                var outside = Outside(step, changedPaths, document);
                var back = left.Paths.Union(outside, StringComparer.Ordinal).ToList();
                if (back.Count == 0)
                {
                    break;
                }

                if (outside.Count > 0 && !MayBePutBack(step, Guarded, outside, document))
                {
                    Violated(outside, $"scope violation: {PlanDocumentChange.Explain(outside, document)}");
                    return;
                }

                var refused = left.Calls.Count > 0 ? "files to be put back" : "scope violation";
                try
                {
                    Repo.PutBack(worktree, back);
                    // Looked at again: an ignore rule put back may uncover files that it hid.
                    changedPaths = Repo.ChangedPaths(worktree);
                }
                catch (Exception e) when (e is GitException or SourceControlException or IOException or UnauthorizedAccessException)
                {
                    Violated(back, $"{refused}: {string.Join(", ", back)}. They could not be put back: {e.Message}");
                    return;
                }

                if (back.Intersect(changedPaths, StringComparer.Ordinal).ToList() is { Count: > 0 } stayed)
                {
                    Violated(back, $"{refused}: {string.Join(", ", back)}. These could not be put back: {string.Join(", ", stayed)}");
                    return;
                }

                putBack.AddRange(back);
                byCommand.AddRange(left.Paths);
            }

            if (putBack.Count > 0)
            {
                Append(new FilesPutBack { StepId = step.Id, Attempt = action.Attempt, Paths = putBack, ByCommand = byCommand });
            }

            var nothingLeft = "";
            if (putBack.Count > 0 && changedPaths.Count == 0)
            {
                var beyond = putBack.Except(byCommand, StringComparer.Ordinal).ToList();
                nothingLeft = byCommand.Count == 0
                    ? $"Everything it wrote was outside where it may write, and salon put it back: {Desk.Paths(beyond)}. "
                    : $"A command wrote {Desk.Paths(byCommand)}, and salon put that back, so the change does not hold it. "
                        + (beyond.Count == 0 ? "" : $"It also put back what was written outside where the step may write: {Desk.Paths(beyond)}. ");
            }

            string? commit = null;
            var asking = succeeded && State.AsksStill(step.Id);
            var stopped = !held && timedOut && !succeeded && step is { Kind: StepKind.Author, WriteScope.Count: > 0 };
            if (stopped || (held && step.Kind == StepKind.Author))
            {
                commit = Repo.CommitAll(worktree, AuthorMessage(step, action.Attempt, held ? " (paused)" : " (stopped at its time)"));
                if (commit is not null && Reaches(commit))
                {
                    return;
                }

                if (commit is not null)
                {
                    Advance(Repo, State.TaskBranch!, commit, head);
                    Check(DriverPoint.AfterCommit, action);
                }
            }
            else if (!held && succeeded)
            {
                commit = Repo.CommitAll(worktree, AuthorMessage(step, action.Attempt));
                if (commit is not null && Reaches(commit))
                {
                    return;
                }

                if (commit is not null)
                {
                    Advance(Repo, State.TaskBranch!, commit, head);
                    Check(DriverPoint.AfterCommit, action);
                }
                else if (!asking && step is { Kind: StepKind.Author, WriteScope.Count: > 0 } && State.Head == State.BaseCommit)
                {
                    succeeded = false;
                    result = $"The step changed nothing, so there is nothing to check or review. {nothingLeft}Its agent ended with: {result}";
                    nothingLeft = "";
                }
            }

            if (nothingLeft.Length > 0)
            {
                result = $"{nothingLeft}Its agent ended with: {result}";
            }

            var files = commit is null
                ? []
                : changedPaths.Select(path => path.Replace('\\', '/')).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

            if (held)
            {
                Append(new StepHeld { StepId = step.Id, Attempt = action.Attempt, Commit = commit, Files = commit is null ? null : files });
                return;
            }

            Append(new StepFinished { StepId = step.Id, Attempt = action.Attempt, Succeeded = succeeded && !asking, Asking = asking, NoAnswer = noAnswer, TimedOut = stopped && commit is not null, StoppedAtTime = ranOut, Commit = commit, Result = result, Files = files });
        }

        /// <summary>
        /// What the provider says of an attempt's run. Where it no longer had the session, so that its agent was told
        /// nothing, that is recorded and the attempt is run once more in a new session, with the whole prompt: what is
        /// said of that run follows, and nothing of the lost one is judged.
        /// </summary>
        private async IAsyncEnumerable<AgentEvent> RunningAsync(
            IAgentProvider provider, StepRequest request, Func<string> whole, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var lost = false;
            await foreach (var e in provider.RunStepAsync(request, cancellationToken))
            {
                lost |= e is AgentSessionLost && request.Session is not null;
                if (!lost)
                {
                    yield return e;
                }
            }

            if (!lost)
            {
                yield break;
            }

            var gone = request.Session!.SessionId;
            var begun = Guid.NewGuid().ToString();
            Append(new StepSessionLost { StepId = request.StepId, Attempt = request.Attempt, Lost = gone, SessionId = begun });
            await RemoveSessionAsync(new(gone, provider.Name));
            await foreach (var e in provider.RunStepAsync(request with { Session = new StepSession(begun, First: true), Prompt = whole() }, cancellationToken))
            {
                yield return e;
            }
        }

        private bool HoldsNow()
        {
            try
            {
                return PausedBy() is not null;
            }
            catch (SalonSetupException)
            {
                // Unreadable pauses hold, so that nothing new starts. The loop reads them again, and stops with the reason.
                return true;
            }
        }

        /// <summary>A step's prompt. A delegated task's says what bounds its writing besides the step's scope.</summary>
        /// <param name="differing">For an author that goes on in its session, the files that differ from what it left; otherwise null.</param>
        private string Prompted(Step step, int attempt, IReadOnlyList<ContextFile> context, string? diffPath, IReadOnlyList<string> offered, ChangeSinceReview? since, IReadOnlyList<BoardPost>? board, IReadOnlyList<string>? listed, IReadOnlyList<Submodule> submodules, IReadOnlyList<string>? differing, bool compressed)
        {
            var authority = State.Specialist is { } specialist ? driver.Delegation(specialist, State.Territory, Guarded).Authority : null;
            // The plan's territory is one of those bounds, and not the step's scope as it is for other tasks.
            var state = authority is null ? State : State with { Territory = null };
            var writable = Reached(step).ToList();
            var inFolder = submodules.Select(s => new PromptSubmodule(s.Path, s.Filled, writable.FirstOrDefault(library => library.Path == s.Path) is { } library
                ? Policy.ProtectedPathsWithLibrary([], library.Path, ConfigAt(library), config.Registered)
                : null)).ToList();
            var prompt = differing is null
                ? PromptBuilder.Build(step, attempt, state, context, diffPath, offered, ToolCommands.CanSelect(config), config, workflow, inWorktree: true, since, board, listed, inFolder)
                : PromptBuilder.BuildContinued(step, attempt, state, context, differing, compressed, offered, ToolCommands.CanSelect(config), config, workflow, inWorktree: true, board, listed, inFolder);
            return authority is null ? prompt : $"{prompt}\n\n{authority.Told()}";
        }

        /// <summary>What a step is answered that asks for an address. The task's own record is given again before anything is numbered.</summary>
        private (string Text, bool Refused) RequestAddress(Step step, int attempt, string kind)
        {
            // A delegated task's step writes a new concept only where every bound on it lets it.
            IReadOnlyList<Step> asking = State.Specialist is not { } specialist
                || driver.Delegation(specialist, State.Territory, Guarded).Authority?.Writes(step, AddressRequests.NewConceptFile(config)) == true
                    ? [step]
                    : [];
            if (AddressRequests.Refusal(kind, asking, config, State.WritesPlan is not null) is { } refusal)
            {
                return (refusal, true);
            }

            if (kind == Addresses.Plan)
            {
                return (State.RewrittenPlans.Count > 1
                    ? $"The plans this task rewrites are {string.Join(", ", State.RewrittenPlans.Select(p => p.Plan))}. The first, {State.RewrittenPlans[0].Plan}, is the lead."
                    : $"The plan this task writes is {State.WritesPlan}.", false);
            }

            if (State.Concept is null)
            {
                try
                {
                    var prefix = Addresses.Parse(State.Address)?.Prefix ?? Addresses.PrefixFor(config.Prefix, Path.GetFileName(driver._repo.MainRootFolder));
                    var (address, uncommitted) = driver.MintConcept(prefix, taskId);
                    Append(new ConceptAddressed { StepId = step.Id, Attempt = attempt, Address = address.ToString(), CatalogueUncommitted = uncommitted });
                }
                catch (Exception e) when (e is CatalogueException or IOException or UnauthorizedAccessException)
                {
                    return ($"No address was given: {e.Message}", true);
                }
            }

            return ($"The new concept's address is {State.Concept}. Its file is docs/salon/concepts/{State.Concept}-<term>.md.", false);
        }

        public void RequireBranchAtHead()
        {
            var head = Repo.ResolveBranch(State.TaskBranch!);
            if (head != State.Head)
            {
                throw new GitException($"Branch '{State.TaskBranch}' was moved outside salon. It is at {head}; the task expects {State.Head}.");
            }
        }

        /// <summary>Writes the summary when the task reaches its final gate or ends before it, and the outcome once a human has ended it.</summary>
        public void Settle()
        {
            var atFinalGate = State.Outcome == TaskOutcome.AwaitingGate && State.CurrentStep == workflow.Steps[^1].Id;
            if (!State.SummaryRecorded && (State.Finished || atFinalGate))
            {
                var text = SummaryWriter.Write(_store.ReadAll(), workflow, ConfigLoader.TryWeights(driver.Limit.MainRoot), config);
                string? commit = null;
                string? mainCommit = null;
                if (State.GivenUp)
                {
                    // A declined task's branch is never merged, so what is committed there is lost to the project.
                    File.WriteAllText(Path.Combine(Directory, "summary.md"), text);
                    mainCommit = CommitDeclinedSummary();
                }
                else if (State.Outcome is TaskOutcome.AwaitingGate or TaskOutcome.Approved)
                {
                    commit = CommitRecord("summary.md", text);
                }
                else if (State.Outcome != TaskOutcome.Rejected)
                {
                    File.WriteAllText(Path.Combine(Directory, "summary.md"), text);
                }

                Append(new SummaryRecorded { Commit = commit, MainCommit = mainCommit });
            }

            var events = _store.ReadAll();
            var decidedNow = false;
            if (State.Finished && !State.OutcomeRecorded && State.Outcome is TaskOutcome.Approved or TaskOutcome.Rejected)
            {
                decidedNow = true;
                var text = OutcomeWriter.Write(events);
                string? commit = null;
                if (State.Outcome == TaskOutcome.Approved)
                {
                    commit = CommitRecord("outcome.md", text);
                }
                else
                {
                    // A rejected branch is not merged, so its records are left here for the human to commit.
                    File.WriteAllText(Path.Combine(Directory, "summary.md"), SummaryWriter.Write(events, workflow, ConfigLoader.TryWeights(driver.Limit.MainRoot), config));
                    File.WriteAllText(Path.Combine(Directory, "outcome.md"), text);
                }

                Append(new OutcomeRecorded { Commit = commit });
            }

            // Only as the outcome is committed: a task approved long since is not merged for being looked at again.
            if (decidedNow && State is { Outcome: TaskOutcome.Approved, OutcomeRecorded: true, Merge: null })
            {
                MergeBack();
            }

            if (State.Finished && (State.GivenUp || State.Outcome != TaskOutcome.Approved))
            {
                driver._planTasks.Drop(Plan, taskId, State.GivenUp || State.Outcome == TaskOutcome.Rejected ? "It was declined." : $"It ended {State.Outcome}.");
            }

            // Recorded again each time a finished task is settled; a step already stranded is not recorded or posted twice.
            if (State.Finished && (State.GivenUp || State.Outcome == TaskOutcome.Rejected) && Addresses.Parse(State.WritesPlan) is { Kind: Addresses.Plan } drafted)
            {
                try
                {
                    StrandedWaits.DraftEnded(Repo, driver._time, driver.Posts, drafted);
                }
                catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException or JsonException)
                {
                    // Left unrecorded: the next time the task is settled tries again.
                }
            }

            if (State is { Finished: true, Tag: null, TaskBranch: { } branch } && (State.GivenUp || State.Outcome == TaskOutcome.Rejected))
            {
                try
                {
                    var head = State.Head ?? Repo.ResolveBranch(branch);
                    var tag = Repo.Tag($"{(State.GivenUp ? BranchTagged.Declined : BranchTagged.Rejected)}{branch}", head);
                    Append(new BranchTagged { Tag = tag, Commit = head });
                }
                catch (Exception e) when (e is GitException or SourceControlException)
                {
                    // Left untagged and unrecorded: the next time the task is settled tries again.
                }
            }
        }

        /// <summary>The commit of the summary in the main checkout; null where none is made, which leaves the file written.</summary>
        private string? CommitDeclinedSummary()
        {
            try
            {
                return Catalogue.MayCommitIn(Repo, Addresses.PrefixFor(config.Prefix, Path.GetFileName(Repo.RootFolder)))
                    ? Repo.CommitMainFile(RecordPath(taskId, "summary.md"), TaskMessage(CommitKind.Summary, TitleText()))
                    : null;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or GitException or SourceControlException)
            {
                return null;
            }
        }

        private string CommitRecord(string fileName, string text)
        {
            var relative = RecordPath(taskId, fileName);
            var branch = State.TaskBranch!;
            var head = Repo.ResolveBranch(branch);

            // Cut off between this commit and its event: the record is already on the branch.
            if (head != State.Head && Repo.IsSalonChildOf(head, State.Head!) && Repo.FileExistsAt(head, relative))
            {
                return head;
            }

            RequireBranchAtHead();

            var worktree = Repo.AddWorkingCopy(Path.Combine(WorktreeRoot, $"record-{Guid.NewGuid():N}"[..15]), head);
            try
            {
                var full = Path.Combine(worktree.Folder, relative);
                System.IO.Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                File.WriteAllText(full, text);
                var kind = fileName == "outcome.md" ? CommitKind.Outcome : CommitKind.Summary;
                var commit = Repo.CommitFile(worktree, relative, TaskMessage(kind, TitleText()));
                Advance(Repo,branch, commit, head);
                return commit;
            }
            finally
            {
                Repo.RemoveWorkingCopy(worktree.Folder);
            }
        }

        private static void RemoveIfEmpty(string directory)
        {
            // Another task shares these folders and may remove or fill one at any moment.
            try
            {
                if (System.IO.Directory.Exists(directory) && !System.IO.Directory.EnumerateFileSystemEntries(directory).Any())
                {
                    System.IO.Directory.Delete(directory);
                }
            }
            catch (IOException)
            {
            }
        }

        private void Check(DriverPoint point, RunStep action)
        {
            if (driver.Probe?.Invoke(point, action.Step.Id, action.Attempt) == true)
            {
                throw new DriverInterruptedException();
            }
        }
    }
}
