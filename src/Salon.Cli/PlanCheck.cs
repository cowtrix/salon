using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Cli;

/// <summary>Makes the <c>salon plan</c> commands over what the program registered.</summary>
public sealed class PlanCheckFactory(
    ISourceControl sourceControl, TaskArchiveFactory archives, PlanBranchesFactory branches,
    PlanActivityReading activity, PlanAddressing addressing, PlanApprovals approvals, PlanBudgets budgets, PlanChanges changes,
    PlanDeclines declines, PlanLandings landings, PlanMarksDone marks, PlanTasks planTasks, OutsideMet outside, LandedWork landedWork, ForkHoldsFactory forks)
{
    public PlanCheck For(string folder, TextWriter output) =>
        new(folder, output, sourceControl, archives, branches, activity, addressing, approvals, budgets, changes, declines, landings, marks, planTasks, outside, landedWork, forks);
}

/// <summary>The <c>salon plan</c> commands, and the send-back of a task that was merged into its plan's branch.</summary>
public sealed class PlanCheck
{
    private readonly string folder;
    private readonly TextWriter output;
    private readonly ISourceControl sourceControl;
    private readonly TaskArchiveFactory archives;
    private readonly PlanBranchesFactory branches;
    private readonly PlanActivityReading activity;
    private readonly PlanAddressing addressing;
    private readonly PlanApprovals approvals;
    private readonly PlanBudgets budgets;
    private readonly PlanChanges changes;
    private readonly PlanDeclines declines;
    private readonly PlanLandings landings;
    private readonly PlanMarksDone marks;
    private readonly PlanTasks planTasks;
    private readonly OutsideMet outside;
    private readonly LandedWork landedWork;
    private readonly ForkHoldsFactory forks;

    /// <param name="folder">A folder in the repository. <see cref="Run"/> takes its root.</param>
    /// <param name="output">Where what a command says is written.</param>
    internal PlanCheck(
        string folder, TextWriter output, ISourceControl sourceControl, TaskArchiveFactory archives,
        PlanBranchesFactory branches, PlanActivityReading activity, PlanAddressing addressing, PlanApprovals approvals, PlanBudgets budgets,
        PlanChanges changes, PlanDeclines declines, PlanLandings landings, PlanMarksDone marks, PlanTasks planTasks, OutsideMet outside, LandedWork landedWork,
        ForkHoldsFactory forks)
    {
        this.forks = forks;
        this.landedWork = landedWork;
        this.folder = folder;
        this.output = output;
        this.sourceControl = sourceControl;
        this.archives = archives;
        this.branches = branches;
        this.activity = activity;
        this.addressing = addressing;
        this.approvals = approvals;
        this.budgets = budgets;
        this.changes = changes;
        this.declines = declines;
        this.landings = landings;
        this.marks = marks;
        this.planTasks = planTasks;
        this.outside = outside;
    }

    /// <summary><c>salon plan check</c>: reads every addressed plan of a repository and says what it is refused for.</summary>
    public int Run()
    {
        var opened = new Lazy<IRepository>(() => PlanLandings.Open(folder, sourceControl));
        var current = CurrentPlans.Read(folder, () => opened.Value);
        var plans = current.Documents;
        WriteUnread(current);
        var together = Plans.CheckTogether(plans, drafted: DraftedPlans.Read(opened.Value, folder));
        var unaddressed = PlanAddressing.Unaddressed(opened.Value)
            .Select(path => new PlanProblem(PlanProblemCode.NoAddress, default, null, 0,
                $"{path} has no address in its file name. Give it one: salon plan address {path}"));
        var problems = plans.SelectMany(Plans.Binding).Concat(together.Problems).Concat(unaddressed).ToList();
        foreach (var problem in problems)
        {
            output.WriteLine(problem.Code == PlanProblemCode.NoAddress ? problem.Message : $"{problem.Plan}: {problem.Message}");
        }

        foreach (var note in together.Notes)
        {
            output.WriteLine(note);
        }

        var tasks = new Lazy<TaskArchive>(() => archives.For(opened.Value.MainRootFolder));
        var behind = current.Plans
            .SelectMany(plan => AnsweredOpen.Refusals(plan.Document.Address, plan.Text, () => tasks.Value))
            .ToList();
        foreach (var refusal in behind)
        {
            output.WriteLine(refusal);
        }

        var unapproved = plans.Where(plan => !plan.Finished && !plan.Declined && !Approved(plan.Address)).ToList();
        foreach (var plan in unapproved.Where(plan => plan.Territory is null))
        {
            output.WriteLine($"{plan.Address} names no territory, and cannot be approved until its document has a line for it: Territory: src/**, tests/**");
        }

        if (unapproved.Count > 0)
        {
            var pricing = PlanPricing.Read(folder, sourceControl);
            foreach (var plan in unapproved)
            {
                output.WriteLine($"{plan.Address}, budget worked out from its steps:");
                foreach (var line in pricing.Of(plan).Account())
                {
                    output.WriteLine($"  {line}");
                }
            }
        }

        foreach (var edges in together.Edges)
        {
            output.WriteLine($"{edges.One} and {edges.Other}: {edges.Count} of their steps come after one another's.");
        }

        var refused = problems.Count + behind.Count;
        output.WriteLine(refused == 0
            ? $"{plans.Count} {(plans.Count == 1 ? "plan" : "plans")} read, nothing refused."
            : $"{plans.Count} {(plans.Count == 1 ? "plan" : "plans")} read, {refused} refused.");
        return refused == 0 ? Program.Ok : Program.Invalid;
    }

    private bool Approved(Address plan)
    {
        try
        {
            return new PlanLog(folder, plan).State().Approved;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return true;
        }
    }

    private void WriteUnread(CurrentPlansRead current)
    {
        foreach (var unread in current.Unread)
        {
            var instead = current.Plans.Any(p => p.Document.Address == unread.Plan) ? ", and is read as the checkout has it instead" : "";
            output.WriteLine($"{unread.Plan} could not be read as its branch has it{instead}: {unread.Why}");
        }
    }

    /// <summary><c>salon plan address</c>: gives a plan's document the next plan address and renames it.</summary>
    public int GiveAddress(string file)
    {
        var given = addressing.Give(folder, file);
        if (given is not { Plan: { } plan, Document: { } document })
        {
            foreach (var refusal in given.Refusals)
            {
                output.WriteLine(refusal);
            }

            return Program.Invalid;
        }

        output.WriteLine($"{plan} given to {document}.");
        if (given.CatalogueUncommitted is { } uncommitted)
        {
            output.WriteLine(uncommitted);
        }
        return Program.Ok;
    }

    /// <summary><c>salon plan finish</c>: moves finished plans' documents into <c>done/</c> and commits the move.</summary>
    public int Finish(IReadOnlyList<string> addresses)
    {
        var plans = addresses.Select(Addresses.Parse).ToList();
        if (plans.Count == 0 || plans.Any(plan => plan is not { Kind: Addresses.Plan }))
        {
            output.WriteLine("A plan is finished by its address: salon plan finish SAL-PL-1 [SAL-PL-2...]");
            return Program.Invalid;
        }

        var finished = PlanFinishing.Finish(folder, [.. plans.Select(plan => plan!.Value)], sourceControl, landedWork);
        if (finished.Commit is not { } commit)
        {
            foreach (var refusal in finished.Refusals)
            {
                output.WriteLine(refusal);
            }

            return Program.Invalid;
        }

        foreach (var document in finished.Documents)
        {
            output.WriteLine($"Moved to {document}.");
        }

        output.WriteLine($"Committed at {Short(commit)}.");
        return Program.Ok;
    }

    /// <summary><c>salon plan approve</c>: the person approves a plan as its document is committed, territory and all.</summary>
    public int Approve(string address, IReadOnlyList<string> flags)
    {
        var given = new Dictionary<string, string>();
        for (var i = 0; i + 1 < flags.Count; i += 2)
        {
            given.TryAdd(flags[i], flags[i + 1]);
        }

        if (given.ContainsKey("--territory"))
        {
            output.WriteLine("A plan's territory is written in its document, not given here: a line `Territory: src/**, tests/**`, committed with the plan.");
            return Program.Invalid;
        }

        long? budget = null;
        if (given.TryGetValue("--budget", out var tokens) && long.TryParse(tokens, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var asked))
        {
            budget = asked;
        }

        if (Addresses.Parse(address) is not { Kind: Addresses.Plan } plan || flags.Count != given.Count * 2 || given.Count != (budget is null ? 0 : 1))
        {
            output.WriteLine("A plan is approved by its address, with a budget in weighted tokens where one is to be used in place of its document's or the one worked out from its steps: salon plan approve SAL-PL-1 [--budget 2000000]");
            return Program.Invalid;
        }

        var written = approvals.AsWritten(folder, plan, budget);
        var approved = written.Approved;
        var steps = approved.Steps.Count(s => !s.Dropped && !s.Choice);
        output.WriteLine($"{approved.Plan} approved: {steps} {(steps == 1 ? "step" : "steps")}, {approved.Budget} weighted tokens, on branch {approved.Branch} from {approved.Into}.");
        output.WriteLine($"Its tasks may write: {string.Join(", ", approved.Territory)}");
        foreach (var line in written.BudgetAccount())
        {
            output.WriteLine(line);
        }

        var repository = PlanLandings.Open(folder, sourceControl);
        var current = CurrentPlans.Read(repository.MainRootFolder, () => repository);
        WriteUnread(current);

        return Program.Ok;
    }

    /// <summary><c>salon plan done</c>: the person marks a human step or part done.</summary>
    public int Done(string address, string note)
    {
        if (Addresses.ParseStep(address) is not { } step)
        {
            output.WriteLine("A step is marked done by its address: salon plan done SAL-PL-1c");
            return Program.Invalid;
        }

        try
        {
            var repository = PlanLandings.Open(folder, sourceControl);
            var marked = marks.Mark(repository, step.Plan, step.Letter, PlanMarksDone.ByCommand, note, out var notFinished);
            output.WriteLine($"{step.Plan}{step.Letter} is marked done, and ticked on {marked.Branch} at {Short(marked.Commit)}.");
            Say(notFinished);
            return Program.Ok;
        }
        catch (SalonSetupException e)
        {
            output.WriteLine(e.Message);
            return Program.Invalid;
        }
    }

    /// <summary><c>salon plan fail</c>: the person records that a human step or part they tried did not work.</summary>
    public int Fail(string address, string note)
    {
        if (Addresses.ParseStep(address) is not { } step)
        {
            output.WriteLine("A step is failed by its address: salon plan fail SAL-PL-1c --note <text>");
            return Program.Invalid;
        }

        if (string.IsNullOrWhiteSpace(note))
        {
            output.WriteLine($"A failed step needs a note that says what did not work: salon plan fail {step.Plan}{step.Letter} --note <text>");
            return Program.Invalid;
        }

        try
        {
            var repository = PlanLandings.Open(folder, sourceControl);
            marks.Fail(repository, step.Plan, step.Letter, PlanMarksDone.ByCommand, note);
            output.WriteLine($"{step.Plan}{step.Letter} is recorded as failed, and is still not done.");
            return Program.Ok;
        }
        catch (SalonSetupException e)
        {
            output.WriteLine(e.Message);
            return Program.Invalid;
        }
    }

    /// <summary><c>salon plan drop</c>: the person gives up on a human step or part that failed.</summary>
    public int Drop(string address, string note)
    {
        if (Addresses.ParseStep(address) is not { } step)
        {
            output.WriteLine("A step is dropped by its address: salon plan drop SAL-PL-1c --note <text>");
            return Program.Invalid;
        }

        if (string.IsNullOrWhiteSpace(note))
        {
            output.WriteLine($"A dropped step needs a note that says why it is given up: salon plan drop {step.Plan}{step.Letter} --note <text>");
            return Program.Invalid;
        }

        try
        {
            var repository = PlanLandings.Open(folder, sourceControl);
            var dropped = marks.Drop(repository, step.Plan, step.Letter, PlanMarksDone.ByCommand, note, out var notFinished);
            output.WriteLine($"{step.Plan}{step.Letter} is dropped, and marked so on {dropped.Branch} at {Short(dropped.Commit)}.");
            Say(notFinished);
            return Program.Ok;
        }
        catch (SalonSetupException e)
        {
            output.WriteLine(e.Message);
            return Program.Invalid;
        }
    }

    /// <summary><c>salon plan show</c>: where an approved plan stands, and the landing that waits with what it holds.</summary>
    /// <param name="spending">What counts what the plan has used of its budget.</param>
    /// <param name="running">The build that runs the command; null for one of the source tree, of which nothing is said.</param>
    public int Show(string address, SpendingLimit spending, string? dataFolder, RunningBuild? running = null)
    {
        if (Addresses.Parse(address) is not { Kind: Addresses.Plan } plan)
        {
            output.WriteLine("A plan is shown by its address: salon plan show SAL-PL-1");
            return Program.Invalid;
        }

        var repository = PlanLandings.Open(folder, sourceControl);
        var log = new PlanLog(repository.MainRootFolder, plan);
        var state = log.State();
        if (state is not { Approved: true, Branch: { } branch, Into: { } into })
        {
            output.WriteLine($"Plan {plan} is not approved.");
            return Program.Invalid;
        }

        var tip = repository.ResolveBranch(branch);
        var document = repository.ReadFileAt(tip, state.Document!) is { } text
            ? HumanSteps.Ticked(Plans.Read(plan, state.WithAdded(text)), state, PlanMarksDone.OnInto(repository, plan, state))
            : null;
        var steps = document?.Steps.Where(s => !s.Dropped && !s.Choice).ToList() ?? [];
        output.WriteLine(document is null
            ? $"{plan} on {branch}, landing in {into}: {state.Document} is not on {branch}."
            : $"{plan} on {branch}, landing in {into}: {steps.Count(s => s.Ticked || HumanSteps.GivenUp(document, s))} of {steps.Count} steps done.");
        if (document is { Problems.Count: > 0 })
        {
            output.WriteLine($"Errors in {plan} on {branch}:");
            foreach (var problem in document.Problems)
            {
                output.WriteLine($"  {problem.Message}");
            }
        }

        var spent = spending.Plan(plan, state);
        output.WriteLine($"Budget: {spent.Used} of {spent.Budget} weighted tokens used.{(state.DeskAdded > 0 ? $" The Desk added {state.DeskAdded} weighted tokens of that budget." : "")}");
        foreach (var landed in state.Landed)
        {
            output.WriteLine($"Landed at gate {landed.Gate}: {Short(landed.Commit)}.");
        }

        foreach (var why in state.NotTicked)
        {
            output.WriteLine($"  {why}");
        }

        var standing = document is not null && state.Declined is null ? HumanSteps.Standing(document, state) : [];
        var failing = standing.Where(failure => HumanSteps.MendOf(state, failure) is null).Select(failure => failure.Letter).ToHashSet();
        var mended = standing
            .Select(failure => (failure.Letter, Mend: HumanSteps.MendOf(state, failure)))
            .Where(one => one.Mend is not null)
            .ToDictionary(one => one.Letter, one => one.Mend!);
        var hasLanded = document is not null && state.Declined is null && HumanSteps.HasLanded(document, state);
        var from = repository.BranchExists(into) ? repository.ResolveBranch(into) : tip;
        var unread = false;
        bool Met(After after) => outside.Holds(repository, tip, after, ref unread) || outside.Holds(repository, from, after, ref unread);
        bool Waits(string letter) => !failing.Contains(letter) && HumanSteps.Refusal(document!, state, letter, Met) is null;
        // A mended step waits on the person before the plan has landed too, and so does a trial of what a gate has landed.
        var left = hasLanded ? HumanSteps.Unticked(document!, state).Where(step => !failing.Contains(step.Letter)).ToList()
            : document?.Steps.Where(step => mended.ContainsKey(step.Letter)
                || (HumanSteps.Work(document, state, step.Letter).Count > 0 && Waits(step.Letter))).ToList() ?? [];
        var builds = running is null ? null : new BuildWork(landedWork, running);
        void SayFailures(string letter)
        {
            foreach (var failure in state.Failures.Where(failure => failure.Letter == letter))
            {
                output.WriteLine($"    {failure.Said()}");
            }
        }

        if (left.Count > 0)
        {
            output.WriteLine(hasLanded ? "The plan has landed, and is not finished: these wait on you."
                : left.All(step => mended.ContainsKey(step.Letter)) ? "These are mended, and wait on you."
                : "These wait on you.");
            foreach (var step in left)
            {
                output.WriteLine($"  {plan}{step.Letter} {step.Title}");
                if (mended.TryGetValue(step.Letter, out var mend))
                {
                    SayFailures(step.Letter);
                    output.WriteLine($"    Mended by task {mend.Task}, commit {Short(mend.Commit)}. Try it again.");
                }

                // What is left of a landed plan may still wait on another step, and is then not yet to be tried.
                if (builds is not null && Waits(step.Letter) && builds.Of(repository, document!, state, step.Letter) is { } build)
                {
                    output.WriteLine($"    {build.Said}");
                }

                output.WriteLine($"  salon plan done {plan}{step.Letter}");
            }
        }

        if (failing.Count > 0)
        {
            output.WriteLine(hasLanded && left.Count == 0 ? "The plan has landed, and is not finished: these failed." : "These failed.");
            foreach (var step in document!.Steps.Where(step => failing.Contains(step.Letter)))
            {
                output.WriteLine($"  {plan}{step.Letter} {step.Title}");
                SayFailures(step.Letter);
                output.WriteLine($"  salon plan done {plan}{step.Letter}");
            }
        }

        // A step since marked done, dropped or taken back keeps what was said of it.
        if (state.Failures.Where(failure => !failing.Contains(failure.Letter) && !mended.ContainsKey(failure.Letter)).ToList() is { Count: > 0 } past)
        {
            output.WriteLine("Failed before.");
            foreach (var failure in past)
            {
                output.WriteLine($"  {plan}{failure.Letter} {failure.Said()}");
            }
        }

        var waiting = PlanEscalations.Waiting(archives.For(repository.MainRootFolder), state);
        foreach (var task in state.Tasks.Where(task => state.Declined is null && task is { Dropped: false, Discarded: false, Merged: null }))
        {
            output.WriteLine($"{Standing(waiting.FirstOrDefault(view => view.TaskId == task.TaskId))}: {(task.Address.Length > 0 ? task.Address : task.TaskId)}, for {(task.Steps.Count == 0 ? "a mend of the branch" : $"{(task.Steps.Count == 1 ? "step" : "steps")} {string.Join(", ", task.Steps)}")}.");
        }

        if (document is not null)
        {
            foreach (var step in landings.Asked(repository, state, document))
            {
                var choice = PlanLandings.AsAsked(repository, tip, step);
                var answered = state.AnswerTo(choice) is not null;
                output.WriteLine($"{(answered ? "Choice" : "Waits on you, the choice")} {plan}{choice.Step}: {choice.Text}");
                WriteChoice(plan, state, choice, open: !answered ||PlanSchedule.BegunAfter(state, document, choice.Step) is null);
            }
        }

        foreach (var after in state.Stranded.GroupBy(s => (s.After, s.Reason)))
        {
            var because = after.Key.Reason switch
            {
                StrandReason.LandedWithoutLetter => "landed without the step they wait on",
                StrandReason.DraftEnded => "was drafted by a task that ended without landing it",
                StrandReason.Declined => "was declined",
                var other => throw new ArgumentOutOfRangeException(nameof(state), other, null),
            };
            output.WriteLine($"{after.Key.After} {because}, so these steps cannot be met: {string.Join(", ", after.Select(s => s.Letter))}.");
        }

        if (state.Declined is { } declined)
        {
            output.WriteLine($"Declined{(declined.By.Length > 0 ? $" by {declined.By}" : "")}{(declined.Reason.Length > 0 ? $": {declined.Reason}" : ".")}");
            output.WriteLine($"  {branch} as it stood is tagged {declined.Tag}.");
            if (repository.FileExistsAt(tip, PlanSummary.PathOf(plan)))
            {
                output.WriteLine($"  Its summary: git show {branch}:{PlanSummary.PathOf(plan)}");
            }

            return Program.Ok;
        }

        if (state.Rejected is { } rejected)
        {
            output.WriteLine($"The landing at gate {rejected.Gate} was reverted{(rejected.By.Length > 0 ? $" by {rejected.By}" : "")}{(rejected.Reason.Length > 0 ? $": {rejected.Reason}" : ".")}");
            output.WriteLine($"  {branch} as it stood is tagged {rejected.Tag}, and was set back to {into}. The plan starts nothing until a change its owner proposes is approved, or it is declined.");
            output.WriteLine($"  salon plan decline {plan}");
        }

        if (state is { Change: null, TakenBack: { } taken })
        {
            output.WriteLine($"Change {taken.Number} was taken back by the plan's owner: {taken.Why}");
        }

        if (state.Change is { } change)
        {
            output.WriteLine($"Change {change.Number} waits on you: {change.Why}");
            foreach (var line in change.Difference)
            {
                output.WriteLine($"  {line}");
            }

            if (PlanChanges.Unapprovable(repository, plan, state) is { Count: > 0 } refused)
            {
                output.WriteLine("  It can no longer be approved as the plan now stands:");
                foreach (var why in refused)
                {
                    output.WriteLine($"    {why}");
                }
            }

            output.WriteLine($"  salon plan change {plan} approve {change.Number}");
            output.WriteLine($"  salon plan change {plan} decline {change.Number} [--reason <text>]");
        }

        if (state.Revising is { } revising)
        {
            output.WriteLine($"The landing at gate {revising.Gate} was sent back{(revising.By.Length > 0 ? $" by {revising.By}" : "")}: {revising.Note.ReplaceLineEndings(" ")}");
            output.WriteLine(state.Fixing is { } fixing
                ? $"  {fixing.Address} mends it. The gate is shown again once that is merged and the checks pass."
                : $"  The gate is shown again once a mend is merged: the plan's owner may start one, and so does salon task reviewed --mend {plan} --description <text>");
        }

        foreach (var note in state.SentBack)
        {
            output.WriteLine($"{(state.Tasks.LastOrDefault(task => task.TaskId == note.TaskId) is { Address.Length: > 0 } sent ? sent.Address : note.TaskId)} was sent back{(note.By.Length > 0 ? $" by {note.By}" : "")}: {note.Note.ReplaceLineEndings(" ")}");
        }

        if (state.SentBack.Count > 0)
        {
            output.WriteLine(state.Fixing is { } mends && state.SentBack.Any(note => note.Seq < mends.Started)
                ? $"  {mends.Address} mends the plan's branch."
                : $"  Its work stays merged. The plan's owner may start a mend, and so does salon task reviewed --mend {plan} --description <text>");
        }

        if (spent.Out)
        {
            output.WriteLine("The budget is used up: no step starts, and each task stops before its next agent step.");
            output.WriteLine($"  salon plan budget {plan} <weighted tokens to add>");
        }

        // A failed step is held back while the Desk's proposal to mend it, or its task, is under way.
        var repositoryKey = dataFolder is null ? null : new RepositoryList(dataFolder, sourceControl).Read()
            .FirstOrDefault(listed => string.Equals(Path.GetFullPath(listed.Path), Path.GetFullPath(repository.MainRootFolder), StringComparison.OrdinalIgnoreCase))?.Key;
        var held = dataFolder is null || repositoryKey is null || state.Failures.Count == 0 ? []
            : new ProposalWaits(dataFolder, repositoryKey, repository.MainRootFolder, new TaskStates(repository.MainRootFolder, archives), sourceControl, outside,
                forks.For(dataFolder, repositoryKey, repository.MainRootFolder)).Mends(plan, state.Into);
        foreach (var waits in Owner.Escalations(state, document, waiting, spent).Where(escalation => !Mend.Holds(held, escalation.Key)))
        {
            var passes = state.Passes.Where(pass => pass.Key == waits.Key).ToList();
            if (passes.Count == 0)
            {
                continue;
            }

            // A failed step's notes are listed above, so it is only named here.
            var said = Escalations.FailureKeyed(waits.Key) ? $"{plan}{Escalations.FailedLetter(waits.Key)} failed." : waits.Text;
            output.WriteLine($"{Escalations.With(state.Passes, waits.Key) switch { Escalations.User => "Waits on you", Escalations.Specialist => "With the Specialist", _ => "With the Desk" }}: {said}");
            foreach (var pass in passes)
            {
                output.WriteLine($"  {Escalations.Passing(pass)}");
            }
        }

        if (state.Conflict is { } conflict)
        {
            output.WriteLine($"{into} conflicts with {branch} in {string.Join(", ", conflict.Paths)}.");
        }

        var live = RunningChecks.Standing(state);
        if (live.RestartedUntold is { } restarted)
        {
            output.WriteLine(restarted.Said(into));
        }

        if (live.DroppedRun is { } dropped)
        {
            output.WriteLine(PlanChecksText.Dropped(dropped));
        }

        if (document is not null)
        {
            var view = PlanView.Of(document, live, "", Met, tip) with { Spent = spent };
            view = activity.Tell(repository, view, document,live, Met, tip, from, dataFolder, repositoryKey);
            if (view.Doing is { } doing)
            {
                static string Clock(DateTimeOffset time) => time.ToLocalTime().ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
                output.WriteLine($"{doing.Said(since => $"since {Clock(since)}", Clock)}{(doing.Tip is { } told ? $" ({told})" : "")}");
            }
        }

        foreach (var passed in state.PassedUnchanged.TakeLast(3))
        {
            output.WriteLine(passed.Said());
        }

        if (state.LatestRun is { } run)
        {
            WriteChecks(run, into);
        }

        if (state.Escalation is { } escalation)
        {
            output.WriteLine($"The check '{escalation.Check}' failed {(escalation.Rerun is null ? "" : "twice ")}on {branch} at {Short(escalation.Commit)}.");
            var of = state.TookInEscalation is not null ? BranchFailure.AfterTakingIn : state.LandingEscalation is not null ? BranchFailure.ForLanding : BranchFailure.AfterTask;
            WriteCarried(state.CarriedAt(of, escalation.Commit));
            if (state.Declined is null)
            {
                output.WriteLine($"  salon plan recheck {plan}");
            }
        }

        // On the way back to the gate there is no landing to say it beneath.
        if (state.AsksAgain is { } asksAgain)
        {
            output.WriteLine(asksAgain.Said(at => Format.Day(at)));
        }

        if (state.Landing is { } landing && landing.Commit == tip)
        {
            output.WriteLine($"A landing waits at gate {landing.Gate}: {document?.Find(landing.Gate)?.Text}");
            var carried = state.CarriedAt(BranchFailure.ForLanding, tip);
            // A check skipped or left out is neither passed nor carried, so neither is then said of all of them.
            var stands = carried switch
            {
                { NoneRan: true } when carried.Skipped.Count > 0 || state.LeftOutAt(tip).Count > 0 => "had no check run on it for the landing",
                { Skipped.Count: > 0 } => "passed the landing's checks that were run",
                { NoneRan: true } => "has the landing's checks carried to it",
                _ => "passed the landing's checks",
            };
            output.WriteLine($"  {branch} at {Short(tip)} {stands}. What it holds beyond {into}: {PlanLandings.DiffOf(log, landing.Gate)}");
            WriteCarried(carried);
            WriteLeftOut(state.LeftOutAt(tip));
            if (!branches.For(repository, resources: null, dataFolder: null).HoldsAllOf(tip, repository.ResolveBranch(into)))
            {
                output.WriteLine($"  {into} has moved since. Approving takes it in and runs the checks again before it lands.");
            }

            WriteQuotes(state.QuotesOf(landing));
            WriteChoices(plan, state, landing, open: state.Approving != landing);
            if (state.Approving == landing)
            {
                output.WriteLine("  It is approved, and not yet merged.");
                WriteRefusal(state, landing);
            }
            else
            {
                output.WriteLine($"  salon plan decide {plan} approve");
                output.WriteLine($"  salon plan decide {plan} revise --reason <text>");
                output.WriteLine($"  salon plan decide {plan} revert [--reason <text>]");
            }
        }
        else if (state.Approving is { } approving)
        {
            output.WriteLine($"The landing at gate {approving.Gate} is approved and not merged. The server lands it once {into} is taken in and the checks pass, or withdraws it.");
            WriteRefusal(state, approving);
            WriteCarried(state.CarriedAt(BranchFailure.ForLanding, approving.Commit));
            WriteLeftOut(state.LeftOutAt(approving.Commit));
            WriteQuotes(state.QuotesOf(approving));
            WriteChoices(plan, state, approving, open: false);
        }

        return Program.Ok;
    }

    /// <summary>Why the checkout refused the merge of the landing approved, and what clears it.</summary>
    private void WriteRefusal(PlanState state, PlanLanding landing)
    {
        if (state.Refusal is { } refusal && refusal.Gate == landing.Gate)
        {
            output.WriteLine($"  The checkout refused the merge: {refusal.Reason}");
            output.WriteLine($"  {refusal.Clears}");
        }
    }

    /// <summary>The checks of the plan's latest run, one a line, headed by why it ran.</summary>
    private void WriteChecks(PlanChecksRun run, string into)
    {
        var why = run.Why switch
        {
            BranchFailure.ForLanding => $"for the landing at gate {run.Gate}",
            BranchFailure.AfterTask => run.TaskId.Length > 0 ? $"after {run.TaskId} was merged" : "after a task was merged",
            _ => $"after {into} was taken in",
        };
        if (run.NoneRan)
        {
            var kinds = run.Checks.Select(check => check.State == PlanCheckState.Skipped ? "skipped" : "carried").Distinct();
            output.WriteLine($"No check was run {why}, at {Short(run.Commit)}; {string.Join(" or ", kinds)}:");
        }
        else
        {
            output.WriteLine($"Checks {(run.Rechecked ? "run again " : "")}{why}, at {Short(run.Commit)}:");
        }

        foreach (var check in run.Checks)
        {
            var time = check.DurationMs is { } ms ? $", {Took(ms)}" : "";
            var unheld = check.Advisory is AdvisedOutcome.Failed or AdvisedOutcome.TimedOut ? ", does not hold the gate" : "";
            var kept = check.KeptFromBefore ? ", kept from before the restart" : "";
            output.WriteLine($"  {check.Name}: {check.State switch
            {
                PlanCheckState.Passed => "passed",
                // A check stopped at its limit gave no exit code of its own.
                PlanCheckState.Failed when check.Advisory == AdvisedOutcome.TimedOut => "timed out",
                PlanCheckState.Failed => check.ExitCode is { } code ? $"failed, exit code {code}" : "failed",
                PlanCheckState.Carried => check.CarriedBy is { } by ? $"carried from {Short(by.From)}{(by.Task is { } source ? $" ({source}'s check step)" : "")}, {by.Changed} {(by.Changed == 1 ? "path" : "paths")} changed since" : "carried",
                PlanCheckState.Skipped => $"skipped: {CheckSkipped.Why}",
                PlanCheckState.Running => "running",
                PlanCheckState.Waiting => "waiting its turn",
                _ => "still to run",
            }}{time}{kept}{unheld}");
            if (check.State == PlanCheckState.Failed)
            {
                output.WriteLine("    Its output is on the plan's page.");
            }
        }

        WriteLeftOut(run.LeftOut);
    }

    private void WriteLeftOut(IReadOnlyList<string> leftOut)
    {
        if (leftOut.Count > 0)
        {
            output.WriteLine($"  Advisory, not run on this commit: {string.Join(", ", leftOut.Select(name => $"'{name}'"))}.");
        }
    }

    private static string Took(long milliseconds) =>
        milliseconds < 60_000
            ? $"{(milliseconds / 1000.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)}s"
            : $"{milliseconds / 60_000}m {milliseconds % 60_000 / 1000:00}s";

    /// <summary>What a gate quotes, each under the name of what it is quoted from.</summary>
    private void WriteQuotes(IReadOnlyList<GateQuote> quotes)
    {
        foreach (var quote in quotes)
        {
            output.WriteLine($"  {quote.Source}:{(quote.Found ? "" : " not found")}");
            if (quote.Text.Length > 0)
            {
                foreach (var line in quote.Text.Split('\n'))
                {
                    output.WriteLine(line.TrimEnd('\r') is { Length: > 0 } written ? $"    {written}" : "");
                }
            }

            if (quote.Left > 0)
            {
                output.WriteLine($"    (cut here: {quote.Left} more characters are not shown)");
            }
        }
    }

    /// <summary>The choices a gate asks, each with its address and its answer.</summary>
    /// <param name="open">The answers may still be given and changed.</param>
    private void WriteChoices(Address plan, PlanState state, PlanLanding landing, bool open)
    {
        foreach (var finding in state.FindingsOf(landing))
        {
            output.WriteLine($"  The owner found: {finding}");
        }

        foreach (var choice in state.ChoicesOf(landing))
        {
            output.WriteLine($"  Choice {plan}{choice.Step}: {choice.Text}");
            WriteChoice(plan, state, choice, open);
            if (state.Added.SelectMany(added => added.Choices).FirstOrDefault(added => added.Letter == choice.Step) is { Waits.Count: > 0 } held)
            {
                output.WriteLine($"    Holds: {string.Join(", ", held.Waits.Select(letter => $"{plan}{letter}"))}");
            }
        }
    }

    /// <summary>What stands under a choice's line: its options, its answer, and how it is given where it may be.</summary>
    private void WriteChoice(Address plan, PlanState state, GateChoice choice, bool open)
    {
        foreach (var option in choice.Options)
        {
            output.WriteLine($"    {option.Letter}) {(option.Recommended ? "(recommended) " : "")}{option.Label} | {option.LeadsTo} | {option.CostToUndo}");
        }

        foreach (var tick in choice.Ticks)
        {
            output.WriteLine($"    {tick.Letter}) {tick.Name}: {(tick.Line.Length > 0 ? tick.Line : "not found")}");
            if (tick.LastOpen)
            {
                output.WriteLine($"       This is the last open step of `{tick.Path}`, which has no address. Salon leaves the file where it is.");
            }
        }

        if (choice.Why.Length > 0)
        {
            output.WriteLine($"    Why: {choice.Why}");
        }

        output.WriteLine($"    Answer: {state.AnswerTo(choice)?.Said() ?? "none yet"}");
        if (open)
        {
            output.WriteLine($"    salon plan answer {plan}{choice.Step} {(choice.Does.Count > 0 ? "<letters or none>" : "<letter or words>")}");
        }
    }

    /// <summary><c>salon plan answer &lt;choice address&gt; &lt;letter or words&gt;</c>: the person answers a choice that is asked.</summary>
    public int Answer(string address, IReadOnlyList<string> said)
    {
        if (Addresses.ParseStep(address) is not { } choice)
        {
            output.WriteLine("A choice is answered by its address: salon plan answer SAL-PL-1c b");
            return Program.Invalid;
        }

        var repository = PlanLandings.Open(folder, sourceControl);
        var answer = landings.Answer(repository, choice.Plan, choice.Letter, said);
        output.WriteLine($"{address} is answered: {answer.Said()}");
        return Program.Ok;
    }

    /// <summary>How a task of a plan that is not over stands. One whose log cannot be read is taken to be under way.</summary>
    private static string Standing(TaskView? task) => task is { GivenUp: false }
        ? task.Outcome switch
        {
            TaskOutcome.Escalated => "Escalated",
            TaskOutcome.BudgetExceeded => task.BudgetStop is { Step: true } ? "Over twice the step's estimate" : "Over budget",
            TaskOutcome.ProviderLimit => "Provider limit",
            TaskOutcome.Paused => "Paused",
            _ => task.Stalled ? "Stalled" : "Under way",
        }
        : "Under way";

    private void WriteCarried(CarriedRun? carried)
    {
        if (carried is not null)
        {
            output.WriteLine($"  {carried.Said()}");
        }
    }

    /// <summary><c>salon plan recheck</c>: the person has the failed checks of a plan run again, on the commit they failed at.</summary>
    public async Task<int> RecheckAsync(string address, bool all, IResourceQueue? resources, string? dataFolder)
    {
        if (Addresses.Parse(address) is not { Kind: Addresses.Plan } plan)
        {
            output.WriteLine("A plan's failed checks are run again by its address: salon plan recheck SAL-PL-1");
            return Program.Invalid;
        }

        var repository = PlanLandings.Open(folder, sourceControl);
        var checking = branches.For(repository, resources, dataFolder);
        var planLog = new PlanLog(repository.MainRootFolder, plan);
        using var recheck = all ? checking.BeginRecheckAll(planLog) : checking.BeginRecheck(planLog);
        foreach (var failed in recheck.Failed)
        {
            var of = all ? $"every check{(failed.Of == BranchFailure.ForLanding ? " of the landing" : "")}: " : "";
            output.WriteLine($"{plan}: running {of}{string.Join(", ", failed.Checks)} on {Short(failed.Commit)}.");
        }

        var log = new PlanLog(repository.MainRootFolder, plan);
        var before = log.State().LastSeq;
        var recorded = await recheck.RunAsync();
        foreach (var passed in log.State().PassedUnchanged.Where(passed => passed.Seq > before))
        {
            output.WriteLine(passed.Said());
        }

        foreach (var ran in recorded)
        {
            output.WriteLine(ran.Failed is { } check
                ? $"The check '{check}' failed {(ran.Rerun is { } twice ? $"twice at {Short(ran.Commit)}; the second run ran {twice.Again()}.\nThe first run:\n{twice.First}\nThe second run:\n{twice.Second}" : $"at {Short(ran.Commit)}.\n{ran.Output}")}"
                : $"The checks passed at {Short(ran.Commit)}.{(ran.Gate is { } gate ? $" A landing waits at gate {gate}." : "")}");
        }

        if (recheck.Paused)
        {
            output.WriteLine($"Plan {plan} is paused, so what had not run was not run. A resume does not run it: run this again then.");
        }
        else if (recorded.Count < recheck.Failed.Count)
        {
            output.WriteLine("Not every run was recorded: it was aborted, or what it was for no longer stands.");
        }

        return recorded.Any(ran => ran.Failed is not null) ? Program.Escalated : Program.Ok;
    }

    /// <summary><c>salon plan budget</c>: the person adds to an approved plan's budget, and is told which of its tasks stopped for it.</summary>
    public int Budget(string address, string tokens, SpendingLimit spending)
    {
        if (Addresses.Parse(address) is not { Kind: Addresses.Plan } plan
            || !long.TryParse(tokens, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var more) || more <= 0)
        {
            output.WriteLine("A plan's budget is added to by its address, in weighted tokens, more than none: salon plan budget SAL-PL-1 500000");
            return Program.Invalid;
        }

        var repository = PlanLandings.Open(folder, sourceControl);
        var state = budgets.Raise(repository, plan, more);
        PlanSpent spent;
        try
        {
            spent = spending.Plan(plan, state);
        }
        catch (SalonSetupException e)
        {
            // The tokens are recorded already, and must not be added twice.
            output.WriteLine($"{plan}: {more} weighted tokens added. What the plan has used could not be counted: {e.Message}");
            return Program.Ok;
        }

        output.WriteLine($"{plan}: {more} weighted tokens added. Budget: {spent.Used} of {spent.Budget} weighted tokens used.");
        if (spent.Out)
        {
            output.WriteLine("The budget is still used up.");
            return Program.Ok;
        }

        foreach (var task in budgets.Stopped(repository, state))
        {
            output.WriteLine($"  salon resume {task}");
        }

        return Program.Ok;
    }

    /// <summary><c>salon plan decide &lt;address&gt; approve</c>: the person approves the landing that waits.</summary>
    /// <param name="spending">What counts what the plan has used, for the summary its last landing carries.</param>
    public int Decide(string address, SpendingLimit spending, string? dataFolder)
    {
        if (Addresses.Parse(address) is not { Kind: Addresses.Plan } plan)
        {
            output.WriteLine("A landing is approved by its plan's address: salon plan decide SAL-PL-1 approve");
            return Program.Invalid;
        }

        var repository = PlanLandings.Open(folder, sourceControl);
        // This process ends before a merge that waits, so its place is to name the server's.
        var landed = landings.Approve(repository, plan, spending, dataFolder, dataFolder is null ? null : ServerLock.Serving(dataFolder));
        var state = new PlanLog(repository.MainRootFolder, plan).State();
        if (landed.Commit is { } commit)
        {
            output.WriteLine($"{plan} landed at gate {state.Landed[^1].Gate}: {state.Into} is at {Short(commit)}.");
            Say(landed.NotTicked);
            if (repository.FileExistsAt(commit, PlanSummary.PathOf(plan)))
            {
                output.WriteLine($"That was its last gate. Its summary: {PlanSummary.PathOf(plan)}");
            }

            Say(landed.NotFinished);
            Say(landed.LibraryBranchesLeft);

            return Program.Ok;
        }

        if (landed.Held is { } held)
        {
            output.WriteLine($"Approved, and not merged. {held}");
            output.WriteLine($"Approve again once that is mended: salon plan decide {plan} approve");
            return Program.SetupFailed;
        }

        var turn = landed.Queued ? $"It waits its turn in the merge queue of {state.Into}. " : "";
        output.WriteLine($"Approved, and not merged yet. {turn}Where {state.Into} has moved since the gate was shown, the server takes it in and runs the checks, and lands the plan if they pass.");
        return Program.Ok;
    }

    /// <summary><c>salon plan decide &lt;address&gt; revise --reason &lt;text&gt;</c>: the person sends the landing that waits back with a note.</summary>
    public int Revise(string address, string note, DraftActs.Send? draft = null)
    {
        if (Addresses.Parse(address) is not { Kind: Addresses.Plan } plan)
        {
            output.WriteLine("A landing is sent back by its plan's address: salon plan decide SAL-PL-1 revise --reason \"what is to change\"");
            return Program.Invalid;
        }

        var revised = landings.Revise(PlanLandings.Open(folder, sourceControl), plan, note, draft);
        output.WriteLine($"{plan}: the landing at gate {revised.Gate} is sent back. The plan's owner is given the note, and the gate is shown again once a mend is merged.");
        return Program.Ok;
    }

    /// <summary>
    /// <c>salon decide &lt;task&gt; revise --reason &lt;text&gt;</c> for a task merged into its plan's branch: the note is
    /// recorded for the plan's owner. Null where the task is not such a one, and the command is the task's own.
    /// </summary>
    public int? SendBack(string taskId, string note)
    {
        var repository = PlanLandings.Open(folder, sourceControl);
        if (planTasks.SendBack(repository, taskId, note) is not { } sent)
        {
            return null;
        }

        output.WriteLine($"{taskId} is sent back. Its work stays merged into {sent.Plan.Branch}, and the owner of {sent.Plan} is given the note and may start a mend. Nothing of the plan waits on it.");
        return Program.Ok;
    }

    /// <summary><c>salon plan decide &lt;address&gt; revert</c>: the person reverts the landing that waits, which discards the stretch.</summary>
    public int Revert(string address, string? reason)
    {
        if (Addresses.Parse(address) is not { Kind: Addresses.Plan } plan)
        {
            output.WriteLine("A landing is reverted by its plan's address: salon plan decide SAL-PL-1 revert --reason \"why\"");
            return Program.Invalid;
        }

        var repository = PlanLandings.Open(folder, sourceControl);
        var rejected = landings.Reject(repository, plan, reason);
        var state = new PlanLog(repository.MainRootFolder, plan).State();
        output.WriteLine($"{plan}: the landing at gate {rejected.Gate} is reverted. {state.Branch} as it stood is tagged {rejected.Tag}, and is set back to {state.Into}.");
        output.WriteLine($"The plan starts nothing until a change its owner proposes is approved, or it is declined: salon plan decline {plan}");
        return Program.Ok;
    }

    /// <summary><c>salon plan change &lt;address&gt; approve|decline &lt;number&gt;</c>: the person decides the change to a plan that waits.</summary>
    public int Change(string address, bool approve, string number, string? reason)
    {
        if (Addresses.Parse(address) is not { Kind: Addresses.Plan } plan
            || !int.TryParse(number, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var change))
        {
            output.WriteLine("A change is decided by its plan's address and its number: salon plan change SAL-PL-1 approve 1");
            return Program.Invalid;
        }

        var repository = PlanLandings.Open(folder, sourceControl);
        if (!approve)
        {
            changes.Reject(repository, plan, change, reason);
            output.WriteLine($"{plan}: change {change} is declined. The plan stays as it was approved.");
            return Program.Ok;
        }

        var approved = changes.Approve(repository, plan, change, out var notFinished);
        output.WriteLine($"{plan}: change {change} is approved, and written into the plan's document on {plan.Branch} at {Short(approved.Commit)}.");
        Say(notFinished);
        return Program.Ok;
    }

    private void Say(IReadOnlyList<string> lines)
    {
        foreach (var line in lines)
        {
            output.WriteLine(line);
        }
    }

    /// <summary>What says how to go on, after the warning of a decline that would stop something.</summary>
    internal const string ToGoOn = "To go on, give the same command with --yes added.";

    /// <summary>The line of that warning for one task: what would be stopped, and how long it has run.</summary>
    internal static string WouldStop(string taskId, TaskToStop running, DateTimeOffset now)
    {
        var task = running.Address ?? taskId;
        if (running is { Step: { } step, StepStarted: { } started })
        {
            return $"  {task}: its step {step}, which started {PlanDoing.Ran(now - started)} ago";
        }

        var driven = running.Owner.StartedAt is { } since ? $"; the process that drives it started {PlanDoing.Ran(now - since)} ago" : "";
        return $"  {task}: no step is under way{driven}";
    }

    /// <summary>
    /// Where declining the plan would stop a task that runs, says which, and answers true. Records nothing.
    /// </summary>
    public bool WarnsBeforeDecline(string address, DateTimeOffset now)
    {
        if (Addresses.Parse(address) is not { Kind: Addresses.Plan } plan)
        {
            return false;
        }

        var repository = PlanLandings.Open(folder, sourceControl);
        var archive = archives.For(repository.MainRootFolder);
        List<string> running = [];
        foreach (var named in PlanDeclines.WouldEnd(repository, plan))
        {
            var taskId = Addresses.Parse(named) is { } task ? archive.TaskIdOf(task) ?? named : named;
            if (Driver.RunningIn(Path.Combine(Driver.TasksDirectory(repository.MainRootFolder), taskId)) is { } found)
            {
                running.Add(WouldStop(taskId, found, now));
            }
        }

        if (running.Count == 0)
        {
            return false;
        }

        output.WriteLine(PlanDeclines.IsDeclined(repository, plan)
            ? $"{plan} is declined already, and nothing was stopped. Declining it again would stop:"
            : $"{plan} is not declined, and nothing was stopped. Declining it would stop:");
        running.ForEach(output.WriteLine);
        output.WriteLine(ToGoOn);
        return true;
    }

    /// <summary>
    /// <c>salon plan decline</c>: the person ends an approved plan, or declines one not approved by moving its document to <c>declined/</c>. Each task of it still under way is ended by
    /// <paramref name="end"/>, which answers whether it was.
    /// </summary>
    public async Task<int> DeclineAsync(string address, string? reason, Func<string, string, Task<bool>> end, SpendingLimit spending)
    {
        if (Addresses.Parse(address) is not { Kind: Addresses.Plan } plan)
        {
            output.WriteLine("A plan is declined by its address: salon plan decline SAL-PL-1 --reason \"why\"");
            return Program.Invalid;
        }

        var repository = PlanLandings.Open(folder, sourceControl);
        var ended = await declines.DeclineAndEndAsync(repository, plan, reason, end, spending, declined =>
        {
            output.WriteLine(declined.Tag is null
                ? $"{plan} declined. Its document is moved to {PlanFiles.PathsOf(repository.MainRootFolder, plan).FirstOrDefault(PlanFiles.IsDeclined) ?? PlanFiles.DeclinedFolder + "/"}."
                : $"{plan} declined. Its branch as it stood is tagged {declined.Tag}.");
            foreach (var (other, steps) in declined.Stranded)
            {
                output.WriteLine($"{other}: {(steps.Count == 1 ? "step" : "steps")} {string.Join(", ", steps)} can no longer be met.");
            }
        });

        if (ended.MovedCommit is not null)
        {
            output.WriteLine($"The move is committed at {Short(ended.MovedCommit)}.");
        }

        var endedCount = ended.Declined.Tasks.Count - (ended.Left?.Count ?? 0);
        if (endedCount > 0)
        {
            output.WriteLine($"{endedCount} {(endedCount == 1 ? "task" : "tasks")} ended.");
        }
        else if (ended.Declined.Tasks.Count > 0)
        {
            output.WriteLine("No task ended.");
        }

        if (ended.Left is { Count: > 0 } left)
        {
            output.WriteLine($"Not ended: {string.Join(", ", left)}. Decline again to end {(left.Count == 1 ? "it" : "them")}: salon plan decline {plan} --yes");
            return Program.SetupFailed;
        }

        if (ended.SummaryCommit is not null)
        {
            output.WriteLine($"Its summary is committed on {plan.Branch}: {PlanSummary.PathOf(plan)}");
        }
        else if (ended.SummaryInFolder)
        {
            output.WriteLine($"Its summary is in {PlanRuns.FolderOf(plan)}, and is not committed: {plan.Branch} is checked out.");
        }

        return Program.Ok;
    }

    private static string Short(string commit) => commit[..Math.Min(12, commit.Length)];
}
