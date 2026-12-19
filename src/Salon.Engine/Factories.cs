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

public sealed class CatalogueFactory(ISourceControl sourceControl)
{
    public Catalogue For(string mainCheckout, string prefix) => new(mainCheckout, prefix, sourceControl);
}

public sealed class SpendingLimitFactory(ISourceControl sourceControl, TimeProvider time)
{
    /// <summary>Counts the repository's tasks alone.</summary>
    public SpendingLimit For(string repositoryRoot, string? mainRoot = null) =>
        new(repositoryRoot, sourceControl, time, deskFolder: null, allowedFile: null, plansFolder: null, specialists: null) { MainRoot = mainRoot ?? repositoryRoot };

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
        new(repositoryRoot, sourceControl, time, DeskRoom.Folder(dataFolder, repository), Path.Combine(dataFolder, SpendingLimit.AllowedFileName), PlanNoteFile.Folder(dataFolder, repository), new SpecialistFolders(dataFolder, repository));
}

public sealed class PlanBranchesFactory
{
    private readonly TimeProvider _time;
    private readonly ICommandRunner _runner;
    private readonly GateQuoting _quoting;
    private readonly IMachineReadings _readings;

    internal PlanBranchesFactory(TimeProvider time, ICommandRunner runner, GateQuoting quoting, IMachineReadings readings)
    {
        _readings = readings;
        _time = time;
        _runner = runner;
        _quoting = quoting;
    }

    /// <param name="holdsGates"><see cref="PlanBranches.HoldsGates"/>.</param>
    public PlanBranches For(IRepository repository, IResourceQueue? resources, string? dataFolder, bool holdsGates = false) =>
        new(repository, _time, _quoting, _runner, _readings, resources, dataFolder) { HoldsGates = holdsGates };
}

public sealed class ConversationHostFactory(TimeProvider time)
{
    public ConversationHost For(IAgentProvider? provider, IToolServer? toolServer = null) => new(provider, time, toolServer);
}

public sealed class RunningTasksFactory(ISourceControl sourceControl, TaskArchiveFactory archives)
{
    public RunningTasks For(string repositoryRoot) => new(repositoryRoot, sourceControl, archives);
}

public sealed class RetryWaitsFactory(TaskArchiveFactory archives)
{
    public RetryWaits For(string repositoryRoot) => new(repositoryRoot, archives);
}

public sealed class LimitResetsFactory(TaskArchiveFactory archives)
{
    public LimitResets For(string repositoryRoot) => new(repositoryRoot, archives);
}

public sealed class StalledTasksFactory(TaskArchiveFactory archives)
{
    public StalledTasks For(string repositoryRoot, Func<string, bool>? gone = null) => new(repositoryRoot, archives, gone);
}

public sealed class OwnerNewsFactory(
    ISourceControl sourceControl, TimeProvider time, TaskArchiveFactory archives, ConversationHostFactory hosts, SpendingLimitFactory spending,
<<<<<<< 74543a512f9430820ec5918dbb01057affc07f8d
    PlanChanges changes, PlanBudgets budgets, PauseChecksFactory pauses)
{
    public OwnerNews For(string dataFolder, string repository, string repositoryRoot) =>
        new(dataFolder, repository, repositoryRoot, sourceControl, time, archives, hosts, spending, changes, budgets, pauses);
=======
    PlanChanges changes, PlanBudgets budgets, LandedWork landedWork)
{
    public OwnerNews For(string dataFolder, string repository, string repositoryRoot) =>
        new(dataFolder, repository, repositoryRoot, sourceControl, time, archives, hosts, spending, changes, budgets, landedWork);
>>>>>>> 14b74929cef18dc3d437c1f899664db62ad99be4
}

public sealed class PlanSchedulerFactory(
    ISourceControl sourceControl, TimeProvider time, RunningTasksFactory running, PlanBranchesFactory branches,
    PlanTasks planTasks, PlanLandings landings, OutsideMet outside)
{
    /// <param name="counting">What counts what a plan has used of its budget, given the main checkout's folder.</param>
    public PlanScheduler For(string folder, Func<IResourceQueue?>? resources, string? dataFolder, Func<string, SpendingLimit> counting) =>
        new(folder, sourceControl, time, running, branches, planTasks, landings, outside, resources, dataFolder, counting);
}

public sealed class DeskRoomFactory(ISourceControl sourceControl, TimeProvider time, TaskArchiveFactory archives, CatalogueFactory catalogues, SpendingLimitFactory spending, LandedWork landedWork)
{
    public DeskRoom For(string dataFolder, string repository, string repositoryRoot, IReadOnlyList<string> workflows, string model, SalonConfig? config = null) =>
        new(dataFolder, repository, repositoryRoot, workflows, model, sourceControl, time, archives, catalogues, spending, landedWork, config);
}

public sealed class OwnerRoomFactory(ISourceControl sourceControl, TaskArchiveFactory archives, SpendingLimitFactory spending, GateShowing gates)
{
    /// <exception cref="SalonSetupException">The plan is not approved: it has no owner.</exception>
    public OwnerRoom For(string dataFolder, string repository, string repositoryRoot, Address plan, string model, SalonConfig? config = null) =>
        new(dataFolder, repository, repositoryRoot, plan, model, sourceControl, archives, spending, gates, config);
}

<<<<<<< 74543a512f9430820ec5918dbb01057affc07f8d
public sealed class SpecialistRoomFactory(
    ISourceControl sourceControl, TimeProvider time, SpendingLimitFactory spending, CatalogueFactory catalogues, PauseChecksFactory pauses)
=======
public sealed class SpecialistRoomFactory(ISourceControl sourceControl, TimeProvider time, SpendingLimitFactory spending, CatalogueFactory catalogues, LandedWork landedWork)
>>>>>>> 14b74929cef18dc3d437c1f899664db62ad99be4
{
    /// <exception cref="SalonSetupException">Nothing may run on the Specialist on this machine.</exception>
    /// <param name="launching">How the Specialist's tasks are started; null where nothing here can start a process.</param>
    public SpecialistRoom For(string dataFolder, string repository, string repositoryRoot, string name, string model, SalonConfig? config = null, SpecialistLaunching? launching = null) =>
<<<<<<< 74543a512f9430820ec5918dbb01057affc07f8d
        new(dataFolder, repository, repositoryRoot, name, model, sourceControl, time, config, launching, spending.Listed(dataFolder, repository, repositoryRoot), catalogues,
            pauses.For(dataFolder, repositoryRoot));
=======
        new(dataFolder, repository, repositoryRoot, name, model, sourceControl, time, config, launching, spending.Listed(dataFolder, repository, repositoryRoot), catalogues, landedWork);
>>>>>>> 14b74929cef18dc3d437c1f899664db62ad99be4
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
        string taskId,
        string? planNotes,
        string? scratch,
        bool asking,
        PlanDocumentChange? planDocument,
        int fetched,
        int reported,
        string description,
        Func<long>? budget = null,
        StepFiles? files = null,
        Func<string, (string Text, bool Refused)>? address = null,
        Func<string>? definition = null) =>
        new(config, step, attempt, worktree, repository, timeout, outsideScope, append, sourceControl,
            afterStarted: afterStarted, naming: naming, commands: commands, resources: resources, taskId: taskId, runner: runner, time: time,
            planNotes: planNotes, looker: looker, scratch: scratch, asking: asking, planDocument: planDocument, fetched: fetched, reported: reported,
            description: description, budget: budget, files: files, address: address, definition: definition);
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

    internal DriverFactory(
        ISourceControl sourceControl, TimeProvider time, SpendingLimitFactory spending, TaskArchiveFactory archives,
        CatalogueFactory catalogues, RunningTasksFactory running, StepToolsFactory tools, ICommandRunner runner, IPageLooker looker,
        PlanTasks planTasks, PlanNoteFolders noteFolders, IMachineReadings readings, PausesMaker pauses)
    {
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

    /// <exception cref="GitException">The folder is in no repository.</exception>
    public Driver For(string repositoryPath, IAgentProvider provider, IResourceQueue? resources, string? dataFolder, IToolServer? toolServer = null) =>
        new(repositoryPath, provider, _sourceControl, _time, toolServer, _spending, _archives, _catalogues, _running, _tools, _runner, _looker, _planTasks, _noteFolders, _readings, resources, dataFolder, dataFolder is null ? null : _pauses(dataFolder));
}
