using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// What the person says of a human step or part of a plan: that it is done, by <c>salon plan done</c> and the page, or
/// that it failed, by <c>salon plan fail</c>.
/// </summary>
public sealed class PlanMarksDone(TimeProvider time, OutsideMet outside, LandedWork landedWork)
{
    public const string ByCommand = "command";
    public const string ByPage = "page";

    /// <summary>
    /// The plan's document as the repository's branch has it, where it was moved into <c>done/</c> too; null where
    /// it is in neither place or the plan was never approved.
    /// </summary>
    public static PlanDocument? OnInto(IRepository repository, Address plan, PlanState state)
    {
        if (state is not { Into: { } into, Document: { } path })
        {
            return null;
        }

        try
        {
            return PlanFiles.ReadAt(repository, repository.ResolveBranch(into), path) is { } text ? Plans.Read(plan, text) : null;
        }
        catch (SourceControlException)
        {
            return null;
        }
    }

    /// <summary>
    /// Ticks the step in a commit of its own, on the plan's branch while the last gate has not landed and on the
    /// repository's branch after, and records the mark. Throws <see cref="SalonSetupException"/>, with nothing
    /// recorded, where it cannot be marked. A plan the mark leaves finished is moved to <c>done/</c>.
    /// </summary>
    /// <param name="notFinished">Why the plan is finished and was not moved; empty otherwise. The mark stands.</param>
    public StepMarkedDone Mark(IRepository repository, Address plan, string letter, string how, string note, out IReadOnlyList<string> notFinished)
    {
        StepMarkedDone? marked = null;
        new PlanLog(repository.MainRootFolder, plan).Append(time, state =>
        {
            var (branch, into, path, landed, from) = AtItsTurn(repository, plan, state, letter);
            var target = landed ? into : branch;
            if (repository.ReadFileAt(from, path) is not { } text)
            {
                throw Refused($"The plan's document, {path}, is not on {target}, so {plan}{letter} cannot be ticked there. Put it back, or tick the step in it by hand.");
            }

            var there = Plans.Read(plan, text);
            if (there.Find(letter) is not { Ticked: false } step || !HumanSteps.IsHuman(there, step) || there.PartsOf(letter).Count > 0)
            {
                throw Refused($"{path} on {target} does not have {plan}{letter} as an unticked human step, so it cannot be ticked there.");
            }

            var ticked = Plans.Tick(plan, text, [letter]);
            var message = CommitLines.Message(CommitKind.Tick, $"{letter} done") with { Plan = plan };
            var checkedOut = repository.CheckedOutBranch();
            if (checkedOut == target && !landed)
            {
                throw Refused($"Branch {branch} is checked out, and salon moves a plan's branch only where no checkout holds it. Switch to {into}.");
            }

            var commit = PlanLandings.Written(repository, plan, from, path, ticked, message);
            if (checkedOut != target)
            {
                repository.AdvanceBranch(target, commit, from);
            }
            else if (repository.Head() != from)
            {
                throw Refused($"{into} moved while {plan}{letter} was being ticked. Mark it again.");
            }
            // Where landings are squashed the branch is kept linear, so it is moved up to the commit and never merged.
            else if ((ConfigLoader.Load(repository.MainRootFolder).SquashesLandings
                ? repository.FastForward(commit)
                : repository.Merge(commit, message)) is { } said)
            {
                // A merge that would write over a change not committed is refused by source control, which says why.
                throw Refused($"{path} could not be ticked on {into} without touching other work: {(said.Length > 400 ? $"{said[..400]}…" : said).ReplaceLineEndings(" ")}");
            }
            else
            {
                commit = repository.ResolveBranch(into);
            }

            marked = new StepMarkedDone
            {
                Step = letter,
                Branch = target,
                From = from,
                Commit = commit,
                By = repository.UserName() ?? "",
                How = how,
                Note = note.Trim(),
            };
            return marked;
        });

        if (marked is null)
        {
            throw Refused($"{plan}{letter} was not marked.");
        }

        notFinished = PlanFinishing.OfItself(repository, plan, landedWork);
        return marked;
    }

    /// <summary>
    /// Records that what the person tried did not work, with no commit and no branch moved. Throws
    /// <see cref="SalonSetupException"/>, with nothing recorded, where the note is empty or <see cref="Mark"/> would
    /// refuse the step before ticking it.
    /// </summary>
    public StepFailed Fail(IRepository repository, Address plan, string letter, string how, string note)
    {
        if (note.Trim() is not { Length: > 0 } said)
        {
            throw Refused("A failed step needs a note that says what did not work.");
        }

        StepFailed? failed = null;
        new PlanLog(repository.MainRootFolder, plan).Append(time, state =>
        {
            AtItsTurn(repository, plan, state, letter);
            failed = new StepFailed { Step = letter, Note = said, By = repository.UserName() ?? "", How = how };
            return failed;
        });

        return failed ?? throw Refused($"{plan}{letter} was not recorded as failed.");
    }

    /// <summary>
    /// Refuses a step or part whose turn has not come, judged from the plan's document as its branch has it, ticked
    /// as the log and, once the last gate has landed, the repository's branch have it. <c>From</c> is the commit a
    /// tick would be made on.
    /// </summary>
    private (string Branch, string Into, string Path, bool Landed, string From) AtItsTurn(IRepository repository, Address plan, PlanState state, string letter)
    {
        if (state is not { Approved: true, Branch: { } branch, Into: { } into, Document: { } path })
        {
            throw Refused($"{plan} is not approved.");
        }

        var tip = repository.ResolveBranch(branch);
        if (repository.ReadFileAt(tip, path) is not { } onBranch)
        {
            throw Refused($"The plan's document, {path}, is not on {branch}.");
        }

        var read = Plans.Read(plan, onBranch);
        var landed = HumanSteps.HasLanded(read, state);
        var from = landed ? repository.ResolveBranch(into) : tip;
        var document = HumanSteps.Ticked(read, state, landed ? OnInto(repository, plan, state) : null);
        var unmet = false;
        var main = repository.ResolveBranch(into);
        if (HumanSteps.Refusal(document, state, letter, after => outside.Holds(repository, from, after, ref unmet) || outside.Holds(repository, main, after, ref unmet)) is { } why)
        {
            throw Refused(why);
        }

        return (branch, into, path, landed, from);
    }

    private static SalonSetupException Refused(string why) => new(SetupError.NothingToActOn, why);
}
