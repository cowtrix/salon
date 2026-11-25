namespace Salon.UI;

/// <summary>A folder by name and whole path. Listed means it is the root of a repository already on the list.</summary>
public sealed record FolderEntry(string Name, string Path, bool Repository, bool Listed);

/// <summary>
/// The folders inside one folder. The empty <see cref="Path"/> is the drives, on a system that has them. A listing
/// without a <see cref="Parent"/> has nothing above it. With a <see cref="Problem"/> the folder could not be listed.
/// </summary>
public sealed record FolderListing(
    string Path,
    string? Parent,
    IReadOnlyList<FolderEntry> Folders,
    bool Repository = false,
    bool Listed = false,
    string? Problem = null);

/// <summary>The folders of the machine the server runs on, for choosing one on a page. Nothing is changed by looking.</summary>
public interface IFolders
{
    /// <summary>Without a path, the person's home folder. Never throws: what went wrong is in the listing.</summary>
    Task<FolderListing> ListAsync(string? path);
}
