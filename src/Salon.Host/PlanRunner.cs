using Salon.Engine;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host;

/// <summary>What the server does for a plan by itself.</summary>
public interface IPlanCommands
{
    /// <summary>Starts a task for a ready step of an approved plan, in the listed repository of that key.</summary>
    Task<CommandOutcome> StartStepAsync(string repository, StepToStart step);
}

/// <summary>
/// Starts the steps of every listed repository's approved plans as they come ready, every <see cref="Interval"/>.
/// A plan's log has each step given to one task whoever asks, so a start made twice is refused once. A repository
/// with no approved plan costs a look at one folder. A plan's branch that took the repository's branch in has
/// its checks run here, apart from the starting, one run for a plan at a time.
/// </summary>
public sealed class PlanRunner(
    IRepositorySource repositories,
    IPlanCommands commands,
    ILogger<PlanRunner>? logger = null,
    ISourceControl? sourceControl = null,
    TimeSpan? interval = null,
    TimeProvider? time = null,
    Func<IResourceQueue?>? resources = null) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    private readonly Dictionary<string, PlanScheduler> _schedulers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(string Repository, Core.Address Plan), Task> _checking = [];
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private CancellationToken _stopping;

    /// <summary>Ends when every run of a plan's checks begun so far has ended.</summary>
    public Task Checks => Task.WhenAll(_checking.Values);

    /// <summary>Starts what is ready now. Returns how many tasks were started.</summary>
    public async Task<int> RunOnceAsync()
    {
        var started = 0;
        foreach (var repository in repositories.Read())
        {
            if (!_schedulers.TryGetValue(repository.Path, out var scheduler))
            {
                _schedulers[repository.Path] = scheduler = new PlanScheduler(repository.Path, sourceControl, _time) { Resources = resources };
            }

            IReadOnlyList<StepToStart> next;
            try
            {
                next = scheduler.Next(_time.GetUtcNow());
            }
            catch (Exception e)
            {
                // One repository that cannot be read keeps no other from its turn.
                logger?.LogWarning(e, "The plans of {Repository} could not be read.", repository.Key);
                continue;
            }

            foreach (var plan in scheduler.Owed(_time.GetUtcNow()))
            {
                if (!_checking.TryGetValue((repository.Path, plan), out var run) || run.IsCompleted)
                {
                    _checking[(repository.Path, plan)] = CheckAsync(scheduler, repository.Key, plan);
                }
            }

            foreach (var step in next)
            {
                CommandOutcome outcome;
                try
                {
                    outcome = await commands.StartStepAsync(repository.Key, step);
                }
                catch (Exception e)
                {
                    outcome = new CommandOutcome(false, e.Message);
                }

                if (outcome.Done)
                {
                    started++;
                }
                else
                {
                    scheduler.Failed(step, _time.GetUtcNow());
                    logger?.LogWarning("No task was started for {Step} in {Repository}: {Why}", step.Step, repository.Key, outcome.Message);
                }
            }
        }

        return started;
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
