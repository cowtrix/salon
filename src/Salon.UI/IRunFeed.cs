using Salon.Core;

namespace Salon.UI;

/// <summary>Everything the pages know about runs. They reach no file, process or git themselves.</summary>
public interface IRunFeed
{
    public const string Summary = "summary.md";
    public const string Outcome = "outcome.md";

    string Repository { get; }

    /// <summary>Newest first. A snapshot: it is replaced, never changed.</summary>
    IReadOnlyList<RunView> Runs { get; }

    RunView? Find(string runId);

    /// <summary>The diff from the run's base commit to the end of its work, or null when it cannot be produced.</summary>
    Task<string?> ChangeAsync(string runId);

    /// <summary>The text of <see cref="Summary"/> or <see cref="Outcome"/>, or null when it has not been written.</summary>
    Task<string?> RecordAsync(string runId, string fileName);

    /// <summary>Raised on any thread after <see cref="Runs"/> was replaced.</summary>
    event Action? Changed;
}
