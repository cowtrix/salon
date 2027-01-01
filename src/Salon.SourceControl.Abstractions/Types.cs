namespace Salon.SourceControl;

/// <summary>
/// What an operation of source control could not do: a folder that is in no repository, a commit or branch
/// that is not there, a branch that is not where it was expected, or a repository that cannot be read.
/// Each member of the contract says which of these it throws this for, and which it reports otherwise.
/// </summary>
public class SourceControlException(string message) : Exception(message);

/// <summary>A name and an email: who a commit is made by.</summary>
public sealed record Signature(string Name, string Email);

/// <summary>
/// What a commit says of itself. <see cref="Parents"/> are commit ids, none for a first commit.
/// <see cref="BySalon"/> is whether salon made it: its author is the one the repository was opened with, and its
/// subject begins as the implementation begins salon's. <see cref="Time"/> is when the commit was made, to the second or
/// finer, with the offset it was made at.
/// </summary>
public sealed record CommitInfo(IReadOnlyList<string> Parents, Signature Author, string Subject, bool BySalon, DateTimeOffset Time);

/// <summary>One commit of a history: its id and what <see cref="IRepository.Describe"/> says of it.</summary>
public sealed record LogEntry(string Commit, CommitInfo Info);

/// <summary>
/// A submodule as <see cref="IRepository.FillSubmodules"/> answers it. <see cref="Path"/> is from the top of the folder
/// that was filled, with forward slashes.
/// </summary>
public sealed record Submodule(string Path, bool Filled);

/// <summary>
/// A submodule of a commit as <see cref="IRepository.SubmodulesAt"/> answers it. <see cref="Commit"/> is the id its pointer
/// holds there, of a commit of the submodule.
/// </summary>
public sealed record SubmodulePointer(string Path, string Commit);

/// <summary>Which way a pointer went in the submodule's history.</summary>
public enum PointerWay
{
    /// <summary>The old commit lies behind the new one, or is it.</summary>
    Forward,

    /// <summary>The new commit lies behind the old one.</summary>
    Back,

    /// <summary>Neither of the two lies behind the other.</summary>
    Aside,
}

/// <summary>
/// A moved pointer, as <see cref="IRepository.MoveSubmodule"/> answers it. <see cref="From"/> and <see cref="To"/> are ids
/// of commits of the submodule. <see cref="Subjects"/> are those of the commits that one of the two has and the other has
/// not, newest first, at most 20: what was gained going <see cref="PointerWay.Forward"/>, what was lost going
/// <see cref="PointerWay.Back"/>, and both going <see cref="PointerWay.Aside"/>.
/// </summary>
public sealed record SubmoduleMove(string From, string To, PointerWay Way, IReadOnlyList<string> Subjects);

/// <summary>
/// A library behind a submodule: the submodule's <see cref="Path"/> from the top, with forward slashes, and the
/// <see cref="Folder"/> of the library's own repository.
/// </summary>
public sealed record SubmoduleLibrary(string Path, string Folder);

/// <summary>
/// The libraries of a repository, as <see cref="IRepository.WithLibraries"/> is told them. <see cref="Consumer"/> is the key
/// the repository itself is listed by, which its branches in a library are named with: <c>consumer/&lt;key&gt;/…</c>.
/// </summary>
public sealed record SubmoduleLibraries(string Consumer, IReadOnlyList<SubmoduleLibrary> Libraries)
{
    /// <summary>Set where the repository has opted in and its libraries cannot be told; there are then none in <see cref="Libraries"/>.</summary>
    public UnresolvedLibraries? Unresolved { get; init; }
}

/// <summary>
/// Why the libraries of a repository cannot be told, in words a person can act on, and the <see cref="Paths"/> of the
/// submodules that a library may stand for; null where any may.
/// </summary>
public sealed record UnresolvedLibraries(string Reason, IReadOnlyList<string>? Paths);

/// <summary>
/// A pointer of a submodule with a library that is not merged: the commits the library <see cref="Lacks"/>, or none where
/// the merge bases record different pointers.
/// </summary>
public sealed record UnmergedPointer(string Path, IReadOnlyList<string> Lacks);

/// <summary>
/// A merge that is not made because the libraries cannot be told (<see cref="SubmoduleLibraries.Unresolved"/>). The
/// message is the reason. What mends it moves no branch.
/// </summary>
public sealed class UnresolvedLibrariesException(string message) : SourceControlException(message);

/// <summary>
/// A library whose branch <see cref="IRepository.SetLibraryBranches"/> did not set: the submodule's <see cref="Path"/> from
/// the top, and <see cref="Why"/>, in words a person can act on.
/// </summary>
public sealed record LibraryBranchNotSet(string Path, string Why);

/// <summary>
/// A working copy of a commit in a folder of its own, made by <see cref="IRepository.AddWorkingCopy"/>.
/// <see cref="Folder"/> is where it is. <see cref="Token"/> is what the implementation recorded when it was made, so that
/// nothing written into the folder afterwards can redirect later operations; callers keep it and pass it back whole.
/// </summary>
public sealed record WorkingCopy(string Folder, string Token)
{
    /// <summary>An entry the source control keeps for itself, excluded from the project's files.</summary>
    public string? PrivateEntry { get; init; }
}

/// <summary>The folders working copies are made in, which tasks of one repository share.</summary>
public static class WorkingCopyFolders
{
    private const int Attempts = 50;

    /// <summary>
    /// Makes a folder and those above it. A task that ends removes the shared folders above its working copies when
    /// they are empty, which may happen between one level being made and the next, so a failure is tried again.
    /// </summary>
    public static void Make(string folder)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                Directory.CreateDirectory(folder);
                return;
            }
            catch (Exception e) when (attempt < Attempts && e is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(10);
            }
        }
    }

    /// <summary>
    /// Throws where one of the paths, from <paramref name="folder"/> and with forward slashes, runs through a folder
    /// that is a link: writing or removing there would reach what the link points at.
    /// </summary>
    public static void RequireNoLink(string folder, IReadOnlyList<string> paths)
    {
        foreach (var path in paths)
        {
            if (ThroughLink(folder, path))
            {
                throw new SourceControlException($"'{path}' is reached through a link.");
            }
        }
    }

    /// <summary>
    /// Whether a path from <paramref name="folder"/>, with forward slashes, runs through a folder that is a link. A path
    /// that ends in a slash asks of its last folder too.
    /// </summary>
    public static bool ThroughLink(string folder, string path)
    {
        for (var end = path.IndexOf('/'); end >= 0; end = path.IndexOf('/', end + 1))
        {
            if (new DirectoryInfo(Path.Combine(folder, path[..end])).LinkTarget is not null)
            {
                return true;
            }
        }

        return false;
    }
}
