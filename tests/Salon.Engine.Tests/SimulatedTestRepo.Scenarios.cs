using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Engine.Tests;

/// <summary>
/// What the next engine tests ask of the simulated repository where the git-based ones called git by hand: awkward
/// states to put it in, and what it holds, in salon's words. A name that is not a commit, branch or tag throws.
/// </summary>
internal sealed partial class SimulatedTestRepo
{
    /// <summary>Checks a commit out with no branch (the head's own when none is given): the checked-out branch is then null.</summary>
    public void DetachHead(string? commit = null) => _source.DetachHead(Root, commit ?? _repository.Head());

    /// <summary>Checks a branch out in the main checkout.</summary>
    public void CheckOutBranch(string branch) => _source.CheckOutBranch(Root, branch);

    /// <summary>Makes a branch at a commit (the head's when none is given) and checks it out.</summary>
    public void StartBranch(string branch, string? commit = null)
    {
        _repository.CreateBranch(branch, commit ?? _repository.Head());
        _source.CheckOutBranch(Root, branch);
    }

    /// <summary>Makes a branch at a commit, as a test that sets one up by hand does.</summary>
    public void CreateBranchAt(string branch, string commit) => _repository.CreateBranch(branch, commit);

    /// <summary>Moves a branch to a commit with no check of where it was.</summary>
    public void MoveBranch(string branch, string commit) => _source.MoveBranch(Root, branch, commit);

    public void NeverFastForwardOnMerge() => _source.NeverFastForwardOnMerge(Root);

    public void DeleteTag(string name) => _source.DeleteTag(Root, name);

    public string MessageOf(string commit) => _source.MessageOf(Root, commit);

    /// <summary>Deletes a branch, wherever it is at.</summary>
    public void DeleteBranch(string branch) => _repository.DeleteBranch(branch, _repository.ResolveBranch(branch));

    /// <summary>Tags a commit as a person does, and returns the name used (see the contract: a name already taken gets a number).</summary>
    public string TagAt(string name, string commit) => _repository.Tag(name, commit);

    /// <summary>Puts a file, or a folder's files, of the main checkout back to what the head holds; "." is all of it.</summary>
    public void RestoreFromHead(string path) => _source.RestorePath(Root, path);

    /// <summary>Everything a failed merge-back must leave alone; two are equal when it did.</summary>
    public RepositorySnapshot TakeSnapshot() => _source.Snapshot(Root);

    /// <summary>
    /// Begins merging a branch into the main checkout and stops at its conflicts, as a person's merge (or, with another
    /// <paramref name="what"/>, another operation) that needs them would. Returns the unmerged paths.
    /// </summary>
    public string[] LeaveConflictedMerge(string branch, string what = "a merge") =>
        [.. _source.LeaveConflictedMerge(Root, _repository.ResolveBranch(branch), what)];

    /// <summary>The paths left unmerged.</summary>
    public string[] UnmergedPaths() => [.. _source.UnmergedPaths(Root)];

    /// <summary>What the main checkout is in the middle of, or null.</summary>
    public string? UnderWay() => _repository.UnderWay();

    /// <summary>Marks the main checkout as in the middle of something, with no paths unmerged.</summary>
    public void MarkUnderWay(string what) => _source.MarkUnderWay(Root, what);

    /// <summary>Merges a branch into what is checked out, as the person does by hand. Throws with the reason when it is not done.</summary>
    public void MergeByHand(string branch)
    {
        var refused = _source.MergeByHand(Root, _repository.ResolveBranch(branch), $"Merge branch '{branch}'", Author);
        if (refused is not null)
        {
            throw new InvalidOperationException(refused);
        }
    }

    /// <summary>Commits only the given path of the main checkout (new, changed or deleted), leaving other changes.</summary>
    public string CommitPath(string path, string message) => _source.CommitMainCheckoutPaths(Root, [path], message, Author);

    /// <summary>The paths of the main checkout that are changed against the head, in order, ignored files left out.</summary>
    public string[] ChangedPaths() => [.. _source.ChangedInMainCheckout(Root)];

    /// <summary>The id of what a name is: a commit id, branch, tag or HEAD. Throws when it is none.</summary>
    public string Resolve(string name) =>
        _repository.ResolveCommit(name) ?? throw new InvalidOperationException($"'{name}' names no commit.");

    /// <summary>The id of a tag.</summary>
    public string TagId(string tag) => _source.TagId(Root, tag);

    /// <summary>The id of the file at a path in a commit (or on a branch or tag, named): equal when the text is.</summary>
    public string FileId(string rev, string path) => _source.FileId(Root, Resolve(rev), path);

    /// <summary>The first parent of a commit (or of what a branch or tag is at).</summary>
    public string Before(string rev) => _repository.Describe(Resolve(rev)).Parents[0];

    /// <summary>Every parent of a commit, in order: two for a merge.</summary>
    public string[] Parents(string rev) => [.. _repository.Describe(Resolve(rev)).Parents];

    /// <summary>The subject of a commit.</summary>
    public string SubjectOf(string rev) => _repository.Describe(Resolve(rev)).Subject;

    /// <summary>Who made a commit, as <c>name &lt;email&gt;</c>.</summary>
    public string AuthorOf(string rev)
    {
        var author = _repository.Describe(Resolve(rev)).Author;
        return $"{author.Name} <{author.Email}>";
    }

    /// <summary>The files a commit changed against its first parent, in order.</summary>
    public string[] ChangedIn(string rev) => [.. _source.ChangedInCommit(Root, Resolve(rev))];

    /// <summary>How many commits are behind a commit, or, given <paramref name="notIn"/>, how many of them that one does not have.</summary>
    public int CommitCount(string rev, string? notIn = null) =>
        _source.CountCommits(Root, Resolve(rev), notIn is null ? null : Resolve(notIn));

    /// <summary>The subjects of the commits behind <paramref name="to"/> that <paramref name="from"/> does not have, newest first.</summary>
    public string[] SubjectsBetween(string from, string to) => [.. _source.SubjectsBetween(Root, Resolve(from), Resolve(to))];

    /// <summary>Every file of a branch's (or commit's) tree, in order.</summary>
    public string[] FilesOf(string rev) => [.. _source.FilesOfCommit(Root, Resolve(rev))];

    /// <summary>Whether a commit is, or is behind, another.</summary>
    public bool IsAncestor(string commit, string of) => _repository.IsAncestor(Resolve(commit), Resolve(of));

    /// <summary>
    /// Makes a commit on a parent, its files the parent's with the given ones laid over (a null text deletes), and
    /// returns its id. No branch moves and nothing is checked out.
    /// </summary>
    public string MakeCommit(string parent, IReadOnlyDictionary<string, string?> files, string message) =>
        _source.MakeCommit(Root, Resolve(parent), files, message, Author);

    /// <summary>
    /// Makes a merge of two commits as a person who resolved it would, the given files laid over what merged cleanly,
    /// and returns its id. No branch moves.
    /// </summary>
    public string MakeMerge(string first, string second, IReadOnlyDictionary<string, string?> files, string message) =>
        _source.MakeMerge(Root, Resolve(first), Resolve(second), files, message, new Signature("A Person", "person@localhost"));

    /// <summary>The simulation's text of what changed from one commit to another.</summary>
    public string Diff(string from, string to) =>
        _repository.ReadDiff(Resolve(from), Resolve(to)) ?? throw new InvalidOperationException("No diff.");

    /// <summary>Writes that text into a file.</summary>
    public void WriteDiff(string from, string to, string file) => _repository.WriteDiff(Resolve(from), Resolve(to), file);

    /// <summary>Sets the name the person has given for their own commits; empty for none.</summary>
    public void ConfigureUserName(string name) => _source.ConfigureUserName(Root, name);

    /// <summary>The name the person has given for their own commits; empty for none.</summary>
    public string UserName() => _repository.UserName();

    /// <summary>Whether the main checkout holds changes not committed, ignored files not counted.</summary>
    public bool HasChanges() => _repository.HasUncommittedChanges();
}
