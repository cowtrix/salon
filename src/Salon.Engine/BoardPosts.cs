using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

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
