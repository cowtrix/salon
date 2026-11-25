using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>Follows the run folders of one repository by reading them on a timer. It writes nothing.</summary>
public sealed class FolderRunFeed(RunArchive archive, ILogger<FolderRunFeed> logger) : BackgroundService, IRunFeed
{
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    private readonly Lock _gate = new();
    private readonly Dictionary<string, Followed> _followed = [];
    private volatile Snapshot _snapshot = new([], new Dictionary<string, RunView>());

    public event Action? Changed;

    public string Repository => archive.Root;

    public IReadOnlyList<RunView> Runs => _snapshot.Runs;

    public RunView? Find(string runId) => _snapshot.ById.GetValueOrDefault(runId);

    public Task<string?> ChangeAsync(string runId) =>
        Find(runId) is { BaseCommit: { } from, WorkHead: { } to }
            ? Task.Run(() => Quietly(() => archive.Change(from, to)))
            : Task.FromResult<string?>(null);

    public Task<string?> RecordAsync(string runId, string fileName)
    {
        if (Find(runId) is not { } run)
        {
            return Task.FromResult<string?>(null);
        }

        var commit = fileName == IRunFeed.Summary ? run.SummaryCommit : run.OutcomeCommit;
        return Task.Run(() => Quietly(() => archive.Record(runId, fileName, commit)));
    }

    /// <summary>A page asking for text it cannot have is given none, not an error that would end the page.</summary>
    private string? Quietly(Func<string?> read)
    {
        try
        {
            return read();
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "Reading from the repository failed.");
            return null;
        }
    }

    /// <summary>Reads what is new in every run folder. Returns whether anything was.</summary>
    public bool Refresh()
    {
        bool changed;
        lock (_gate)
        {
            var ids = archive.RunIds();
            changed = false;
            foreach (var gone in _followed.Keys.Except(ids).ToList())
            {
                _followed.Remove(gone);
                changed = true;
            }

            foreach (var id in ids)
            {
                if (!_followed.TryGetValue(id, out var run))
                {
                    _followed[id] = run = new Followed();
                    changed = true;
                }

                changed |= Read(id, run);
            }

            if (changed)
            {
                var views = _followed.Values.Select(r => r.View!)
                    .OrderByDescending(v => v.StartedAt ?? DateTimeOffset.MinValue)
                    .ThenByDescending(v => v.RunId, StringComparer.Ordinal)
                    .ToList();
                _snapshot = new Snapshot(views, views.ToDictionary(v => v.RunId));
            }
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
                    logger.LogWarning(e, "A listener to the run feed failed.");
                }
            }
        }

        return changed;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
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
                    logger.LogWarning(e, "Reading the run folders failed; trying again.");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    /// <summary>Brings one run up to date. Whatever goes wrong is shown on that run and tried again next time.</summary>
    private bool Read(string id, Followed run)
    {
        var events = run.Events.Count;
        var problem = run.ReadProblem;
        var drivenBy = run.DrivenBy;
        var replaced = false;
        try
        {
            run.DrivenBy = archive.DrivenBy(id);
            var identity = archive.Identity(id);
            if (run.Identity.Length > 0 && identity != run.Identity)
            {
                replaced = true;
                run.Workflow = null;
                run.Events.Clear();
                run.Offset = 0;
            }

            run.Identity = identity;
            run.Workflow ??= archive.Workflow(id);
            var read = archive.Events(id).ReadFrom(run.Offset);
            if (read.Offset < run.Offset)
            {
                replaced = true;
                run.Events.Clear();
                read = archive.Events(id).ReadFrom(0);
            }

            run.Events.AddRange(read.Events);
            run.Offset = read.Offset;
            run.ReadProblem = read.Problem;
        }
        catch (Exception e)
        {
            run.ReadProblem = e.Message;
        }

        if (run.View is not null && !replaced && run.Events.Count == events && run.ReadProblem == problem && run.DrivenBy == drivenBy)
        {
            return false;
        }

        try
        {
            run.View = RunView.Build(id, run.Workflow ?? new Workflow { Id = "" }, run.Events) with { Problem = run.ReadProblem, DrivenBy = run.DrivenBy };
        }
        catch (Exception e)
        {
            run.View = new RunView { RunId = id, Problem = e.Message };
        }

        return true;
    }

    private sealed record Snapshot(IReadOnlyList<RunView> Runs, IReadOnlyDictionary<string, RunView> ById);

    private sealed class Followed
    {
        public Workflow? Workflow;
        public List<RunEvent> Events { get; } = [];
        public long Offset;
        public string Identity = "";
        public string? ReadProblem;
        public int? DrivenBy;
        public RunView? View;
    }
}
