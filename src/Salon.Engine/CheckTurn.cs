using System.Diagnostics;
using System.Text.Json;

namespace Salon.Engine;

/// <summary>
/// One run's turn at a check that never runs beside another run of itself: one run at a time for each repository and
/// check name, across every process on the machine, in the order asked. State is one small file in salon's data folder,
/// changed under the resource queue's lock. Of the entries for a repository's check the first holds the turn. An entry
/// is dropped, by whoever next changes the file, once its process has gone and so has the command it recorded.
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
    public async Task TakeAsync(string repositoryRoot, string check, CancellationToken cancel)
    {
        if (dataFolder is null || _held is not null)
        {
            return;
        }

        cancel.ThrowIfCancellationRequested();
        using var self = Process.GetCurrentProcess();
        var entry = new Entry(Guid.NewGuid().ToString("N"), Driver.RepositoryKey(repositoryRoot), check, self.Id, ProcessIdentity.StartOf(self), null, null);
        var waited = false;
        var joined = false;
        try
        {
            while (true)
            {
                bool? first = null;
                try
                {
                    // An entry dropped as though its process had gone is added again, at the back.
                    first = Change(entries =>
                    {
                        if (entries.All(e => e.Id != entry.Id))
                        {
                            entries.Add(entry);
                            joined = true;
                        }

                        return entries.First(e => e.Repository == entry.Repository && e.Check == entry.Check).Id == entry.Id;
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
            var before = File.Exists(path) ? File.ReadAllText(path) : null;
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
        DateTimeOffset? CommandStartedAt);

    private sealed record Document(List<Entry>? Turns);
}
