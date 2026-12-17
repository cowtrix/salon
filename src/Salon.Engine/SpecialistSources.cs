using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// What a Specialist's turn is told of where its sources stand: the main checkout's branch and commit, and the commit
/// that last changed each source. What the previous turn was told is kept in its folder, so that a change between turns
/// shows. Only committed changes are read.
/// </summary>
internal sealed class SpecialistSources(IRepository repository, string folder, IReadOnlyList<string> sources)
{
    public const string RecordFile = "sources.json";

    /// <summary>The most commits looked back through for the last change of a source.</summary>
    private const int Depth = 200;

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    /// <summary>
    /// What was last told. <c>Turns</c> is the count of turns begun when it was written; <c>Before</c> is what the last
    /// turn that answered was told, and <c>Now</c> what was told at <c>Head</c> since.
    /// </summary>
    private sealed record Kept(int Turns, string? Head, Dictionary<string, string> Before, Dictionary<string, string> Now);

    /// <summary>
    /// The text for the turn about to begin. Asked again before a turn has answered, as when a turn fails or a lost
    /// session is begun again, it still marks what changed since the last turn that answered. A record that cannot be
    /// read is taken as none.
    /// </summary>
    public string Told(ConversationState conversation)
    {
        try
        {
            var head = repository.Head();
            var kept = Read();
            var (found, looked) = LastChanges(head, kept);
            // A turn has answered since the record was written where more turns have begun and the last of them did not fail.
            var answered = kept is { } k && conversation.Turns > k.Turns && conversation.OpenTurn is null && conversation.LastProblem is null;
            var before = answered ? kept!.Now : kept?.Before ?? new();
            Write(new Kept(conversation.Turns, head, before, found));
            return SpecialistAgent.RevisionsText(
                repository.CheckedOutBranch(), head,
                [.. sources.Select(s => new SpecialistAgent.SourceTold(s, found.GetValueOrDefault(s), before.GetValueOrDefault(s), looked.GetValueOrDefault(s)))]);
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException)
        {
            return $"Salon could not read where the repository stands: {e.Message.ReplaceLineEndings(" ")}";
        }
    }

    /// <summary>
    /// For each source in the commit, the commit that last changed it, along first parents, and for one not found the
    /// commits looked at. Where the head last looked at is behind this one, only the commits since are walked and the
    /// commit then known stands for a source none of them touched.
    /// </summary>
    private (Dictionary<string, string> Found, Dictionary<string, int> Looked) LastChanges(string head, Kept? kept)
    {
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        var looked = new Dictionary<string, int>(StringComparer.Ordinal);
        var open = sources.Where(s => repository.FileExistsAt(head, s)).ToList();
        if (open.Count == 0)
        {
            return (found, looked);
        }

        var known = kept?.Head is { } last && repository.IsAncestor(last, head) ? kept : null;
        var count = 0;
        foreach (var entry in repository.Log(head, Depth))
        {
            count++;
            if (known is not null && entry.Commit == known.Head)
            {
                foreach (var source in open.Where(s => known.Now.ContainsKey(s)).ToList())
                {
                    found[source] = known.Now[source];
                    open.Remove(source);
                }

                if (open.Count == 0)
                {
                    break;
                }
            }

            // The first commit added whatever it holds.
            var parent = entry.Info.Parents.FirstOrDefault();
            IReadOnlyList<string> changed = parent is null ? [] : repository.PathsChanged(parent, entry.Commit);
            foreach (var source in open.Where(s => parent is null ? repository.FileExistsAt(entry.Commit, s) : changed.Any(p => Touches(s, p))).ToList())
            {
                found[source] = entry.Commit;
                open.Remove(source);
            }

            if (open.Count == 0)
            {
                break;
            }
        }

        foreach (var source in open)
        {
            looked[source] = count;
        }

        return (found, looked);
    }

    private static bool Touches(string source, string changed)
    {
        var (s, c) = (Globs.Normalize(source).TrimEnd('/'), Globs.Normalize(changed));
        return c == s || c.StartsWith(s + "/", StringComparison.Ordinal) || Globs.Matches(s, c);
    }

    private Kept? Read()
    {
        var path = Path.Combine(folder, RecordFile);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var kept = JsonSerializer.Deserialize<Kept>(File.ReadAllText(path), Json);
            return kept is { Before: not null, Now: not null } ? kept : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Written whole or not at all, so that a crash part way leaves no cut file.</summary>
    private void Write(Kept kept)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, RecordFile);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(kept, Json));
        File.Move(temporary, path, overwrite: true);
    }
}
