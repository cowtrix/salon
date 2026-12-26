using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// What Specialists ask of a plan's owner and what answers it, as the plan's log has them. Each check is made and
/// recorded in one append, so that two calls at once cannot both pass.
/// </summary>
public static class PlanRequests
{
    /// <summary>Records a Specialist's request; gives its number, or why it is refused and nothing is recorded.</summary>
    /// <param name="of">The plan's address, as the Specialist gave it.</param>
    public static (int Number, string? Refusal) Ask(IRepository repository, TimeProvider time, string specialist, string of, string words)
    {
        var unknown = $"There is no plan '{of}'.";
        if (Addresses.Parse(of) is not { Kind: Addresses.Plan } plan)
        {
            return (0, unknown);
        }

        var root = repository.MainRootFolder;
        var log = new PlanLog(root, plan);
        var state = log.State();
        var ended = $"Plan {plan} has ended. Use `{SpecialistAgent.ProposePlan}` for new work.";
        var paths = PlanFiles.PathsOf(root, plan);
        if (Over(state, paths))
        {
            return (0, ended);
        }

        if (!state.Approved)
        {
            return (0, paths.Count == 0 ? unknown : $"Plan {plan} is not approved, so nothing is asked of it. The person can send its document back.");
        }

        words = words.ReplaceLineEndings("\n").Trim();
        if (words.Length == 0 || words.Length > Core.PlanRequests.Limit)
        {
            return (0, $"The words are one to {Core.PlanRequests.Limit} characters.");
        }

        var document = Document(repository, plan, state);
        string? refusal = null;
        var number = 0;
        log.Append(time, now =>
        {
            if (Owner.Ended(plan, now, document) is not null)
            {
                refusal = ended;
                return null;
            }

            if (now.Requests.FirstOrDefault(request => request.Open && string.Equals(request.Specialist, specialist, StringComparison.OrdinalIgnoreCase)) is { } open)
            {
                refusal = $"You already asked for a change to plan {plan}, request {open.Number}, and its owner has not answered it.";
                return null;
            }

            number = now.Requests.Count + 1;
            return new ChangeAsked { Request = number, Specialist = specialist, Words = words };
        });
        return (number, refusal);
    }

    /// <summary>Whether an approved plan has ended, so that its owner answers nothing more.</summary>
    public static bool Ended(IRepository repository, Address plan, PlanState state) =>
        Over(state, PlanFiles.PathsOf(repository.MainRootFolder, plan)) || Owner.Ended(plan, state, Document(repository, plan, state)) is not null;

    // A finished plan's branch may be gone, and one can be finished without its last gate having landed.
    private static bool Over(PlanState state, IReadOnlyList<string> paths) =>
        state.Declined is not null || paths.Any(path => PlanFiles.IsFinished(path) || PlanFiles.IsDeclined(path));

    /// <summary>Records that the plan's owner declines a request; gives why it is refused, or null.</summary>
    /// <param name="asks">Reads what the owner asked for that salon has still to do.</param>
    public static string? Decline(PlanLog log, TimeProvider time, int request, string why, Func<IReadOnlyList<OwnerAsk>> asks)
    {
        string? refusal = null;
        log.Append(time, now =>
        {
            if (!now.Requests.Any(open => open.Number == request && open.Open))
            {
                refusal = $"There is no open request {request} of this plan.";
                return null;
            }

            if (asks().Any(ask => ask.Requests.Contains(request)))
            {
                refusal = $"Salon has still to put to the user the change you proposed in answer to request {request}.";
                return null;
            }

            return new RequestDeclined { Request = request, Why = why };
        });
        return refusal;
    }

    /// <summary>Whether a change may name a request: it is open, or the change that waits on the person answers it.</summary>
    public static bool MayAnswer(PlanState state, int number) =>
        state.Requests.Any(request => request.Number == number && (request.Open || Carried(request, state.Change?.Number)));

    private static bool Carried(PlanRequest request, int? change) => change is not null && request.Change == change && !request.Closed;

    private static PlanDocument? Document(IRepository repository, Address plan, PlanState state)
    {
        try
        {
            return state is { Branch: { } branch, Document: { } path } && repository.ReadFileAt(repository.ResolveBranch(branch), path) is { } text
                ? Plans.Read(plan, text)
                : null;
        }
        catch (SourceControlException)
        {
            return null;
        }
    }
}
