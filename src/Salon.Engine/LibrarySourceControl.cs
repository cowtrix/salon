using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// A source control whose repositories are given the libraries behind their shared submodules: what the setting
/// <c>sharedSubmodules</c> of the main checkout's configuration and this machine's list come to when they are asked for.
/// A setting that does not resolve gives none, and opening never fails for one: a task's start says why.
/// </summary>
/// <param name="dataFolder">The data folder that holds this machine's list.</param>
public sealed class LibrarySourceControl(ISourceControl inner, string dataFolder) : ISourceControl
{
    public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;

    public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

    public IRepository Open(string folder, Signature author)
    {
        var repository = inner.Open(folder, author);
        return repository.WithLibraries(() => Libraries(repository));
    }

    // A merge asks after it has moved the branch, where anything thrown would make a merge that was made read as failed.
    private SubmoduleLibraries? Libraries(IRepository repository)
    {
        try
        {
            var mainRoot = repository.MainRootFolder;
            var setting = ConfigLoader.Load(mainRoot).SharedSubmodules;
            // Beside the configuration that names its paths, and read without a git call.
            var gitmodules = Path.Combine(mainRoot, ".gitmodules");
            // The list is given the inner source control, or it would ask this one for libraries while it answers.
            return SharedSubmodules.Resolve(setting, mainRoot, new RepositoryList(dataFolder, inner),
                () => File.Exists(gitmodules) ? File.ReadAllText(gitmodules) : null) is SharedSubmodules.Resolved resolved
                ? new SubmoduleLibraries(resolved.Consumer, [.. resolved.Libraries.Select(library => new SubmoduleLibrary(library.Path, library.Folder))])
                : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
