using Salon.Core;

namespace Salon.Engine;

/// <summary>The plans of a repository that have an address, as their documents stand in a checkout.</summary>
public static class PlanFiles
{
    /// <summary>The documents that are a plan, as paths from the top of the checkout with forward slashes.</summary>
    public static IReadOnlyList<string> PathsOf(string checkout, Address plan)
    {
        var folder = Path.Combine(checkout, Plans.Folder);
        return !Directory.Exists(folder)
            ? []
            : [.. Directory.EnumerateFiles(folder, "*.md")
                .Select(Path.GetFileName)
                .Where(name => Plans.AddressOf(name!) == plan)
                .Order(StringComparer.Ordinal)
                .Select(name => $"{Plans.Folder}/{name}")];
    }

    /// <summary>Every such plan under a folder that holds the repository's files, in the order of their numbers.</summary>
    public static IReadOnlyList<PlanDocument> Read(string checkout)
    {
        var folder = Path.Combine(checkout, Plans.Folder);
        if (!Directory.Exists(folder))
        {
            return [];
        }

        return [.. Directory.EnumerateFiles(folder, "*.md")
            .Select(path => (path, address: Plans.AddressOf(Path.GetFileName(path))))
            .Where(file => file.address is not null)
            .OrderBy(file => file.address!.Value.Prefix, StringComparer.Ordinal).ThenBy(file => file.address!.Value.Number).ThenBy(file => file.path, StringComparer.Ordinal)
            .Select(file => Plans.Read(file.address!.Value, File.ReadAllText(file.path)))];
    }
}
