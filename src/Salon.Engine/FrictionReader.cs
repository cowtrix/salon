using Salon.Core;

namespace Salon.Engine;

/// <summary>A friction item of a task on this machine. The address is the task's, and empty where it has none.</summary>
public sealed record ListedFriction(FrictionItem Item, string Address)
{
    /// <summary>What the task is called: its address, or its id where it has none.</summary>
    public string Task => Address.Length > 0 ? Address : Item.TaskId;
}

/// <summary>A task left out of what was worked out from the logs, its log or workflow not having been read, and why.</summary>
public sealed record SkippedLog(string TaskId, string Why);

/// <summary>The friction of a repository's tasks on this machine, newest first, and the tasks that are not in it.</summary>
public sealed record FrictionList(IReadOnlyList<ListedFriction> Items, IReadOnlyList<SkippedLog> Skipped);

/// <summary>Works out friction from the tasks' logs as they are now. Nothing of it is kept.</summary>
public static class FrictionReader
{
    /// <summary>
    /// The items of every task the archive has, newest first by each item's time; of one task's items at one time,
    /// the later in its log first. Each item is whole, so a check that passed unchanged can be given to its report
    /// reader.
    /// </summary>
    public static FrictionList All(TaskArchive archive) => Gathered(archive.TaskIds(), id => Of(archive, id));

    internal static FrictionList Gathered(IReadOnlyList<string> taskIds, Func<string, (IReadOnlyList<ListedFriction>? Items, string? Why)> of)
    {
        var items = new List<ListedFriction>();
        var skipped = new List<SkippedLog>();
        foreach (var id in taskIds)
        {
            var (found, why) = of(id);
            if (found is null)
            {
                skipped.Add(new SkippedLog(id, why!));
            }
            else
            {
                items.AddRange(found.Reverse());
            }
        }

        return new FrictionList([.. items.OrderByDescending(listed => listed.Item.At)], skipped);
    }

    /// <summary>One task's items, in the order of its log; or null and why they are not known.</summary>
    internal static (IReadOnlyList<ListedFriction>? Items, string? Why) Of(TaskArchive archive, string taskId)
    {
        try
        {
            var read = archive.Events(taskId).ReadFrom(0);
            if (read.Problem is { } problem)
            {
                return (null, problem);
            }

            if (read.Events.Count == 0)
            {
                return (null, "its log holds no event");
            }

            var address = TaskState.Fold(read.Events).Address ?? "";
            return ([.. Friction.Of(read.Events, archive.Workflow(taskId)).Select(item => new ListedFriction(item with { TaskId = taskId }, address))], null);
        }
        // A log or workflow may hold anything, and one task's must not lose the rest.
        catch (Exception e)
        {
            return (null, e.Message);
        }
    }
}
