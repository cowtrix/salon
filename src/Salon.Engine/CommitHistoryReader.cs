using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>The history of what a repository's main checkout has checked out: its head, and the commits from it.</summary>
public sealed record HeadHistory(string Head, IReadOnlyList<LogEntry> Commits);

/// <summary>Reads the last commits of a repository's checked-out head.</summary>
public sealed class CommitHistoryReader(ISourceControl sourceControl)
{
    /// <summary>
    /// The last <paramref name="count"/> commits, newest first. Null, with no log read, where the head is still
    /// <paramref name="known"/>. Throws <see cref="SourceControlException"/> where the folder is in no repository or
    /// the repository has no commit.
    /// </summary>
    public HeadHistory? Read(string folder, int count, string? known)
    {
        var repository = SourceRepositories.Open(sourceControl, folder);
        var head = repository.Head();
        return head == known ? null : new HeadHistory(head, repository.Log(head, count));
    }
}
