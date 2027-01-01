using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// A source control whose repositories are given the libraries behind their shared submodules: what the setting
/// <c>sharedSubmodules</c> of the main checkout's configuration and this machine's list come to when they are asked for.
/// A setting that does not resolve gives none and says why, and opening never fails for one.
/// </summary>
/// <param name="dataFolder">The data folder that holds this machine's list.</param>
public sealed class LibrarySourceControl(ISourceControl inner, string dataFolder) : ISourceControl
{
    public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;

    public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

    public IRepository Open(string folder, Signature author)
    {
        var repository = inner.Open(folder, author);
        return repository.WithLibraries(() => Given(repository, inner, dataFolder));
    }

    /// <summary>
    /// The libraries <paramref name="repository"/> is given as things stand; null where it has not opted in. Where it has
    /// and the setting cannot be read or resolved, none, with why. Never throws.
    /// </summary>
    /// <param name="source">What the list is read with.</param>
    // Asked also after a merge has moved the branch, where anything thrown would make a merge that was made read as failed.
    internal static SubmoduleLibraries? Given(IRepository repository, ISourceControl source, string dataFolder)
    {
        IReadOnlyDictionary<string, SharedSubmoduleConfig>? setting;
        try
        {
            setting = ConfigLoader.Load(repository.MainRootFolder).SharedSubmodules;
        }
        catch (Exception e)
        {
            return NamesTheSetting(repository)
                ? Unresolved($"sharedSubmodules cannot be read, so which submodules are shared is not known. {e.Message}", null)
                : null;
        }

        if (setting is not { Count: > 0 })
        {
            return null;
        }

        IReadOnlyList<string>? paths = null;
        try
        {
            var mainRoot = repository.MainRootFolder;
            // Beside the configuration that names its paths, and read without a git call.
            var gitmodules = Path.Combine(mainRoot, ".gitmodules");
            var modules = File.Exists(gitmodules) ? File.ReadAllText(gitmodules) : null;
            // A path that names no submodule may be a slip for any of them.
            var submodules = Desk.SubmodulePaths(modules ?? "");
            paths = setting.Keys.All(submodules.Contains) ? [.. setting.Keys] : null;
            // The list is given the inner source control, or it would ask this one for libraries while it answers.
            return SharedSubmodules.Resolve(setting, mainRoot, new RepositoryList(dataFolder, source), () => modules) switch
            {
                SharedSubmodules.Resolved resolved => new SubmoduleLibraries(
                    resolved.Consumer, [.. resolved.Libraries.Select(library => new SubmoduleLibrary(library.Path, library.Folder))]),
                SharedSubmodules.Unresolved unresolved => Unresolved(unresolved.Reason, paths),
                _ => null,
            };
        }
        catch (Exception e)
        {
            return Unresolved($"sharedSubmodules in {SalonConfig.RelativePath} cannot be resolved. {e.Message}", paths);
        }
    }

    private static SubmoduleLibraries Unresolved(string reason, IReadOnlyList<string>? paths) =>
        new("", []) { Unresolved = new(reason, paths) };

    /// <summary>
    /// Whether a configuration that cannot be read is of a repository that opted in: its text, or the copy committed at
    /// the head, names the setting.
    /// </summary>
    private static bool NamesTheSetting(IRepository repository)
    {
        static bool Names(Func<string?> read)
        {
            try
            {
                return read()?.Contains("sharedSubmodules", StringComparison.Ordinal) == true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        return Names(() => File.ReadAllText(Path.Combine(repository.MainRootFolder, SalonConfig.RelativePath)))
            || Names(() => repository.ReadFileAt(repository.Head(), SalonConfig.RelativePath));
    }
}
