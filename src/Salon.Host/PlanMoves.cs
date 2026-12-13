using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host;

/// <summary>
/// Makes a page's moves on the plans of the listed repositories, with the engine code the <c>salon plan</c>
/// commands use. A task of a declined plan is ended by <paramref name="ending"/>.
/// </summary>
/// <param name="dataFolder">Salon's data folder, where what a plan's owner used is counted and tests that passed unchanged are kept. Without it the plan's tasks alone are counted, and no test is kept.</param>
/// <param name="changed">Told after each move, whatever became of it, so that the page that asked finds what changed.</param>
public sealed class PlanMoves(
    IRepositorySource repositories,
    IPlanTaskEnding ending,
    ISourceControl sourceControl,
    string? dataFolder = null,
    Action? changed = null,
    TimeProvider? time = null,
    Func<IResourceQueue>? resources = null,
    Action<Exception>? broke = null,
    CancellationToken stopping = default) : IPlanMoves
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    /// <summary>The runs of failed checks that were asked for, done when each has ended.</summary>
    public Task Rechecks { get; private set; } = Task.CompletedTask;

    public Task<CommandOutcome> RecheckAsync(string repository, Address plan) => MakeAsync(repository, plan, (opened, _) =>
    {
        var branches = new PlanBranches(opened, sourceControl, _time) { Resources = resources?.Invoke(), DataFolder = dataFolder };
        var recheck = branches.BeginRecheck(new PlanLog(opened.MainRootFolder, plan));

        // The checks take far longer than a page is to wait for an answer.
        var run = Task.Run(async () =>
        {
            try
            {
                using (recheck)
                {
                    await recheck.RunAsync(stopping);
                }
            }
            catch (Exception e)
            {
                // Nothing is recorded, so the failure stands and may be asked about again.
                broke?.Invoke(e);
            }
            finally
            {
                changed?.Invoke();
            }
        });
        lock (_rechecking)
        {
            Rechecks = Task.WhenAll(Rechecks, run);
        }

        return new CommandOutcome(true, $"{plan}: running the failed checks again.");
    });

    private readonly Lock _rechecking = new();

    public Task<CommandOutcome> ApprovePlanAsync(string repository, Address plan, long? budget) => MakeAsync(repository, plan, (_, folder) =>
    {
        var written = PlanApprovals.AsWritten(folder, sourceControl, plan, budget, _time);
        var approved = written.Approved;
        var steps = approved.Steps.Count(s => !s.Dropped && !s.Choice);
        return new CommandOutcome(true, string.Join("\n", [
            $"{approved.Plan} approved: {steps} {(steps == 1 ? "step" : "steps")}, {approved.Budget} weighted tokens, on branch {approved.Branch}. Its tasks may write: {string.Join(", ", approved.Territory)}",
            .. written.BudgetAccount()]));
    });

    public Task<CommandOutcome> MarkStepDoneAsync(string repository, Address plan, string letter, string note) => MakeAsync(repository, plan, (opened, _) =>
    {
        var marked = PlanMarksDone.Mark(opened, sourceControl, plan, letter, PlanMarksDone.ByPage, note, _time);
        return new CommandOutcome(true, $"{plan}{letter} is marked done, and ticked on {marked.Branch}.");
    });

    public Task<CommandOutcome> ApproveLandingAsync(string repository, Address plan) => MakeAsync(repository, plan, (opened, folder) =>
    {
        Landed landed;
        try
        {
            landed = PlanLandings.Approve(opened, plan, _time, sourceControl, Spending(folder));
        }
        catch (Exception e) when (new PlanLog(opened.MainRootFolder, plan).State().Approving is not null)
        {
            return new CommandOutcome(false, $"The approval is recorded, and the landing is not known to be merged: {e.Message}");
        }

        var state = new PlanLog(opened.MainRootFolder, plan).State();
        if (landed.Commit is { } commit)
        {
            var summary = opened.FileExistsAt(commit, PlanSummary.PathOf(plan)) ? $" That was its last gate. Its summary: {PlanSummary.PathOf(plan)}" : "";
            var left = string.Concat(landed.NotTicked.Select(why => $" {why}"));
            return new CommandOutcome(true, $"{plan} landed at gate {state.Landed[^1].Gate}: {state.Into} is at {commit[..Math.Min(12, commit.Length)]}.{summary}{left}");
        }

        return landed.Held is { } held
            ? new CommandOutcome(false, $"Approved, and not merged. {held} Approve again once that is mended.")
            : new CommandOutcome(true, $"Approved, and not merged yet. Where {state.Into} has moved since the gate was shown, the server takes it in and runs the checks, and lands the plan if they pass.");
    });

    public Task<CommandOutcome> AnswerChoiceAsync(string repository, Address plan, string choice, string? option, string? words) => MakeAsync(repository, plan, (opened, _) =>
    {
        IReadOnlyList<string> said = option is null ? [words ?? ""] : words is null ? [option] : [option, words];
        var answer = PlanLandings.Answer(opened, sourceControl, plan, choice, said, _time);
        return new CommandOutcome(true, $"{plan}{choice} is answered: {answer.Said()}");
    });

    public Task<CommandOutcome> SendBackLandingAsync(string repository, Address plan, string note) => MakeAsync(repository, plan, (opened, _) =>
    {
        var revised = PlanLandings.Revise(opened, plan, note, _time);
        return new CommandOutcome(true, $"{plan}: the landing at gate {revised.Gate} is sent back. The plan's owner is given the note, and the gate is shown again once a mend is merged.");
    });

    public Task<CommandOutcome> RejectLandingAsync(string repository, Address plan, string reason) => MakeAsync(repository, plan, (opened, _) =>
    {
        var rejected = PlanLandings.Reject(opened, plan, reason, _time);
        var state = new PlanLog(opened.MainRootFolder, plan).State();
        return new CommandOutcome(true, $"{plan}: the landing at gate {rejected.Gate} is rejected. {state.Branch} as it stood is tagged {rejected.Tag}, and is set back to {state.Into}. The plan starts nothing until a change its owner proposes is approved, or it is declined.");
    });

    public Task<CommandOutcome> ApproveChangeAsync(string repository, Address plan, int number) => MakeAsync(repository, plan, (opened, _) =>
    {
        var approved = PlanChanges.Approve(opened, plan, number, _time);
        return new CommandOutcome(true, $"{plan}: change {number} is approved, and written into the plan's document on {plan.Branch} at {approved.Commit[..Math.Min(12, approved.Commit.Length)]}.");
    });

    public Task<CommandOutcome> RejectChangeAsync(string repository, Address plan, int number, string reason) => MakeAsync(repository, plan, (opened, _) =>
    {
        PlanChanges.Reject(opened, plan, number, reason, _time);
        return new CommandOutcome(true, $"{plan}: change {number} is rejected. The plan stays as it was approved.");
    });

    public Task<CommandOutcome> AddPlanBudgetAsync(string repository, Address plan, long tokens) => MakeAsync(repository, plan, (opened, folder) =>
    {
        var state = PlanBudgets.Raise(opened, plan, tokens, _time);

        // The tokens are recorded whatever becomes of counting what was used, and must not be added twice.
        try
        {
            var spent = Spending(folder).Plan(plan, state);
            var said = $"{plan}: {tokens} weighted tokens added. Budget: {spent.Used} of {spent.Budget} weighted tokens used.";
            if (spent.Out)
            {
                return new CommandOutcome(true, $"{said} The budget is still used up.");
            }

            var stopped = PlanBudgets.Stopped(opened, state, sourceControl);
            return new CommandOutcome(true, stopped.Count == 0 ? said : $"{said} Stopped for the budget, to be resumed: {string.Join(", ", stopped)}.");
        }
        catch (Exception e)
        {
            return new CommandOutcome(true, $"{plan}: {tokens} weighted tokens added. What the plan has used could not be read: {e.Message}");
        }
    });

    public Task<CommandOutcome> DeclineAsync(string repository, Address plan, string reason) => MakeAsync(repository, plan, async (opened, folder) =>
    {
        var said = "";
        try
        {
            var done = await PlanDeclines.DeclineAndEndAsync(
                opened, plan, reason, (task, why) => ending.EndTaskAsync(repository, task, why), _time, sourceControl, Spending(folder),
                declined => said = string.Concat(
                    [$"{plan} declined. Its branch as it stood is tagged {declined.Tag}.",
                    .. declined.Stranded.Select(s => $" {s.Plan}: {(s.Steps.Count == 1 ? "step" : "steps")} {string.Join(", ", s.Steps)} can no longer be met.")]));
            if (done.Left is { Count: > 0 } left)
            {
                return new CommandOutcome(false, $"{said} Not ended: {string.Join(", ", left)}. Decline again to end {(left.Count == 1 ? "it" : "them")}.");
            }

            if (done.SummaryCommit is not null)
            {
                said += $" Its summary is committed on {plan.Branch}: {PlanSummary.PathOf(plan)}";
            }
            else if (done.SummaryInFolder)
            {
                said += $" Its summary is in {PlanRuns.FolderOf(plan)}, and is not committed: {plan.Branch} is checked out.";
            }

            return new CommandOutcome(true, said);
        }
        catch (Exception e) when (said.Length > 0)
        {
            return new CommandOutcome(false, $"{said} What was to follow failed: {e.Message} Decline again to finish it.");
        }
    });

    private SpendingLimit Spending(string folder) => SpendingLimit.Of(folder, dataFolder, sourceControl, _time);

    private Task<CommandOutcome> MakeAsync(string repository, Address plan, Func<IRepository, string, CommandOutcome> move) =>
        MakeAsync(repository, plan, (opened, folder) => Task.FromResult(move(opened, folder)));

    /// <summary>Makes a move in the listed repository of that key, off the caller's thread. What goes wrong is answered, not thrown.</summary>
    private Task<CommandOutcome> MakeAsync(string repository, Address plan, Func<IRepository, string, Task<CommandOutcome>> move) => Task.Run(async () =>
    {
        try
        {
            if (repositories.Read().FirstOrDefault(r => r.Key == repository) is not { } listed)
            {
                return new CommandOutcome(false, $"No repository '{repository}' is listed.");
            }

            if (plan.Kind != Addresses.Plan)
            {
                return new CommandOutcome(false, $"{plan} is not the address of a plan.");
            }

            try
            {
                return await move(PlanLandings.Open(listed.Path, sourceControl), listed.Path);
            }
            finally
            {
                changed?.Invoke();
            }
        }
        catch (Exception e)
        {
            return new CommandOutcome(false, e.Message);
        }
    });
}
