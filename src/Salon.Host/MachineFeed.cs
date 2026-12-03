using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>
/// The machine's budget, and who holds and awaits it, read from the budget and queue files in the data folder. It
/// writes nothing: <see cref="ResourceQueue.Read"/> takes no lock and drops claims whose processes have gone from
/// what it returns only, never from the file. Both files are read on the first look; after that a quiet machine costs
/// only a look at their sizes and times, every <see cref="Interval"/>.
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
    // Null until the first look.
    private ((long Length, DateTime Written)? Queue, (long Length, DateTime Written)? Budget)? _stamps;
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

    /// <summary>Looks at the files again. Returns whether the view changed.</summary>
    public bool Refresh()
    {
        MachineView next;
        lock (_gate)
        {
            var stamps = (Queue: ResourceQueue.Stamp(_dataFolder), Budget: MachineBudget.Stamp(_dataFolder));
            if (stamps == _stamps && _view.Idle)
            {
                // Neither file has changed and nothing is held: nothing to read, and nothing a process ending could change.
                return false;
            }

            next = Build();
            _stamps = stamps;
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
