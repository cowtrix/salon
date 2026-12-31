using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// What the person says of a human step or part of a plan: that it is done, by <c>salon plan done</c> and the page,
/// that it failed, by <c>salon plan fail</c>, or that they give it up, by <c>salon plan drop</c>.
/// </summary>
public sealed class PlanMarksDone(TimeProvider time, OutsideMet outside, LandedWork landedWork)
{
    public const string ByCommand = "command";
    public const string ByPage = "page";

    /// <summary>
    /// The plan's document as the repository's branch has it, where it was moved into <c>done/</c> too; null where
    /// it is in neither place or the plan was never approved.
    /// </summary>
    public static PlanDocument? OnInto(IRepository repository, Address plan, PlanState state) =>
        OnInto(repository, plan, state, repository.ReadFileAt);

    /// <summary>As the other, for a caller that has a way of its own to read a file at a commit.</summary>
    public static PlanDocument? OnInto(IRepository repository, Address plan, PlanState state, Func<string, string, string?> read)
    {
        if (state is not { Into: { } into, Document: { } path })
        {
            return null;
        }

        try
        {
            return PlanFiles.ReadAt(read, repository.ResolveBranch(into), path) is { } text ? Plans.Read(plan, text) : null;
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
    public StepMarkedDone Mark(IRepository repository, Address plan, string letter, string how, string note, out IReadOnlyList<string> notFinished) =>
        (StepMarkedDone)Written(repository, plan, letter, how, note, drop: false, out notFinished);

    /// <summary>
    /// Marks a step that failed <c>dropped</c>, on the branch <see cref="Mark"/> would tick it on, and records why.
    /// Throws <see cref="SalonSetupException"/>, with nothing recorded, where the note is empty, <see cref="Mark"/>
    /// would refuse the step, or no failure of it stands. A plan the drop leaves finished is moved to <c>done/</c>.
    /// </summary>
    /// <param name="notFinished">Why the plan is finished and was not moved; empty otherwise. The drop stands.</param>
    public StepDropped Drop(IRepository repository, Address plan, string letter, string how, string note, out IReadOnlyList<string> notFinished)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            throw Refused("A dropped step needs a note that says why it is given up.");
        }

        return (StepDropped)Written(repository, plan, letter, how, note, drop: true, out notFinished);
    }

    private StepWritten Written(IRepository repository, Address plan, string letter, string how, string note, bool drop, out IReadOnlyList<string> notFinished)
    {
        var (written, byHand, again) = drop ? ("dropped", "mark the step dropped", "Drop it again") : ("ticked", "tick the step", "Mark it again");
        StepWritten? recorded = null;
        new PlanLog(repository.MainRootFolder, plan).Append(time, state =>
        {
            var (branch, into, path, landed, from, document) = AtItsTurn(repository, plan, state, letter);
            if (drop && !HumanSteps.Standing(document, state).Any(failure => failure.Letter == letter))
            {
                throw Refused($"{plan}{letter} has no failure that stands, and only a failed step is dropped. `salon plan fail {plan}{letter} --note <text>` records one.");
            }

            var target = landed ? into : branch;
            if (repository.ReadFileAt(from, path) is not { } text)
            {
                throw Refused($"The plan's document, {path}, is not on {target}, so {plan}{letter} cannot be {written} there. Put it back, or {byHand} in it by hand.");
            }

            var there = Plans.Read(plan, text);
            if (there.Find(letter) is not { Ticked: false, Dropped: false } step || !HumanSteps.IsHuman(there, step) || there.PartsOf(letter).Count > 0)
            {
                throw Refused($"{path} on {target} does not have {plan}{letter} as an unticked human step, so it cannot be {written} there.");
            }

            var changed = drop ? Plans.Drop(plan, text, letter) : Plans.Tick(plan, text, [letter]);
            var message = CommitLines.Message(CommitKind.Tick, $"{letter} {(drop ? "dropped" : "done")}") with { Plan = plan };
            var checkedOut = repository.CheckedOutBranch();
            if (checkedOut == target && !landed)
            {
                throw Refused($"Branch {branch} is checked out, and salon moves a plan's branch only where no checkout holds it. Switch to {into}.");
            }

            var commit = PlanLandings.Written(repository, plan, from, path, changed, message);
            if (checkedOut != target)
            {
                repository.AdvanceBranch(target, commit, from);
            }
            else if (repository.Head() != from)
            {
                throw Refused($"{into} moved while {plan}{letter} was being {written}. {again}.");
            }
            // Where landings are squashed the branch is kept linear, so it is moved up to the commit and never merged.
            else if ((ConfigLoader.Load(repository.MainRootFolder).SquashesLandings
                ? repository.FastForward(commit)
                : repository.Merge(commit, message)) is { } said)
            {
                // A merge that would write over a change not committed is refused by source control, which says why.
                throw Refused($"{path} could not be {written} on {into} without touching other work: {(said.Length > 400 ? $"{said[..400]}…" : said).ReplaceLineEndings(" ")}");
            }
            else
            {
                commit = repository.ResolveBranch(into);
            }

            var by = repository.UserName() ?? "";
            recorded = drop
                ? new StepDropped { Step = letter, Branch = target, From = from, Commit = commit, By = by, How = how, Note = note.Trim() }
                : new StepMarkedDone { Step = letter, Branch = target, From = from, Commit = commit, By = by, How = how, Note = note.Trim() };
            return recorded;
        });

        if (recorded is null)
        {
            throw Refused($"{plan}{letter} was not {(drop ? "dropped" : "marked")}.");
        }

        notFinished = PlanFinishing.OfItself(repository, plan, landedWork);
        return recorded;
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
    /// tick would be made on, and <c>Document</c> the document so judged.
    /// </summary>
    private (string Branch, string Into, string Path, bool Landed, string From, PlanDocument Document) AtItsTurn(IRepository repository, Address plan, PlanState state, string letter)
    {
        var press = Press(repository, plan, state);
        var document = HumanSteps.Ticked(press.Read, state, press.OnInto);
        if (HumanSteps.Refusal(document, state, letter, press.Met) is { } why)
        {
            throw Refused(why);
        }

        return (press.Branch, press.Into, press.Path, press.Landed, press.From, document);
    }

    /// <summary>
    /// The plan as a press on one of its steps is judged, with the step's line as the plan's branch has it, null where
    /// it has none, and why the step is not the person's to complete now, null where it is.
    /// </summary>
    public (PlanView View, PlanStep? Step, string? Refusal) Judged(IRepository repository, Address plan, PlanState state, string letter)
    {
        var press = Press(repository, plan, state);
        return (
            PlanView.Of(press.Read, state, "", press.Met, press.Tip, onInto: press.OnInto),
            press.Read.Find(letter),
            HumanSteps.Refusal(HumanSteps.Ticked(press.Read, state, press.OnInto), state, letter, press.Met));
    }

    private (string Branch, string Into, string Path, bool Landed, string Tip, string From, PlanDocument Read, PlanDocument? OnInto, Func<After, bool> Met) Press(
        IRepository repository, Address plan, PlanState state)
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
        var unmet = false;
        var main = repository.ResolveBranch(into);
        return (branch, into, path, landed, tip, from, read, landed ? OnInto(repository, plan, state) : null,
            after => outside.Holds(repository, from, after, ref unmet) || outside.Holds(repository, main, after, ref unmet));
    }

    private static SalonSetupException Refused(string why) => new(SetupError.NothingToActOn, why);
}
