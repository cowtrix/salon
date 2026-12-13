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
    public static Landed Approve(IRepository repository, Address plan, TimeProvider time, SpendingLimit? spending = null, ISourceControl? sourceControl = null)
    {
        var log = new PlanLog(repository.MainRootFolder, plan);
        log.Append(time, state =>
        {
            var landing = Waiting(repository, plan, state);
            return state.Approving == landing ? null : new LandingApproved { Gate = landing.Gate, Commit = landing.Commit, By = repository.UserName() };
        });

        return Land(repository, log, time, spending, sourceControl);
    }

    /// <summary>The longest a note or a reason at a plan's gate may be, in characters.</summary>
    public const int NoteLimit = 2_000;

    /// <summary>
    /// Records that the person sends the landing that waits back with a note. The plan's branch is kept as it is,
    /// and no gate is shown until a mend is merged into it. Throws <see cref="SalonSetupException"/> when no
    /// landing waits or the note is empty or too long.
    /// </summary>
    public static LandingRevision Revise(IRepository repository, Address plan, string note, TimeProvider time)
    {
        note = note.ReplaceLineEndings("\n").Trim();
        if (note.Length == 0)
        {
            throw Refused("A landing is sent back with a note saying what is to change.");
        }

        if (note.Length > NoteLimit)
        {
            throw Refused($"The note is {note.Length} characters, and may be at most {NoteLimit}.");
        }

        var log = new PlanLog(repository.MainRootFolder, plan);
        log.Append(time, state =>
        {
            var landing = Waiting(repository, plan, state);
            return new LandingRevised { Gate = landing.Gate, Commit = landing.Commit, Note = note, By = repository.UserName() };
        });
        return log.State().Revising!;
    }

    /// <summary>
    /// Rejects the landing that waits: the plan's branch is tagged where it stands and set back to the
    /// repository's branch, so the steps of the stretch are unticked on it, and the plan starts nothing while
    /// that stands. A rejection cut off after the branch was set back is recorded when asked again. Throws
    /// <see cref="SalonSetupException"/> when no landing waits or the plan's branch is checked out.
    /// </summary>
    public static LandingRejection Reject(IRepository repository, Address plan, string? reason, TimeProvider time)
    {
        reason = (reason ?? "").ReplaceLineEndings("\n").Trim();
        if (reason.Length > NoteLimit)
        {
            throw Refused($"The reason is {reason.Length} characters, and may be at most {NoteLimit}.");
        }

        var log = new PlanLog(repository.MainRootFolder, plan);
        log.Append(time, state =>
        {
            if (state.Rejected is not null)
            {
                return null;
            }

            var landing = Waiting(repository, plan, state, setBack: true);
            if (state.Tasks.FirstOrDefault(task => task is { Dropped: false, Merged: null }) is { } running)
            {
                throw Refused($"Task {(running.Address.Length > 0 ? running.Address : running.TaskId)} of {plan} is still under way. A landing is rejected once it has ended.");
            }

            var branch = state.Branch!;
            var at = repository.ResolveBranch(branch);
            var to = at == landing.Commit ? repository.ResolveBranch(state.Into!) : at;
            if (at == landing.Commit && repository.CheckedOutBranch() == branch)
            {
                throw Refused($"Branch {branch} is checked out, and salon moves a plan's branch only where no checkout holds it. Switch to {state.Into}.");
            }

            var tag = repository.Tag($"{BranchTagged.Rejected}{branch}", landing.Commit);
            if (at == landing.Commit)
            {
                repository.AdvanceBranch(branch, to, at);
            }

            return new LandingRejected { Gate = landing.Gate, Commit = landing.Commit, Tag = tag, To = to, Reason = reason, By = repository.UserName() };
        });
        return log.State().Rejected!;
    }

    /// <summary>
    /// The landing that waits on the person, the plan's branch standing where the gate showed it; throws when
    /// none does.
    /// </summary>
    /// <param name="setBack">
    /// The plan's branch no longer holding the landing, and standing at or behind the repository's branch, counts
    /// too: a rejection was cut off there.
    /// </param>
    private static PlanLanding Waiting(IRepository repository, Address plan, PlanState state, bool setBack = false)
    {
        if (state is not { Approved: true, Branch: { } branch, Into: { } into })
        {
            throw Refused($"Plan {plan} is not approved.");
        }

        if (state.Declined is not null)
        {
            throw Refused($"Plan {plan} was declined, and nothing of it lands.");
        }

        if (state.Rejected is { } rejected)
        {
            throw Refused($"The landing of {plan} at gate {rejected.Gate} was rejected.");
        }

        var at = repository.ResolveBranch(branch);
        var onto = repository.ResolveBranch(into);
        if (state.Landing is not { } landing
            || (at != landing.Commit && !(setBack && !repository.IsAncestor(landing.Commit, at) && repository.IsAncestor(at, onto))))
        {
            throw Refused($"No landing of {plan} waits. A gate is shown once every step it waits on is done and the landing's checks have passed.");
        }

        // A merge cut off before it was recorded is the server's to find, and is not undone here.
        if (state.Approving is not null && repository.IsAncestor(landing.Commit, onto))
        {
            throw Refused($"The landing of {plan} at gate {landing.Gate} was approved, and {into} holds it already.");
        }

        return landing;
    }

    /// <summary>
    /// Merges the landing the person approved into the repository's branch, where the plan's branch holds that
    /// branch and stands as the landing's checks passed it. The gate is ticked in a commit on top, the repository's
    /// branch is moved to it and then the plan's, so a merge cut off is found by the plan's branch being behind.
    /// An approval is withdrawn where the plan's branch is no longer the commit it was for. The plan's last gate
    /// lands with the plan's summary in a commit of its own.
    /// </summary>
    /// <param name="spending">What counts what the plan has used, for its summary. Without it its owner's turns are not counted.</param>
    /// <param name="sourceControl">What <paramref name="repository"/> was opened with; git when none is given.</param>
    public static Landed Land(IRepository repository, PlanLog log, TimeProvider time, SpendingLimit? spending = null, ISourceControl? sourceControl = null)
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

            if (state.Landing != approving || !new PlanBranches(repository, time, sourceControl).HoldsAllOf(at, from))
            {
                return null;
            }

            if (repository.CheckedOutBranch() is var checkedOut && checkedOut == branch)
            {
                landed = new Landed(null, $"Branch {branch} is checked out, and salon moves a plan's branch only where no checkout holds it. Switch to {into}.", false);
                return null;
            }

            var marked = Plans.Tick(log.Plan, text, [gate]);
            var tick = Written(repository, log.Plan, at, document, marked, CommitLines.Message(CommitKind.Tick, $"gate {gate}") with { Plan = log.Plan });
            if (Plans.Read(log.Plan, marked).LastGate?.Letter == gate)
            {
                var summary = PlanSummaries.Text(repository, log, state, marked,spending ?? new SpendingLimit(repository.MainRootFolder, time, sourceControl: sourceControl),
                    new LandingMerged { Gate = gate, Commit = "", From = from, Seq = state.LastSeq + 1, At = time.GetUtcNow() });
                tick = Written(repository, log.Plan, tick, PlanSummary.PathOf(log.Plan), summary, PlanSummaries.Message(log.Plan, marked));
            }

            if (checkedOut != into)
            {
                // Where the repository's branch is ahead by the catalogue alone, that is kept by a merge.
                if (!repository.IsAncestor(from, tick))
                {
                    if (repository.MergeCommits(tick, from, CommitLines.Message(CommitKind.Land, $"gate {gate}") with { Plan = log.Plan }) is not { } kept)
                    {
                        return null;
                    }

                    tick = kept;
                }

                repository.AdvanceBranch(into, tick, from);
            }
            else if (repository.Head() != from)
            {
                return null;
            }
            else if (repository.Merge(tick, CommitLines.Message(CommitKind.Land, $"gate {gate}") with { Plan = log.Plan }) is { } said)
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

    /// <summary>A commit on top of <paramref name="commit"/> that holds one file as given. No branch moves.</summary>
    internal static string Written(IRepository repository, Address plan, string commit, string document, string text, CommitMessage message)
    {
        var folder = Path.Combine(Driver.WorktreeRootOf(repository.MainRootFolder, $"{plan}-landing"), $"tick-{Guid.NewGuid():N}"[..13]);
        var worktree = repository.AddWorkingCopy(folder, commit);
        try
        {
            var file = Path.Combine(worktree.Folder, document);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
            return repository.CommitFile(worktree, document, message);
        }
        finally
        {
            repository.RemoveWorkingCopy(worktree.Folder);
        }
    }

    private static SalonSetupException Refused(string why) => new(SetupError.NothingToActOn, why);
}
