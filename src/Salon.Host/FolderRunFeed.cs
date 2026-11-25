using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>Follows the list of repositories and the run folders of each by reading them on a timer. It writes nothing.</summary>
public sealed class FolderRunFeed : BackgroundService, IRunFeed
{
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    /// <summary>How long a repository found missing is left before it is looked for again.</summary>
    public static readonly TimeSpan MissingInterval = TimeSpan.FromSeconds(10);

    /// <summary>How long a reading asked for by a command waits for repositories being looked for.</summary>
    public static readonly TimeSpan SeekPatience = TimeSpan.FromSeconds(5);

    private readonly IRepositorySource _source;
    private readonly ILogger<FolderRunFeed> _logger;
    private readonly TimeProvider _time;
    private readonly Func<string, RunArchive?> _open;
    private readonly Lock _gate = new();
    private readonly Dictionary<string, Watched> _watched = [];
    private IReadOnlyList<string> _order = [];
    private string? _problem;
    private bool _looked;
    private volatile Snapshot _snapshot = new([], [], new Dictionary<(string, string), RunView>(), null);

    /// <param name="open">Opens the repository at a path, or gives null when it is not there. Asked outside the feed's lock.</param>
    public FolderRunFeed(IRepositorySource source, ILogger<FolderRunFeed> logger, TimeProvider? time = null, Func<string, RunArchive?>? open = null)
    {
        _source = source;
        _logger = logger;
        _time = time ?? TimeProvider.System;
        _open = open ?? (path => RepositoryList.IsPresent(path) ? new RunArchive(path) : null);
    }

    public event Action? Changed;

    public IReadOnlyList<RepositoryView> Repositories => _snapshot.Repositories;

    public string? Problem => _snapshot.Problem;

    public IReadOnlyList<RunView> Runs => _snapshot.Runs;

    public RunView? Find(string repository, string runId) => _snapshot.ById.GetValueOrDefault((repository, runId));

    public Task<string?> ChangeAsync(string repository, string runId) =>
        Find(repository, runId) is { BaseCommit: { } from, WorkHead: { } to } && Archive(repository) is { } archive
            ? Task.Run(() => Quietly(() => archive.Change(from, to)))
            : Task.FromResult<string?>(null);

    public Task<string?> RecordAsync(string repository, string runId, string fileName)
    {
        if (Find(repository, runId) is not { } run || Archive(repository) is not { } archive)
        {
            return Task.FromResult<string?>(null);
        }

        var commit = fileName == IRunFeed.Summary ? run.SummaryCommit : run.OutcomeCommit;
        return Task.Run(() => Quietly(() => archive.Record(runId, fileName, commit)));
    }

    /// <summary>Reads the list and what is new in every run folder, waiting for repositories being looked for. Returns whether anything changed.</summary>
    public bool Refresh() => Refresh(wait: true);

    private RunArchive? Archive(string repository)
    {
        lock (_gate)
        {
            return _watched.GetValueOrDefault(repository)?.Runs?.Archive;
        }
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
            _logger.LogWarning(e, "Reading from the repository failed.");
            return null;
        }
    }

    private bool Refresh(bool wait)
    {
        IReadOnlyList<ListedRepository>? listed = null;
        string? problem = null;
        try
        {
            listed = _source.Read();
        }
        catch (RepositoryListException e)
        {
            problem = e.Message;
        }

        var changed = false;
        Task[] seeking;
        lock (_gate)
        {
            if (problem != _problem)
            {
                _problem = problem;
                changed = true;
            }

            if (listed is not null)
            {
                changed |= Follow(listed);
            }

            foreach (var repository in _watched.Values.Where(w => w.Runs is null && w.Seeking is null && (!w.Sought || _time.GetElapsedTime(w.SoughtAt) >= MissingInterval)))
            {
                repository.Seeking = Task.Run(() => Seek(repository));
            }

            seeking = [.. _watched.Values.Select(w => w.Seeking).OfType<Task>()];
        }

        if (wait)
        {
            Task.WaitAll(seeking, SeekPatience);
        }

        lock (_gate)
        {
            foreach (var repository in _watched.Values)
            {
                if (repository.Runs is null)
                {
                    continue;
                }

                if (!System.IO.Path.Exists(System.IO.Path.Combine(repository.Path, ".git")))
                {
                    repository.Runs = null;
                    repository.SoughtAt = _time.GetTimestamp();
                    changed = true;
                    continue;
                }

                changed |= repository.Runs.Refresh();
            }

            changed |= _looked;
            _looked = false;
            if (changed)
            {
                var runs = _watched.Values.SelectMany(w => w.Runs?.Views ?? [])
                    .OrderByDescending(v => v.StartedAt ?? DateTimeOffset.MinValue)
                    .ThenByDescending(v => v.RunId, StringComparer.Ordinal)
                    .ThenBy(v => v.Repository, StringComparer.Ordinal)
                    .ToList();
                var repositories = _order.Select(key => _watched[key]).Select(w => new RepositoryView(w.Key, w.Path, w.Sought && w.Runs is null)).ToList();
                _snapshot = new Snapshot(repositories, runs, runs.ToDictionary(v => (v.Repository, v.RunId)), _problem);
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
                    _logger.LogWarning(e, "A listener to the run feed failed.");
                }
            }
        }

        return changed;
    }

    /// <summary>Brings what is watched in line with the list. Returns whether the list differs from the last one followed.</summary>
    private bool Follow(IReadOnlyList<ListedRepository> listed)
    {
        var changed = false;
        foreach (var gone in _watched.Values.Where(w => !listed.Any(l => l.Key == w.Key && l.Path == w.Path)).ToList())
        {
            _watched.Remove(gone.Key);
            changed = true;
        }

        foreach (var repository in listed)
        {
            if (!_watched.ContainsKey(repository.Key))
            {
                _watched[repository.Key] = new Watched(repository.Key, repository.Path);
                changed = true;
            }
        }

        var order = listed.Select(l => l.Key).ToList();
        changed |= !order.SequenceEqual(_order);
        _order = order;
        return changed;
    }

    private void Seek(Watched repository)
    {
        RunArchive? archive = null;
        try
        {
            archive = _open(repository.Path);
        }
        catch (Exception e)
        {
            _logger.LogWarning(e, "Looking for the repository at {Path} failed.", repository.Path);
        }

        lock (_gate)
        {
            _looked |= !repository.Sought || archive is not null;
            repository.Seeking = null;
            repository.Sought = true;
            repository.SoughtAt = _time.GetTimestamp();
            repository.Runs = archive is null ? null : new RepositoryRuns(repository.Key, archive);
        }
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
                    Refresh(wait: false);
                }
                catch (Exception e)
                {
                    _logger.LogWarning(e, "Reading the run folders failed; trying again.");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private sealed record Snapshot(
        IReadOnlyList<RepositoryView> Repositories,
        IReadOnlyList<RunView> Runs,
        IReadOnlyDictionary<(string Repository, string RunId), RunView> ById,
        string? Problem);

    private sealed class Watched(string key, string path)
    {
        public string Key => key;
        public string Path => path;

        /// <summary>Null until the repository has been found, and again once its folder has gone.</summary>
        public RepositoryRuns? Runs;
        public Task? Seeking;
        public bool Sought;
        public long SoughtAt;
    }

    /// <summary>The runs of one repository as last read.</summary>
    private sealed class RepositoryRuns(string key, RunArchive archive)
    {
        private readonly Dictionary<string, Followed> _followed = [];

        public RunArchive Archive => archive;

        public IReadOnlyList<RunView> Views { get; private set; } = [];

        /// <summary>Reads what is new in every run folder. Returns whether anything was.</summary>
        public bool Refresh()
        {
            var ids = archive.RunIds();
            var changed = false;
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
                Views = [.. _followed.Values.Select(r => r.View!)];
            }

            return changed;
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
                run.View = RunView.Build(id, run.Workflow ?? new Workflow { Id = "" }, run.Events) with { Repository = key, Problem = run.ReadProblem, DrivenBy = run.DrivenBy };
            }
            catch (Exception e)
            {
                run.View = new RunView { RunId = id, Repository = key, Problem = e.Message };
            }

            return true;
        }
    }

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
