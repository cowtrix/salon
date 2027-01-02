using System.Text.Json;

namespace Salon.Engine;

/// <summary>Something that waits on the person.</summary>
/// <param name="Id">Its name, the same for as long as one wait of it lasts.</param>
/// <param name="Source">The part of salon's reading it comes from.</param>
/// <param name="On">Everything within the reading that it rests on. Where one of these could not be read, its wait neither begins nor ends.</param>
/// <param name="Keeps">It does not wait now: it keeps a wait that has begun from ending, and begins none.</param>
public sealed record WaitingThing(string Id, string Source, IReadOnlyList<string> On, bool Keeps = false);

/// <summary>A part of salon's reading that has been read, and what within it could not be.</summary>
public sealed record ReadSource(string Source, IReadOnlyList<string> Unread);

/// <summary>What waits on the person now, kept in the data folder so that no server sends it again.</summary>
public sealed class NoticeRecord(string dataFolder, TimeProvider time)
{
    public const string FileName = "notices.json";

    private sealed record Wait(DateTimeOffset Since, string Source, IReadOnlyList<string> On);

    /// <param name="Held">What could not be read when its source first was, by the source. What it holds once read waited already.</param>
    private sealed record Kept(HashSet<string> Read, Dictionary<string, Wait> Waits, Dictionary<string, string> Held);

    public string FilePath => Path.Combine(dataFolder, FileName);

    /// <summary>
    /// The things among those waiting whose wait has begun since the last look, recorded before they are returned: a
    /// notice lost is better than one sent twice. A thing that no longer waits has its wait ended, so that a later one is
    /// a new beginning. What a source holds the first time it is read waited already, as does what a part of it that
    /// could not be read then holds once it is read.
    /// </summary>
    /// <exception cref="IOException">The record cannot be read or written, or another server is at it.</exception>
    public IReadOnlyList<string> Take(IReadOnlyList<WaitingThing> waiting, IReadOnlyList<ReadSource> read)
    {
        Directory.CreateDirectory(dataFolder);
        using var held = new FileStream(Path.Combine(dataFolder, "notices.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        var kept = Read();
        var sources = read.Select(part => part.Source).ToHashSet();
        var unread = read.SelectMany(part => part.Unread).ToHashSet();
        bool Whole(string source, IReadOnlyList<string> on) => sources.Contains(source) && !on.Any(unread.Contains);

        List<string> send = [];
        var changed = false;
        var now = waiting.Select(thing => thing.Id).ToHashSet();
        foreach (var id in kept.Waits.Where(wait => !now.Contains(wait.Key) && Whole(wait.Value.Source, wait.Value.On)).Select(wait => wait.Key).ToList())
        {
            changed |= kept.Waits.Remove(id);
        }

        foreach (var thing in waiting)
        {
            var already = !kept.Read.Contains(thing.Source) || thing.On.Any(kept.Held.ContainsKey);
            // What would be sent begins only on a whole reading of it, since a part of one can show what does not wait.
            if (thing.Keeps || kept.Waits.ContainsKey(thing.Id) || !already && !Whole(thing.Source, thing.On))
            {
                continue;
            }

            kept.Waits[thing.Id] = new Wait(time.GetUtcNow(), thing.Source, thing.On);
            changed = true;
            if (!already)
            {
                send.Add(thing.Id);
            }
        }

        foreach (var (source, parts) in read)
        {
            // Let go only after what it holds has been taken above.
            foreach (var part in kept.Held.Where(held => held.Value == source && !parts.Contains(held.Key)).Select(held => held.Key).ToList())
            {
                changed |= kept.Held.Remove(part);
            }

            if (kept.Read.Add(source))
            {
                changed = true;
                foreach (var part in parts)
                {
                    kept.Held[part] = source;
                }
            }
        }

        if (changed)
        {
            var pending = FilePath + ".new";
            File.WriteAllText(pending, JsonSerializer.Serialize(kept) + "\n");
            File.Move(pending, FilePath, overwrite: true);
        }

        return send;
    }

    // A record that says nothing readable is begun again, which sends nothing that waits now.
    private Kept Read()
    {
        if (File.Exists(FilePath))
        {
            try
            {
                if (JsonSerializer.Deserialize<Kept>(File.ReadAllText(FilePath)) is { Read: not null, Waits: not null, Held: not null } kept)
                {
                    return kept;
                }
            }
            catch (JsonException)
            {
            }
        }

        return new Kept([], [], []);
    }
}
