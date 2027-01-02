using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>What the server has done for plans and waiting tasks by itself.</summary>
public interface IPlanCommands
{
    /// <summary>
    /// Follows the wait of a task of no plan for the task at <paramref name="after"/>, in the listed repository of
    /// that key: it is brought up to date and retried, or its wait is ended with the reason.
    /// </summary>
    Task<CommandOutcome> FollowWaitAsync(string repository, string taskId, string after) =>
        Task.FromResult(new CommandOutcome(false, "No wait can be followed here."));

    /// <summary>Starts the task of an approved proposal whose awaited work has merged, in the listed repository of that key.</summary>
    Task<CommandOutcome> StartWaitingProposalAsync(string repository, string proposalId) =>
        Task.FromResult(new CommandOutcome(false, "No waiting proposal can be started here."));

    /// <summary>Holds a waiting proposal whose awaited work ended unmerged, and tells its proposer, in the listed repository of that key.</summary>
    Task<CommandOutcome> HoldWaitingProposalAsync(string repository, string proposalId, string awaited, string why) =>
        Task.FromResult(new CommandOutcome(false, "No waiting proposal can be held here."));

    /// <summary>Starts a task for a ready step of an approved plan, in the listed repository of that key.</summary>
    Task<CommandOutcome> StartStepAsync(string repository, StepToStart step);

    /// <summary>Has an escalated task of the listed repository of that key run its failed work again.</summary>
    Task<CommandOutcome> RetryTaskAsync(string repository, string taskId, string note) =>
        Task.FromResult(new CommandOutcome(false, "No task can be retried here."));

    /// <summary>Brings an escalated task of a plan up to date with the plan's branch, in the listed repository of that key.</summary>
    Task<CommandOutcome> UpdateTaskAsync(string repository, string taskId) =>
        Task.FromResult(new CommandOutcome(false, "No task can be brought up to date here."));

    /// <summary>Adds to the budget of a task that stopped at it, and has it go on, in the listed repository of that key.</summary>
    Task<CommandOutcome> AddBudgetAsync(string repository, string taskId, long tokens) =>
        Task.FromResult(new CommandOutcome(false, "No task's budget can be added to here."));

    /// <summary>Has a task that stopped go on, in the listed repository of that key.</summary>
    Task<CommandOutcome> ResumeTaskAsync(string repository, string taskId) =>
        Task.FromResult(new CommandOutcome(false, "No task can be resumed here."));

    /// <summary>
    /// Runs the branch checks of a merged task of the listed repository of that key, as <c>salon merge</c> does.
    /// </summary>
    Task<CommandOutcome> MergeTaskAsync(string repository, string taskId) =>
        Task.FromResult(new CommandOutcome(false, "No task's merge can be checked here."));

    /// <summary>Gives the Desk of the listed repository of that key its turns on what was said to it, in a process of its own.</summary>
    Task<CommandOutcome> DeskTurnAsync(string repository) =>
        Task.FromResult(new CommandOutcome(false, "No Desk can be given a turn here."));

    /// <summary>Gives the owner of a plan a turn on what was said to it, in a process of its own, in the listed repository of that key.</summary>
    Task<CommandOutcome> OwnerTurnAsync(string repository, Core.Address plan) =>
        Task.FromResult(new CommandOutcome(false, "No owner can be given a turn here."));

    /// <summary>Gives a Specialist of the listed repository of that key a turn on what waits for it, in a process of its own.</summary>
    Task<CommandOutcome> SpecialistTurnAsync(string repository, string name) =>
        Task.FromResult(new CommandOutcome(false, "No Specialist can be given a turn here."));

    /// <summary>Gives a Specialist whose last turn failed or was refused the turn again, as <c>salon specialist retry</c> does.</summary>
    Task<CommandOutcome> SpecialistRetryAsync(string repository, string name) =>
        Task.FromResult(new CommandOutcome(false, "No Specialist can be given a turn here."));
}

/// <summary>
/// Starts the steps of every listed repository's approved plans as they come ready, every <see cref="Interval"/>.
/// A plan's log has each step given to one task whoever asks, so a start made twice is refused once. A repository
/// with no approved plan costs a look at one folder. A plan's branch that took the repository's branch in has
/// its checks run here, apart from the starting, one run for a plan at a time. Where the plans have owners, each
/// owner is told what happens to its plan and given a turn on it, and a ready step is the owner's to brief until
/// that turn has ended: then it is started here with its line. A task of no plan that waits to be retried after
/// another is followed here too, in every listed repository; one that cannot be is left for a while. So is a task
/// stopped at the provider's limit resumed once <see cref="LimitRetry"/> allows, asked for once and then left for a while.
/// A task found stalled at the first look at its repository is resumed too, of a plan or of none, once, when the
/// repository's spending limit is not reached. A task that forks alone paused is resumed once none holds it, and no
/// other resume passes a fork.
/// Under a pause none of this is started, resumed, done or checked for what it holds, and nothing is recorded as
/// refused or failed for it: it is done at a look after Resume. A landing the person approved is still merged.
/// The checks a pause held of a task's merge are run then too, as <c>salon merge</c> runs them.
/// </summary>
/// <param name="owners">What tells the owners of a repository's plans. Null, or null for a repository, where plans have none.</param>
public sealed class PlanRunner(
    IRepositorySource repositories,
    IPlanCommands commands,
    PlanSchedulerFactory schedulers,
    RetryWaitsFactory retryWaits,
    LimitResetsFactory limitResets,
    StalledTasksFactory stalledTasks,
    SpendingLimitFactory spending,
    PauseChecksFactory pauses,
    TimeProvider time,
    Func<IResourceQueue?>? resources,
    string? dataFolder,
    ILogger<PlanRunner>? logger = null,
    TimeSpan? interval = null,
    Func<ListedRepository, OwnerNews?>? owners = null) : BackgroundService
{
    private readonly Dictionary<string, OwnerNews?> _news = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(string Repository, Core.Address Plan), (long UpTo, int? OpenTurn, long Limited)> _asked = [];
    private readonly Dictionary<string, ((long UpTo, int? OpenTurn, long Limited, int Failed) State, DateTimeOffset At)> _deskAsked = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>How long a turn asked of the Desk may record nothing before it counts as not given.</summary>
    private static readonly TimeSpan DeskTurnWait = TimeSpan.FromMinutes(1);

    private readonly Dictionary<(string Repository, string Name), SpecialistTurnDue> _specialistAsked = [];

    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    private readonly Dictionary<string, PlanScheduler> _schedulers = new(StringComparer.OrdinalIgnoreCase);

    // What a round only reads, its schedulers, owners' news and proposal waits ask of this.
    private readonly RepositoryReader _reader = schedulers.Reader();

    // Each repository's plan states, which its scheduler and its owners' news share: a plan's address may repeat in another.
    private readonly Dictionary<string, PlanStates> _states = new(StringComparer.OrdinalIgnoreCase);

    // Each repository's task states, which all that asks of its tasks here shares: a task's id may repeat in another.
    private readonly Dictionary<string, TaskStates> _tasks = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(string Repository, Core.Address Plan), Task> _checking = [];
    private readonly Dictionary<string, RetryWaits> _waits = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(string Repository, WaitDue Wait), DateTimeOffset> _unfollowed = [];
    private readonly Dictionary<string, ProposalWaits> _proposalWaits = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(string Repository, string Proposal), DateTimeOffset> _unstarted = [];
    private readonly Dictionary<string, DraftClosings> _drafts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ForkNews> _forks = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, LimitResets> _resets = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(string Repository, ResumeDue Stop), DateTimeOffset> _resumeAsked = [];
    private readonly Dictionary<(string Repository, string Commit), DateTimeOffset> _mergeAsked = [];
    private readonly Dictionary<string, List<string>> _stalled = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, List<string>> _raised = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ForkHolds> _holds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(string Repository, string Task), DateTimeOffset> _released = [];
    private CancellationToken _stopping;
    private readonly Dictionary<string, PauseChecks> _pauses = new(StringComparer.OrdinalIgnoreCase);

    private PauseChecks? Pauses(ListedRepository repository)
    {
        if (dataFolder is null)
        {
            return null;
        }

        if (!_pauses.TryGetValue(repository.Path, out var checks))
        {
            _pauses[repository.Path] = checks = pauses.For(dataFolder, repository.Path, Tasks(repository));
        }

        return checks;
    }

    private PlanStates States(ListedRepository repository)
    {
        if (!_states.TryGetValue(repository.Path, out var states))
        {
            _states[repository.Path] = states = new PlanStates();
        }

        return states;
    }

    private TaskStates Tasks(ListedRepository repository)
    {
        if (!_tasks.TryGetValue(repository.Path, out var tasks))
        {
            _tasks[repository.Path] = tasks = retryWaits.States(repository.Path);
        }

        return tasks;
    }

    private bool Paused(ListedRepository repository, Core.PauseSubject subject) => Pauses(repository)?.On(subject) is not null;

    private bool PausedTask(ListedRepository repository, string taskId) => Pauses(repository)?.OnTask(taskId) is not null;

    private ForkHolds? Holds(ListedRepository repository)
    {
        if (dataFolder is null)
        {
            return null;
        }

        if (!_holds.TryGetValue(repository.Path, out var holds))
        {
            _holds[repository.Path] = holds = retryWaits.Proposals.Holds.For(dataFolder, repository.Key, repository.Path, Tasks(repository));
        }

        return holds;
    }

    /// <summary>Whether a fork holds a task. True where the conversations cannot be read.</summary>
    private bool ForkedTask(ListedRepository repository, string taskId) => Holds(repository)?.TaskLook().Holds(taskId) == true;

    /// <summary>Whether the process that drove the task in that folder has certainly ended; a test answers it.</summary>
    internal Func<string, bool>? Gone { get; init; }

    /// <summary>Told of each repository's scheduler as it is made, so that a test can answer its checks.</summary>
    internal Action<PlanScheduler>? Scheduling { get; init; }

    /// <summary>Ends when every run of a plan's checks begun so far has ended.</summary>
    public Task Checks => Task.WhenAll(_checking.Values);

    /// <summary>Starts what is ready now. Returns how many tasks were started.</summary>
    public async Task<int> RunOnceAsync()
    {
        var started = 0;
        // Made before the look, so that it ends after it: the line is written once the round's work is over.
        using var round = SlowTiming.Round(dataFolder, time);
        using var look = TaskListing.Open();
        _reader.Forget();
        foreach (var repository in repositories.Read())
        {
            round.Part("set up", repository.Path);
            if (!_news.TryGetValue(repository.Path, out var news))
            {
                _news[repository.Path] = news = owners?.Invoke(repository);
                if (news is not null)
                {
                    news.GivesSpecialistTurns = true;
                    news.ReadsInRounds(_reader, States(repository));
                }
            }

            if (!_schedulers.TryGetValue(repository.Path, out var scheduler))
            {
                var owned = news;
                _schedulers[repository.Path] = scheduler = schedulers.For(
                    repository.Path, resources, dataFolder, root => owned?.Spending ?? spending.Remembering(root), _reader, States(repository));
                scheduler.HoldsGates = news is not null;
                var listed = repository;
                scheduler.Paused = plan => Paused(listed, Core.PauseSubject.Plan(plan.ToString()));
                scheduler.TaskHeld = task => PausedTask(listed, task) || ForkedTask(listed, task);
                if (Holds(listed) is { } holds)
                {
                    scheduler.Forks = () => holds.Look();
                }
                Scheduling?.Invoke(scheduler);

                // Before anything else asks for a queue, which would drop what a server before this one left.
                Claim(repository, scheduler);
            }

            round.Part("waits", repository.Path);
            await FollowAsync(repository);
            round.Part("drafts", repository.Path);
            CloseDrafts(repository);
            round.Part("forks", repository.Path);
            TellForks(repository);
            round.Part("limit resumes", repository.Path);
            await ResumeAsync(repository);
            round.Part("stalled resumes", repository.Path);
            await ResumeStalledAsync(repository);
            round.Part("released resumes", repository.Path);
            await ResumeReleasedAsync(repository);

            round.Part("gates", repository.Path);
            try
            {
                news?.ShowGates();
            }
            catch (Exception e)
            {
                logger?.LogWarning(e, "A held gate of {Repository} could not be shown.", repository.Key);
            }

            round.Part("plans", repository.Path);
            IReadOnlyList<StepToStart>? next = null;
            try
            {
                next = scheduler.Next(time.GetUtcNow());
            }
            catch (Exception e)
            {
                // One repository that cannot be read keeps no other from its turn. Nothing is started or run on what
                // was not read, and its Desk and Specialists still get their turns.
                logger?.LogWarning(e, "The plans of {Repository} could not be read.", repository.Key);
            }

            round.Part("checks", repository.Path);
            foreach (var plan in next is null ? [] : scheduler.Owed(time.GetUtcNow()))
            {
                if (!scheduler.ChecksPaused(plan)
                    && (!_checking.TryGetValue((repository.Path, plan), out var run) || run.IsCompleted))
                {
                    // The checks outlive the round, and its look.
                    _checking[(repository.Path, plan)] = TaskListing.Apart(() => CheckAsync(scheduler, repository.Key, plan));
                }
            }

            round.Part("held checks", repository.Path);
            foreach (var (_, checks) in next is null ? [] : scheduler.Held)
            {
                await RunHeldAsync(repository, checks);
            }

            round.Part("ready steps", repository.Path);
            foreach (var step in next ?? [])
            {
                var briefed = step;
                try
                {
                    if (news?.Holds(step) == true)
                    {
                        continue;
                    }

                    briefed = news?.Briefed(step) ?? step;
                }
                catch (Exception e)
                {
                    // An owner that cannot be told keeps no step from starting.
                    logger?.LogWarning(e, "The owner of {Plan} in {Repository} could not be told of {Step}.", step.Plan, repository.Key, step.Step);
                }

                CommandOutcome outcome;
                try
                {
                    outcome = await ActAsync(() => commands.StartStepAsync(repository.Key, briefed));
                }
                catch (Exception e)
                {
                    outcome = new CommandOutcome(false, e.Message);
                }

                if (outcome.Done)
                {
                    started++;
                }
                else if (!Paused(repository, Core.PauseSubject.Plan(step.Plan.ToString())))
                {
                    scheduler.Failed(step, time.GetUtcNow(), outcome.Message);
                    logger?.LogWarning("No task was started for {Step} in {Repository}: {Why}", step.Step, repository.Key, outcome.Message);
                }
            }

            if (news is not null)
            {
                if (next is not null)
                {
                    round.Part("owner asks", repository.Path);
                    await DoAsync(repository, news);
                    round.Part("owner turns", repository.Path);
                    await WakeAsync(repository, news);
                }

                round.Part("Desk turns", repository.Path);
                await PassAsync(repository, news);
                round.Part("Specialist turns", repository.Path);
                await SpecialistsAsync(repository, news);
            }
        }

        return started;
    }

    /// <summary>
    /// Takes over the places in merge queues of the plans and of the stalled tasks the round is about to resume; a
    /// task it will leave alone, paused, held by a fork or over the spending limit, keeps none.
    /// </summary>
    private void Claim(ListedRepository repository, PlanScheduler scheduler)
    {
        try
        {
            var due = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (Limit(repository).Refusal(ConfigLoader.Load(repository.Path)) is null)
            {
                var forks = Holds(repository)?.TaskLook();
                due.UnionWith(stalledTasks.For(repository.Path, Tasks(repository), Gone).Due().Where(task => !PausedTask(repository, task) && forks?.Holds(task) != true));
            }

            scheduler.Claim(due.Contains);
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "The places in the merge queues of {Repository} could not be taken over.", repository.Key);
        }
    }

    /// <summary>
    /// Gives each Specialist that is due a turn one, each state of it one attempt. One that cannot be given is
    /// recorded as refused, so that what was told goes up and nothing is tried again until the person asks.
    /// </summary>
    private async Task SpecialistsAsync(ListedRepository repository, OwnerNews news)
    {
        try
        {
            // What a pause holds is asked for again after Resume, though it was asked for before.
            foreach (var held in _specialistAsked.Keys.Where(k => k.Repository == repository.Path && news.SpecialistHeld(k.Name)).ToList())
            {
                _specialistAsked.Remove(held);
            }

            foreach (var due in news.SpecialistTurnsDue())
            {
                var key = (repository.Path, due.Name);
                if (_specialistAsked.TryGetValue(key, out var asked) && asked == due)
                {
                    continue;
                }

                _specialistAsked[key] = due;
                CommandOutcome outcome;
                try
                {
                    outcome = await ActAsync(() => commands.SpecialistTurnAsync(repository.Key, due.Name));
                }
                catch (Exception e)
                {
                    outcome = new CommandOutcome(false, e.Message);
                }

                // A pause recorded since the turn was asked for is no refusal.
                if (!outcome.Done && !Paused(repository, Core.PauseSubject.Specialist(due.Name)))
                {
                    news.SpecialistRefused(due.Name, outcome.Message);
                    logger?.LogWarning("The Specialist {Name} of {Repository} was not given a turn: {Why}", due.Name, repository.Key, outcome.Message);
                }
            }
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "The Specialists of {Repository} could not be given their turns.", repository.Key);
        }
    }

    /// <summary>Follows the waits of a repository's tasks that are over. The command records what came of each.</summary>
    private async Task FollowAsync(ListedRepository repository)
    {
        IReadOnlyList<WaitDue> due;
        try
        {
            if (!_waits.TryGetValue(repository.Path, out var waits))
            {
                _waits[repository.Path] = waits = retryWaits.For(Tasks(repository));
            }

            due = waits.Due();
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "The waiting tasks of {Repository} could not be read.", repository.Key);
            return;
        }

        foreach (var wait in due)
        {
            if (PausedTask(repository, wait.TaskId)
                || _unfollowed.TryGetValue((repository.Path, wait), out var at) && time.GetUtcNow() - at < PlanScheduler.Patience)
            {
                continue;
            }

            CommandOutcome outcome;
            try
            {
                outcome = await ActAsync(() => commands.FollowWaitAsync(repository.Key, wait.TaskId, wait.After));
            }
            catch (Exception e)
            {
                outcome = new CommandOutcome(false, e.Message);
            }

            if (outcome.Done)
            {
                _unfollowed.Remove((repository.Path, wait));
            }
            else
            {
                _unfollowed[(repository.Path, wait)] = time.GetUtcNow();
                logger?.LogWarning("Task {Task} of {Repository} was not retried after {After}: {Why}", wait.TaskId, repository.Key, wait.After, outcome.Message);
            }
        }

        await FollowProposalsAsync(repository);
    }

    /// <summary>Withdraws the Desk's drafts that can never be sent. It starts nothing and gives no turn, so a pause does not hold it.</summary>
    private void CloseDrafts(ListedRepository repository)
    {
        if (dataFolder is null)
        {
            return;
        }

        try
        {
            if (!_drafts.TryGetValue(repository.Path, out var drafts))
            {
                _drafts[repository.Path] = drafts = retryWaits.Proposals.Drafts(dataFolder, repository.Key, repository.Path, _reader, spending, time, Tasks(repository));
            }

            drafts.Close();
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "The overtaken drafts of {Repository} could not be closed.", repository.Key);
        }
    }

    /// <summary>
    /// Tells the Desk and the Specialists that work an open fork is about has ended, before their turns are given, so
    /// that the same round gives them. A pause holds the turn and not the telling.
    /// </summary>
    private void TellForks(ListedRepository repository)
    {
        if (dataFolder is null)
        {
            return;
        }

        try
        {
            if (!_forks.TryGetValue(repository.Path, out var forks))
            {
                _forks[repository.Path] = forks = retryWaits.Proposals.Forks(dataFolder, repository.Key, repository.Path, _reader, time, Tasks(repository));
            }

            forks.Tell();
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "The open forks of {Repository} could not be told of what ended.", repository.Key);
        }
    }

    /// <summary>
    /// Starts the task of each waiting proposal whose awaited work has merged, and holds one whose awaited work ended
    /// unmerged. A pause of the repository holds this; a pause of the Desk alone does not.
    /// </summary>
    private async Task FollowProposalsAsync(ListedRepository repository)
    {
        if (dataFolder is null)
        {
            return;
        }

        IReadOnlyList<Core.Proposal> due;
        IReadOnlyList<ProposalToHold> held;
        try
        {
            if (!_proposalWaits.TryGetValue(repository.Path, out var waits))
            {
                _proposalWaits[repository.Path] = waits = retryWaits.Proposals.For(dataFolder, repository.Key, repository.Path, _reader, Tasks(repository));
            }

            due = waits.Due();
            held = waits.Held();
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "The waiting proposals of {Repository} could not be read.", repository.Key);
            return;
        }

        foreach (var proposal in due)
        {
            var key = (repository.Path, proposal.Asked.Id);
            if (Paused(repository, Core.PauseSubject.Repository)
                || _unstarted.TryGetValue(key, out var at) && time.GetUtcNow() - at < PlanScheduler.Patience)
            {
                continue;
            }

            CommandOutcome outcome;
            try
            {
                outcome = await ActAsync(() => commands.StartWaitingProposalAsync(repository.Key, proposal.Asked.Id));
            }
            catch (Exception e)
            {
                outcome = new CommandOutcome(false, e.Message);
            }

            if (outcome.Done)
            {
                _unstarted.Remove(key);
            }
            // A fork that came between the look and the start is nothing to be patient about: Due leaves the proposal out while it is held.
            else if (Holds(repository)?.Look().Holds(proposal.Asked.Id) != true)
            {
                _unstarted[key] = time.GetUtcNow();
                logger?.LogWarning("No task was started for proposal {Proposal} of {Repository}: {Why}", proposal.Asked.Id, repository.Key, outcome.Message);
            }
        }

        foreach (var hold in held)
        {
            if (Paused(repository, Core.PauseSubject.Repository))
            {
                continue;
            }

            CommandOutcome outcome;
            try
            {
                outcome = await ActAsync(() => commands.HoldWaitingProposalAsync(repository.Key, hold.Id, hold.Awaited, hold.Why));
            }
            catch (Exception e)
            {
                outcome = new CommandOutcome(false, e.Message);
            }

            if (!outcome.Done)
            {
                logger?.LogWarning("Proposal {Proposal} of {Repository} was not held: {Why}", hold.Id, repository.Key, outcome.Message);
            }
        }
    }

    /// <summary>
    /// Has the branch checks of a task's merge run once no pause or fork holds the task. The record of the hold stands
    /// until they have a result, so one that is still there a while later is asked for again.
    /// </summary>
    private async Task RunHeldAsync(ListedRepository repository, Core.TaskChecksHeld checks)
    {
        var key = (repository.Path, checks.Commit);
        if (PausedTask(repository, checks.TaskId) || ForkedTask(repository, checks.TaskId))
        {
            _mergeAsked.Remove(key);
            return;
        }

        if (_mergeAsked.TryGetValue(key, out var at) && time.GetUtcNow() - at < PlanScheduler.Patience)
        {
            return;
        }

        CommandOutcome outcome;
        try
        {
            outcome = await ActAsync(() => commands.MergeTaskAsync(repository.Key, checks.TaskId));
        }
        catch (Exception e)
        {
            outcome = new CommandOutcome(false, e.Message);
        }

        _mergeAsked[key] = time.GetUtcNow();
        if (!outcome.Done && !PausedTask(repository, checks.TaskId) && !ForkedTask(repository, checks.TaskId))
        {
            logger?.LogWarning("The checks of task {Task}'s merge in {Repository} were not run: {Why}", checks.TaskId, repository.Key, outcome.Message);
        }
    }

    /// <summary>
    /// Resumes the tasks of a repository stopped at the provider's limit that may be tried again. A stop asked for is
    /// left for a while whatever came of it, since the log may not show the resume yet.
    /// </summary>
    private async Task ResumeAsync(ListedRepository repository)
    {
        IReadOnlyList<ResumeDue> due;
        try
        {
            if (!_resets.TryGetValue(repository.Path, out var resets))
            {
                _resets[repository.Path] = resets = limitResets.For(Tasks(repository));
            }

            due = resets.Due(time.GetUtcNow());
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "The tasks of {Repository} stopped at the provider's limit could not be read.", repository.Key);
            return;
        }

        var forks = Holds(repository)?.TaskLook();
        foreach (var stop in due)
        {
            // `salon resume` lifts a task's own pause, so it is never asked for a task a pause holds.
            if (PausedTask(repository, stop.TaskId)
                || forks?.Holds(stop.TaskId) == true
                || _resumeAsked.TryGetValue((repository.Path, stop), out var at) && time.GetUtcNow() - at < PlanScheduler.Patience)
            {
                continue;
            }

            CommandOutcome outcome;
            try
            {
                outcome = await ActAsync(() => commands.ResumeTaskAsync(repository.Key, stop.TaskId));
            }
            catch (Exception e)
            {
                outcome = new CommandOutcome(false, e.Message);
            }

            _resumeAsked[(repository.Path, stop)] = time.GetUtcNow();
            if (!outcome.Done)
            {
                logger?.LogWarning("Task {Task} of {Repository} was not resumed after the provider's limit reset: {Why}", stop.TaskId, repository.Key, outcome.Message);
            }
        }
    }

    /// <summary>
    /// Resumes what was stalled at the first look at the repository: what stalls later waits for the person, or for
    /// the next server. Each is asked for once. While the repository's spending limit is reached none is asked for,
    /// as no task would be started.
    /// </summary>
    private async Task ResumeStalledAsync(ListedRepository repository)
    {
        try
        {
            if (!_stalled.TryGetValue(repository.Path, out var found))
            {
                _stalled[repository.Path] = found = [.. stalledTasks.For(repository.Path, Tasks(repository), Gone).Due()];
            }

            if (found.Count == 0)
            {
                return;
            }

            if (Limit(repository).Refusal(ConfigLoader.Load(repository.Path)) is not null)
            {
                found.ForEach(Unclaim);
                return;
            }
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "The stalled tasks of {Repository} could not be read.", repository.Key);
            return;
        }

        var due = _stalled[repository.Path];
        var forks = Holds(repository)?.TaskLook();
        foreach (var task in due.ToList())
        {
            if (PausedTask(repository, task) || forks?.Holds(task) == true)
            {
                Unclaim(task);
                continue;
            }

            due.Remove(task);
            CommandOutcome outcome;
            try
            {
                outcome = await ActAsync(() => commands.ResumeTaskAsync(repository.Key, task));
            }
            catch (Exception e)
            {
                outcome = new CommandOutcome(false, e.Message);
            }

            if (!outcome.Done)
            {
                Unclaim(task);
                logger?.LogWarning("Stalled task {Task} of {Repository} was not resumed: {Why}", task, repository.Key, outcome.Message);
            }
        }

        // A task with no resume to follow keeps no place the first round took over for it.
        void Unclaim(string task) => _schedulers[repository.Path].Unclaim(task);
    }

    /// <summary>
    /// Resumes the tasks that forks alone paused, once none holds them. Each is left for a while after it is asked for,
    /// since the log may not show the resume yet.
    /// </summary>
    private async Task ResumeReleasedAsync(ListedRepository repository)
    {
        IReadOnlyList<string> released;
        try
        {
            released = Holds(repository)?.Released() ?? [];
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "The tasks of {Repository} that forks held could not be read.", repository.Key);
            return;
        }

        foreach (var task in released)
        {
            // `salon resume` lifts a task's own pause, so it is never asked for a task a pause holds.
            if (PausedTask(repository, task)
                || _released.TryGetValue((repository.Path, task), out var at) && time.GetUtcNow() - at < PlanScheduler.Patience)
            {
                continue;
            }

            CommandOutcome outcome;
            try
            {
                outcome = await ActAsync(() => commands.ResumeTaskAsync(repository.Key, task));
            }
            catch (Exception e)
            {
                outcome = new CommandOutcome(false, e.Message);
            }

            _released[(repository.Path, task)] = time.GetUtcNow();
            if (!outcome.Done)
            {
                logger?.LogWarning("Task {Task} of {Repository} was not resumed after its fork let go: {Why}", task, repository.Key, outcome.Message);
            }
        }
    }

    /// <summary>The limit a start in that repository is held to: with salon's data folder, what was allowed beyond it counts.</summary>
    private SpendingLimit Limit(ListedRepository repository) => dataFolder is null
        ? spending.For(repository.Path)
        : spending.Listed(dataFolder, repository.Key, repository.Path);

    private bool AskHeld(ListedRepository repository, Core.Address plan, Core.OwnerAsk ask) =>
        Paused(repository, Core.PauseSubject.Plan(plan.ToString()))
        || ask.Kind == Core.Owner.Mend && Holds(repository)?.Look().Holds(plan.ToString()) == true
        || ask.Kind is Core.Owner.RetryTask or Core.Owner.UpdateTask or Core.Owner.AddBudget
            && (PausedTask(repository, ask.Task) || ForkedTask(repository, ask.Task));

    /// <summary>Does what the owners of a repository's plans have asked for, each thing once, and records how it went.</summary>
    private async Task DoAsync(ListedRepository repository, OwnerNews news)
    {
        try
        {
            await ResumeRaisedAsync(repository, news);
            foreach (var (plan, ask) in news.Asks())
            {
                // Left unsettled, so that it is done after Resume.
                if (AskHeld(repository, plan, ask))
                {
                    continue;
                }

                CommandOutcome outcome;
                try
                {
                    outcome = ask.Kind == Core.Owner.ProposeChange
                        ? news.Propose(plan, ask) is var put ? new CommandOutcome(put.Done, put.Message) : null!
                        : ask.Kind == Core.Owner.Mend
                        ? news.MendStep(plan, ask) is { } mend ? await ActAsync(() => commands.StartStepAsync(repository.Key, mend)) : new CommandOutcome(false, "nothing of the plan's branch is left for a task to mend.")
                        : ask.Kind == Core.Owner.AddBudget ? await ActAsync(() => commands.AddBudgetAsync(repository.Key, ask.Task, ask.Tokens))
                        : ask.Kind == Core.Owner.UpdateTask || ask.After.Length > 0 ? await ActAsync(() => commands.UpdateTaskAsync(repository.Key, ask.Task))
                        : new CommandOutcome(true, "");
                    if (outcome.Done && ask.Kind == Core.Owner.RetryTask)
                    {
                        outcome = await ActAsync(() => commands.RetryTaskAsync(repository.Key, ask.Task, ask.Note));
                    }
                }
                catch (Exception e)
                {
                    outcome = new CommandOutcome(false, e.Message);
                }

                // A pause recorded since it was looked at leaves it unsettled, and is no failure.
                if (outcome.Done || !AskHeld(repository, plan, ask))
                {
                    news.Settled(plan, ask, outcome.Done, outcome.Message);
                }
            }

            foreach (var ask in news.DeskAsks())
            {
                if (Paused(repository, Core.PauseSubject.Plan(ask.Task)))
                {
                    continue;
                }

                foreach (var task in news.DeskRaise(ask))
                {
                    if (PausedTask(repository, task) || ForkedTask(repository, task))
                    {
                        _raised[repository.Path].Add(task);
                        continue;
                    }

                    await ResumeRaisedTaskAsync(repository, task);
                }
            }
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "What the owners of the plans of {Repository} asked for could not be done.", repository.Key);
        }
    }

    /// <summary>
    /// Resumes, once nothing holds them, the tasks a pause held when the Desk added to their plan's budget. The first
    /// look at a repository reads them from the logs, so that a new server finds them too.
    /// </summary>
    private async Task ResumeRaisedAsync(ListedRepository repository, OwnerNews news)
    {
        if (!_raised.TryGetValue(repository.Path, out var held))
        {
            _raised[repository.Path] = held = [.. news.StoppedThoughRaised()];
        }

        if (held.Count == 0)
        {
            return;
        }

        // A person may have had one go on since.
        var stopped = news.StoppedThoughRaised();
        held.RemoveAll(task => !stopped.Contains(task));
        var forks = Holds(repository)?.TaskLook();
        foreach (var task in held.Where(task => !PausedTask(repository, task) && forks?.Holds(task) != true).ToList())
        {
            held.Remove(task);
            await ResumeRaisedTaskAsync(repository, task);
        }
    }

    private async Task ResumeRaisedTaskAsync(ListedRepository repository, string task)
    {
        CommandOutcome outcome;
        try
        {
            outcome = await ActAsync(() => commands.ResumeTaskAsync(repository.Key, task));
        }
        catch (Exception e)
        {
            outcome = new CommandOutcome(false, e.Message);
        }

        if (!outcome.Done)
        {
            logger?.LogWarning("Task {Task} of {Repository} was not resumed after the Desk added to its plan's budget: {Why}", task, repository.Key, outcome.Message);
        }
    }

    /// <summary>
    /// Gives each owner with something to answer a turn, once for what it then has to answer. One that cannot be
    /// given a turn has that recorded in its conversation, and what waited on the turn goes on without it.
    /// </summary>
    private async Task WakeAsync(ListedRepository repository, OwnerNews news)
    {
        foreach (var held in _asked.Keys.Where(k => k.Repository == repository.Path && Paused(repository, Core.PauseSubject.Owner(k.Plan.ToString()))).ToList())
        {
            _asked.Remove(held);
        }

        IReadOnlyList<OwnerDue> due;
        try
        {
            due = news.Due();
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "The owners of the plans of {Repository} could not be told.", repository.Key);
            return;
        }

        foreach (var owner in due)
        {
            if (_asked.TryGetValue((repository.Path, owner.Plan), out var asked) && asked == (owner.UpTo, owner.OpenTurn, owner.Limited))
            {
                continue;
            }

            _asked[(repository.Path, owner.Plan)] = (owner.UpTo, owner.OpenTurn, owner.Limited);
            CommandOutcome outcome;
            try
            {
                outcome = await ActAsync(() => commands.OwnerTurnAsync(repository.Key, owner.Plan));
            }
            catch (Exception e)
            {
                outcome = new CommandOutcome(false, e.Message);
            }

            if (!outcome.Done && !Paused(repository, Core.PauseSubject.Owner(owner.Plan.ToString())))
            {
                logger?.LogWarning("The owner of {Plan} in {Repository} could not be given a turn: {Why}", owner.Plan, repository.Key, outcome.Message);
                try
                {
                    news.Refused(owner.Plan, $"The owner could not be given a turn: {outcome.Message}");
                }
                catch (Exception e)
                {
                    logger?.LogWarning(e, "That could not be recorded for the owner of {Plan} in {Repository}.", owner.Plan, repository.Key);
                }
            }
        }
    }

    /// <summary>
    /// Passes the escalations of a repository's plans up, and gives the Desk a turn on those that reached it, once
    /// for what it then has to answer. A Desk that cannot be given one, or records nothing of the one asked for, has
    /// that recorded.
    /// </summary>
    private async Task PassAsync(ListedRepository repository, OwnerNews news)
    {
        const string NotPassed = "The escalations of the plans of {Repository} could not be passed up.";
        if (Paused(repository, Core.PauseSubject.Desk))
        {
            _deskAsked.Remove(repository.Path);
        }

        (long UpTo, int? OpenTurn, long Limited, int Failed)? due;
        try
        {
            due = news.Pass();
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, NotPassed, repository.Key);
            return;
        }

        if (news.PassFault is { } fault)
        {
            logger?.LogWarning(fault, NotPassed, repository.Key);
        }

        if (due is not { } state)
        {
            return;
        }

        if (_deskAsked.TryGetValue(repository.Path, out var asked) && asked.State == state)
        {
            // Nothing is due while a process holds the conversation, so no turn has it and none has written to it.
            if (time.GetUtcNow() - asked.At >= DeskTurnWait)
            {
                RefuseDesk(repository, news, "The Desk was asked for a turn and gave none.");
            }

            return;
        }

        _deskAsked[repository.Path] = (state, time.GetUtcNow());
        CommandOutcome outcome;
        try
        {
            outcome = await ActAsync(() => commands.DeskTurnAsync(repository.Key));
        }
        catch (Exception e)
        {
            outcome = new CommandOutcome(false, e.Message);
        }

        if (!outcome.Done && !Paused(repository, Core.PauseSubject.Desk))
        {
            RefuseDesk(repository, news, $"The Desk could not be given a turn: {outcome.Message}");
        }
    }

    private void RefuseDesk(ListedRepository repository, OwnerNews news, string why)
    {
        logger?.LogWarning("No turn of the Desk of {Repository}: {Why}", repository.Key, why);
        try
        {
            news.DeskRefused(why);
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "That could not be recorded for the Desk of {Repository}.", repository.Key);
        }
    }

    /// <summary>
    /// Every command goes through here. It is begun apart from the round's look, as one run in this process must see
    /// the tasks as they are, and what the look holds and the reader keeps of branches and head is dropped after it,
    /// whether or not it did what was asked.
    /// </summary>
    private async Task<CommandOutcome> ActAsync(Func<Task<CommandOutcome>> command)
    {
        try
        {
            return await TaskListing.Apart(command);
        }
        finally
        {
            TaskListing.Drop();
            _reader.Forget();
        }
    }

    private async Task CheckAsync(PlanScheduler scheduler, string repository, Core.Address plan)
    {
        try
        {
            if (await Task.Run(() => scheduler.CheckAsync(plan, _stopping), _stopping) is { } why)
            {
                logger?.LogWarning("The checks of {Plan}'s branch in {Repository} could not be run: {Why}", plan, repository, why);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            logger?.LogWarning(e, "The checks of {Plan}'s branch in {Repository} could not be run.", plan, repository);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _stopping = stoppingToken;
        using var timer = new PeriodicTimer(interval ?? Interval);
        try
        {
            do
            {
                try
                {
                    await RunOnceAsync();
                }
                catch (Exception e)
                {
                    logger?.LogWarning(e, "Starting the steps of plans failed; trying again.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
        }
    }
}
