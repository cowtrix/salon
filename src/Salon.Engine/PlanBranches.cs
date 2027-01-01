using System.Diagnostics;
using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A pause ended a run of checks of a plan's branch before a check of it began.</summary>
internal sealed class ChecksPausedException() : Exception("A pause ended a run of checks of a plan's branch.");

/// <summary>Runs one of a repository's checks in a folder, in its turn where it takes turns, with its claim on the machine where it has one.</summary>
internal static class CheckRuns
{
    /// <summary>The step name under which a check of a plan's branch, for a landing, a taking in or a task's merge, asks the queue.</summary>
    public const string BranchCheckStep = "branch check";

    /// <param name="repositoryRoot">The repository whose runs of the check its estimate is taken from.</param>
    /// <param name="repository">Gives the repository, for the plan check's running plans and drafted addresses; null where there is none, and every plan is then read from the folder.</param>
    /// <param name="head"><see cref="ResourceRequest.Head"/>.</param>
    /// <param name="queued">Called once if the claim has to be waited for, with the claim.</param>
    /// <param name="granted">Called once the claim is held, waited for or not, with the claim and how the wait for it was spent.</param>
    /// <param name="writes">The plans the task writes, which <see cref="Plans.CheckName"/> holds alone; the first leads.</param>
    /// <param name="rewritten">Those plans as they stood before, where the task rewrites them.</param>
    /// <param name="selected">A command line that runs some of the check's tests, run in its place and not measured as a run of it.</param>
    /// <param name="asked">The address of the task that writes the plan and what it asked, which the plan's document is held to.</param>
    /// <param name="turn">Taken before the claim where the check takes turns, and left to the caller to let go, so that a rerun keeps it.</param>
    /// <param name="starting">Called once the waits are over, as the command is about to run.</param>
    /// <param name="waiting">Cancels the wait for the turn or for the claim, and nothing after them: a command runs under <paramref name="cancellationToken"/>, which the waits take too where this is left out.</param>
    public static async Task<(int ExitCode, string Output, CommandUsage? Usage)> RunAsync(
        SalonConfig config,
        string name,
        string folder,
        string repositoryRoot,
        Func<IRepository?> repository,
        ICommandRunner commands,
        IResourceQueue? resources,
        TimeSpan? checkTimeout,
        CheckTiming? timing,
        string taskId,
        string stepId,
        Func<bool> head,
        Action<QueuePlace, IReadOnlyDictionary<string, int>>? queued,
        Action<IReadOnlyDictionary<string, int>, WaitShares?>? granted,
        CancellationToken cancellationToken,
        IReadOnlyList<Address>? writes = null,
        IReadOnlyList<RewrittenPlan>? rewritten = null,
        string? selected = null,
        (Address Task, IReadOnlyList<QuestionThread> Threads)? asked = null,
        CheckTurn? turn = null,
        Func<TaskArchive>? tasks = null,
        Action? starting = null,
        CancellationToken? waiting = null)
    {
        if (name == Plans.CheckName)
        {
            var listed = asked is var (task, threads) && writes is [var plan, ..] && PlanFiles.PathsOf(folder, plan) is [var path, ..]
                ? new AskedOfPlan(File.ReadAllText(Path.Combine(folder, path)), task, threads)
                : null;
            var opened = repository();
            // A running plan's document is its branch's, which reaches a task's worktree only once a gate lands.
            var current = writes is { Count: > 0 } && opened is not null ? CurrentPlans.Read(folder, repositoryRoot, () => opened, writes) : null;
            // What an earlier task asked is in its log alone, which the documents do not show.
            var answered = tasks is null ? [] : (writes ?? []).SelectMany(plan => PlanFiles.PathsOf(folder, plan).SelectMany(path => AnsweredOpen.Refusals(
                plan, File.ReadAllText(Path.Combine(folder, path)), tasks, listed is not null && plan == writes![0] ? listed.Task : null))).ToList();
            // Approval is recorded under the repository's root, which a worktree is not.
            var (passed, output) = Plans.Report(
                current?.Documents ?? CurrentPlans.Marked(repositoryRoot, PlanFiles.Read(folder)), writes, rewritten, listed,
                DraftedPlans.Read(repositoryRoot, () => opened is null ? null : DraftedPlans.SharedFolderOf(opened), folder), answered);
            var unread = current?.Unread.Select(one => current.Plans.Any(plan => plan.Document.Address == one.Plan)
                ? $"{one.Plan} cannot be read as its branch has it, and is read as the worktree has it: {one.Why}"
                : $"{one.Plan} cannot be read as its branch has it, and is not read: {one.Why}") ?? [];
            return (passed ? 0 : 1, string.Join('\n', [.. unread, output]), null);
        }

        // Before the claim is estimated and asked for: a run that waits its turn has no place in the resource queue.
        if (turn is not null && config.TakesTurns(name))
        {
            await turn.TakeAsync(repositoryRoot, name, head, waiting ?? cancellationToken);
        }

        var timeout = checkTimeout ?? TimeSpan.FromMinutes(config.CheckTimeoutOrDefault);
        var kind = CommandKinds.Check(name, selected is not null);
        // Until runs of selected tests are kept, they claim and take as long as the whole check.
        var estimated = selected is not null && !MeasuredClaims.HasRuns(resources, repositoryRoot, kind) ? CommandKinds.Check(name) : kind;
        var claim = MeasuredClaims.For(resources, repositoryRoot, estimated, selection: null, config.CheckClaims.GetValueOrDefault(name));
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
                    new ResourceRequest($"salon driver {Environment.ProcessId}", taskId, stepId, claim, head, MeasuredClaims.Takes(resources, repositoryRoot, estimated, selection: null), selected ?? config.Checks[name]),
                    waiting ?? cancellationToken,
                    queued is null ? null : place =>
                    {
                        if (!told)
                        {
                            told = true;
                            queued(place, claim);
                        }
                    });
                granted?.Invoke(claim, held.Waited);
            }

            Action<Process>? started = held is null && turn is null ? null : command =>
            {
                turn?.Attach(command);
                held?.Attach(command);
            };
            var begun = selected is null ? timing?.Begin() : null;
            starting?.Invoke();
            var result = await commands.RunAsync(
                new CommandRequest(selected ?? config.Checks[name], folder, timeout, int.MaxValue, started, held is null ? null : CommandMeasure.NameFor(held.Id)),
                cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            MeasuredClaims.Record(resources, repositoryRoot, kind, selection: null, result);
            if (selected is null)
            {
                timing?.Ran(config, name, repositoryRoot, begun, result);
            }

            if (result.End != ToolProcessEnd.TimedOut)
            {
                return (result.ExitCode, result.Output, result.Usage);
            }

            var finished = ReportText.Of(config, name, result.Output);
            return (-1, CheckOutput.Stopped(result.Output, timeout, MeasuredClaims.Recent(resources, repositoryRoot, kind), finished), result.Usage);
        }
        finally
        {
            held?.Dispose();
        }
    }
}

/// <summary>What one check of a plan's branch waited in the machine's queue, over all its runs, so that its own time can leave the wait out.</summary>
internal sealed class CheckWait(TimeProvider time)
{
    private long _since;
    private long _waitedMs;
    private bool _waited;
    private WaitShares _shares = new(0, 0, 0);

    /// <summary>For <c>queued</c> of <see cref="CheckRuns.RunAsync"/>.</summary>
    public void Queued(QueuePlace place, IReadOnlyDictionary<string, int> claim) => _since = time.GetTimestamp();

    /// <summary>For <c>granted</c> of <see cref="CheckRuns.RunAsync"/>: a claim granted without a wait adds nothing.</summary>
    public void Granted(IReadOnlyDictionary<string, int> claim, WaitShares? shares)
    {
        if (_since == 0)
        {
            return;
        }

        _waited = true;
        _waitedMs += (long)time.GetElapsedTime(_since).TotalMilliseconds;
        _since = 0;
        if (shares is not null)
        {
            _shares = new(_shares.BudgetMemoryMs + shares.BudgetMemoryMs, _shares.MachineMemoryMs + shares.MachineMemoryMs, _shares.ProcessorsMs + shares.ProcessorsMs);
        }
    }

    /// <summary>The check's record: its own time is what passed since <paramref name="started"/> less the wait, and a check that did not wait records none.</summary>
    public CheckTook Took(string name, int exitCode, long startedAt) =>
        new(name, exitCode, Math.Max(0, (long)time.GetElapsedTime(startedAt).TotalMilliseconds - _waitedMs),
            _waited ? _waitedMs : null, _waited ? _shares : null);
}

/// <summary>What became of taking the repository's branch into a plan's branch.</summary>
/// <param name="Commit">Where the plan's branch was moved to; null when it was not moved.</param>
/// <param name="Held">Why it was not moved; null when it was.</param>
/// <param name="Conflicts">The paths the two conflict in, when that is why.</param>
/// <param name="PutOff">Nothing was tried while a task has a place in the plan's branch's queue, or that cannot be told.</param>
/// <param name="ForSetting">It is held because <c>sharedSubmodules</c> does not resolve, which may be mended with no branch or log moving.</param>
public sealed record TakenIn(string? Commit, string? Held, IReadOnlyList<string> Conflicts, bool PutOff = false, bool ForSetting = false);

/// <summary>
/// Keeps a plan's branch up with the branch the plan lands in. Nothing is checked out, and the repository's
/// branch does not move.
/// </summary>
public sealed partial class PlanBranches(
    IRepository repository, TimeProvider time, GateQuoting quoting, ICommandRunner commands,
    IMachineReadings readings, BoardPosts posts, LookSweep looks, KeptMerges merges, IResourceQueue? resources, string? dataFolder, IPauses? pauses,
    IMergeQueues? mergeQueues)
{
    private readonly TimeProvider _time = time;

    /// <summary>What is read of the machine to tell what other work took while a check ran.</summary>
    internal IMachineReadings Readings { get; set; } = readings;

    private readonly GateQuoting _quoting = quoting;

    public IResourceQueue? Resources { get; set; } = resources;

    internal ICommandRunner Commands { get; set; } = commands;

    internal TimeSpan? CheckTimeout { get; set; }

    /// <summary>Salon's data folder, where the tests that passed unchanged are kept and checks take turns. Without it none is kept, and no turn is taken.</summary>
    public string? DataFolder { get; set; } = dataFolder;

    /// <summary>A gate whose checks pass is held for the plan's owner: set where owners are given turns, which show it after.</summary>
    public bool HoldsGates { get; init; }

    /// <summary>How often a run of checks looks whether the plan's branch is still at the commit it checks.</summary>
    internal TimeSpan WatchEvery { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>
    /// The withdrawal of an approval that rides on a mend, where the plan's branch has been moved by anything but
    /// salon's merge of that mend; null where it has not.
    /// </summary>
    /// <param name="mended">The commit the mend's review passed; null before it has one.</param>
    internal static LandingWithdrawn? MovedUnderMend(IRepository repository, PlanState plan, string? mended)
    {
        if (plan is not { Approving: { } approved, Branch: { } branch })
        {
            return null;
        }

        var at = repository.ResolveBranch(branch);
        // The merge is in the branch before it is recorded, and a cut-off leaves it so.
        return at == approved.Commit || repository.Describe(at).Parents is [var onto, var merged] && onto == approved.Commit && merged == mended
            ? null
            : new LandingWithdrawn { Gate = approved.Gate, Reason = $"{branch} is at {at}, and what was approved is {approved.Commit}.", Why = AsksAgainWhy.MovedByHand };
    }

    /// <summary>
    /// Merges the repository's branch into the plan's branch where that is clean, and records it, as no other
    /// write to the plan can come between. Null when the plan's branch holds it already. The checks are owed after.
    /// Where the two conflict nothing is merged and the conflict is recorded, once; a branch found to hold what
    /// conflicted is recorded as having taken it in. It is put off while a living task has a place in the queue of
    /// the plan's branch in <paramref name="queues"/>: the head merges against the branch as it stands.
    /// </summary>
    public TakenIn? TakeIn(PlanLog log, IMergeQueues? queues) => TakeIn(log, false, queues);

    /// <param name="sparingLanding">Nothing is merged, and null given, where <see cref="WaitsOnLanding"/> as no other write to the plan can come between.</param>
    internal TakenIn? TakeIn(PlanLog log, bool sparingLanding, IMergeQueues? queues)
    {
        TakenIn? taken = null;
        // Nothing is appended where the merge is refused: no conflict is recorded for what mending the setting clears.
        void Append() => log.AppendAfterLanding(repository, _time, posts, looks, plan =>
        {
            if (plan is not { Approved: true, Declined: null, Rejected: null, Branch: { } branch, Into: { } into })
            {
                return null;
            }

            // A mend's merge moves the branch before it is recorded, which is what moves an approval with it.
            if (plan is { Approving: not null, Mending.Merged: null })
            {
                return null;
            }

            var at = repository.ResolveBranch(branch);
            var from = repository.ResolveBranch(into);

            // An approval is for a commit: a branch moved by hand since is not taken in under it.
            if (plan.Approving is { } approving && approving.Commit != at)
            {
                return new LandingWithdrawn { Gate = approving.Gate, Reason = $"{branch} is at {at}, and what was approved is {approving.Commit}.", Why = AsksAgainWhy.MovedByHand };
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

            // The same where the mend's own address has since moved the repository's branch by the catalogue.
            if (plan.Conflict is { } mended && repository.IsAncestor(mended.From, at) && HoldsAllOf(at, from))
            {
                taken = new TakenIn(at, null, []);
                return new BranchTookIn { From = mended.From, Commit = at };
            }

            if (sparingLanding && WaitsOnLanding(plan, at, from))
            {
                return null;
            }

            // Asked under the log's lock, which a task joins the queue under: the look and the move do not cross.
            if (Queued(queues, branch))
            {
                taken = new TakenIn(null, null, [], PutOff: true);
                return null;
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
                var standing = plan.Conflict is { } known && known.Tip == at && known.From == from ? known : null;
                // A fetch into a library moves neither branch, so what one lacked is asked again.
                if (standing?.AwaitsFetch == false)
                {
                    return null;
                }

                var pointers = PointersAmong(repository, at, from, conflicts);
                return standing is not null && Lacked(standing.Pointers).SequenceEqual(Lacked(pointers))
                    ? null
                    : new BranchConflicted { Tip = at, From = from, Paths = conflicts, Pointers = pointers, ApprovalStands = plan.Approving is not null };
            }
            else if (repository.MergeCommits(at, from, CommitLines.Message(CommitKind.TakeIn, $"{into} at {from[..Math.Min(7, from.Length)]}") with { Plan = log.Plan }) is not { } merged)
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
        }, why => taken = new TakenIn(null, why, []));

        try
        {
            Append();
        }
        catch (UnresolvedLibrariesException e)
        {
            return new TakenIn(null, e.Message, [], ForSetting: true);
        }

        return taken;
    }

    /// <summary>Whether a living task has a place in the branch's queue; so too where the queues cannot be read.</summary>
    private bool Queued(IMergeQueues? queues, string branch)
    {
        try
        {
            return queues?.ReadWaited(repository).Any(queue => queue.Branch == branch && queue.Places.Count > 0) == true;
        }
        catch (MergeQueueUnavailableException)
        {
            return true;
        }
    }

    private static IEnumerable<string> Lacked(IReadOnlyList<PointerConflict> pointers) => pointers.SelectMany(pointer => pointer.Lacks ?? []);

    /// <summary>The submodules' pointers among the files two commits conflict in, with what each commit holds there.</summary>
    internal static IReadOnlyList<PointerConflict> PointersAmong(IRepository repository, string ours, string theirs, IReadOnlyList<string> conflicts)
    {
        var here = repository.SubmodulesAt(ours, conflicts).ToDictionary(pointer => pointer.Path, pointer => pointer.Commit, StringComparer.Ordinal);
        var there = repository.SubmodulesAt(theirs, conflicts).ToDictionary(pointer => pointer.Path, pointer => pointer.Commit, StringComparer.Ordinal);
        var libraries = repository.GivenLibraries()?.Libraries ?? [];
        PointerConflict[] pointers = [.. conflicts.Where(path => here.ContainsKey(path) || there.ContainsKey(path))
            .Select(path => new PointerConflict(path, here.GetValueOrDefault(path), there.GetValueOrDefault(path))
            {
                Library = libraries.FirstOrDefault(library => library.Path == path)?.Folder,
            })];
        if (pointers.All(pointer => pointer.Library is null))
        {
            return pointers;
        }

        var unmerged = repository.UnmergedPointers(ours, theirs).ToDictionary(pointer => pointer.Path, StringComparer.Ordinal);
        return [.. pointers.Select(pointer => unmerged.TryGetValue(pointer.Path, out var why) ? pointer with { Lacks = why.Lacks } : pointer)];
    }

    /// <summary>
    /// Runs the checks a task runs on the plan's branch as taking the repository's branch in left it,
    /// those carried or skipped left out (<see cref="NotRun"/>), and records what they said in the plan's log. A check that
    /// fails is an escalation about the branch.
    /// A run the branch moves past is stopped and recorded as that, and the checks are owed where it moved to.
    /// Nothing is recorded when the checks could not be run or were cut off, so they are still owed, as they are
    /// while other checks of the plan's branch run.
    /// </summary>
    public Task CheckAsync(PlanLog log, CancellationToken cancellationToken = default) =>
        CheckAsync(log, AbortStamp(log.Plan), cancellationToken);

    /// <param name="aborts">
    /// <see cref="AbortStamp"/> as read before the caller asked whether the plan is paused: an abort since then cancels
    /// the run.
    /// </param>
    /// <returns>False where a pause kept checks that are left to run from running.</returns>
    internal async Task<bool> CheckAsync(PlanLog log, string? aborts, CancellationToken cancellationToken)
    {
        if (log.State() is not { Declined: null, Owed: not null })
        {
            return true;
        }

        using var running = TakeChecks(log);
        if (running is null || log.State().Owed is not { } owed)
        {
            return true;
        }

        // Read again under the commit's lock: a driver that had it may have recorded a result since.
        using var atCommit = TakeCommit(log, owed);
        if (atCommit is null || log.State() is not { Declined: null, Owed: { } commit, Branch: { } branch } || commit != owed)
        {
            return true;
        }

        var config = ConfigLoader.Load(repository.MainRootFolder);
        var begun = new ChecksBegun
        {
            Commit = commit,
            Checks = [],
            Why = BranchFailure.AfterTakingIn,
            From = log.Read().OfType<BranchTookIn>().LastOrDefault(e => e.Commit == commit)?.From,
        };
        try
        {
            if (await RunAsync(log, false, branch, config, config.OrdinaryChecks, begun, aborts, cancellationToken) is not var (ran, notRun, _))
            {
                RecordStopped(log, null, commit, false);
                return true;
            }

            var made = log.Append(_time, plan => plan.Owed != commit || plan.Declined is not null ? null : new BranchChecked
            {
                Commit = commit,
                Failed = ran.Failed,
                Passed = ran.Passed,
                Carried = notRun.Carried,
                Skipped = notRun.Skipped,
                Kept = ran.Kept,
                Output = ran.Said,
                Report = ran.Report,
                Rerun = ran.Rerun,
                FailedTests = ran.FailedTests,
                Took = ran.Took,
                Overtaken = plan.Checked.Any(later => later != commit && repository.IsAncestor(commit, later)),
            });
            if (made is null)
            {
                RecordStopped(log, null, commit, true);
            }
        }
        catch (ChecksPausedException)
        {
            // Nothing is recorded but that the run was cut off, so the checks are still owed and what passed is kept.
            return false;
        }
        finally
        {
            RunningChecks.End(log, _time, commit);
        }

        return true;
    }

    /// <summary>
    /// Runs the checks of a landing on the plan's branch, at a commit where a gate is reached, those carried or
    /// skipped left out, and records what they said: passing, the gate is shown. Nothing is run where they
    /// were run for the commit already, or the branch waits on something else. A run the branch moves past is stopped and recorded as that, as is
    /// the dropping of the result of checks that ended before the move was seen. Where the landing is approved already
    /// at the commit, its advisory checks are left out, and recorded as that: none could change what lands.
    /// </summary>
    public Task CheckLandingAsync(PlanLog log, string gate, string commit, CancellationToken cancellationToken = default) =>
        CheckLandingAsync(log, gate, commit, AbortStamp(log.Plan), cancellationToken);

    /// <param name="aborts">As for <see cref="CheckAsync(PlanLog, string?, CancellationToken)"/>.</param>
    internal async Task<bool> CheckLandingAsync(PlanLog log, string gate, string commit, string? aborts, CancellationToken cancellationToken)
    {
        bool Due(PlanState plan) => plan.LandingDue(gate, commit) && repository.ResolveBranch(plan.Branch!) == commit;
        if (!Due(log.State()))
        {
            return true;
        }

        using var running = TakeChecks(log);
        if (running is null)
        {
            return true;
        }

        using var atCommit = TakeCommit(log, commit);
        if (atCommit is null || !Due(log.State()))
        {
            return true;
        }

        var config = ConfigLoader.Load(repository.MainRootFolder);
        var begun = new ChecksBegun { Commit = commit, Checks = [], Why = BranchFailure.ForLanding, Gate = gate };
        // Read once, before the run, so that what is left out does not change under it.
        var approved = log.State().Approving == new PlanLanding(gate, commit);
        try
        {
            if (await RunAsync(log, true, log.State().Branch!, config, config.LandingChecks, begun, aborts, cancellationToken, approved ? config.Advisory.ContainsKey : null) is not var (ran, notRun, leftOut))
            {
                RecordStopped(log, gate, commit, false);
                return true;
            }

            // Recorded before the event that shows the gate: stopped between them, no gate is shown.
            if (ran.Failed is null)
            {
                _quoting.Record(repository, log, gate, commit);
            }

            var made = log.Append(_time, plan => !Due(plan) ? null : new LandingChecked { Gate = gate, Commit = commit, Held = HoldsGates && ran.Failed is null && plan.Approving?.Gate != gate, Failed = ran.Failed, Passed = ran.Passed, Advised = ran.Advised, LeftOut = leftOut, Carried = notRun.Carried, Skipped = notRun.Skipped, Kept = ran.Kept, Output = ran.Said, Report = ran.Report, Rerun = ran.Rerun, FailedTests = ran.FailedTests, Took = ran.Took });
            if (made is null)
            {
                RecordStopped(log, gate, commit, true);
            }
            else if (made is LandingChecked { Failed: null, Held: false })
            {
                PlanLandings.WriteDiff(repository, log);
            }
        }
        catch (ChecksPausedException)
        {
            // As after a taking in: the landing is still due.
            return false;
        }
        finally
        {
            RunningChecks.End(log, _time, commit);
        }

        return true;
    }

    /// <summary>Records a run as stopped, with where the branch is as no other write to the plan can come between.</summary>
    private void RecordStopped(PlanLog log, string? gate, string commit, bool ended) =>
        log.Append(_time, plan =>
        {
            var tip = repository.ResolveBranch(plan.Branch!);
            return tip == commit || plan.Declined is not null ? null : new ChecksStopped { Gate = gate, Commit = commit, MovedTo = tip, Ended = ended };
        });

    /// <summary>
    /// Runs checks on a commit of a plan's branch, those carried or skipped left out and those kept
    /// (<see cref="Resumed"/>) not run again, for as long as the branch stays there.
    /// Null where it left the commit first: nothing more is run, a claim held or waited for is let go and the
    /// worktree is removed. Where there is nothing to run, no worktree is made, and where all is carried, skipped or
    /// left out, where the branch is is not asked.
    /// </summary>
    /// <param name="leaveOut">Which of those neither carried nor skipped are not to be run, given back by name; null where all are run.</param>
    private async Task<(Ran Ran, ChecksNotRun NotRun, IReadOnlyList<string>? LeftOut)?> RunAsync(PlanLog log, bool landing, string branch, SalonConfig config, IReadOnlyList<string> checks, ChecksBegun begun, string? aborts, CancellationToken cancellationToken, Func<string, bool>? leaveOut = null)
    {
        var commit = begun.Commit;
        var (notRun, resumed, left, _) = ChecksLeft(repository, log, landing, config, checks, begun);
        // A kept check has said what it will say, so it is not left out.
        IReadOnlyList<string>? leftOut = leaveOut is not null && left.Where(name => leaveOut(name) && resumed.Kept?.Contains(name) != true).ToList() is { Count: > 0 } omitted ? omitted : null;
        left.RemoveAll(name => leftOut?.Contains(name) == true);
        if (left.Count == 0)
        {
            return (new Ran(null, "", []), notRun, leftOut);
        }

        if (HasLeft(branch, commit))
        {
            return null;
        }

        using var overtaken = new CancellationTokenSource();
        using var ended = new CancellationTokenSource();
        using var running = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, overtaken.Token);
        var watching = WatchAsync(branch, commit, overtaken, ended.Token);
        try
        {
            return await RunInWorktreeAsync(log, config, left, resumed, aborts, running.Token) is { } ran ? (ran with { Kept = resumed.Kept }, notRun, leftOut) : null;
        }
        catch (OperationCanceledException) when (overtaken.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            await ended.CancelAsync();
            await watching;
        }
    }

    /// <summary>
    /// Which of <paramref name="checks"/> a run on the commit of <paramref name="begun"/> has anything left to do
    /// with. <c>Asked</c> are those neither carried nor skipped (<see cref="NotRun"/>), of which <c>Begun</c> keeps
    /// what need not run again (<see cref="Resumed"/>). <c>Unpassed</c> are those of <c>Asked</c> that are neither
    /// kept nor passed by a run of the same kind that stands at the commit. A run and the scheduler both ask here.
    /// </summary>
    internal static (ChecksNotRun NotRun, ChecksBegun Begun, List<string> Asked, List<string> Unpassed) ChecksLeft(
        IRepository repository, PlanLog log, bool landing, SalonConfig config, IReadOnlyList<string> checks, ChecksBegun begun)
    {
        var notRun = NotRun(repository, log, landing, config, checks, begun.Commit);
        List<string> asked = [.. checks.Where(name => !notRun.Has(name))];
        var resumed = Resumed(log, config, asked, begun with { Carried = notRun.Carried, Skipped = notRun.Skipped });
        var standing = RunningChecks.Standing(log.State()).Checking is { } run && run.Commit == begun.Commit && run.Why == begun.Why
            ? run.Passed : [];
        return (notRun, resumed, asked, [.. asked.Where(name => resumed.Kept?.Contains(name) != true && !standing.Contains(name))]);
    }

    /// <summary>Cancels <paramref name="overtaken"/> once the branch is found to have left the commit. Another process may move it.</summary>
    private async Task WatchAsync(string branch, string commit, CancellationTokenSource overtaken, CancellationToken ended)
    {
        try
        {
            do
            {
                await Task.Delay(WatchEvery, _time, ended);
            }
            while (!HasLeft(branch, commit));

            await overtaken.CancelAsync();
        }
        catch (OperationCanceledException)
        {
        }
    }

    // A branch that cannot be read just now is not known to have moved.
    private bool HasLeft(string branch, string commit)
    {
        try
        {
            return repository.ResolveBranch(branch) != commit;
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>What a run of checks said: the one that failed, if any, what is kept of what it said, and those that passed.</summary>
    private sealed record Ran(string? Failed, string Said, IReadOnlyList<string> Passed, FailureReport? Report = null, CheckRerun? Rerun = null, IReadOnlyList<string>? FailedTests = null, IReadOnlyList<CheckTook>? Took = null)
    {
        /// <summary>The advisory checks that were run, which are in none of the others; null where none was.</summary>
        public IReadOnlyList<AdvisedCheck>? Advised { get; init; }

        /// <summary><see cref="ChecksBegun.Kept"/>.</summary>
        public IReadOnlyList<string>? Kept { get; init; }
    }

    /// <summary>
    /// Runs checks in order on a commit, in a worktree of its own, to the first that fails and is not advisory, recording each as it
    /// begins, the first before the worktree is made: the log is to say a run is under way for as long as it can.
    /// One that waits its turn is recorded as waiting, and again once it has it. What <paramref name="begun"/> says
    /// is kept is in every record from the first and is not run; where all is, no worktree is made.
    /// </summary>
    /// <param name="failedBefore">The tests a check named as failed on the commit before, which a pass of it shows to have passed unchanged.</param>
    /// <param name="taskId">The task whose checks these are, run again; null for the plan's own.</param>
    /// <returns>Null where an abort of the plan or the repository cancelled the run, of which nothing is then recorded.</returns>
    private async Task<Ran?> RunInWorktreeAsync(PlanLog log, SalonConfig config, IReadOnlyList<string> checks, ChecksBegun begun, string? aborts, CancellationToken cancellationToken, Func<string, IEnumerable<string>>? failedBefore = null, string? taskId = null)
    {
        using var aborted = new CancellationTokenSource();
        using var running = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, aborted.Token);
        var before = aborts;

        // Where the pauses could not be read at the start, the first good read is what is compared with.
        bool Aborted() => AbortStamp(log.Plan) is { } now && now != (before ??= now);
        if (Aborted())
        {
            return null;
        }

        await using var watching = _time.CreateTimer(
            _ =>
            {
                if (Aborted())
                {
                    aborted.Cancel();
                }
            },
            null, WatchEvery, WatchEvery);
        // An abort pauses too, and is what cancels the run, so it is looked for before the run is ended as paused.
        void EndPaused()
        {
            if (Aborted())
            {
                aborted.Cancel();
            }

            running.Token.ThrowIfCancellationRequested();
            throw new ChecksPausedException();
        }

        try
        {
            return await RunChecksAsync(log, config, checks, begun, running.Token, EndPaused, failedBefore, taskId);
        }
        catch (OperationCanceledException) when (aborted.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    /// <summary>What tells one abort of the plan or its repository from the next, whether or not it was resumed since.</summary>
    internal string? AbortStamp(Address plan)
    {
        try
        {
            return pauses is null ? null : $"{pauses.Aborted(repository, PauseNode.Repository)}|{pauses.Aborted(repository, PauseNode.Plan(plan.ToString()))}";
        }
        catch (SalonSetupException)
        {
            return null;
        }
    }

    /// <summary>What holds the checks of a plan's branch: the plan's own pause or the repository's. Null when nothing does.</summary>
    private PauseHold? PausedPlan(Address plan) => pauses is null ? null : PauseHold.At(pauses, repository, PauseSubject.Plan(plan.ToString()));

    /// <summary>
    /// Runs a check whose wait for a turn or a place a pause ends, by <paramref name="end"/>, which throws. Once
    /// <c>starting</c> is called the check runs, and no pause ends it.
    /// </summary>
    private async Task<T> PausableAsync<T>(Address plan, Func<Action, CancellationToken, Task<T>> run, Action end, CancellationToken cancellationToken)
    {
        using var release = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var watched = new CancellationTokenSource();
        var watching = WatchPauseAsync(plan, release, watched.Token);
        try
        {
            return await run(watched.Cancel, release.Token);
        }
        catch (OperationCanceledException) when (release.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            end();
            throw;
        }
        finally
        {
            await watched.CancelAsync();
            await watching;
        }
    }

    private async Task WatchPauseAsync(Address plan, CancellationTokenSource release, CancellationToken waiting)
    {
        try
        {
            while (PausedPlan(plan) is null)
            {
                await Task.Delay(WatchEvery, _time, waiting);
            }

            await release.CancelAsync();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task<Ran> RunChecksAsync(PlanLog log, SalonConfig config, IReadOnlyList<string> checks, ChecksBegun begun, CancellationToken cancellationToken, Action endPaused, Func<string, IEnumerable<string>>? failedBefore, string? taskId)
    {
        var plan = log.Plan;
        var commit = begun.Commit;
        bool Head() => mergeQueues.HeadsAQueue(repository, plan.ToString());
        var worktrees = Driver.WorktreeRootOf(repository.MainRootFolder, plan.ToString());
        repository.RemoveWorkingCopiesUnder(worktrees);
        List<string> passed = [.. begun.Passed];
        List<CheckTook> took = [.. begun.Took ?? []];
        List<AdvisedCheck> advised = [.. begun.Advised ?? []];
        List<string> toRun = [.. checks.Where(name => begun.Kept?.Contains(name) != true)];
        var marks = Marks(config, checks);
        IReadOnlyList<AdvisedCheck>? Advised() => advised.Count > 0 ? [.. advised] : null;
        void Begin(bool waits = false) => RunningChecks.Begin(log, _time, begun with { Checks = checks, Marks = marks, Passed = [.. passed], Advised = Advised(), Took = [.. took], AwaitsTurn = waits });
        void EndIfPaused()
        {
            if (PausedPlan(plan) is not null)
            {
                endPaused();
            }
        }

        // Looked at before the run is recorded as begun, so that one that starts nothing records nothing.
        if (toRun.Count > 0)
        {
            EndIfPaused();
        }

        Begin();
        var worktree = toRun.Count == 0 ? null : repository.AddWorkingCopy(Path.Combine(worktrees, $"plan-{Guid.NewGuid():N}"[..13]), commit);
        try
        {
            if (worktree is not null)
            {
                repository.FillSubmodules(worktree.Folder, commit);
            }
            foreach (var name in toRun)
            {
                // Recorded before the look, so that what the check before it passed is in the log to be kept.
                if (name != toRun[0])
                {
                    Begin();
                }

                EndIfPaused();

                // An advisory check's own limit, given to the command so that no wait before it counts.
                var advisory = config.Advisory.TryGetValue(name, out var minutes);
                var limit = CheckTimeout ?? (advisory ? TimeSpan.FromMinutes(Math.Min(minutes, SalonConfig.LongestStepTimeoutMinutes)) : null);
                CheckOutcome outcome;
                var started = _time.GetTimestamp();
                var wait = new CheckWait(_time);
                using (var turn = new CheckTurn(DataFolder, () => Begin(true), () => Begin()))
                {
                    var runs = 0;
                    outcome = await CheckReruns.RunAsync(
                        config,
                        name,
                        // The second run of a check's failed tests is part of the running check, which no pause ends.
                        selected => runs++ == 0
                            ? PausableAsync(plan, (starting, waiting) => CheckRuns.RunAsync(config, name, worktree!.Folder, repository.MainRootFolder, () => repository, Commands, Resources, limit, CheckTiming.In(DataFolder, Readings), plan.ToString(), CheckRuns.BranchCheckStep, Head, wait.Queued, wait.Granted, cancellationToken, selected: selected, turn: turn, starting: starting, waiting: waiting), endPaused, cancellationToken)
                            : CheckRuns.RunAsync(config, name, worktree!.Folder, repository.MainRootFolder, () => repository, Commands, Resources, limit, CheckTiming.In(DataFolder, Readings), plan.ToString(), CheckRuns.BranchCheckStep, Head, wait.Queued, wait.Granted, cancellationToken, selected: selected, turn: turn),
                        () => CheckReruns.Changed(repository, log.State(), commit));
                }

                var ended = wait.Took(name, outcome.ExitCode, started);
                IReadOnlyList<string>? tests = outcome.Tests.Count > 0 ? outcome.Tests : null;
                if (advisory)
                {
                    advised.Add(outcome.ExitCode == 0
                        ? new AdvisedCheck(AdvisedOutcome.Passed, ended) { Rerun = outcome.Rerun }
                        : new AdvisedCheck(CheckOutput.StopOf(outcome.Output) is null ? AdvisedOutcome.Failed : AdvisedOutcome.TimedOut, ended)
                        {
                            Output = CheckOutput.Kept(outcome.Output),
                            Report = FailureReport.Of(config, name, outcome.Output),
                            Rerun = outcome.Rerun,
                            FailedTests = tests,
                        });
                }
                else
                {
                    took.Add(ended);
                }

                if (outcome.ExitCode != 0)
                {
                    if (advisory)
                    {
                        continue;
                    }

                    return new Ran(name, CheckOutput.Kept(outcome.Output), passed, FailureReport.Of(config, name, outcome.Output), outcome.Rerun, tests, took) { Advised = Advised() };
                }

                if (outcome.PassedUnchanged)
                {
                    log.Append(_time, _ => new CheckPassedUnchanged { Commit = commit, Rerun = outcome.Rerun! });
                }

                UnchangedPassStore.Keep(DataFolder, repository.MainRootFolder, name, [.. outcome.Tests.Union(failedBefore?.Invoke(name) ?? [], StringComparer.Ordinal)], commit, taskId, _time);
                if (!advisory)
                {
                    passed.Add(name);
                }
            }

            return new Ran(null, "", passed, Took: took) { Advised = Advised() };
        }
        finally
        {
            repository.RemoveWorkingCopiesUnder(worktrees);
        }
    }
}
