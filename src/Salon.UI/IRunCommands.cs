namespace Salon.UI;

/// <summary>What became of a command: whether it was taken up, what to tell the person, and the run it concerns.</summary>
public sealed record CommandOutcome(bool Done, string Message, string? RunId = null);

/// <summary>
/// The things a page may ask to have done. The pages do none of it themselves, and a host that offers no
/// commands leaves them showing what to type in a terminal. A repository is named by its key.
/// </summary>
public interface IRunCommands
{
    /// <summary>The workflows a run in the repository may be started with. A page offers these and sends back one of them.</summary>
    IReadOnlyList<string> Workflows(string repository);

    /// <summary>Done once the run exists and is being driven, with its id.</summary>
    Task<CommandOutcome> StartAsync(string repository, string task, string workflow, long? budget);

    /// <summary>Done once the decision is in the run's log.</summary>
    Task<CommandOutcome> DecideAsync(string repository, string runId, bool approve, string reason);

    /// <summary>Lists the repository that holds the folder at <paramref name="path"/>.</summary>
    Task<CommandOutcome> AddRepositoryAsync(string path);

    /// <summary>Takes a repository off the list. Nothing in the repository is touched.</summary>
    Task<CommandOutcome> RemoveRepositoryAsync(string repository);
}
