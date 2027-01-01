using System.Collections.Concurrent;
using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine;

// What is made for a repository's folder or for one run. A factory holds what the program registered, so a
// registration that is replaced reaches everything its factories make.

public sealed class TaskArchiveFactory(ISourceControl sourceControl)
{
    public TaskArchive For(string repositoryRoot) => new(repositoryRoot, sourceControl);
}

/// <summary>
/// Makes readers of repositories (<see cref="RepositoryReader"/>). All readers of one repository, known by its main
/// checkout whichever folder of it was opened, share what its commits answer, so one factory serves the whole program.
/// </summary>
public sealed class ReadingRepositoryFactory(ISourceControl sourceControl)
{
    private readonly ConcurrentDictionary<string, CommitAnswers> _commits =
        new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    public RepositoryReader Reader() => new(sourceControl, main => _commits.GetOrAdd(main, _ => new CommitAnswers()));
}

public sealed class CatalogueFactory(ISourceControl sourceControl)
{
    public Catalogue For(string mainCheckout, string prefix) => new(mainCheckout, prefix, sourceControl);
}

public sealed class SpendingLimitFactory(ISourceControl sourceControl, TimeProvider time)
{
    /// <summary>Counts the repository's tasks alone.</summary>
    public SpendingLimit For(string repositoryRoot, string? mainRoot = null) =>
        new(repositoryRoot, sourceControl, time, deskFolder: null, allowedFile: null, plansFolder: null, specialists: null) { MainRoot = mainRoot ?? repositoryRoot };

    /// <summary><see cref="For"/>, remembering what each log came to: for one who counts a plan over and over.</summary>
    public SpendingLimit Remembering(string repositoryRoot) =>
        new(repositoryRoot, sourceControl, time, deskFolder: null, allowedFile: null, plansFolder: null, specialists: null) { Remembers = true };

    /// <summary>The limit of the repository a folder is in, on this machine: its Desk is counted when it is on the machine's list.</summary>
    public SpendingLimit OfFolder(string folder, string? dataFolder)
    {
        var repository = SourceRepositories.OpenOrThrow(sourceControl, folder);
        var (repositoryRoot, mainRoot) = (repository.RootFolder, repository.MainRootFolder);
        if (dataFolder is null)
        {
            return For(repositoryRoot, mainRoot);
        }

        string? key = null;
        try
        {
            var root = Path.GetFullPath(repositoryRoot);
            key = new RepositoryList(dataFolder, sourceControl).Read().FirstOrDefault(r => string.Equals(Path.GetFullPath(r.Path), root, StringComparison.OrdinalIgnoreCase))?.Key;
        }
        catch (RepositoryListException)
        {
        }

        // A listed repository is its own main checkout: the list takes no worktree.
        return key is null
            ? new SpendingLimit(repositoryRoot, sourceControl, time, deskFolder: null, Path.Combine(dataFolder, SpendingLimit.AllowedFileName), plansFolder: null, new SpecialistFolders(dataFolder, Repository: null)) { MainRoot = mainRoot }
            : Listed(dataFolder, key, repositoryRoot);
    }

    /// <summary>
    /// For counting a repository's plans over and over: their tasks and, given salon's data folder, their owners.
    /// It remembers what each log came to.
    /// </summary>
    public SpendingLimit ForPlans(string repositoryRoot, string? dataFolder, string key) =>
        new(repositoryRoot, sourceControl, time, deskFolder: null, allowedFile: null, plansFolder: dataFolder is null ? null : PlanNoteFile.Folder(dataFolder, key), specialists: null) { Remembers = true };

    /// <summary>For reading what a period allows a repository, without counting what it spent.</summary>
    public SpendingLimit Allowing(string dataFolder, string repositoryRoot) =>
        new(repositoryRoot, sourceControl, time, deskFolder: null, Path.Combine(dataFolder, SpendingLimit.AllowedFileName), plansFolder: null, specialists: null);

    /// <summary>The limit of a repository on the machine's list, by its key there.</summary>
    public SpendingLimit Listed(string dataFolder, string repository, string repositoryRoot) =>
        Listed(dataFolder, repository, repositoryRoot, remembers: false);

    /// <summary><see cref="Listed(string, string, string)"/>, remembering what each log came to.</summary>
    public SpendingLimit ListedRemembering(string dataFolder, string repository, string repositoryRoot) =>
        Listed(dataFolder, repository, repositoryRoot, remembers: true);

    private SpendingLimit Listed(string dataFolder, string repository, string repositoryRoot, bool remembers) =>
        new(repositoryRoot, sourceControl, time, DeskRoom.Folder(dataFolder, repository), Path.Combine(dataFolder, SpendingLimit.AllowedFileName), PlanNoteFile.Folder(dataFolder, repository), new SpecialistFolders(dataFolder, repository)) { Remembers = remembers };
}

/// <summary>
/// Makes what keeps plans' branches up. All made for one repository, known by its main checkout, share the merges
/// already asked about (<see cref="KeptMerges"/>), so one factory serves the whole program.
/// </summary>
public sealed class PlanBranchesFactory
{
    private readonly ConcurrentDictionary<string, KeptMerges> _merges =
        new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    private readonly TimeProvider _time;
    private readonly ICommandRunner _runner;
    private readonly GateQuoting _quoting;
    private readonly IMachineReadings _readings;
    private readonly BoardPosts _posts;

    private readonly PausesMaker _pauses;
    private readonly LookSweep _looks;
    private readonly MergeQueuesMaker _mergeQueues;

    internal PlanBranchesFactory(
        TimeProvider time, ICommandRunner runner, GateQuoting quoting, IMachineReadings readings, BoardPosts posts, PausesMaker pauses, LookSweep looks,
        MergeQueuesMaker mergeQueues)
    {
        _mergeQueues = mergeQueues;
        _looks = looks;
        _posts = posts;
        _pauses = pauses;
        _readings = readings;
        _time = time;
        _runner = runner;
        _quoting = quoting;
    }

    /// <param name="holdsGates"><see cref="PlanBranches.HoldsGates"/>.</param>
    public PlanBranches For(IRepository repository, IResourceQueue? resources, string? dataFolder, bool holdsGates = false) =>
        new(repository, _time, _quoting, _runner, _readings, _posts, _looks, _merges.GetOrAdd(repository.MainRootFolder, _ => new KeptMerges()),
            resources, dataFolder, dataFolder is null ? null : _pauses(dataFolder), dataFolder is null ? null : _mergeQueues(dataFolder)) { HoldsGates = holdsGates };
}

public sealed class ConversationHostFactory(TimeProvider time)
{
    public ConversationHost For(IAgentProvider? provider, IToolServer? toolServer = null) => new(provider, time, toolServer);
}

public sealed class RunningTasksFactory(ISourceControl sourceControl, TaskArchiveFactory archives)
{
    public RunningTasks For(string repositoryRoot) => new(repositoryRoot, sourceControl, archives);
}

public sealed class RetryWaitsFactory(TaskArchiveFactory archives, ProposalWaitsFactory proposals)
{
    /// <summary>The waits of approved Desk proposals, which the server follows beside the waits of tasks.</summary>
    public ProposalWaitsFactory Proposals => proposals;

    /// <summary>A repository's task states, which the server makes once and hands to all that ask about its tasks in its rounds.</summary>
    public TaskStates States(string repositoryRoot) => new(repositoryRoot, archives);

    public RetryWaits For(TaskStates tasks) => new(tasks);
}

public sealed class ForkHoldsFactory(
    TaskArchiveFactory archives, PauseChecksFactory pauses, SpendingLimitFactory spending, ISourceControl sourceControl, TimeProvider time)
{
    /// <summary>For a caller outside the registrations, which makes the pieces the registrations would.</summary>
    public static ForkHoldsFactory Of(ISourceControl sourceControl, TimeProvider time)
    {
        var archives = new TaskArchiveFactory(sourceControl);
        return new ForkHoldsFactory(archives, new PauseChecksFactory(sourceControl, archives, folder => new PauseFile(folder)),
            new SpendingLimitFactory(sourceControl, time), sourceControl, time);
    }

    public ForkHolds For(string dataFolder, string repository, string repositoryRoot) =>
        For(dataFolder, repository, repositoryRoot, new TaskStates(repositoryRoot, archives));

    public ForkHolds For(string dataFolder, string repository, string repositoryRoot, TaskStates tasks) =>
        new(dataFolder, repository, repositoryRoot, archives, pauses, spending, sourceControl, time, tasks);

    /// <summary>The forks of a checkout the machine lists; null for one it does not, which has no conversation.</summary>
    public ForkHolds? OfListed(string dataFolder, string repositoryRoot)
    {
        var root = Path.GetFullPath(repositoryRoot);
        try
        {
            return new RepositoryList(dataFolder, sourceControl).Read()
                .FirstOrDefault(r => string.Equals(Path.GetFullPath(r.Path), root, StringComparison.OrdinalIgnoreCase)) is { } listed
                    ? For(dataFolder, listed.Key, repositoryRoot)
                    : null;
        }
        catch (RepositoryListException e)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, $"Whether a fork holds work cannot be read: {e.Message}");
        }
    }
}

public sealed class ProposalWaitsFactory(
    TaskArchiveFactory archives, ISourceControl sourceControl, OutsideMet outside, LandedWork landedWork, ForkHoldsFactory forks)
{
    /// <summary>What forks hold, which the server asks in the same rounds.</summary>
    public ForkHoldsFactory Holds => forks;

    /// <summary>The closing of the Desk's overtaken drafts, which the server does in the same rounds.</summary>
    public DraftClosings Drafts(string dataFolder, string repository, string repositoryRoot, ISourceControl reader, SpendingLimitFactory spending, TimeProvider time, TaskStates tasks) =>
        new(dataFolder, repository, repositoryRoot, tasks, reader, spending, time);

    /// <summary>The news that work an open fork is about has ended, which the server tells in the same rounds.</summary>
    public ForkNews Forks(string dataFolder, string repository, string repositoryRoot, ISourceControl reader, TimeProvider time, TaskStates tasks) =>
        new(dataFolder, repository, repositoryRoot, For(dataFolder, repository, repositoryRoot, reader, tasks), new SpecialistEvents(dataFolder, landedWork), sourceControl, time);

    /// <summary>For a caller outside the registrations, which makes the pieces the registrations would.</summary>
    public static ProposalWaitsFactory Of(ISourceControl sourceControl, TimeProvider time)
    {
        var (archives, landedWork) = (new TaskArchiveFactory(sourceControl), new LandedWork());
        return new ProposalWaitsFactory(archives, sourceControl, new OutsideMet(archives, landedWork), landedWork,
            ForkHoldsFactory.Of(sourceControl, time));
    }

    public ProposalWaits For(string dataFolder, string repository, string repositoryRoot) =>
        For(dataFolder, repository, repositoryRoot, sourceControl, new TaskStates(repositoryRoot, archives));

    /// <summary>The waits as the server's rounds follow them, which ask their reading questions of <paramref name="reading"/>.</summary>
    public ProposalWaits For(string dataFolder, string repository, string repositoryRoot, ISourceControl reading, TaskStates tasks) =>
        new(dataFolder, repository, repositoryRoot, tasks, reading, outside, forks.For(dataFolder, repository, repositoryRoot, tasks));
}

public sealed class LimitResetsFactory
{
    public LimitResets For(TaskStates tasks) => new(tasks);
}

public sealed class StalledTasksFactory
{
    public StalledTasks For(string repositoryRoot, TaskStates tasks, Func<string, bool>? gone = null) => new(repositoryRoot, tasks, gone);
}

public sealed class OwnerNewsFactory(
    ISourceControl sourceControl, TimeProvider time, TaskArchiveFactory archives, ConversationHostFactory hosts, SpendingLimitFactory spending,
    PlanChanges changes, PlanBudgets budgets, PauseChecksFactory pauses, LandedWork landedWork, ProposalWaitsFactory waits,
    ReadingRepositoryFactory readers, SpecialistObservations observations, SampleDraws samples, FollowUpMarks followUps)
{
    /// <summary>News used alone, which forgets what it read at each call, until a server's rounds take it on.</summary>
    public OwnerNews For(string dataFolder, string repository, string repositoryRoot) =>
        new(dataFolder, repository, repositoryRoot, sourceControl, readers.Reader(), time, archives, hosts, spending, changes, budgets, pauses, landedWork, waits, observations, samples, followUps);
}

public sealed class PlanSchedulerFactory(
    ISourceControl sourceControl, TimeProvider time, RunningTasksFactory running, PlanBranchesFactory branches,
    PlanTasks planTasks, PlanLandings landings, OutsideMet outside, ReadingRepositoryFactory readers, MergeQueuesMaker mergeQueues)
{
    /// <summary>A reader for the rounds of one server, which makes it forget as each round begins and after each act.</summary>
    public RepositoryReader Reader() => readers.Reader();

    /// <summary>A scheduler used alone, which forgets what it read at each look.</summary>
    /// <param name="counting">What counts what a plan has used of its budget, given the main checkout's folder.</param>
    public PlanScheduler For(string folder, Func<IResourceQueue?>? resources, string? dataFolder, Func<string, SpendingLimit> counting) =>
        new(folder, sourceControl, readers.Reader(), forgets: true, new PlanStates(), time, running, branches, planTasks, landings, outside, resources, dataFolder, counting, Queues(dataFolder));

    /// <summary>
    /// A scheduler of a server's rounds, which reads through their reader and leaves it to the server to begin each
    /// round. The <paramref name="states"/> are those the repository's owners' news is given.
    /// </summary>
    public PlanScheduler For(
        string folder, Func<IResourceQueue?>? resources, string? dataFolder, Func<string, SpendingLimit> counting, RepositoryReader rounds, PlanStates states) =>
        new(folder, sourceControl, rounds, forgets: false, states, time, running, branches, planTasks, landings, outside, resources, dataFolder, counting, Queues(dataFolder));

    private IMergeQueues? Queues(string? dataFolder) => dataFolder is null ? null : mergeQueues(dataFolder);
}

public sealed class DeskRoomFactory(ISourceControl sourceControl, TimeProvider time, TaskArchiveFactory archives, CatalogueFactory catalogues, SpendingLimitFactory spending, PausesMaker pauses, LandedWork landedWork, ProposalWaitsFactory waits, ReadingRepositoryFactory readers, TaskRecordsFactory records, PlanMarksDone marks)
{
    public DeskRoom For(string dataFolder, string repository, string repositoryRoot, IReadOnlyList<string> workflows, string model, SalonConfig? config = null) =>
        new(dataFolder, repository, repositoryRoot, workflows, model, sourceControl, time, archives, catalogues, spending, pauses, landedWork, waits.For(dataFolder, repository, repositoryRoot), readers.Reader(), records, marks, config);
}

public sealed class OwnerRoomFactory(ISourceControl sourceControl, TimeProvider time, TaskArchiveFactory archives, SpendingLimitFactory spending, GateShowing gates, PausesMaker pauses)
{
    /// <exception cref="SalonSetupException">The plan is not approved: it has no owner.</exception>
    public OwnerRoom For(string dataFolder, string repository, string repositoryRoot, Address plan, string model, SalonConfig? config = null) =>
        new(dataFolder, repository, repositoryRoot, plan, model, sourceControl, time, archives, spending, gates, pauses(dataFolder), config);
}

public sealed class SpecialistRoomFactory(
    ISourceControl sourceControl, TimeProvider time, SpendingLimitFactory spending, CatalogueFactory catalogues, PauseChecksFactory pauses,
    LandedWork landedWork, LandedPieces landedPieces, ReadingRepositoryFactory readers, ProposalWaitsFactory waits, SampleDraws samples)
{
    /// <exception cref="SalonSetupException">Nothing may run on the Specialist on this machine.</exception>
    /// <param name="workflows">The repository's workflows by name, as a Desk is given them.</param>
    /// <param name="launching">How the Specialist's tasks are started; null where nothing here can start a process.</param>
    public SpecialistRoom For(string dataFolder, string repository, string repositoryRoot, string name, IReadOnlyList<string> workflows, string model, SalonConfig? config = null, SpecialistLaunching? launching = null) =>
        new(dataFolder, repository, repositoryRoot, name, workflows, model, sourceControl, time, config, launching, spending.Listed(dataFolder, repository, repositoryRoot), catalogues,
            pauses.For(dataFolder, repositoryRoot), landedWork, landedPieces, readers.Reader(), waits.For(dataFolder, repository, repositoryRoot), samples);
}

internal sealed class StepToolsFactory(ISourceControl sourceControl)
{
    public StepTools For(
        SalonConfig config,
        Step step,
        int attempt,
        WorkingCopy worktree,
        IRepository repository,
        TimeSpan timeout,
        Func<IReadOnlyList<string>, IReadOnlyList<string>> outsideScope,
        Func<TaskEvent, TaskEvent> append,
        ICommandRunner runner,
        TimeProvider time,
        IPageLooker looker,
        Action? afterStarted,
        bool naming,
        bool commands,
        IResourceQueue? resources,
        Func<bool> head,
        string taskId,
        string? planNotes,
        string? scratch,
        bool asking,
        PlanDocumentChange? planDocument,
        bool followUps,
        int fetched,
        int reported,
        string description,
        WebSearcher searcher,
        int searched,
        string? searchKey,
        IReadOnlyCollection<string> found,
        IReadOnlyList<string> sourceSteps,
        StepChecks runChecks,
        Func<IReadOnlySet<string>> spared,
        Func<long>? budget = null,
        StepFiles? files = null,
        Func<string, (string Text, bool Refused)>? address = null,
        Func<string>? definition = null,
        IReadOnlyList<Submodule>? submodules = null,
        StepLibraries? libraries = null) =>
        new(config, step, attempt, worktree, repository, timeout, outsideScope, append, sourceControl, libraries: libraries,
            head: head, afterStarted: afterStarted, naming: naming, commands: commands, resources: resources, taskId: taskId, runner: runner, time: time,
            planNotes: planNotes, looker: looker, scratch: scratch, asking: asking, planDocument: planDocument, fetched: fetched, reported: reported,
            description: description, budget: budget, files: files, address: address, definition: definition,
            searcher: searcher, searched: searched, searchKey: searchKey, found: found, sourceSteps: sourceSteps, submodules: submodules, runChecks: runChecks, spared: spared, followUps: followUps);
}

public sealed class DriverFactory
{
    private readonly ISourceControl _sourceControl;
    private readonly TimeProvider _time;
    private readonly SpendingLimitFactory _spending;
    private readonly TaskArchiveFactory _archives;
    private readonly CatalogueFactory _catalogues;
    private readonly RunningTasksFactory _running;
    private readonly StepToolsFactory _tools;
    private readonly ICommandRunner _runner;
    private readonly IPageLooker _looker;
    private readonly PlanTasks _planTasks;
    private readonly PlanNoteFolders _noteFolders;
    private readonly IMachineReadings _readings;
    private readonly PausesMaker _pauses;
    private readonly IProcessEnder _processes;
    private readonly TaskRecordsFactory _records;
    private readonly LookSweep _looks;
    private readonly ForkHoldsFactory _forks;
    private readonly MergeQueuesMaker _mergeQueues;

    internal DriverFactory(
        ISourceControl sourceControl, TimeProvider time, SpendingLimitFactory spending, TaskArchiveFactory archives,
        CatalogueFactory catalogues, RunningTasksFactory running, StepToolsFactory tools, ICommandRunner runner, IPageLooker looker,
        PlanTasks planTasks, PlanNoteFolders noteFolders, IMachineReadings readings, PausesMaker pauses, IProcessEnder processes, TaskRecordsFactory records, LookSweep looks,
        ForkHoldsFactory forks, MergeQueuesMaker mergeQueues)
    {
        _mergeQueues = mergeQueues;
        _looks = looks;
        _forks = forks;
        _records = records;
        _processes = processes;
        _pauses = pauses;
        _readings = readings;
        _planTasks = planTasks;
        _noteFolders = noteFolders;
        _sourceControl = sourceControl;
        _time = time;
        _spending = spending;
        _archives = archives;
        _catalogues = catalogues;
        _running = running;
        _tools = tools;
        _runner = runner;
        _looker = looker;
    }

    /// <param name="searchKey">The search service's key, or null where none is set. A step that holds <c>search</c> then does not run.</param>
    /// <exception cref="GitException">The folder is in no repository.</exception>
    public Driver For(string repositoryPath, IAgentProvider provider, IResourceQueue? resources, string? dataFolder, string? searchKey, IToolServer? toolServer = null) =>
        new(repositoryPath, provider, _sourceControl, _time, toolServer, _spending, _archives, _catalogues, _running, _tools, _runner, _looker, _planTasks, _noteFolders, _readings, resources, dataFolder, dataFolder is null ? null : _pauses(dataFolder), _processes, searchKey, _records, _looks, _forks, dataFolder is null ? null : _mergeQueues(dataFolder));
}
