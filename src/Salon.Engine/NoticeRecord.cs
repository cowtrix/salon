using System.Text.Json;

namespace Salon.Engine;

/// <summary>
/// Something that waits on the person, by an identity that nothing else has had, the part of salon's reading it comes
/// from, and what within that part it is read from.
/// </summary>
public sealed record WaitingThing(string Id, string Source, string Of);

/// <summary>A part of salon's reading that has been read, and what within it could not be.</summary>
public sealed record ReadSource(string Source, IReadOnlyList<string> Unread);

/// <summary>What was taken for a notice already, kept in the data folder so that no server sends it again.</summary>
public sealed class NoticeRecord(string dataFolder)
{
    public const string FileName = "notices.json";

    /// <param name="Held">What could not be read when its source first was, by the source. What it holds once read waited already.</param>
    private sealed record Kept(HashSet<string> Read, HashSet<string> Seen, Dictionary<string, string> Held);

    public string FilePath => Path.Combine(dataFolder, FileName);

    /// <summary>
    /// The identities among those waiting that are new, recorded before they are returned: a notice lost is better than
    /// one sent twice. What a source holds the first time it is read waited already, and is not new, nor is what a part
    /// of it that could not be read then holds once it is read. No identity is ever dropped, so that a thing one reading
    /// lacks is not new at the next.
    /// </summary>
    /// <exception cref="IOException">The record cannot be read or written, or another server is at it.</exception>
    public IReadOnlyList<string> Take(IReadOnlyList<WaitingThing> waiting, IReadOnlyList<ReadSource> read)
    {
        Directory.CreateDirectory(dataFolder);
        using var held = new FileStream(Path.Combine(dataFolder, "notices.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        var kept = Read();
        List<string> send = [];
        var changed = false;
        foreach (var thing in waiting)
        {
            if (kept.Seen.Add(thing.Id))
            {
                changed = true;
                if (kept.Read.Contains(thing.Source) && !kept.Held.ContainsKey(thing.Of))
                {
                    send.Add(thing.Id);
                }
            }
        }

        foreach (var (source, unread) in read)
        {
            // Let go only after what it holds has been taken above.
            foreach (var of in kept.Held.Where(held => held.Value == source && !unread.Contains(held.Key)).Select(held => held.Key).ToList())
            {
                changed |= kept.Held.Remove(of);
            }

            if (kept.Read.Add(source))
            {
                changed = true;
                foreach (var of in unread)
                {
                    kept.Held[of] = source;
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
                if (JsonSerializer.Deserialize<Kept>(File.ReadAllText(FilePath)) is { Read: not null, Seen: not null, Held: not null } kept)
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
