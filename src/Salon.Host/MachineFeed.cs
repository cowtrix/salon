using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>
/// The machine's budget, and who holds and awaits it, read from the queue file in the data folder. It writes
/// nothing: <see cref="ResourceQueue.Read"/> takes no lock and drops claims whose processes have gone from what it
/// returns only, never from the file. A quiet queue costs a look at two files' sizes and times, every
/// <see cref="Interval"/>.
/// </summary>
public sealed class MachineFeed : BackgroundService, IMachineFeed
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private readonly string _dataFolder;
    private readonly ITaskFeed _tasks;
    private readonly ILogger<MachineFeed>? _logger;
    private readonly TimeSpan _interval;
    private readonly IMachineReadings? _readings;
    private readonly Lock _gate = new();
    private (long Length, DateTime Written)? _stamp;
    private volatile MachineView _view = MachineView.Empty;

    /// <param name="readings">What tells how much a held claim's command holds now; without it, that is not shown.</param>
    public MachineFeed(string dataFolder, ITaskFeed tasks, ILogger<MachineFeed>? logger = null, TimeSpan? interval = null, IMachineReadings? readings = null)
    {
        _readings = readings;
        _dataFolder = dataFolder;
        _tasks = tasks;
        _logger = logger;
        _interval = interval ?? Interval;
    }

    public event Action? Changed;

    public MachineView Machine => _view;

    /// <summary>Looks at the queue file again. Returns whether the view changed.</summary>
    public bool Refresh()
    {
        MachineView next;
        lock (_gate)
        {
            var stamp = ResourceQueue.Stamp(_dataFolder);
            if (stamp == _stamp && _view.Idle)
            {
                // Nothing in the file and nothing held: nothing to read, and nothing a process ending could change.
                return false;
            }

            _stamp = stamp;
            next = Build();
            if (next.SameAs(_view))
            {
                return false;
            }

            _view = next;
        }

        foreach (var listener in Changed?.GetInvocationList() ?? [])
        {
            try
            {
                ((Action)listener)();
            }
            catch (Exception e)
            {
                _logger?.LogWarning(e, "A listener to the machine feed failed.");
            }
        }

        return true;
    }

    private MachineView Build()
    {
        ResourceBudget budget;
        var problem = (string?)null;
        try
        {
            budget = MachineBudget.Read(_dataFolder);
        }
        catch (ResourceQueueException e)
        {
            problem = e.Message;
            budget = ResourceBudget.Of(0, 0);
        }

        ResourceQueueState state;
        try
        {
            state = new ResourceQueue(_dataFolder, budget).Read();
        }
        catch (ResourceQueueException e)
        {
            return new MachineView(budget.Of(ResourceNames.Memory), budget.Of(ResourceNames.Cpus), 0, 0, [], [], problem is null ? e.Message : problem + " " + e.Message);
        }

        var known = _tasks.Tasks.Concat(_tasks.Archived).ToList();
        MachineEntry Entry(QueueEntry e, bool held)
        {
            var matches = known.Where(t => t.TaskId == e.Task).Take(2).ToList();
            var task = matches.Count == 1 ? matches[0] : null;
            return new MachineEntry(e.Task, e.Step, e.Claim.GetValueOrDefault(ResourceNames.Memory), e.Claim.GetValueOrDefault(ResourceNames.Cpus), e.At,
                task?.Repository, task?.Address, task?.Name, held ? _readings?.HoldsMb(e.Id) : null);
        }

        var claims = state.Claims.Select(c => Entry(c, held: true)).ToList();
        var waiters = state.Waiters.Select(w => Entry(w, held: false)).ToList();
        return new MachineView(
            budget.Of(ResourceNames.Memory),
            budget.Of(ResourceNames.Cpus),
            claims.Sum(c => c.MemoryMb),
            claims.Sum(c => c.Cpus),
            claims,
            waiters,
            problem);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval);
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
                    _logger?.LogWarning(e, "Reading the resource queue failed; trying again.");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
