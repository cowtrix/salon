using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>How a repository's other tasks stand against the number that may run at once.</summary>
/// <param name="Running">Those a process drives that are not waiting on a person, nor for their turn, nor to merge.</param>
/// <param name="Waiting">Those a process drives that wait their turn: since when, and their ids.</param>
public sealed record RunningStanding(int Running, IReadOnlyList<(DateTimeOffset Since, string TaskId)> Waiting);

/// <summary>
/// Which of a repository's tasks are running, read from their logs and locks. A task counts while a process
/// drives it and it waits on no person; one whose process is gone counts for nothing and holds no place.
/// </summary>
public sealed class RunningTasks(string repositoryRoot, ISourceControl sourceControl, TaskArchiveFactory archives)
{
    /// <summary>For static methods, which are given no factory.</summary>
    public RunningTasks(string repositoryRoot, ISourceControl sourceControl)
        : this(repositoryRoot, sourceControl, new TaskArchiveFactory(sourceControl))
    {
    }

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    private TaskArchive? _archive;
    private string? _lockPath;

    /// <summary>The repository's tasks but one.</summary>
    public RunningStanding Others(string taskId)
    {
        var archive = _archive ??= archives.For(repositoryRoot);
        var running = 0;
        var waiting = new List<(DateTimeOffset, string)>();
        foreach (var other in archive.TaskIds().Where(id => id != taskId && archive.DrivenBy(id) is not null))
        {
            // A log that cannot be read is counted for nothing. Counted as running it could hold every other task
            // back for as long as its driver lived, and two that wait could each wait on the other.
            if (Read(archive, other) is not { } state)
            {
                continue;
            }

            // One that waits for its place to merge runs nothing, and waits for no turn to start.
            if (state is not { Outcome: TaskOutcome.Running, Finished: false, MergeWaitsFor: null })
            {
                continue;
            }

            if (state.QueuedSince is { } since)
            {
                waiting.Add((since, other));
            }
            else
            {
                running++;
            }
        }

        return new RunningStanding(running, waiting);
    }

    /// <summary>
    /// A task's state from its log, read so that its driver may go on writing to it: a log held open any other way
    /// would stop the driver's next line. Null when it cannot be read.
    /// </summary>
    private static TaskState? Read(TaskArchive archive, string taskId)
    {
        try
        {
            var read = archive.Events(taskId).ReadFrom(0);
            return read.Problem is null ? TaskState.Fold(read.Events) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether a task may run now: fewer than <paramref name="limit"/> others are running, and none that waits has
    /// waited longer. <paramref name="since"/> is since when this one has waited, or null when it has only now asked.
    /// </summary>
    public static bool MayRun(RunningStanding others, string taskId, DateTimeOffset? since, int limit) =>
        others.Running < limit
        && !others.Waiting.Any(w => since is null || w.Since < since || (w.Since == since && string.CompareOrdinal(w.TaskId, taskId) < 0));

    /// <summary>Does something while no other task of the repository is deciding whether it may run.</summary>
    public T Locked<T>(Func<T> act)
    {
        if (_lockPath is null)
        {
            // Beside the repository's own records, where no checkout sees it as a new file.
            var folder = SourceRepositories.OpenOrThrow(sourceControl, repositoryRoot).SharedFolder;
            Directory.CreateDirectory(folder);
            _lockPath = Path.Combine(folder, "salon-running.lock");
        }

        var path = _lockPath;
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            FileStream held;
            try
            {
                held = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (waited.Elapsed < LockWait)
            {
                Thread.Sleep(20);
                continue;
            }

            using (held)
            {
                TaskListing.Drop();
                return act();
            }
        }
    }
}
