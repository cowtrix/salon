using Salon.Core;

namespace Salon.Engine;

/// <summary>A shared submodule: its path in the consumer and the folder of the listed repository behind it.</summary>
public sealed record SharedLibrary(string Path, string Folder);

/// <summary>What the setting <c>sharedSubmodules</c> comes to on this machine.</summary>
public abstract record SharedSubmodules
{
    /// <summary>The consumer's listed key, and the library of each submodule the setting names.</summary>
    public sealed record Resolved(string Consumer, IReadOnlyList<SharedLibrary> Libraries) : SharedSubmodules;

    public sealed record Unresolved(string Reason) : SharedSubmodules;

    /// <summary>
    /// Null where the setting names no submodule, and neither <paramref name="list"/> nor <paramref name="gitmodules"/> is
    /// then read. Never throws for a setting that does not resolve, since not every caller may be stopped by one.
    /// </summary>
    /// <param name="mainRoot">The consumer's main checkout: the list holds no worktree.</param>
    /// <param name="list">The machine's list; null without a data folder.</param>
    /// <param name="gitmodules">The text of the consumer's <c>.gitmodules</c>, or null where it has none.</param>
    public static SharedSubmodules? Resolve(
        IReadOnlyDictionary<string, SharedSubmoduleConfig>? setting, string mainRoot, IRepositorySource? list, Func<string?> gitmodules)
    {
        if (setting is not { Count: > 0 })
        {
            return null;
        }

        var (first, named) = setting.First();
        IReadOnlyList<ListedRepository> listed;
        try
        {
            listed = list?.Read() ?? [];
        }
        catch (RepositoryListException e)
        {
            return Refuse(first, named.Repository, $"which cannot be looked up. {e.Message}");
        }

        if (listed.FirstOrDefault(r => RepositoryList.IsAt(r, mainRoot)) is not { } consumer)
        {
            return Refuse(first, named.Repository, $"but this repository, {mainRoot}, is not on this machine's list. 'salon repos add' lists it.");
        }

        var submodules = Desk.SubmodulePaths(gitmodules() ?? "");
        var libraries = new List<SharedLibrary>();
        foreach (var (path, shared) in setting)
        {
            var key = shared.Repository;
            if (listed.FirstOrDefault(r => r.Key == key) is not { } library)
            {
                return Refuse(path, key, "but this machine's list has no repository of that key. 'salon repos' shows the keys.");
            }

            if (key == consumer.Key)
            {
                return Refuse(path, key, "which is this repository itself.");
            }

            if (!File.Exists(System.IO.Path.Combine(library.Path, SalonConfig.RelativePath)))
            {
                return Refuse(path, key, $"but {library.Path} has no {SalonConfig.RelativePath}.");
            }

            if (!submodules.Contains(path))
            {
                return Refuse(path, key, "but .gitmodules has no submodule of that path.");
            }

            libraries.Add(new(path, library.Path));
        }

        return new Resolved(consumer.Key, libraries);
    }

    private static Unresolved Refuse(string path, string key, string why) =>
        new($"sharedSubmodules in {SalonConfig.RelativePath} gives '{path}' the repository '{key}', {why}");
}
