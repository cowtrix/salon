using System.Text;
using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

/// <summary>An append-only log, one JSON event per line.</summary>
public sealed class EventStore(string path)
{
    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    public string Path { get; } = path;

    /// <summary>A final line cut short by a crash is ignored. A bad line anywhere else is an error.</summary>
    public IReadOnlyList<RunEvent> ReadAll()
    {
        if (!File.Exists(Path))
        {
            return [];
        }

        var text = File.ReadAllText(Path, Utf8);
        var lines = text.Split('\n');
        var events = new List<RunEvent>();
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
            catch (JsonException) when (i == lines.Length - 1)
            {
            }
        }

        return events;
    }

    public void Append(RunEvent e)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        using var stream = new FileStream(Path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
        RepairTail(stream);
        stream.Seek(0, SeekOrigin.End);
        stream.Write(Utf8.GetBytes(SalonJson.SerializeEvent(e) + "\n"));
        stream.Flush(flushToDisk: true);
    }

    /// <summary>
    /// Makes the file end on a line boundary, agreeing with <see cref="ReadAll"/>: a final line that
    /// parses is kept and given its newline, one that does not is cut off.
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
        try
        {
            SalonJson.ParseEvent(Utf8.GetString(tail));
            stream.Seek(0, SeekOrigin.End);
            stream.WriteByte((byte)'\n');
        }
        catch (JsonException)
        {
            stream.SetLength(end);
        }
    }
}
