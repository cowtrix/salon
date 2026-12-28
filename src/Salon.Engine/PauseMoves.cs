using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>How a pause or a resume went: why it was refused, or what a person is told of it.</summary>
/// <param name="Failed">A task that was to go on could not be resumed; the lines name it.</param>
public sealed record PauseMove(string? Refusal, IReadOnlyList<string> Lines, bool Failed = false)
{
    public static PauseMove Refused(string why) => new(why, []);
}

public enum TargetFault
{
    /// <summary>The words name nothing of this repository.</summary>
    Unknown,

    FinishedTask,

    /// <summary>They name what cannot be paused, two things, or are no target's shape.</summary>
    Other,
}

/// <summary>Why words name no node that can be paused or resumed.</summary>
public sealed record PauseRefusal(TargetFault Fault, string Why);

/// <summary>
/// What an abort ended a holder of and could not end with it, kept in the folder of the task or the conversation
/// so that the next abort finds it. Each is known by its id and start time together.
/// </summary>
internal static class AbortLeft
{
    private const string FileName = "abort.left";

    /// <summary>
    /// A damaged file is renamed, never removed, so that a later abort is not stopped by it; one that cannot be read
    /// for another reason may yet be, and stays.
    /// </summary>
    /// <returns>
    /// What is remembered; what to tell where the file could not be read, else null; and whether it may be written over.
    /// </returns>
    public static (IReadOnlyList<TaskOwner> Left, string? Fault, bool Writable) Read(string folder)
    {
        const string Unknown = "What it named may still be running.";
        var path = Path.Combine(folder, FileName);
        if (!File.Exists(path))
        {
            return ([], null, true);
        }

        try
        {
            var left = JsonSerializer.Deserialize<List<TaskOwner>>(File.ReadAllText(path));
            return left is not null && left.All(o => o is { ProcessId: > 0 }) ? (left, null, true) : SetAside();
        }
        catch (JsonException)
        {
            return SetAside();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return ([], $"{path} cannot be read: {e.Message} {Unknown}", false);
        }

        (IReadOnlyList<TaskOwner>, string?, bool) SetAside()
        {
            var aside = $"{path}.damaged";
            for (var n = 2; File.Exists(aside); n++)
            {
                aside = $"{path}.damaged-{n}";
            }

            try
            {
                File.Move(path, aside);
                return ([], $"{path} is damaged and is kept as {aside}. {Unknown}", true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                return ([], $"{path} is damaged and cannot be renamed: {e.Message} {Unknown}", false);
            }
        }
    }

    public static void Write(string folder, IReadOnlyList<TaskOwner> left)
    {
        var path = Path.Combine(folder, FileName);
        if (left.Count > 0)
        {
            File.WriteAllText(path, JsonSerializer.Serialize(left));
        }
        else if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}

/// <summary>
/// Pauses and resumes the nodes of one repository (SAL-CN-15), and says which node a person's words name. The
/// command and the page both go through here.
/// </summary>
public sealed class PauseMoves(
    IRepository repository, string repositoryKey, string dataFolder, IPauses pauses, TaskArchiveFactory archives, TimeProvider time, LandedWork landedWork,
    IProcessEnder processes, ForkHoldsFactory forks)
{
    private readonly TaskStates _tasks = new(repository.MainRootFolder, archives);

    private string Root => repository.MainRootFolder;

    /// <summary>
    /// The node the words name: a task's id or address, a plan's address, a Specialist's name, <c>repository</c>,
    /// <c>desk</c>, or <c>owner</c> and a plan's address. A task that is finished, and a plan that is not approved,
    /// is finished or is declined, is no target.
    /// </summary>
    public (PauseNode? Node, PauseRefusal? Refusal) Resolve(IReadOnlyList<string> words)
    {
        static (PauseNode?, PauseRefusal?) No(string why, TargetFault fault = TargetFault.Other) => (null, new(fault, why));

        if (words is ["owner", var of])
        {
            return Addresses.Parse(of) is { Kind: Addresses.Plan } owned
                ? PlanRefusal(owned) is { } why ? No(why) : (PauseNode.Owner(owned.ToString()), null)
                : No($"'{of}' is not a plan's address.");
        }

        if (words is not [var word])
        {
            return No("Name one target: a task, a plan, a Specialist, repository, desk, or owner and a plan's address.");
        }

        var named = new List<(PauseNode Node, PauseRefusal? Refusal)>();
        if (word == "repository")
        {
            named.Add((PauseNode.Repository, null));
        }
        else if (word == "desk")
        {
            named.Add((PauseNode.Desk, null));
        }

        if (new SpecialistActivations(dataFolder).Look(repository).FirstOrDefault(s => string.Equals(s.Name, word, StringComparison.OrdinalIgnoreCase)) is { } specialist)
        {
            named.Add((PauseNode.Specialist(specialist.Name), null));
        }

        if (Addresses.Parse(word) is { Kind: Addresses.Plan } plan)
        {
            named.Add((PauseNode.Plan(plan.ToString()), PlanRefusal(plan) is { } why ? new(TargetFault.Other, why) : null));
        }
        else
        {
            var id = Addresses.Parse(word) is { } address ? _tasks.Archive.TaskIdOf(address)
                : _tasks.Archive.TaskIds().FirstOrDefault(t => t == word);
            if (id is not null)
            {
                var finished = _tasks.Read(id) is { } state && (state.Finished || state.GivenUp);
                named.Add((PauseNode.Task(id), finished ? new(TargetFault.FinishedTask, $"Task '{id}' is finished.") : null));
            }
        }

        return named switch
        {
            [var only] => only.Refusal is { } refusal ? (null, refusal) : (only.Node, null),
            [] => No($"'{word}' names no task, plan or Specialist of this repository.", TargetFault.Unknown),
            _ => No($"'{word}' names both {string.Join(" and ", named.Select(n => n.Node.Describe()))}, so it is not clear which is meant."),
        };
    }

    private string? PlanRefusal(Address plan)
    {
        var documents = PlanFiles.PathsOf(Root, plan);
        var state = new PlanLog(Root, plan).State();
        return state.Declined is not null ? $"Plan {plan} is declined."
            : documents.Any(PlanFiles.IsFinished) ? $"Plan {plan} is finished."
             : documents.Any(PlanFiles.IsDeclined) ? $"Plan {plan} was declined."
            : state.Approved ? null
            : documents.Count == 0 ? $"No plan of this repository has the address {plan}."
            : $"Plan {plan} is not approved.";
    }

    /// <summary>
    /// Records the node's pause, so that nothing new starts, then records as paused each task under it that no
    /// process drives though it should be running.
    /// </summary>
    public PauseMove Pause(PauseNode node)
    {
        // Read first: what cannot be read refuses the command before anything is changed.
        pauses.Look(repository, PauseSubject.Repository);
        var described = Capital(node.Describe());
        var lines = new List<string>();
        if (node.Kind == PauseKind.Specialist)
        {
            var move = new SpecialistControls(dataFolder, repositoryKey, landedWork).Pause(repository, node.Name);

            // Paused again, its tasks are gone through again; every other refusal stands.
            if (move.Refusal is { } why && move.Standing is not { Active: true, Paused: true })
            {
                return PauseMove.Refused(why);
            }

            lines.Add(move.Refusal is null ? $"{described} is paused." : $"{described} was already paused.");
        }
        else
        {
            lines.Add(pauses.Pause(repository, node) ? $"{described} is paused." : $"{described} was already paused.");
        }

        if (TurnFolder(node) is { } turn && TaskLock.Driver(turn) is not null)
        {
            lines.Add("The turn it is taking now runs to its end.");
        }

        var failed = NameUnreadable(node, lines);
        foreach (var (id, state) in Under(node))
        {
            if (state is not { Outcome: TaskOutcome.Running, WaitsOnAnswers: false })
            {
                continue;
            }

            try
            {
                if (!SetAside(id, state) && Record(id) is { } line)
                {
                    lines.Add($"task {id}: {line}");
                }
            }
            catch (Exception e) when (Unusable(e))
            {
                failed = true;
                lines.Add($"task {id}: not recorded as paused: {e.Message}");
            }
        }

        return new(null, lines, failed);
    }

    /// <summary>
    /// Pauses the node as <see cref="Pause"/> does, then ends what runs under it without waiting for a safe point:
    /// the driver of each task and the process giving each agent its turn. A process that cannot be ended is named,
    /// the pause stays, and aborting again tries again. What holds a task or a turn is recorded as cut once it is
    /// gone, though something it started runs on.
    /// </summary>
    /// <param name="server">The server's process, which is never ended; null where none is running.</param>
    public PauseMove Abort(PauseNode node, int? server = null)
    {
        // Read first: what cannot be read refuses the command before anything is changed.
        pauses.Look(repository, PauseSubject.Repository);
        var described = Capital(node.Describe());
        var lines = new List<string>();
        if (node.Kind == PauseKind.Specialist)
        {
            var controls = new SpecialistControls(dataFolder, repositoryKey, landedWork);
            var move = controls.Pause(repository, node.Name);
            if (move.Refusal is { } why && !move.Standing.Paused)
            {
                return PauseMove.Refused(why);
            }

            lines.Add($"{described} is paused.");
        }
        else
        {
            lines.Add(pauses.Pause(repository, node) ? $"{described} is paused." : $"{described} was already paused.");
        }

        if (node.Kind is PauseKind.Repository or PauseKind.Plan)
        {
            pauses.Abort(repository, node);
        }

        // Every process is found before any is ended, so that one which goes with another is still seen to.
        var drivers = new List<(string Id, TaskOwner? Owner)>();
        var others = new List<TaskOwner>();
        var under = Under(node, finished: true);
        // Under the node, though its log cannot be read. Only these two targets can know it: whose plan or
        // Specialist such a task is cannot be told.
        var unread = new HashSet<string>();
        foreach (var id in _tasks.Archive.TaskIds())
        {
            var driver = TaskLock.Driver(Folder(id));
            var known = under.Any(t => t.Id == id);
            if (!known && (node.Kind == PauseKind.Repository || node == PauseNode.Task(id)) && _tasks.Read(id) is null)
            {
                unread.Add(id);
            }

            if (known || unread.Contains(id))
            {
                drivers.Add((id, driver));
            }
            else if (driver is not null)
            {
                others.Add(driver);
            }
        }

        var aborted = TurnsUnder(node).ToList();
        var turns = aborted.Select(t => (t.Whose, t.Folder, Owner: TaskLock.Driver(t.Folder))).ToList();
        foreach (var (_, folder) in TurnsUnder(PauseNode.Repository))
        {
            if (!aborted.Exists(t => t.Folder == folder) && TaskLock.Driver(folder) is { } holder)
            {
                others.Add(holder);
            }
        }

        if (server is { } serving)
        {
            others.Add(new TaskOwner(serving, null));
        }

        var failed = false;
        foreach (var (whose, folder, owner) in turns)
        {
            var gone = false;
            try
            {
                (gone, var left, var faulty) = End(folder, owner, others, $"{Capital(whose)}'s turn", lines);
                failed |= faulty;
                foreach (var one in left)
                {
                    failed = true;
                    lines.Add($"{Capital(whose)}'s turn: process {one.ProcessId} could not be ended.");
                }

                if (!gone || (owner is null && !TaskLock.Aborting(folder)))
                {
                    continue;
                }

                var wakes = folder == DeskRoom.Folder(dataFolder, repositoryKey);
                if (new ConversationHost(null, time).Cut(folder, wakes))
                {
                    lines.Add($"{Capital(whose)}'s turn: cut.");
                }

                TaskLock.ForgetAborting(folder);
            }
            catch (Exception e) when (Unusable(e))
            {
                failed = true;
                lines.Add($"{Capital(whose)}'s turn: {(gone ? "ended, but not recorded as cut" : "not ended")}: {e.Message}");
            }
        }

        var ended = new HashSet<string>();
        foreach (var (id, owner) in drivers)
        {
            if (owner is not null)
            {
                ended.Add(id);
            }

            var gone = false;
            try
            {
                (gone, var left, var faulty) = End(Folder(id), owner, others, $"task {id}", lines);
                failed |= faulty;
                foreach (var one in left)
                {
                    failed = true;
                    lines.Add($"task {id}: process {one.ProcessId} could not be ended.");
                }

                if (unread.Contains(id))
                {
                    // The mark End left says, once the log is mended, that its driver did not die.
                    failed = true;
                    var done = owner is not null && gone ? "driver ended, but " : "";
                    lines.Add($"task {id}: {done}not recorded as paused, as its log cannot be read.");
                }
                // One no process drove is recorded below.
                else if (owner is not null && gone && Record(id, cut: true) is { } line)
                {
                    lines.Add($"task {id}: {line}");
                }
            }
            catch (Exception e) when (Unusable(e))
            {
                failed = true;
                lines.Add($"task {id}: {(gone ? "ended, but not recorded as paused" : "not ended")}: {e.Message}");
            }
        }

        foreach (var (id, state) in Under(node))
        {
            if (ended.Contains(id) || state is not { Outcome: TaskOutcome.Running, WaitsOnAnswers: false })
            {
                continue;
            }

            try
            {
                if (!SetAside(id, state) && Record(id) is { } line)
                {
                    lines.Add($"task {id}: {line}");
                }
            }
            catch (Exception e) when (Unusable(e))
            {
                failed = true;
                lines.Add($"task {id}: not recorded as paused: {e.Message}");
            }
        }

        return new(null, lines, failed);
    }

    /// <summary><see cref="Abort"/> as asked from the server's page, which runs in the server and must not end it.</summary>
    public PauseMove AbortInServer(PauseNode node) => Abort(node, Environment.ProcessId);

    /// <summary>
    /// Ends the process holding a folder, and what an earlier abort of it left running, and keeps what runs still.
    /// </summary>
    /// <returns>
    /// Whether the holder is gone, every process that could not be ended, and whether what an earlier abort left
    /// could not be read, which is added to <paramref name="lines"/>.
    /// </returns>
    private (bool Gone, IReadOnlyList<TaskOwner> Left, bool Faulty) End(
        string folder, TaskOwner? holder, IReadOnlyList<TaskOwner> spared, string whose, List<string> lines)
    {
        var (remembered, fault, writable) = AbortLeft.Read(folder);
        if (fault is not null)
        {
            lines.Add($"{whose}: {fault}");
        }

        var earlier = remembered
            .Where(o => o.ProcessId != holder?.ProcessId && !spared.Any(s => s.ProcessId == o.ProcessId))
            .ToList();

        // One whose start is not known cannot be told from a later process of its id, so it is never ended on that.
        var unsure = earlier.Where(o => o.StartedAt is null && processes.Runs(o)).ToList();
        earlier.RemoveAll(o => o.StartedAt is null);
        if (holder is not null)
        {
            TaskLock.MarkAborting(folder);
            earlier.Insert(0, holder);
        }

        List<TaskOwner> left = [.. earlier.SelectMany(o => processes.End(o, spared)).Concat(unsure).DistinctBy(o => o.ProcessId)];
        if (writable)
        {
            AbortLeft.Write(folder, left);
        }

        return (left.All(o => o.ProcessId != holder?.ProcessId), left, fault is not null);
    }

    /// <summary>Names each task of a repository whose own log cannot be read: its plan and Specialist are not known.</summary>
    private bool NameUnreadable(PauseNode node, List<string> lines)
    {
        if (node.Kind != PauseKind.Repository)
        {
            return false;
        }

        var unread = _tasks.Archive.TaskIds().Where(id => _tasks.Read(id) is null).ToList();
        lines.AddRange(unread.Select(id => $"task {id}: not seen to, as its log cannot be read."));
        return unread.Count > 0;
    }

    /// <summary>The agents under a node, each with the folder its conversation is held in.</summary>
    private IEnumerable<(string Whose, string Folder)> TurnsUnder(PauseNode node)
    {
        if (node.Kind is PauseKind.Repository)
        {
            yield return ("the Desk", DeskRoom.Folder(dataFolder, repositoryKey));
            foreach (var folder in Folders(PlanNoteFile.Folder(dataFolder, repositoryKey)))
            {
                if (Addresses.Parse(Path.GetFileName(folder)) is { Kind: Addresses.Plan } owned)
                {
                    yield return ($"the owner of {owned}", folder);
                }
            }

            foreach (var folder in SpecialistRoom.Folders(dataFolder, repositoryKey))
            {
                yield return ($"the Specialist {Path.GetFileName(folder)}", folder);
            }
        }
        else if (node.Kind == PauseKind.Plan && Addresses.Parse(node.Name) is { } plan)
        {
            yield return ($"the owner of {plan}", OwnerRoom.Folder(dataFolder, repositoryKey, plan));
        }
        else if (TurnFolder(node) is { } folder)
        {
            yield return (node.Describe(), folder);
        }
    }

    private static IEnumerable<string> Folders(string of) => Directory.Exists(of) ? Directory.EnumerateDirectories(of) : [];

    /// <summary>What goes wrong with one task's files, which keeps no other task from being seen to.</summary>
    private static bool Unusable(Exception e) => e is IOException or UnauthorizedAccessException or JsonException or SalonSetupException;

    /// <summary>What became of a task under way: recorded as paused where no process drives it. Null where nothing is to be said.</summary>
    /// <param name="cut">An abort has just ended its driver, which is not a driver that died.</param>
    private string? Record(string id, bool cut = false)
    {
        const string Driven = "still runs to its next safe point.";
        var folder = Folder(id);
        if (TaskLock.Driver(folder) is not null)
        {
            return Driven;
        }

        try
        {
            using var held = TaskLock.Take(folder, id);
            var log = _tasks.Archive.Events(id);
            using var raises = new LettingGo(() => LetGo(folder, log, held));
            var state = TaskState.Fold(log.ReadFrom(0).Events);
            if (state is not { Outcome: TaskOutcome.Running, Finished: false, GivenUp: false, WaitsOnAnswers: false })
            {
                // Nothing to record; the mark goes, so that the next to open it does not take its driver for dead.
                if (cut)
                {
                    held.EndDriving();
                }

                return null;
            }

            // An earlier abort may have set out to end a driver that has only now gone.
            cut |= held.Unfinished && held.Aborted;
            if (!cut && LeftStalled(state))
            {
                return "stalled, and waits on you as before.";
            }

            var seq = Math.Max(state.LastSeq, log.HighestSkippedSeq());
            void Append(TaskEvent e) => log.Append(e with { Seq = ++seq, At = time.GetLocalNow() });

            // As the next one to drive it would have recorded, before the mark that says so is cleared.
            if (!cut && held.Unfinished)
            {
                Append(new DriverDied());
            }

            var holds = pauses.Look(repository, PauseSubject.Task(id, state.Plan, state.Specialist));
            Append(new TaskPaused { Held = [.. holds.Reasons], Aborted = cut });
            held.EndDriving();
            return cut ? "cut, and paused." : "paused; no process was driving it.";
        }
        catch (SalonSetupException e) when (e.Error == SetupError.TaskBusy)
        {
            return Driven;
        }
    }

    private IReadOnlyList<ForkHold> Forked(string taskId) => forks.For(dataFolder, repositoryKey, Root).StoppingTask(taskId, stalls: true);

    /// <summary>
    /// Records a task that no pause holds, and a fork does, as paused for the fork alone, so that it goes on by itself
    /// once no fork holds it: what its log said of the pause no longer stands.
    /// </summary>
    private void KeepFor(string id, IReadOnlyList<ForkHold> holds)
    {
        var folder = Folder(id);
        using var held = TaskLock.Take(folder, id);
        var log = _tasks.Archive.Events(id);
        using var raises = new LettingGo(() => LetGo(folder, log, held));
        var state = TaskState.Fold(log.ReadFrom(0).Events);
        if (state is not { Finished: false, GivenUp: false, Outcome: TaskOutcome.Paused or TaskOutcome.Running } || state.PausedForForks)
        {
            return;
        }

        IReadOnlyList<string> named = [.. holds.Select(hold => hold.Fork.Put.Id)];
        log.Append(new TaskPaused { Held = named, Forks = named, Seq = Math.Max(state.LastSeq, log.HighestSkippedSeq()) + 1, At = time.GetLocalNow() });
    }

    /// <summary>
    /// Records the raises kept while the task was held, and lets it go under the gate so that none is kept in between.
    /// A task stopped at its bound keeps them for a holder that drives it on.
    /// </summary>
    private void LetGo(string folder, EventStore log, TaskLock held)
    {
        var kept = new KeptReplies(folder);
        using (kept.Gate())
        {
            var state = TaskState.Fold(log.ReadFrom(0).Events);
            var seq = Math.Max(state.LastSeq, log.HighestSkippedSeq());
            foreach (var raise in state.StoppedAtBound ? [] : kept.PendingRaises(state))
            {
                var record = state.Raise(raise.Tokens, raise.By, raise.KeptAs) with { Seq = ++seq, At = time.GetLocalNow() };
                log.Append(record);
                state = state.Apply(record);
            }

            held.Dispose();
        }
    }

    private sealed class LettingGo(Action letGo) : IDisposable
    {
        public void Dispose() => letGo();
    }

    /// <summary>
    /// Lifts the node's own pause and no other, then starts each task under it that is paused or stalled and that no
    /// other pause holds. Refused while a parent is paused.
    /// </summary>
    /// <param name="start">
    /// Starts a process of its own for a task, one that lifts no pause. Returns once that has the task in hand, or
    /// with why it has not.
    /// </param>
    public async Task<PauseMove> ResumeAsync(PauseNode node, Func<string, Task<(bool Done, string Message)>> start)
    {
        var holds = pauses.Look(repository, Subject(node));
        if (holds.ResumeRefusal is { } parent)
        {
            return PauseMove.Refused(parent);
        }

        // Before the task's own pause is lifted, as its driver refuses it.
        if (node.Kind == PauseKind.Task && Forked(node.Name) is { Count: > 0 } holding)
        {
            return PauseMove.Refused($"Task '{node.Name}' is not resumed. {ForkHoldWords.HeldBy(holding)}");
        }

        var described = Capital(node.Describe());
        var lines = new List<string>();
        if (node.Kind == PauseKind.Specialist)
        {
            var move = new SpecialistControls(dataFolder, repositoryKey, landedWork).Resume(repository, node.Name);

            // Resumed again, so that a task the first resume could not start is tried again.
            if (move.Refusal is { } why && move.Standing is not { Active: true, Paused: false })
            {
                return PauseMove.Refused(why);
            }

            lines.Add(move.Refusal is null ? $"{described} is resumed." : $"{described} was not paused.");
        }
        else
        {
            lines.Add(pauses.Resume(repository, node) ? $"{described} is resumed." : $"{described} was not paused.");
        }

        var failed = NameUnreadable(node, lines);
        foreach (var (id, state) in Under(node))
        {
            if (state.Outcome is not (TaskOutcome.Paused or TaskOutcome.Running))
            {
                continue;
            }

            (bool Done, string Message) started;
            try
            {
                var stalled = state is { Outcome: TaskOutcome.Running, WaitsOnAnswers: false } && TaskLock.Driver(Folder(id)) is null;
                if ((state.Outcome != TaskOutcome.Paused && !stalled) || SetAside(id, state))
                {
                    continue;
                }

                if (stalled && LeftStalled(state))
                {
                    lines.Add($"task {id}: stalled, and waits on you as before.");
                    continue;
                }

                var held = pauses.Look(repository, PauseSubject.Task(id, state.Plan, state.Specialist));
                if (held.Held)
                {
                    lines.Add(held.Own
                        ? $"task {id}: stays paused, as it was paused by itself."
                        : $"task {id}: stays paused, held by {string.Join(" and ", held.Parents.Select(p => p.Describe()))}.");
                    continue;
                }

                if (Forked(id) is { Count: > 0 } forked)
                {
                    KeepFor(id, forked);
                    lines.Add($"task {id}: stays paused. {ForkHoldWords.HeldBy(forked)}");
                    continue;
                }

                started = await start(id);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                started = (false, e.Message);
            }

            failed |= !started.Done;
            lines.Add(started.Done ? $"task {id}: under way." : $"task {id}: not resumed: {started.Message}");
        }

        return new(null, lines, failed);
    }

    /// <summary>The tasks under a node whose logs do not say they are over. A Desk and an owner have none.</summary>
    private List<(string Id, TaskState State)> Under(PauseNode node, bool finished = false)
    {
        var under = new List<(string, TaskState)>();
        if (node.Kind is PauseKind.Desk or PauseKind.Owner)
        {
            return under;
        }

        foreach (var id in node.Kind == PauseKind.Task ? [node.Name] : _tasks.Archive.TaskIds())
        {
            // A finished task's driver may still be at work, as on the checks of its plan's branch.
            if (_tasks.Read(id) is { } state && (finished || state is { Finished: false, GivenUp: false })
                && node.Kind switch
                {
                    PauseKind.Plan => state.Plan == node.Name,
                    PauseKind.Specialist => string.Equals(state.Specialist, node.Name, StringComparison.OrdinalIgnoreCase),
                    _ => true,
                })
            {
                under.Add((id, state));
            }
        }

        return under;
    }

    /// <summary>A plan's task that its plan no longer waits for.</summary>
    private bool SetAside(string id, TaskState task)
    {
        if (Addresses.Parse(task.Plan) is not { } plan)
        {
            return false;
        }

        var state = new PlanLog(Root, plan).State();
        return state.Declined is not null
            || state.Tasks.Any(t => t.TaskId == id && (t.Dropped || t.Discarded || t.Merged is not null));
    }

    /// <summary><see cref="TaskView.LeftStalled"/>, of a task no process drives.</summary>
    private static bool LeftStalled(TaskState state) => state.DiedSinceStep;

    private PauseSubject Subject(PauseNode node)
    {
        switch (node.Kind)
        {
            case PauseKind.Repository: return PauseSubject.Repository;
            case PauseKind.Desk: return PauseSubject.Desk;
            case PauseKind.Owner: return PauseSubject.Owner(node.Name);
            case PauseKind.Specialist: return PauseSubject.Specialist(node.Name);
            case PauseKind.Plan: return PauseSubject.Plan(node.Name);
            default:
                var state = _tasks.Read(node.Name);
                return PauseSubject.Task(node.Name, state?.Plan, state?.Specialist);
        }
    }

    private string Folder(string taskId) => Path.Combine(Driver.TasksDirectory(Root), taskId);

    private string? TurnFolder(PauseNode node) => node.Kind switch
    {
        PauseKind.Desk => DeskRoom.Folder(dataFolder, repositoryKey),
        PauseKind.Owner when Addresses.Parse(node.Name) is { } plan => OwnerRoom.Folder(dataFolder, repositoryKey, plan),
        PauseKind.Specialist => SpecialistRoom.Folder(dataFolder, repositoryKey, node.Name),
        _ => null,
    };

    private static string Capital(string text) => $"{char.ToUpperInvariant(text[0])}{text[1..]}";
}

public sealed class PauseMovesFactory(
    ISourceControl sourceControl, TaskArchiveFactory archives, PausesMaker pauses, TimeProvider time, LandedWork landedWork,
    IProcessEnder processes, ForkHoldsFactory forks)
{
    /// <summary>The moves of the repository that holds <paramref name="folder"/>, listed on the machine or not.</summary>
    public PauseMoves For(string dataFolder, string folder)
    {
        var repository = SourceRepositories.OpenOrThrow(sourceControl, folder);
        var root = Path.GetFullPath(repository.MainRootFolder);
        var listed = new RepositoryList(dataFolder, sourceControl).Read().ToList();
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        // The key finds only the turns under way, which a repository that is not listed has none of.
        var key = listed.FirstOrDefault(r => string.Equals(Path.GetFullPath(r.Path), root, comparison))?.Key
            ?? RepositoryList.KeyFor(Path.GetFileName(root), listed.Select(r => r.Key));
        return For(dataFolder, repository, key);
    }

    public PauseMoves For(string dataFolder, IRepository repository, string key) =>
        new(repository, key, dataFolder, pauses(dataFolder), archives, time, landedWork, processes, forks);
}
