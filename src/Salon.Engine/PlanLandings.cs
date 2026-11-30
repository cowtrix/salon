using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>What became of landing an approved stretch of a plan.</summary>
/// <param name="Commit">Where the repository's branch stands with the landing in it; null when it was not merged.</param>
/// <param name="Held">Why it was not merged though it could be tried again as things stand; null otherwise.</param>
/// <param name="Waits">It was not merged because the repository's branch has moved, or the landing's checks are not yet recorded: the server sees to both.</param>
public sealed record Landed(string? Commit, string? Held, bool Waits);

/// <summary>The person's decision at a plan's gate, and the merge it brings.</summary>
public static class PlanLandings
{
    /// <summary>The repository a folder is in. Throws <see cref="SalonSetupException"/> when it is in none.</summary>
    public static IRepository Open(string folder, ISourceControl? sourceControl = null) =>
        SourceRepositories.OpenOrThrow(sourceControl ?? SourceRepositories.Default(), folder);

    /// <summary>The difference a landing shows, in the plan's folder.</summary>
    public static string DiffOf(PlanLog log, string gate) => Path.Combine(log.Directory, $"landing-{gate}.diff");

    /// <summary>
    /// Records that the person approves the landing that waits, and merges it where the repository's branch has
    /// not moved since. Throws <see cref="SalonSetupException"/> when no landing waits.
    /// </summary>
    public static Landed Approve(IRepository repository, Address plan, TimeProvider time)
    {
        var log = new PlanLog(repository.MainRootFolder, plan);
        log.Append(time, state =>
        {
            if (state is not { Approved: true, Branch: { } branch })
            {
                throw Refused($"Plan {plan} is not approved.");
            }

            if (state.Declined is not null)
            {
                throw Refused($"Plan {plan} was declined, and nothing of it lands.");
            }

            if (state.Landing is not { } landing || repository.ResolveBranch(branch) != landing.Commit)
            {
                throw Refused($"No landing of {plan} waits. A gate is shown once every step it waits on is done and the landing's checks have passed.");
            }

            return state.Approving == landing ? null : new LandingApproved { Gate = landing.Gate, Commit = landing.Commit, By = repository.UserName() };
        });

        return Land(repository, log, time);
    }

    /// <summary>
    /// Merges the landing the person approved into the repository's branch, where the plan's branch holds that
    /// branch and stands as the landing's checks passed it. The gate is ticked in a commit on top, the repository's
    /// branch is moved to it and then the plan's, so a merge cut off is found by the plan's branch being behind.
    /// An approval is withdrawn where the plan's branch is no longer the commit it was for.
    /// </summary>
    public static Landed Land(IRepository repository, PlanLog log, TimeProvider time)
    {
        var landed = new Landed(null, null, true);
        log.Append(time, state =>
        {
            if (state is not { Approved: true, Declined: null, Branch: { } branch, Into: { } into, Document: { } document, Approving: { Gate: var gate } approving })
            {
                return null;
            }

            var at = repository.ResolveBranch(branch);
            var from = repository.ResolveBranch(into);
            if (repository.ReadFileAt(at, document) is not { } text)
            {
                landed = new Landed(null, $"The plan's document, {document}, is not on {branch}.", false);
                return null;
            }

            // Ticked and in the repository's branch: the merge was made and cut off before it was recorded.
            var ticked = Plans.Read(log.Plan, text).Find(gate) is { Ticked: true };
            if (ticked && repository.IsAncestor(at, from))
            {
                landed = new Landed(from, null, false);
                return new LandingMerged { Gate = gate, Commit = at, From = from };
            }

            // A gate ticked by anything but its landing leaves nothing to approve.
            if (ticked)
            {
                landed = new Landed(null, $"Gate {gate} is ticked on {branch}, and not by its landing.", false);
                return new LandingWithdrawn { Gate = gate, Reason = $"Gate {gate} is ticked on {branch} at {at}, which {into} does not hold." };
            }

            if (approving.Commit != at)
            {
                landed = new Landed(null, $"Branch {branch} was moved after the landing was approved. The gate is shown again once the checks have passed on it.", false);
                return new LandingWithdrawn { Gate = gate, Reason = $"{branch} is at {at}, and what was approved is {approving.Commit}." };
            }

            if (state.Landing != approving || !repository.IsAncestor(from, at))
            {
                return null;
            }

            if (repository.CheckedOutBranch() is var checkedOut && checkedOut == branch)
            {
                landed = new Landed(null, $"Branch {branch} is checked out, and salon moves a plan's branch only where no checkout holds it. Switch to {into}.", false);
                return null;
            }

            var tick = Ticked(repository, log.Plan, at, document, Plans.Tick(log.Plan, text, [gate]), gate);
            if (checkedOut != into)
            {
                repository.AdvanceBranch(into, tick, from);
            }
            else if (repository.Head() != from)
            {
                return null;
            }
            else if (repository.Merge(tick, $"{Git.CommitPrefix}land {new StepAddress(log.Plan, gate)}") is { } said)
            {
                landed = new Landed(null, $"It was not merged into {into}: {(said.Length > 400 ? $"{said[..400]}…" : said).ReplaceLineEndings(" ")}", false);
                return null;
            }

            // A checkout set never to move a branch up makes a commit of the merge, and both branches stand there.
            var stands = repository.ResolveBranch(into);
            repository.AdvanceBranch(branch, stands, at);
            landed = new Landed(stands, null, false);
            return new LandingMerged { Gate = gate, Commit = stands, From = from };
        });

        return landed;
    }

    /// <summary>
    /// Writes what a landing shows, the difference of the plan's branch from the repository's as the plan's branch
    /// last held it, into the plan's folder. False when it could not be written.
    /// </summary>
    public static bool WriteDiff(IRepository repository, PlanLog log)
    {
        try
        {
            if (log.State() is not { Landing: { } landing, Holds: { } holds })
            {
                return false;
            }

            repository.WriteDiff(holds, landing.Commit, DiffOf(log, landing.Gate));
            return true;
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string Ticked(IRepository repository, Address plan, string commit, string document, string ticked, string gate)
    {
        var folder = Path.Combine(Driver.WorktreeRootOf(repository.MainRootFolder, $"{plan}-landing"), $"tick-{Guid.NewGuid():N}"[..13]);
        var worktree = repository.AddWorkingCopy(folder, commit);
        try
        {
            File.WriteAllText(Path.Combine(worktree.Folder, document), ticked);
            return repository.CommitFile(worktree, document, $"{Git.CommitPrefix}tick {new StepAddress(plan, gate)}");
        }
        finally
        {
            repository.RemoveWorkingCopy(worktree.Folder);
        }
    }

    private static SalonSetupException Refused(string why) => new(SetupError.NothingToActOn, why);
}
