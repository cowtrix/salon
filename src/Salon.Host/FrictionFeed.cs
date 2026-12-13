using System.Collections.Concurrent;
using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host;

/// <summary>Gives the pages the friction of the listed repositories' tasks, worked out from their logs. It writes nothing.</summary>
/// <param name="open">Opens the repository at a path.</param>
internal sealed class FrictionFeed(ITaskFeed tasks, IUsageFeed usage, ILogger<FrictionFeed> logger, Func<string, TaskArchive>? open = null, ISourceControl? sourceControl = null) : IFrictionFeed
{
    private readonly FrictionMemory _memory = new();

    // Opening a repository asks source control, and the pages ask at every change of a task.
    private readonly ConcurrentDictionary<string, TaskArchive> _archives = new();
    private readonly ConcurrentDictionary<string, string> _warned = new();
    private readonly Func<string, TaskArchive> _open = open ?? (path => new TaskArchive(path, sourceControl));

    public TimeZoneInfo Zone => usage.Zone;

    public SalonConfig? Config(string repository) => usage.Config(repository);

    public event Action? Changed
    {
        add => usage.Changed += value;
        remove => usage.Changed -= value;
    }

    public FrictionShown? OfRepository(string repository) => Read(repository, _memory.All);

    public FrictionShown? OfTask(string repository, string taskId) => Read(repository, archive => _memory.One(archive, taskId));

    private FrictionShown? Read(string repository, Func<TaskArchive, FrictionList> read)
    {
        if (tasks.Repositories.FirstOrDefault(r => r.Key == repository) is not { Missing: false } found)
        {
            return null;
        }

        try
        {
            var list = read(_archives.GetOrAdd(found.Path, _open));
            _warned.TryRemove(found.Path, out _);
            return new FrictionShown(
                [.. list.Items.Select(listed => new ShownFriction(listed.Item, listed.Task))],
                [.. list.Skipped.Select(skipped => new UnreadTask(skipped.TaskId, skipped.Why))]);
        }
        // This is read while a page is drawn, and an error that got out would end the page.
        catch (Exception e) when (e is not OperationCanceledException)
        {
            _archives.TryRemove(found.Path, out _);
            if (!_warned.TryGetValue(found.Path, out var last) || last != e.Message)
            {
                _warned[found.Path] = e.Message;
                logger.LogWarning(e, "The friction of {Path} could not be read.", found.Path);
            }

            return null;
        }
    }
}
