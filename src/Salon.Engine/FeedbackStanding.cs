using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Feedback as it reads now: a piece taken up by work that has landed in the reading repository reads as done. It is
/// worked out at each reading and written nowhere, so what takes a landing back takes this back too. What cannot be
/// told reads as stored.
/// </summary>
public sealed class FeedbackStanding(FeedbackStore store, RepositoryReader reader, LandedWork landedWork)
{
    /// <summary>
    /// The listing, with each taken-up piece whose work is done reading as done. Such a piece keeps its work, and says
    /// no agent set its state. No repository is opened where no piece is taken up.
    /// </summary>
    public FeedbackListing Of(FeedbackListing listing)
    {
        var named = listing.Pieces.Where(p => p.State.Status == FeedbackStatus.TakenUp).Select(p => p.State.Work).OfType<string>()
            .ToHashSet(StringComparer.Ordinal);
        if (named.Count == 0 || Judging() is not { } isDone)
        {
            return listing;
        }

        var done = named.Where(isDone).ToHashSet(StringComparer.Ordinal);
        return listing with
        {
            Pieces =
            [
                .. listing.Pieces.Select(p => p.State is { Status: FeedbackStatus.TakenUp, Work: { } work } && done.Contains(work)
                    ? p with { State = p.State with { Status = FeedbackStatus.Done, SetBy = null } }
                    : p),
            ],
        };
    }

    /// <summary>Whether a named work is done, in the reading repository as it now stands; null where none can be asked.</summary>
    private Func<string, bool>? Judging()
    {
        try
        {
            if (store.ReadingRepository() is not { } named)
            {
                return null;
            }

            // So that the head and the branches are asked anew at each reading.
            reader.Forget();
            var repository = SourceRepositories.Open(reader, named.Path);
            var (archive, isIn) = (TaskArchive.OfMain(repository), landedWork.In(repository));
            return work => IsDone(repository, archive, isIn, work);
        }
        catch (Exception e) when (e is FeedbackException || CannotTell(e))
        {
            return null;
        }
    }

    /// <summary>A task by its address or id, or a plan by its address. Any other name, a plan's step too, is never done.</summary>
    private static bool IsDone(IRepository repository, TaskArchive archive, Func<string, string, bool> isIn, string work)
    {
        try
        {
            return Addresses.Parse(work) switch
            {
                { Kind: Addresses.Plan } plan => PlanDone(repository, plan),
                { Kind: Addresses.Task } task => archive.TaskIdOf(task) is { } id && TaskDone(repository, archive, isIn, id),
                _ => archive.TaskIds().Contains(work) && TaskDone(repository, archive, isIn, work),
            };
        }
        catch (Exception e) when (CannotTell(e))
        {
            return false;
        }
    }

    /// <summary>
    /// The log's merge is not enough: a landing that is rejected sets the plan's branch back, and the log goes on
    /// saying merged.
    /// </summary>
    private static bool TaskDone(IRepository repository, TaskArchive archive, Func<string, string, bool> isIn, string id)
    {
        var read = archive.Events(id).ReadFrom(0);
        if (read.Problem is not null || TaskState.Fold(read.Events) is not { Merge: { Commit: { } commit, Into: var into } } task)
        {
            return false;
        }

        // A declined plan's branch still holds what was merged into it, which is work given up. It is the branch that
        // tells, as a task of no plan is merged into a plan's branch where that is checked out.
        var givenUp = PlanOf(into) is { } plan && PlanDeclines.IsDeclined(repository, plan);
        return (!givenUp && into is not null && repository.BranchExists(into) && isIn(commit, repository.ResolveBranch(into)))
            || isIn(commit, repository.Head());
    }

    /// <summary>The plan whose branch this is; null for any other branch.</summary>
    private static Address? PlanOf(string? branch) =>
        branch?.Split('/') is [var prefix, var rest]
        && Addresses.Parse($"{prefix}-{rest}".ToUpperInvariant()) is { Kind: Addresses.Plan } plan
        && plan.Branch == branch
            ? plan
            : null;

    private static bool PlanDone(IRepository repository, Address plan)
    {
        var main = repository.MainRootFolder;
        var state = new PlanLog(main, plan).State();
        if (state.Declined is not null || PlanFiles.PathsOf(main, plan).Any(PlanFiles.IsDeclined))
        {
            return false;
        }

        return state.Approved
            ? PlanMarksDone.OnInto(repository, plan, state) is { } document && document.Open().Count == 0
            : repository.ListFilesAt(repository.Head(), PlanFiles.DoneFolder).Any(path => Plans.AddressOf(Path.GetFileName(path)) == plan);
    }

    // Json gives NotSupportedException for a log line that names no kind of event.
    private static bool CannotTell(Exception e) =>
        e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or ArgumentException or SourceControlException;
}
