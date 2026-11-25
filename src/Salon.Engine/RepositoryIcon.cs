using System.Collections.Concurrent;

namespace Salon.Engine;

/// <summary>
/// A repository's own picture for the page: <c>docs/salon/icon.svg</c>, <c>.png</c>, <c>.jpg</c> or <c>.webp</c>, the
/// first of those that is there. Given as a data address so that no page reaches into the repository.
/// </summary>
public static class RepositoryIcon
{
    public const long Largest = 256 * 1024;

    private static readonly (string Extension, string Type)[] Kinds =
    [
        (".svg", "image/svg+xml"), (".png", "image/png"), (".jpg", "image/jpeg"), (".webp", "image/webp"),
    ];

    private static readonly ConcurrentDictionary<string, (DateTime Written, long Length, string Address)> Read = new();

    /// <summary>Null when the repository has no icon, or it is larger than <see cref="Largest"/> or cannot be read.</summary>
    public static string? DataAddress(string repositoryRoot)
    {
        foreach (var (extension, type) in Kinds)
        {
            var file = new FileInfo(Path.Combine(repositoryRoot, "docs", "salon", "icon" + extension));
            try
            {
                if (!file.Exists || file.Length is 0 or > Largest)
                {
                    continue;
                }

                if (Read.TryGetValue(file.FullName, out var known) && known.Written == file.LastWriteTimeUtc && known.Length == file.Length)
                {
                    return known.Address;
                }

                var address = $"data:{type};base64,{Convert.ToBase64String(File.ReadAllBytes(file.FullName))}";
                Read[file.FullName] = (file.LastWriteTimeUtc, file.Length, address);
                return address;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }

        return null;
    }
}
