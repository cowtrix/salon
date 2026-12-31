using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>
/// What git does that the source control contract only promises in words, and a smoke test of every member of
/// <see cref="GitSourceControl"/> against a real throwaway repository. The contract suite shared with the
/// in-memory implementation is written apart and covers the promises that hold for both.
/// </summary>
[Trait("Tier", "process")]
public sealed class GitSourceControlTests : IDisposable
{
    private static readonly Signature Author = new("salon", "salon@localhost");

    private readonly TestRepo _repo = new();
    private readonly List<string> _folders = [];

    private readonly IRepository _source;

    public GitSourceControlTests() => _source = new GitSourceControl().Open(_repo.Root, Author);

    public void Dispose()
    {
        _repo.Dispose();
        foreach (var folder in _folders)
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    private string Scratch(string name)
    {
        var folder = Path.Combine(Path.GetTempPath(), "salon-tests", "sc-" + Guid.NewGuid().ToString("N")[..10]);
        _folders.Add(folder);
        return Path.Combine(folder, name);
    }

    /// <summary>A commit on a new branch off HEAD that changes one file, with main left checked out as it was.</summary>
    private string CommitOnBranch(string branch, string path, string content)
    {
        _repo.Git("checkout", "--quiet", "-b", branch);
        _repo.Write(path, content);
        _repo.Commit($"on {branch}");
        var id = _repo.Git("rev-parse", "HEAD").Trim();
        _repo.Git("checkout", "--quiet", "main");
        return id;
    }

    private string GitDirectory => Path.Combine(_repo.Root, ".git");

    // Real git: the simulated repository has no records of ancestry, and its AncestryRecords is always empty.
    [Theory]
    [InlineData("replace")]
    [InlineData("replace, packed")]
    [InlineData("shallow")]
    [InlineData("grafts")]
    public void A_reader_asks_ancestry_again_once_gits_records_change_what_lies_behind_a_commit(string record)
    {
        var older = _repo.Git("rev-parse", "HEAD").Trim();
        _repo.Write("a.txt", "a\n");
        _repo.Commit("a");
        var newer = _repo.Git("rev-parse", "HEAD").Trim();
        var reader = new ReadingRepositoryFactory(new GitSourceControl()).Reader();
        (bool, bool) Ask()
        {
            reader.Forget();
            var repository = reader.Open(_repo.Root, Author);
            return (repository.IsAncestor(older, newer), repository.Behind([newer]).Contains(older));
        }

        Assert.Equal((true, true), Ask());

        if (record.StartsWith("replace", StringComparison.Ordinal))
        {
            // The newer commit is replaced with one that has no parents.
            _repo.Git("replace", "--graft", newer);
            if (record.EndsWith("packed", StringComparison.Ordinal))
            {
                _repo.Git("pack-refs", "--all");
            }
        }
        else
        {
            File.WriteAllText(Path.Combine(_repo.Root, ".git", record == "grafts" ? "info/grafts" : record), newer + "\n");
        }

        Assert.Equal((false, false), Ask());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_reader_reads_a_commits_files_again_once_git_replaces_the_commit(bool packed)
    {
        _repo.Write("src/gone.txt", "gone\n");
        _repo.Commit("kept");
        var kept = _repo.Git("rev-parse", "HEAD").Trim();
        File.Delete(Path.Combine(_repo.Root, "src", "gone.txt"));
        _repo.Write("src/came.txt", "came\n");
        _repo.Commit("other");
        var other = _repo.Git("rev-parse", "HEAD").Trim();
        var reader = new ReadingRepositoryFactory(new GitSourceControl()).Reader();
        (string?, string?, bool, bool) Ask()
        {
            reader.Forget();
            var repository = reader.Open(_repo.Root, Author);
            var files = repository.ListFilesAt(kept, "src");
            return (repository.ReadFileAt(kept, "src/gone.txt"), repository.ReadFileAt(kept, "src/came.txt"),
                files.Contains("src/gone.txt"), files.Contains("src/came.txt"));
        }

        Assert.Equal(("gone\n", null, true, false), Ask());

        _repo.Git("replace", kept, other);
        if (packed)
        {
            _repo.Git("pack-refs", "--all");
        }

        Assert.Equal((null, "came\n", false, true), Ask());
    }

    [Fact]
    public void Open_throws_for_a_folder_in_no_repository_or_not_there()
    {
        var plain = Scratch("plain");
        Directory.CreateDirectory(plain);
        Assert.Throws<SourceControlException>(() => new GitSourceControl().Open(plain, Author));
        Assert.Throws<SourceControlException>(() => new GitSourceControl().Open(Scratch("missing"), Author));
    }

    /// <summary>Has git's files look long written, as those of a quiet repository are: what was only now written is asked of git each time.</summary>
    private void Settle()
    {
        foreach (var file in Directory.EnumerateFiles(Path.Combine(GitDirectory, "refs"), "*", SearchOption.AllDirectories)
            .Append(Path.Combine(GitDirectory, "HEAD")).Append(Path.Combine(GitDirectory, "packed-refs")).Where(File.Exists))
        {
            File.SetLastWriteTimeUtc(file, File.GetLastWriteTimeUtc(file).AddMinutes(-1));
        }
    }

    [Fact]
    public void Where_a_repository_is_and_what_its_branches_are_is_asked_of_git_again_only_once_it_changes()
    {
        var runs = 0;
        var watched = new GitSourceControl(_ =>
        {
            runs++;
            return null;
        });
        (string Head, string? CheckedOut, string Branches) Ask()
        {
            var opened = watched.Open(_repo.Root, Author);
            return (opened.Head(), opened.CheckedOutBranch(), string.Join(' ', opened.BranchTips().Select(tip => $"{tip.Key}={tip.Value}").Order()));
        }

        (string, string?, string) Now()
        {
            var branch = _repo.Git("branch", "--show-current").Trim();
            var tips = _repo.Git("for-each-ref", "--format=%(refname:strip=2)=%(objectname)", "refs/heads/")
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return (_repo.Git("rev-parse", "HEAD").Trim(), branch.Length == 0 ? null : branch, string.Join(' ', tips.Order()));
        }

        Action[] changes =
        [
            () => _repo.Commit("one"),
            () => _repo.Git("branch", "side/other"),
            () => _repo.Git("checkout", "--quiet", "side/other"),
            () => _repo.Commit("two"),
            () => _repo.Git("pack-refs", "--all"),
            () => _repo.Git("update-ref", "refs/heads/main", "side/other"),
            () => _repo.Git("checkout", "--quiet", "main"),
            () => _repo.Git("branch", "-D", "side/other"),
            () => _repo.Git("checkout", "--quiet", "--detach"),
        ];
        for (var change = 0; change < changes.Length; change++)
        {
            _repo.Write("a.txt", $"{change}\n");
            Settle();
            Ask();
            changes[change]();
            // At once, and again when the change is no longer new.
            Assert.Equal(Now(), Ask());
            Settle();
            Assert.Equal(Now(), Ask());
        }

        _repo.Git("checkout", "--quiet", "main");
        Settle();
        Ask();
        runs = 0;
        Assert.Equal(Now(), Ask());
        Assert.Equal(0, runs);
    }

    [Fact]
    public void A_checkout_opened_before_is_no_repository_once_git_has_dropped_it()
    {
        var source = new GitSourceControl();
        var checkout = Scratch("checkout");
        _repo.Git("worktree", "add", "--quiet", "--detach", checkout);
        Assert.Equal(source.Open(_repo.Root, Author).RootFolder, source.Open(checkout, Author).MainRootFolder, ignoreCase: OperatingSystem.IsWindows());

        Directory.Delete(Path.Combine(GitDirectory, "worktrees"), recursive: true);

        Assert.Throws<SourceControlException>(() => source.Open(checkout, Author));
    }

    [Fact]
    public void Open_from_a_subfolder_finds_the_top()
    {
        var opened = new GitSourceControl().Open(Path.Combine(_repo.Root, "src"), Author);
        Assert.Equal(Path.GetFullPath(_repo.Root), opened.RootFolder, ignoreCase: OperatingSystem.IsWindows());
        Assert.Equal(opened.RootFolder, opened.MainRootFolder, ignoreCase: OperatingSystem.IsWindows());
    }

    [Fact]
    public void Folders_head_and_checked_out_branch()
    {
        var head = _source.Head();
        Assert.Equal(_repo.Git("rev-parse", "HEAD").Trim(), head);
        Assert.Equal("main", _source.CheckedOutBranch());
        Assert.Equal(head, _source.ResolveBranch("main"));

        var shared = _source.SharedFolder;
        Assert.True(Directory.Exists(shared));
        Assert.StartsWith(Path.GetFullPath(GitDirectory), shared, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

        _repo.Git("checkout", "--quiet", "--detach");
        Assert.Null(_source.CheckedOutBranch());
    }

    [Fact]
    public void Head_throws_before_a_first_commit()
    {
        var empty = Scratch("empty");
        Directory.CreateDirectory(empty);
        Assert.Equal(0, RunGit(empty, "init", "--quiet").ExitCode);
        var opened = new GitSourceControl().Open(empty, Author);
        Assert.Throws<SourceControlException>(() => opened.Head());
    }

    [Fact]
    public void Branches_are_created_once_and_moved_only_from_where_they_are_expected()
    {
        var first = _source.Head();
        var second = CommitOnBranch("other", "src/other.txt", "other\n");

        Assert.False(_source.BranchExists("work"));
        _source.CreateBranch("work", first);
        Assert.True(_source.BranchExists("work"));
        Assert.Equal(first, _source.ResolveBranch("work"));
        Assert.Throws<SourceControlException>(() => _source.CreateBranch("work", first));
        Assert.Throws<SourceControlException>(() => _source.CreateBranch("fresh", "0123456789abcdef0123456789abcdef01234567"));
        Assert.False(_source.BranchExists("fresh"));
        Assert.Throws<SourceControlException>(() => _source.ResolveBranch("nowhere"));

        Assert.Throws<SourceControlException>(() => _source.AdvanceBranch("work", second, expected: second));
        Assert.Equal(first, _source.ResolveBranch("work"));
        Assert.Throws<SourceControlException>(() => _source.AdvanceBranch("missing", second, expected: first));
        Assert.Throws<SourceControlException>(() => _source.AdvanceBranch("work", "0123456789abcdef0123456789abcdef01234567", expected: first));
        Assert.Equal(first, _source.ResolveBranch("work"));

        _source.AdvanceBranch("work", second, expected: first);
        Assert.Equal(second, _source.ResolveBranch("work"));

        Assert.False(_source.DeleteBranch("work", first));
        Assert.False(_source.DeleteBranch("missing", first));
        Assert.True(_source.BranchExists("work"));
        Assert.True(_source.DeleteBranch("work", second));
        Assert.False(_source.BranchExists("work"));
    }

    [Fact]
    public void Tags_are_never_moved_and_take_the_first_free_number()
    {
        var first = _source.Head();
        var second = CommitOnBranch("other", "src/other.txt", "other\n");
        var third = CommitOnBranch("third", "src/third.txt", "third\n");

        Assert.Equal("v", _source.Tag("v", first));
        Assert.Equal("v", _source.Tag("v", first));
        Assert.Equal("v-2", _source.Tag("v", second));
        Assert.Equal("v-3", _source.Tag("v", third));
        Assert.Equal("v-2", _source.Tag("v", second));
        Assert.Equal(first, _repo.Git("rev-parse", "v^{commit}").Trim());
        Assert.Equal(["v", "v-2", "v-3"], _repo.Tags().Order(StringComparer.Ordinal).ToArray());
        Assert.Throws<SourceControlException>(() => _source.Tag("w", "0123456789abcdef0123456789abcdef01234567"));
    }

    [Fact]
    public void Describe_and_resolve_commit()
    {
        var first = _source.Head();
        var second = CommitOnBranch("other", "src/other.txt", "other\n");

        var info = _source.Describe(second);
        Assert.Equal([first], info.Parents);
        Assert.Equal("test", info.Author.Name);
        Assert.Equal("test@localhost", info.Author.Email);
        Assert.Equal("on other", info.Subject);
        Assert.Empty(_source.Describe(_repo.Git("rev-list", "--max-parents=0", "HEAD").Trim()).Parents);
        Assert.Throws<SourceControlException>(() => _source.Describe("0123456789abcdef0123456789abcdef01234567"));

        _source.Tag("mark", second);
        Assert.Equal(second, _source.ResolveCommit("other"));
        Assert.Equal(second, _source.ResolveCommit("mark"));
        Assert.Equal(second, _source.ResolveCommit(second[..8]));
        Assert.Null(_source.ResolveCommit("nothing-by-this-name"));
        Assert.Null(_source.ResolveCommit("--help"));
        Assert.Null(_source.ResolveCommit(""));
    }

    [Fact]
    public void Ancestry_says_false_for_what_is_not_there()
    {
        var first = _source.Head();
        var second = CommitOnBranch("other", "src/other.txt", "other\n");

        Assert.True(_source.IsAncestor(first, second));
        Assert.True(_source.IsAncestor(second, second));
        Assert.False(_source.IsAncestor(second, first));
        Assert.False(_source.IsAncestor("0123456789abcdef0123456789abcdef01234567", first));
        Assert.False(_source.IsAncestor(first, "nowhere"));
    }

    [Fact]
    public void Conflicts_name_the_paths_and_are_null_when_merge_tree_is_not_there()
    {
        var theirs = CommitOnBranch("other", "README.md", "theirs\n");
        _repo.Write("README.md", "ours\n");
        _repo.Commit("ours");
        var ours = _source.Head();
        var clean = CommitOnBranch("clean", "src/new.txt", "new\n");
        var before = _repo.Git("status", "--porcelain");

        Assert.Equal(["README.md"], _source.Conflicts(ours, theirs));
        Assert.Empty(_source.Conflicts(ours, clean)!);
        Assert.Throws<SourceControlException>(() => _source.Conflicts(ours, "0123456789abcdef0123456789abcdef01234567"));
        Assert.Equal(before, _repo.Git("status", "--porcelain"));

        var without = new GitSourceControl(arguments => arguments.Contains("merge-tree") ? new GitResult(129, "", "") : null)
            .Open(_repo.Root, Author);
        Assert.Null(without.Conflicts(ours, theirs));
    }

    [Fact]
    public void A_full_commit_id_the_repository_gave_out_is_read_without_a_further_rev_parse_and_one_it_did_not_is_resolved()
    {
        var run = new List<string[]>();
        var counted = new GitSourceControl(arguments =>
        {
            lock (run)
            {
                run.Add([.. arguments]);
            }

            return null;
        }).Open(_repo.Root, Author);
        var tip = counted.ResolveBranch("main");
        var tips = counted.BranchTips();
        run.Clear();

        Assert.NotNull(counted.ReadFileAt(tip, "README.md"));
        Assert.True(counted.FileExistsAt(tips["main"], "README.md"));
        Assert.DoesNotContain(run, arguments => arguments.Contains("rev-parse"));

        Assert.Null(counted.ReadFileAt("0123456789abcdef0123456789abcdef01234567", "README.md"));
        Assert.Contains(run, arguments => arguments.Contains("rev-parse"));
    }

    // On git because only git prunes a commit an instance has already given out.
    [Fact]
    public void A_commit_given_out_and_then_pruned_is_not_found_by_any_read()
    {
        var repository = new GitSourceControl().Open(_repo.Root, Author);
        var id = CommitOnBranch("sal/gone", "README.md", "gone\n");
        Assert.Equal(id, repository.ResolveBranch("sal/gone"));
        Assert.NotNull(repository.ReadFileAt(id, "README.md"));
        _repo.Git("branch", "-D", "sal/gone");
        _repo.Git("reflog", "expire", "--expire=now", "--all");
        _repo.Git("gc", "--prune=now", "--quiet");

        Assert.Null(repository.ResolveCommit(id));
        Assert.Null(repository.ReadFileAt(id, "README.md"));
        Assert.False(repository.FileExistsAt(id, "README.md"));
        Assert.Empty(repository.ListFilesAt(id, "docs"));
        Assert.Empty(repository.ListFilesUnder(id, ""));
    }

    [Fact]
    public void BranchTips_is_empty_where_there_is_no_branch_and_lists_every_branch_in_one_command()
    {
        var run = new List<string[]>();
        var counted = new GitSourceControl(arguments =>
        {
            run.Add([.. arguments]);
            return null;
        }).Open(_repo.Root, Author);
        CommitOnBranch("sal/pl-1", "README.md", "other\n");
        run.Clear();

        Assert.Equal(["main", "sal/pl-1"], counted.BranchTips().Keys.Order(StringComparer.Ordinal));
        Assert.Single(run);

        _repo.Git("checkout", "--quiet", "--orphan", "unborn");
        _repo.Git("branch", "--quiet", "-D", "main", "sal/pl-1");

        Assert.Empty(counted.BranchTips());
    }

    [Fact]
    public void UnderWay_names_each_state_git_can_be_left_in()
    {
        Assert.Null(_source.UnderWay());

        foreach (var (name, expected, folder) in new[]
        {
            ("MERGE_HEAD", "a merge", false), ("CHERRY_PICK_HEAD", "a cherry-pick", false), ("REVERT_HEAD", "a revert", false),
            ("sequencer", "a run of picks or reverts", true), ("rebase-merge", "a rebase", true), ("rebase-apply", "a rebase or a run of patches", true),
        })
        {
            var path = Path.Combine(GitDirectory, name);
            if (folder)
            {
                Directory.CreateDirectory(path);
            }
            else
            {
                File.WriteAllText(path, _source.Head() + "\n");
            }

            Assert.Equal(expected, _source.UnderWay());
            if (folder)
            {
                Directory.Delete(path, recursive: true);
            }
            else
            {
                File.Delete(path);
            }

            Assert.Null(_source.UnderWay());
        }
    }

    [Fact]
    public void UnderWay_sees_paths_left_unmerged()
    {
        var theirs = CommitOnBranch("other", "README.md", "theirs\n");
        _repo.Write("README.md", "ours\n");
        _repo.Commit("ours");
        Assert.NotEqual(0, _repo.TryGit("merge", "--no-edit", theirs).ExitCode);
        Assert.Equal("a merge", _source.UnderWay());

        File.Delete(Path.Combine(GitDirectory, "MERGE_HEAD"));
        Assert.Equal("paths left unmerged", _source.UnderWay());
    }

    [Fact]
    public void Merge_moves_forward_or_commits_and_is_done_when_already_in()
    {
        var first = _source.Head();
        var ahead = CommitOnBranch("ahead", "src/ahead.txt", "ahead\n");

        Assert.Null(_source.Merge(ahead, TestMessages.Said("unused")));
        Assert.Equal(ahead, _source.Head());
        Assert.Null(_source.Merge(first, TestMessages.Said("already in")));
        Assert.Equal(ahead, _source.Head());

        var side = CommitOnBranch("side", "src/side.txt", "side\n");
        _repo.Write("src/main.txt", "main\n");
        _repo.Commit("main change");
        var before = _source.Head();

        Assert.Null(_source.Merge(side, TestMessages.Said("merged side")));
        var merged = _source.Describe(_source.Head());
        Assert.Equal([before, side], merged.Parents);
        Assert.Equal("salon: [merge] merged side", merged.Subject);
        Assert.Equal("salon", merged.Author.Name);
        Assert.Equal("main", _source.CheckedOutBranch());
    }

    [Fact]
    public void A_merge_that_conflicts_is_undone_with_the_checkout_as_it_was()
    {
        var theirs = CommitOnBranch("other", "README.md", "theirs\n");
        _repo.Write("README.md", "ours\n");
        _repo.Commit("ours");
        var before = _source.Head();

        var reason = _source.Merge(theirs, TestMessages.Said("merge"));

        Assert.False(string.IsNullOrWhiteSpace(reason));
        Assert.Equal(before, _source.Head());
        Assert.Null(_source.UnderWay());
        Assert.False(_source.HasUncommittedChanges());
        Assert.Equal("ours\n", File.ReadAllText(Path.Combine(_repo.Root, "README.md")));
        Assert.Equal("main", _source.CheckedOutBranch());
    }

    [Fact]
    public void A_merge_is_refused_and_left_alone_when_one_was_under_way_before()
    {
        var other = CommitOnBranch("other", "src/other.txt", "other\n");
        var mergeHead = Path.Combine(GitDirectory, "MERGE_HEAD");
        File.WriteAllText(mergeHead, other + "\n");
        var before = _source.Head();

        var reason = _source.Merge(other, TestMessages.Said("merge"));

        Assert.Contains("under way", reason);
        Assert.True(File.Exists(mergeHead));
        Assert.Equal(before, _source.Head());
    }

    [Fact]
    public void A_merge_that_would_overwrite_changes_in_the_checkout_is_not_made()
    {
        var other = CommitOnBranch("other", "src/other.txt", "other\n");
        _repo.Write("src/other.txt", "mine\n");
        var before = _source.Head();

        Assert.False(string.IsNullOrWhiteSpace(_source.Merge(other, TestMessages.Said("merge"))));
        Assert.Equal(before, _source.Head());
        Assert.Equal("mine\n", File.ReadAllText(Path.Combine(_repo.Root, "src", "other.txt")));
        Assert.True(_source.HasUncommittedChanges());
    }

    [Fact]
    public void A_merge_of_a_commit_that_is_not_there_says_so_without_throwing()
    {
        Assert.False(string.IsNullOrWhiteSpace(_source.Merge("0123456789abcdef0123456789abcdef01234567", TestMessages.Said("merge"))));
    }

    [Fact]
    public void Uncommitted_changes_count_new_changed_and_deleted_files_but_not_ignored_ones()
    {
        Assert.False(_source.HasUncommittedChanges());

        _repo.Write(".gitignore", "ignored/\n");
        _repo.Commit("ignore");
        _repo.Write("ignored/x.txt", "x\n");
        Assert.False(_source.HasUncommittedChanges());

        _repo.Write("new.txt", "new\n");
        Assert.True(_source.HasUncommittedChanges());
        File.Delete(Path.Combine(_repo.Root, "new.txt"));
        Assert.False(_source.HasUncommittedChanges());

        _repo.Write("README.md", "changed\n");
        Assert.True(_source.HasUncommittedChanges());
        _repo.Git("checkout", "--", "README.md");

        File.Delete(Path.Combine(_repo.Root, "README.md"));
        Assert.True(_source.HasUncommittedChanges());
    }

    [Fact]
    public void Files_at_a_commit_are_read_only_when_regular()
    {
        var head = _source.Head();
        var target = _repo.Git("hash-object", "-w", "README.md").Trim();
        _repo.Git("update-index", "--add", "--cacheinfo", $"120000,{target},link");
        _repo.Git("commit", "--quiet", "--message", "link");
        var withLink = _source.Head();

        Assert.True(_source.FileExistsAt(head, "README.md"));
        Assert.True(_source.FileExistsAt(head, "src"));
        Assert.True(_source.FileExistsAt(head, "src/existing.txt"));
        Assert.False(_source.FileExistsAt(head, "src/nope.txt"));
        Assert.False(_source.FileExistsAt("0123456789abcdef0123456789abcdef01234567", "README.md"));

        Assert.Equal("readme\n", _source.ReadFileAt(head, "README.md"));
        Assert.Equal("existing\n", _source.ReadFileAt(head, "src/existing.txt"));
        Assert.Null(_source.ReadFileAt(head, "src"));
        Assert.Null(_source.ReadFileAt(head, "nope.txt"));
        Assert.True(_source.FileExistsAt(withLink, "link"));
        Assert.Null(_source.ReadFileAt(withLink, "link"));
        Assert.Null(_source.ReadFileAt("0123456789abcdef0123456789abcdef01234567", "README.md"));
    }

    [Fact]
    public void Many_files_are_read_together_as_each_is_read_alone()
    {
        var target = _repo.Git("hash-object", "-w", "README.md").Trim();
        _repo.Write("wide.txt", "héllo €\n");
        _repo.Write("marked.txt", "\uFEFFafter the mark\n");
        _repo.Git("add", "wide.txt", "marked.txt");
        // Put in the index alone: not every file system takes these names, or makes a link.
        _repo.Git("update-index", "--add", "--cacheinfo", $"120000,{target},link");
        _repo.Git("update-index", "--add", "--cacheinfo", $"160000,{_source.Head()},module");
        // git for Windows takes a name with a newline only with this off.
        _repo.Git("-c", "core.protectNTFS=false", "update-index", "--add", "--cacheinfo", $"100644,{target},two\nlines.txt");
        _repo.Git("-c", "core.protectNTFS=false", "update-index", "--add", "--cacheinfo", $"100644,{target},two\nfolders/a.txt");
        _repo.Git("-c", "core.protectNTFS=false", "commit", "--quiet", "--message", "odd files");
        var head = _source.Head();
        string[] paths = ["wide.txt", "marked.txt", "src/existing.txt", "link", "module", "two\nlines.txt", "two\nfolders/a.txt"];
        (string Commit, string Path)[] files = [.. paths.Select(path => (head, path))];

        var together = _source.ReadFilesAt(files);

        Assert.Equal(["héllo €\n", "after the mark\n", "existing\n", null, null, "readme\n", "readme\n"], together);
        Assert.Equal(files.Select(file => _source.ReadFileAt(file.Commit, file.Path)), together);
    }

    [Fact]
    public void Reading_many_files_starts_no_more_git_processes_than_reading_two()
    {
        foreach (var number in Enumerable.Range(0, 20))
        {
            _repo.Write($"folder{number}/file.txt", $"file {number}\n");
        }

        _repo.Commit("files");
        var head = _source.Head();
        var run = new List<IReadOnlyList<string>>();
        var source = new GitSourceControl(arguments => { run.Add([.. arguments]); return null; }).Open(_repo.Root, Author);
        int Processes(int files)
        {
            run.Clear();
            var read = source.ReadFilesAt([.. Enumerable.Range(0, files).Select(number => (head, $"folder{number}/file.txt"))]);
            Assert.Equal(Enumerable.Range(0, files).Select(number => $"file {number}\n"), read);
            return run.Count;
        }

        var few = Processes(2);

        Assert.Equal(few, Processes(20));
    }

    [Fact]
    public void A_git_that_fails_to_read_many_files_throws_and_does_not_call_them_missing()
    {
        var head = _source.Head();
        var source = new GitSourceControl(arguments => arguments.Contains("cat-file") ? new GitResult(128, "fatal: broken", "") : null)
            .Open(_repo.Root, Author);

        var thrown = Assert.Throws<SourceControlException>(() => source.ReadFilesAt([(head, "README.md")]));

        Assert.Contains("fatal: broken", thrown.Message);
    }

    [Fact]
    public void User_name_is_the_configured_one_or_empty()
    {
        Assert.Equal("test", _source.UserName());
        _repo.Git("config", "user.name", "");
        Assert.Equal("", _source.UserName());
    }

    [Fact]
    public void Diffs_are_written_byte_for_byte_and_read_as_text()
    {
        var first = _source.Head();
        var second = CommitOnBranch("other", "src/other.txt", "other é\n");
        var file = Scratch("out.diff");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        _source.WriteDiff(first, second, file);
        var written = File.ReadAllBytes(file);
        Assert.Contains("+++ b/src/other.txt", System.Text.Encoding.UTF8.GetString(written));
        Assert.Equal(System.Text.Encoding.UTF8.GetString(written), _source.ReadDiff(first, second));

        File.WriteAllText(file, "stale");
        _source.WriteDiff(first, first, file);
        Assert.Empty(File.ReadAllBytes(file));

        Assert.Throws<SourceControlException>(() => _source.WriteDiff(first, "0123456789abcdef0123456789abcdef01234567", file));
        Assert.Throws<SourceControlException>(() => _source.WriteDiff(first, second, Path.Combine(Scratch("none"), "no", "such", "folder", "out.diff")));
        Assert.Null(_source.ReadDiff(first, "0123456789abcdef0123456789abcdef01234567"));
        Assert.Null(_source.ReadDiff("nowhere", second));
    }

    // Real git: its settings, its binary files and its quoting of paths are what is tested.
    [Theory]
    [InlineData("false")]
    [InlineData("copies")]
    public void A_diff_shows_copies_and_renames_whatever_the_persons_settings(string renames)
    {
        var picture = "PNG\0\u0001\u0002 not text\n";
        var page = string.Concat(Enumerable.Range(1, 12).Select(n => $"line {n} of the page\n"));
        _repo.Write("art/portrait.png", picture);
        _repo.Write("page.txt", page);
        _repo.Write("other.txt", page.Replace("page", "other"));
        _repo.Write("kept.txt", page.Replace("page", "kept"));
        _repo.Commit("start");
        var first = _source.Head();
        _repo.Write("art/pörträt copy.png", picture);
        _repo.Write("kept.txt", page.Replace("page", "kept") + "edited\n");
        _repo.Write("near kept.txt", page.Replace("page", "kept") + "similar\n");
        File.Delete(Path.Combine(_repo.Root, "page.txt"));
        File.Delete(Path.Combine(_repo.Root, "other.txt"));
        _repo.Write("moved page.txt", page + "one more\n");
        _repo.Write("moved other.txt", page.Replace("page", "other") + "one more\n");
        _repo.Commit("copied and moved");
        var second = _source.Head();
        _repo.Git("config", "diff.renames", renames);
        _repo.Git("config", "diff.renameLimit", "1");
        _repo.Git("config", "diff.mnemonicPrefix", "true");

        var diff = _source.ReadDiff(first, second)!;

        Assert.Contains("copy from art/portrait.png\n", diff);
        Assert.DoesNotContain("Binary files", diff);
        Assert.Contains(new ChangedFile("moved page.txt", ChangeKind.Renamed, 1, 0), ChangedFile.Parse(diff));
        Assert.Contains(new ChangedFile("moved other.txt", ChangeKind.Renamed, 1, 0), ChangedFile.Parse(diff));
        Assert.Contains(new ChangedFile("near kept.txt", ChangeKind.Added, 13, 0), ChangedFile.Parse(diff));
        Assert.Equal(5, ChangedFile.Parse(diff).Count);
        Assert.False(_source.HasUncommittedChanges());
    }

    [Fact]
    public void An_edited_file_whose_name_git_quotes_is_read_under_its_real_name()
    {
        _repo.Write("pörträt.txt", "one\n");
        _repo.Commit("start");
        var first = _source.Head();
        _repo.Write("pörträt.txt", "two\n");
        _repo.Commit("edited");
        var second = _source.Head();

        Assert.Equal([new ChangedFile("pörträt.txt", ChangeKind.Edited, 1, 1)], ChangedFile.Parse(_source.ReadDiff(first, second)));
    }

    [Fact]
    public void Export_writes_the_files_and_registers_nothing()
    {
        var first = _source.Head();
        var folder = Scratch("exported");
        var status = _repo.Git("status", "--porcelain");
        var branches = _repo.Git("branch", "--list");

        _source.Export(first, folder);

        Assert.Equal("readme\n", File.ReadAllText(Path.Combine(folder, "README.md")));
        Assert.Equal("existing\n", File.ReadAllText(Path.Combine(folder, "src", "existing.txt")));
        Assert.False(Directory.Exists(Path.Combine(folder, ".git")) || File.Exists(Path.Combine(folder, ".git")));
        Assert.Equal(1, _repo.WorktreeCount());
        Assert.Equal(status, _repo.Git("status", "--porcelain"));
        Assert.Equal(branches, _repo.Git("branch", "--list"));
        Assert.Throws<SourceControlException>(() => _source.Export("0123456789abcdef0123456789abcdef01234567", Scratch("never")));
    }

    [Fact]
    public void A_working_copy_is_commited_apart_from_the_main_checkout()
    {
        _repo.Write(".gitignore", "ignored/\n");
        _repo.Commit("ignore");
        var head = _source.Head();
        var folder = Scratch("copy");

        var copy = _source.AddWorkingCopy(folder, head);

        Assert.Equal(Path.GetFullPath(folder), copy.Folder);
        Assert.Equal(2, _repo.WorktreeCount());
        Assert.True(File.Exists(Path.Combine(folder, "README.md")));
        Assert.Empty(_source.ChangedPaths(copy));
        Assert.Throws<SourceControlException>(() => _source.AddWorkingCopy(folder, head));
        Assert.Throws<SourceControlException>(() => _source.AddWorkingCopy(Scratch("other"), "0123456789abcdef0123456789abcdef01234567"));
        Assert.Null(_source.CommitAll(copy, TestMessages.Said("nothing")));

        File.WriteAllText(Path.Combine(folder, "new.txt"), "new\n");
        File.WriteAllText(Path.Combine(folder, "README.md"), "changed\n");
        File.Delete(Path.Combine(folder, "src", "existing.txt"));
        Directory.CreateDirectory(Path.Combine(folder, "ignored"));
        File.WriteAllText(Path.Combine(folder, "ignored", "x.txt"), "x\n");

        Assert.Equal(["README.md", "new.txt", "src/existing.txt"], _source.ChangedPaths(copy).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(["ignored/x.txt"], _source.IgnoredFiles(copy));

        var commit = _source.CommitAll(copy, TestMessages.Said("work"));
        Assert.NotNull(commit);
        var info = _source.Describe(commit!);
        Assert.Equal([head], info.Parents);
        Assert.Equal(Author, info.Author);
        Assert.Equal("salon: [merge] work", info.Subject);
        Assert.False(_source.FileExistsAt(commit!, "ignored/x.txt"));
        Assert.False(_source.FileExistsAt(commit!, "src/existing.txt"));
        Assert.Empty(_source.ChangedPaths(copy));
        Assert.Equal(head, _source.Head());
        Assert.Equal("main", _source.CheckedOutBranch());
        Assert.Equal(["main"], _repo.Git("branch", "--format", "%(refname:short)").Split('\n', StringSplitOptions.RemoveEmptyEntries));
        Assert.False(_source.HasUncommittedChanges());
    }

    [Fact]
    public void A_rename_is_its_two_paths()
    {
        var copy = _source.AddWorkingCopy(Scratch("copy"), _source.Head());
        File.Move(Path.Combine(copy.Folder, "README.md"), Path.Combine(copy.Folder, "MOVED.md"));
        Assert.Equal(["MOVED.md", "README.md"], _source.ChangedPaths(copy).Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void One_file_is_committed_even_when_ignored_and_other_changes_are_left()
    {
        _repo.Write(".gitignore", "ignored/\n");
        _repo.Commit("ignore");
        var copy = _source.AddWorkingCopy(Scratch("copy"), _source.Head());
        Directory.CreateDirectory(Path.Combine(copy.Folder, "ignored"));
        File.WriteAllText(Path.Combine(copy.Folder, "ignored", "x.txt"), "kept\n");
        File.WriteAllText(Path.Combine(copy.Folder, "other.txt"), "other\n");

        Assert.Throws<SourceControlException>(() => _source.CommitFile(copy, "ignored/missing.txt", TestMessages.Said("no")));
        var commit = _source.CommitFile(copy, "ignored/x.txt", TestMessages.Said("the ignored one"));

        Assert.Equal("kept\n", _source.ReadFileAt(commit, "ignored/x.txt"));
        Assert.False(_source.FileExistsAt(commit, "other.txt"));
        Assert.Equal(Author, _source.Describe(commit).Author);
        Assert.Equal(["other.txt"], _source.ChangedPaths(copy));
    }

    [Fact]
    public void Removing_a_working_copy_deletes_its_folder_and_never_follows_a_link_left_in_it()
    {
        var copy = _source.AddWorkingCopy(Scratch("copy"), _source.Head());
        var outside = Scratch("outside");
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "precious.txt"), "keep\n");
        try
        {
            Directory.CreateSymbolicLink(Path.Combine(copy.Folder, "link"), outside);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Links cannot be made here without a privilege this account lacks.
            Directory.Delete(outside, recursive: true);
            outside = Scratch("outside2");
            Directory.CreateDirectory(outside);
            File.WriteAllText(Path.Combine(outside, "precious.txt"), "keep\n");
            Assert.Equal(0, RunShell(copy.Folder, OperatingSystem.IsWindows()
                ? $"mklink /J link \"{outside}\""
                : $"ln -s \"{outside}\" link").ExitCode);
        }

        _source.RemoveWorkingCopy(copy.Folder);

        Assert.False(Directory.Exists(copy.Folder));
        Assert.Equal("keep\n", File.ReadAllText(Path.Combine(outside, "precious.txt")));
        Assert.Equal(1, _repo.WorktreeCount());
        _source.RemoveWorkingCopy(copy.Folder);
    }

    [Fact]
    public void Removing_working_copies_under_a_folder_takes_them_and_the_folder()
    {
        var head = _source.Head();
        var folder = Scratch("copies");
        _source.AddWorkingCopy(Path.Combine(folder, "a"), head);
        _source.AddWorkingCopy(Path.Combine(folder, "b"), head);
        Assert.Equal(3, _repo.WorktreeCount());

        _source.RemoveWorkingCopiesUnder(folder);

        Assert.False(Directory.Exists(folder));
        Assert.Equal(1, _repo.WorktreeCount());
        _source.RemoveWorkingCopiesUnder(folder);
    }

    [Fact]
    public void Opened_inside_a_working_copy_the_main_checkout_is_still_the_main_one()
    {
        var copy = _source.AddWorkingCopy(Scratch("copy"), _source.Head());
        var inside = new GitSourceControl().Open(copy.Folder, Author);

        Assert.Equal(Path.GetFullPath(copy.Folder), inside.RootFolder, ignoreCase: OperatingSystem.IsWindows());
        Assert.Equal(_source.RootFolder, inside.MainRootFolder, ignoreCase: OperatingSystem.IsWindows());
        Assert.Equal(_source.SharedFolder, inside.SharedFolder, ignoreCase: OperatingSystem.IsWindows());
        Assert.Equal(_source.Head(), inside.Head());
    }

    // Real git: what is tested is the environment salon gives it in the launcher's place.
    [Fact]
    public void A_hook_run_by_salons_commit_finds_what_the_launcher_puts_on_the_path()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var cmd = Path.GetFullPath(Path.Combine(_repo.Git("--exec-path"), "..", "..", "..", "cmd"));
        if (!File.Exists(Path.Combine(cmd, "git.exe")))
        {
            return;
        }

        _repo.Write(".git/hooks/prepare-commit-msg", "#!/bin/sh\ngrep --version >/dev/null\n");
        // Real git adds the launcher's folders itself only where MSYSTEM is unset.
        var git = new GitProcess(program: GitProgram.Find(cmd), inherited: environment =>
        {
            environment["PATH"] = cmd;
            environment["MSYSTEM"] = "MSYS";
        });

        var result = git.Run(["-c", "core.hooksPath=.git/hooks", "-c", "commit.gpgsign=false", "commit", "--allow-empty", "--message", "hooked"], _repo.Root);

        Assert.True(result.ExitCode == 0, result.Output);
    }

    private (int ExitCode, string Output) RunGit(string folder, params string[] arguments)
    {
        var result = new GitProcess().Run(arguments, folder);
        return (result.ExitCode, result.Output);
    }

    private static (int ExitCode, string Output) RunShell(string folder, string commandLine)
    {
        var info = OperatingSystem.IsWindows()
            ? new System.Diagnostics.ProcessStartInfo("cmd.exe") { ArgumentList = { "/d", "/c", commandLine } }
            : new System.Diagnostics.ProcessStartInfo("/bin/sh") { ArgumentList = { "-c", commandLine } };
        info.WorkingDirectory = folder;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        info.UseShellExecute = false;
        using var process = System.Diagnostics.Process.Start(info)!;
        var error = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + error.Result);
    }
}
