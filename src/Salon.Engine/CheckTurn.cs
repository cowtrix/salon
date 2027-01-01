using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Salon.Engine;

/// <summary>
/// One run's turn at a check that never runs beside another run of itself: one run at a time for each repository and
/// check name, across every process on the machine. State is one small file in salon's data folder, changed under the
/// resource queue's lock. Of the entries for a repository's check the first holds the turn, and the rest have it in the
/// order written: runs that work for the head of a merge queue before the others, and each of the two kinds in the order
/// asked. An entry is dropped, by whoever next changes the file, once its process has gone and so has the command it
/// recorded.
/// </summary>
/// <param name="dataFolder">Salon's data folder; without one no turn is taken.</param>
/// <param name="waiting">Called once if the turn has to be waited for.</param>
/// <param name="had">Called once a turn that was waited for is held.</param>
internal sealed class CheckTurn(string? dataFolder, Action? waiting = null, Action? had = null, TimeSpan? lockWait = null) : IDisposable
{
    public const string FileName = "check-turns.json";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private string? _held;

    /// <summary>Waits for the turn and keeps it until this is disposed of; nothing where it is held already. Cancelling leaves the line.</summary>
    /// <param name="head">As <see cref="ResourceRequest.Head"/>, asked for as long as the turn is waited for.</param>
    public async Task TakeAsync(string repositoryRoot, string check, Func<bool> head, CancellationToken cancel)
    {
        if (dataFolder is null || _held is not null)
        {
            return;
        }

        cancel.ThrowIfCancellationRequested();
        using var self = Process.GetCurrentProcess();
        // Given an id each time it joins the line.
        var entry = new Entry("", Driver.RepositoryKey(repositoryRoot), check, self.Id, ProcessIdentity.StartOf(self), null, null);
        var waited = false;
        var joined = false;
        // The runs in the file when this one joined, which all asked before it. Kept here and not in the file, so that
        // an older salon, which drops `head` from every entry it rewrites, loses nothing of the order asked.
        var earlier = new HashSet<string>();
        var wasHead = false;
        try
        {
            while (true)
            {
                bool? first = null;
                // Asked before the lock is taken: the answer reads another file and looks at processes.
                var isHead = head();
                wasHead |= isHead;
                try
                {
                    first = Change(entries =>
                    {
                        var mine = entries.FindIndex(e => e.Id == entry.Id);
                        if (mine < 0)
                        {
                            // Not in the line yet, or dropped as though its process had gone: it asks from the back. Never
                            // under an id it had before: the runs that asked after that one still count it as earlier, and
                            // two runs that each count the other so can give the first place up to each other without end.
                            entry = entry with { Id = Guid.NewGuid().ToString("N") };
                            earlier = [.. entries.Select(e => e.Id)];
                            mine = entries.Count;
                            entries.Add(entry);
                            joined = true;
                        }

                        // Held against what the file has, so what an older salon's rewrite dropped is written back.
                        entries[mine] = entries[mine] with { Head = isHead };
                        if (wasHead)
                        {
                            Place(entries, mine, earlier);
                        }

                        return entries.First(entry.SharesLine).Id == entry.Id;
                    });
                }
                catch (ResourceQueueBusyException)
                {
                    // The place is kept, or not yet taken: the next poll tries again.
                }

                if (first == true)
                {
                    break;
                }

                if (first == false && !waited)
                {
                    waited = true;
                    waiting?.Invoke();
                }

                await Task.Delay(ResourceQueue.DefaultPoll, cancel).ConfigureAwait(false);
            }
        }
        catch
        {
            if (joined)
            {
                Leave(entry.Id);
            }

            throw;
        }

        _held = entry.Id;
        if (waited)
        {
            had?.Invoke();
        }
    }

    /// <summary>Records the command run under the turn, so that the turn outlives a killed owner for as long as the command runs.</summary>
    public void Attach(Process command)
    {
        if (_held is not { } id)
        {
            return;
        }

        var (processId, startedAt) = (command.Id, ProcessIdentity.StartOf(command));
        QueueFiles.Patiently(() => Change(entries =>
        {
            var at = entries.FindIndex(e => e.Id == id);
            if (at >= 0)
            {
                entries[at] = entries[at] with { CommandProcessId = processId, CommandStartedAt = startedAt };
            }

            return true;
        }));
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _held, null) is { } id)
        {
            Leave(id);
        }
    }

    private void Leave(string id)
    {
        try
        {
            QueueFiles.Patiently(() => Change(entries => entries.RemoveAll(e => e.Id == id) > 0));
        }
        catch (ResourceQueueException)
        {
            // The file would not let go of it; the owner's process ending drops it.
        }
    }

    /// <summary>
    /// Moves the entry of a run that is or has been a head to where it now belongs in its line: a head behind the first
    /// entry and the heads that asked before it, any other run behind every head and every run that asked before it.
    /// The first entry holds the turn by its place alone, to an older salon too, so nothing is put before it. A run that
    /// stopped being a head may find itself first before it has looked again: it has not begun, and gives the place up.
    /// </summary>
    /// <param name="earlier">The ids of the runs that asked before this one.</param>
    private static void Place(List<Entry> entries, int mine, IReadOnlySet<string> earlier)
    {
        var self = entries[mine];
        var first = entries.FindIndex(self.SharesLine) == mine;
        if (first && self.Head)
        {
            return;
        }

        entries.RemoveAt(mine);
        var ahead = entries.FindLastIndex(e => self.SharesLine(e)
            && (self.Head ? e.Head && earlier.Contains(e.Id) : e.Head || earlier.Contains(e.Id)));
        entries.Insert(ahead >= 0 ? ahead + 1 : first ? mine : entries.FindIndex(self.SharesLine) + 1, self);
    }

    // Away from Windows a killed driver's command can live on, and is still a run of the check.
    private static bool Wanted(Entry entry) =>
        ProcessIdentity.IsAlive(entry.ProcessId, entry.StartedAt)
        || entry.CommandProcessId is { } command && ProcessIdentity.IsAlive(command, entry.CommandStartedAt);

    /// <summary>Under the lock: reads the file, drops what has gone, lets <paramref name="change"/> alter it, and writes it if it differs.</summary>
    private T Change<T>(Func<List<Entry>, T> change)
    {
        var path = Path.Combine(dataFolder!, FileName);
        try
        {
            Directory.CreateDirectory(dataFolder!);
            using var held = QueueFiles.Hold(dataFolder!, $"Another salon is changing the checks' turns at {path}. Try again.", lockWait);
            var before = QueueFiles.Read(path);
            List<Entry> entries = before is null ? [] : Read(path, before);
            entries.RemoveAll(e => !Wanted(e));
            var result = change(entries);
            var after = JsonSerializer.Serialize(new Document(entries), Json) + "\n";
            if (after != before)
            {
                QueueFiles.Replace(path, after);
            }

            return result;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new ResourceQueueException($"The checks' turns at {path} could not be changed: {e.Message}");
        }
    }

    private static List<Entry> Read(string path, string text)
    {
        try
        {
            if (JsonSerializer.Deserialize<Document>(text, Json)?.Turns is { } turns
                && turns.All(e => e is { Id.Length: > 0, Repository: not null, Check: not null, ProcessId: > 0 }))
            {
                return turns;
            }
        }
        catch (JsonException)
        {
        }

        throw new ResourceQueueException($"The checks' turns at {path} cannot be understood. Mend the file or delete it.");
    }

    /// <summary>A turn held or waited for, as written in the file.</summary>
    /// <param name="Repository">The repository's key, from where its main root is.</param>
    private sealed record Entry(
        string Id,
        string Repository,
        string Check,
        int ProcessId,
        DateTimeOffset? StartedAt,
        int? CommandProcessId,
        DateTimeOffset? CommandStartedAt,
        // Written by the run itself while it waits: an older salon drops it from every entry it rewrites.
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool Head = false)
    {
        /// <summary>Whether the two wait for one turn: the same check of the same repository.</summary>
        public bool SharesLine(Entry other) => Repository == other.Repository && Check == other.Check;
    }

    private sealed record Document(List<Entry>? Turns);
}
