using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>
/// Held for as long as checks of a plan's branch run in a worktree of the plan's: one run at a time, in any process.
/// </summary>
internal static class ChecksLock
{
    /// <summary>
    /// The lock of the plan whose checks' worktrees are made under <paramref name="worktrees"/>; null while another
    /// has it. The file is beside that folder: held as long as checks run, it must be in no checkout.
    /// </summary>
    public static IDisposable? TryTake(string worktrees)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(worktrees)!);
            return new FileStream($"{worktrees}.checks.lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// The lock of the checks of one commit of that plan, which every run of them but a recheck holds; null while
    /// another run has it. The system frees it when its process dies; on Windows its file goes with it then too,
    /// elsewhere only when it is let go. The server takes the plan's lock before this one and a driver takes only
    /// this one, so neither waits for the other in a ring.
    /// </summary>
    /// <exception cref="IOException">The file cannot be made, as <see cref="UnauthorizedAccessException"/> says too.</exception>
    public static IDisposable? TryTakeAt(string worktrees, string commit)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(worktrees)!);
        var file = $"{worktrees}.{commit}.checks.lock";
        for (var tries = 1; ; tries++)
        {
            try
            {
                return new FileStream(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
            }
            catch (IOException e) when (Held(e))
            {
                return null;
            }
            // Windows denies access to a file that is being deleted, as one just let go is, until its last handle closes.
            catch (UnauthorizedAccessException) when (OperatingSystem.IsWindows() && tries < 100 && !Directory.Exists(file))
            {
                Thread.Sleep(20);
            }
        }
    }

    // A sharing or lock violation on Windows; elsewhere the error of a lock that would have to be waited for.
    private static bool Held(IOException e) => OperatingSystem.IsWindows()
        ? (e.HResult & 0xFFFF) is 32 or 33
        : e.HResult == (OperatingSystem.IsMacOS() || OperatingSystem.IsFreeBSD() ? 35 : 11);
}

/// <summary>A failed check of a plan's branch that is to be run again.</summary>
/// <param name="Commit">The commit it failed at, which it is run on.</param>
/// <param name="Checks">The one that failed and those that run left unrun, none carried or skipped at the commit among the latter.</param>
public sealed record FailedChecks(BranchFailure Of, string Commit, IReadOnlyList<string> Checks)
{
    /// <summary>The gate of a landing's checks, where a full run is of one.</summary>
    internal string? Gate { get; init; }

    /// <summary>The task whose merge the tip's checks were of, for a full run of a task's checks.</summary>
    internal string TaskId { get; init; } = "";
}

/// <summary>
/// Failed checks of a plan, taken up to be run again. No other run of the plan's checks starts until this is
/// disposed of.
/// </summary>
public sealed class PlanRecheck : IDisposable
{
    private readonly IDisposable _running;
    private readonly Func<Action, CancellationToken, Task<IReadOnlyList<BranchRechecked>>> _run;

    internal PlanRecheck(IReadOnlyList<FailedChecks> failed, IDisposable running, Func<Action, CancellationToken, Task<IReadOnlyList<BranchRechecked>>> run) =>
        (Failed, _running, _run) = (failed, running, run);

    public IReadOnlyList<FailedChecks> Failed { get; }

    /// <summary>A pause ended the run before all of it was run. A resume does not run it.</summary>
    public bool Paused { get; private set; }

    /// <summary>
    /// Runs them and records what each said. Gives what was recorded: nothing is for a failure that another has
    /// taken the place of meanwhile, of a plan since declined, or from where a pause ended the run.
    /// </summary>
    public Task<IReadOnlyList<BranchRechecked>> RunAsync(CancellationToken cancellationToken = default) => _run(() => Paused = true, cancellationToken);

    public void Dispose() => _running.Dispose();
}

public sealed partial class PlanBranches
{
    /// <summary>
    /// Takes up every failed check that stands on a plan's branch or for its landing, to be run again on the commit
    /// it failed at. No branch is moved. Throws <see cref="SalonSetupException"/>, saying why, where none has
    /// failed or checks of the plan are running. This is the user's move only.
    /// </summary>
    public PlanRecheck BeginRecheck(PlanLog log)
    {
        var aborts = AbortStamp(log.Plan);
        Failing(log);
        RefuseWherePaused(log.Plan);
        var running = TakeChecks(log) ?? throw Refused($"The checks of plan {log.Plan} are running already.");
        try
        {
            var state = Failing(log);
            var config = ConfigLoader.Load(repository.MainRootFolder);

            // A landing last: what the others end may be all that keeps its gate from being shown.
            BranchFailure[] order = [BranchFailure.AfterTakingIn, BranchFailure.AfterTask, BranchFailure.ForLanding];
            List<FailedChecks> failed = [];
            foreach (var of in order)
            {
                if (state.FailureOf(of) is { } escalation)
                {
                    failed.Add(new FailedChecks(of, escalation.Commit, Unpassed(log, config, of, escalation)));
                }
            }

            return new PlanRecheck(failed, running, (paused, cancellationToken) => RecheckAsync(log, config, failed, aborts, paused, cancellationToken));
        }
        catch
        {
            running.Dispose();
            throw;
        }
    }

    private IDisposable? TakeChecks(PlanLog log) => ChecksLock.TryTake(Driver.WorktreeRootOf(repository.MainRootFolder, log.Plan.ToString()));

    private IDisposable? TakeCommit(PlanLog log, string commit) =>
        ChecksLock.TryTakeAt(Driver.WorktreeRootOf(repository.MainRootFolder, log.Plan.ToString()), commit);

    /// <summary>
    /// Takes up every check at the tip of a plan's branch, to be run there whether or not one failed or was carried.
    /// The landing's checks where a landing is shown, held, approved or failing at the tip, the ordinary ones
    /// otherwise. No branch is moved. Throws <see cref="SalonSetupException"/>, saying why, where the plan is not
    /// approved, was declined, or has checks running. This is the user's move only.
    /// </summary>
    public PlanRecheck BeginRecheckAll(PlanLog log)
    {
        var aborts = AbortStamp(log.Plan);
        Approved(log, "no check of it can be run");
        RefuseWherePaused(log.Plan);
        var running = TakeChecks(log) ?? throw Refused($"The checks of plan {log.Plan} are running already.");
        try
        {
            var state = Approved(log, "no check of it can be run");
            var config = ConfigLoader.Load(repository.MainRootFolder);
            var tip = repository.ResolveBranch(state.Branch!);
            var landing = state.Landing is { } shown && shown.Commit == tip ? shown.Gate
                : state.HeldGate is { } held && held.Commit == tip ? held.Gate
                : state.Approving is { } approving && approving.Commit == tip ? approving.Gate
                : state.LandingEscalation is { } failing && failing.Commit == tip ? log.Read().OfType<LandingChecked>().LastOrDefault(e => e.Commit == tip)?.Gate
                : null;
            FailedChecks run;
            if (landing is not null)
            {
                run = new FailedChecks(BranchFailure.ForLanding, tip, config.LandingChecks) { Gate = landing };
            }
            else
            {
                var taskId = log.Read().OfType<BranchChecked>().LastOrDefault(e => e.Commit == tip)?.TaskId ?? "";
                run = new FailedChecks(taskId.Length > 0 ? BranchFailure.AfterTask : BranchFailure.AfterTakingIn, tip, config.OrdinaryChecks) { TaskId = taskId };
            }

            if (run.Checks.FirstOrDefault(name => name != Plans.CheckName && !config.Checks.ContainsKey(name)) is { } unknown)
            {
                throw Refused($"The repository has no check '{unknown}' any more, so it cannot be run.");
            }

            return new PlanRecheck([run], running, (paused, cancellationToken) => RecheckAsync(log, config, [run], aborts, paused, cancellationToken, all: true));
        }
        catch
        {
            running.Dispose();
            throw;
        }
    }

    private void RefuseWherePaused(Address plan)
    {
        if (PausedPlan(plan) is { } hold)
        {
            throw Refused($"{hold.Why} No check of it is run until it is resumed.");
        }
    }

    private static PlanState Approved(PlanLog log, string consequence)
    {
        var state = log.State();
        if (!state.Approved)
        {
            throw Refused($"Plan {log.Plan} is not approved, so {consequence}.");
        }

        return state.Declined is not null ? throw Refused($"Plan {log.Plan} was declined, which ended it.") : state;
    }

    private static PlanState Failing(PlanLog log)
    {
        var state = Approved(log, "no check of it has failed");
        return state.Failing is null ? throw Refused($"No check of plan {log.Plan} has failed, so there is none to run again.") : state;
    }

    /// <summary>
    /// A run stops at the first check that fails and is not advisory, so those listed after it have not run on that
    /// commit, and have not passed there unless that run carried them. What it carried or skipped is not run again, but
    /// for the failed check: a full run of the commit may have run that one since, and failed.
    /// </summary>
    private IReadOnlyList<string> Unpassed(PlanLog log, SalonConfig config, BranchFailure of, BranchEscalation escalation)
    {
        var list = of switch
        {
            BranchFailure.ForLanding => config.LandingChecks,
            BranchFailure.AfterTask => ChecksOfTask(escalation.TaskId) ?? config.OrdinaryChecks,
            _ => config.OrdinaryChecks,
        };
        var from = list.ToList().IndexOf(escalation.Check);
        var (carried, skipped) = log.Read()
            .Select(e => e switch
            {
                LandingChecked x when of == BranchFailure.ForLanding && x.Commit == escalation.Commit => (x.Carried, x.Skipped),
                BranchChecked { TaskId.Length: > 0 } x when of == BranchFailure.AfterTask && x.Commit == escalation.Commit => (x.Carried, x.Skipped),
                BranchChecked { TaskId.Length: 0 } x when of == BranchFailure.AfterTakingIn && x.Commit == escalation.Commit => (x.Carried, x.Skipped),
                _ => (Carried: (IReadOnlyList<CarriedCheck>?)null, Skipped: (IReadOnlyList<string>?)null),
            })
            .LastOrDefault(found => found.Carried is not null);
        List<string> checks = from < 0 ? [escalation.Check, .. list] : [.. list.Skip(from)];
        checks.RemoveAll(name => name != escalation.Check && (carried?.Any(c => c.Check == name) == true || skipped?.Contains(name) == true));
        if (checks.FirstOrDefault(name => name != Plans.CheckName && !config.Checks.ContainsKey(name)) is { } unknown)
        {
            throw Refused($"The repository has no check '{unknown}' any more, so it cannot be run again.");
        }

        return checks;
    }

    /// <summary>The checks of a task's workflow, as after its merge; null when they cannot be read.</summary>
    private IReadOnlyList<string>? ChecksOfTask(string taskId)
    {
        try
        {
            var workflow = SalonJson.ParseWorkflow(File.ReadAllText(Path.Combine(Driver.TasksDirectory(repository.MainRootFolder), taskId, "workflow.json")));
            return [.. workflow.Steps.Where(s => s.Kind == StepKind.Check).SelectMany(s => s.Checks).Distinct(StringComparer.Ordinal)];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private async Task<IReadOnlyList<BranchRechecked>> RecheckAsync(PlanLog log, SalonConfig config, IReadOnlyList<FailedChecks> failures, string? aborts, Action paused, CancellationToken cancellationToken, bool all = false)
    {
        List<BranchRechecked> recorded = [];
        foreach (var failure in failures)
        {
            var (of, commit, checks) = failure;

            // A full run has no standing failure to match.
            if (log.State() is var before && (before.Declined is not null || (!all && before.FailureOf(of)?.Commit != commit)))
            {
                continue;
            }

            // Asked for on the commit it failed at, so the branch moving on does not stop it.
            var gate = all ? failure.Gate : of == BranchFailure.ForLanding ? log.Read().OfType<LandingChecked>().LastOrDefault(e => e.Commit == commit)?.Gate : null;
            using var ending = new Ending(() => RunningChecks.End(log, _time, commit));
            var taskId = all ? failure.TaskId : log.State().FailureOf(of)?.TaskId;
            Ran? run;
            try
            {
                run = await RunInWorktreeAsync(
                    log, config, checks, new ChecksBegun { Commit = commit, Checks = checks, Why = of, Gate = gate, Rechecked = true }, aborts, cancellationToken,
                    name => FailedBefore(log, of, commit, name),
                    string.IsNullOrEmpty(taskId) ? null : taskId);
            }
            catch (ChecksPausedException)
            {
                paused();
                break;
            }

            if (run is null)
            {
                break;
            }

            var (failed, said, passed, report, rerun, failedTests, took) = run;
            if (failed is null && gate is not null)
            {
                _quoting.Record(repository, log, gate, commit);
            }

            var made = log.Append(_time, plan =>
            {
                if (plan.Declined is not null || (!all && plan.FailureOf(of)?.Commit != commit))
                {
                    return null;
                }

                var result = new BranchRechecked
                {
                    All = all,
                    TaskId = taskId ?? "",
                    Of = of,
                    Commit = commit,
                    Checks = checks,
                    Failed = failed,
                    Passed = passed,
                    Advised = run.Advised,
                    Output = said,
                    Report = report,
                    Rerun = rerun,
                    FailedTests = failedTests,
                    Took = took,
                    Overtaken = plan.Checked.Any(later => later != commit && repository.IsAncestor(commit, later)),
                    By = repository.UserName(),
                };

                // The gate is shown only where it would be due with the failure ended: never for a commit the branch has left.
                if (failed is not null || gate is null || repository.ResolveBranch(plan.Branch!) != commit)
                {
                    return result;
                }

                // A full run of a landing already shown or held shows or holds it again, as it was.
                var there = new PlanLanding(gate, commit);
                if (all && (plan.Landing == there || plan.HeldGate == there))
                {
                    return result with { Gate = gate, Held = plan.HeldGate == there };
                }

                return plan.Apply(result).LandingDue(gate, commit)
                    ? result with { Gate = gate, Held = HoldsGates && plan.Approving?.Gate != gate }
                    : result;
            });

            if (made is BranchRechecked rechecked)
            {
                recorded.Add(rechecked);
                if (rechecked is { Gate: not null, Held: false })
                {
                    PlanLandings.WriteDiff(repository, log);
                }
            }
        }

        return recorded;
    }

    /// <summary>The tests a check named as failed in the runs of one kind recorded for a commit.</summary>
    private static IEnumerable<string> FailedBefore(PlanLog log, BranchFailure of, string commit, string check) =>
        log.Read().SelectMany(e => e switch
        {
            BranchChecked x when of == (x.TaskId.Length == 0 ? BranchFailure.AfterTakingIn : BranchFailure.AfterTask) && x.Commit == commit && x.Failed == check => x.FailedTests,
            LandingChecked x when of == BranchFailure.ForLanding && x.Commit == commit => x.Failed == check ? x.FailedTests : AdvisedTests(x.Advised, check),
            BranchRechecked x when x.Of == of && x.Commit == commit => x.Failed == check ? x.FailedTests : AdvisedTests(x.Advised, check),
            _ => null,
        } ?? []);

    private static IReadOnlyList<string>? AdvisedTests(IReadOnlyList<AdvisedCheck>? advised, string check) =>
        advised?.FirstOrDefault(run => run.Check == check)?.FailedTests;

    private static SalonSetupException Refused(string why) => new(SetupError.NothingToActOn, why);

    private sealed class Ending(Action end) : IDisposable
    {
        public void Dispose() => end();
    }
}
