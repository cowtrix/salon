using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>Plans' documents moved to another folder of the repository's branch, in one commit.</summary>
public static class PlanDocumentMoves
{
    /// <summary>Why a move cannot be committed where the repository stands; null, with the branch checked out, where it can.</summary>
    public static string? Refusal(IRepository repository, out string branch)
    {
        branch = repository.CheckedOutBranch() ?? "";
        if (branch.Length == 0)
        {
            return "The repository is on no branch, so the move cannot be committed. Switch to the repository's branch.";
        }

        return repository.UnderWay() is { } under
            ? $"The repository has {under} under way, so the move cannot be committed. Conclude or abort that first."
            : null;
    }

    /// <summary>Why a document cannot be moved as the head has it; null where the text on disk is the one committed.</summary>
    public static string? Uncommitted(IRepository repository, string head, string path, string text) =>
        repository.ReadFileAt(head, path) is not { } committed || Plain(committed) != Plain(text)
            ? $"{path} has changes that are not committed. Commit or undo them."
            : null;

    /// <summary>
    /// Moves each document from its path to its new one, as a commit made in a working copy of the head, and takes
    /// the branch up to it. Where landings are squashed the branch is kept linear, so it is moved up to the commit
    /// and never merged. The commit that holds the move, or else why nothing is moved.
    /// </summary>
    /// <param name="name">Names the working copy's folder.</param>
    public static (string? Commit, string? Refusal) Move(IRepository repository, string branch, string name, IReadOnlyList<(string From, string To)> moves, CommitMessage message)
    {
        var main = repository.MainRootFolder;
        var copies = Path.Combine(Driver.WorktreeRootOf(main, name), $"move-{Guid.NewGuid():N}"[..13]);
        var copy = repository.AddWorkingCopy(copies, repository.Head());
        string commit;
        try
        {
            foreach (var (from, to) in moves)
            {
                var target = Path.Combine(copy.Folder, to);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Move(Path.Combine(copy.Folder, from), target);
            }

            commit = repository.CommitAll(copy, message)!;
        }
        finally
        {
            repository.RemoveWorkingCopy(copy.Folder);
        }

        var moved = ConfigLoader.Load(main).LandAs == SalonConfig.Squash ? repository.FastForward(commit) : repository.Merge(commit, message);
        return moved is { } said
            ? (null, $"Nothing is moved: the move could not be merged into {branch}: {(said.Length > 400 ? $"{said[..400]}…" : said).ReplaceLineEndings(" ")}")
            : (repository.Head(), null);
    }

    private static string Plain(string text) => text.TrimStart('\uFEFF').ReplaceLineEndings("\n");
}
