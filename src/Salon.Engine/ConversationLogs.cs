using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Security.Cryptography;
using Salon.Core;

namespace Salon.Engine;

/// <summary>What a conversation's log holds.</summary>
/// <param name="Skipped">The highest <c>seq</c> on the passable lines of an unknown type; 0 where there is none.</param>
/// <param name="Drafts">The ids of the drafts whose words were said.</param>
internal sealed record Heard(ConversationState State, long Skipped, ImmutableHashSet<string> Drafts)
{
    public static readonly Heard Nothing = new(ConversationState.Fold([]), 0, []);

    /// <summary>The state to number the next event from: above the skipped lines too.</summary>
    public ConversationState Numbering => State with { LastSeq = Math.Max(State.LastSeq, Skipped) };

    public Heard With(IReadOnlyList<TaskEvent> events, long skipped) => new(
        events.Aggregate(State, (state, e) => state.Apply(e)),
        Math.Max(Skipped, skipped),
        Drafts.Union(events.OfType<Said>().Select(said => said.Draft).OfType<string>()));
}

/// <summary>
/// The conversations' logs as the whole process follows them: each is folded once, and after that only what was added
/// to it is read. A log is read again from its start where it is shorter than what was read, its first line differs, or
/// the last line read is no longer at its place. Safe to call from several threads, and what it gives never changes.
/// </summary>
/// <remarks>Its lock on a folder is taken after the conversation's <c>log.lock</c>, never before it.</remarks>
internal static class ConversationLogs
{
    private static readonly ConcurrentDictionary<string, Followed> Logs = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, long> Counted = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConcurrentDictionary<string, long> Looked = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The log's complete lines, up to any line that cannot be read.</summary>
    public static Heard Read(string directory) => Follow(directory).Heard;

    /// <inheritdoc cref="Read(string)"/>
    /// <param name="folded">Whether lines were folded for this look: the log had something that was not read before.</param>
    public static Heard Read(string directory, out bool folded)
    {
        (var heard, _, _, folded) = Follow(directory);
        return heard;
    }

    /// <summary>
    /// The log as one who appends to it takes it, under its <c>log.lock</c>: as <see cref="EventStore.ReadAll"/> does,
    /// so that a last line with no newline yet is counted. That line is not kept, since the append may cut it off.
    /// </summary>
    public static Heard ReadToAppend(string directory)
    {
        var (heard, tail, stopped, _) = Follow(directory);
        if (stopped)
        {
            // ReadAll accepts some lines that the reader stops at, so it decides.
            var store = new EventStore(Path.Combine(directory, ConversationHost.LogFile));
            var events = store.ReadAll();
            return Heard.Nothing.With(events, store.HighestSkippedSeq());
        }

        if (tail.Length == 0)
        {
            return heard;
        }

        var (last, skipped) = EventStore.Unfinished(tail);
        return heard.With(last is null ? [] : [last], skipped);
    }

    /// <summary>
    /// How many bytes the reader has read from the conversations' logs at or under a folder. The whole read that an
    /// append falls back to is not among them.
    /// </summary>
    internal static long BytesRead(string folder) => Sum(Counted, folder);

    /// <summary>How often the reader has looked at a conversation's log at or under a folder, whether or not anything was added.</summary>
    internal static long Looks(string folder) => Sum(Looked, folder);

    private static long Sum(ConcurrentDictionary<string, long> counts, string folder)
    {
        folder = Path.GetFullPath(folder);
        var under = folder + Path.DirectorySeparatorChar;
        return counts.Where(log => string.Equals(log.Key, folder, StringComparison.OrdinalIgnoreCase) || log.Key.StartsWith(under, StringComparison.OrdinalIgnoreCase))
            .Sum(log => log.Value);
    }

    /// <returns>What the complete lines hold, the bytes of an unfinished last line, whether a line that cannot be read ends it, and whether lines were folded.</returns>
    private static (Heard Heard, byte[] Tail, bool Stopped, bool Folded) Follow(string directory)
    {
        var folder = Path.GetFullPath(directory);
        var followed = Logs.GetOrAdd(folder, _ => new Followed());
        Looked.AddOrUpdate(folder, 1, (_, count) => count + 1);
        lock (followed.Gate)
        {
            try
            {
                // One handle for the checks and the read, so that a log replaced between them is not mixed with the old one.
                using var stream = new FileStream(Path.Combine(folder, ConversationHost.LogFile), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var from = StillHolds(followed.Kept, stream, folder) ? followed.Kept : Kept.Nothing;
                var added = ReadAt(stream, folder, from.Offset, (int)(stream.Length - from.Offset));
                var read = EventStore.Parsed(added, from.Offset);
                var consumed = (int)(read.Offset - from.Offset);
                var kept = consumed > 0 ? from.After(added.AsSpan(0, consumed), read) : from;
                followed.Kept = kept;
                return (kept.Heard, read.Problem is null ? added[consumed..] : [], read.Problem is not null, consumed > 0);
            }
            catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
            {
                Logs.TryRemove(KeyValuePair.Create(folder, followed));
                followed.Kept = Kept.Nothing;
                return (Heard.Nothing, [], false, false);
            }
        }
    }

    private static bool StillHolds(Kept kept, FileStream stream, string folder) =>
        kept.Offset == 0
        || (stream.Length >= kept.Offset
            && LogIdentity.Of(ReadAt(stream, folder, 0, kept.FirstLength)) == kept.First
            && SHA256.HashData(ReadAt(stream, folder, kept.LastStart, kept.LastLength)).AsSpan().SequenceEqual(kept.Last));

    private static byte[] ReadAt(FileStream stream, string folder, long offset, int count)
    {
        stream.Seek(offset, SeekOrigin.Begin);
        var bytes = new byte[count];
        // Fewer where an append cuts off an unfinished last line meanwhile.
        var length = stream.ReadAtLeast(bytes, count, throwOnEndOfStream: false);
        Counted.AddOrUpdate(folder, length, (_, sum) => sum + length);
        return length == count ? bytes : bytes[..length];
    }

    private sealed class Followed
    {
        public readonly Lock Gate = new();
        public Kept Kept = Kept.Nothing;
    }

    /// <param name="Offset">Where the last complete line read ends.</param>
    /// <param name="First">The <see cref="LogIdentity"/> of the first line.</param>
    /// <param name="Last">The hash of the last line read, which starts at <paramref name="LastStart"/>.</param>
    private sealed record Kept(Heard Heard, long Offset, string First, int FirstLength, long LastStart, int LastLength, byte[] Last)
    {
        public static readonly Kept Nothing = new(Heard.Nothing, 0, "", 0, 0, 0, []);

        /// <param name="lines">The complete lines that follow <see cref="Offset"/>, at least one.</param>
        public Kept After(ReadOnlySpan<byte> lines, EventRead read)
        {
            var start = lines[..^1].LastIndexOf((byte)'\n') + 1;
            return new Kept(
                Heard.With(read.Events, read.Skipped),
                read.Offset,
                Offset == 0 ? LogIdentity.Of(lines) : First,
                Offset == 0 ? lines.IndexOf((byte)'\n') + 1 : FirstLength,
                Offset + start,
                lines.Length - start,
                SHA256.HashData(lines[start..]));
        }
    }
}
