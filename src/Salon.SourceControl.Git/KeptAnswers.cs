namespace Salon.SourceControl;

/// <summary>Where a folder's repository is, as git says it.</summary>
/// <param name="Own">Where git keeps what is this checkout's alone; in the main checkout, the same as <paramref name="Shared"/>.</param>
internal sealed record RepositoryPlace(string Root, string Main, string Own, string Shared);

/// <summary>
/// What git last said of where a repository is and what its branches are, given again while the files that decide it
/// have not moved, so that one who asks over and over starts no git. A failure is never kept.
/// </summary>
internal sealed class KeptAnswers
{
    /// <summary>Most folders kept; at that many it starts again empty, as checkouts come and go.</summary>
    private const int MostPlaces = 512;

    /// <summary>
    /// A file written this lately may be written again within one tick of the clock that stamps it, and look the same.
    /// </summary>
    private static readonly TimeSpan Settled = TimeSpan.FromSeconds(1);

    private readonly Lock _lock = new();
    private readonly Dictionary<string, (string Stamp, RepositoryPlace Place)> _places = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string Stamp, Dictionary<string, GitResult> Answers)> _refs = new(StringComparer.Ordinal);

    public RepositoryPlace? Place(string folder, string stamp)
    {
        lock (_lock)
        {
            // git's own files are asked after too: a checkout's .git file stands after they are gone.
            return _places.TryGetValue(folder, out var kept) && FilesStamp(kept.Place) is { } files && kept.Stamp == $"{stamp}|{files}" ? kept.Place : null;
        }
    }

    public void Keep(string folder, string stamp, RepositoryPlace place)
    {
        var files = FilesStamp(place);
        if (files is null)
        {
            return;
        }

        lock (_lock)
        {
            if (_places.Count >= MostPlaces)
            {
                _places.Clear();
            }

            _places[folder] = ($"{stamp}|{files}", place);
        }
    }

    /// <summary>The nearest <c>.git</c> above a folder as it stands, or null where there is none to go by.</summary>
    public static string? PlaceStamp(string folder)
    {
        try
        {
            for (var at = new DirectoryInfo(Path.GetFullPath(folder)); at is not null; at = at.Parent)
            {
                var path = Path.Combine(at.FullName, ".git");
                if (Directory.Exists(path))
                {
                    return path;
                }

                if (FileStamp(path) is { } file)
                {
                    return $"{path}:{file}";
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }

        return null;
    }

    private static string? FilesStamp(RepositoryPlace place)
    {
        try
        {
            // What git asks of a folder before it takes it for a repository, and the settings that say where its files are.
            return File.Exists(Path.Combine(place.Own, "HEAD")) && Directory.Exists(Path.Combine(place.Shared, "objects")) && Directory.Exists(Path.Combine(place.Shared, "refs"))
                ? $"{FileStamp(Path.Combine(place.Shared, "config"))}|{FileStamp(Path.Combine(place.Own, "config.worktree"))}"
                : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <param name="shared">The repository's own files, whose HEAD is the main checkout's.</param>
    /// <param name="main">Whether the question is asked in the main checkout; in another, HEAD is elsewhere and nothing is kept.</param>
    public GitResult OfRefs(string shared, bool main, IReadOnlyList<string> arguments, Func<GitResult> ask)
    {
        // Taken before git is asked, so that what changes meanwhile is seen at the next ask.
        if (!main || RefsStamp(shared) is not { } stamp)
        {
            return ask();
        }

        var question = string.Join('\n', arguments);
        lock (_lock)
        {
            if (_refs.TryGetValue(shared, out var kept) && kept.Stamp == stamp && kept.Answers.TryGetValue(question, out var known))
            {
                return known;
            }
        }

        var answer = ask();
        if (answer.ExitCode == 0 && HeadIsOfBranchOrCommit(shared))
        {
            lock (_lock)
            {
                if (!_refs.TryGetValue(shared, out var kept) || kept.Stamp != stamp)
                {
                    kept = _refs[shared] = (stamp, []);
                }

                kept.Answers[question] = answer;
            }
        }

        return answer;
    }

    /// <summary>
    /// HEAD and every branch as their files stand, or null where the files cannot say: they were only now written, a
    /// branch names another ref in place of a commit, or the refs are kept some other way.
    /// </summary>
    private static string? RefsStamp(string shared)
    {
        try
        {
            var head = new FileInfo(Path.Combine(shared, "HEAD"));
            if (!head.Exists || Directory.Exists(Path.Combine(shared, "reftable")))
            {
                return null;
            }

            var newest = head.LastWriteTimeUtc;
            var parts = new List<string> { Stamp(head) };
            var packed = new FileInfo(Path.Combine(shared, "packed-refs"));
            if (packed.Exists)
            {
                newest = packed.LastWriteTimeUtc > newest ? packed.LastWriteTimeUtc : newest;
                parts.Add(Stamp(packed));
            }

            var heads = new DirectoryInfo(Path.Combine(shared, "refs", "heads"));
            if (heads.Exists)
            {
                foreach (var branch in heads.EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = false }))
                {
                    // A commit's id and its line's end, by SHA-1 or SHA-256.
                    if (branch.Length is not (41 or 65))
                    {
                        return null;
                    }

                    newest = branch.LastWriteTimeUtc > newest ? branch.LastWriteTimeUtc : newest;
                    parts.Add($"{branch.FullName}:{Stamp(branch)}");
                }
            }

            return DateTime.UtcNow - newest > Settled ? string.Join('|', parts) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static bool HeadIsOfBranchOrCommit(string shared)
    {
        try
        {
            using var stream = new FileStream(Path.Combine(shared, "HEAD"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            var head = reader.ReadToEnd();
            return head.StartsWith("ref: refs/heads/", StringComparison.Ordinal) || !head.StartsWith("ref:", StringComparison.Ordinal);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string? FileStamp(string path) => new FileInfo(path) is { Exists: true } file ? Stamp(file) : null;

    private static string Stamp(FileInfo file) => $"{file.Length}@{file.LastWriteTimeUtc.Ticks}";
}
