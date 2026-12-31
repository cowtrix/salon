using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>What a preview or a rescan found.</summary>
/// <param name="Reasons">What waits for a turn; in a preview, also what a rescan would add.</param>
/// <param name="Baseline">Where committed changes are looked at from, or null where there is no baseline.</param>
/// <param name="NeedsBaseline">Why committed changes are not looked at until a fresh baseline is taken, or null.</param>
/// <param name="Unable">Why nothing is looked at, or null.</param>
public sealed record SpecialistScan(
    IReadOnlyList<SpecialistReason> Reasons, SpecialistBaseline? Baseline, string? NeedsBaseline = null, string? Unable = null);

/// <summary>
/// The reasons for Specialists' turns: the committed changes of the branch checked out in the main checkout and the
/// outcomes of their own tasks, as their listeners hear them. Uncommitted edits are never read. Nothing here runs a
/// model or spends. <see cref="Preview"/>, <see cref="Rescan"/> and <see cref="Rebaseline"/> are the person's moves;
/// <see cref="Take"/> and <see cref="Handled"/> are for whatever gives the turn.
/// </summary>
public sealed class SpecialistEvents(string dataFolder, LandedWork landedWork)
{
    private const int LogPage = 64;

    private static readonly TimeSpan FeedbackSettles = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan FeedbackWaits = TimeSpan.FromMinutes(60);

    private readonly SpecialistActivations _activations = new(dataFolder);

    /// <summary>
    /// What a rescan would find, consuming nothing. A Specialist not yet activated has no baseline: its committed
    /// definition is matched against what was committed after <paramref name="since"/>.
    /// </summary>
    /// <param name="since">A commit to look from in place of the baseline, or null.</param>
    public SpecialistScan Preview(IRepository repository, string name, string? since = null)
    {
        var held = Read(repository, name);
        if (held.Standing.Archived)
        {
            return new([], null, Unable: Unable(held.Standing));
        }

        var grant = held.Standing.Active ? held.Standing.Effective : held.Committed;
        if (grant is null)
        {
            return new([], null, Unable: held.Standing.CannotRun() ?? $"{held.Standing.Name} has no definition committed on the branch checked out.");
        }

        var rules = SpecialistListening.Rules(grant, held.Standing.Active ? held.Record!.Edits : []);
        var inbox = held.Standing.Active ? held.Record!.Inbox : null;
        SpecialistBaseline? from = inbox?.Cursor;
        if (since is not null)
        {
            if (repository.ResolveCommit(since) is not { } commit)
            {
                return new(inbox?.Reasons ?? [], from, Unable: $"'{since}' names no commit.");
            }

            from = new(repository.CheckedOutBranch(), commit);
        }

        if (from is null)
        {
            return new([], null, held.Standing.Active
                ? NoBaseline(held.Standing.Name)
                : "Name a commit to look from: nothing has been looked at before activation.");
        }

        var waiting = inbox ?? new SpecialistInbox(from, new Dictionary<string, long>(), []);
        // Before activation there are no events of its own tasks to tell of, only what was committed.
        var found = Look(repository, held.Standing.Name, waiting with { Cursor = from }, tellTasks: inbox is not null);
        return new(AddHeard(repository, waiting, found, rules).Reasons, from, found.Lost);
    }

    /// <summary>
    /// Records that a Specialist waits on a task, or with <paramref name="drop"/> takes the wait back. The answer
    /// says what was done, or why nothing was.
    /// </summary>
    public (bool Done, string Answer) Wait(IRepository repository, string name, string address, bool drop) =>
        _activations.Holding(repository, name, (standing, record, _) =>
        {
            (SpecialistActivation?, (bool, string)) Refuse(string why) => (null, (false, why));

            if (Unable(standing) is { } unable)
            {
                return Refuse(unable);
            }

            if (record!.Inbox is not { } inbox)
            {
                return Refuse(NoBaseline(standing.Name));
            }

            // Read under the lock: a look that saw the task end writes after this, and ends the wait as it does.
            var archive = TaskArchive.OfMain(repository);
            if (Addresses.Parse(address.Trim()) is not { Kind: Addresses.Task } asked || archive.TaskIdOf(asked) is not { } id)
            {
                return Refuse($"'{address}' names no task.");
            }

            if (LogOf(archive, id) is not { } events)
            {
                return Refuse($"The log of {asked} cannot be read.");
            }

            var state = TaskState.Fold(events);
            var task = state.Address ?? asked.ToString();
            if (state.IsMerged)
            {
                return Refuse($"{task} is already merged.");
            }

            if (state.EndedUnmerged)
            {
                return Refuse($"{task} has already ended without merging.");
            }

            var waits = inbox.Waits.Contains(task);
            if (drop)
            {
                return waits
                    ? (record with { Inbox = inbox with { Waits = [.. inbox.Waits.Where(w => w != task)] } },
                        (true, $"{standing.Name} no longer waits on {task}."))
                    : Refuse($"{standing.Name} does not wait on {task}.");
            }

            return (waits ? null : record with { Inbox = inbox with { Waits = [.. inbox.Waits, task] } },
                (true, $"{standing.Name} waits on {task}. Its end gives you a turn."));
        });

    /// <summary>
    /// Whether the news of an open fork is to tell this Specialist of a task's end, which its waits and listeners then
    /// pass over. False where they have heard it, after a look made here.
    /// </summary>
    /// <param name="end">As <see cref="SpecialistInbox.End"/> words it.</param>
    internal bool ForkTells(IRepository repository, string name, string end)
    {
        Rescan(repository, name);
        return _activations.Holding(repository, name, (_, record, _) =>
        {
            // With no inbox, no wait or listener could tell it of the end too.
            if (record?.Inbox is not { } inbox)
            {
                return ((SpecialistActivation?)null, true);
            }

            if (inbox.Ends.Contains(end))
            {
                return (null, false);
            }

            return (inbox.ForkEnds.Contains(end) ? null : record with { Inbox = inbox with { ForkEnds = [.. inbox.ForkEnds, end] } }, true);
        });
    }

    /// <summary>
    /// Whether news of advice is to tell this Specialist of a task's end: not where a wait or listener has heard it or a
    /// wait still will, as that gives the turn and names the fork. It records no end, so that it takes no turn away.
    /// </summary>
    /// <param name="end">As <see cref="SpecialistInbox.End"/> words it.</param>
    internal bool AdviceTells(IRepository repository, string name, string task, string end) =>
        Rescan(repository, name).Unable is null
        && (Read(repository, name).Record?.Inbox is not { } inbox || (!inbox.Ends.Contains(end) && !inbox.Waits.Contains(task)));

    /// <summary><see cref="OpenWaits"/> of what a Specialist waits on.</summary>
    internal IReadOnlyList<(string Id, string Address)> WaitsOf(IRepository repository, string name) =>
        OpenWaits(repository, Read(repository, name).Record?.Inbox?.Waits ?? []);

    /// <summary>The waits whose task has not ended, each with its task's id; an ended one waits only for the next look.</summary>
    internal static IReadOnlyList<(string Id, string Address)> OpenWaits(IRepository repository, IReadOnlyList<string> waits)
    {
        if (waits.Count == 0)
        {
            return [];
        }

        var archive = TaskArchive.OfMain(repository);
        var open = new List<(string, string)>();
        foreach (var address in waits)
        {
            if (Addresses.Parse(address) is { } asked && archive.TaskIdOf(asked) is { } id
                && !(LogOf(archive, id) is { } events && TaskState.Fold(events) is var state && (state.IsMerged || state.EndedUnmerged)))
            {
                open.Add((id, address));
            }
        }

        return open;
    }

    /// <summary>Looks at what happened since the last look and keeps what the listeners hear. Looking again adds nothing.</summary>
    public SpecialistScan Rescan(IRepository repository, string name)
    {
        while (true)
        {
            var held = Read(repository, name);
            if (Unable(held.Standing) is { } unable)
            {
                return new(held.Record?.Inbox?.Reasons ?? [], held.Record?.Inbox?.Cursor, Unable: unable);
            }

            if (held.Record!.Inbox is not { } inbox)
            {
                return new([], null, NoBaseline(held.Standing.Name));
            }

            // Looked outside the lock, which a long history would hold too long; kept only if no other look came between.
            var found = Look(repository, held.Standing.Name, inbox, tellTasks: true);
            var kept = _activations.Holding(repository, name, (standing, record, _) =>
            {
                if (Unable(standing) is not null || record?.Inbox is not { } now || now.Cursor != inbox.Cursor || !SameTasks(now.Tasks, inbox.Tasks))
                {
                    return ((SpecialistActivation?)null, (SpecialistScan?)null);
                }

                // By the grant, edits and waits held now: each may have moved since the look, and changes neither the
                // cursor nor a mark.
                var next = Scanned(repository, now, found, SpecialistListening.Rules(standing.Effective, record.Edits));
                return (record with { Inbox = next }, new SpecialistScan(next.Reasons, next.Cursor, found.Lost));
            });
            if (kept is not null)
            {
                return kept;
            }
        }
    }

    /// <summary>
    /// <see cref="Rescan(IRepository, string)"/> as a background round makes it: looked from what was observed, and made
    /// again under the lock only where there is something to keep. Where there is nothing, no definition is read and no
    /// lock is taken.
    /// </summary>
    /// <param name="repository">Answers for the look that keeps, so it asks git each time.</param>
    /// <param name="round">Answers for the look that keeps nothing; they may be as old as the round.</param>
    /// <returns>What it found, and whether it went to the lock, after which what was observed may be out of date.</returns>
    internal (SpecialistScan Scan, bool Locked) Rescan(IRepository repository, IRepository round, ObservedSpecialist observed)
    {
        var name = observed.Standing.Name;
        if (Unable(observed.Standing) is null)
        {
            if (observed.Record!.Inbox is not { } inbox)
            {
                return (new([], null, NoBaseline(name)), false);
            }

            var found = Look(round, name, inbox, tellTasks: true);
            var next = Scanned(round, inbox, found, SpecialistListening.Rules(observed.Standing.Effective, observed.Record.Edits));
            if (SpecialistObservationRules.Came(inbox, next) == SpecialistScanOutcome.Unchanged)
            {
                return (new(next.Reasons, next.Cursor, found.Lost), false);
            }
        }

        return (Rescan(repository, name), true);
    }

    /// <summary>The inbox as a look leaves it, to be kept.</summary>
    private static SpecialistInbox Scanned(IRepository repository, SpecialistInbox inbox, Found found, IReadOnlyList<ListenerRule> rules) =>
        AddHeard(repository, inbox, found, rules) with { Cursor = found.Cursor, Tasks = found.Tasks };

    /// <summary>
    /// Keeps the new pieces of feedback as one reason, once the newest of them is <see cref="FeedbackSettles"/> old or
    /// the oldest <see cref="FeedbackWaits"/>: all of them, each once, whatever has become of its state or words. While
    /// an active Specialist cannot hear, new pieces are looked past for good. A store that cannot be read is left for
    /// the next look.
    /// </summary>
    /// <param name="repositoryKey">The repository's key on the machine's list.</param>
    public void HearFeedback(IRepository repository, string name, string repositoryKey, DateTimeOffset now) =>
        HearFeedback(repository, Read(repository, name), repositoryKey, now);

    /// <summary><see cref="HearFeedback(IRepository, string, string, DateTimeOffset)"/>, looked from what was observed.</summary>
    /// <returns>Whether it took the lock to keep something, after which what was observed may be out of date.</returns>
    internal bool HearFeedback(IRepository repository, ObservedSpecialist observed, string repositoryKey, DateTimeOffset now)
    {
        var name = observed.Standing.Name;
        if (Unable(observed.Standing) is not null || observed.Record!.Inbox is not { } inbox)
        {
            return false;
        }

        try
        {
            // Read outside the activations' lock, the number first: a piece given in between stays above the mark.
            var store = FeedbackStore.ToRead(dataFolder);
            var highest = store.HighestNumber();
            if (inbox.FeedbackHeard >= highest)
            {
                return false;
            }

            var named = store.ReadingRepository() is { } reading
                && RepositoryList.Same(reading, new ListedRepository(repositoryKey, repository.MainRootFolder));
            var pieces = named && ListensToFeedback(observed.Standing.Effective!, observed.Record.Edits) ? store.ReadAll().Pieces : null;
            if (Hearing(inbox, observed.Standing.Effective!, observed.Record.Edits, named, highest, pieces, now) is null)
            {
                return false;
            }

            // Judged again by what is held now, so that two looks at once keep a piece once.
            _activations.Holding(repository, name, (standing, record, _) =>
            {
                var next = Unable(standing) is null && record!.Inbox is { } kept
                    ? Hearing(kept, standing.Effective!, record.Edits, named, highest, pieces, now)
                    : null;
                return (next is null ? null : record! with { Inbox = next }, true);
            });
            return true;
        }
        catch (FeedbackException)
        {
            return false;
        }
    }

    /// <summary>The inbox once it has looked at the feedback, or null where nothing in it changes.</summary>
    /// <param name="pieces">The pieces there are, or null where they were not read.</param>
    private static SpecialistInbox? Hearing(
        SpecialistInbox inbox, Specialist grant, IReadOnlyList<ListenerEdit> edits, bool named, long highest,
        IReadOnlyList<Feedback>? pieces, DateTimeOffset now)
    {
        if (inbox.FeedbackHeard is not { } mark || !(named && ListensToFeedback(grant, edits)))
        {
            return inbox.FeedbackHeard >= highest ? null : inbox with { FeedbackHeard = highest };
        }

        var unheard = pieces?.Where(p => p.Number > mark).ToList();
        if (unheard is not { Count: > 0 }
            || (now - unheard.Max(p => p.At) < FeedbackSettles && now - unheard.Min(p => p.At) < FeedbackWaits))
        {
            return null;
        }

        var happened = new SpecialistEvent(SpecialistListener.FeedbackGiven, [], Own: false) { Pieces = [.. unheard.Select(p => p.Number)] };
        return inbox.Add([SpecialistListening.Match(SpecialistListening.Rules(grant, edits), happened)])
            with { FeedbackHeard = unheard.Max(p => p.Number) };
    }

    /// <summary>A local edit may outlive a grant that no longer reads feedback, so the grant is asked beside the rules.</summary>
    private static bool ListensToFeedback(Specialist grant, IReadOnlyList<ListenerEdit> edits) =>
        grant.Definition.Reads.Contains(SpecialistDefinition.ReadsFeedback)
        && SpecialistListening.Rules(grant, edits).Any(r => r.Listener.Assignment.Contains(SpecialistListener.FeedbackGiven));

    /// <summary>
    /// Takes what is checked out as the fresh baseline: nothing committed before it is an event. What waits for a
    /// turn still waits.
    /// </summary>
    public SpecialistScan Rebaseline(IRepository repository, string name) =>
        _activations.Holding(repository, name, (standing, record, _) =>
        {
            if (Unable(standing) is { } unable)
            {
                return ((SpecialistActivation?)null, new SpecialistScan(record?.Inbox?.Reasons ?? [], record?.Inbox?.Cursor, Unable: unable));
            }

            var tip = Tip(repository);
            var next = record!.Inbox is { } inbox
                ? inbox with { Cursor = tip }
                : new SpecialistInbox(tip, Tasks(repository, standing.Name, new Dictionary<string, long>()).Seen, []);
            return (record with { Inbox = next }, new SpecialistScan(next.Reasons, next.Cursor));
        });

    /// <summary>
    /// The batch for a turn, as <see cref="SpecialistInbox.Take"/>, after whatever was last kept: call
    /// <see cref="Rescan"/> first. Null, with everything still waiting, while paused or where nothing may run.
    /// </summary>
    public SpecialistBatch? Take(IRepository repository, string name, long told = 0) =>
        _activations.Holding(repository, name, (standing, record, _) =>
        {
            if (standing.Paused || Unable(standing) is not null || record!.Inbox is not { } inbox)
            {
                return ((SpecialistActivation?)null, (SpecialistBatch?)null);
            }

            var (next, batch) = inbox.Take(told);
            return (record with { Inbox = next }, batch);
        });

    /// <summary>Drops a batch that a turn has handled. Doing so again changes nothing.</summary>
    public void Handled(IRepository repository, string name, long batch) =>
        _activations.Holding(repository, name, (_, record, _) =>
            (record?.Inbox is { } inbox ? record with { Inbox = inbox.Handle(batch) } : null, true));

    /// <summary>The inventory an activation starts from, with the activation as its first reason.</summary>
    internal static SpecialistInbox Activated(string dataFolder, IRepository repository, SpecialistActivation activation)
    {
        var tip = Tip(repository);
        long? feedback = null;
        try
        {
            feedback = FeedbackStore.ToRead(dataFolder).HighestNumber();
        }
        catch (FeedbackException)
        {
            // The first look that can read the store sets the mark.
        }

        var inbox = new SpecialistInbox(tip, Tasks(repository, activation.Name, new Dictionary<string, long>()).Seen, [])
        {
            Waits = activation.Inbox?.Waits ?? [],
            FeedbackHeard = feedback,
        };
        var rules = SpecialistListening.Rules(activation.Accepted, activation.Edits);
        return inbox.Add([SpecialistListening.Match(rules, new("activated", [], Own: false, Revision: tip.Revision))]);
    }

    /// <summary>
    /// The activation with the change of its accepted definition from <paramref name="was"/> kept as a reason. It is as
    /// given where nothing accepted changed or nothing is accepted now, and where no reasons are kept for it.
    /// </summary>
    internal static SpecialistActivation Changed(IRepository repository, SpecialistActivation activation, Specialist? was)
    {
        if (!activation.Active || activation.Inbox is not { } inbox || activation.Accepted is not { } now
            || SpecialistGrants.Changes(was, now) is not { Count: > 0 } changed)
        {
            return activation;
        }

        var rules = SpecialistListening.Rules(now, activation.Edits);
        var happened = new SpecialistEvent("definition-changed", [], Own: false, Revision: Tip(repository).Revision) { Changed = changed };
        return activation with { Inbox = inbox.Add([SpecialistListening.Match(rules, happened)]) };
    }

    internal ObservedSpecialist Read(IRepository repository, string name) =>
        _activations.Holding(repository, name, (standing, record, committed) =>
            ((SpecialistActivation?)null, new ObservedSpecialist(standing, record, committed)));

    private static string? Unable(SpecialistStanding standing) =>
        standing.Effective is not null ? null
        : standing.Archived ? $"{standing.Name} is archived."
        : !standing.Active ? $"{standing.Name} is not active on this machine."
        : standing.CannotRun();

    private static string NoBaseline(string name) => $"{name} has no baseline to look from. Take a fresh one.";

    private static bool SameTasks(IReadOnlyDictionary<string, long> one, IReadOnlyDictionary<string, long> other) =>
        one.Count == other.Count && one.All(t => other.TryGetValue(t.Key, out var seq) && seq == t.Value);

    internal static SpecialistBaseline Tip(IRepository repository)
    {
        var branch = repository.CheckedOutBranch();
        return new(branch, branch is null ? repository.Head() : repository.ResolveBranch(branch));
    }

    private sealed record Found(SpecialistBaseline Cursor, IReadOnlyDictionary<string, long> Tasks, IReadOnlyList<SpecialistEvent> Happened, string? Lost)
    {
        public IReadOnlyList<EventMatches> Heard(IReadOnlyList<ListenerRule> rules) => [.. Happened.Select(e => SpecialistListening.Match(rules, e))];
    }

    /// <summary>
    /// The inbox with what a look heard, and with each wait whose task has ended turned into a reason. An own task's
    /// end is judged no further than the look read its log, so that <c>salon:own-tasks</c> and the wait meet it in one
    /// look and it is told once.
    /// </summary>
    private static SpecialistInbox AddHeard(IRepository repository, SpecialistInbox inbox, Found found, IReadOnlyList<ListenerRule> rules)
    {
        var heard = found.Heard(rules).ToList();
        if (inbox.Waits.Count == 0)
        {
            return inbox.Add(heard);
        }

        var archive = TaskArchive.OfMain(repository);
        var left = new List<string>();
        foreach (var address in inbox.Waits)
        {
            if (EndOf(archive, address, found.Tasks) is not { } end)
            {
                left.Add(address);
                continue;
            }

            var told = heard.Any(h => h.Matches.Any(m => m.Task == address && m.Assignment is "task-landed" or "task-declined"));
            if (!told)
            {
                heard.Add(SpecialistListening.Match(rules, new(end.Assignment, [], Own: false, address, end.Commit)));
            }
        }

        return inbox.Add(heard) with { Waits = left };
    }

    /// <summary>How the task of a wait ended, or null while it has not, as far as can be told.</summary>
    private static (string Assignment, string? Commit)? EndOf(TaskArchive archive, string address, IReadOnlyDictionary<string, long> looked)
    {
        // A task the look did not reach is left for the next.
        if (Addresses.Parse(address) is not { } asked || archive.TaskIdOf(asked) is not { } id
            || !looked.TryGetValue(id, out var mark) || LogOf(archive, id) is not { } events)
        {
            return null;
        }

        var state = TaskState.Fold(mark == SpecialistInbox.NotItsOwn ? events : events.Where(e => e.Seq <= mark));
        return state.IsMerged ? (SpecialistListening.WaitMerged, state.Merge!.Commit)
            : !state.EndedUnmerged ? null
            : (state.GivenUp ? SpecialistListening.WaitGivenUp
                : state.Outcome == TaskOutcome.Rejected ? SpecialistListening.WaitDeclined
                : SpecialistListening.WaitUnapproved, null);
    }

    /// <summary>A task's log, or null where it cannot be read now.</summary>
    private static IReadOnlyList<TaskEvent>? LogOf(TaskArchive archive, string id)
    {
        try
        {
            var read = archive.Events(id).ReadFrom(0);
            return read.Problem is null && read.Events.Count > 0 ? read.Events : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    private Found Look(IRepository repository, string name, SpecialistInbox inbox, bool tellTasks)
    {
        // The tip is read before the tasks: a task's landing in it was approved before, so its log says so here.
        var tip = Tip(repository);
        var from = inbox.Cursor;
        if (tip.Revision != from.Revision)
        {
            // Squashes a look read before the tip may lack that landing, and the cursor goes past it for good.
            TaskListing.Drop();
        }

        var tasks = Tasks(repository, name, inbox.Tasks);
        var lost =
            tip.Branch != from.Branch ? $"The main checkout is on {On(tip.Branch)}, and the baseline was taken on {On(from.Branch)}."
            : !repository.IsAncestor(from.Revision, tip.Revision) ? $"The baseline's commit {from.Revision} is no longer in the history."
            : null;
        return new(
            lost is null ? tip : from, tasks.Seen,
            [.. lost is null ? Changes(repository, from.Revision, tip.Revision, tasks.Own) : [], .. tellTasks ? tasks.Happened : []],
            lost);

        static string On(string? branch) => branch is null ? "no branch" : $"the branch {branch}";
    }

    /// <summary>
    /// What each commit changed on the way from one commit to another that has it behind, along first parents, without
    /// what the Specialist's own tasks landed: their outcomes stand for that.
    /// </summary>
    private IEnumerable<SpecialistEvent> Changes(IRepository repository, string from, string to, IReadOnlyList<OwnTask> own)
    {
        var isIn = landedWork.In(repository);
        var chain = new List<string>();
        for (var count = LogPage; from != to; count *= 2)
        {
            var log = repository.Log(to, count);
            chain = [.. log.Select(e => e.Commit).TakeWhile(id => id != from && repository.IsAncestor(from, id))];
            if (chain.Count < log.Count || log.Count < count)
            {
                break;
            }
        }

        chain.Reverse();
        var landing = own.Where(t => t.Base is not null && t.Head is not null && !isIn(t.Head, from)).ToList();
        var summaries = own.SelectMany(t => t.MainCommits).ToHashSet();
        var before = from;
        foreach (var commit in chain)
        {
            var parent = before;
            before = commit;
            if (summaries.Contains(commit) || landing.Any(t => repository.IsAncestor(commit, t.Head!) && !repository.IsAncestor(commit, t.Base!)))
            {
                continue;
            }

            var paths = repository.PathsChanged(parent, commit);
            foreach (var task in landing.Where(t => isIn(t.Head!, commit) && !isIn(t.Head!, parent)))
            {
                paths = [.. paths.Except(repository.PathsChanged(task.Base!, task.Head!))];
            }

            if (paths.Count > 0)
            {
                yield return new(null, paths, Own: false, Revision: commit);
            }
        }
    }

    /// <param name="Base">The task's base and head where its landing is approved, and so not heard as a change; else null.</param>
    private sealed record OwnTask(string? Base, string? Head, IReadOnlyList<string> MainCommits);

    /// <summary>What the logs of the Specialist's own tasks say beyond what was seen of them.</summary>
    private static (IReadOnlyDictionary<string, long> Seen, IReadOnlyList<SpecialistEvent> Happened, IReadOnlyList<OwnTask> Own) Tasks(
        IRepository repository, string name, IReadOnlyDictionary<string, long> before)
    {
        var archive = TaskArchive.OfMain(repository);
        var seen = new Dictionary<string, long>(before, StringComparer.Ordinal);
        var happened = new List<SpecialistEvent>();
        var own = new List<OwnTask>();
        foreach (var id in archive.TaskIds())
        {
            var last = before.GetValueOrDefault(id);
            if (last == SpecialistInbox.NotItsOwn)
            {
                continue;
            }

            IReadOnlyList<TaskEvent> events;
            TaskState state;
            try
            {
                var read = archive.Events(id).ReadFrom(0);
                if (read.Problem is not null || read.Events.Count == 0)
                {
                    continue;
                }

                events = read.Events;
                state = TaskState.Fold(events);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
            {
                // Its mark stays, so it is told of once it can be read.
                continue;
            }

            if (!string.Equals(state.Specialist, name, StringComparison.OrdinalIgnoreCase))
            {
                seen[id] = SpecialistInbox.NotItsOwn;
                continue;
            }

            var lands = state.Outcome == TaskOutcome.Approved || state.IsMerged;
            own.Add(new(
                lands ? state.BaseCommit : null, lands ? state.Head : null,
                [.. events.OfType<SummaryRecorded>().Select(s => s.MainCommit).OfType<string>()]));
            foreach (var e in events.Where(e => e.Seq > last))
            {
                var assignment = e switch
                {
                    TaskStarted => "task-started",
                    Merged => "task-landed",
                    GateDecided { Approved: false } or Core.GivenUp => "task-declined",
                    Escalated or MergeHeld or BudgetExceeded { Until: null } => "task-needs-help",
                    QuestionPut put when Questions.Blocks(put) => "task-needs-help",
                    _ => null,
                };
                if (assignment is not null)
                {
                    happened.Add(new(assignment, [], Own: true, state.Address ?? id, (e as Merged)?.Commit));
                }
            }

            seen[id] = events[^1].Seq;
        }

        return (seen, happened, own);
    }
}
