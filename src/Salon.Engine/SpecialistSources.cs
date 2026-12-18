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

    /// <summary>What a source holds in the record where it exists and no commit within the depth changed it.</summary>
    private const string Older = "";

    /// <summary>What a source holds in the record where the two heads compared whole showed it changed, and its commit is not known.</summary>
    private const string Changed = "?";

    /// <summary>
    /// What was last told. <c>Answered</c> is the conversation's <c>AnsweredUpTo</c> when it was written; <c>Before</c> is
    /// what the last turn that answered was told, and <c>Now</c> what was told at <c>Head</c> since. A source in either
    /// is a commit, or <see cref="Older"/>.
    /// </summary>
    private sealed record Kept(long Answered, string? Head, Dictionary<string, string> Before, Dictionary<string, string> Now);

    /// <summary>
    /// The text for the turn about to begin. Asked again before a turn has answered, as when a turn fails or is refused,
    /// or a lost session is begun again, it still marks what changed since the last turn that answered. A record that
    /// cannot be read is taken as none.
    /// </summary>
    public string Told(ConversationState conversation)
    {
        try
        {
            var head = repository.Head();
            var kept = Read();
            var matched = sources.Where(IsPattern).Distinct(StringComparer.Ordinal).ToDictionary(s => s, s => Matched(head, s), StringComparer.Ordinal);
            var files = matched.Values.SelectMany(f => f).ToHashSet(StringComparer.Ordinal);
            var (found, looked, touched, carried, log) = LastChanges(head, kept, files);

            // A turn has answered since the record was written where the conversation's answered line has passed it.
            // A change found by the comparison is told again until a turn has answered.
            var answered = kept is { } k && conversation.AnsweredUpTo > k.Answered;
            var marked = new HashSet<string>(touched, StringComparer.Ordinal);
            if (!answered)
            {
                marked.UnionWith(carried);
            }

            var now = new Dictionary<string, string>(found, StringComparer.Ordinal);
            foreach (var source in looked.Keys)
            {
                now[source] = marked.Contains(source) ? Changed : Older;
            }

            // A pattern is held too, so that a file it did not match before shows as added.
            foreach (var pattern in matched.Keys)
            {
                now[pattern] = Older;
            }

            var before = answered ? kept!.Now : kept?.Before ?? new();
            Write(new Kept(conversation.AnsweredUpTo, head, before, now));

            var ages = log.Select((entry, age) => (entry.Commit, age)).ToDictionary(e => e.Commit, e => e.age, StringComparer.Ordinal);
            SpecialistAgent.SourceTold Of(string path) =>
                new(path, found.GetValueOrDefault(path), before.GetValueOrDefault(path) is Changed ? Older : before.GetValueOrDefault(path), looked.GetValueOrDefault(path), marked.Contains(path))
                {
                    Age = found.TryGetValue(path, out var commit) && ages.TryGetValue(commit, out var age) ? age : int.MaxValue,
                };

            SpecialistAgent.SourceTold OfPattern(string pattern)
            {
                var toldBefore = before.ContainsKey(pattern);
                var gone = !toldBefore ? [] : before.Keys
                    .Where(path => !IsPattern(path) && !files.Contains(path) && !sources.Contains(path) && Globs.Matches(pattern, path))
                    .Select(path => Of(path) with { Gone = true });
                return new SpecialistAgent.SourceTold(pattern, null, null)
                {
                    Files = [.. matched[pattern].Select(path => Of(path) with { Added = toldBefore && !before.ContainsKey(path) })
                        .Concat(gone).OrderBy(f => f.Path, StringComparer.Ordinal)],
                };
            }

            return SpecialistAgent.RevisionsText(
                repository.CheckedOutBranch(), head,
                [.. sources.Select(s => IsPattern(s) ? OfPattern(s) : Of(s))]);
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException)
        {
            return $"Salon could not read where the repository stands: {e.Message.ReplaceLineEndings(" ")}";
        }
    }

    private static bool IsPattern(string source) => source.AsSpan().IndexOfAny('*', '?') >= 0;

    private List<string> Matched(string head, string pattern) =>
        [.. repository.ListFilesUnder(head, string.Join('/', Globs.LiteralPrefix(pattern))).Where(path => Globs.Matches(pattern, path))];

    /// <summary>
    /// For each path source in the commit, and each of <paramref name="files"/>, the files the patterns match there, the
    /// commit that last changed it, along first parents, and for one not found the commits looked at. Where the head last looked at is behind this one, only the commits since are walked and what
    /// the record then held stands for a source none of them touched, one held as <see cref="Older"/> included. Where
    /// the walk ends before that head, or that head is not behind this one, the two are compared whole for each source
    /// still open: one they show changed, or that the record did not hold, is in <c>Touched</c>, with no commit; one
    /// the record held as changed so is in <c>Carried</c>.
    /// </summary>
    private (Dictionary<string, string> Found, Dictionary<string, int> Looked, HashSet<string> Touched, HashSet<string> Carried, IReadOnlyList<LogEntry> Log) LastChanges(
        string head, Kept? kept, HashSet<string> files)
    {
        var found = new Dictionary<string, string>(StringComparer.Ordinal);
        var looked = new Dictionary<string, int>(StringComparer.Ordinal);
        var touched = new HashSet<string>(StringComparer.Ordinal);
        var carried = new HashSet<string>(StringComparer.Ordinal);
        var open = sources.Where(s => !IsPattern(s) && !files.Contains(s) && repository.FileExistsAt(head, s)).Concat(files).ToList();
        if (open.Count == 0)
        {
            return (found, looked, touched, carried, []);
        }

        // A file is matched by its name alone: a pattern may match very many.
        bool Among(string source, IReadOnlyCollection<string> changed) =>
            files.Contains(source) ? changed.Contains(source) : changed.Any(p => Touches(source, p));

        var known = kept?.Head is { } last && repository.IsAncestor(last, head) ? kept : null;
        var count = 0;
        var reached = false;
        var log = repository.Log(head, Depth);
        foreach (var entry in log)
        {
            count++;
            if (known is not null && entry.Commit == known.Head)
            {
                reached = true;
                Settle(known, open.Where(known.Now.ContainsKey).ToList(), open, found, looked, carried);
                if (open.Count == 0)
                {
                    break;
                }
            }

            // The first commit added whatever it holds.
            var parent = entry.Info.Parents.FirstOrDefault();
            var changed = (parent is null ? repository.ListFilesUnder(entry.Commit, "") : repository.PathsChanged(parent, entry.Commit))
                .ToHashSet(StringComparer.Ordinal);
            foreach (var source in open.Where(s => Among(s, changed)).ToList())
            {
                found[source] = entry.Commit;
                open.Remove(source);
            }

            if (open.Count == 0)
            {
                break;
            }
        }

        if (kept?.Head is { } toldAt && !reached && open.Count > 0)
        {
            // A head that is gone from the repository shows every source as changed. A head not behind this one
            // (another branch, a reset) settles nothing from the record: the commit it holds may not be in this history.
            var changed = repository.ResolveCommit(toldAt) is null ? null : repository.PathsChanged(toldAt, head).ToHashSet(StringComparer.Ordinal);
            foreach (var source in open.ToList())
            {
                var held = kept.Now.GetValueOrDefault(source);
                if (held is null || changed is null || Among(source, changed))
                {
                    touched.Add(source);
                }
                else if (known is not null)
                {
                    Settle(known, [source], open, found, looked, carried);
                }
                else if (held == Changed)
                {
                    carried.Add(source);
                }
            }
        }

        foreach (var source in open)
        {
            looked[source] = count;
        }

        return (found, looked, touched, carried, log);
    }

    /// <summary>Takes the sources as the record held them: a commit, or none found within the depth.</summary>
    private static void Settle(Kept known, List<string> settled, List<string> open, Dictionary<string, string> found, Dictionary<string, int> looked, HashSet<string> carried)
    {
        foreach (var source in settled)
        {
            if (known.Now[source] is Older or Changed)
            {
                looked[source] = Depth;
                if (known.Now[source] == Changed)
                {
                    carried.Add(source);
                }
            }
            else
            {
                found[source] = known.Now[source];
            }

            open.Remove(source);
        }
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
