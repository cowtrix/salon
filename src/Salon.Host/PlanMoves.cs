using System.Globalization;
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
    PlanBranchesFactory planBranches,
    SpendingLimitFactory spending,
    PlanApprovals approvals,
    PlanMarksDone marks,
    FollowUpMarks followUps,
    PlanLandings landings,
    PlanChanges changes,
    PlanBudgets budgets,
    PlanDeclines declines,
    string? dataFolder,
    Func<IResourceQueue>? resources,
    Action? changed = null,
    Action<Exception>? broke = null,
    CancellationToken stopping = default) : IPlanMoves
{
    /// <summary>The runs of failed checks that were asked for, done when each has ended.</summary>
    public Task Rechecks { get; private set; } = Task.CompletedTask;

    public Task<CommandOutcome> RecheckAsync(string repository, Address plan) =>
        RunChecksAsync(repository, plan, (branches, log) => branches.BeginRecheck(log), "running the failed checks again");

    public Task<CommandOutcome> RecheckAllAsync(string repository, Address plan) =>
        RunChecksAsync(repository, plan, (branches, log) => branches.BeginRecheckAll(log), "running every check");

    private Task<CommandOutcome> RunChecksAsync(string repository, Address plan, Func<PlanBranches, PlanLog, PlanRecheck> begin, string saying) => MakeAsync(repository, plan, (opened, _) =>
    {
        var branches = planBranches.For(opened, resources?.Invoke(), dataFolder, holdsGates: dataFolder is not null);
        var recheck = begin(branches, new PlanLog(opened.MainRootFolder, plan));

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

        return new CommandOutcome(true, $"{plan}: {saying}.");
    });

    private readonly Lock _rechecking = new();

    public Task<CommandOutcome> ApprovePlanAsync(string repository, Address plan, long? budget) => MakeAsync(repository, plan, (_, folder) =>
    {
        var written = approvals.AsWritten(folder, plan, budget);
        var approved = written.Approved;
        var steps = approved.Steps.Count(s => !s.Dropped && !s.Choice);
        var account = written.BudgetAccount();
        return new CommandOutcome(true, string.Join("\n", [
            $"{approved.Plan} approved: {steps} {(steps == 1 ? "step" : "steps")}, {approved.Budget} weighted tokens, on branch {approved.Branch}. Its tasks may write: {string.Join(", ", approved.Territory)}",
            .. account]))
        {
            // The column shows the plan's steps, budget, territory and branch, so the answer repeats none of them.
            Plan = new PlanResult("Approved", PlanStanding.Done),
        };
    });

    public Task<CommandOutcome> MarkStepDoneAsync(string repository, Address plan, string letter, string note) => MakeAsync(repository, plan, (opened, _) =>
    {
        var marked = marks.Mark(opened, plan, letter, PlanMarksDone.ByPage, note, out var notFinished);
        return Moved($"{plan}{letter} is marked done, and ticked on {marked.Branch}.", "Marked done",
            [new("Step", $"{plan}{letter}"), new("Branch", marked.Branch)], notFinished);
    });

    public Task<CommandOutcome> DropStepAsync(string repository, Address plan, string letter, string note) => MakeAsync(repository, plan, (opened, _) =>
    {
        var dropped = marks.Drop(opened, plan, letter, PlanMarksDone.ByPage, note, out var notFinished);
        return Moved($"{plan}{letter} is dropped, and marked so on {dropped.Branch}.", "Dropped",
            [new("Step", $"{plan}{letter}"), new("Branch", dropped.Branch)], notFinished);
    });

    public Task<CommandOutcome> FailStepAsync(string repository, Address plan, string letter, string note) => MakeAsync(repository, plan, (opened, _) =>
    {
        marks.Fail(opened, plan, letter, PlanMarksDone.ByPage, note);
        return new CommandOutcome(true, $"{plan}{letter} is recorded as failed.");
    });

    public Task<CommandOutcome> MarkFollowUpAsync(string repository, Address followUp, FollowUpMarkKind kind, string note) =>
        MakeAsync(repository, followUp, Addresses.FollowUp, (opened, _) =>
        {
            var marked = followUps.Mark(opened, followUp, kind, PlanMarksDone.ByPage, note);
            return Task.FromResult(new CommandOutcome(true, $"{followUp} is marked {FollowUpRecord.Word(kind)}, in a commit on {marked.Branch}."));
        });

    /// <summary>A move as answered by its message alone, unless it left the plan finished and salon could not move it: then why, as a warning.</summary>
    private static CommandOutcome Moved(string said, string verdict, IReadOnlyList<PlanFact> facts, IReadOnlyList<string> notFinished) =>
        notFinished.Count == 0
            ? new CommandOutcome(true, said)
            : new CommandOutcome(true, $"{said} {string.Join(" ", notFinished)}")
            {
                Plan = new PlanResult(verdict, PlanStanding.Done) { Facts = facts, Warnings = notFinished },
            };

    public Task<CommandOutcome> ApproveLandingAsync(string repository, Address plan, string? shown = null) => MakeAsync(repository, plan, (opened, folder) =>
    {
        Landed landed;
        try
        {
            landed = landings.Approve(opened, plan, Spending(folder), dataFolder, server: null, shown);
        }
        // A landing that changed records nothing, whatever approval of the other one the log holds.
        catch (Exception e) when (e is not SalonSetupException { Message: SalonSetupException.WorkChanged }
            && new PlanLog(opened.MainRootFolder, plan).State().Approving is not null)
        {
            return new CommandOutcome(false, $"The approval is recorded, and the landing is not known to be merged: {e.Message}")
            {
                Plan = new PlanResult("Approved, merge not confirmed", PlanStanding.Failed) { Warnings = [e.Message] },
            };
        }

        var state = new PlanLog(opened.MainRootFolder, plan).State();
        if (landed.Commit is { } commit)
        {
            var document = opened.FileExistsAt(commit, PlanSummary.PathOf(plan)) ? PlanSummary.PathOf(plan) : null;
            var summary = document is null ? "" : $" That was its last gate. Its summary: {document}";
            string[] warnings = [.. landed.NotTicked, .. landed.NotFinished, .. landed.LibraryBranchesLeft];
            var left = string.Concat(warnings.Select(why => $" {why}"));
            var gate = state.Landed[^1].Gate;
            var at = commit[..Math.Min(12, commit.Length)];
            return new CommandOutcome(true, $"{plan} landed at gate {gate}: {state.Into} is at {at}.{summary}{left}")
            {
                Plan = new PlanResult("Landed", PlanStanding.Done)
                {
                    Facts = [new("Gate", gate), new("Branch", state.Into!), new("Commit", at), .. document is null ? [] : new PlanFact[] { new("Summary", document, "That was its last gate") }],
                    Warnings = warnings,
                },
            };
        }

        if (landed.Held is { } held)
        {
            return new CommandOutcome(false, $"Approved, and not merged. {held} Approve again once that is mended.")
            {
                Plan = new PlanResult("Approved, not merged", PlanStanding.Failed) { Warnings = [held, "Approve again once that is mended."] },
            };
        }

        var turn = landed.Queued ? $"It waits its turn in the merge queue of {state.Into}. " : "";
        var next = $"{turn}Where {state.Into} has moved since the gate was shown, the server takes it in and runs the checks, and lands the plan if they pass.";
        return new CommandOutcome(true, $"Approved, and not merged yet. {next}")
        {
            Plan = new PlanResult("Approved, merge pending", PlanStanding.Pending) { Warnings = [next] },
        };
    });

    public Task<CommandOutcome> AnswerChoiceAsync(string repository, Address plan, string choice, string? option, string? words) => MakeAsync(repository, plan, (opened, _) =>
    {
        var answer = landings.Answer(opened, plan, choice, option is null ? [] : [option], words);
        return new CommandOutcome(true, $"{plan}{choice} is answered: {answer.Said()}");
    });

    public Task<CommandOutcome> SendBackLandingAsync(string repository, Address plan, string note, string? shown = null) => MakeAsync(repository, plan, (opened, _) =>
    {
        var revised = landings.Revise(opened, plan, note, shown: shown);
        return new CommandOutcome(true, $"{plan}: the landing at gate {revised.Gate} is sent back. The plan's owner is given the note, and the gate is shown again once a mend is merged.");
    });

    public Task<CommandOutcome> RejectLandingAsync(string repository, Address plan, string reason, string? shown = null) => MakeAsync(repository, plan, (opened, _) =>
    {
        var rejected = landings.Reject(opened, plan, reason, shown);
        var state = new PlanLog(opened.MainRootFolder, plan).State();
        return new CommandOutcome(true, $"{plan}: the landing at gate {rejected.Gate} is reverted. {state.Branch} as it stood is tagged {rejected.Tag}, and is set back to {state.Into}. The plan starts nothing until a change its owner proposes is approved, or it is declined.");
    });

    public Task<CommandOutcome> ApproveChangeAsync(string repository, Address plan, int number) => MakeAsync(repository, plan, (opened, _) =>
    {
        var approved = changes.Approve(opened, plan, number, out var notFinished);
        var at = approved.Commit[..Math.Min(12, approved.Commit.Length)];
        return Moved($"{plan}: change {number} is approved, and written into the plan's document on {plan.Branch} at {at}.", "Change approved",
            [new("Change", Number(number)), new("Branch", plan.Branch), new("Commit", at)], notFinished);
    });

    public Task<CommandOutcome> RejectChangeAsync(string repository, Address plan, int number, string reason) => MakeAsync(repository, plan, (opened, _) =>
    {
        changes.Reject(opened, plan, number, reason);
        return new CommandOutcome(true, $"{plan}: change {number} is declined. The plan stays as it was approved.");
    });

    public Task<CommandOutcome> AddPlanBudgetAsync(string repository, Address plan, long tokens) => MakeAsync(repository, plan, (opened, folder) =>
    {
        var state = budgets.Raise(opened, plan, tokens);

        // The tokens are recorded whatever becomes of counting what was used, and must not be added twice.
        var added = new PlanFact("Added", Number(tokens), "Weighted tokens");
        CommandOutcome Said(string message, IReadOnlyList<PlanFact> facts, params string[] warnings) => new(true, message)
        {
            Plan = new PlanResult("Budget added", PlanStanding.Done) { Facts = [added, .. facts], Warnings = warnings },
        };

        try
        {
            var spent = Spending(folder).Plan(plan, state);
            var said = $"{plan}: {tokens} weighted tokens added. Budget: {spent.Used} of {spent.Budget} weighted tokens used.";
            PlanFact[] used = [new("Used", $"{Number(spent.Used)} of {Number(spent.Budget)}", "Weighted tokens")];
            if (spent.Out)
            {
                const string Out = "The budget is still used up.";
                return Said($"{said} {Out}", used, Out);
            }

            var stopped = budgets.Stopped(opened, state);
            if (stopped.Count == 0)
            {
                return Said(said, used);
            }

            var resume = $"Stopped for the budget, to be resumed: {string.Join(", ", stopped)}.";
            return Said($"{said} {resume}", used, resume);
        }
        catch (Exception e)
        {
            var unread = $"What the plan has used could not be read: {e.Message}";
            return Said($"{plan}: {tokens} weighted tokens added. {unread}", [], unread);
        }
    });

    public Task<CommandOutcome> DeclineAsync(string repository, Address plan, string reason) => MakeAsync(repository, plan, async (opened, folder) =>
    {
        var said = "";
        List<PlanFact> facts = [];
        List<string> warnings = [];
        PlanResult Result(string verdict, PlanStanding standing, params string[] more) =>
            new(verdict, standing) { Facts = facts, Warnings = [.. warnings, .. more] };

        try
        {
            var done = await declines.DeclineAndEndAsync(
                opened, plan, reason, (task, why) => ending.EndTaskAsync(repository, task, why), Spending(folder),
                declined =>
                {
                    string[] stranded = [.. declined.Stranded.Select(s => $"{s.Plan}: {(s.Steps.Count == 1 ? "step" : "steps")} {string.Join(", ", s.Steps)} can no longer be met.")];
                    var first = declined.Tag is null
                        ? $"{plan} declined. Its document is moved to {PlanFiles.DeclinedFolder}/."
                        : $"{plan} declined. Its branch as it stood is tagged {declined.Tag}.";
                    said = string.Join(' ', [first, .. stranded]);
                    if (declined.Tag is { } tag)
                    {
                        facts.Add(new("Tag", tag, "The plan's branch as it stood"));
                    }
                    else if (PlanFiles.PathsOf(opened.MainRootFolder, plan).FirstOrDefault(PlanFiles.IsDeclined) is { } moved)
                    {
                        facts.Add(new("Document", moved, "Moved out of the plans to approve"));
                    }

                    warnings.AddRange(stranded);
                });
            var ended = done.Declined.Tasks.Count - (done.Left?.Count ?? 0);
            if (ended > 0)
            {
                said += $" {ended} {(ended == 1 ? "task" : "tasks")} ended.";
                facts.Add(new("Ended", ended.ToString(CultureInfo.InvariantCulture), "Tasks of the plan that were ended"));
            }
            else if (done.Declined.Tasks.Count > 0)
            {
                said += " No task ended.";
            }

            if (done.Left is { Count: > 0 } left)
            {
                var notEnded = $"Not ended: {string.Join(", ", left)}.";
                var again = $"Decline again to end {(left.Count == 1 ? "it" : "them")}.";
                return new CommandOutcome(false, $"{said} {notEnded} {again}") { Plan = Result("Declined, not finished", PlanStanding.Failed, notEnded, again) };
            }

            if (done.SummaryCommit is not null)
            {
                said += $" Its summary is committed on {plan.Branch}: {PlanSummary.PathOf(plan)}";
                facts.Add(new("Summary", PlanSummary.PathOf(plan), $"Committed on {plan.Branch}"));
            }
            else if (done.SummaryInFolder)
            {
                var uncommitted = $"Its summary is in {PlanRuns.FolderOf(plan)}, and is not committed: {plan.Branch} is checked out.";
                said += $" {uncommitted}";
                warnings.Add(uncommitted);
            }

            return new CommandOutcome(true, said) { Plan = Result("Declined", PlanStanding.Done) };
        }
        catch (Exception e) when (said.Length > 0)
        {
            var failed = $"What was to follow failed: {e.Message}";
            const string Again = "Decline again to finish it.";
            return new CommandOutcome(false, $"{said} {failed} {Again}") { Plan = Result("Declined, not finished", PlanStanding.Failed, failed, Again) };
        }
    });

    private static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

    private static CommandOutcome NotDone(string why) =>
        new(false, why) { Plan = new PlanResult("Not done", PlanStanding.Failed) { Warnings = [why] } };

    private SpendingLimit Spending(string folder) => spending.OfFolder(folder, dataFolder);

    private Task<CommandOutcome> MakeAsync(string repository, Address plan, Func<IRepository, string, CommandOutcome> move) =>
        MakeAsync(repository, plan, (opened, folder) => Task.FromResult(move(opened, folder)));

    private Task<CommandOutcome> MakeAsync(string repository, Address plan, Func<IRepository, string, Task<CommandOutcome>> move) =>
        MakeAsync(repository, plan, Addresses.Plan, move);

    /// <summary>Makes a move in the listed repository of that key, off the caller's thread. What goes wrong is answered, not thrown.</summary>
    private Task<CommandOutcome> MakeAsync(string repository, Address plan, string kind, Func<IRepository, string, Task<CommandOutcome>> move) => Task.Run(async () =>
    {
        try
        {
            if (repositories.Read().FirstOrDefault(r => r.Key == repository) is not { } listed)
            {
                return NotDone($"No repository '{repository}' is listed.");
            }

            if (plan.Kind != kind)
            {
                return NotDone($"{plan} is not the address of a {(kind == Addresses.Plan ? "plan" : "follow-up")}.");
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
            return NotDone(e.Message);
        }
    });
}
