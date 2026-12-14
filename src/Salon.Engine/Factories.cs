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
    public SpendingLimit For(string repositoryRoot, string? mainRoot = null) => new(repositoryRoot, sourceControl, time) { MainRoot = mainRoot ?? repositoryRoot };

    /// <summary><see cref="SpendingLimit.Listed"/>.</summary>
    public SpendingLimit Listed(string dataFolder, string repository, string repositoryRoot) =>
        SpendingLimit.Listed(dataFolder, repository, repositoryRoot, sourceControl, time);
}

public sealed class PlanBranchesFactory
{
    private readonly ISourceControl _sourceControl;
    private readonly TimeProvider _time;
    private readonly ICommandRunner _runner;

    internal PlanBranchesFactory(ISourceControl sourceControl, TimeProvider time, ICommandRunner runner)
    {
        _sourceControl = sourceControl;
        _time = time;
        _runner = runner;
    }

    /// <param name="holdsGates"><see cref="PlanBranches.HoldsGates"/>.</param>
    public PlanBranches For(IRepository repository, bool holdsGates = false) =>
        new(repository, _sourceControl, _time) { Commands = _runner, HoldsGates = holdsGates };
}

public sealed class ConversationHostFactory(TimeProvider time)
{
    public ConversationHost For(IAgentProvider? provider = null, IToolServer? toolServer = null) => new(provider, time, toolServer);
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
    PlanChanges changes, PlanBudgets budgets)
{
    public OwnerNews For(string dataFolder, string repository, string repositoryRoot) =>
        new(dataFolder, repository, repositoryRoot, sourceControl, time, archives, hosts, spending, changes, budgets);
}

public sealed class PlanSchedulerFactory(
    ISourceControl sourceControl, TimeProvider time, RunningTasksFactory running, PlanBranchesFactory branches, SpendingLimitFactory spending,
    PlanTasks planTasks, PlanLandings landings, OutsideMet outside)
{
    public PlanScheduler For(string folder) => new(folder, sourceControl, time, running, branches, spending, planTasks, landings, outside);
}

public sealed class DeskRoomFactory(ISourceControl sourceControl, TaskArchiveFactory archives, CatalogueFactory catalogues, SpendingLimitFactory spending)
{
    public DeskRoom For(string dataFolder, string repository, string repositoryRoot, IReadOnlyList<string> workflows, string model, SalonConfig? config = null) =>
        new(dataFolder, repository, repositoryRoot, workflows, model, sourceControl, archives, catalogues, spending, config);
}

public sealed class OwnerRoomFactory(ISourceControl sourceControl, TaskArchiveFactory archives, SpendingLimitFactory spending)
{
    /// <exception cref="SalonSetupException">The plan is not approved: it has no owner.</exception>
    public OwnerRoom For(string dataFolder, string repository, string repositoryRoot, Address plan, string model, SalonConfig? config = null) =>
        new(dataFolder, repository, repositoryRoot, plan, model, sourceControl, archives, spending, config);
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
        int reported) =>
        new(config, step, attempt, worktree, repository, timeout, outsideScope, append, sourceControl,
            afterStarted: afterStarted, naming: naming, commands: commands, resources: resources, taskId: taskId, runner: runner,
            planNotes: planNotes, looker: looker, scratch: scratch, asking: asking, planDocument: planDocument, fetched: fetched, reported: reported);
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

    internal DriverFactory(
        ISourceControl sourceControl, TimeProvider time, SpendingLimitFactory spending, TaskArchiveFactory archives,
        CatalogueFactory catalogues, RunningTasksFactory running, StepToolsFactory tools, ICommandRunner runner, IPageLooker looker,
        PlanTasks planTasks, PlanNoteFolders noteFolders)
    {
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
    public Driver For(string repositoryPath, IAgentProvider provider, IToolServer? toolServer = null) =>
        new(repositoryPath, provider, _sourceControl, _time, toolServer, _spending, _archives, _catalogues, _running, _tools, _runner, _looker, _planTasks, _noteFolders);
}
