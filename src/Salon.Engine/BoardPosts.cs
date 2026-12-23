using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>Where a task that splits or rewrites plans has come to.</summary>
public enum Reshape
{
    Started,
    Landed,
    Dropped,
}

/// <summary>
/// Salon's own posts on a repository's board, of what became of its plans and tasks. Each is called once what it
/// tells of is recorded, by what recorded it. Nothing is thrown: a post that cannot be made is written to
/// <see cref="FailuresFile"/> in the data folder, since what it tells of has happened.
/// </summary>
/// <param name="dataFolder">Salon's data folder. Without it, and for a repository not on its list, there is no board and nothing is posted.</param>
public sealed class BoardPosts(string? dataFolder, ISourceControl sourceControl, TimeProvider time)
{
    public const string FailuresFile = "board-failures.log";

    /// <summary>Leaves room in a post for the words around a title.</summary>
    private const int TitleLimit = 200;

    /// <summary>The most plans a post names in its words, so that they stay within a post's length.</summary>
    private const int Listed = 10;

    /// <summary>A post about a plan, tagged to its owner and to each Specialist that holds it.</summary>
    /// <param name="commit">Where the plan's document is read, which the plan's log names the path of.</param>
    /// <param name="what">What became of the plan, as "was approved".</param>
    public void Plan(IRepository repository, Address plan, string commit, string what) =>
        Post(repository, $"{plan} {what}", () =>
        {
            var document = new PlanLog(repository.MainRootFolder, plan).State().Document;
            var text = (document is null ? null : repository.ReadFileAt(commit, document))?.TrimStart('\uFEFF') ?? "";
            var holders = SpecialistLoader.Load(repository).Loaded
                .Select(s => s.Definition.Name)
                .Where(name => SpecialistAgent.Holds(text, name));
            return new BoardDraft(BoardAgent.Salon, $"Plan {plan}{Titled(PlanView.TitleOf(text))} {what}.")
            {
                Tags = [BoardAgent.Owner(plan.ToString()), .. holders.Select(BoardAgent.Specialist)],
                Plans = [plan.ToString()],
            };
        });

    /// <summary>
    /// A post, tagged to the owner of <paramref name="waiting"/>, that steps of it wait on a drafted plan that will not
    /// meet the wait. The wait stays, and the steps stay held until its braces are changed.
    /// </summary>
    /// <param name="steps">The letters of the waiting plan's steps.</param>
    /// <param name="why">What became of the drafted plan, as "was declined".</param>
    public void Stranded(IRepository repository, Address waiting, Address plan, IReadOnlyList<string> steps, string why) =>
        Post(repository, $"{waiting} waits on {plan}, which {why}", () =>
            new BoardDraft(BoardAgent.Salon,
                $"Plan {waiting}, {(steps.Count == 1 ? "step" : "steps")} {string.Join(", ", steps)}, {(steps.Count == 1 ? "waits" : "wait")} on plan {plan}, which {why}. The wait is never to be met. {(steps.Count == 1 ? "The step stays" : "The steps stay")} held until the wait is changed.")
            {
                Tags = [BoardAgent.Owner(waiting.ToString())],
                Plans = [waiting.ToString(), plan.ToString()],
            });

    /// <summary>A post that a plan's landing was merged.</summary>
    public void Landed(IRepository repository, Address plan, LandingMerged merged) =>
        Plan(repository, plan, merged.Commit, $"landed at gate {merged.Gate}");

    /// <summary>
    /// A post about the plans a task splits or rewrites, tagged to the owner of each and to each Specialist that
    /// holds one. A Specialist counts as holding a plan by its document as it is now or as it was at
    /// <paramref name="began"/>, so that one the task's own change took off the plan is still told.
    /// </summary>
    /// <param name="began">The commit the task began from.</param>
    public void Reshaping(IRepository repository, IReadOnlyList<string> plans, string taskId, string? address, string? began, Reshape now) =>
        Post(repository, $"the reshaping by {taskId}, {now}", () =>
        {
            var commits = new[] { repository.Head(), began }.OfType<string>().Distinct().ToList();
            var texts = plans.SelectMany(plan =>
            {
                if (Addresses.Parse(plan) is not { } at)
                {
                    return [];
                }

                IEnumerable<string> documents = PlanFiles.PathsOf(repository.MainRootFolder, at);
                if (new PlanLog(repository.MainRootFolder, at).State().Document is { } logged)
                {
                    documents = documents.Append(logged);
                }

                return documents.SelectMany(path => commits.Select(commit => repository.ReadFileAt(commit, path)?.TrimStart('\uFEFF')));
            }).OfType<string>().ToList();
            var holders = SpecialistLoader.Load(repository).Loaded
                .Select(s => s.Definition.Name)
                .Where(name => texts.Any(text => SpecialistAgent.Holds(text, name)));

            var (noun, one) = plans.Count == 1 ? ("Plan", true) : ("Plans", false);
            var listed = plans.Count > Listed ? $"{string.Join(", ", plans.Take(Listed))} and {plans.Count - Listed} more" : string.Join(", ", plans);
            var task = address ?? taskId;
            var text = now switch
            {
                Reshape.Started => $"{noun} {listed} {(one ? "is" : "are")} being split or rewritten by task {task}.",
                Reshape.Landed => $"The splitting or rewriting of {noun.ToLowerInvariant()} {listed} by task {task} has landed.",
                _ => $"The splitting or rewriting of {noun.ToLowerInvariant()} {listed} by task {task} will not happen.",
            };
            return new BoardDraft(BoardAgent.Salon, text)
            {
                Tags = [.. plans.Select(BoardAgent.Owner), .. holders.Select(BoardAgent.Specialist)],
                Plans = [.. plans],
                Tasks = [taskId],
            };
        });

    /// <summary>Posts that an approved proposal's task, now started, splits or rewrites plans. Nothing for a proposal that does neither.</summary>
    /// <param name="root">A checkout of the repository the proposal is of.</param>
    public void Approved(string root, TaskProposed asked, string taskId, string? address)
    {
        if (dataFolder is null || asked.Reshaped.Count == 0)
        {
            return;
        }

        IRepository repository;
        try
        {
            repository = SourceRepositories.Open(sourceControl, root);
        }
        catch (Exception e)
        {
            Failed($"the reshaping by {taskId}, {Reshape.Started}", e);
            return;
        }

        Reshaping(repository, asked.Reshaped, taskId, address, null, Reshape.Started);
    }

    /// <summary>A post that a task of no plan was merged.</summary>
    public void TaskMerged(IRepository repository, string taskId, string? address, string title) =>
        Post(repository, $"{taskId} was merged", () =>
            new BoardDraft(BoardAgent.Salon, $"Task {address ?? taskId}{Titled(title)} was merged.") { Tasks = [taskId] });

    private static string Titled(string title)
    {
        var line = title.Trim().Split('\n')[0].Trim().TrimEnd('.');
        return line.Length == 0 ? "" : $", {(line.Length > TitleLimit ? $"{line[..TitleLimit]}…" : line)},";
    }

    private void Post(IRepository repository, string about, Func<BoardDraft> draft)
    {
        if (dataFolder is null)
        {
            return;
        }

        try
        {
            var root = Normalised(repository.MainRootFolder);
            var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            if (new RepositoryList(dataFolder, sourceControl).Read().FirstOrDefault(r => string.Equals(Normalised(r.Path), root, comparison)) is { } listed)
            {
                new ProjectBoard(dataFolder, listed.Key, ConfigLoader.Load(repository.MainRootFolder).Board, time).Post(draft());
            }
        }
        catch (Exception e)
        {
            Failed(about, e);
        }
    }

    private void Failed(string about, Exception failure)
    {
        try
        {
            File.AppendAllText(Path.Combine(dataFolder!, FailuresFile), $"{time.GetUtcNow():O} Not posted, {about}: {failure.Message.ReplaceLineEndings(" ")}\n");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // There is nowhere left to say it.
        }
    }

    private static string Normalised(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
}
