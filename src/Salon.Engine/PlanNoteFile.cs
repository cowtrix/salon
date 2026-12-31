using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

public sealed class PlanNoteException(string message) : Exception(message);

/// <summary>Finds the folder a repository's plans keep their notes in.</summary>
public sealed class PlanNoteFolders(ISourceControl sourceControl)
{
    /// <summary>
    /// <see cref="PlanNoteFile.Folder"/> for the repository whose main checkout is <paramref name="repositoryRoot"/>,
    /// or null when the repository is not on the machine's list or the list cannot be read.
    /// </summary>
    public string? For(string dataFolder, string repositoryRoot)
    {
        try
        {
            var root = Path.GetFullPath(repositoryRoot);
            var listed = new RepositoryList(dataFolder, sourceControl).Read()
                .FirstOrDefault(r => string.Equals(Path.GetFullPath(r.Path), root, StringComparison.OrdinalIgnoreCase));
            return listed is null ? null : PlanNoteFile.Folder(dataFolder, listed.Key);
        }
        catch (RepositoryListException)
        {
            return null;
        }
    }
}

/// <summary>
/// The note left for one plan's owner: one text in a file on the machine, in the plan's folder under the
/// repository's in salon's data folder. Writing it replaces it whole, through a pending file moved over it.
/// </summary>
public sealed class PlanNoteFile(string repositoryFolder, Address plan)
{
    public const string FolderName = "plans";
    public const string FileName = "note.md";

    /// <summary>Where the plans of one repository keep what is theirs on the machine.</summary>
    /// <param name="repository">The repository's key on the machine's list.</param>
    public static string Folder(string dataFolder, string repository) => Path.Combine(dataFolder, FolderName, repository);

    public string FilePath { get; } = Path.Combine(repositoryFolder, plan.ToString(), FileName);

    /// <summary>The note, or null when none was left.</summary>
    public string? Read()
    {
        // Most plans have none, and each is asked after over and over: opening a file that is not there throws.
        if (!Path.Exists(FilePath))
        {
            return null;
        }

        try
        {
            using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd().Trim() is { Length: > 0 } text ? text : null;
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new PlanNoteException($"The note of plan {plan} at {FilePath} could not be read: {e.Message}");
        }
    }

    /// <summary>
    /// Keeps the text as the note, in place of any left before. Returns whether there was one. Throws
    /// <see cref="PlanNoteException"/> for a text <see cref="PlanNotes.Refusal"/> refuses, and when the file
    /// cannot be written, which leaves the note as it was.
    /// </summary>
    public bool Write(string text)
    {
        text = (text ?? "").ReplaceLineEndings("\n").Trim();
        if (PlanNotes.Refusal(text) is { } why)
        {
            throw new PlanNoteException(why);
        }

        var pending = $"{FilePath}.{Guid.NewGuid():N}.pending";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var replaced = File.Exists(FilePath);
            File.WriteAllText(pending, text + "\n");
            File.Move(pending, FilePath, overwrite: true);
            return replaced;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            try
            {
                File.Delete(pending);
            }
            catch (Exception again) when (again is IOException or UnauthorizedAccessException)
            {
            }

            throw new PlanNoteException($"The note of plan {plan} could not be kept at {FilePath}: {e.Message}");
        }
    }
}
