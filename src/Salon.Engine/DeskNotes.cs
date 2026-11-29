using System.Text;
using System.Text.Json;

namespace Salon.Engine;

/// <summary>One note: its id, the section it sits in, its text and when it was last written.</summary>
public sealed record DeskNote(string Id, string Section, string Text, DateTimeOffset At);

public sealed record DeskNoteLogLine(DateTimeOffset At, string Kind, string Id);

public sealed class DeskNotesException(string message) : Exception(message);

/// <summary>
/// The notes one Desk keeps about its own workflows: sections of short entries, in one file in the Desk's
/// folder (<c>notes.json</c>), and a log of every change beside it (<c>notes.log.jsonl</c>). The store knows
/// nothing of repositories or of the Desk's text. Every change is made under a short lock on the folder,
/// through a pending file moved over the notes, so two writers lose nothing and a failed write leaves the old file.
/// </summary>
public sealed class DeskNotes(string folder, TimeProvider? clock = null)
{
    public const string FileName = "notes.json";
    public const string LogFileName = "notes.log.jsonl";
    public const string Rules = "rules";
    public const string Incidents = "incidents";
    public const string Facts = "facts";

    /// <summary>The sections, in the order they are shown.</summary>
    public static readonly IReadOnlyList<string> Sections = [Rules, Incidents, Facts];

    /// <summary>The longest text of one entry, in characters: a note is a line or two, not an essay.</summary>
    public const int MaxEntryLength = 500;

    /// <summary>The most the texts of the whole file may add up to, in characters: what the standing text can carry without crowding out the rest.</summary>
    public const int MaxTotalLength = 6000;

    /// <summary>The least a bound given to <see cref="Render"/> may be: room for the heading, one line and the notice of a cut.</summary>
    public const int MinRenderLimit = 400;

    /// <summary>How long a change waits for the lock, in total.</summary>
    public static readonly TimeSpan LockWait = TimeSpan.FromSeconds(5);

    /// <summary>The pause between tries for the lock or for the move.</summary>
    public static readonly TimeSpan RetryStep = TimeSpan.FromMilliseconds(25);

    /// <summary>How many times the move over the notes is tried when a reader has the file open.</summary>
    public const int MoveAttempts = 40;

    public const string Heading = "The Desk's own notes (kept by the Desk across tasks; they belong to no task):";

    private static readonly TimeProvider Clock = TimeProvider.System;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private static readonly JsonSerializerOptions LogJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly TimeProvider _clock = clock ?? Clock;

    public string FilePath { get; } = Path.Combine(folder, FileName);

    public string LogPath { get; } = Path.Combine(folder, LogFileName);

    private string LockPath => Path.Combine(folder, "notes.lock");

    private string PendingPath => FilePath + ".pending";

    /// <summary>The entries in the order they are kept, empty when there is no file. A file edited by hand is read as it is.</summary>
    public IReadOnlyList<DeskNote> Read() => ReadFile();

    /// <summary>Adds an entry to a section. Returns its new id.</summary>
    public string Add(string section, string text)
    {
        CheckSection(section);
        text = CheckText(text);
        return Change(list =>
        {
            CheckTotal(list, list.Sum(n => n.Text.Length) + text.Length);
            var id = NewId(list);
            var note = new DeskNote(id, section, text, _clock.GetUtcNow());
            list.Add(note);
            return (id, note, "added");
        });
    }

    /// <summary>Replaces the text of an entry, which keeps its id and section.</summary>
    public void Replace(string id, string text)
    {
        text = CheckText(text);
        Change(list =>
        {
            var at = IndexOf(list, id);
            var before = list.Sum(n => n.Text.Length);
            var total = before - list[at].Text.Length + text.Length;
            if (total > before)
            {
                CheckTotal(list, total);
            }

            var note = list[at] with { Text = text, At = _clock.GetUtcNow() };
            list[at] = note;
            return (id, note, "replaced");
        });
    }

    /// <summary>Removes an entry.</summary>
    public void Remove(string id) =>
        Change(list =>
        {
            var at = IndexOf(list, id);
            var note = list[at];
            list.RemoveAt(at);
            return (id, note, "removed");
        });

    /// <summary>
    /// The entries as plain text under a heading that says they are the Desk's own, section by section in the
    /// order of <see cref="Sections"/>, entries in the order kept. When the whole is longer than
    /// <paramref name="limit"/> characters it is cut after the last entry that fits, and the text ends with a line
    /// saying how many entries are not shown and that the notes file holds them. Nothing is cut without that line.
    /// </summary>
    public string Render(int limit)
    {
        if (limit < MinRenderLimit)
        {
            throw new ArgumentOutOfRangeException(nameof(limit), $"The bound of the rendered notes must be at least {MinRenderLimit}.");
        }

        var notes = ReadFile();
        var ordered = Sections.SelectMany(s => notes.Where(n => n.Section == s)).ToList();
        var full = Compose(ordered, 0);
        if (full.Length <= limit)
        {
            return full;
        }

        for (var shown = ordered.Count - 1; shown > 0; shown--)
        {
            var cut = Compose(ordered.Take(shown).ToList(), ordered.Count - shown);
            if (cut.Length <= limit)
            {
                return cut;
            }
        }

        return Compose([], ordered.Count);
    }

    private static string Compose(List<DeskNote> shown, int hidden)
    {
        var text = new StringBuilder(Heading);
        if (shown.Count == 0 && hidden == 0)
        {
            return text.Append("\n(no notes yet)").ToString();
        }

        string? section = null;
        foreach (var note in shown)
        {
            if (note.Section != section)
            {
                section = note.Section;
                text.Append("\n\n").Append(section).Append(':');
            }

            text.Append("\n- [").Append(note.Id).Append("] ").Append(note.Text.Replace("\n", "\n  "));
        }

        if (hidden > 0)
        {
            text.Append("\n\n(cut to fit: ").Append(hidden).Append(hidden == 1 ? " more entry is" : " more entries are")
                .Append(" not shown; the notes file holds all of them)");
        }

        return text.ToString();
    }

    private static void CheckSection(string section)
    {
        if (!Sections.Contains(section))
        {
            throw new DeskNotesException($"The Desk's notes have no section '{section}'. The sections are {string.Join(", ", Sections)}.");
        }
    }

    private string CheckText(string text)
    {
        text = (text ?? "").Trim();
        if (text.Length == 0)
        {
            throw new DeskNotesException($"A note for the Desk's notes at {FilePath} may not be empty.");
        }

        if (text.Any(c => char.IsControl(c) && c != '\n'))
        {
            throw new DeskNotesException($"A note for the Desk's notes at {FilePath} may not contain a control character other than a newline.");
        }

        if (text.Length > MaxEntryLength)
        {
            throw new DeskNotesException($"A note for the Desk's notes at {FilePath} is {text.Length} characters; one entry may be at most {MaxEntryLength}. Shorten it.");
        }

        return text;
    }

    private void CheckTotal(List<DeskNote> list, int total)
    {
        if (total > MaxTotalLength)
        {
            throw new DeskNotesException(
                $"The Desk's notes at {FilePath} would hold {total} characters; the file may hold at most {MaxTotalLength}. Replace or remove an entry first; nothing is dropped for you.");
        }
    }

    private int IndexOf(List<DeskNote> list, string id)
    {
        var at = list.FindIndex(n => n.Id == id);
        return at >= 0 ? at : throw new DeskNotesException($"The Desk's notes at {FilePath} have no entry '{id}'.");
    }

    private static string NewId(List<DeskNote> list)
    {
        while (true)
        {
            var id = Guid.NewGuid().ToString("N")[..6];
            if (list.All(n => n.Id != id))
            {
                return id;
            }
        }
    }

    private string Change(Func<List<DeskNote>, (string Id, DeskNote Note, string Kind)> change)
    {
        try
        {
            Directory.CreateDirectory(folder);
            using var held = Hold();
            var list = ReadFile().ToList();
            var (id, note, kind) = change(list);
            Write(list);
            AppendLog(kind, note);
            return id;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new DeskNotesException($"The Desk's notes at {FilePath} could not be changed: {e.Message}");
        }
    }

    private List<DeskNote> ReadFile()
    {
        string text;
        try
        {
            // Another process may be replacing the file at this moment.
            using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            text = reader.ReadToEnd();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new DeskNotesException($"The Desk's notes at {FilePath} could not be read: {e.Message}");
        }

        try
        {
            var list = JsonSerializer.Deserialize<Document>(text, Json)?.Entries;
            if (list is null
                || list.Any(n => n is not { Id.Length: > 0, Text.Length: > 0 } || !Sections.Contains(n.Section))
                || list.Select(n => n.Id).Distinct().Count() != list.Count)
            {
                throw new DeskNotesException($"The Desk's notes at {FilePath} cannot be understood. Mend it or delete it.");
            }

            return list;
        }
        catch (JsonException e)
        {
            throw new DeskNotesException($"The Desk's notes at {FilePath} cannot be understood: {e.Message} Mend it or delete it.");
        }
    }

    private FileStream Hold()
    {
        for (var waited = TimeSpan.Zero; ; waited += RetryStep)
        {
            try
            {
                return new FileStream(LockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (waited < LockWait)
            {
                Thread.Sleep(RetryStep);
            }
            catch (IOException)
            {
                throw new DeskNotesException($"Another writer is changing the Desk's notes at {FilePath}. Try again.");
            }
        }
    }

    private void Write(List<DeskNote> list)
    {
        // The pending file has one name, so a stale one is overwritten.
        try
        {
            File.WriteAllText(PendingPath, JsonSerializer.Serialize(new Document(list), Json) + "\n");
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    File.Move(PendingPath, FilePath, overwrite: true);
                    return;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < MoveAttempts)
                {
                    // A reader has the file open for a moment.
                    Thread.Sleep(RetryStep);
                }
            }
        }
        catch
        {
            try
            {
                File.Delete(PendingPath);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // The next change replaces it.
            }

            throw;
        }
    }

    /// <summary>The last <paramref name="count"/> lines of the change log, newest first. No log, or a line that cannot be read, gives nothing for it.</summary>
    public IReadOnlyList<DeskNoteLogLine> ReadChanges(int count)
    {
        string[] lines;
        try
        {
            using var stream = new FileStream(LogPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            lines = reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }

        var changes = new List<DeskNoteLogLine>();
        foreach (var line in lines.Reverse())
        {
            if (changes.Count >= count)
            {
                break;
            }

            try
            {
                if (JsonSerializer.Deserialize<LogLine>(line, LogJson) is { Kind: not null, Id: not null } parsed)
                {
                    changes.Add(new DeskNoteLogLine(parsed.At, parsed.Kind, parsed.Id));
                }
            }
            catch (JsonException)
            {
            }
        }

        return changes;
    }

    private void AppendLog(string kind, DeskNote note)
    {
        var line = JsonSerializer.Serialize(new LogLine(_clock.GetUtcNow(), kind, note.Id, note.Section, note.Text), LogJson);
        File.AppendAllText(LogPath, line + "\n");
    }

    private sealed record Document(List<DeskNote>? Entries);

    private sealed record LogLine(DateTimeOffset At, string Kind, string Id, string Section, string Text);
}
