using System.Security;
using Salon.Engine;
using Salon.UI;

namespace Salon.Cli;

/// <summary>
/// Lists this machine's folders for a page to choose from. Hidden and system folders and names beginning with a
/// dot are left out. A folder counts as a repository when it holds a <c>.git</c>, without asking git.
/// </summary>
internal sealed class MachineFolders(IRepositorySource repositories, Func<string, bool>? isRepository = null) : IFolders
{
    private readonly Func<string, bool> _isRepository = isRepository ?? (folder => Path.Exists(Path.Combine(folder, ".git")));

    private static readonly StringComparer PathComparer =
        OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private static readonly EnumerationOptions Visible = new() { AttributesToSkip = FileAttributes.Hidden | FileAttributes.System, IgnoreInaccessible = false };

    public Task<FolderListing> ListAsync(string? path) => Task.Run(() => List(path));

    private FolderListing List(string? path)
    {
        path = path?.Trim() ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        try
        {
            var listed = repositories.Read().Select(r => Whole(r.Path)).ToHashSet(PathComparer);
            if (path.Length == 0)
            {
                if (OperatingSystem.IsWindows())
                {
                    var drives = DriveInfo.GetDrives().Where(d => d.IsReady).Select(d => Entry(d.Name, d.Name, listed)).ToList();
                    return new FolderListing("", null, drives);
                }

                path = "/";
            }

            if (!Path.IsPathFullyQualified(path))
            {
                return Failed(path, "Give the whole path of a folder.");
            }

            var folder = Whole(path);
            if (!Directory.Exists(folder))
            {
                return Failed(folder, $"There is no folder at {folder}.");
            }

            var folders = Directory.EnumerateDirectories(folder, "*", Visible)
                .Select(child => (Name: Path.GetFileName(child), Path: child))
                .Where(child => !child.Name.StartsWith('.'))
                .OrderBy(child => child.Name, StringComparer.OrdinalIgnoreCase)
                .Select(child => Entry(child.Name, child.Path, listed))
                .ToList();
            var parent = Path.GetDirectoryName(folder) ?? (OperatingSystem.IsWindows() ? "" : null);
            return new FolderListing(folder, parent, folders, _isRepository(folder), listed.Contains(folder));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException or RepositoryListException)
        {
            return Failed(path, e.Message);
        }
    }

    private FolderEntry Entry(string name, string path, HashSet<string> listed) =>
        new(name, path, _isRepository(path), listed.Contains(Whole(path)));

    private static string Whole(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));

    private static FolderListing Failed(string path, string problem) => new(path, null, [], Problem: problem);
}
