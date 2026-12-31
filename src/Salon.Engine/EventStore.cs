using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>What <see cref="EventStore.ReadFrom"/> found, and the offset to read from next.</summary>
public sealed record EventRead(IReadOnlyList<TaskEvent> Events, long Offset, string? Problem)
{
    /// <summary>The highest <c>seq</c> on the passable lines skipped; 0 where there is none.</summary>
    public long Skipped { get; init; }
}

/// <summary>An append-only log, one JSON event per line.</summary>
public sealed class EventStore(string path)
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> NeverNull = new();
    private static readonly ConcurrentDictionary<string, int> Opened = new(StringComparer.OrdinalIgnoreCase);
    private const string TaskLogName = "events.jsonl";

    public string Path { get; } = path;

    /// <summary>
    /// A final line cut short by a crash is ignored. A bad line anywhere else is an error. A line of an unknown type
    /// that says <c>"passable":true</c> is skipped.
    /// </summary>
    public IReadOnlyList<TaskEvent> ReadAll()
    {
        if (!File.Exists(Path))
        {
            return [];
        }

        CountOpened();
        var text = File.ReadAllText(Path, Utf8);
        var lines = text.Split('\n');
        var events = new List<TaskEvent>();
        for (var i = 0; i < lines.Length; i++)
        {
            if (lines[i].Length == 0)
            {
                continue;
            }

            try
            {
                events.Add(SalonJson.ParseEvent(lines[i]));
            }
            catch (NotSupportedException) when (SalonJson.IsPassableUnknown(lines[i]))
            {
            }
            catch (JsonException) when (i == lines.Length - 1)
            {
            }
        }

        return events;
    }

    /// <summary>
    /// A last line that has no newline, as <see cref="ReadAll"/> and <see cref="HighestSkippedSeq"/> take it: its
    /// event, or the <c>seq</c> of a passable line of an unknown type, or neither where it is damaged.
    /// </summary>
    internal static (TaskEvent? Event, long Skipped) Unfinished(ReadOnlySpan<byte> tail)
    {
        var line = Utf8.GetString(tail);
        try
        {
            return (SalonJson.ParseEvent(line), 0);
        }
        catch (NotSupportedException) when (SalonJson.IsPassableUnknown(line))
        {
            return (null, SeqOf(line));
        }
        catch (JsonException)
        {
            return (null, 0);
        }
    }

    /// <summary>
    /// The highest <c>seq</c> on the passable lines of an unknown type that <see cref="ReadAll"/> skips; 0 where there
    /// is none, or where a skipped line has no numeric <c>seq</c>. The next event numbered from the log takes a
    /// <c>Seq</c> above this as well as above the events read.
    /// </summary>
    public long HighestSkippedSeq()
    {
        if (!File.Exists(Path))
        {
            return 0;
        }

        CountOpened();
        long highest = 0;
        foreach (var line in File.ReadAllText(Path, Utf8).Split('\n'))
        {
            if (line.Length == 0 || !SalonJson.IsPassableUnknown(line))
            {
                continue;
            }

            highest = Math.Max(highest, SeqOf(line));
        }

        return highest;
    }

    private static long SeqOf(string line)
    {
        using var document = JsonDocument.Parse(line);
        return document.RootElement.TryGetProperty("seq", out var seq) && seq.ValueKind == JsonValueKind.Number && seq.TryGetInt64(out var value) ? value : 0;
    }

    /// <summary>
    /// The events on the complete lines after a byte offset. Never refused by an append in progress, and never
    /// refuses one. A line that cannot be read ends the result, with <see cref="EventRead.Problem"/> set and the
    /// offset left at that line; a passable line of an unknown type is skipped, not a problem. An offset past the end means the log was replaced: the result is empty with
    /// offset 0, to read it again from its start.
    /// </summary>
    public EventRead ReadFrom(long offset)
    {
        byte[] bytes;
        try
        {
            using var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            CountOpened();
            if (stream.Length < offset)
            {
                return new EventRead([], 0, null);
            }

            stream.Seek(offset, SeekOrigin.Begin);
            bytes = new byte[stream.Length - offset];
            stream.ReadExactly(bytes);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return new EventRead([], offset, null);
        }

        return Parsed(bytes, offset);
    }

    /// <summary>The whole log as <see cref="ReadFrom"/> reads it, with the identity of the same bytes; empty where there is no log.</summary>
    internal (string Identity, EventRead Read) ReadIdentified()
    {
        byte[] bytes;
        try
        {
            using var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            CountOpened();
            using var read = new MemoryStream();
            stream.CopyTo(read);
            bytes = read.ToArray();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return ("", new EventRead([], 0, null));
        }

        return (LogIdentity.Of(bytes), Parsed(bytes, 0));
    }

    /// <summary>The complete lines of bytes that begin at <paramref name="offset"/> in a log, as <see cref="ReadFrom"/> gives them.</summary>
    internal static EventRead Parsed(byte[] bytes, long offset)
    {
        var events = new List<TaskEvent>();
        long skipped = 0;
        var start = 0;
        while (Array.IndexOf(bytes, (byte)'\n', start) is var end and >= 0)
        {
            if (end > start)
            {
                string? fault;
                var line = Utf8.GetString(bytes, start, end - start);
                try
                {
                    var parsed = SalonJson.ParseEvent(line);
                    fault = Missing(parsed) is { } name ? $"it has no {name}" : null;
                    if (fault is null)
                    {
                        events.Add(parsed);
                    }
                }
                catch (Exception e) when ((e is JsonException or NotSupportedException) && SalonJson.IsPassableUnknown(line))
                {
                    fault = null;
                    skipped = Math.Max(skipped, SeqOf(line));
                }
                catch (Exception e) when (e is JsonException or NotSupportedException)
                {
                    fault = e.Message;
                }

                if (fault is not null)
                {
                    return new EventRead(events, offset + start, $"the line at byte {offset + start} cannot be read: {fault}") { Skipped = skipped };
                }
            }

            start = end + 1;
        }

        return new EventRead(events, offset + start, null) { Skipped = skipped };
    }

    /// <summary>The name of a member the event's type says is never null but which is, or holds a null. Json can say so; the types cannot stop it.</summary>
    private static string? Missing(TaskEvent e)
    {
        var members = NeverNull.GetOrAdd(e.GetType(), type =>
        {
            var nullability = new NullabilityInfoContext();
            return [.. type.GetProperties().Where(p => !p.PropertyType.IsValueType && nullability.Create(p).ReadState == NullabilityState.NotNull)];
        });

        foreach (var member in members)
        {
            var holdsNull = member.GetValue(e) switch
            {
                null => true,
                string => false,
                IEnumerable<KeyValuePair<string, string>> pairs => pairs.Any(pair => pair.Value is null),
                IEnumerable items => items.Cast<object?>().Any(item => item is null),
                _ => false,
            };
            if (holdsNull)
            {
                return member.Name;
            }
        }

        return null;
    }

    private bool IsTaskLog => System.IO.Path.GetFileName(Path) == TaskLogName;

    /// <summary>How many times a task's log at or under a folder has been opened to be read.</summary>
    internal static int LogsOpened(string folder)
    {
        folder = System.IO.Path.GetFullPath(folder) + System.IO.Path.DirectorySeparatorChar;
        return Opened.Where(log => log.Key.StartsWith(folder, StringComparison.OrdinalIgnoreCase)).Sum(log => log.Value);
    }

    private void CountOpened()
    {
        if (IsTaskLog)
        {
            Opened.AddOrUpdate(System.IO.Path.GetFullPath(Path), 1, (_, count) => count + 1);
        }
    }

    public void Append(TaskEvent e)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        // Before any byte, so that no record ever stands beside a log it does not tell of. It throws where it cannot.
        if (IsTaskLog)
        {
            File.Delete(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path)!, TaskRecords.FileName));
        }

        using var stream = new FileStream(Path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
        RepairTail(stream);
        stream.Seek(0, SeekOrigin.End);
        stream.Write(Utf8.GetBytes(SalonJson.SerializeEvent(e) + "\n"));
        stream.Flush(flushToDisk: true);
    }

    /// <summary>
    /// Makes the file end on a line boundary, agreeing with <see cref="ReadAll"/>: a final line that
    /// parses, or is a passable event of a type this build does not know, is kept and given its newline; one that does
    /// not is cut off.
    /// </summary>
    private static void RepairTail(FileStream stream)
    {
        var end = stream.Length;
        while (end > 0)
        {
            stream.Seek(end - 1, SeekOrigin.Begin);
            if (stream.ReadByte() == '\n')
            {
                break;
            }

            end--;
        }

        if (end == stream.Length)
        {
            return;
        }

        var tail = new byte[stream.Length - end];
        stream.Seek(end, SeekOrigin.Begin);
        stream.ReadExactly(tail);
        var line = Utf8.GetString(tail);
        try
        {
            SalonJson.ParseEvent(line);
            stream.Seek(0, SeekOrigin.End);
            stream.WriteByte((byte)'\n');
        }
        catch (NotSupportedException) when (SalonJson.IsPassableUnknown(line))
        {
            stream.Seek(0, SeekOrigin.End);
            stream.WriteByte((byte)'\n');
        }
        catch (JsonException)
        {
            stream.SetLength(end);
        }
    }
}
