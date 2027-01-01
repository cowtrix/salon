using Salon.Core;

namespace Salon.UI;

/// <summary>
/// A repository on the machine's list. One whose folder has gone, or is no longer a repository, is missing.
/// <see cref="Icon"/> is the address of its own picture, when it has one.
/// </summary>
public sealed record RepositoryView(string Key, string Path, bool Missing = false, string? Icon = null)
{
    /// <summary>The nodes of the repository that are paused themselves.</summary>
    public IReadOnlyList<Salon.Core.PauseNode> Paused { get; init; } = [];

    /// <summary>Why the pauses could not be read; null where they were.</summary>
    public string? PauseProblem { get; init; }

    /// <summary>The repository's merge queues that someone waits in, by branch.</summary>
    public IReadOnlyList<Salon.Core.ShownQueue> Queues { get; init; } = [];

    /// <summary>Why the merge queues could not be read; null where they were. <see cref="Queues"/> are then the last read.</summary>
    public string? QueueProblem { get; init; }

    /// <summary>Which checkout holds the key, as <see cref="Salon.Core.QuoteReference.Checkout"/>; null where the feed does not say.</summary>
    public string? Checkout { get; init; }

    /// <summary>The prefix of its addresses; null where the feed does not say, and then no address in its texts is a link.</summary>
    public string? Prefix { get; init; }

    public Salon.Core.WorldRepository World => new(Key, Missing) { Paused = Paused, PauseProblem = PauseProblem };
}

/// <summary>Everything the pages know about repositories and tasks. They reach no file, process or git themselves.</summary>
public interface ITaskFeed
{
    public const string Summary = "summary.md";
    public const string Outcome = "outcome.md";

    /// <summary>In the order of the list. A snapshot: it is replaced, never changed.</summary>
    IReadOnlyList<RepositoryView> Repositories { get; }

    /// <summary>Why the list of repositories cannot be read, while what is shown is the last reading of it.</summary>
    string? Problem { get; }

    /// <summary>The tasks of every repository that are not archived, newest first, each naming its repository. A snapshot.</summary>
    IReadOnlyList<TaskView> Tasks { get; }

    /// <summary>The archived tasks, newest first: in no list and no count, and found only by looking for them. A snapshot.</summary>
    IReadOnlyList<TaskView> Archived => [];

    /// <summary>The approved plans of every repository, each naming its repository, in the order of the list. A snapshot. A feed that has none gives none.</summary>
    IReadOnlyList<RepositoryPlan> Plans => [];

    /// <summary>The follow-ups of each repository's records, as they stand now.</summary>
    IReadOnlyList<RepositoryFollowUp> FollowUps => [];

    /// <summary>A task by its id, archived or not.</summary>
    TaskView? Find(string repository, string taskId);

    /// <summary>
    /// A task by its id with its transcripts and its checks' output, for a view of the one task. The lists' <see cref="TaskView"/>
    /// is for lists; a view of a task's steps or attempts takes the task from here. Null where there is no such task.
    /// A feed that holds every task whole answers as <see cref="Find"/> does.
    /// </summary>
    Task<TaskView?> WholeAsync(string repository, string taskId) => Task.FromResult(Find(repository, taskId));

    /// <summary>The diff from the task's base commit to the end of its work, or null when it cannot be produced.</summary>
    Task<string?> ChangeAsync(string repository, string taskId);

    /// <summary>The size of the whole change <see cref="ChangeAsync"/> shows. Null where it cannot be read.</summary>
    Task<ChangeSize?> ChangeSizeAsync(string repository, string taskId) => Task.FromResult<ChangeSize?>(null);

    /// <summary>The tasks whose work a landing brings, what earlier gates landed left out. Null where they cannot be read.</summary>
    Task<IReadOnlyList<LandingTask>?> LandingTasksAsync(string repository, Address plan, PlanLanding landing) =>
        Task.FromResult<IReadOnlyList<LandingTask>?>(null);

    /// <summary>The size and the diff of what a landing brings. Null where they cannot be read.</summary>
    Task<LandingDiff?> LandingDiffAsync(string repository, Address plan, PlanLanding landing) => Task.FromResult<LandingDiff?>(null);

    /// <summary>
    /// The plan document a planning task wrote, at the end of its work: the commit to be approved. Null for any other
    /// task, and where it cannot be read.
    /// </summary>
    Task<WrittenPlan?> PlanAsync(string repository, string taskId) => Task.FromResult<WrittenPlan?>(null);

    /// <summary>The text of <see cref="Summary"/> or <see cref="Outcome"/>, or null when it has not been written.</summary>
    Task<string?> RecordAsync(string repository, string taskId, string fileName);

    /// <summary>
    /// A picture a <c>look</c> call of the task kept, by the name its log records. Null where the log records no
    /// kept picture of that name, and where it is no longer there.
    /// </summary>
    Task<FeedbackPicture?> PictureAsync(string repository, string taskId, string name) => Task.FromResult<FeedbackPicture?>(null);

    /// <summary>Raised on any thread after a snapshot was replaced.</summary>
    event Action? Changed;
}
