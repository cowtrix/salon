namespace Salon.UI;

/// <summary>What became of a command: whether it was taken up, what to tell the person, and the task it concerns.</summary>
public sealed record CommandOutcome(bool Done, string Message, string? TaskId = null);

/// <summary>
/// The things a page may ask to have done. The pages do none of it themselves, and a host that offers no
/// commands leaves them showing what to type in a terminal. A repository is named by its key.
/// </summary>
public interface ITaskCommands
{
    /// <summary>The workflows a task in the repository may be started with. A page offers these and sends back one of them.</summary>
    IReadOnlyList<string> Workflows(string repository);

    /// <summary>Done once the task exists and is being driven, with its id.</summary>
    Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget);

    /// <summary>Done once the decision is in the task's log.</summary>
    Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason);

    /// <summary>Lists the repository that holds the folder at <paramref name="path"/>.</summary>
    Task<CommandOutcome> AddRepositoryAsync(string path);

    /// <summary>Takes a repository off the list. Nothing in the repository is touched.</summary>
    Task<CommandOutcome> RemoveRepositoryAsync(string repository);

    /// <summary>Says something to the node named. Refused for a node that may not be talked to.</summary>
    Task<CommandOutcome> SendAsync(string nodeId, string text);

    /// <summary>
    /// Answers an open widget in the node's conversation with one of its options or with text. Refused for a node
    /// that may not be talked to, an item that is not an open widget, an option it does not have, or neither an option nor text.
    /// </summary>
    Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text);

    /// <summary>
    /// Archives a task, or brings it back. Done once the task feed shows it so. Refused for a task that is
    /// running, and by a host that keeps no archive.
    /// </summary>
    Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive) =>
        Task.FromResult(new CommandOutcome(false, "This server keeps no archive."));

    /// <summary>A task may be archived unless it is running with something driving it.</summary>
    static bool MayArchive(Salon.Core.TaskView task) => task.Finished || task.Outcome != Salon.Core.TaskOutcome.Running || task.DrivenBy is null;
}
