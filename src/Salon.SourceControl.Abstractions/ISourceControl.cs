namespace Salon.SourceControl;

/// <summary>
/// The way salon reaches source control. An implementation is held to what each comment here promises, so that
/// two of them pass one suite.
/// </summary>
public interface ISourceControl
{
    /// <summary>
    /// Opens the repository a folder is in. <paramref name="author"/> is who every commit salon makes through the
    /// result is by; it is given once here and not with each call.
    /// Throws <see cref="SourceControlException"/> when the folder does not exist or is in no repository.
    /// Nothing in the repository is changed.
    /// </summary>
    IRepository Open(string folder, Signature author);

    /// <summary>
    /// Whether a folder belongs to a repository: it, or a folder above it, is marked as a checkout of one. True also
    /// where that repository is broken or cannot be reached, so that <see cref="Open"/> throws for the folder; true
    /// wherever <see cref="Open"/> does not throw. False for a folder that is not there. Never throws, and changes
    /// nothing.
    /// </summary>
    bool BelongsToRepository(string folder);

    /// <summary>
    /// The names of environment variables that point a command at another repository or checkout than that of the
    /// folder it is started in, for whoever starts one to take out. It need not be every variable that changes what a
    /// command reads or writes. Empty where no variable does.
    /// </summary>
    IReadOnlyList<string> RepositoryVariables { get; }
}

/// <summary>A file of a commit. <see cref="Content"/> is null where <see cref="Size"/> is over the limit asked for.</summary>
public sealed record CommittedFile(long Size, byte[]? Content);

/// <summary>
/// A repository, reached from one folder of it. A commit is named by an id the repository gave it: text that is
/// the same each time it is asked for. Unless a member says otherwise, a commit, branch or path that is not there
/// makes it throw <see cref="SourceControlException"/>.
/// </summary>
public interface IRepository
{
    /// <summary>The top folder of the checkout the opened folder is in, as a full path.</summary>
    string RootFolder { get; }

    /// <summary>
    /// The top folder of the main checkout: the one the repository was made in. Equal to <see cref="RootFolder"/>
    /// when the opened folder is in the main checkout; another folder when it is in a working copy added apart from it.
    /// Only means something where a repository has working copies apart from its main checkout.
    /// </summary>
    string MainRootFolder { get; }

    /// <summary>
    /// A folder inside the repository's own storage, as a full path, that exists, is shared by every checkout and
    /// working copy of the repository, and that no checkout can put back or overwrite. Salon keeps small state in it.
    /// Throws <see cref="SourceControlException"/> when the repository cannot say where that is.
    /// </summary>
    string SharedFolder { get; }

    /// <summary>The id of the commit checked out in the main checkout. Throws when there is none yet.</summary>
    string Head();

    /// <summary>The name of the branch checked out in the main checkout, or null when no branch is (a commit is).</summary>
    string? CheckedOutBranch();

    /// <summary>The id of the commit a branch is at. Throws when there is no such branch.</summary>
    string ResolveBranch(string branch);

    /// <summary>Whether a branch of that name exists. Never throws for a missing branch.</summary>
    bool BranchExists(string branch);

    /// <summary>
    /// Every branch's short name, slashes kept, with the id of the commit it is at, as one answer. Empty when there
    /// are no branches. Never throws for a missing branch.
    /// </summary>
    IReadOnlyDictionary<string, string> BranchTips();

    /// <summary>
    /// Makes a branch at a commit, only if no branch of that name exists. Throws when it exists, even if at that
    /// commit, or when the commit is not there. Nothing is changed when it throws.
    /// </summary>
    void CreateBranch(string branch, string commit);

    /// <summary>
    /// Moves a branch to a commit, only if the branch is now at <paramref name="expected"/>.
    /// Throws, and moves nothing, when the branch is elsewhere or missing, or the commit is not there.
    /// Only makes sense where branches are moved from an expected commit; a source control without that
    /// can compare and then move, but cannot promise nothing moved it between.
    /// </summary>
    void AdvanceBranch(string branch, string commit, string expected);

    /// <summary>
    /// Deletes a branch, only if it is at <paramref name="expected"/>. True when deleted. False, with nothing
    /// changed, when the branch is missing or elsewhere. Never throws for those. Not for the checked-out branch.
    /// Only makes sense where branches are moved from an expected commit (see <see cref="AdvanceBranch"/>).
    /// </summary>
    bool DeleteBranch(string branch, string expected);

    /// <summary>
    /// Tags a commit and returns the name used. A tag is never moved: if <paramref name="name"/> is already a tag of
    /// another commit, the name used is the name with <c>-2</c> after it, or <c>-3</c>, and so on to the first free one.
    /// If a name already tags this very commit, that name is returned and nothing is changed.
    /// Throws when the commit is not there.
    /// </summary>
    string Tag(string name, string commit);

    /// <summary>The names of the tags that begin with <paramref name="prefix"/>, in ordinal order.</summary>
    IReadOnlyList<string> TagsBeginning(string prefix);

    /// <summary>A commit's parents, author and subject (the first line of its message). Throws when the commit is not there.</summary>
    CommitInfo Describe(string commit);

    /// <summary>
    /// The history of a commit: it, its first parent, that one's first parent and so on, newest first, at most
    /// <paramref name="count"/> of them. None for a count of nought or less. Throws when the commit is not there.
    /// </summary>
    IReadOnlyList<LogEntry> Log(string from, int count);

    /// <summary>
    /// Whether salon made the commit with this message: its author is the one the repository was opened with, and its
    /// whole message is what the implementation writes for <paramref name="message"/>. Throws when the commit is not
    /// there, and <see cref="CommitMessageException"/> where the message is not one salon may commit with.
    /// </summary>
    bool Carries(string commit, CommitMessage message);

    /// <summary>
    /// Turns what a person might type into a commit id: an id or the start of one, a branch name or a tag name.
    /// Null when it names no commit. Never throws for that.
    /// </summary>
    string? ResolveCommit(string name);

    /// <summary>
    /// Whether there is a commit of this id. False for a full id that names none, as one that has not arrived here yet,
    /// and for anything that is not a full id, as a branch name or HEAD. It never throws for that, only where the
    /// repository fails to say.
    /// </summary>
    bool HasCommit(string commit);

    /// <summary>
    /// Which of these there are commits of, as <see cref="HasCommit"/> says of one, asked at once however many there are.
    /// </summary>
    IReadOnlySet<string> Present(IReadOnlyCollection<string> commits);

    /// <summary>
    /// Every commit that is one of these or lies behind one, through all parents, asked at once however many there are.
    /// One of them that is not there, or is no full id, is passed over. A repository that fails to answer throws.
    /// </summary>
    IReadOnlySet<string> Behind(IReadOnlyCollection<string> commits);

    /// <summary>
    /// Stands for the records that change what lies behind a commit while its id stands, as those of a shallow clone or of
    /// a replaced commit. Where it differs from what was given before, what was answered of ancestry then may no longer
    /// hold. It starts no process.
    /// </summary>
    string AncestryRecords();

    /// <summary>
    /// Whether <paramref name="commit"/> is <paramref name="of"/> or lies behind it. False when either is not there;
    /// it never throws for that. A repository that fails to answer throws rather than say no, here and of a commit's
    /// files, since a "no" may be kept.
    /// </summary>
    bool IsAncestor(string commit, string of);

    /// <summary>
    /// The paths in which merging two commits would conflict, empty when they would merge cleanly, null when
    /// this repository cannot say. Changes nothing. Throws when a commit is not there. A submodule's pointer is named
    /// by the submodule's path, also where the other commit has files there. A submodule with a library whose pointer both
    /// moved, as <see cref="MergeCommits"/> says, is named only where the two cannot be merged so. No ref is left in the
    /// library, and what is written there to tell is held by nothing. Throws <see cref="UnresolvedLibrariesException"/>
    /// where <see cref="MergeCommits"/> does for the libraries.
    /// </summary>
    IReadOnlyList<string>? Conflicts(string ours, string theirs);

    /// <summary>
    /// Every path whose file differs between two commits, added and removed ones included, from the top with forward
    /// slashes, sorted ordinally. A rename is its two paths. What lies between the two in history is not counted.
    /// Throws when a commit is not there.
    /// </summary>
    IReadOnlyList<string> PathsChanged(string from, string to);

    /// <summary>
    /// What the main checkout is in the middle of, in plain words: a merge, a rebase, paths left unmerged, and
    /// the like. Null when it is in the middle of nothing.
    /// </summary>
    string? UnderWay();

    /// <summary>
    /// Whether the main checkout holds changes that are not committed: files changed, deleted or new, ignored files not counted.
    /// </summary>
    bool HasUncommittedChanges();

    /// <summary>
    /// Every path of the main checkout that is changed, deleted or new relative to the last commit, relative to the
    /// checkout root, with forward slashes, sorted ordinally so that the answer is the same each time. Ignored files
    /// are not listed. A rename is its two paths. A path inside a new folder is listed as the file, not the folder.
    /// Agrees with <see cref="HasUncommittedChanges"/>: that is true exactly when the list is not empty.
    /// </summary>
    IReadOnlyList<string> UncommittedPaths();

    /// <summary>
    /// Merges a commit into what the main checkout has checked out, with <paramref name="message"/> when a commit is
    /// made for it. Returns null when it is done, whether by moving forward or by a commit of the merge, or when the
    /// commit is already in what is checked out. Otherwise returns the reason it was not done, in words, and leaves the
    /// checkout and the branch exactly as they were: a merge begun here and not finished is undone, and one that was
    /// under way before is refused and left alone (<see cref="UnderWay"/>). Never throws for a merge that cannot be made.
    /// Throws where the merge was made and the repository then fails to confirm it, and the merge stands.
    /// Where the merge changed the pointer of a submodule, the submodule's checkout there is moved to the new commit,
    /// detached, if it was at the old one and holds no uncommitted change, an untracked file included; so on into the
    /// submodules within it. Otherwise it is left as it is, as is one that the merge adds or removes or that is not
    /// initialised, and the merge is done all the same: nothing about a submodule refuses it or throws.
    /// Nothing is fetched, but into a submodule with a library (<see cref="WithLibraries"/>) that passes those tests and
    /// lacks the new commit: the commit is first fetched into it from the library's folder. That fetch moves no branch, tag
    /// or remote-tracking ref of the submodule and fetches nothing of the submodules within it, which follow as above with
    /// what they hold: one that lacks its commit is left. A fetch that fails leaves the submodule as it was.
    /// Where both sides moved the pointer of a submodule with a library, as <see cref="MergeCommits"/> says, the pointers
    /// are merged so, the whole commit is made and only then is the branch moved forward to it: a run cut off before that
    /// changes no branch. Where they cannot be, the reason says why, and nothing is moved. So too where the libraries
    /// cannot be told, as <see cref="MergeCommits"/> says. A merge that was made is not reported as not done because they
    /// cannot be told after it.
    /// Every member that commits with a <see cref="CommitMessage"/>, but <see cref="CommitStaged"/>, checks it as
    /// salon's before anything is staged, written or merged, throws <see cref="CommitMessageException"/> where it does
    /// not hold together, and marks the first line as salon's.
    /// </summary>
    string? Merge(string commit, CommitMessage message);

    /// <summary>
    /// Commits what is staged in the checkout the opened folder is in (<see cref="RootFolder"/>) as a person's own
    /// commit: by the author they have configured, not the one given to <see cref="ISourceControl.Open"/>, with no
    /// mark of salon's, and with their hooks and signing as their settings say. Nothing is added to what is staged.
    /// A merge under way in that checkout is concluded, with both parents, also where nothing is staged beyond what
    /// is committed already. Returns the new commit's id; null, with nothing made, where nothing is staged and no merge
    /// is being concluded. The message is checked as one made by hand before anything is made
    /// (<see cref="CommitMessageException"/>). Throws <see cref="SourceControlException"/>, with what was said, where
    /// the commit is refused.
    /// </summary>
    string? CommitStaged(CommitMessage message);

    /// <summary>
    /// Commits one file of the main checkout (a path from its top, forward slashes) as it stands on disk, new or not,
    /// with the author given to <see cref="ISourceControl.Open"/>, on top of what is checked out. The commit holds that
    /// file's change and nothing else: whatever else is staged stays staged, and other changes are left as they are.
    /// Returns the new commit's id; null, with nothing made, where the file is as committed. Throws, with nothing
    /// committed or newly staged, where the file is not there, is new and covered by an ignore rule, or the commit
    /// cannot be made. Not for a checkout with something under way (<see cref="UnderWay"/>).
    /// </summary>
    string? CommitMainFile(string relativePath, CommitMessage message);

    /// <summary>
    /// What <see cref="PathsChanged"/> answers for the two commits, and for each submodule with a library
    /// (<see cref="WithLibraries"/>) whose pointer the two record differently, the library's files that differ between
    /// the two pointers, by their paths from the top; where only one commit records a pointer, all the files of that one.
    /// Null where those files cannot be told: a library lacks a commit, or the libraries cannot be told
    /// (<see cref="SubmoduleLibraries.Unresolved"/>) and a pointer that one may stand for differs.
    /// </summary>
    IReadOnlyList<string>? PathsChangedWithLibraries(string from, string to);

    /// <summary>
    /// The pointers that <see cref="MergeCommits"/> would refuse to merge for the two commits before it compares any
    /// library's files: the library lacks a commit that the merge needs, or the merge bases record different pointers.
    /// To tell, the other pointers that both moved are merged in their libraries; no ref is left there, and what is
    /// written there is held by nothing. Throws when a commit is not there, and <see cref="UnresolvedLibrariesException"/>
    /// where <see cref="MergeCommits"/> does for the libraries.
    /// </summary>
    IReadOnlyList<UnmergedPointer> UnmergedPointers(string ours, string theirs);

    /// <summary>
    /// Makes a commit that merges <paramref name="theirs"/> into <paramref name="ours"/>, its parents those two in
    /// that order, and returns its id. No branch moves and no checkout is touched. When one of the two is, or is
    /// behind, the other, nothing is made and the one ahead is returned. Null, with nothing made, when the two
    /// would conflict or this repository cannot say. Throws when a commit is not there.
    /// <para>
    /// A submodule with a library (<see cref="WithLibraries"/>) whose pointer the merge base and both commits record, and
    /// both moved from the base's, to two commits, is not left to the source control, which may take the later one and so
    /// bring back what was reverted. The library's two commits are merged three ways with the base's pointer as their
    /// base, the result is committed there with the two as parents and held by a ref of the consumer's, and the merge
    /// records it. The two conflict where their lines do, or a submodule within the library does; where the library lacks
    /// one of the three commits; and where several merge bases record different pointers. Where no merge is made, for
    /// this or for the consumer's own files, no ref is left in the library.
    /// </para>
    /// <para>
    /// Where the libraries cannot be told (<see cref="SubmoduleLibraries.Unresolved"/>) and both commits moved, so, the
    /// pointer of a submodule that one may stand for, it throws <see cref="UnresolvedLibrariesException"/> with the
    /// reason, and nothing is made.
    /// </para>
    /// </summary>
    string? MergeCommits(string ours, string theirs, CommitMessage message);

    /// <summary>
    /// Makes a commit that merges <paramref name="theirs"/> into <paramref name="ours"/> where the two conflict,
    /// its parents those two in that order, and returns its id. A file both changed holds both sides between the
    /// marks a merge leaves: a line that begins <c>&lt;&lt;&lt;&lt;&lt;&lt;&lt;</c>, ours, <c>=======</c>, theirs,
    /// a line that begins <c>&gt;&gt;&gt;&gt;&gt;&gt;&gt;</c>. A file one side removed and the other changed is
    /// kept as changed, with no mark. No branch moves and no checkout is touched. Null, with nothing made, when
    /// the two would not conflict or this repository cannot say. Throws when a commit is not there.
    /// The pointers of submodules with libraries are merged as <see cref="MergeCommits"/> says. Null, with nothing made,
    /// also where one cannot be: either side's pointer would read as merged once the files' marks are gone. Throws
    /// <see cref="UnresolvedLibrariesException"/> where <see cref="MergeCommits"/> does for the libraries.
    /// </summary>
    string? MergeMarked(string ours, string theirs, CommitMessage message);

    /// <summary>
    /// Makes a commit whose files are those of <paramref name="files"/> and whose parents are
    /// <paramref name="parents"/>, in the order given, and returns its id. No branch moves and no checkout is touched.
    /// Throws when a commit is not there.
    /// </summary>
    string CommitAs(string files, IReadOnlyList<string> parents, CommitMessage message);

    /// <summary>
    /// Moves what the main checkout has checked out forward to a commit, and never makes a commit, whatever the
    /// repository's settings say of merging. Returns null when it is done, or when the commit is already in what is
    /// checked out. Otherwise returns the reason it was not done, in words, and leaves the checkout and the branch
    /// exactly as they were: the move is no fast-forward, it would overwrite a change that is not committed, or
    /// something is under way (<see cref="UnderWay"/>). Never throws for a move that cannot be made. Throws where the
    /// move was made and the repository then fails to confirm it, and the move stands.
    /// The checkouts of submodules follow the pointers that the move changed, as after <see cref="Merge"/>.
    /// </summary>
    string? FastForward(string commit);

    /// <summary>
    /// Whether a file or folder is at that path (forward slashes, from the top) in a commit. A leading <c>./</c> is from
    /// the top too, a trailing slash names a folder only, and an empty path is the top. False when the commit is not there.
    /// </summary>
    bool FileExistsAt(string commit, string path);

    /// <summary>
    /// The text of a regular file as committed. Null when the path is missing, is a folder or is a link,
    /// or when the commit is not there.
    /// </summary>
    string? ReadFileAt(string commit, string path);

    /// <summary>
    /// What <see cref="ReadFileAt"/> answers for each of the files, in their order, asked of the repository together so
    /// that what it costs does not grow with their number. A repository that fails to answer throws.
    /// </summary>
    IReadOnlyList<string?> ReadFilesAt(IReadOnlyList<(string Commit, string Path)> files);

    /// <summary>
    /// A regular file as committed: its size in bytes, and its bytes where the size is no more than
    /// <paramref name="limit"/>. A larger file is not read. Null where <see cref="ReadFileAt"/> gives null.
    /// </summary>
    CommittedFile? ReadFileWithin(string commit, string path, int limit);

    /// <summary>
    /// The paths (forward slashes, from the top) of what is directly in a folder of a commit and is not itself a folder,
    /// a link among them, sorted ordinally. Empty when the folder is missing or is a file, or the commit is not there.
    /// </summary>
    IReadOnlyList<string> ListFilesAt(string commit, string folder);

    /// <summary>
    /// As <see cref="ListFilesAt"/>, but at any depth below the folder, and an empty folder name is the top of the commit.
    /// </summary>
    IReadOnlyList<string> ListFilesUnder(string commit, string folder);

    /// <summary>The name the person has configured for their own commits here, or an empty string when none is.</summary>
    string UserName();

    /// <summary>
    /// Writes the difference from one commit to another into a file, byte for byte as the repository gives it,
    /// replacing the file if it is there. Throws when a commit is not there or the file cannot be written.
    /// <para>
    /// A new file with the content of a file at <paramref name="from"/> is a copy, "copy from" and "copy to", unless it
    /// is empty; a removed file that is new elsewhere unchanged is a rename, "rename from" and "rename to". Neither has
    /// content lines. A removed file that is new elsewhere and edited is a rename where the two are alike enough.
    /// No setting of the person's changes any of this. The order of the files is the implementation's own.
    /// A moved pointer of a submodule shows its old and its new id.
    /// </para>
    /// <para>
    /// For a submodule with a library (<see cref="WithLibraries"/>), where both commits record a pointer and the two differ,
    /// the difference between the library's two commits is there too, its files named by their paths from the top, in every
    /// line that names one. Throws where the library lacks one of the two, so that no library file is missing unsaid.
    /// </para>
    /// </summary>
    void WriteDiff(string from, string to, string file);

    /// <summary>
    /// The same difference as text, with no external conversion applied. Null when it cannot be produced
    /// (a commit not there, say). Never throws for that. Where a library lacks one of its two commits, the difference is
    /// given without that library's files, with the pointer's ids.
    /// </summary>
    string? ReadDiff(string from, string to);

    /// <summary>
    /// Writes the files of a commit into <paramref name="folder"/>, which is made if missing, and registers nothing in
    /// the repository: no working copy, no branch, no change to the main checkout. Throws when the commit is not there.
    /// </summary>
    void Export(string commit, string folder);

    /// <summary>
    /// Writes the files of each submodule of a commit into <paramref name="folder"/>, which already holds that commit's
    /// own files, and answers each submodule, saying whether it was filled. A submodule is a pointer in the commit's tree
    /// that the folder's <c>.gitmodules</c> names. It is filled at the commit recorded there, from the repository at the
    /// same path in the main checkout, and so are the submodules within it. One that the main checkout never initialised
    /// is left as it is and answered as not filled, and nothing within it is answered. A submodule with a library
    /// (<see cref="WithLibraries"/>) is filled from the library's folder instead, also where the main checkout never
    /// initialised it, and those within it from the submodules of that folder. Nothing is fetched, initialised or
    /// registered, and the main checkout, its submodules and the libraries are only read. Where the folder holds no
    /// <c>.gitmodules</c>, nothing is answered and the commit is not looked at.
    /// Throws when the commit is not there, or a recorded commit is not in the repository it would be read from; other
    /// submodules may have been filled by then. For a library, and within it, the message names that repository's folder
    /// and says to fetch there.
    /// </summary>
    IReadOnlyList<Submodule> FillSubmodules(string folder, string commit);

    /// <summary>
    /// Of <paramref name="paths"/>, each that is a submodule in a commit, as <see cref="FillSubmodules"/> takes one, by
    /// the <c>.gitmodules</c> of that commit, with the pointer there. Throws when the commit is not there.
    /// </summary>
    IReadOnlyList<SubmodulePointer> SubmodulesAt(string commit, IReadOnlyList<string> paths);

    /// <summary>
    /// This repository with libraries: one that asks <paramref name="libraries"/> whenever a member needs them, and keeps
    /// no answer from one call of a member to the next. Neither opening nor this call asks. The function answers null
    /// where there is none, none with <see cref="SubmoduleLibraries.Unresolved"/> where they cannot be told, which only
    /// <see cref="Conflicts"/>, <see cref="PathsChangedWithLibraries"/>, <see cref="UnmergedPointers"/>,
    /// <see cref="MergeCommits"/>, <see cref="MergeMarked"/> and <see cref="Merge"/> heed, and does not throw.
    /// A library stands for the submodule at its path from the top, not for one
    /// of the same path further down: <see cref="FillSubmodules"/>, <see cref="MoveSubmodule"/>, <see cref="ChangedPaths"/>,
    /// <see cref="PutBack"/>, <see cref="WouldIgnore"/>, <see cref="CommitAll"/>, <see cref="WriteDiff"/>,
    /// <see cref="ReadDiff"/>, <see cref="Conflicts"/>, <see cref="PathsChangedWithLibraries"/>,
    /// <see cref="UnmergedPointers"/>, <see cref="MergeCommits"/>, <see cref="MergeMarked"/>,
    /// <see cref="Merge"/> and <see cref="FastForward"/> say what they read from its folder.
    /// <see cref="SetLibraryBranches"/>, <see cref="CommitAll"/>, <see cref="Conflicts"/>, <see cref="UnmergedPointers"/>,
    /// <see cref="MergeCommits"/>, <see cref="MergeMarked"/> and <see cref="Merge"/> write there, and no member changes
    /// the branch checked out there, its HEAD, its index or its files. Where the function gives no library, every member
    /// does as it does without this.
    /// </summary>
    IRepository WithLibraries(Func<SubmoduleLibraries?> libraries);

    /// <summary>What the function given to <see cref="WithLibraries"/> answers now; null where none was given.</summary>
    SubmoduleLibraries? GivenLibraries();

    /// <summary>
    /// Sets, in each library (<see cref="WithLibraries"/>), the branch
    /// <c>consumer/&lt;the consumer's key&gt;/&lt;<paramref name="branch"/>&gt;</c> to the pointer that the tip of this
    /// repository's <paramref name="branch"/> records for the library's submodule, whatever is checked out here. A branch
    /// that is missing is created. A library whose submodule that commit does not record is left as it is.
    /// <para>
    /// Where the pointer is not ahead of the commit the library's branch stood at, that commit is first kept there under
    /// a name of its own for the consumer's key and the commit. No other branch of the library is written, nothing is
    /// pushed, and no file, index or HEAD there changes.
    /// </para>
    /// <para>
    /// Answers each library whose branch was not set, and why; an empty answer says that nothing is left to do. Among the
    /// reasons: the branch is checked out in the library or in a linked working copy of it, or another branch there blocks
    /// its name. A branch already at the pointer is none, checked out or not. One library that cannot be set does not stop
    /// the next. Does not throw for the state of a repository: a branch that is not here, a library's folder that is gone or
    /// lacks the pointer's commit, and a failing source control are each answered. With no library, nothing is looked at.
    /// </para>
    /// </summary>
    IReadOnlyList<LibraryBranchNotSet> SetLibraryBranches(string branch);

    // Working copies. Everything below only makes sense where a repository can have working copies of a commit
    // in folders of their own, apart from the main checkout, each changed and committed without touching it.

    /// <summary>
    /// Makes a working copy of a commit in <paramref name="folder"/>, which must not be there or must be empty;
    /// the folders above it are made. The copy is not on any branch: what is committed in it moves no branch.
    /// Throws when the commit is not there or the folder is taken.
    /// </summary>
    WorkingCopy AddWorkingCopy(string folder, string commit);

    /// <summary>
    /// Removes a working copy: its folder is deleted by salon, never through a link an agent left in it, and the
    /// repository forgets it. The folder may already be gone. Never throws for a copy not there; a folder that
    /// is held open by some process may stay, and the next <see cref="RemoveWorkingCopiesUnder"/> takes it.
    /// </summary>
    void RemoveWorkingCopy(string folder);

    /// <summary>
    /// Removes every working copy that is a folder directly in <paramref name="folder"/>, then the folder itself,
    /// and has the repository forget any copy whose folder is gone. Nothing happens for a folder that is not there.
    /// </summary>
    void RemoveWorkingCopiesUnder(string folder);

    /// <summary>
    /// Every path in the working copy that is changed, deleted or new, relative to its root, with forward slashes,
    /// in no particular order. A rename is its two paths. Ignored files are not listed. A moved pointer of a submodule is
    /// listed as the submodule's path, whatever the repository's settings say; files inside its folder are not listed.
    /// <para>
    /// For a submodule with a library (<see cref="WithLibraries"/>), the files inside its folder are listed too, by their
    /// paths from the copy's root: those changed, deleted or new against the commit that the pointer staged in the copy
    /// records, whatever is checked out in the library, the library's ignore rules leaving files out. The submodule's path
    /// is listed only where the staged pointer itself moved. A folder that is empty or not there was never filled: nothing
    /// is listed for it, as for one that is a link. A submodule within the library is not looked into.
    /// </para>
    /// </summary>
    IReadOnlyList<string> ChangedPaths(WorkingCopy copy);

    /// <summary>
    /// Moves the pointer of the submodule at <paramref name="path"/> (from the copy's root, with forward slashes) to
    /// <paramref name="commit"/>: an id, a tag or a branch of the repository at that path in the main checkout. A move
    /// backwards is one too. The pointer is staged, so that <see cref="ChangedPaths"/> lists it and
    /// <see cref="CommitAll"/> commits it. All that is in the submodule's folder, ignored files too, gives way to the
    /// files of the new commit and of the submodules within it. Nothing is fetched, and the main checkout and its
    /// submodules are only read.
    /// Throws, with nothing changed, where the path is no submodule, the main checkout never initialised it, the name is
    /// no commit there, the submodule's repository has a remote and no remote-tracking branch holds the commit, or a
    /// submodule within it records a commit that its repository lacks.
    /// <para>
    /// For a submodule with a library (<see cref="WithLibraries"/>), the library's folder is read in place of the
    /// repository in the main checkout, which need not be initialised: the name is looked up there, and the files come
    /// from there. In place of the rule of a remote, it throws unless the commit is held by the branch checked out in that
    /// folder, a remote-tracking branch there, or a branch <c>consumer/&lt;the consumer's key&gt;/…</c> there, remote or
    /// no remote. It throws too where the folder lacks the commit the pointer is at, and, with nothing changed, where the
    /// submodule's folder in the copy holds a file that <see cref="ChangedPaths"/> would list as changed, deleted or new.
    /// Files the library ignores give way, as do those within its submodules.
    /// </para>
    /// </summary>
    SubmoduleMove MoveSubmodule(WorkingCopy copy, string path, string commit);

    /// <summary>
    /// Puts paths, as <see cref="ChangedPaths"/> gives them, back as the copy's commit has them: a changed or deleted
    /// file is written again and a new one is removed. Every other path is left as it is. Throws when that cannot be done,
    /// and, with nothing put back, where a path runs through a folder that is a link.
    /// <para>
    /// A submodule's path puts back the pointer, and in place of all that is in its folder the files of the commit it
    /// records, as <see cref="FillSubmodules"/> writes them, a library's from its folder. That covers any path inside the
    /// folder given with it.
    /// </para>
    /// <para>
    /// A path inside the folder of a submodule with a library, given without the submodule's path, is put back as the commit
    /// that the staged pointer records has it. The pointer stays.
    /// </para>
    /// <para>
    /// Where the file system takes two cases of a name for one, the two paths of a rename of nothing but case are one
    /// file. Either of them given puts the whole rename back: the commit's content, under the commit's names of the file
    /// and of the folders it is in.
    /// </para>
    /// </summary>
    void PutBack(WorkingCopy copy, IReadOnlyList<string> paths);

    /// <summary>Every file in the working copy that an ignore rule covers, relative to its root, with forward slashes.</summary>
    IReadOnlyList<string> IgnoredFiles(WorkingCopy copy);

    /// <summary>
    /// Of paths from the copy's root, with forward slashes, where no file is: those an ignore rule would keep out of a
    /// commit once a file were written there. A path the commit holds is not among them, whatever the rules say. Inside the
    /// folder of a submodule with a library (<see cref="WithLibraries"/>), the library's rules and the commit that the
    /// staged pointer records answer.
    /// </summary>
    IReadOnlyList<string> WouldIgnore(WorkingCopy copy, IReadOnlyList<string> paths);

    /// <summary>
    /// Commits everything changed in the working copy, new files and deletions included and ignored files left out,
    /// with the author given to <see cref="ISourceControl.Open"/>, and returns the new commit's id. Null, with nothing
    /// made, when nothing changed. Throws when the commit cannot be made.
    /// <para>
    /// For a submodule with a library (<see cref="WithLibraries"/>) whose files <see cref="ChangedPaths"/> lists, the folder
    /// is first committed into the library, by the same author with the same message, on top of the commit the staged
    /// pointer records. The library commit is held there under a name of its own for the consumer's key and the commit, and
    /// is recorded as the pointer in this commit, so that a library change alone is enough for one. Nothing else in the
    /// library changes. A folder that is empty or not there was never filled: nothing of it is committed, and the pointer
    /// is not removed. A submodule within the library keeps its recorded pointer. Where this commit then fails, the library
    /// commit stays, and its pointer stays staged.
    /// </para>
    /// </summary>
    string? CommitAll(WorkingCopy copy, CommitMessage message);

    /// <summary>
    /// Commits one file of the working copy (a path from its root, forward slashes), even where an ignore rule covers it,
    /// and returns the new commit's id. Other changes are not committed. Throws when the file is not there.
    /// </summary>
    string CommitFile(WorkingCopy copy, string relativePath, CommitMessage message);
}
