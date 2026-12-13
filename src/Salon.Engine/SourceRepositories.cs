using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>How the classes that only read a repository open it through source control.</summary>
internal static class SourceRepositories
{
    public static ISourceControl Default() => new GitSourceControl();

    public static IRepository Open(ISourceControl sourceControl, string folder) =>
        sourceControl.Open(folder, new Signature(SalonAuthor.Name, SalonAuthor.Email));

    /// <summary>Opens a folder's repository; a folder in none throws <see cref="GitException"/>, as the callers have always had.</summary>
    public static IRepository OpenOrThrow(ISourceControl sourceControl, string folder)
    {
        try
        {
            return Open(sourceControl, folder);
        }
        catch (SourceControlException)
        {
            throw new GitException($"'{folder}' is not inside a git repository.");
        }
    }
}
