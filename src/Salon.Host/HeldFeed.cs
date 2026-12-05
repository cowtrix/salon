using Salon.UI;

namespace Salon.Host;

/// <summary>
/// What the page draws of the listed repositories, read on a timer, when asked and when the list differs, and held,
/// so that a call from the page waits for no reading.
/// </summary>
internal abstract class HeldFeed : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    private readonly ILogger? _logger;
    private readonly Lock _gate = new();
    private readonly Lock _requests = new();
    private bool _requested;
    private bool _answering;
    private volatile IReadOnlyList<RepositoryView> _followed = [];

    protected HeldFeed(ITaskFeed tasks, ILogger? logger)
    {
        Tasks = tasks;
        _logger = logger;
        tasks.Changed += OnTasksChanged;
    }

    /// <summary>Raised on any thread after a reading that differs from the one before.</summary>
    public event Action? Changed;

    protected ITaskFeed Tasks { get; }

    protected ILogger? Logger => _logger;

    /// <summary>Reads again, on the caller's thread. Returns whether anything differs.</summary>
    public bool Refresh()
    {
        bool changed;
        lock (_gate)
        {
            var listed = Tasks.Repositories;
            changed = Read(listed);
            _followed = listed;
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
                    _logger?.LogWarning(e, "A listener to {Feed} failed.", GetType().Name);
                }
            }
        }

        return changed;
    }

    /// <summary>
    /// Asks for <see cref="Refresh"/> on another thread, and returns at once. A request made during such a reading
    /// leads to one more after it.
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

        _ = Task.Run(AnswerRequests);
    }

    /// <summary>Reads what is held of the repositories listed. Returns whether it differs. Never run twice at once.</summary>
    protected abstract bool Read(IReadOnlyList<RepositoryView> listed);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                Quietly();
            }
        }
        catch (OperationCanceledException)
        {
        }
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

            Quietly();
        }
    }

    private void Quietly()
    {
        try
        {
            Refresh();
        }
        catch (Exception e)
        {
            _logger?.LogWarning(e, "Reading for {Feed} failed; trying again.", GetType().Name);
        }
    }

    private void OnTasksChanged()
    {
        if (!Tasks.Repositories.Select(Place).SequenceEqual(_followed.Select(Place)))
        {
            RequestRefresh();
        }

        static (string, string, bool) Place(RepositoryView repository) => (repository.Key, repository.Path, repository.Missing);
    }
}
