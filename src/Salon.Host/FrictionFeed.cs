using Salon.Core;
using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>Gives the pages the friction of the listed repositories' tasks, worked out from their logs. It writes nothing.</summary>
internal sealed class FrictionFeed(ITaskFeed tasks, IUsageFeed usage) : IFrictionFeed
{
    private readonly FrictionMemory _memory = new();

    public TimeZoneInfo Zone => usage.Zone;

    public SalonConfig? Config(string repository) => usage.Config(repository);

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
            var list = read(new TaskArchive(found.Path));
            return new FrictionShown(
                [.. list.Items.Select(listed => new ShownFriction(listed.Item, listed.Task))],
                [.. list.Skipped.Select(skipped => new UnreadTask(skipped.TaskId, skipped.Why))]);
        }
        catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
