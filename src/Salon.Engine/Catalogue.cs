using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Core;

namespace Salon.Engine;

public sealed class CatalogueException(string message) : Exception(message);

/// <summary>
/// Hands out a repository's addresses, of whatever kind, and never the same one twice. All it keeps is the
/// next number of each kind, in one file in the repository's main checkout, where every task of the
/// repository draws from the same counters. It knows nothing of what any kind is or where its things live.
/// </summary>
/// <param name="mainCheckout">The root of the repository's main checkout, not of a worktree.</param>
public sealed class Catalogue(string mainCheckout, string prefix)
{
    public const string RelativePath = "docs/salon/catalogue.json";

    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(10);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        NewLine = "\n",
    };

    public string FilePath { get; } = Path.Combine(mainCheckout, RelativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>
    /// The next address of a kind: above every number of that kind this has given, and above
    /// <paramref name="inUse"/>, the highest the caller knows to be in use, so that counters which were lost
    /// or put back cannot give an address a second time. The file is written before the address is given.
    /// </summary>
    public Address Mint(string kind, long inUse = 0)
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
            using var held = Hold();
            var next = Read();
            var number = Math.Max(Math.Max(next.GetValueOrDefault(kind, 1), checked(inUse + 1)), 1);
            next[kind] = checked(number + 1);
            Write(next);
            return new Address(prefix, kind, number);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or OverflowException)
        {
            throw new CatalogueException($"The catalogue at {FilePath} could not be read or written: {e.Message}");
        }
    }

    /// <summary>The next number of each kind as the file gives it. Empty when there is no file yet.</summary>
    private SortedDictionary<string, long> Read()
    {
        string text;
        try
        {
            text = File.ReadAllText(FilePath);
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
            throw new CatalogueException($"The catalogue at {FilePath} cannot be understood: {e.Message} Mend it; deleting it is safe only if nothing but tasks has an address.");
        }

        if (document?.Next is null || document.Next.Any(n => !Addresses.IsKind(n.Key) || n.Value < 1))
        {
            throw new CatalogueException($"The catalogue at {FilePath} cannot be understood: it gives no next number, or one that is not of a kind or is under 1.");
        }

        if (document.Prefix != prefix)
        {
            throw new CatalogueException($"The catalogue at {FilePath} is of the prefix '{document.Prefix}', and this repository's is '{prefix}'. A project keeps one prefix: set it back in salon.json, or mend the catalogue.");
        }

        return new SortedDictionary<string, long>(document.Next, StringComparer.Ordinal);
    }

    private void Write(SortedDictionary<string, long> next)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var pending = FilePath + "." + Guid.NewGuid().ToString("N")[..12];
        try
        {
            File.WriteAllText(pending, JsonSerializer.Serialize(new Document(prefix, next), Json) + "\n");
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    File.Move(pending, FilePath, overwrite: true);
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

    /// <summary>The lock is kept outside the repository, so that nothing there shows as changed for it.</summary>
    private FileStream Hold()
    {
        var name = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(mainCheckout).TrimEnd(Path.DirectorySeparatorChar).ToUpperInvariant())))[..16];
        var folder = Path.Combine(Path.GetTempPath(), "salon", "locks");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, name + ".catalogue.lock");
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

    private sealed record Document(string? Prefix, IDictionary<string, long>? Next);
}
