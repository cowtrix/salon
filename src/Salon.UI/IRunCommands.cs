namespace Salon.UI;

/// <summary>What became of a command: whether it was taken up, what to tell the person, and the run it concerns.</summary>
public sealed record CommandOutcome(bool Done, string Message, string? RunId = null);

/// <summary>
/// The things a page may ask to have done to runs. The pages do none of it themselves, and a host that offers no
/// commands leaves them showing what to type in a terminal.
/// </summary>
public interface IRunCommands
{
    /// <summary>The workflows a run may be started with. A page offers these and sends back one of them.</summary>
    IReadOnlyList<string> Workflows { get; }

    /// <summary>Done once the run exists and is being driven, with its id.</summary>
    Task<CommandOutcome> StartAsync(string task, string workflow, long? budget);

    /// <summary>Done once the decision is in the run's log.</summary>
    Task<CommandOutcome> DecideAsync(string runId, bool approve, string reason);
}
