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

    private sealed record Kept(int Turn, Dictionary<string, string> Before, Dictionary<string, string> Now);

    /// <summary>
    /// The text for the turn about to begin. Asked again for the same turn, as when a lost session is begun again, it
    /// says the same.
    /// </summary>
    public string Told(ConversationState conversation)
    {
        try
        {
            var head = repository.Head();
            var found = LastChanges(head);
            var turn = conversation.Turns + 1;
            var kept = Read();
            var before = kept is { } k && k.Turn == turn ? k.Before : kept?.Now ?? new();
            Write(new Kept(turn, before, found));
            return SpecialistAgent.RevisionsText(
                repository.CheckedOutBranch(), head,
                [.. sources.Select(s => new SpecialistAgent.SourceTold(s, found.GetValueOrDefault(s), before.GetValueOrDefault(s)))]);
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException or JsonException)
        {
            return $"Salon could not read where the repository stands: {e.Message.ReplaceLineEndings(" ")}";
        }
    }

    /// <summary>For each source in the commit, the commit that last changed it, along first parents.</summary>
    private Dictionary<string, string> LastChanges(string head)
    {
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        var open = sources.Where(s => repository.FileExistsAt(head, s)).ToList();
        if (open.Count == 0)
        {
            return found;
        }

        foreach (var entry in repository.Log(head, Depth))
        {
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

        return found;
    }

    private static bool Touches(string source, string changed)
    {
        var (s, c) = (Globs.Normalize(source).TrimEnd('/'), Globs.Normalize(changed));
        return c == s || c.StartsWith(s + "/", StringComparison.Ordinal) || Globs.Matches(s, c);
    }

    private Kept? Read()
    {
        var path = Path.Combine(folder, RecordFile);
        return File.Exists(path) ? JsonSerializer.Deserialize<Kept>(File.ReadAllText(path), Json) : null;
    }

    private void Write(Kept kept)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, RecordFile), JsonSerializer.Serialize(kept, Json));
    }
}
