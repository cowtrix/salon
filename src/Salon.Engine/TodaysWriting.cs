using Salon.Core;

namespace Salon.Engine;

public static class TodaysWriting
{
    /// <summary>
    /// What bears on writing in the repository now, for a saved task. A configuration that cannot be read leaves the
    /// built-in protected paths and the harness folders of the registered providers, so that the saved facts can still be read.
    /// </summary>
    public static TodaysBounds Bounds(string repositoryRoot, SavedTask task, SpendingLimit limit)
    {
        var config = ConfigLoader.TryWeights(repositoryRoot);
        var delegator = task.Events.OfType<TaskStarted>().FirstOrDefault()?.Specialist;
        return new(
            config is null ? Policy.ProtectedPaths(ConfigLoader.Registered) : Policy.ProtectedPaths(config),
            config is null ? TodaysInput.Build : TodaysInput.Repository,
            delegator is null || config is null ? null : limit.Grant(delegator).Grant);
    }
}
