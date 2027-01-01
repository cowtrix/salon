using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>
/// The build the server runs, and what reads the one in use now, which an install changes while the server runs. A
/// program that is no installed build registers none.
/// </summary>
public sealed record ServedBuild(string Running, Func<string?> InUse);

/// <summary>
/// The machine's budget, and who holds and awaits it, read from the budget and queue files in the data folder, with
/// the machine's own load where there are readings. It writes nothing: <see cref="ResourceQueue.Read"/> takes no lock
/// and drops claims whose processes have gone from what it returns only, never from the file. Both files are read on
/// the first look; after that a quiet machine costs only a look at their sizes and times, at its load and at the build
/// in use, every <see cref="Interval"/>.
/// </summary>
public sealed class MachineFeed : BackgroundService, IMachineFeed
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private readonly string _dataFolder;
    private readonly ITaskFeed _tasks;
    private readonly ILogger<MachineFeed>? _logger;
    private readonly TimeSpan _interval;
    private readonly IMachineReadings? _readings;
    private readonly ServedBuild? _served;
    private readonly Func<ResourceBudget, ResourceQueue> _queue;
    private readonly Lock _gate = new();
    // Null until the first look.
    private ((long Length, DateTime Written)? Queue, (long Length, DateTime Written)? Budget)? _stamps;
    private volatile MachineView _view = MachineView.Empty;
    // The ids of the claims in the view, in its order.
    private IReadOnlyList<string> _held = [];
    // The last reading of processor time, and each claim's at that moment.
    private (CpuReading Machine, Dictionary<string, long> Claims)? _sample;

    /// <param name="readings">What tells the machine's load, and what a held claim's command holds now; without it, neither is shown.</param>
    /// <param name="served">What tells the server's build from the one in use; without it, no difference is told.</param>
    public MachineFeed(string dataFolder, ITaskFeed tasks, Func<ResourceBudget, ResourceQueue> queue, ILogger<MachineFeed>? logger = null, TimeSpan? interval = null, IMachineReadings? readings = null, ServedBuild? served = null)
    {
        _queue = queue;
        _readings = readings;
        _served = served;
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
            // Where neither file has changed and nothing is held, there is nothing in them that could have changed.
            next = Loaded(stamps == _stamps && _view.Idle ? _view : Build());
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

    /// <summary>
    /// The view with the machine's load and the build in use as they are now. What salon's commands use is taken from the
    /// machine's use, to leave the rest; where a command's own use cannot be read, its claim is taken instead. The rest is
    /// never under nothing, so salon's share never passes what is in use.
    /// </summary>
    private MachineView Loaded(MachineView view) => view with { MemoryLoad = MemoryLoad(view), CpuLoad = CpuLoad(view), Older = Older() };

    private OlderServer? Older() =>
        _served is { } served && served.InUse() is { } inUse && inUse != served.Running ? new(served.Running, inUse) : null;

    private MachineLoad? MemoryLoad(MachineView view)
    {
        if (_readings?.Memory() is not { } memory)
        {
            return null;
        }

        var salon = view.Claims.Sum(c => c.HoldsMb ?? c.MemoryMb);
        var used = Math.Max(0, memory.TotalMb - memory.FreeMb);
        // In steps of 64 MB, so that the page is not drawn again for every small change.
        return new MachineLoad(memory.TotalMb, used / 64 * 64, Math.Max(0, used - salon) / 64 * 64);
    }

    private MachineLoad? CpuLoad(MachineView view)
    {
        if (_readings?.Cpu() is not { } now)
        {
            _sample = null;
            return null;
        }

        var taken = new Dictionary<string, long>();
        foreach (var id in _held)
        {
            if (_readings.CpuMs(id) is { } ms)
            {
                taken[id] = ms;
            }
        }

        var last = _sample;
        if (last is { } same && now.AllMs <= same.Machine.AllMs)
        {
            // No time has passed to measure over.
            return _view.CpuLoad;
        }

        _sample = (now, taken);
        if (last is not { } before)
        {
            return null;
        }

        var elapsed = (double)(now.AllMs - before.Machine.AllMs) / now.Cpus;
        var busy = (now.BusyMs - before.Machine.BusyMs) / elapsed;
        var salon = _held.Zip(view.Claims, (id, claim) =>
            taken.TryGetValue(id, out var ms) && before.Claims.TryGetValue(id, out var was) ? (ms - was) / elapsed : claim.Cpus).Sum();
        return new MachineLoad(now.Cpus, Math.Round(Math.Clamp(busy, 0, now.Cpus), 1), Math.Round(Math.Clamp(busy - salon, 0, now.Cpus), 1));
    }

    private MachineView Build()
    {
        _held = [];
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
            state = _queue(budget).Read();
        }
        catch (ResourceQueueException e)
        {
            return new MachineView(budget.Of(ResourceNames.Memory), budget.Of(ResourceNames.Cpus), 0, 0, [], [], problem is null ? e.Message : problem + " " + e.Message);
        }

        var known = _tasks.Tasks.Concat(_tasks.Archived).ToList();
        var plans = _tasks.Plans;
        MachineEntry Entry(QueueEntry e, bool held)
        {
            var matches = known.Where(t => t.TaskId == e.Task).Take(2).ToList();
            var task = matches.Count == 1 ? matches[0] : null;
            // A branch check is asked for under its plan's address, but that of a task's merge under the task's id.
            var branchCheck = e.Step == CheckRuns.BranchCheckStep;
            var planned = branchCheck ? plans.Where(p => p.Plan.Address.ToString() == e.Task).Take(2).ToList() : [];
            return new MachineEntry(e.Task, e.Step, e.Claim.GetValueOrDefault(ResourceNames.Memory), e.Claim.GetValueOrDefault(ResourceNames.Cpus), e.At,
                planned.Count == 1 ? planned[0].Repository : task?.Repository, task?.Address, task?.Name, held ? _readings?.HoldsMb(e.Id) : null, e.Command, branchCheck);
        }

        var claims = state.Claims.Select(c => Entry(c, held: true)).ToList();
        var waiters = state.Waiters.Select(w => Entry(w, held: false)).ToList();
        _held = state.Claims.Select(c => c.Id).ToList();
        Lack? lacks = null;
        if (state.Waiters.Count > 0)
        {
            var holding = state.Claims.Select(c => new HeldClaim(c.Claim, _readings?.HoldsMb(c.Id))).ToList();
            lacks = budget.Admit(holding, state.Waiters.Select(w => (IReadOnlyDictionary<string, int>)w.Claim).ToList(), _readings?.Memory()).Lacks;
        }

        return new MachineView(
            budget.Of(ResourceNames.Memory),
            budget.Of(ResourceNames.Cpus),
            claims.Sum(c => c.MemoryMb),
            claims.Sum(c => c.Cpus),
            claims,
            waiters,
            problem)
        {
            Lacks = lacks
        };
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
