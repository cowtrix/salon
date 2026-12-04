namespace Salon.Engine;

/// <summary>
/// What <see cref="FrictionReader"/> gives, for one who asks often: a task's items are held while its log and
/// workflow are as long and as old as when they were read. Held in memory only. A task that could not be read is
/// read again each time.
/// </summary>
public sealed class FrictionMemory
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, (string Stamp, IReadOnlyList<ListedFriction> Items)> _held = new(StringComparer.Ordinal);

    /// <summary>As <see cref="FrictionReader.All"/>.</summary>
    public FrictionList All(TaskArchive archive) => FrictionReader.Gathered(archive.TaskIds(), id => Of(archive, id));

    /// <summary>One task's items, newest first, or the task as skipped.</summary>
    public FrictionList One(TaskArchive archive, string taskId) => FrictionReader.Gathered([taskId], id => Of(archive, id));

    private (IReadOnlyList<ListedFriction>? Items, string? Why) Of(TaskArchive archive, string taskId)
    {
        string log, stamp;
        try
        {
            log = archive.Events(taskId).Path;
            // Taken before reading, so that what is written meanwhile is read the next time.
            stamp = SpendingLimit.Stamps([log, Path.Combine(Path.GetDirectoryName(log)!, "workflow.json")]);
        }
        catch (Exception e)
        {
            return (null, e.Message);
        }

        lock (_gate)
        {
            if (_held.TryGetValue(log, out var held) && held.Stamp == stamp)
            {
                return (held.Items, null);
            }
        }

        var read = FrictionReader.Of(archive, taskId);
        lock (_gate)
        {
            if (read.Items is { } items)
            {
                _held[log] = (stamp, items);
            }
            else
            {
                _held.Remove(log);
            }
        }

        return read;
    }
}
