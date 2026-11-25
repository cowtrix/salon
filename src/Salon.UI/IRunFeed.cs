using Salon.Core;

namespace Salon.UI;

/// <summary>A repository on the machine's list. One whose folder has gone, or is no longer a repository, is missing.</summary>
public sealed record RepositoryView(string Key, string Path, bool Missing = false);

/// <summary>Everything the pages know about repositories and runs. They reach no file, process or git themselves.</summary>
public interface IRunFeed
{
    public const string Summary = "summary.md";
    public const string Outcome = "outcome.md";

    /// <summary>In the order of the list. A snapshot: it is replaced, never changed.</summary>
    IReadOnlyList<RepositoryView> Repositories { get; }

    /// <summary>Why the list of repositories cannot be read, while what is shown is the last reading of it.</summary>
    string? Problem { get; }

    /// <summary>The runs of every repository, newest first, each naming its repository. A snapshot.</summary>
    IReadOnlyList<RunView> Runs { get; }

    RunView? Find(string repository, string runId);

    /// <summary>The diff from the run's base commit to the end of its work, or null when it cannot be produced.</summary>
    Task<string?> ChangeAsync(string repository, string runId);

    /// <summary>The text of <see cref="Summary"/> or <see cref="Outcome"/>, or null when it has not been written.</summary>
    Task<string?> RecordAsync(string repository, string runId, string fileName);

    /// <summary>Raised on any thread after a snapshot was replaced.</summary>
    event Action? Changed;
}
