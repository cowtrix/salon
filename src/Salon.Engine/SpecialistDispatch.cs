using System.Text;
using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>A task a Specialist dispatches: everything its start needs, under the id it was given before anything ran.</summary>
public sealed record SpecialistStart(string TaskId, string Specialist, string Description, string Workflow, bool NewConcept);

/// <summary>
/// How a dispatch reaches the task starts salon has, each in a process of its own in the installed program. Each
/// answers once the task is under way, or with why nothing was started.
/// </summary>
public sealed record SpecialistLaunching(
    Func<SpecialistStart, CancellationToken, Task<(bool Done, string Message)>> Start,
    Func<string, CancellationToken, Task<(bool Done, string Message)>> Resume,
    Func<string, string, CancellationToken, Task<(bool Done, string Message)>> Retry);

/// <summary>
/// The tasks one Specialist starts on its own. A dispatch is known by a key the Specialist chooses, and the task id
/// that key stands for is written down on the machine before anything is launched. So a repeat of it, or a try after
/// an interrupted one, finds or starts that task and never a second one. What may start is the start's own to check:
/// a refused start makes nothing and numbers nothing.
/// </summary>
/// <param name="folder">Where the Specialist's records are kept on this machine.</param>
/// <param name="unable">Why the Specialist may set nothing going now, or null. A paused or archived one resumes no task.</param>
/// <param name="untold">
/// The posts of the project board that the Specialist has yet to be told, or null; what it answers counts as told.
/// Asked only where a task would be started, never for one that is resumed or already started.
/// </param>
internal sealed class SpecialistDispatch(
    string folder, string name, IRepository repository, SpecialistLaunching? launching, TimeProvider time, Func<string?> unable, Func<string?> untold)
{
    public const string RecordFile = "dispatches.jsonl";
    private const string LockFile = "dispatches.lock";
    private const int KeyLimit = 100;

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private sealed record Recorded(string Key, string TaskId, string Description, string Workflow, bool NewConcept);

    public async Task<(bool Done, string Message)> DispatchAsync(string key, string description, string workflow, bool newConcept, CancellationToken cancellationToken)
    {
        key = key.Trim();
        description = description.ReplaceLineEndings("\n").Trim();
        workflow = workflow.Trim();
        if (key.Length is 0 or > KeyLimit)
        {
            return (false, $"Give the dispatch a key of 1 to {KeyLimit} characters, and give the same one when you try it again.");
        }

        if (description.Length == 0 || workflow.Length == 0)
        {
            return (false, "Say what the task is to do and which workflow runs it.");
        }

        if (launching is null)
        {
            return (false, "Nothing here can start a task.");
        }

        Directory.CreateDirectory(folder);
        FileStream held;
        try
        {
            held = new FileStream(Path.Combine(folder, LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            return (false, "Another dispatch of yours is under way. Try again when it has answered.");
        }

        using (held)
        {
            var recorded = Read().LastOrDefault(r => r.Key == key);
            var wanted = new Recorded(key, recorded?.TaskId ?? NewTaskId(), description, workflow, newConcept);
            if (recorded is not null)
            {
                var directory = Path.Combine(Driver.TasksDirectory(repository.MainRootFolder), recorded.TaskId);
                if (State(recorded.TaskId) is { TaskBranch: not null } state)
                {
                    if (recorded != wanted)
                    {
                        return (false, $"The key '{key}' already started task {recorded.TaskId} with another brief. Give a new dispatch a new key.");
                    }

                    // Started and then cut off: the log says where it stands, and resuming carries it on from there.
                    if (state is { Outcome: TaskOutcome.Running, Finished: false, GivenUp: false, WaitsOnAnswers: false } && TaskLock.DriverGone(directory))
                    {
                        if (unable() is { } barred)
                        {
                            return (false, barred);
                        }

                        var (resumed, why) = await launching.Resume(recorded.TaskId, cancellationToken);
                        return (resumed, resumed
                            ? $"Task {recorded.TaskId} had stopped part way and is resumed."
                            : $"Task {recorded.TaskId} had stopped part way and could not be resumed: {why}");
                    }

                    return (true, $"Already dispatched. {Line(recorded.TaskId, state)}");
                }

                if (File.Exists(Path.Combine(directory, TaskLock.LockFile)) && !TaskLock.DriverGone(directory))
                {
                    return (false, $"Task {recorded.TaskId} is being started. Try again shortly.");
                }
            }

            if (untold() is { } posts)
            {
                return (false, SpecialistAgent.Untold(posts));
            }

            if (recorded != wanted)
            {
                Write(wanted);
            }

            var (done, message) = await launching.Start(new(wanted.TaskId, name, description, workflow, newConcept), cancellationToken);
            return State(wanted.TaskId) is { TaskBranch: not null } started
                ? (true, $"Dispatched. {Line(wanted.TaskId, started)}")
                : (false, done ? $"Task {wanted.TaskId} is not recorded as started yet. Try the same key again shortly." : message);
        }
    }

    /// <summary>
    /// Sets each recorded dispatch against its task: one that stopped part way is resumed, and each is said as it
    /// stands. None is started here: a start may have been refused, and the same key starts it. Empty where there is none.
    /// </summary>
    public async Task<string> ReconcileAsync(CancellationToken cancellationToken)
    {
        var lines = new List<string>();
        foreach (var recorded in Read().GroupBy(r => r.Key).Select(g => g.Last()).ToList())
        {
            var directory = Path.Combine(Driver.TasksDirectory(repository.MainRootFolder), recorded.TaskId);
            if (State(recorded.TaskId) is not { TaskBranch: not null } state)
            {
                lines.Add($"- key '{recorded.Key}': no task is recorded as started. The same key starts it.");
                continue;
            }

            if (launching is not null && unable() is null
                && state is { Outcome: TaskOutcome.Running, Finished: false, GivenUp: false, WaitsOnAnswers: false } && TaskLock.DriverGone(directory))
            {
                await launching.Resume(recorded.TaskId, cancellationToken);
                state = State(recorded.TaskId) ?? state;
            }

            lines.Add($"- key '{recorded.Key}': {Line(recorded.TaskId, state)}");
        }

        return string.Join('\n', lines);
    }

    /// <summary>The Specialist's own tasks and where each stands.</summary>
    public string Own()
    {
        var lines = TaskArchive.OfMain(repository).TaskIds()
            .Select(id => (Id: id, State: State(id)))
            .Where(t => string.Equals(t.State?.Specialist, name, StringComparison.OrdinalIgnoreCase))
            .Select(t => $"- {Line(t.Id, t.State!)}")
            .ToList();
        return lines.Count == 0 ? "You have dispatched no task." : string.Join('\n', lines);
    }

    private string Line(string taskId, TaskState state)
    {
        var directory = Path.Combine(Driver.TasksDirectory(repository.MainRootFolder), taskId);
        var stands =
            state.IsMerged ? "merged"
            : state.GivenUp ? "declined"
            : state.WaitsOnAnswers ? "waits for a person's answer"
            : state.Outcome switch
            {
                TaskOutcome.Running => TaskLock.DriverGone(directory) ? "stopped part way" : "running",
                TaskOutcome.AwaitingGate => "waits for a person at its gate",
                TaskOutcome.Approved => "approved, not merged",
                TaskOutcome.Escalated => "escalated",
                TaskOutcome.BudgetExceeded => state.StepStop ? "stopped at twice its step's estimate" : "stopped for budget",
                TaskOutcome.ProviderLimit => "stopped at the provider's limit",
                TaskOutcome.Paused => "paused",
                _ => state.Outcome.ToString(),
            };
        return $"Task {taskId}{(state.Address is { } address ? $" ({address})" : "")}: {stands}.";
    }

    private TaskState? State(string taskId)
    {
        try
        {
            var log = new EventStore(Path.Combine(Driver.TasksDirectory(repository.MainRootFolder), taskId, "events.jsonl"));
            return TaskState.Fold(log.ReadFrom(0).Events);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    private string NewTaskId() => $"{time.GetLocalNow():yyyyMMdd-HHmm}-dispatch-{Guid.NewGuid().ToString("N")[..8]}";

    private IEnumerable<Recorded> Read()
    {
        var path = Path.Combine(folder, RecordFile);
        if (!File.Exists(path))
        {
            yield break;
        }

        foreach (var line in File.ReadAllText(path).Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            Recorded? read;
            try
            {
                read = JsonSerializer.Deserialize<Recorded>(line, Json);
            }
            catch (JsonException)
            {
                // A line cut short by a crash: it was written before any launch, so no task hangs on it.
                continue;
            }

            if (read is not null)
            {
                yield return read;
            }
        }
    }

    private void Write(Recorded dispatch)
    {
        using var stream = new FileStream(Path.Combine(folder, RecordFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
        // After a line cut short by a crash, this one begins on a line of its own.
        var cut = false;
        if (stream.Length > 0)
        {
            stream.Seek(-1, SeekOrigin.End);
            cut = stream.ReadByte() != '\n';
        }

        stream.Seek(0, SeekOrigin.End);
        stream.Write(Encoding.UTF8.GetBytes($"{(cut ? "\n" : "")}{JsonSerializer.Serialize(dispatch, Json)}\n"));
        stream.Flush(flushToDisk: true);
    }
}
