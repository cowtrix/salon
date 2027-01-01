using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

public sealed class CatalogueException(string message) : Exception(message);

/// <summary>
/// Hands out a repository's addresses, of whatever kind, and never the same one twice in one clone. All it
/// keeps is the next number of each kind: in one file in the repository's main checkout, which it commits by
/// itself as it gives an address and which travels with the project, and again as a mark inside the repository's own git directory, which no
/// checkout, stash or clean can put back. It gives a number above both. It knows nothing of what any kind is
/// or where its things live.
/// </summary>
/// <param name="mainCheckout">The root of the repository's main checkout, not of a worktree.</param>
/// <param name="sourceControl">How the repository is reached.</param>
public sealed class Catalogue(string mainCheckout, string prefix, Salon.SourceControl.ISourceControl sourceControl)
{
    private readonly Salon.SourceControl.ISourceControl _sourceControl = sourceControl;

    public const string RelativePath = "docs/salon/catalogue.json";

    // The lock is held over a commit, and several may wait their turn.
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(60);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        NewLine = "\n",
    };

    public string FilePath { get; } = Path.Combine(mainCheckout, RelativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>
    /// Why the file could not be committed as the last address was given, where it should have been; null where it
    /// was committed or was not to be. The address is given either way, and the next commit holds the file as it
    /// then stands.
    /// </summary>
    public string? LeftUncommitted { get; private set; }

    /// <summary>
    /// The next address of a kind: above every number of that kind this has given, and above
    /// <paramref name="inUse"/>, the highest the caller knows to be in use, so that counters which were lost
    /// or put back cannot give an address a second time. The file is written before the address is given, and
    /// committed alone where the main checkout has a branch checked out, other than a task's or a plan's, and
    /// nothing under way.
    /// </summary>
    /// <param name="claim">
    /// What the address is for. A claim made before is given the address it was given then, so that a caller cut
    /// off before recording it spends no second number. Kept in the mark alone.
    /// </param>
    public Address Mint(string kind, long inUse = 0, string? claim = null)
    {
        if (!Addresses.IsPrefix(prefix))
        {
            throw new CatalogueException($"'{prefix}' is not a prefix: it is three capital letters or digits.");
        }

        if (!Addresses.IsKind(kind))
        {
            throw new CatalogueException($"'{kind}' is not a kind of address: it is two capital letters.");
        }

        try
        {
            var kept = StateFolder();
            Directory.CreateDirectory(kept);
            using var held = Hold(kept);
            var next = Read(FilePath, prefix);
            var mark = ReadMark(kept, prefix, out _);
            foreach (var (other, least) in mark)
            {
                next[other] = Math.Max(next.GetValueOrDefault(other, 1), least);
            }

            var claims = ReadClaims(kept);
            long number;
            if (claim is not null && claims.TryGetValue(claim, out var claimed))
            {
                number = claimed;
                next[kind] = Math.Max(next.GetValueOrDefault(kind, 1), checked(number + 1));
            }
            else
            {
                number = Math.Max(Math.Max(next.GetValueOrDefault(kind, 1), checked(inUse + 1)), 1);
                next[kind] = checked(number + 1);
                if (claim is not null)
                {
                    claims[claim] = number;
                }
            }

            Replace(Path.Combine(kept, MarkFile), next, claims);
            Replace(FilePath, next);
            var given = new Address(prefix, kind, number);
            // Under the lock still, so that no other mint writes the file while it is committed.
            LeftUncommitted = Commit(given);
            return given;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or OverflowException)
        {
            throw new CatalogueException($"The catalogue at {FilePath} could not be read or written: {e.Message}");
        }
    }

    /// <summary>
    /// Whether an address has been given: it is of this prefix, and its number is below the next one of its kind as
    /// the higher of the file and the mark has it. Nothing is given and nothing is written.
    /// </summary>
    public bool HasGiven(Address address)
    {
        if (address.Prefix != prefix)
        {
            return false;
        }

        try
        {
            return address.Number < Math.Max(Read(FilePath, prefix).GetValueOrDefault(address.Kind, 1), ReadMark(StateFolder(), prefix, out _).GetValueOrDefault(address.Kind, 1));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new CatalogueException($"The catalogue at {FilePath} could not be read: {e.Message}");
        }
    }

    /// <summary>
    /// The next number of a kind as <see cref="Mint"/> and <see cref="HasGiven"/> have it: the higher of the file in a main
    /// checkout and the mark in <paramref name="sharedFolder"/>, the repository's git directory, so that a file put back
    /// holds nothing back. One where the file cannot be read or is of another prefix, or where there is no mark, is
    /// left out, and 1 is given where neither speaks. Nothing is given and nothing is written.
    /// </summary>
    /// <param name="sharedFolder">Where the mark is kept; null where the repository cannot say, and the file is then the only word.</param>
    /// <param name="unopened">Whether the file or the mark is there and could not be opened, so that the number may be too low.</param>
    public static long NextNumberIn(string mainCheckout, string prefix, string kind, string? sharedFolder, out bool unopened)
    {
        var shut = false;
        long Of(Func<SortedDictionary<string, long>> read)
        {
            try
            {
                return read().GetValueOrDefault(kind, 1);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                shut = true;
                return 1;
            }
            catch (CatalogueException)
            {
                return 1;
            }
        }

        var next = Of(() => Read(Path.Combine(mainCheckout, RelativePath.Replace('/', Path.DirectorySeparatorChar)), prefix));
        if (sharedFolder is not null)
        {
            next = Math.Max(next, Of(() =>
            {
                var mark = ReadMark(sharedFolder, prefix, out var held);
                shut |= held;
                return mark;
            }));
        }

        unopened = shut;
        return next;
    }

    /// <summary>Commits the file where it is to be, and says why where that could not be done.</summary>
    private string? Commit(Address given)
    {
        // A folder that is no repository has nothing to commit to.
        if (!_sourceControl.BelongsToRepository(mainCheckout))
        {
            return null;
        }

        try
        {
            var repository = SourceRepositories.Open(_sourceControl, mainCheckout);
            if (!MayCommitIn(repository, prefix))
            {
                return null;
            }

            repository.CommitMainFile(RelativePath, new Salon.SourceControl.CommitMessage(Salon.SourceControl.CommitKind.Address, "Record the address in the catalogue")
            {
                Task = given.Kind == Addresses.Task ? given : null,
                Plan = given.Kind == Addresses.Plan ? given : null,
            });
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or Salon.SourceControl.SourceControlException)
        {
            var why = e.Message.ReplaceLineEndings(" ");
            return $"{RelativePath} was not committed with {given}: {(why.Length > 300 ? $"{why[..300]}…" : why)}";
        }
    }

    /// <summary>
    /// Whether salon may commit a file of its own in the checkout <paramref name="repository"/> was opened at: it
    /// is the main one, has a branch checked out, other than a task's or a plan's, and nothing under way.
    /// </summary>
    internal static bool MayCommitIn(Salon.SourceControl.IRepository repository, string prefix) =>
        SamePath(repository.RootFolder, repository.MainRootFolder)
        && repository.CheckedOutBranch() is { } branch
        && !IsOfAnAddress(prefix, branch)
        && repository.UnderWay() is null;

    // A task's or a plan's branch. A commit would move it from where salon left it, and the task would be
    // refused as moved outside salon, or a landing's approval withdrawn.
    internal static bool IsOfAnAddress(string prefix, string branch) =>
        branch.Split('/') is [_, var rest]
        && Addresses.Parse($"{prefix}-{rest.ToUpperInvariant()}") is { Kind: Addresses.Task or Addresses.Plan } named
        && named.Branch == branch;

    private static bool SamePath(string left, string right) =>
        string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(left)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(right)), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    /// <summary>The next number of each kind as the file gives it. Empty when there is no file yet.</summary>
    private static SortedDictionary<string, long> Read(string filePath, string prefix)
    {
        string text;
        try
        {
            text = File.ReadAllText(filePath);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return new SortedDictionary<string, long>(StringComparer.Ordinal);
        }

        Document? document;
        try
        {
            document = JsonSerializer.Deserialize<Document>(text, Json);
        }
        catch (JsonException e)
        {
            throw new CatalogueException($"The catalogue at {filePath} cannot be understood: {e.Message} Mend it; deleting it is safe only if nothing but tasks has an address.");
        }

        if (document?.Next is null || document.Next.Any(n => !Addresses.IsKind(n.Key) || n.Value < 1))
        {
            throw new CatalogueException($"The catalogue at {filePath} cannot be understood: it gives no next number, or one that is not of a kind or is under 1.");
        }

        if (document.Prefix != prefix)
        {
            throw new CatalogueException($"The catalogue at {filePath} is of the prefix '{document.Prefix}', and this repository's is now '{prefix}'. A project keeps one prefix: put \"prefix\": \"{document.Prefix}\" in docs/salon/salon.json to keep the one it has.");
        }

        return new SortedDictionary<string, long>(document.Next, StringComparer.Ordinal);
    }

    internal const string MarkFile = "catalogue-mark.json";

    /// <summary>
    /// The next numbers as the mark in the git directory gives them. A mark that is missing, unreadable or of
    /// another prefix holds nothing back: the file in the checkout is then the only word.
    /// </summary>
    /// <param name="unopened">Whether there is a mark and it could not be opened.</param>
    private static SortedDictionary<string, long> ReadMark(string kept, string prefix, out bool unopened)
    {
        var none = new SortedDictionary<string, long>(StringComparer.Ordinal);
        unopened = false;
        try
        {
            var document = JsonSerializer.Deserialize<Document>(File.ReadAllText(Path.Combine(kept, MarkFile)), Json);
            return document is { Next: { } next } && document.Prefix == prefix && next.All(n => Addresses.IsKind(n.Key) && n.Value >= 1)
                ? new SortedDictionary<string, long>(next, StringComparer.Ordinal)
                : none;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            unopened = e is not (JsonException or FileNotFoundException or DirectoryNotFoundException);
            return none;
        }
    }

    /// <summary>The claims the mark holds, and the number each was given. Empty where it holds none that can be read.</summary>
    private SortedDictionary<string, long> ReadClaims(string kept)
    {
        var none = new SortedDictionary<string, long>(StringComparer.Ordinal);
        try
        {
            var document = JsonSerializer.Deserialize<Document>(File.ReadAllText(Path.Combine(kept, MarkFile)), Json);
            return document is { Claims: { } claims } && document.Prefix == prefix
                ? new SortedDictionary<string, long>(claims, StringComparer.Ordinal)
                : none;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return none;
        }
    }

    /// <summary>
    /// Where the lock and the mark are kept: inside the git directory that every checkout of the repository
    /// shares, so that all of them, and every process whatever its temporary folder, draw from one place.
    /// A folder that is no repository keeps them under the machine's temporary folder.
    /// </summary>
    private string StateFolder()
    {
        string? folder = null;
        try
        {
            folder = SourceRepositories.Open(_sourceControl, mainCheckout).SharedFolder;
        }
        catch (Exception e) when (e is IOException or InvalidOperationException or Salon.SourceControl.SourceControlException)
        {
        }

        // In a repository the mark is the git directory's or nothing: one kept elsewhere for want of git
        // would not hold back a number the real one knows of.
        if (folder is null && _sourceControl.BelongsToRepository(mainCheckout))
        {
            throw new CatalogueException($"Git could not say where the repository at {mainCheckout} keeps its own files, so no address can be given safely. Check that git 2.31 or later is on the path and that the repository is sound.");
        }

        if (folder is null)
        {
            var name = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(mainCheckout).TrimEnd(Path.DirectorySeparatorChar).ToUpperInvariant())))[..16];
            folder = Path.Combine(Path.GetTempPath(), "salon", "catalogues", name);
        }

        return folder;
    }

    private void Replace(string path, SortedDictionary<string, long> next, SortedDictionary<string, long>? claims = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var pending = path + "." + Guid.NewGuid().ToString("N")[..12];
        try
        {
            File.WriteAllText(pending, JsonSerializer.Serialize(new Document(prefix, next, claims is { Count: > 0 } ? claims : null), Json) + "\n");
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    File.Move(pending, path, overwrite: true);
                    return;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException && attempt < 40)
                {
                    // Something has the file open for a moment.
                    Thread.Sleep(50);
                }
            }
        }
        finally
        {
            File.Delete(pending);
        }
    }

    private FileStream Hold(string kept)
    {
        var path = Path.Combine(kept, "catalogue.lock");
        var since = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (since.Elapsed < LockWait)
            {
                Thread.Sleep(20);
            }
            catch (IOException)
            {
                throw new CatalogueException($"Another salon is giving out an address from {FilePath}. Try again.");
            }
        }
    }

    private sealed record Document(
        string? Prefix,
        IDictionary<string, long>? Next,
        [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] IDictionary<string, long>? Claims = null);
}
