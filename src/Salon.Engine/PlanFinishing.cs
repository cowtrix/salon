using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>Finished plans' documents moved into <c>done/</c>, or why none was.</summary>
/// <param name="Documents">Their new paths from the top of the checkout, in the order named.</param>
public sealed record PlansFinished(IReadOnlyList<string> Documents, string? Commit, IReadOnlyList<string> Refusals);

/// <summary>
/// Moves the documents of plans with no step left into <c>done/</c>, in one commit: for <c>salon plan finish</c>,
/// and of itself after what may have left a plan no step.
/// </summary>
public static class PlanFinishing
{
    public static PlansFinished Finish(string folder, IReadOnlyList<Address> plans, ISourceControl sourceControl, LandedWork landedWork)
    {
        var main = PlanLandings.Open(folder, sourceControl).MainRootFolder;
        return Finish(PlanLandings.Open(main, sourceControl), plans, landedWork);
    }

    /// <summary>
    /// Moves a plan that a landing, a mark or an approved change has left finished. Empty where it was moved or has
    /// work open; why not where it is finished and was not moved. It never throws for what keeps a plan from being
    /// moved, as what came before it stands. Call it once that is recorded, outside <see cref="PlanLog.Append"/>.
    /// </summary>
    internal static IReadOnlyList<string> OfItself(IRepository repository, Address plan, LandedWork landedWork)
    {
        try
        {
            var state = new PlanLog(repository.MainRootFolder, plan).State();
            // Read as the repository's branch has it: a mark made while another branch is checked out is not on disk.
            if (state is not { Into: { } into, Document: { } path }
                || PlanMarksDone.OnInto(repository, plan, state) is not { } document
                || document.Open().Count > 0
                || repository.FileExistsAt(repository.ResolveBranch(into), PlanFiles.Finished(path)))
            {
                return [];
            }

            if (repository.CheckedOutBranch() != into)
            {
                return [NotMoved(plan, $"{into} is not checked out. Switch to it and run `salon plan finish {plan}`.")];
            }

            return [.. Finish(repository, [plan], landedWork).Refusals.Select(why => NotMoved(plan, why))];
        }
        catch (Exception e) when (Expected(e))
        {
            return [NotMoved(plan, e.Message.ReplaceLineEndings(" "))];
        }
    }

    /// <summary>What a move may throw for how the repository or its files stand.</summary>
    internal static bool Expected(Exception e) =>
        e is SourceControlException or SalonSetupException or IOException or UnauthorizedAccessException or JsonException;

    internal static string NotMoved(Address plan, string why)
    {
        var named = $"{plan}: ";
        return $"{plan} is finished, and was not moved to plans/done: {(why.StartsWith(named, StringComparison.Ordinal) ? why[named.Length..] : why)}";
    }

    private static PlansFinished Finish(IRepository repository, IReadOnlyList<Address> plans, LandedWork landedWork)
    {
        var main = repository.MainRootFolder;
        if (PlanDocumentMoves.Refusal(repository, out var branch) is { } unready)
        {
            return Refused(unready);
        }

        var head = repository.Head();
        var isIn = landedWork.In(repository);
        var refusals = new List<string>();
        var moves = new List<(Address Plan, string From, string To)>();
        foreach (var plan in plans.Distinct())
        {
            // A commit would move a plan's branch from where salon left it.
            if (branch == plan.Branch)
            {
                refusals.Add($"{plan}: its branch, {branch}, is checked out. Switch to the repository's branch.");
            }
            else if (Refusal(repository, main, plan, branch, head, isIn, out var path) is { } why)
            {
                refusals.Add($"{plan}: {why}");
            }
            else
            {
                moves.Add((plan, path, PlanFiles.Finished(path)));
            }
        }

        if (refusals.Count > 0)
        {
            return Refused([.. refusals]);
        }

        // A commit names one plan in its prefix, so several are named in its line, and in the body too where the line is full.
        var named = string.Join(", ", moves.Select(m => m.Plan));
        var line = $"Finished: {named} moved to plans/done";
        var message = moves is [var only]
            ? CommitLines.Message(CommitKind.Plan, "Finished: moved to plans/done") with { Plan = only.Plan }
            : line.Length <= CommitMessage.LineLimit
                ? CommitLines.Message(CommitKind.Plan, line)
                : CommitLines.Message(CommitKind.Plan, $"Finished: {moves.Count} plans moved to plans/done") with { Body = named };

        var (moved, notMoved) = PlanDocumentMoves.Move(repository, branch, $"{moves[0].Plan}-finish", [.. moves.Select(m => (m.From, m.To))], message);
        return notMoved is not null ? Refused(notMoved) : new([.. moves.Select(m => m.To)], moved, []);
    }

    /// <summary>Why a plan may not be finished; null, with its document's path, where it may.</summary>
    private static string? Refusal(IRepository repository, string main, Address plan, string branch, string head, Func<string, string, bool> isIn, out string path)
    {
        path = "";
        var documents = PlanFiles.PathsOf(main, plan);
        var open = documents.Where(d => !PlanFiles.IsFinished(d) && !PlanFiles.IsDeclined(d)).ToList();
        if (open is not [var found])
        {
            return open.Count > 1 ? $"{string.Join(" and ", open)} both have its address. Keep one."
                : documents.FirstOrDefault(PlanFiles.IsDeclined) is { } declined ? $"it was declined: {declined}. Leave it out."
                : documents is [var done, ..] ? $"it is finished already: {done}. Leave it out."
                : $"no document in {Plans.Folder}/ has this address. `salon plan check` lists the plans there are.";
        }

        path = found;
        if (documents.Contains(PlanFiles.Finished(found)))
        {
            return $"{PlanFiles.Finished(found)} is there already. Rename or delete one of the two.";
        }

        PlanState state;
        try
        {
            state = new PlanLog(main, plan).State();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return $"its log cannot be read, so whether it still runs is not known: {e.Message}";
        }

        if (state.Approved && Held(repository, plan, state, branch, head, isIn) is { } held)
        {
            return held;
        }

        var file = Path.Combine(main, found);
        var text = File.ReadAllText(file);
        if (PlanDocumentMoves.Uncommitted(repository, head, found, text) is { } uncommitted)
        {
            return uncommitted;
        }

        var document = Plans.Read(plan, text);
        // A box that is not read as a step, or one in a block left open, may be a step that is not done.
        if (document.Problems.FirstOrDefault(p => p.Code is PlanProblemCode.NotAStep or PlanProblemCode.OpenFence) is { } unread)
        {
            return $"not every step of {found} can be read. {unread.Message} Correct it and commit.";
        }

        var left = document.Open();
        return left.Count == 0
            ? null
            : $"{(left.Count == 1 ? "step" : "steps")} {string.Join(", ", left)} {(left.Count == 1 ? "is" : "are")} neither ticked nor dropped in {found}. Build and tick what is left, or mark it dropped and commit.";
    }

    /// <summary>What of an approved plan still waits or has not landed; null where nothing does.</summary>
    private static string? Held(IRepository repository, Address plan, PlanState state, string branch, string head, Func<string, string, bool> isIn)
    {
        if (state.Tasks.Where(t => t is { Dropped: false, Discarded: false, Merged: null }).ToList() is [var task, ..])
        {
            return $"task {(task.Address.Length > 0 ? task.Address : task.TaskId)} is under way. Let it be merged, or end it with `salon decline {task.TaskId}`.";
        }

        if (state.Change is { } change)
        {
            return $"change {change.Number} waits on you. Decide it first: `salon plan change {plan} approve {change.Number}` or `decline {change.Number}`.";
        }

        if ((state.Approving ?? state.Landing) is { } landing)
        {
            return $"a landing waits at gate {landing.Gate}. Decide it first: `salon plan show {plan}` says how.";
        }

        // A declined plan's branch is never to land.
        return state.Declined is null && state.Branch is { } own && repository.BranchExists(own) && !isIn(repository.ResolveBranch(own), head)
            ? $"its branch, {own}, holds work that is not on {branch}. Land the plan, or switch to the branch it landed in."
            : null;
    }

    private static PlansFinished Refused(params string[] refusals) => new([], null, refusals);
}
