using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Feedback as it reads now: a piece taken up by work that has landed in the reading repository reads as done. A task
/// that wrote a plan has landed its work only once that plan is done too. It is worked out at each reading and written
/// nowhere, so what takes a landing back takes this back too. What cannot be told reads as stored.
/// </summary>
public sealed class FeedbackStanding(FeedbackStore store, RepositoryReader reader, LandedWork landedWork)
{
    /// <param name="Plans">The plans a landed task wrote, where they keep it from being done.</param>
    private sealed record Judged(bool Done, IReadOnlyList<string>? Plans = null);

    private static readonly Judged NotDone = new(false);

    /// <summary>
    /// The listing, with each taken-up piece whose work is done reading as done. Such a piece keeps its work, and says
    /// no agent set its state. One that waits on the plans its task wrote names them. No repository is opened where no
    /// piece is taken up.
    /// </summary>
    public FeedbackListing Of(FeedbackListing listing)
    {
        var named = listing.Pieces.Where(p => p.State.Status == FeedbackStatus.TakenUp).Select(p => p.State.Work).OfType<string>()
            .ToHashSet(StringComparer.Ordinal);
        if (named.Count == 0 || Judging() is not { } judge)
        {
            return listing;
        }

        var judged = named.ToDictionary(work => work, judge, StringComparer.Ordinal);
        return listing with
        {
            Pieces =
            [
                .. listing.Pieces.Select(p => p.State is { Status: FeedbackStatus.TakenUp, Work: { } work }
                    ? p with
                    {
                        State = judged[work].Done
                            ? p.State with { Status = FeedbackStatus.Done, SetBy = null }
                            : p.State with { Plans = judged[work].Plans },
                    }
                    : p),
            ],
        };
    }

    /// <summary>How a named work stands in the reading repository as it now is; null where none can be asked.</summary>
    private Func<string, Judged>? Judging()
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
            return work => Judge(repository, archive, isIn, work);
        }
        catch (Exception e) when (e is FeedbackException || CannotTell(e))
        {
            return null;
        }
    }

    /// <summary>A task by its address or id, or a plan by its address. Any other name, a plan's step too, is never done.</summary>
    private static Judged Judge(IRepository repository, TaskArchive archive, Func<string, string, bool> isIn, string work)
    {
        try
        {
            return Addresses.Parse(work) switch
            {
                { Kind: Addresses.Plan } plan => new(PlanDone(repository, plan)),
                { Kind: Addresses.Task } task => archive.TaskIdOf(task) is { } id ? OfTask(repository, archive, isIn, id) : NotDone,
                _ => archive.TaskIds().Contains(work) ? OfTask(repository, archive, isIn, work) : NotDone,
            };
        }
        catch (Exception e) when (CannotTell(e))
        {
            return NotDone;
        }
    }

    /// <summary>
    /// The log's merge is not enough: a landing that is rejected sets the plan's branch back, and the log goes on
    /// saying merged.
    /// </summary>
    private static Judged OfTask(IRepository repository, TaskArchive archive, Func<string, string, bool> isIn, string id)
    {
        var read = archive.Events(id).ReadFrom(0);
        if (read.Problem is not null || TaskState.Fold(read.Events) is not { Merge: { Commit: { } commit, Into: var into } } task)
        {
            return NotDone;
        }

        // A declined plan's branch still holds what was merged into it, which is work given up. It is the branch that
        // tells, as a task of no plan is merged into a plan's branch where that is checked out.
        var givenUp = PlanOf(into) is { } plan && PlanDeclines.IsDeclined(repository, plan);
        var landed = (!givenUp && into is not null && repository.BranchExists(into) && isIn(commit, repository.ResolveBranch(into)))
            || isIn(commit, repository.Head());
        if (!landed)
        {
            return NotDone;
        }

        var given = task.RewrittenPlans.Select(p => p.Plan).Prepend(task.WritesPlan)
            .Select(Addresses.Parse).OfType<Address>().Distinct().ToList();
        if (given.Count == 0)
        {
            return new(true);
        }

        // A commit that is gone lists no files, which would read as a task that wrote no plan.
        if (!repository.HasCommit(commit))
        {
            return NotDone;
        }

        // A plan's address is given before its document exists, so a task may end without writing one.
        var held = new[] { Plans.Folder, PlanFiles.DoneFolder, PlanFiles.DeclinedFolder }
            .SelectMany(folder => repository.ListFilesAt(commit, folder))
            .Select(path => Plans.AddressOf(Path.GetFileName(path)))
            .ToHashSet();
        var written = given.Where(p => held.Contains(p)).ToList();
        return written.All(p => PlanDone(repository, p)) ? new(true) : new(false, [.. written.Select(p => p.ToString())]);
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
