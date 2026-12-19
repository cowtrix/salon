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

/// <summary>
/// Pauses and resumes the nodes of one repository (SAL-CN-15), and says which node a person's words name. The
/// command and the page both go through here.
/// </summary>
public sealed class PauseMoves(
    IRepository repository, string repositoryKey, string dataFolder, IPauses pauses, TaskArchiveFactory archives, TimeProvider time, LandedWork landedWork,
    IProcessEnder processes)
{
    private readonly TaskStates _tasks = new(repository.MainRootFolder, archives);

    private string Root => repository.MainRootFolder;

    /// <summary>
    /// The node the words name: a task's id or address, a plan's address, a Specialist's name, <c>repository</c>,
    /// <c>desk</c>, or <c>owner</c> and a plan's address. A task that is finished, and a plan that is not approved,
    /// is finished or is declined, is no target.
    /// </summary>
    public (PauseNode? Node, string? Refusal) Resolve(IReadOnlyList<string> words)
    {
        if (words is ["owner", var of])
        {
            return Addresses.Parse(of) is { Kind: Addresses.Plan } owned
                ? PlanRefusal(owned) is { } why ? (null, why) : (PauseNode.Owner(owned.ToString()), null)
                : (null, $"'{of}' is not a plan's address.");
        }

        if (words is not [var word])
        {
            return (null, "Name one target: a task, a plan, a Specialist, repository, desk, or owner and a plan's address.");
        }

        var named = new List<(PauseNode Node, string? Refusal)>();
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
            named.Add((PauseNode.Plan(plan.ToString()), PlanRefusal(plan)));
        }
        else
        {
            var id = Addresses.Parse(word) is { } address ? _tasks.Archive.TaskIdOf(address)
                : _tasks.Archive.TaskIds().FirstOrDefault(t => t == word);
            if (id is not null)
            {
                var finished = _tasks.Read(id) is { } state && (state.Finished || state.GivenUp);
                named.Add((PauseNode.Task(id), finished ? $"Task '{id}' is finished." : null));
            }
        }

        return named switch
        {
            [var only] => only.Refusal is { } why ? (null, why) : (only.Node, null),
            [] => (null, $"'{word}' names no task, plan or Specialist of this repository."),
            _ => (null, $"'{word}' names both {string.Join(" and ", named.Select(n => n.Node.Describe()))}, so it is not clear which is meant."),
        };
    }

    private string? PlanRefusal(Address plan)
    {
        var documents = PlanFiles.PathsOf(Root, plan);
        var state = new PlanLog(Root, plan).State();
        return state.Declined is not null ? $"Plan {plan} is declined."
            : documents.Any(PlanFiles.IsFinished) ? $"Plan {plan} is finished."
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
            if (move.Refusal is { } why)
            {
                return PauseMove.Refused(why);
            }

            lines.Add($"{described} is paused.");
        }
        else
        {
            lines.Add(pauses.Pause(repository, node) ? $"{described} is paused." : $"{described} was already paused.");
        }

        if (TurnFolder(node) is { } turn && TaskLock.Driver(turn) is not null)
        {
            lines.Add("The turn it is taking now runs to its end.");
        }

        var failed = false;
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
    /// the pause stays, and aborting again tries again.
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
        var drivers = new List<(string Id, TaskOwner Owner)>();
        var others = new List<TaskOwner>();
        var under = Under(node, finished: true);
        foreach (var id in _tasks.Archive.TaskIds())
        {
            if (TaskLock.Driver(Folder(id)) is { } driver)
            {
                if (under.Any(t => t.Id == id))
                {
                    drivers.Add((id, driver));
                }
                else
                {
                    others.Add(driver);
                }
            }
        }

        var turns = new List<(string Whose, string Folder, TaskOwner Owner)>();
        var aborted = TurnsUnder(node).ToList();
        foreach (var (whose, folder) in TurnsUnder(PauseNode.Repository))
        {
            if (TaskLock.Driver(folder) is not { } holder)
            {
                continue;
            }

            if (aborted.Exists(t => t.Folder == folder))
            {
                turns.Add((whose, folder, holder));
            }
            else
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
            if (!processes.End(owner, others))
            {
                failed = true;
                lines.Add($"{Capital(whose)}'s turn: process {owner.ProcessId} could not be ended.");
                continue;
            }

            try
            {
                var wakes = folder == DeskRoom.Folder(dataFolder, repositoryKey);
                if (new ConversationHost(null, time).Cut(folder, wakes))
                {
                    lines.Add($"{Capital(whose)}'s turn: cut.");
                }
            }
            catch (Exception e) when (Unusable(e))
            {
                failed = true;
                lines.Add($"{Capital(whose)}'s turn: ended, but not recorded as cut: {e.Message}");
            }
        }

        var ended = new HashSet<string>();
        foreach (var (id, owner) in drivers)
        {
            ended.Add(id);
            if (!processes.End(owner, others))
            {
                failed = true;
                lines.Add($"task {id}: process {owner.ProcessId} could not be ended.");
                continue;
            }

            try
            {
                if (Record(id, cut: true) is { } line)
                {
                    lines.Add($"task {id}: {line}");
                }
            }
            catch (Exception e) when (Unusable(e))
            {
                failed = true;
                lines.Add($"task {id}: ended, but not recorded as paused: {e.Message}");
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

            // The folder of one Specialist, without its name, is where all of them are.
            var specialists = Path.GetDirectoryName(SpecialistRoom.Folder(dataFolder, repositoryKey, "any"))!;
            foreach (var folder in Folders(specialists))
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

            if (!cut && LeftStalled(state))
            {
                return "stalled, and waits on you as before.";
            }

            var seq = state.LastSeq;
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

        var described = Capital(node.Describe());
        var lines = new List<string>();
        if (node.Kind == PauseKind.Specialist)
        {
            var move = new SpecialistControls(dataFolder, repositoryKey, landedWork).Resume(repository, node.Name);
            if (move.Refusal is { } why)
            {
                return PauseMove.Refused(why);
            }

            lines.Add($"{described} is resumed.");
        }
        else
        {
            lines.Add(pauses.Resume(repository, node) ? $"{described} is resumed." : $"{described} was not paused.");
        }

        var failed = false;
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
    private static bool LeftStalled(TaskState state) => state is { DiedSinceStep: true, Plan: not null };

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
    IProcessEnder processes)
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
        new(repository, key, dataFolder, pauses(dataFolder), archives, time, landedWork, processes);
}
