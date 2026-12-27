using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A change to a plan, read against the plan as it stands on its branch.</summary>
/// <param name="Text">The plan's document as changed; null where the change is refused.</param>
/// <param name="Difference">How the plan would differ from what was approved, each difference a line.</param>
public sealed record PlanChangeRead(string? Text, IReadOnlyList<string> Touched, IReadOnlyList<string> Difference, IReadOnlyList<string> Refusals)
{
    /// <summary>The steps that what the change adds to the territory is for; empty where it adds nothing to it.</summary>
    public IReadOnlyList<string> For { get; init; } = [];

    /// <summary>The files looked for on disk since a <c>Does:</c> line names them, in order; empty where no plan's file was.</summary>
    public IReadOnlyList<string> Named { get; init; } = [];

    /// <summary>Whether a plan or the catalogue of the repository could not be read, so that the same reading may later say otherwise.</summary>
    public bool Unread { get; init; }
}

/// <summary>A change to an approved plan: proposed by its owner, and approved or declined by the person.</summary>
public sealed class PlanChanges(TimeProvider time, LandedWork landedWork)
{
    /// <summary>A territory as given in one line, its paths separated by commas; null where none is given.</summary>
    public static IReadOnlyList<string>? Paths(string? territory) =>
        Plans.TerritoryOf(territory ?? "") is { Count: > 0 } paths ? paths : null;

    /// <summary>
    /// Reads proposed step lines, a territory and tokens to add against a plan as it stands on its branch, and
    /// runs the plan's check on what they would leave. Nothing is written.
    /// </summary>
    /// <param name="territory">Null to keep the plan's.</param>
    /// <param name="waiting">
    /// The change waits already. It was held to naming the steps its territory is for when it was proposed, and the
    /// plan's document may hold it: an approval cut off before it was recorded wrote it.
    /// </param>
    public static PlanChangeRead Read(IRepository repository, Address plan, PlanState state, string lines, IReadOnlyList<string>? territory, long budget, bool waiting = false)
    {
        if (state is not { Approved: true, Declined: null, Branch: { } branch, Document: { } path })
        {
            return new(null, [], [], [$"Plan {plan} is not an approved plan that still runs."]);
        }

        if (repository.ReadFileAt(repository.ResolveBranch(branch), path) is not { } text)
        {
            return new(null, [], [], [$"The plan's document, {path}, is not on {branch}."]);
        }

        if (Owner.Ended(plan, state, Plans.Read(plan, text)) is { } ended)
        {
            return new(null, [], [], [ended]);
        }

        var held = state.Tasks
            .Where(task => task is { Dropped: false, Discarded: false, Merged: null })
            .SelectMany(task => task.Steps.Select(letter => (letter, task)))
            .GroupBy(held => held.letter)
            .ToDictionary(group => group.Key, group => $"task {(group.First().task.Address.Length > 0 ? group.First().task.Address : group.First().task.TaskId)} is doing it.");
        var changed = Plans.Change(plan, text, lines, held);
        if (changed.Text is not { } changedText)
        {
            return new(null, changed.Touched, [], changed.Refusals);
        }

        var taken = state.Added
            .SelectMany(added => added.Choices.Select(choice => (choice.Letter, added.Gate)))
            .Where(choice => Plans.Read(plan, changedText).Find(choice.Letter) is not null)
            .Select(choice => $"Letter {choice.Letter} is held by a choice added at gate {choice.Gate}.")
            .ToList();
        if (taken.Count > 0)
        {
            return new(null, changed.Touched, [], taken);
        }

        if (budget < 0)
        {
            return new(null, changed.Touched, [], ["A change adds to the plan's budget or leaves it: it takes nothing from it."]);
        }

        var same = territory is null || territory.SequenceEqual(state.Territory);
        if (!same)
        {
            changedText = Plans.WithTerritory(changedText, territory!);
        }

        if (changed.Touched.Count + changed.Added.Count == 0 && same && budget == 0 && state.Rejected is null && !waiting)
        {
            return new(null, [], [], ["The change alters nothing of the plan."]);
        }

        var adds = !same && territory!.Any(path => !state.Territory.Any(old => Globs.Within(path, old)));
        IReadOnlyList<string> named = adds ? Plans.For(plan, lines) : [];
        var before = Plans.AsApproved(plan, state.Steps);
        var root = repository.MainRootFolder;
        var after = PlanFiles.WithNamed(root, Plans.Read(plan, changedText) with { Approved = true });
        // Checked as the plan will run, with what owners added at its gates, which the change's text does not hold.
        var stood = Plans.Read(plan, state.WithAdded(text));
        var checkedPlan = PlanFiles.WithNamed(root, Plans.Read(plan, state.WithAdded(changedText)) with { Approved = true });
        var current = CurrentPlans.Read(root, () => repository);
        var drafted = DraftedPlans.Read(repository, out var unopened);
        var (looked, unread) = (current.Documents.Append(after).Append(checkedPlan).SelectMany(document => document.Named.Keys).Distinct().Order(StringComparer.Ordinal).ToList(), current.Unread.Count > 0 || unopened);
        IReadOnlyList<PlanDocument> plans = [.. current.Documents.Where(other => other.Address != plan), checkedPlan];
        List<string> refusals =
        [
            .. Plans.Oversize(stood, checkedPlan),
            // Against the document as it stood, not the approved steps, which hold nothing of what could not be read.
            .. Plans.Brought(stood, checkedPlan).Select(p => p.Message),
            .. Plans.DoesAdded(stood, checkedPlan, [.. plans.Where(other => other.Address != plan)]).Select(p => p.Message),
            .. Plans.TogetherAdded(stood, checkedPlan, [.. plans.Where(other => other.Address != plan)]).Select(p => p.Message),
            .. PlanRuns.Refusals(plan, plans, state.Budget + budget, territory ?? state.Territory, Policy.ProtectedPaths(ConfigLoader.Load(root)), drafted, change: true),
            .. current.Refusals(plan, plans),
            .. adds && !waiting ? Unreached(repository, plan, state, Plans.Read(plan, changedText), changed, territory!, named) : [],
        ];
        if (refusals.Count > 0)
        {
            return new(null, changed.Touched, [], refusals) { Named = looked, Unread = unread };
        }

        List<string> difference = [.. Plans.Difference(before, after)];
        if (!same)
        {
            var goal = named.Count == 0 ? "" : $" for {(named.Count == 1 ? "step" : "steps")} {string.Join(", ", named)}";
            difference.Add($"Territory{goal}: {string.Join(", ", territory!)}, which was: {string.Join(", ", state.Territory)}");
        }

        if (budget > 0)
        {
            difference.Add($"Budget: {budget} weighted tokens more, {state.Budget + budget} in all.");
        }

        if (difference.Count == 0)
        {
            difference.Add("The same steps again.");
        }

        return new(changedText, changed.Touched, difference, []) { For = named, Named = looked, Unread = unread };
    }

    /// <summary>
    /// Why a change cannot be for the steps it names. A step begun or done cannot be held, so it is named only where
    /// the change also adds or alters a step that lists a file only the new territory holds. A step whose unmerged
    /// tasks have all escalated is not begun: a continued task takes the plan's territory.
    /// </summary>
    private static List<string> Unreached(IRepository repository, Address plan, PlanState state, PlanDocument changedPlan, PlanChanged changed,
        IReadOnlyList<string> territory, IReadOnlyList<string> named)
    {
        if (named.Count == 0)
        {
            return ["A change that adds to the territory names the step it is for, in a line of its own in `lines`, such as `For: b`. That step waits while the change does."];
        }

        var served = changed.Added.Concat(changed.Touched)
            .Select(changedPlan.Find)
            .Any(step => step is { Runs: true } && step.Files.Any(file => Globs.MatchesAny(territory, file) && !Globs.MatchesAny(state.Territory, file)));
        var refusals = new List<string>();
        // A task whose log is missing or cannot be read has no view here, so it counts as started.
        var escalated = PlanEscalations.Waiting(TaskArchive.OfMain(repository), state)
            .Where(Owner.Escalated)
            .Select(view => view.TaskId)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var letter in named)
        {
            if (changedPlan.Find(letter) is not { } step)
            {
                refusals.Add($"`For:` names {letter}, which is not a step of {plan}.");
            }
            else if (!step.Runs || step.Gate)
            {
                refusals.Add($"`For:` names step {letter}, which writes no file: it is a gate, a choice, a step for the person or dropped. Name the step that is to write the new path.");
            }
            else if (!served)
            {
                var tasks = state.Tasks.Where(task => !task.Dropped && !task.Discarded && task.Steps.Any(held => PlanTasks.Overlaps(held, letter))).ToList();
                var begun = step.Ticked || tasks.Any(task => task.Merged is not null) ? "done"
                    : tasks.Any(task => !escalated.Contains(task.TaskId)) ? "started"
                    : null;
                if (begun is not null)
                {
                    refusals.Add($"Step {letter} is already {begun}, so the change cannot hold it. Also add or alter a step that will use the new path, and list a file under that path in the step's `Files:` item.");
                }
            }
        }

        return refusals;
    }

    /// <summary>
    /// Why the change that waits can no longer be approved, as the plan now stands; empty where it can, where none
    /// waits, or where that cannot be read.
    /// </summary>
    public static IReadOnlyList<string> Unapprovable(IRepository repository, Address plan, PlanState state) =>
        ReadWaiting(repository, plan, state)?.Refusals ?? [];

    /// <summary>The reading behind <see cref="Unapprovable"/>, which holds nothing where no change waits; null where it cannot be read.</summary>
    internal static PlanChangeRead? ReadWaiting(IRepository repository, Address plan, PlanState state)
    {
        if (state.Change is not { } change)
        {
            return new(null, [], [], []);
        }

        return Tried(() => Read(repository, plan, state, change.Lines, change.Territory, change.Budget, waiting: true));
    }

    /// <summary>The reading of an owner's ask for a change, as <see cref="Propose"/> would put it; null where it cannot be read.</summary>
    internal static PlanChangeRead? ReadAsked(IRepository repository, Address plan, PlanState state, OwnerAsk ask) =>
        Tried(() => Read(repository, plan, state, ask.Note, Paths(ask.Territory), ask.Tokens));

    private static PlanChangeRead? Tried(Func<PlanChangeRead> read)
    {
        try
        {
            return read();
        }
        catch (Exception e) when (e is SalonSetupException or SourceControlException or JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Records a change as waiting on the person, in the place of one that waited. Null, with why, where the
    /// plan's check refuses what it would leave. An ask the log already holds as put records nothing and gives the
    /// change it became, whatever became of that change.
    /// </summary>
    /// <param name="requests">
    /// The Specialists' requests it answers, recorded with it. One that the plan, as it now stands, no longer lets
    /// a change answer is left out.
    /// </param>
    /// <param name="ask">The number of the owner's ask it came from; zero where it came from none.</param>
    /// <param name="asked">
    /// Whether that ask is still open, looked at under the log's lock: its owner may have taken it back since it was
    /// read. Where it is not, nothing is recorded.
    /// </param>
    public (PlanChange? Change, IReadOnlyList<string> Refusals) Propose(IRepository repository, Address plan, string lines, IReadOnlyList<string>? territory, long budget, string why, IReadOnlyList<int>? requests = null,
        long ask = 0, Func<bool>? asked = null)
    {
        IReadOnlyList<string> refusals = [];
        var log = new PlanLog(repository.MainRootFolder, plan);
        PlanChange? earlier = null;
        var made = log.Append(time, state =>
        {
            // The server may have stopped between the put and the ask's settling.
            earlier = ask > 0 ? Became(log, ask) : null;
            if (earlier is not null || asked?.Invoke() == false)
            {
                return null;
            }

            var read = Read(repository, plan, state, lines, territory, budget);
            refusals = read.Refusals;
            return read.Text is null ? null : new ChangeProposed
            {
                Change = state.Changes + 1,
                Ask = ask,
                Lines = lines.ReplaceLineEndings("\n").Trim(),
                Territory = territory is null || territory.SequenceEqual(state.Territory) ? null : territory,
                Budget = budget,
                Why = Escalations.OneLine(why),
                Touches = read.Touched,
                For = read.For,
                Difference = read.Difference,
                Requests = [.. (requests ?? []).Where(number => PlanRequests.MayAnswer(state, number))],
            };
        });
        return (made is ChangeProposed ? log.State().Change : earlier, refusals);
    }

    /// <summary>The change an ask became, as it was when put; null where the log holds none for it.</summary>
    private static PlanChange? Became(PlanLog log, long ask)
    {
        var events = log.Read();
        var put = events.LastOrDefault(e => e is ChangeProposed proposed && proposed.Ask == ask);
        return put is null ? null : PlanState.Fold([.. events.TakeWhile(e => e.Seq <= put.Seq)]).Change;
    }

    /// <summary>
    /// The plan's owner takes back its newest change that is not decided: the one asked for and not yet put, where
    /// there is one, and otherwise the one that waits on the person. All of it is decided under the log's lock, so an
    /// approval or a put at the same moment is settled one way. Says which it took back; throws
    /// <see cref="SalonSetupException"/> where nothing waits.
    /// </summary>
    /// <param name="asks">The owner's open asks.</param>
    /// <param name="settle">Records an ask as not done.</param>
    public static string Withdraw(PlanLog log, TimeProvider time, Address plan, string why, Func<IReadOnlyList<OwnerAsk>> asks, Action<OwnerAsk> settle)
    {
        var said = "";
        log.Append(time, state =>
        {
            var open = asks().LastOrDefault(ask => ask.Kind == Owner.ProposeChange);
            if (open is not null && open.Seq > state.LastAsk)
            {
                settle(open);
                said = "Taken back: the change you last proposed, which salon had not yet put to the user. It is never put.";
                return null;
            }

            if (state.Change is not { } change)
            {
                throw Refused(state.Changes == 0 ? $"No change to {plan} waits."
                    : state.TakenBack is not null ? $"No change to {plan} waits: you took change {state.Changes} back."
                    : $"Change {state.Changes} of {plan} was decided: the user {(state.Decided.Any(d => d.Number == state.Changes && d.Approved) ? "approved" : "declined")} it.");
            }

            Waiting(plan, state, change.Number);
            // Put, and its ask not yet settled.
            if (open is not null && open.Seq == change.Ask)
            {
                settle(open);
            }

            said = $"Taken back: change {change.Number}, which waited on the user.";
            return new ChangeWithdrawn { Change = change.Number, Why = why };
        });
        return said;
    }

    /// <summary>
    /// The person approves the change that waits: it is read against the plan's branch as that now stands, written
    /// into the plan's document in a commit there, and recorded with the steps as they are approved from then.
    /// A document that holds it already is recorded as it stands.
    /// Throws <see cref="SalonSetupException"/> where no such change waits, the plan's check now refuses it, or
    /// the plan's branch is checked out. A plan the change leaves finished is moved to <c>done/</c>, its document
    /// brought to the repository's branch first where that is all its branch holds beyond it.
    /// </summary>
    /// <param name="notFinished">Why the plan is finished and was not moved; empty otherwise. The change stands.</param>
    public ChangeApproved Approve(IRepository repository, Address plan, int number, out IReadOnlyList<string> notFinished)
    {
        var log = new PlanLog(repository.MainRootFolder, plan);
        var approved = (ChangeApproved)log.Append(time, state =>
        {
            var change = Waiting(plan, state, number);
            var read = Read(repository, plan, state, change.Lines, change.Territory, change.Budget, waiting: true);
            if (read.Text is not { } text)
            {
                throw Refused($"Change {number} of {plan} can no longer be made as the plan now stands:\n{string.Join("\n", read.Refusals.Select(r => $"- {r}"))}");
            }

            var branch = state.Branch!;
            var at = repository.ResolveBranch(branch);
            var commit = at;
            if (repository.ReadFileAt(at, state.Document!) != text)
            {
                if (repository.CheckedOutBranch() == branch)
                {
                    throw Refused($"Branch {branch} is checked out, and salon moves a plan's branch only where no checkout holds it. Switch to {state.Into}.");
                }

                commit = PlanLandings.Written(repository, plan, at, state.Document!, text, CommitLines.Message(CommitKind.Change, $"change {number}") with { Plan = plan });
                repository.AdvanceBranch(branch, commit, at);
            }

            return new ChangeApproved
            {
                Change = number,
                // A tick or a drop the person made is the log's to hold, so that a reverted landing can take it back.
                Steps = [.. Plans.Read(plan, text).Steps.Select(step => ApprovedStep.Of(step) with
                {
                    Ticked = state.Steps.Any(was => was.Letter == step.Letter && was.Ticked),
                    Dropped = step.Dropped && (state.Steps.Any(was => was.Letter == step.Letter && was.Dropped)
                        || !state.Marked.Any(mark => mark.Letter == step.Letter && mark.Dropped)),
                })],
                Territory = change.Territory,
                Budget = change.Budget,
                Commit = commit,
                By = repository.UserName(),
            };
        })!;

        notFinished = Finished(repository, plan, number);
        return approved;
    }

    /// <summary>
    /// A change that leaves no step open drops every gate still to land, so nothing would carry it from the plan's
    /// branch. Where only the plan's document is on that branch beyond the repository's, the document is brought
    /// across and the plan moved; other work keeps the plan where it is. Answers why a finished plan was not moved.
    /// </summary>
    private IReadOnlyList<string> Finished(IRepository repository, Address plan, int number)
    {
        try
        {
            var state = new PlanLog(repository.MainRootFolder, plan).State();
            if (state is not { Branch: { } branch, Into: { } into, Document: { } path }
                || !repository.BranchExists(branch))
            {
                return [];
            }

            var tip = repository.ResolveBranch(branch);
            if (repository.ReadFileAt(tip, path) is not { } onBranch)
            {
                return [];
            }

            var document = HumanSteps.Ticked(Plans.Read(plan, onBranch), state, PlanMarksDone.OnInto(repository, plan, state));
            if (document.Open().Count > 0)
            {
                return [];
            }

            var from = repository.ResolveBranch(into);
            if (landedWork.In(repository)(tip, from))
            {
                return PlanFinishing.OfItself(repository, plan, landedWork);
            }

            // A gate still to land carries what the branch holds, and its landing moves the plan.
            if (document.LastGate is not null && !HumanSteps.HasLanded(document, state))
            {
                return [];
            }

            var message = CommitLines.Message(CommitKind.Change, $"change {number}") with { Plan = plan };
            var byHand = $"Merge {branch} into {into}, then run `salon plan finish {plan}`.";
            if (repository.MergeCommits(from, tip, message) is not { } merged)
            {
                return [PlanFinishing.NotMoved(plan, $"{branch} and {into} do not merge cleanly. {byHand}")];
            }

            if (repository.PathsChanged(from, merged).Any(changed => changed != path))
            {
                return [PlanFinishing.NotMoved(plan, $"{branch} holds work that is not on {into}, and no gate is left to land it. {byHand}")];
            }

            if (Bring(repository, plan, (branch, tip), (into, from), path, repository.ReadFileAt(merged, path)!, message) is { } why)
            {
                return [PlanFinishing.NotMoved(plan, $"{why} {byHand}")];
            }

            return PlanFinishing.OfItself(repository, plan, landedWork);
        }
        catch (Exception e) when (PlanFinishing.Expected(e))
        {
            return [PlanFinishing.NotMoved(plan, e.Message.ReplaceLineEndings(" "))];
        }
    }

    /// <summary>
    /// Writes the document on the repository's branch, in a commit of its own, and takes the plan's branch to where
    /// that branch then stands. Why not, where it cannot without touching other work; null where it did.
    /// </summary>
    private static string? Bring(IRepository repository, Address plan, (string Name, string Tip) branch, (string Name, string Tip) into,
        string path, string text, CommitMessage message)
    {
        var checkedOut = repository.CheckedOutBranch();
        if (checkedOut == branch.Name)
        {
            return $"Branch {branch.Name} is checked out, and salon moves a plan's branch only where no checkout holds it.";
        }

        var stands = into.Tip;
        if (repository.ReadFileAt(into.Tip, path) != text)
        {
            var commit = PlanLandings.Written(repository, plan, into.Tip, path, text, message);
            if (checkedOut != into.Name)
            {
                repository.AdvanceBranch(into.Name, commit, into.Tip);
                stands = commit;
            }
            else if (repository.Head() != into.Tip)
            {
                return $"{into.Name} moved while the plan's document was being written.";
            }
            // Where landings are squashed the branch is kept linear, so it is moved up to the commit and never merged.
            else if ((ConfigLoader.Load(repository.MainRootFolder).SquashesLandings
                ? repository.FastForward(commit)
                : repository.Merge(commit, message)) is { } said)
            {
                return $"{path} could not be written on {into.Name} without touching other work: {(said.Length > 400 ? $"{said[..400]}…" : said).ReplaceLineEndings(" ")}";
            }
            else
            {
                stands = repository.ResolveBranch(into.Name);
            }
        }

        repository.AdvanceBranch(branch.Name, stands, branch.Tip);
        return null;
    }

    /// <summary>The person declines the change that waits, and the plan stays as approved.</summary>
    public void Reject(IRepository repository, Address plan, int number, string? reason) =>
        new PlanLog(repository.MainRootFolder, plan).Append(time, state =>
        {
            Waiting(plan, state, number);
            return new ChangeRejected { Change = number, Reason = (reason ?? "").ReplaceLineEndings(" ").Trim(), By = repository.UserName() };
        });

    private static PlanChange Waiting(Address plan, PlanState state, int number)
    {
        if (!state.Approved)
        {
            throw Refused($"Plan {plan} is not approved.");
        }

        if (state.Withdrawn.FirstOrDefault(taken => taken.Number == number) is { } withdrawn)
        {
            throw Refused($"The plan's owner took change {number} of {plan} back: {withdrawn.Why}");
        }

        if (state.Change is not { } change)
        {
            throw Refused($"No change to {plan} waits.");
        }

        return change.Number == number ? change : throw Refused($"The change to {plan} that waits is change {change.Number}, not {number}.");
    }

    private static SalonSetupException Refused(string why) => new(SetupError.NothingToActOn, why);
}
