using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;

namespace Salon.Host.Tests;

// What the host's first-tier tests over simulated repositories share. These types start no process, and must not name a
// type that does: TestTierTests would then count every test that uses them as starting one.

/// <summary>
/// A task archive over a given source control, in a type of its own and first in this file: TestTierTests treats a
/// whole type that holds <c>new TaskArchive(</c> as a process starter, and this one starts none.
/// </summary>
internal static class SimulatedArchives
{
    public static TaskArchive ArchiveAt(this ISourceControl source, string path) => new TaskArchive(path, source);
}

internal static class Until
{
    public static void True(Func<bool> condition, string what)
    {
        var waited = Stopwatch.StartNew();
        while (!condition())
        {
            Assert.True(waited.Elapsed < TimeSpan.FromSeconds(60), $"Waited a minute for {what}.");
            Thread.Sleep(10);
        }
    }
}

internal static class SimulatedListing
{
    /// <summary>The key a list gives a repository which is the only one of its folder name.</summary>
    public static string Key(this SimulatedTestRepo repo) => RepositoryList.KeyFor(Path.GetFileName(repo.Root), []);

    public static ListedRepository Add(this ChangingList list, SimulatedTestRepo repo, string? key = null)
    {
        var listed = new ListedRepository(key ?? repo.Key(), repo.Root);
        list.Items.Add(listed);
        return listed;
    }

    /// <summary>A feed over the simulation, which alone knows the folders to be repositories.</summary>
    public static FolderTaskFeed FeedOf(this ISourceControl source, IRepositorySource list, ArchivedTasks? archive = null, string? dataFolder = null, ILogger<FolderTaskFeed>? logger = null) =>
        new(list, logger ?? NullLogger<FolderTaskFeed>.Instance, source, TestEngine.Of<OutsideMet>(source), TestEngine.Of<PlanActivityReading>(source),
            new NothingHeld(), dataFolder, TestEngine.Of<SpendingLimitFactory>(source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(source), TestEngine.Of<TaskRecordsFactory>(source), source.ArchiveAt, archive, Directory.Exists);
}

/// <summary>
/// A clock by which an hour has passed at every look. The feed holds a repository's answers about its branches for a
/// while, and drops them early only when git's own files change, which the simulation has none of.
/// </summary>
internal sealed class NothingHeld : TimeProvider
{
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => Interlocked.Add(ref _ticks, TimeSpan.TicksPerHour);
}
