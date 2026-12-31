using System.Diagnostics;
using System.Text.RegularExpressions;
using Salon.SourceControl;

namespace Salon.Core.Tests.SourceControl;

/// <summary>
/// The contract suite run against the git implementation, on real throwaway repositories: starts git, so the process tier.
/// The two promises the suite leaves to a binding that can hold them (a link in a file tree) are held here.
/// </summary>
[Trait("Tier", "process")]
public sealed class GitSourceControlTests : SourceControlContractTests
{
    protected override ISourceControlFixture CreateFixture() => new GitSourceControlFixture();

    // Beside git alone: the simulation has no run to fail. An answer of "no" may be kept, so a failure must not be one.
    [Fact]
    public void A_run_of_git_that_fails_is_not_answered_as_no()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        var head = fixture.SourceControl.Open(folder, Author).Head();
        var broken = new GitSourceControl(arguments =>
            arguments.Contains("merge-base") || arguments.Contains("ls-tree") ? new GitResult(128, "", "") : null).Open(folder, Author);

        Assert.Throws<SourceControlException>(() => broken.IsAncestor(head, head));
        Assert.Throws<SourceControlException>(() => broken.ReadFileAt(head, "a.txt"));
        Assert.Throws<SourceControlException>(() => broken.FileExistsAt(head, "a.txt"));
    }

    /// <summary>A superproject with a library at <c>Modules/X</c>, which has a submodule of its own at <c>Inner</c>.</summary>
    private static (string Folder, string Commit, string Library, string Inner) WithSubmodules(GitSourceControlFixture fixture)
    {
        var inner = fixture.MakeRepository(new Dictionary<string, string> { ["inner.txt"] = "deep\n" }, Author);
        var library = fixture.MakeRepository(new Dictionary<string, string> { ["lib.txt"] = "one\n" }, Author);
        fixture.AddSubmodule(library, inner, "Inner");
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        return (folder, fixture.AddSubmodule(folder, library, "Modules/X"), library, inner);
    }

    /// <summary>
    /// A commit of the library that removes <c>lib.txt</c>, adds <c>new.txt</c> and moves <c>Inner</c>, pushed and fetched into
    /// the main checkout of <see cref="WithSubmodules"/>.
    /// </summary>
    private static string Pushed(GitSourceControlFixture fixture, string folder, string library, string inner)
    {
        var deeper = fixture.CommitFile(inner, "inner.txt", "deeper\n");
        File.Delete(Path.Combine(library, "lib.txt"));
        fixture.CommitFile(library, "new.txt", "new\n", "Add new");
        var pushed = fixture.CommitPointer(library, "Inner", deeper);
        fixture.Fetch(Path.Combine(folder, "Modules", "X", "Inner"));
        fixture.Fetch(Path.Combine(folder, "Modules", "X"));
        return pushed;
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData(".gitmodules", "submodule.Modules/X.ignore", "all")]
    [InlineData("config", "submodule.Modules/X.ignore", "all")]
    [InlineData("config", "diff.ignoreSubmodules", "all")]
    [InlineData("config", "diff.submodule", "log")]
    public void A_moved_pointer_is_committed_and_shown_whatever_the_settings_say(string? where, string? setting, string? value)
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, commit, library, inner) = WithSubmodules(fixture);
        if (where == ".gitmodules")
        {
            commit = fixture.ConfigureModules(folder, setting!, value!);
        }
        else if (where is not null)
        {
            fixture.Configure(folder, setting!, value!);
        }

        var from = fixture.Head(library);
        var to = Pushed(fixture, folder, library, inner);
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        repository.FillSubmodules(copy.Folder, commit);
        var filled = Path.Combine(copy.Folder, "Modules", "X");
        // What a command may leave in the folder.
        File.WriteAllText(Path.Combine(filled, "output.txt"), "built\n");
        var outside = fixture.NewFolder("outside");
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "precious.txt"), "keep\n");
        TryLinkDirectory(Path.Combine(filled, "link"), outside);
        string[] theirs = [Path.Combine(folder, "Modules"), Path.Combine(folder, ".git", "modules")];
        var files = FilesUnder(theirs);

        var move = repository.MoveSubmodule(copy, "Modules/X", "origin/main");

        Assert.Equal((from, to, PointerWay.Forward), (move.From, move.To, move.Way));
        Assert.Equal(["Next", "Add new"], move.Subjects);
        Assert.False(File.Exists(Path.Combine(filled, "lib.txt")));
        Assert.False(File.Exists(Path.Combine(filled, "output.txt")));
        Assert.False(Directory.Exists(Path.Combine(filled, "link")));
        Assert.Equal("keep\n", File.ReadAllText(Path.Combine(outside, "precious.txt")));
        Assert.Equal("new\n", File.ReadAllText(Path.Combine(filled, "new.txt")));
        Assert.Equal("deeper\n", File.ReadAllText(Path.Combine(filled, "Inner", "inner.txt")));
        Assert.Equal(files, FilesUnder(theirs));
        Assert.Equal(["Modules/X"], repository.ChangedPaths(copy));

        var moved = repository.CommitAll(copy, new(CommitKind.Merge, "moved"));

        Assert.NotNull(moved);
        Assert.Equal([new("Modules/X", to)], repository.SubmodulesAt(moved, ["Modules/X", "a.txt"]));
        var written = fixture.NewFolder("diff");
        repository.WriteDiff(commit, moved, written);
        foreach (var diff in new[] { repository.ReadDiff(commit, moved)!, File.ReadAllText(written) })
        {
            Assert.Contains($"-Subproject commit {from}", diff);
            Assert.Contains($"+Subproject commit {to}", diff);
        }
    }

    [Fact]
    public void Putting_back_a_submodule_restores_the_pointer_and_the_folders_files()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, commit, library, inner) = WithSubmodules(fixture);
        Pushed(fixture, folder, library, inner);
        // A person's setting that would have git go into the submodule.
        fixture.Configure(folder, "submodule.recurse", "true");
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        repository.FillSubmodules(copy.Folder, commit);
        var filled = Path.Combine(copy.Folder, "Modules", "X");
        repository.MoveSubmodule(copy, "Modules/X", "origin/main");

        repository.PutBack(copy, repository.ChangedPaths(copy));

        Assert.Empty(repository.ChangedPaths(copy));
        Assert.False(File.Exists(Path.Combine(filled, "new.txt")));
        Assert.Equal("one\n", File.ReadAllText(Path.Combine(filled, "lib.txt")));
        Assert.Equal("deep\n", File.ReadAllText(Path.Combine(filled, "Inner", "inner.txt")));
        Assert.Null(repository.CommitAll(copy, new(CommitKind.Merge, "put back")));
    }

    [Fact]
    public void A_move_whose_pointer_cannot_be_staged_leaves_the_folder_as_it_was()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, commit, library, inner) = WithSubmodules(fixture);
        var to = Pushed(fixture, folder, library, inner);
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        repository.FillSubmodules(copy.Folder, commit);
        var filled = Path.Combine(copy.Folder, "Modules", "X");
        // What a command may leave in the folder.
        File.WriteAllText(Path.Combine(filled, "output.txt"), "built\n");
        var files = FilesUnder(filled);
        // The token of a git working copy is its own git folder, which holds its index.
        var locked = Path.Combine(copy.Token, "index.lock");
        File.WriteAllText(locked, "");

        var thrown = Assert.Throws<SourceControlException>(() => repository.MoveSubmodule(copy, "Modules/X", to));

        File.Delete(locked);
        Assert.Contains("index.lock", thrown.Message);
        Assert.Equal(files, FilesUnder(filled));
        Assert.Empty(repository.ChangedPaths(copy));

        repository.MoveSubmodule(copy, "Modules/X", to);

        Assert.Equal(["Modules/X"], repository.ChangedPaths(copy));
        Assert.Equal("new\n", File.ReadAllText(Path.Combine(filled, "new.txt")));
    }

    /// <summary>A commit on top of <paramref name="commit"/> that moves the pointer of <c>Modules/X</c>, made in a working copy.</summary>
    private static string Moving(GitSourceControlFixture fixture, IRepository repository, string commit, string to)
    {
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        repository.MoveSubmodule(copy, "Modules/X", to);
        return repository.CommitAll(copy, new(CommitKind.Merge, "moved"))!;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_submodule_follows_a_pointer_the_main_checkout_moved_at_any_depth(bool merges)
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, commit, library, inner) = WithSubmodules(fixture);
        var to = Pushed(fixture, folder, library, inner);
        // A person's setting that has some of git's commands go into a submodule.
        fixture.Configure(folder, "submodule.recurse", "true");
        var repository = fixture.SourceControl.Open(folder, Author);
        var moved = Moving(fixture, repository, commit, to);
        if (merges)
        {
            fixture.CommitFile(folder, "a.txt", "beta\n");
        }

        var module = Path.Combine(folder, "Modules", "X");

        Assert.Null(merges ? repository.Merge(moved, new(CommitKind.Merge, "merged")) : repository.FastForward(moved));

        Assert.Equal("", fixture.Status(folder));
        Assert.Equal(to, fixture.Head(module));
        Assert.Equal(fixture.Head(inner), fixture.Head(Path.Combine(module, "Inner")));
        Assert.Equal("new\n", File.ReadAllText(Path.Combine(module, "new.txt")));
        Assert.False(File.Exists(Path.Combine(module, "lib.txt")));
        Assert.Equal("deeper\n", File.ReadAllText(Path.Combine(module, "Inner", "inner.txt")));
    }

    [Theory]
    [InlineData("changed file")]
    [InlineData("untracked file")]
    [InlineData("another commit")]
    [InlineData("nested change that a setting hides")]
    [InlineData("ignored file that the new commit tracks")]
    [InlineData("commit that is not there")]
    public void A_submodule_that_cannot_follow_is_left_as_it_was_and_the_move_is_made(string holds)
    {
        const string Missing = "0123456789012345678901234567890123456789";
        using var fixture = new GitSourceControlFixture();
        var (folder, commit, library, inner) = WithSubmodules(fixture);
        var to = Pushed(fixture, folder, library, inner);
        var repository = fixture.SourceControl.Open(folder, Author);
        var moved = holds == "commit that is not there"
            ? fixture.CommitPointer(repository.AddWorkingCopy(fixture.NewFolder("wc"), commit).Folder, "Modules/X", Missing)
            : Moving(fixture, repository, commit, to);
        var module = Path.Combine(folder, "Modules", "X");
        var deep = Path.Combine(module, "Inner");
        switch (holds)
        {
            case "changed file":
                File.WriteAllText(Path.Combine(module, "lib.txt"), "mine\n");
                break;
            case "untracked file":
                File.WriteAllText(Path.Combine(module, "mine.txt"), "mine\n");
                break;
            case "another commit":
                fixture.CommitFile(module, "lib.txt", "mine\n");
                break;
            case "nested change that a setting hides":
                fixture.Configure(module, "submodule.Inner.ignore", "all");
                File.WriteAllText(Path.Combine(deep, "inner.txt"), "mine\n");
                break;
            case "ignored file that the new commit tracks":
                var exclude = Path.Combine(folder, ".git", "modules", "Modules", "X", "info", "exclude");
                Directory.CreateDirectory(Path.GetDirectoryName(exclude)!);
                File.WriteAllText(exclude, "new.txt\n");
                File.WriteAllText(Path.Combine(module, "new.txt"), "mine\n");
                break;
        }

        var (at, deepAt, files) = (fixture.Head(module), fixture.Head(deep), FilesUnder(module));

        Assert.Null(repository.FastForward(moved));

        Assert.Equal(moved, repository.Head());
        Assert.Equal((at, deepAt), (fixture.Head(module), fixture.Head(deep)));
        Assert.Equal(files, FilesUnder(module));
        Assert.Contains("Modules/X", fixture.Status(folder));
    }

    [Fact]
    public void A_merge_that_is_aborted_touches_no_submodule()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, commit, library, inner) = WithSubmodules(fixture);
        var to = Pushed(fixture, folder, library, inner);
        // A person's setting that has some of git's commands go into a submodule.
        fixture.Configure(folder, "submodule.recurse", "true");
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        repository.MoveSubmodule(copy, "Modules/X", to);
        File.WriteAllText(Path.Combine(copy.Folder, "a.txt"), "theirs\n");
        var theirs = repository.CommitAll(copy, new(CommitKind.Merge, "theirs"))!;
        fixture.CommitFile(folder, "a.txt", "ours\n");
        var module = Path.Combine(folder, "Modules", "X");
        var (at, files) = (fixture.Head(module), FilesUnder(module));

        Assert.NotNull(repository.Merge(theirs, new(CommitKind.Merge, "merged")));

        Assert.Equal(at, fixture.Head(module));
        Assert.Equal(files, FilesUnder(module));
        Assert.Equal("", fixture.Status(folder));
    }

    [Fact]
    public void A_refused_move_says_why_and_changes_nothing()
    {
        const string Missing = "0123456789012345678901234567890123456789";
        using var fixture = new GitSourceControlFixture();
        var (folder, added, library, _) = WithSubmodules(fixture);
        // A pointer that .gitmodules does not name is no submodule.
        var commit = fixture.CommitPointer(folder, "stray", added);
        var module = Path.Combine(folder, "Modules", "X");
        var lacking = fixture.CommitPointer(library, "Inner", Missing);
        fixture.Fetch(module);
        var unpushed = fixture.CommitFile(module, "lib.txt", "local\n");
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        repository.FillSubmodules(copy.Folder, commit);

        void Refused(string path, string name, params string[] said)
        {
            var thrown = Assert.Throws<SourceControlException>(() => repository.MoveSubmodule(copy, path, name));
            Assert.All(said, part => Assert.Contains(part, thrown.Message));
            Assert.Empty(repository.ChangedPaths(copy));
            Assert.Equal("one\n", File.ReadAllText(Path.Combine(copy.Folder, "Modules", "X", "lib.txt")));
        }

        Refused("a.txt", "origin/main", "'a.txt' is no submodule");
        Refused("stray", "origin/main", "'stray' is no submodule");
        Refused("Modules/X/Inner", "origin/main", "is no submodule");
        Refused("Modules/X", "nothing", "'nothing'", "git -C Modules/X fetch");
        Refused("Modules/X", "--all", "git -C Modules/X fetch");
        // git reads this one, as all but that commit.
        Refused("Modules/X", "^HEAD", "has no commit '^HEAD'", "git -C Modules/X fetch");
        // git says nothing of an entry that a reflog does not hold, and does not answer it with 1.
        Refused("Modules/X", "HEAD@{99}", "has no commit 'HEAD@{99}'");
        Refused("Modules/X", unpushed, unpushed, "remote-tracking branch");
        // The commit of a submodule within it is found to be missing only as its files are written.
        Refused("Modules/X", lacking, "'Modules/X/Inner'", Missing);

        fixture.Deinitialise(folder, "Modules/X");
        Refused("Modules/X", "HEAD", "not initialised");
    }

    [Fact]
    public void A_submodule_without_a_remote_takes_a_commit_of_its_own_and_each_move_says_which_way_it_went()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, commit, _, _) = WithSubmodules(fixture);
        var module = Path.Combine(folder, "Modules", "X");
        var from = fixture.Head(module);
        fixture.RemoveRemote(module);
        var local = fixture.CommitFile(module, "lib.txt", "local\n", "Local");
        var aside = fixture.CommitByHand(module, from, "Aside", Author);
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        var file = Path.Combine(copy.Folder, "Modules", "X", "lib.txt");

        var forward = repository.MoveSubmodule(copy, "Modules/X", local);

        Assert.Equal(PointerWay.Forward, forward.Way);
        Assert.Equal(["Local"], forward.Subjects);
        Assert.Equal("local\n", File.ReadAllText(file));

        var back = repository.MoveSubmodule(copy, "Modules/X", from);

        Assert.Equal((local, PointerWay.Back), (back.From, back.Way));
        Assert.Equal(["Local"], back.Subjects);
        Assert.Equal("one\n", File.ReadAllText(file));
        Assert.Empty(repository.ChangedPaths(copy));

        repository.MoveSubmodule(copy, "Modules/X", local);
        var sideways = repository.MoveSubmodule(copy, "Modules/X", aside);

        Assert.Equal(PointerWay.Aside, sideways.Way);
        Assert.Equal(["Aside", "Local"], sideways.Subjects.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Two_moves_of_a_pointer_merge_along_one_line_of_history_and_conflict_along_two()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, commit, _, _) = WithSubmodules(fixture);
        var module = Path.Combine(folder, "Modules", "X");
        var from = fixture.Head(module);
        fixture.RemoveRemote(module);
        var near = fixture.CommitByHand(module, from, "Near", Author);
        var far = fixture.CommitByHand(module, near, "Far", Author);
        var aside = fixture.CommitByHand(module, from, "Aside", Author);
        var repository = fixture.SourceControl.Open(folder, Author);
        string Moved(string to)
        {
            var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
            repository.MoveSubmodule(copy, "Modules/X", to);
            return repository.CommitAll(copy, new(CommitKind.Merge, "moved"))!;
        }

        var (ours, further, other) = (Moved(near), Moved(far), Moved(aside));

        Assert.Empty(repository.Conflicts(ours, further)!);
        var merged = repository.MergeCommits(ours, further, new(CommitKind.Merge, "one line"))!;
        Assert.Equal([new("Modules/X", far)], repository.SubmodulesAt(merged, ["Modules/X"]));

        Assert.Equal(["Modules/X"], repository.Conflicts(ours, other));
        Assert.Null(repository.MergeCommits(ours, other, new(CommitKind.Merge, "two lines")));
    }

    /// <summary>
    /// A commit of the library of <see cref="WithSubmodules"/> that removes <c>lib.txt</c>, adds <c>new.txt</c> and moves
    /// <c>Inner</c>, fetched into nothing: the main checkout's submodules lack it.
    /// </summary>
    private static string Landed(GitSourceControlFixture fixture, string library)
    {
        fixture.CommitFile(Path.Combine(library, "Inner"), "inner.txt", "deeper\n");
        File.Delete(Path.Combine(library, "lib.txt"));
        return fixture.CommitFile(library, "new.txt", "new\n");
    }

    private static SubmoduleLibraries Listed(string library) => new("me", [new("Modules/X", library)]);

    /// <summary>A commit on top of <paramref name="commit"/> that points <c>Modules/X</c> at a commit nothing in the consumer need hold.</summary>
    private static string Pointing(GitSourceControlFixture fixture, IRepository repository, string commit, string to) =>
        fixture.CommitPointer(repository.AddWorkingCopy(fixture.NewFolder("wc"), commit).Folder, "Modules/X", to);

    [Fact]
    public void A_library_listed_while_the_repository_is_open_is_what_its_submodule_is_filled_from()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, added, library, _) = WithSubmodules(fixture);
        var to = Landed(fixture, library);
        SubmoduleLibraries? listed = null;
        var repository = fixture.SourceControl.Open(folder, Author).WithLibraries(() => listed);
        var commit = Pointing(fixture, repository, added, to);
        var first = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        Assert.Throws<SourceControlException>(() => repository.FillSubmodules(first.Folder, commit));

        listed = Listed(library);
        // A library is read even where the main checkout has no submodule to read.
        fixture.Deinitialise(folder, "Modules/X");
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        string[] theirs = [library, Path.Combine(folder, "Modules"), Path.Combine(folder, ".git", "modules")];
        var files = FilesUnder(theirs);

        Assert.Equal([new("Modules/X", true), new("Modules/X/Inner", true)], repository.FillSubmodules(copy.Folder, commit));

        var filled = Path.Combine(copy.Folder, "Modules", "X");
        void HoldsTheCommit()
        {
            Assert.Equal("new\n", File.ReadAllText(Path.Combine(filled, "new.txt")));
            Assert.False(File.Exists(Path.Combine(filled, "lib.txt")));
            Assert.Equal("deeper\n", File.ReadAllText(Path.Combine(filled, "Inner", "inner.txt")));
        }

        HoldsTheCommit();

        File.WriteAllText(Path.Combine(filled, "new.txt"), "mine\n");
        repository.PutBack(copy, ["Modules/X"]);

        HoldsTheCommit();
        Assert.Equal(files, FilesUnder(theirs));
    }

    [Fact]
    public void A_recorded_commit_the_library_lacks_is_refused_with_its_folder_and_how_to_fetch_it()
    {
        const string Missing = "0123456789012345678901234567890123456789";
        using var fixture = new GitSourceControlFixture();
        var (folder, added, library, _) = WithSubmodules(fixture);
        var repository = fixture.SourceControl.Open(folder, Author).WithLibraries(() => Listed(library));
        var commit = Pointing(fixture, repository, added, Missing);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        // A commit of the library that records, one level down, a commit that its own submodule lacks.
        var nested = Pointing(fixture, repository, added, fixture.CommitPointer(library, "Inner", Missing));
        var second = repository.AddWorkingCopy(fixture.NewFolder("wc"), nested);

        void Lacks(string holder, Action act)
        {
            var thrown = Assert.Throws<SourceControlException>(act);
            Assert.All([Missing, holder, "git -C", " fetch"], part => Assert.Contains(part, thrown.Message));
        }

        Lacks(library, () => repository.FillSubmodules(copy.Folder, commit));
        Lacks(library, () => repository.PutBack(copy, ["Modules/X"]));
        // The pointer the move starts from, which it counts the commits from.
        Lacks(library, () => repository.MoveSubmodule(copy, "Modules/X", "main"));
        Assert.Empty(repository.ChangedPaths(copy));
        Lacks(Path.Combine(library, "Inner"), () => repository.FillSubmodules(second.Folder, nested));
    }

    [Theory]
    [InlineData("checked-out branch", true)]
    [InlineData("refs/remotes/origin/topic", true)]
    [InlineData("refs/heads/consumer/me/main", true)]
    [InlineData("refs/heads/salon/a-task", false)]
    [InlineData("refs/heads/consumer/me-two/main", false)]
    [InlineData("detached HEAD", false)]
    public void A_move_takes_from_a_library_only_what_a_branch_there_holds_for_this_consumer(string heldBy, bool taken)
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, commit, library, _) = WithSubmodules(fixture);
        var repository = fixture.SourceControl.Open(folder, Author).WithLibraries(() => Listed(library));
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        repository.FillSubmodules(copy.Folder, commit);
        string to, name;
        if (heldBy is "checked-out branch" or "detached HEAD")
        {
            if (heldBy == "detached HEAD")
            {
                fixture.Detach(library);
            }

            to = fixture.CommitFile(library, "new.txt", "new\n");
            // The main checkout's submodule has a branch of this name too, at the old commit.
            name = heldBy == "detached HEAD" ? to : "main";
        }
        else
        {
            to = name = fixture.CommitByHand(library, fixture.Head(library), "Side", Author);
            fixture.UpdateRef(library, heldBy, to);
        }

        var files = FilesUnder(library);

        if (taken)
        {
            Assert.Equal(to, repository.MoveSubmodule(copy, "Modules/X", name).To);
            Assert.Equal(["Modules/X"], repository.ChangedPaths(copy));
        }
        else
        {
            // The library has no remote, which without a library would let any commit through.
            var thrown = Assert.Throws<SourceControlException>(() => repository.MoveSubmodule(copy, "Modules/X", name));
            Assert.All([to, library, "checked-out branch", "remote-tracking", "consumer/me/"], part => Assert.Contains(part, thrown.Message));
            Assert.Empty(repository.ChangedPaths(copy));
        }

        Assert.Equal(files, FilesUnder(library));
    }

    private static List<string> RefLines(GitSourceControlFixture fixture, string repository) =>
        [.. fixture.Refs(repository).Split('\n', StringSplitOptions.RemoveEmptyEntries)];

    /// <summary>The refs of a repository as they are to be once these are added to <paramref name="before"/> or take the place of those of their names.</summary>
    private static IEnumerable<string> With(List<string> before, params (string Name, string Commit)[] set) =>
        before.Where(line => !set.Any(one => line.StartsWith(one.Name + " ", StringComparison.Ordinal)))
            .Concat(set.Select(one => $"{one.Name} {one.Commit}"))
            .Order(StringComparer.Ordinal);

    [Fact]
    public void Each_branch_of_a_consumer_sets_its_own_library_branch_and_no_other_ref_is_written()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, added, library, _) = WithSubmodules(fixture);
        var older = fixture.Head(library);
        var to = Landed(fixture, library);
        var repository = fixture.SourceControl.Open(folder, Author).WithLibraries(() => Listed(library));
        // Neither checked out in the consumer nor in its submodule, which stays at the older commit.
        fixture.UpdateRef(folder, "refs/heads/feature/x", Pointing(fixture, repository, added, to));
        var before = RefLines(fixture, library);

        Assert.Empty(repository.SetLibraryBranches("feature/x"));
        Assert.Empty(repository.SetLibraryBranches("main"));

        Assert.Equal(With(before, ("refs/heads/consumer/me/feature/x", to), ("refs/heads/consumer/me/main", older)), RefLines(fixture, library));
    }

    [Fact]
    public void A_pointer_put_back_sets_the_library_branch_back_and_keeps_the_commit_it_stood_at()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, added, library, _) = WithSubmodules(fixture);
        var older = fixture.Head(library);
        var to = Landed(fixture, library);
        var repository = fixture.SourceControl.Open(folder, Author).WithLibraries(() => Listed(library));
        var forward = Pointing(fixture, repository, added, to);
        var back = Pointing(fixture, repository, forward, older);
        var before = RefLines(fixture, library);
        void Set(string commit)
        {
            fixture.UpdateRef(folder, "refs/heads/topic", commit);
            Assert.Empty(repository.SetLibraryBranches("topic"));
        }

        Set(forward);
        Set(back);

        (string, string) kept = ($"refs/salon/me/{to}", to);
        Assert.Equal(With(before, ("refs/heads/consumer/me/topic", older), kept), RefLines(fixture, library));

        // Ahead of where the branch stands, so that nothing need be kept for it.
        Set(forward);

        Assert.Equal(With(before, ("refs/heads/consumer/me/topic", to), kept), RefLines(fixture, library));
    }

    [Theory]
    [InlineData("the library")]
    [InlineData("a linked working copy of it")]
    public void A_library_branch_that_is_checked_out_is_left_with_why_unless_it_is_at_the_pointer(string where)
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, added, library, _) = WithSubmodules(fixture);
        var to = Landed(fixture, library);
        fixture.UpdateRef(library, "refs/heads/consumer/me/topic", to);
        var holder = library;
        if (where == "the library")
        {
            fixture.Checkout(library, "consumer/me/topic");
        }
        else
        {
            holder = fixture.NewFolder("lib-wc");
            fixture.AddWorktree(library, holder, "consumer/me/topic");
        }

        var repository = fixture.SourceControl.Open(folder, Author).WithLibraries(() => Listed(library));
        // The pointer of this commit is behind the library's branch.
        fixture.UpdateRef(folder, "refs/heads/topic", added);
        var before = RefLines(fixture, library);

        var left = Assert.Single(repository.SetLibraryBranches("topic"));

        Assert.Equal("Modules/X", left.Path);
        Assert.All(["consumer/me/topic", "checked out", Path.GetFileName(holder)], part => Assert.Contains(part, left.Why));
        Assert.Equal(before, RefLines(fixture, library));

        fixture.UpdateRef(folder, "refs/heads/topic", Pointing(fixture, repository, added, to));

        Assert.Empty(repository.SetLibraryBranches("topic"));
        Assert.Equal(before, RefLines(fixture, library));
    }

    [Theory]
    [InlineData("feature", "feature/x")]
    [InlineData("feature/x", "feature")]
    public void A_library_branch_left_behind_that_blocks_the_name_is_named_and_kept(string leftBehind, string branch)
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, added, library, _) = WithSubmodules(fixture);
        fixture.UpdateRef(library, $"refs/heads/consumer/me/{leftBehind}", fixture.Head(library));
        fixture.UpdateRef(folder, $"refs/heads/{branch}", added);
        var repository = fixture.SourceControl.Open(folder, Author).WithLibraries(() => Listed(library));
        var before = RefLines(fixture, library);

        var left = Assert.Single(repository.SetLibraryBranches(branch));

        Assert.All([$"'consumer/me/{leftBehind}' there blocks", $"'consumer/me/{branch}'"], part => Assert.Contains(part, left.Why));
        Assert.Equal(before, RefLines(fixture, library));
    }

    [Theory]
    [InlineData("the commit cannot be kept")]
    [InlineData("git cannot say whether the pointer is ahead")]
    [InlineData("a commit is put on the branch meanwhile")]
    public void A_library_branch_stays_where_moving_it_could_lose_a_commit(string why)
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, added, library, _) = WithSubmodules(fixture);
        var older = fixture.Head(library);
        var to = Landed(fixture, library);
        const string Branch = "refs/heads/consumer/me/topic";
        var stands = to;
        fixture.UpdateRef(library, Branch, to);
        fixture.UpdateRef(folder, "refs/heads/topic", added);
        if (why == "the commit cannot be kept")
        {
            // A ref of this name leaves no room for the refs under it.
            fixture.UpdateRef(library, "refs/salon/me", older);
        }

        var theirs = fixture.CommitByHand(library, to, "Meanwhile", Author);
        var repository = new GitSourceControl(arguments =>
        {
            if (why == "git cannot say whether the pointer is ahead" && arguments.Contains("merge-base"))
            {
                return new GitResult(128, "", "");
            }

            if (why == "a commit is put on the branch meanwhile" && arguments.Contains("update-ref") && arguments.Contains(Branch))
            {
                fixture.UpdateRef(library, Branch, stands = theirs);
            }

            return null;
        }).Open(folder, Author).WithLibraries(() => Listed(library));

        var left = Assert.Single(repository.SetLibraryBranches("topic"));

        Assert.Contains("git ", left.Why);
        Assert.Contains($"{Branch} {stands}", RefLines(fixture, library));
    }

    [Theory]
    [InlineData("lacks the commit")]
    [InlineData("is gone")]
    public void A_library_that_cannot_be_set_is_answered_with_why_and_the_next_is_still_set(string library)
    {
        const string Missing = "0123456789012345678901234567890123456789";
        using var fixture = new GitSourceControlFixture();
        var (folder, added, first, _) = WithSubmodules(fixture);
        var second = fixture.MakeRepository(new Dictionary<string, string> { ["other.txt"] = "other\n" }, Author);
        var both = fixture.AddSubmodule(folder, second, "Modules/Y");
        if (library == "is gone")
        {
            first = fixture.NewFolder("gone");
        }

        var repository = fixture.SourceControl.Open(folder, Author)
            .WithLibraries(() => new SubmoduleLibraries("me", [new("Modules/X", first), new("Modules/Y", second)]));
        fixture.UpdateRef(folder, "refs/heads/topic", library == "is gone" ? both : Pointing(fixture, repository, both, Missing));

        var left = Assert.Single(repository.SetLibraryBranches("topic"));

        Assert.Equal("Modules/X", left.Path);
        string[] said = library == "is gone" ? [first, "no repository"] : [first, Missing, "git -C", " fetch"];
        Assert.All(said, part => Assert.Contains(part, left.Why));
        Assert.Contains($"refs/heads/consumer/me/topic {fixture.Head(second)}", RefLines(fixture, second));
    }

    [Fact]
    public void A_consumer_branch_that_is_not_there_is_answered_and_a_submodule_it_does_not_record_is_left_alone()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, _, library, _) = WithSubmodules(fixture);
        var path = "Modules/X";
        var repository = fixture.SourceControl.Open(folder, Author)
            .WithLibraries(() => new SubmoduleLibraries("me", [new(path, library)]));
        var before = RefLines(fixture, library);

        var left = Assert.Single(repository.SetLibraryBranches("gone"));
        Assert.Contains("no branch 'gone'", left.Why);

        path = "Modules/Z";
        Assert.Empty(repository.SetLibraryBranches("main"));
        Assert.Equal(before, RefLines(fixture, library));
    }

    [Fact]
    public void With_no_library_given_setting_the_library_branches_starts_no_git()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        var started = 0;
        var repository = new GitSourceControl(_ =>
        {
            started++;
            return null;
        }).Open(folder, Author);
        var opening = started;

        Assert.Empty(repository.SetLibraryBranches("main"));
        Assert.Empty(repository.WithLibraries(() => new SubmoduleLibraries("me", [])).SetLibraryBranches("main"));
        Assert.Equal(opening, started);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    public void A_submodule_is_given_the_commit_it_lacks_from_the_library_and_nothing_else(string? protocol)
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, commit, library, _) = WithSubmodules(fixture);
        var to = Landed(fixture, library);
        // So the commit is the tip of no branch, and there is a tag that a fetch could bring along.
        fixture.UpdateRef(library, "refs/tags/theirs", to);
        fixture.CommitFile(library, "new.txt", "newer\n");
        var module = Path.Combine(folder, "Modules", "X");
        var deep = Path.Combine(module, "Inner");
        // A person's settings: the old protocol, and a pruning that would take their tag.
        fixture.UpdateRef(module, "refs/tags/mine", fixture.Head(module));
        fixture.Configure(module, "fetch.prune", "true");
        fixture.Configure(module, "fetch.pruneTags", "true");
        fixture.Configure(folder, "submodule.recurse", "true");
        if (protocol is not null)
        {
            fixture.Configure(module, "protocol.version", protocol);
        }

        var repository = fixture.SourceControl.Open(folder, Author).WithLibraries(() => Listed(library));
        var moved = Pointing(fixture, repository, commit, to);
        var fetched = Path.Combine(folder, ".git", "modules", "Modules", "X", "FETCH_HEAD");
        var (refs, deepAt, had, files) = (fixture.Refs(module), fixture.Head(deep), File.Exists(fetched), FilesUnder(library));

        Assert.Null(repository.FastForward(moved));

        Assert.Equal(to, fixture.Head(module));
        Assert.Equal("new\n", File.ReadAllText(Path.Combine(module, "new.txt")));
        Assert.Equal((refs, had), (fixture.Refs(module), File.Exists(fetched)));
        // Its new commit is in the library's Inner alone, and nothing is fetched down there.
        Assert.Equal(deepAt, fixture.Head(deep));
        Assert.Equal(files, FilesUnder(library));
    }

    [Theory]
    [InlineData("untracked file")]
    [InlineData("commit the library lacks")]
    public void A_submodule_that_cannot_follow_from_its_library_is_left_without_the_commit(string holds)
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, commit, library, _) = WithSubmodules(fixture);
        var to = holds == "commit the library lacks" ? "0123456789012345678901234567890123456789" : Landed(fixture, library);
        var module = Path.Combine(folder, "Modules", "X");
        if (holds == "untracked file")
        {
            File.WriteAllText(Path.Combine(module, "mine.txt"), "mine\n");
        }

        var repository = fixture.SourceControl.Open(folder, Author).WithLibraries(() => Listed(library));
        var moved = Pointing(fixture, repository, commit, to);
        var at = fixture.Head(module);

        Assert.Null(repository.FastForward(moved));

        Assert.Equal(moved, repository.Head());
        Assert.Equal(at, fixture.Head(module));
        Assert.False(fixture.SourceControl.Open(module, Author).HasCommit(to));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void With_no_library_given_a_fill_a_move_and_a_merge_start_the_git_calls_they_did(bool empty)
    {
        List<string> Calls(Func<IRepository, IRepository> opened)
        {
            using var fixture = new GitSourceControlFixture();
            var (folder, commit, library, inner) = WithSubmodules(fixture);
            var to = Pushed(fixture, folder, library, inner);
            var calls = new List<string>();
            // Ids and the folders made up for a run differ between the two runs.
            var repository = opened(new GitSourceControl(arguments =>
            {
                calls.Add(Regex.Replace(string.Join(' ', arguments), "[0-9a-f]{8,}", "*"));
                return null;
            }).Open(folder, Author));
            var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
            repository.FillSubmodules(copy.Folder, commit);
            repository.MoveSubmodule(copy, "Modules/X", to);
            var moved = repository.CommitAll(copy, new(CommitKind.Merge, "moved"))!;
            Assert.Null(repository.Merge(moved, new(CommitKind.Merge, "merged")));
            Assert.Equal(to, fixture.Head(Path.Combine(folder, "Modules", "X")));
            return calls;
        }

        var none = empty ? new SubmoduleLibraries("me", []) : null;

        Assert.Equal(Calls(repository => repository), Calls(repository => repository.WithLibraries(() => none)));
    }

    private static List<(string File, string Content)> FilesUnder(params string[] folders) =>
        [.. folders.SelectMany(folder => Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            .Order(StringComparer.Ordinal)
            .Select(file => (file, Convert.ToBase64String(File.ReadAllBytes(file))))];

    [Fact]
    public void Submodules_are_filled_at_the_recorded_commits_and_git_sees_nothing_of_them()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, added, _, _) = WithSubmodules(fixture);
        // A pointer that .gitmodules does not name is no submodule.
        var commit = fixture.CommitPointer(folder, "stray", added);
        var module = Path.Combine(folder, "Modules", "X");
        fixture.CommitFile(Path.Combine(module, "Inner"), "inner.txt", "newer\n");
        fixture.CommitFile(module, "lib.txt", "two\n");
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);
        var filled = Path.Combine(copy.Folder, "Modules", "X");
        string[] theirs = [Path.Combine(folder, "Modules"), Path.Combine(folder, ".git", "modules")];
        var files = FilesUnder(theirs);

        Assert.Equal([new("Modules/X", true), new("Modules/X/Inner", true)], repository.FillSubmodules(copy.Folder, commit));
        Assert.Equal("one\n", File.ReadAllText(Path.Combine(filled, "lib.txt")));
        Assert.Equal("deep\n", File.ReadAllText(Path.Combine(filled, "Inner", "inner.txt")));
        Assert.Empty(repository.ChangedPaths(copy));
        Assert.Null(repository.CommitAll(copy, new(CommitKind.Merge, "filled")));

        File.WriteAllText(Path.Combine(filled, "lib.txt"), "changed\n");
        File.WriteAllText(Path.Combine(filled, "more.txt"), "more\n");
        File.WriteAllText(Path.Combine(filled, "Inner", "more.txt"), "more\n");

        Assert.Empty(repository.ChangedPaths(copy));
        Assert.Null(repository.CommitAll(copy, new(CommitKind.Merge, "written")));

        repository.RemoveWorkingCopy(copy.Folder);

        Assert.False(Directory.Exists(copy.Folder));
        Assert.Equal(files, FilesUnder(theirs));
    }

    [Fact]
    public void A_submodule_the_main_checkout_has_not_initialised_is_left_empty_at_any_depth()
    {
        using var fixture = new GitSourceControlFixture();
        var (folder, commit, _, _) = WithSubmodules(fixture);
        var repository = fixture.SourceControl.Open(folder, Author);

        fixture.Deinitialise(Path.Combine(folder, "Modules", "X"), "Inner");
        var first = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);

        Assert.Equal([new("Modules/X", true), new("Modules/X/Inner", false)], repository.FillSubmodules(first.Folder, commit));
        Assert.Empty(Directory.EnumerateFileSystemEntries(Path.Combine(first.Folder, "Modules", "X", "Inner")));

        fixture.Deinitialise(folder, "Modules/X");
        var second = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);

        Assert.Equal([new("Modules/X", false)], repository.FillSubmodules(second.Folder, commit));
        Assert.Empty(Directory.EnumerateFileSystemEntries(Path.Combine(second.Folder, "Modules", "X")));
    }

    [Fact]
    public void A_recorded_commit_the_submodule_lacks_is_refused_with_how_to_fetch_it()
    {
        const string Missing = "0123456789012345678901234567890123456789";
        using var fixture = new GitSourceControlFixture();
        var (folder, _, _, _) = WithSubmodules(fixture);
        var library = fixture.CommitPointer(Path.Combine(folder, "Modules", "X"), "Inner", Missing);
        var commit = fixture.CommitPointer(folder, "Modules/X", library);
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), commit);

        var thrown = Assert.Throws<SourceControlException>(() => repository.FillSubmodules(copy.Folder, commit));

        Assert.Contains("'Modules/X/Inner'", thrown.Message);
        Assert.Contains(Missing, thrown.Message);
        Assert.Contains("git -C Modules/X/Inner fetch", thrown.Message);
    }

    // Beside git alone: the simulation starts none.
    [Fact]
    public void Filling_a_folder_without_gitmodules_starts_no_git()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        var repository = fixture.SourceControl.Open(folder, Author);
        var head = repository.Head();
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), head);
        var runs = 0;
        var watched = new GitSourceControl(_ =>
        {
            runs++;
            return null;
        }).Open(folder, Author);
        var opened = runs;

        Assert.Empty(watched.FillSubmodules(copy.Folder, head));
        Assert.Equal(opened, runs);
    }

    [Fact]
    public void ReadFileAt_gives_null_for_a_link_in_the_file_tree()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        var repository = fixture.SourceControl.Open(folder, Author);
        var withLink = fixture.CommitLink(folder, repository.Head(), "link", "a.txt");

        Assert.True(repository.FileExistsAt(withLink, "link"));
        Assert.Null(repository.ReadFileAt(withLink, "link"));
        Assert.Null(repository.ReadFileWithin(withLink, "link", 100));
        Assert.Equal("alpha\n", repository.ReadFileAt(withLink, "a.txt"));
    }

    // Beside git alone: a file tree of the simulation holds text, and what reads the blob is git's own.
    [Fact]
    public void ReadFileWithin_gives_the_bytes_as_committed_and_reads_no_file_over_the_limit()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), repository.Head());
        byte[] bytes = [0xEF, 0xBB, 0xBF, (byte)'a', 0xE2, 0x82, 0xFF, 0x00, (byte)'\n'];
        File.WriteAllBytes(Path.Combine(copy.Folder, "bytes.bin"), bytes);
        var commit = repository.CommitFile(copy, "bytes.bin", new(CommitKind.Merge, "bytes"));
        var reads = 0;
        var watched = new GitSourceControl(arguments =>
        {
            reads += arguments.Contains("cat-file") && arguments.Contains("blob") ? 1 : 0;
            return null;
        }).Open(folder, Author);

        Assert.Null(watched.ReadFileWithin(commit, "bytes.bin", bytes.Length - 1)!.Content);
        Assert.Equal(0, reads);
        Assert.Equal(bytes, watched.ReadFileWithin(commit, "bytes.bin", bytes.Length)!.Content);
        Assert.Equal(1, reads);
    }

    [Fact]
    public void ListFilesAt_lists_a_link_so_that_reading_it_can_be_refused()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["dir/a.txt"] = "alpha\n" }, Author);
        var repository = fixture.SourceControl.Open(folder, Author);
        var withLink = fixture.CommitLink(folder, repository.Head(), "dir/link", "a.txt");

        Assert.Equal(["dir/a.txt", "dir/link"], repository.ListFilesAt(withLink, "dir"));
    }

    [Fact]
    public void RemoveWorkingCopy_does_not_follow_a_link_left_in_the_copy()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        var repository = fixture.SourceControl.Open(folder, Author);
        var copy = repository.AddWorkingCopy(fixture.NewFolder("wc"), repository.Head());
        var outside = fixture.NewFolder("outside");
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "precious.txt"), "keep\n");
        if (!TryLinkDirectory(Path.Combine(copy.Folder, "link"), outside))
        {
            // A link cannot be made on this machine: nothing to hold.
            repository.RemoveWorkingCopy(copy.Folder);
            return;
        }

        repository.RemoveWorkingCopy(copy.Folder);

        Assert.False(Directory.Exists(copy.Folder));
        Assert.Equal("keep\n", File.ReadAllText(Path.Combine(outside, "precious.txt")));
    }

    [Fact]
    public void CommitStaged_reports_what_a_hook_that_refuses_said()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        fixture.ConfigurePerson(folder, new Signature("Pat Person", "pat@example.test"));
        var hooks = fixture.NewFolder("hooks");
        Directory.CreateDirectory(hooks);
        var hook = Path.Combine(hooks, "pre-commit");
        File.WriteAllText(hook, "#!/bin/sh\necho the hook says no\nexit 1\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(hook, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        fixture.Configure(folder, "core.hooksPath", hooks.Replace('\\', '/'));
        var repository = fixture.SourceControl.Open(folder, Author);
        var head = repository.Head();
        File.WriteAllText(Path.Combine(folder, "a.txt"), "changed\n");
        fixture.Stage(folder, "a.txt");

        var refused = Assert.Throws<SourceControlException>(() => repository.CommitStaged(new CommitMessage(CommitKind.Docs, "Say how")));

        Assert.Contains("the hook says no", refused.Message);
        Assert.Equal(head, repository.Head());
    }

    [Fact]
    public void FastForward_makes_no_commit_where_the_settings_ask_every_merge_to_make_one()
    {
        using var fixture = new GitSourceControlFixture();
        var folder = fixture.MakeRepository(new Dictionary<string, string> { ["a.txt"] = "alpha\n" }, Author);
        fixture.Configure(folder, "merge.ff", "false");
        fixture.Configure(folder, "branch.main.mergeoptions", "--no-ff");
        var repository = fixture.SourceControl.Open(folder, Author);
        var next = fixture.CommitByHand(folder, repository.Head(), "Next", Author);

        Assert.Null(repository.FastForward(next));

        Assert.Equal(next, repository.Head());
    }

    private static bool TryLinkDirectory(string link, string target)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                // A junction needs no privilege.
                var info = new ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                info.ArgumentList.Add("/c");
                info.ArgumentList.Add($"mklink /J \"{link}\" \"{target}\"");
                using var process = Process.Start(info)!;
                process.StandardOutput.ReadToEnd();
                process.StandardError.ReadToEnd();
                process.WaitForExit();
                return process.ExitCode == 0;
            }

            Directory.CreateSymbolicLink(link, target);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            return false;
        }
    }
}
