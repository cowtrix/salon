using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>Runs one of a repository's checks in a folder, with its claim on the machine where it has one.</summary>
internal static class CheckRuns
{
    /// <param name="repositoryRoot">The repository whose runs of the check its estimate is taken from.</param>
    /// <param name="queued">Called once if the claim has to be waited for, with the claim.</param>
    /// <param name="granted">Called once the claim is held, waited for or not, with the claim.</param>
    /// <param name="writes">The plan the task writes, which <see cref="Plans.CheckName"/> holds alone.</param>
    /// <param name="rewritten">That plan as it stood before, where the task rewrites it.</param>
    public static async Task<(int ExitCode, string Output, CommandUsage? Usage)> RunAsync(
        SalonConfig config,
        string name,
        string folder,
        string repositoryRoot,
        ICommandRunner commands,
        IResourceQueue? resources,
        TimeSpan? checkTimeout,
        string taskId,
        string stepId,
        Action<QueuePlace, IReadOnlyDictionary<string, int>>? queued,
        Action<IReadOnlyDictionary<string, int>>? granted,
        CancellationToken cancellationToken,
        Address? writes = null,
        RewrittenPlan? rewritten = null)
    {
        if (name == Plans.CheckName)
        {
            var (passed, output) = Plans.Report(PlanFiles.Read(folder), writes, rewritten);
            return (passed ? 0 : 1, output, null);
        }

        var timeout = checkTimeout ?? TimeSpan.FromMinutes(config.CheckTimeoutOrDefault);
        var kind = CommandKinds.Check(name);
        var claim = MeasuredClaims.For(resources, repositoryRoot, kind, config.CheckClaims.GetValueOrDefault(name));
        var queue = resources is not null && claim.Count > 0 ? resources : null;
        if (queue?.Budget.Refusal(claim) is { } tooBig)
        {
            return (-1, tooBig, null);
        }

        IResourceClaim? held = null;
        try
        {
            if (queue is not null)
            {
                var told = false;
                held = await queue.ClaimAsync(
                    new ResourceRequest($"salon driver {Environment.ProcessId}", taskId, stepId, claim, MeasuredClaims.Takes(resources, repositoryRoot, kind)),
                    cancellationToken,
                    queued is null ? null : place =>
                    {
                        if (!told)
                        {
                            told = true;
                            queued(place, claim);
                        }
                    });
                granted?.Invoke(claim);
            }

            var result = await commands.RunAsync(
                new CommandRequest(config.Checks[name], folder, timeout, int.MaxValue, held is null ? null : held.Attach, held is null ? null : CommandMeasure.NameFor(held.Id)),
                cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            MeasuredClaims.Record(resources, repositoryRoot, kind, result);
            return result.End == ToolProcessEnd.TimedOut
                ? (-1, $"{result.Output}\n[The check was stopped after {timeout.TotalMinutes:0.##} minutes.]", result.Usage)
                : (result.ExitCode, result.Output, result.Usage);
        }
        finally
        {
            held?.Dispose();
        }
    }
}

/// <summary>What became of taking the repository's branch into a plan's branch.</summary>
/// <param name="Commit">Where the plan's branch was moved to; null when it was not moved.</param>
/// <param name="Held">Why it was not moved; null when it was.</param>
/// <param name="Conflicts">The paths the two conflict in, when that is why.</param>
public sealed record TakenIn(string? Commit, string? Held, IReadOnlyList<string> Conflicts);

/// <summary>
/// Keeps a plan's branch up with the branch the plan lands in. Nothing is checked out, and the repository's
/// branch does not move.
/// </summary>
public sealed partial class PlanBranches(IRepository repository, TimeProvider? time = null)
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public IResourceQueue? Resources { get; set; }

    internal ICommandRunner Commands { get; set; } = ShellCommandRunner.Instance;

    internal TimeSpan? CheckTimeout { get; set; }

    /// <summary>
    /// Merges the repository's branch into the plan's branch where that is clean, and records it, as no other
    /// write to the plan can come between. Null when the plan's branch holds it already. The checks are owed after.
    /// Where the two conflict nothing is merged and the conflict is recorded, once; a branch found to hold what
    /// conflicted is recorded as having taken it in.
    /// </summary>
    public TakenIn? TakeIn(PlanLog log)
    {
        TakenIn? taken = null;
        log.Append(_time, plan =>
        {
            if (plan is not { Approved: true, Declined: null, Rejected: null, Branch: { } branch, Into: { } into })
            {
                return null;
            }

            var at = repository.ResolveBranch(branch);
            var from = repository.ResolveBranch(into);

            // An approval is for a commit: a branch moved by hand since is not taken in under it.
            if (plan.Approving is { } approving && approving.Commit != at)
            {
                return new LandingWithdrawn { Gate = approving.Gate, Reason = $"{branch} is at {at}, and what was approved is {approving.Commit}." };
            }

            if (repository.IsAncestor(from, at))
            {
                if (plan.Conflict is null)
                {
                    return null;
                }

                // A mend's merge, or one made by hand, left the branch holding what conflicted.
                taken = new TakenIn(at, null, []);
                return new BranchTookIn { From = from, Commit = at };
            }

            if (repository.CheckedOutBranch() == branch)
            {
                taken = new TakenIn(null, $"Branch {branch} is checked out, and salon moves a plan's branch only where no checkout holds it. Switch to another branch.", []);
            }
            else if (repository.Conflicts(at, from) is not { } conflicts)
            {
                taken = new TakenIn(null, "git could not say whether the merge would be clean. It needs git 2.38 or later, and a history shared with the branch.", []);
            }
            else if (conflicts.Count > 0)
            {
                taken = new TakenIn(null, $"{into} conflicts with {branch} in {string.Join(", ", conflicts)}.", conflicts);
                return plan.Conflict is { } known && known.Tip == at && known.From == from
                    ? null
                    : new BranchConflicted { Tip = at, From = from, Paths = conflicts };
            }
            else if (repository.MergeCommits(at, from, $"{Git.CommitPrefix}take in {into}") is not { } merged)
            {
                taken = new TakenIn(null, $"{into} could not be merged into {branch}.", []);
            }
            else
            {
                repository.AdvanceBranch(branch, merged, at);
                taken = new TakenIn(merged, null, []);
                return new BranchTookIn { From = from, Commit = merged };
            }

            return null;
        });

        return taken;
    }

    /// <summary>
    /// Runs the checks a task runs on the plan's branch as taking the repository's branch in left it,
    /// and records what they said in the plan's log. A check that fails is an escalation about the branch.
    /// Nothing is recorded when the checks could not be run or were cut off, so they are still owed, as they are
    /// while other checks of the plan's branch run.
    /// </summary>
    public async Task CheckAsync(PlanLog log, CancellationToken cancellationToken = default)
    {
        if (log.State() is not { Declined: null, Owed: not null })
        {
            return;
        }

        using var running = TakeChecks(log);
        if (running is null || log.State() is not { Declined: null, Owed: { } commit })
        {
            return;
        }

        var config = ConfigLoader.Load(repository.MainRootFolder);
        var (failed, said) = await RunAsync(log.Plan, config, config.OrdinaryChecks, commit, cancellationToken);
        log.Append(_time, plan => plan.Owed != commit || plan.Declined is not null ? null : new BranchChecked
        {
            Commit = commit,
            Failed = failed,
            Output = said,
            Overtaken = plan.Checked.Any(later => later != commit && repository.IsAncestor(commit, later)),
        });
    }

    /// <summary>
    /// Runs the checks of a landing on the plan's branch, at a commit where a gate is reached, and records what
    /// they said: passing, the gate is shown. Nothing is run where they were run for the commit already, or the
    /// branch waits on something else, and nothing is recorded where the branch moved meanwhile.
    /// </summary>
    public async Task CheckLandingAsync(PlanLog log, string gate, string commit, CancellationToken cancellationToken = default)
    {
        bool Due(PlanState plan) => plan.LandingDue(gate, commit) && repository.ResolveBranch(plan.Branch!) == commit;
        if (!Due(log.State()))
        {
            return;
        }

        using var running = TakeChecks(log);
        if (running is null || !Due(log.State()))
        {
            return;
        }

        var config = ConfigLoader.Load(repository.MainRootFolder);
        var (failed, said) = await RunAsync(log.Plan, config, config.LandingChecks, commit, cancellationToken);
        if (log.Append(_time, plan => !Due(plan) ? null : new LandingChecked { Gate = gate, Commit = commit, Failed = failed, Output = said }) is LandingChecked { Failed: null })
        {
            PlanLandings.WriteDiff(repository, log);
        }
    }

    /// <summary>Runs checks in order on a commit, in a worktree of its own, to the first that fails.</summary>
    private async Task<(string? Failed, string Said)> RunAsync(Address plan, SalonConfig config, IReadOnlyList<string> checks, string commit, CancellationToken cancellationToken)
    {
        if (checks.Count == 0)
        {
            return (null, "");
        }

        var worktrees = Driver.WorktreeRootOf(repository.MainRootFolder, plan.ToString());
        repository.RemoveWorkingCopiesUnder(worktrees);
        var worktree = repository.AddWorkingCopy(Path.Combine(worktrees, $"plan-{Guid.NewGuid():N}"[..13]), commit);
        try
        {
            foreach (var name in checks)
            {
                var (exitCode, output, _) = await CheckRuns.RunAsync(config, name, worktree.Folder, repository.MainRootFolder, Commands, Resources, CheckTimeout, plan.ToString(), "plan", null, null, cancellationToken);
                if (exitCode != 0)
                {
                    return (name, output.Length > PlanTasks.OutputKept ? output[^PlanTasks.OutputKept..] : output);
                }
            }

            return (null, "");
        }
        finally
        {
            repository.RemoveWorkingCopiesUnder(worktrees);
        }
    }
}
