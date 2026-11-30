namespace Salon.Host;

/// <summary>
/// Ends the tasks of a plan the user declines. It is apart from <see cref="IPlanCommands"/>, which is what the
/// server does by itself: only the user's move ends a task.
/// </summary>
public interface IPlanTaskEnding
{
    /// <summary>
    /// Ends a task of the listed repository of that key as <c>salon abandon</c> does, and answers once it has
    /// ended: true when it was.
    /// </summary>
    Task<bool> EndTaskAsync(string repository, string taskId, string reason);
}
