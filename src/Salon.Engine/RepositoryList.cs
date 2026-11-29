using System.Text;
using System.Text.Json;

namespace Salon.Engine;

/// <summary>A repository salon watches: its key in addresses and the root of its main checkout.</summary>
public sealed record ListedRepository(string Key, string Path);

public sealed class RepositoryListException(string message) : Exception(message);

/// <summary>Where a server learns which repositories to watch. Reading throws <see cref="RepositoryListException"/> when it cannot.</summary>
public interface IRepositorySource
{
    IReadOnlyList<ListedRepository> Read();
}

/// <summary>A list that does not change, for a server given its repositories when it starts.</summary>
public sealed class FixedRepositories(params ListedRepository[] repositories) : IRepositorySource
{
    /// <summary>The one repository that holds <paramref name="folder"/>, under the key a list would give it.</summary>
    public static FixedRepositories Of(string folder, Salon.SourceControl.ISourceControl? sourceControl = null)
    {
        var root = SourceRepositories.OpenOrThrow(sourceControl ?? SourceRepositories.Default(), folder).RootFolder;
        return new FixedRepositories(new ListedRepository(RepositoryList.KeyFor(Path.GetFileName(root), []), root));
    }

    public IReadOnlyList<ListedRepository> Read() => repositories;
}

/// <summary>The repositories of this machine that salon watches, kept in one file in salon's data folder.</summary>
/// <param name="sourceControl">How a repository is reached; git when none is given.</param>
public sealed class RepositoryList(string dataFolder, Salon.SourceControl.ISourceControl? sourceControl = null) : IRepositorySource
{
    private readonly Salon.SourceControl.ISourceControl _sourceControl = sourceControl ?? SourceRepositories.Default();

    public const string FileName = "repositories.json";

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(10);
    private static readonly StringComparison PathComparison =
        OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    public string FilePath { get; } = Path.Combine(dataFolder, FileName);

    /// <summary>The list, empty when there is no file yet.</summary>
    public IReadOnlyList<ListedRepository> Read()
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
            throw new RepositoryListException($"The list of repositories at {FilePath} could not be read: {e.Message}");
        }

        return Parse(text);
    }

    /// <summary>Lists the repository that holds <paramref name="folder"/>. One already listed is returned as it stands.</summary>
    public ListedRepository Add(string folder)
    {
        var root = MainCheckout(folder, _sourceControl);
        return Change(list =>
        {
            if (list.Find(r => SamePath(r.Path, root)) is { } listed)
            {
                return listed;
            }

            var added = new ListedRepository(KeyFor(Path.GetFileName(root), list.Select(r => r.Key)), root);
            list.Add(added);
            return added;
        });
    }

    /// <summary>Takes a repository off the list by its key or its path. Null when it is not listed.</summary>
    public ListedRepository? Remove(string keyOrPath) =>
        Change(list =>
        {
            var index = list.FindIndex(r => r.Key == keyOrPath);
            if (index < 0)
            {
                var path = Normalise(keyOrPath);
                index = list.FindIndex(r => SamePath(r.Path, path));
            }

            if (index < 0)
            {
                return null;
            }

            var removed = list[index];
            list.RemoveAt(index);
            return removed;
        });

    /// <summary>Whether the folder is still there and still the root of a repository.</summary>
    public static bool IsPresent(string path) => IsPresent(path, SourceRepositories.Default());

    /// <summary>Whether the folder is still there and still the root of a repository, as this list's source control sees it.</summary>
    public bool Present(string path) => IsPresent(path, _sourceControl);

    private static bool IsPresent(string path, Salon.SourceControl.ISourceControl sourceControl)
    {
        if (!Directory.Exists(path))
        {
            return false;
        }

        try
        {
            return SamePath(Normalise(SourceRepositories.Open(sourceControl, path).RootFolder), Normalise(path));
        }
        catch (Salon.SourceControl.SourceControlException)
        {
            return false;
        }
    }

    /// <summary>A key made of a-z, 0-9 and hyphens that none of <paramref name="taken"/> has.</summary>
    public static string KeyFor(string folderName, IEnumerable<string> taken)
    {
        var slug = new StringBuilder();
        foreach (var c in folderName.ToLowerInvariant())
        {
            slug.Append(c is (>= 'a' and <= 'z') or (>= '0' and <= '9') ? c : '-');
        }

        var name = slug.ToString().Trim('-');
        if (name.Length == 0)
        {
            name = "repo";
        }

        var used = taken.ToHashSet(StringComparer.Ordinal);
        var key = name;
        for (var number = 2; used.Contains(key); number++)
        {
            key = $"{name}-{number}";
        }

        return key;
    }

    public static bool IsKey(string text) =>
        text.Length > 0 && text.All(c => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-');

    private static string MainCheckout(string folder, Salon.SourceControl.ISourceControl sourceControl)
    {
        if (!Directory.Exists(folder))
        {
            throw new RepositoryListException($"'{folder}' is not a folder.");
        }

        Salon.SourceControl.IRepository repository;
        try
        {
            repository = SourceRepositories.Open(sourceControl, folder);
        }
        catch (Salon.SourceControl.SourceControlException)
        {
            throw new RepositoryListException($"'{folder}' is not inside a git repository.");
        }

        var (root, main) = (Normalise(repository.RootFolder), Normalise(repository.MainRootFolder));
        return SamePath(root, main)
            ? root
            : throw new RepositoryListException($"'{root}' is a worktree of the repository at {main}. Add that one.");
    }

    /// <summary>Reads what git said of a folder: its top level, its git directory and the one its worktrees share.</summary>
    internal static string MainCheckout(string folder, string output)
    {
        if (Lines(output) is not [var top, var gitDirectory, var commonDirectory, ..])
        {
            throw new RepositoryListException($"'{folder}' is not inside a git repository.");
        }

        var (root, own, shared) = (Normalise(top), Normalise(gitDirectory), Normalise(commonDirectory));
        if (!SamePath(own, shared))
        {
            var main = Path.GetFileName(shared) == ".git" ? Path.GetDirectoryName(shared) : shared;
            throw new RepositoryListException($"'{root}' is a worktree of the repository at {main}. Add that one.");
        }

        return root;
    }

    // Anything git wrote as a warning comes after what was asked for.
    private static string[] Lines(string output) =>
        output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string Normalise(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    private static bool SamePath(string left, string right) => string.Equals(left, right, PathComparison);

    private T Change<T>(Func<List<ListedRepository>, T> change)
    {
        Directory.CreateDirectory(dataFolder);
        using var held = Hold();
        var list = Read().ToList();
        var before = list.ToArray();
        var result = change(list);
        if (!list.SequenceEqual(before))
        {
            Write(list);
        }

        return result;
    }

    private FileStream Hold()
    {
        var path = Path.Combine(dataFolder, "repositories.lock");
        for (var waited = TimeSpan.Zero; ; waited += TimeSpan.FromMilliseconds(50))
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (waited < LockWait)
            {
                Thread.Sleep(50);
            }
            catch (IOException)
            {
                throw new RepositoryListException($"Another salon is changing the list of repositories at {FilePath}. Try again.");
            }
            catch (UnauthorizedAccessException e)
            {
                throw new RepositoryListException($"The list of repositories at {FilePath} cannot be changed: {e.Message}");
            }
        }
    }

    private void Write(List<ListedRepository> list)
    {
        var pending = FilePath + "." + Guid.NewGuid().ToString("N")[..12];
        try
        {
            File.WriteAllText(pending, JsonSerializer.Serialize(new Document(list), Json) + "\n");
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    File.Move(pending, FilePath, overwrite: true);
                    return;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < 40)
                {
                    // A reader has the file open for a moment.
                    Thread.Sleep(50);
                }
            }
        }
        finally
        {
            File.Delete(pending);
        }
    }

    private List<ListedRepository> Parse(string text)
    {
        Document? document;
        try
        {
            document = JsonSerializer.Deserialize<Document>(text, Json);
        }
        catch (JsonException e)
        {
            throw Unreadable(e.Message);
        }

        var list = document?.Repositories ?? throw Unreadable("it has no \"repositories\".");
        foreach (var repository in list)
        {
            if (repository is not { Key: { } key, Path: { } path } || !IsKey(key) || !Path.IsPathFullyQualified(path))
            {
                throw Unreadable("an entry lacks a key of a-z, 0-9 and hyphens, or a full path.");
            }
        }

        if (list.Select(r => r.Key).Distinct().Count() != list.Count)
        {
            throw Unreadable("two entries have the same key.");
        }

        if (list.Where((r, i) => list.Take(i).Any(earlier => SamePath(Normalise(earlier.Path), Normalise(r.Path)))).Any())
        {
            throw Unreadable("two entries have the same path.");
        }

        return list;
    }

    private RepositoryListException Unreadable(string why) =>
        new($"The list of repositories at {FilePath} is not valid: {why} Mend the file, or delete it to start an empty list.");

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    private sealed record Document(List<ListedRepository> Repositories);
}
