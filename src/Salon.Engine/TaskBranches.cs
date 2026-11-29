using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>Salon's own logic over a repository's branches: what a task branch may be moved back over.</summary>
internal static class TaskBranches
{
    /// <summary>True when <paramref name="commit"/> is a single salon-authored commit on top of <paramref name="parent"/>.</summary>
    public static bool IsSalonChildOf(this IRepository repository, string commit, string parent)
    {
        var info = repository.Describe(commit);
        return info.Parents.Count == 1 && info.Parents[0] == parent
            && info.Author.Name == Git.AuthorName && info.Author.Email == Git.AuthorEmail
            && info.Subject.StartsWith(Git.CommitPrefix, StringComparison.Ordinal);
    }

    /// <summary>
    /// Puts the branch back to where an interrupted attempt began. The branch may be there already,
    /// or one commit ahead if the attempt was cut off between its commit and its step-finished event.
    /// </summary>
    public static void RewindBranch(this IRepository repository, string branch, string commit)
    {
        var current = repository.ResolveBranch(branch);
        if (current == commit)
        {
            return;
        }

        if (!repository.IsSalonChildOf(current, commit))
        {
            throw new GitException($"Branch '{branch}' was moved outside salon. It is at {current}; the task expects {commit} or its direct child.");
        }

        repository.AdvanceBranch(branch, commit, current);
    }
}
