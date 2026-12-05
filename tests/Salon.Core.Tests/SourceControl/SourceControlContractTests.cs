using Salon.SourceControl;

namespace Salon.Core.Tests.SourceControl;

/// <summary>
/// Holds an implementation of <see cref="ISourceControl"/> to what each comment of the contract promises, one test per promise.
/// Written against the contract alone: no assumption about how a commit id looks beyond text that is the same each time.
/// A concrete class gives the implementation through <see cref="CreateFixture"/>; the simulation's is
/// <see cref="SimulatedSourceControlTests"/>.
///
/// Where a promise is the contract's but this suite cannot test it for every implementation, the test says so:
/// a link in a file tree (<see cref="ReadFileAt_gives_null_for_a_folder_and_for_a_missing_path"/>,
/// <see cref="RemoveWorkingCopy_deletes_the_folder_with_what_is_in_it"/>), a branch that is not checked out of the main
/// checkout, a configured name that is missing, and what <see cref="IRepository.Conflicts"/> says when it "cannot say".
/// </summary>
public abstract class SourceControlContractTests : IDisposable
{
    protected static readonly Signature Author = new("Ada Author", "ada@example.test");

    private static readonly IReadOnlyDictionary<string, string> Files = new Dictionary<string, string>
    {
        ["a.txt"] = "alpha\n",
        ["b.txt"] = "beta\n",
        ["dir/c.txt"] = "gamma\n",
        [".gitignore"] = "*.log\nbuild/\n",
    };

    private ISourceControlFixture? _fixture;

    /// <summary>The implementation to hold to the contract, with a way to make repositories for it.</summary>
    protected abstract ISourceControlFixture CreateFixture();

    private ISourceControlFixture Fixture => _fixture ??= CreateFixture();

    public void Dispose()
    {
        _fixture?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>A repository made with <see cref="Files"/> (or others), opened at its top folder.</summary>
    private sealed record Repo(string Folder, IRepository R, string Base);

    private Repo Make(IReadOnlyDictionary<string, string>? files = null)
    {
        var folder = Fixture.MakeRepository(files ?? Files, Author);
        var repository = Fixture.SourceControl.Open(folder, Author);
        return new Repo(folder, repository, repository.Head());
    }

    private static void Fails(Action action) => Assert.Throws<SourceControlException>(action);

    /// <summary>A message of salon's with that line, which is written as <c>salon: [merge] line</c>.</summary>
    private static CommitMessage Said(string line, string? body = null) => new(CommitKind.Merge, line) { Body = body };

    private static void Write(string folder, string path, string content)
    {
        var file = Path.Combine(folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }

    private static string Read(string folder, string path) => File.ReadAllText(Path.Combine(folder, path));

    private static void Apply(string folder, IEnumerable<(string Path, string? Content)> edits)
    {
        foreach (var (path, content) in edits)
        {
            if (content is null)
            {
                File.Delete(Path.Combine(folder, path));
            }
            else
            {
                Write(folder, path, content);
            }
        }
    }

    private static List<string> Sorted(IEnumerable<string> paths) => [.. paths.Order(StringComparer.Ordinal)];

    private static void AssertSamePath(string expected, string actual) =>
        Assert.Equal(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(expected)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(actual)),
            OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    /// <summary>A new commit on top of <paramref name="parent"/>, made in a working copy of its own that is then removed. No branch moves.</summary>
    private string NewCommit(Repo repo, string parent, params (string Path, string? Content)[] edits)
    {
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("made"), parent);
        Apply(copy.Folder, edits);
        var id = repo.R.CommitAll(copy, Said("Edit files"));
        repo.R.RemoveWorkingCopy(copy.Folder);
        return Assert.IsType<string>(id);
    }

    /// <summary>A new commit on the checked-out branch, with the main checkout's files made to match it, so that it is clean.</summary>
    private string CommitInMain(Repo repo, params (string Path, string? Content)[] edits)
    {
        var before = repo.R.Head();
        var id = NewCommit(repo, before, edits);
        repo.R.AdvanceBranch(repo.R.CheckedOutBranch()!, id, before);
        Apply(repo.Folder, edits);
        Fixture.SettleCheckout(repo.Folder);
        return id;
    }

    // ---- Open, RootFolder, MainRootFolder

    [Fact]
    public void Open_gives_the_repository_a_folder_is_in_and_changes_nothing()
    {
        var repo = Make();

        var again = Fixture.SourceControl.Open(repo.Folder, Author);

        Assert.Equal(repo.Base, again.Head());
        Assert.False(again.HasUncommittedChanges());
        Assert.Equal(Files["a.txt"], Read(repo.Folder, "a.txt"));
    }

    [Fact]
    public void Open_throws_for_a_folder_that_does_not_exist()
    {
        Fails(() => Fixture.SourceControl.Open(Fixture.NewFolder("missing"), Author));
    }

    [Fact]
    public void Open_throws_for_a_folder_in_no_repository()
    {
        Make();
        var plain = Fixture.NewFolder("plain");
        Directory.CreateDirectory(plain);

        Fails(() => Fixture.SourceControl.Open(plain, Author));
    }

    [Fact]
    public void RootFolder_and_MainRootFolder_are_the_top_of_the_main_checkout_from_the_top_or_from_below()
    {
        var repo = Make();

        var below = Fixture.SourceControl.Open(Path.Combine(repo.Folder, "dir"), Author);

        AssertSamePath(repo.Folder, repo.R.RootFolder);
        AssertSamePath(repo.Folder, repo.R.MainRootFolder);
        AssertSamePath(repo.Folder, below.RootFolder);
        AssertSamePath(repo.Folder, below.MainRootFolder);
        Assert.True(Path.IsPathRooted(repo.R.RootFolder));
    }

    [Fact]
    public void Open_from_a_working_copy_gives_its_folder_as_RootFolder_and_the_main_checkout_as_MainRootFolder()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);

        var fromCopy = Fixture.SourceControl.Open(copy.Folder, Author);
        var fromBelow = Fixture.SourceControl.Open(Path.Combine(copy.Folder, "dir"), Author);

        AssertSamePath(copy.Folder, fromCopy.RootFolder);
        AssertSamePath(repo.Folder, fromCopy.MainRootFolder);
        AssertSamePath(copy.Folder, fromBelow.RootFolder);
        AssertSamePath(repo.Folder, fromBelow.MainRootFolder);
        Assert.Equal(repo.Base, fromCopy.Head());
    }

    // ---- Head, CheckedOutBranch, ids

    [Fact]
    public void Head_is_the_commit_of_the_checked_out_branch_and_the_same_text_each_time()
    {
        var repo = Make();

        Assert.False(string.IsNullOrWhiteSpace(repo.R.Head()));
        Assert.Equal(repo.R.Head(), repo.R.Head());
        Assert.Equal(repo.R.ResolveBranch(Fixture.FirstBranch), repo.R.Head());
    }

    [Fact]
    public void CheckedOutBranch_is_the_branch_the_repository_was_made_on()
    {
        var repo = Make();

        Assert.Equal(Fixture.FirstBranch, repo.R.CheckedOutBranch());
    }

    // The contract has a CheckedOutBranch of null "when a commit is checked out". The contract gives no way to check a
    // commit out, so no implementation can be put in that state through it and the suite cannot test it.

    [Fact]
    public void Commits_with_different_content_have_different_ids()
    {
        var repo = Make();

        var one = NewCommit(repo, repo.Base, ("a.txt", "one\n"));
        var two = NewCommit(repo, repo.Base, ("a.txt", "two\n"));

        Assert.Equal(3, new[] { repo.Base, one, two }.Distinct().Count());
    }

    // ---- Branches

    [Fact]
    public void ResolveBranch_gives_the_commit_and_throws_for_a_missing_branch()
    {
        var repo = Make();

        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));
        Fails(() => repo.R.ResolveBranch("no-such-branch"));
    }

    [Fact]
    public void BranchExists_is_true_for_a_branch_and_false_for_a_missing_one_without_throwing()
    {
        var repo = Make();

        Assert.True(repo.R.BranchExists(Fixture.FirstBranch));
        Assert.False(repo.R.BranchExists("no-such-branch"));
    }

    [Fact]
    public void CreateBranch_makes_a_branch_at_the_commit()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "next\n"));

        repo.R.CreateBranch("feature", next);

        Assert.True(repo.R.BranchExists("feature"));
        Assert.Equal(next, repo.R.ResolveBranch("feature"));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(Fixture.FirstBranch, repo.R.CheckedOutBranch());
    }

    [Fact]
    public void CreateBranch_throws_when_the_branch_exists_even_at_that_commit_and_changes_nothing()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "next\n"));
        repo.R.CreateBranch("feature", next);

        Fails(() => repo.R.CreateBranch("feature", repo.Base));
        Fails(() => repo.R.CreateBranch("feature", next));
        Fails(() => repo.R.CreateBranch(Fixture.FirstBranch, repo.Base));

        Assert.Equal(next, repo.R.ResolveBranch("feature"));
        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));
    }

    [Fact]
    public void CreateBranch_throws_when_the_commit_is_not_there_and_makes_no_branch()
    {
        var repo = Make();

        Fails(() => repo.R.CreateBranch("feature", "no-such-commit"));

        Assert.False(repo.R.BranchExists("feature"));
    }

    [Fact]
    public void AdvanceBranch_moves_a_branch_that_is_at_the_expected_commit()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "next\n"));
        repo.R.CreateBranch("feature", repo.Base);

        repo.R.AdvanceBranch("feature", next, repo.Base);

        Assert.Equal(next, repo.R.ResolveBranch("feature"));
        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));
    }

    [Fact]
    public void AdvanceBranch_throws_and_moves_nothing_when_the_branch_is_elsewhere_than_expected()
    {
        var repo = Make();
        var one = NewCommit(repo, repo.Base, ("a.txt", "one\n"));
        var two = NewCommit(repo, repo.Base, ("a.txt", "two\n"));
        repo.R.CreateBranch("feature", one);

        Fails(() => repo.R.AdvanceBranch("feature", two, repo.Base));

        Assert.Equal(one, repo.R.ResolveBranch("feature"));
    }

    [Fact]
    public void AdvanceBranch_throws_for_a_missing_branch_and_for_a_commit_that_is_not_there()
    {
        var repo = Make();
        repo.R.CreateBranch("feature", repo.Base);

        Fails(() => repo.R.AdvanceBranch("no-such-branch", repo.Base, repo.Base));
        Fails(() => repo.R.AdvanceBranch("feature", "no-such-commit", repo.Base));

        Assert.False(repo.R.BranchExists("no-such-branch"));
        Assert.Equal(repo.Base, repo.R.ResolveBranch("feature"));
    }

    [Fact]
    public void AdvanceBranch_does_not_move_it_a_second_time_from_the_old_expected_commit()
    {
        var repo = Make();
        var one = NewCommit(repo, repo.Base, ("a.txt", "one\n"));
        var two = NewCommit(repo, one, ("a.txt", "two\n"));
        repo.R.CreateBranch("feature", repo.Base);
        repo.R.AdvanceBranch("feature", one, repo.Base);

        Fails(() => repo.R.AdvanceBranch("feature", two, repo.Base));
        repo.R.AdvanceBranch("feature", two, one);

        Assert.Equal(two, repo.R.ResolveBranch("feature"));
    }

    [Fact]
    public void DeleteBranch_deletes_a_branch_at_the_expected_commit()
    {
        var repo = Make();
        repo.R.CreateBranch("feature", repo.Base);

        Assert.True(repo.R.DeleteBranch("feature", repo.Base));

        Assert.False(repo.R.BranchExists("feature"));
        Assert.True(repo.R.BranchExists(Fixture.FirstBranch));
    }

    [Fact]
    public void DeleteBranch_is_false_and_changes_nothing_for_a_missing_branch()
    {
        var repo = Make();

        Assert.False(repo.R.DeleteBranch("no-such-branch", repo.Base));

        Assert.True(repo.R.BranchExists(Fixture.FirstBranch));
    }

    [Fact]
    public void DeleteBranch_is_false_and_leaves_the_branch_when_it_is_elsewhere_than_expected()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "next\n"));
        repo.R.CreateBranch("feature", next);

        Assert.False(repo.R.DeleteBranch("feature", repo.Base));

        Assert.Equal(next, repo.R.ResolveBranch("feature"));
    }

    // DeleteBranch of the checked-out branch: "Not for the checked-out branch". The contract does not say whether it
    // throws or is false, so the suite asserts neither.

    // ---- Tags

    [Fact]
    public void Tag_gives_the_name_and_the_tag_names_the_commit()
    {
        var repo = Make();

        var name = repo.R.Tag("release", repo.Base);

        Assert.Equal("release", name);
        Assert.Equal(repo.Base, repo.R.ResolveCommit("release"));
    }

    [Fact]
    public void Tag_never_moves_a_tag_and_numbers_the_name_from_two()
    {
        var repo = Make();
        var one = NewCommit(repo, repo.Base, ("a.txt", "one\n"));
        var two = NewCommit(repo, repo.Base, ("a.txt", "two\n"));

        Assert.Equal("release", repo.R.Tag("release", repo.Base));
        Assert.Equal("release-2", repo.R.Tag("release", one));
        Assert.Equal("release-3", repo.R.Tag("release", two));

        Assert.Equal(repo.Base, repo.R.ResolveCommit("release"));
        Assert.Equal(one, repo.R.ResolveCommit("release-2"));
        Assert.Equal(two, repo.R.ResolveCommit("release-3"));
    }

    [Fact]
    public void Tag_of_the_same_commit_again_gives_the_same_name_and_changes_nothing()
    {
        var repo = Make();
        var one = NewCommit(repo, repo.Base, ("a.txt", "one\n"));
        repo.R.Tag("release", repo.Base);
        repo.R.Tag("release", one);

        Assert.Equal("release", repo.R.Tag("release", repo.Base));
        Assert.Equal("release-2", repo.R.Tag("release", one));

        Assert.Equal(repo.Base, repo.R.ResolveCommit("release"));
        Assert.Equal(one, repo.R.ResolveCommit("release-2"));
        Assert.Null(repo.R.ResolveCommit("release-3"));
    }

    [Fact]
    public void Tag_throws_when_the_commit_is_not_there_and_makes_no_tag()
    {
        var repo = Make();

        Fails(() => repo.R.Tag("release", "no-such-commit"));

        Assert.Null(repo.R.ResolveCommit("release"));
    }

    // ---- Describe, ResolveCommit, IsAncestor

    [Fact]
    public void Describe_gives_no_parents_for_the_first_commit_with_its_author_and_subject()
    {
        var repo = Make();

        var info = repo.R.Describe(repo.Base);

        Assert.Empty(info.Parents);
        Assert.Equal(Author, info.Author);
        Assert.False(string.IsNullOrWhiteSpace(info.Subject));
    }

    [Fact]
    public void Describe_gives_the_parents_the_author_and_the_first_line_of_the_message()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "changed\n");
        var next = repo.R.CommitAll(copy, Said("The subject", "The body of the message."))!;

        var info = repo.R.Describe(next);

        Assert.Equal([repo.Base], info.Parents);
        Assert.Equal(Author, info.Author);
        Assert.Equal("salon: [merge] The subject", info.Subject);
    }

    [Fact]
    public void Every_member_that_commits_writes_the_whole_message_with_salons_mark()
    {
        var repo = Make();
        var message = new CommitMessage(CommitKind.Implement, "Add budget")
        {
            Task = Addresses.Parse("SAL-TK-136"),
            Steps = [Addresses.ParseStep("SAL-PL-9e")!.Value],
            Attempt = 1,
            Body = "# Not a comment.\n\n  Indented.",
        };
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "one\n");
        var all = repo.R.CommitAll(copy, message)!;
        Write(copy.Folder, "b.txt", "two\n");
        var file = repo.R.CommitFile(copy, "b.txt", message);
        var ours = NewCommit(repo, repo.Base, ("dir/c.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("dir/c.txt", "theirs\n"));
        var merged = repo.R.MergeCommits(all, ours, message)!;
        var marked = repo.R.MergeMarked(ours, theirs, message)!;
        var side = NewCommit(repo, repo.Base, ("side.txt", "side\n"));
        CommitInMain(repo, ("main.txt", "main\n"));
        Assert.Null(repo.R.Merge(side, message));

        foreach (var commit in new[] { all, file, merged, marked, repo.R.Head() })
        {
            Assert.True(repo.R.Carries(commit, message));
            Assert.False(repo.R.Carries(commit, message with { Body = null }));
            Assert.False(repo.R.Carries(commit, message with { Line = "Add another" }));
            Assert.Equal("salon: [SAL-TK-136 SAL-PL-9e implement·1] Add budget", repo.R.Describe(commit).Subject);
            Assert.True(repo.R.Describe(commit).BySalon);
        }
    }

    [Fact]
    public void A_message_that_does_not_hold_together_makes_nothing()
    {
        var repo = Make();
        var refused = Said("two\nlines");
        var ours = NewCommit(repo, repo.Base, ("a.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"));
        var side = NewCommit(repo, repo.Base, ("side.txt", "side\n"));
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "changed\n");

        Assert.Throws<CommitMessageException>(() => repo.R.CommitAll(copy, refused));
        Assert.Throws<CommitMessageException>(() => repo.R.CommitFile(copy, "a.txt", refused));
        Assert.Throws<CommitMessageException>(() => repo.R.Merge(side, refused));
        Assert.Throws<CommitMessageException>(() => repo.R.MergeCommits(side, ours, refused));
        Assert.Throws<CommitMessageException>(() => repo.R.MergeMarked(ours, theirs, refused));

        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(["a.txt"], repo.R.ChangedPaths(copy));
        Assert.Null(repo.R.UnderWay());
    }

    // ---- CommitStaged

    private static readonly Signature Person = new("Pat Person", "pat@example.test");

    private static CommitMessage ByHand(string line) => new(CommitKind.Docs, line);

    private Repo MakeForPerson()
    {
        var repo = Make();
        Fixture.ConfigurePerson(repo.Folder, Person);
        return repo;
    }

    [Fact]
    public void CommitStaged_commits_what_is_staged_as_the_person_with_no_mark_of_salons()
    {
        var repo = MakeForPerson();
        Write(repo.Folder, "a.txt", "staged\n");
        Write(repo.Folder, "b.txt", "not staged\n");
        Write(repo.Folder, "new.txt", "untracked\n");
        Fixture.Stage(repo.Folder, "a.txt");

        var made = repo.R.CommitStaged(ByHand("Say how"))!;

        var info = repo.R.Describe(made);
        Assert.Equal(made, repo.R.Head());
        Assert.Equal([repo.Base], info.Parents);
        Assert.Equal(Person, info.Author);
        Assert.False(info.BySalon);
        Assert.EndsWith("Say how", info.Subject);
        Assert.DoesNotContain("salon:", info.Subject);
        Assert.Equal(["a.txt"], repo.R.PathsChanged(repo.Base, made));
        Assert.Equal("staged\n", repo.R.ReadFileAt(made, "a.txt"));
        Assert.Equal(["b.txt", "new.txt"], repo.R.UncommittedPaths());
    }

    [Fact]
    public void CommitStaged_commits_a_staged_deletion()
    {
        var repo = MakeForPerson();
        File.Delete(Path.Combine(repo.Folder, "a.txt"));
        Fixture.Stage(repo.Folder, "a.txt");

        var made = repo.R.CommitStaged(ByHand("Drop a file"))!;

        Assert.False(repo.R.FileExistsAt(made, "a.txt"));
        Assert.False(repo.R.HasUncommittedChanges());
    }

    [Fact]
    public void CommitStaged_makes_nothing_where_nothing_is_staged()
    {
        var repo = MakeForPerson();
        Write(repo.Folder, "a.txt", "not staged\n");

        Assert.Null(repo.R.CommitStaged(ByHand("Say how")));

        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(["a.txt"], repo.R.UncommittedPaths());
    }

    [Fact]
    public void CommitStaged_concludes_a_merge_with_both_parents()
    {
        var repo = MakeForPerson();
        var side = NewCommit(repo, repo.Base, ("side.txt", "side\n"));
        var ours = CommitInMain(repo, ("a.txt", "ours\n"));
        Fixture.BeginMerge(repo.Folder, side);

        var made = repo.R.CommitStaged(new CommitMessage(CommitKind.Merge, "Take in the side"))!;

        Assert.Equal([ours, side], repo.R.Describe(made).Parents);
        Assert.Equal("side\n", repo.R.ReadFileAt(made, "side.txt"));
        Assert.Null(repo.R.UnderWay());
        Assert.False(repo.R.HasUncommittedChanges());
    }

    [Fact]
    public void CommitStaged_concludes_a_merge_that_stages_nothing_beyond_what_is_committed()
    {
        var repo = MakeForPerson();
        var side = Fixture.CommitByHand(repo.Folder, repo.Base, "Side", Person);
        var ours = CommitInMain(repo, ("a.txt", "ours\n"));
        Fixture.BeginMerge(repo.Folder, side);

        var made = repo.R.CommitStaged(new CommitMessage(CommitKind.Merge, "Take in the side"))!;

        Assert.Equal([ours, side], repo.R.Describe(made).Parents);
        Assert.Empty(repo.R.PathsChanged(ours, made));
        Assert.Null(repo.R.UnderWay());
    }

    [Fact]
    public void CommitStaged_refuses_paths_left_unmerged_until_they_are_staged()
    {
        var repo = MakeForPerson();
        var side = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"));
        var ours = CommitInMain(repo, ("a.txt", "ours\n"));
        Fixture.BeginMerge(repo.Folder, side);
        var message = new CommitMessage(CommitKind.Merge, "Take in the side");

        Fails(() => repo.R.CommitStaged(message));
        Assert.Equal(ours, repo.R.Head());
        Write(repo.Folder, "a.txt", "both\n");
        Fixture.Stage(repo.Folder, "a.txt");
        var made = repo.R.CommitStaged(message)!;

        Assert.Equal([ours, side], repo.R.Describe(made).Parents);
        Assert.Equal("both\n", repo.R.ReadFileAt(made, "a.txt"));
    }

    [Fact]
    public void CommitStaged_commits_in_the_checkout_that_was_opened()
    {
        var repo = MakeForPerson();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        var opened = Fixture.SourceControl.Open(copy.Folder, Author);
        var side = NewCommit(repo, repo.Base, ("side.txt", "side\n"));
        Write(copy.Folder, "a.txt", "in the copy\n");
        Fixture.Stage(copy.Folder, "a.txt");
        var first = opened.CommitStaged(ByHand("Say how"))!;
        Fixture.BeginMerge(copy.Folder, side);

        var merged = opened.CommitStaged(new CommitMessage(CommitKind.Merge, "Take in the side"))!;

        Assert.Equal([repo.Base], repo.R.Describe(first).Parents);
        Assert.Equal([first, side], repo.R.Describe(merged).Parents);
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Empty(opened.ChangedPaths(copy));
    }

    [Theory]
    [InlineData(CommitKind.Implement, "Say how")]
    [InlineData(CommitKind.Docs, "two\nlines")]
    public void CommitStaged_makes_nothing_of_a_message_not_to_be_made_by_hand(CommitKind kind, string line)
    {
        var repo = MakeForPerson();
        Write(repo.Folder, "a.txt", "staged\n");
        Fixture.Stage(repo.Folder, "a.txt");

        Assert.Throws<CommitMessageException>(() => repo.R.CommitStaged(new CommitMessage(kind, line)));

        Assert.Equal(repo.Base, repo.R.Head());
    }

    [Theory]
    [InlineData("salon: [merge] work", true)]
    [InlineData("salon: tick SAL-PL-1a", true)]
    [InlineData("tick SAL-PL-1a", false)]
    public void A_commit_of_salons_is_known_by_its_author_and_how_its_subject_begins(string subject, bool begins)
    {
        var repo = Make();
        var made = Fixture.CommitByHand(repo.Folder, repo.Base, subject, Author);
        var other = Fixture.CommitByHand(repo.Folder, repo.Base, subject, new Signature("Bo Other", "bo@example.test"));

        Assert.Equal(begins, repo.R.Describe(made).BySalon);
        Assert.False(repo.R.Describe(other).BySalon);
    }

    [Fact]
    public void Describe_throws_when_the_commit_is_not_there()
    {
        var repo = Make();

        Fails(() => repo.R.Describe("no-such-commit"));
    }

    [Fact]
    public void ResolveCommit_turns_an_id_the_start_of_one_a_branch_and_a_tag_into_the_commit()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "next\n"));
        repo.R.CreateBranch("feature", next);
        repo.R.Tag("release", repo.Base);

        Assert.Equal(next, repo.R.ResolveCommit(next));
        Assert.Equal(next, repo.R.ResolveCommit(next[..8]));
        Assert.Equal(next, repo.R.ResolveCommit("feature"));
        Assert.Equal(repo.Base, repo.R.ResolveCommit("release"));
        Assert.Equal(repo.Base, repo.R.ResolveCommit(Fixture.FirstBranch));
    }

    [Fact]
    public void ResolveCommit_is_null_for_what_names_no_commit_and_does_not_throw()
    {
        var repo = Make();

        Assert.Null(repo.R.ResolveCommit("no-such-name-anywhere"));
        Assert.Null(repo.R.ResolveCommit("0123456789abcdef"));
    }

    [Fact]
    public void IsAncestor_is_true_for_the_commit_itself_and_for_what_lies_behind_it_only()
    {
        var repo = Make();
        var one = NewCommit(repo, repo.Base, ("a.txt", "one\n"));
        var two = NewCommit(repo, one, ("a.txt", "two\n"));
        var side = NewCommit(repo, repo.Base, ("a.txt", "side\n"));

        Assert.True(repo.R.IsAncestor(two, two));
        Assert.True(repo.R.IsAncestor(repo.Base, two));
        Assert.True(repo.R.IsAncestor(one, two));
        Assert.False(repo.R.IsAncestor(two, one));
        Assert.False(repo.R.IsAncestor(side, two));
        Assert.False(repo.R.IsAncestor(two, side));
    }

    [Fact]
    public void IsAncestor_is_false_and_does_not_throw_when_a_commit_is_not_there()
    {
        var repo = Make();

        Assert.False(repo.R.IsAncestor("no-such-commit", repo.Base));
        Assert.False(repo.R.IsAncestor(repo.Base, "no-such-commit"));
        Assert.False(repo.R.IsAncestor("no-such-commit", "no-such-commit"));
    }

    // ---- Reading files

    [Fact]
    public void FileExistsAt_is_true_for_a_file_and_for_a_folder_and_false_for_a_missing_path_or_commit()
    {
        var repo = Make();

        Assert.True(repo.R.FileExistsAt(repo.Base, "a.txt"));
        Assert.True(repo.R.FileExistsAt(repo.Base, "dir/c.txt"));
        Assert.True(repo.R.FileExistsAt(repo.Base, "dir"));
        Assert.False(repo.R.FileExistsAt(repo.Base, "missing.txt"));
        Assert.False(repo.R.FileExistsAt(repo.Base, "dir/missing.txt"));
        Assert.False(repo.R.FileExistsAt("no-such-commit", "a.txt"));
    }

    [Fact]
    public void FileExistsAt_is_about_the_commit_and_not_the_folder()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("b.txt", null), ("new.txt", "new\n"));

        Assert.True(repo.R.FileExistsAt(repo.Base, "b.txt"));
        Assert.False(repo.R.FileExistsAt(next, "b.txt"));
        Assert.False(repo.R.FileExistsAt(repo.Base, "new.txt"));
        Assert.True(repo.R.FileExistsAt(next, "new.txt"));
    }

    [Fact]
    public void ReadFileAt_gives_the_text_as_committed()
    {
        var repo = Make();
        Write(repo.Folder, "a.txt", "changed in the folder\n");

        Assert.Equal("alpha\n", repo.R.ReadFileAt(repo.Base, "a.txt"));
        Assert.Equal("gamma\n", repo.R.ReadFileAt(repo.Base, "dir/c.txt"));
    }

    // A link in a file tree: the contract gives null for it, and a file tree of the simulation holds none (it keeps
    // regular files only), so that promise is held beside the git implementation, which can commit a link, and is not
    // tested here. This test holds the folder and the missing path, which every implementation has.
    [Fact]
    public void ReadFileAt_gives_null_for_a_folder_and_for_a_missing_path()
    {
        var repo = Make();

        Assert.Null(repo.R.ReadFileAt(repo.Base, "dir"));
        Assert.Null(repo.R.ReadFileAt(repo.Base, "missing.txt"));
        Assert.Null(repo.R.ReadFileAt(repo.Base, "dir/missing.txt"));
    }

    [Fact]
    public void ReadFileAt_gives_null_when_the_commit_is_not_there()
    {
        var repo = Make();

        Assert.Null(repo.R.ReadFileAt("no-such-commit", "a.txt"));
    }

    // ---- Export

    [Fact]
    public void Export_writes_the_files_of_the_commit_into_a_folder_it_makes()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "next\n"), ("deep/er/new.txt", "deep\n"));
        var folder = Path.Combine(Fixture.NewFolder("above"), "out");

        repo.R.Export(next, folder);

        Assert.Equal("next\n", Read(folder, "a.txt"));
        Assert.Equal("beta\n", Read(folder, "b.txt"));
        Assert.Equal("gamma\n", Read(folder, "dir/c.txt"));
        Assert.Equal("deep\n", Read(folder, "deep/er/new.txt"));
    }

    [Fact]
    public void Export_registers_nothing_and_leaves_the_main_checkout_alone()
    {
        var repo = Make();
        var folder = Fixture.NewFolder("out");

        repo.R.Export(repo.Base, folder);

        Fails(() => Fixture.SourceControl.Open(folder, Author));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(Fixture.FirstBranch, repo.R.CheckedOutBranch());
        Assert.False(repo.R.HasUncommittedChanges());
        Assert.Null(repo.R.UnderWay());
        var elsewhere = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Assert.Empty(repo.R.ChangedPaths(elsewhere));
    }

    [Fact]
    public void Export_throws_when_the_commit_is_not_there()
    {
        var repo = Make();
        var folder = Fixture.NewFolder("out");

        Fails(() => repo.R.Export("no-such-commit", folder));
    }

    // ---- Diffs. The text is each implementation's own; the suite holds what any diff has to say.

    [Fact]
    public void ReadDiff_names_the_changed_file_and_what_was_taken_out_and_put_in()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "omega\n"), ("added.txt", "fresh\n"), ("b.txt", null));

        var diff = repo.R.ReadDiff(repo.Base, next);

        Assert.NotNull(diff);
        Assert.Contains("a.txt", diff);
        Assert.Contains("alpha", diff);
        Assert.Contains("omega", diff);
        Assert.Contains("added.txt", diff);
        Assert.Contains("fresh", diff);
        Assert.Contains("b.txt", diff);
        Assert.Contains("beta", diff);
        Assert.DoesNotContain("dir/c.txt", diff);
    }

    [Fact]
    public void ReadDiff_is_empty_between_a_commit_and_itself()
    {
        var repo = Make();

        Assert.Equal("", repo.R.ReadDiff(repo.Base, repo.Base));
    }

    [Fact]
    public void ReadDiff_is_null_and_does_not_throw_when_a_commit_is_not_there()
    {
        var repo = Make();

        Assert.Null(repo.R.ReadDiff("no-such-commit", repo.Base));
        Assert.Null(repo.R.ReadDiff(repo.Base, "no-such-commit"));
    }

    [Fact]
    public void WriteDiff_writes_what_ReadDiff_gives_and_replaces_a_file_that_is_there()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "omega\n"));
        var file = Path.Combine(Fixture.NewFolder("diffs"), "x.diff");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "old content that is longer than the diff will ever be, to see it replaced ".PadRight(4000, '.'));

        repo.R.WriteDiff(repo.Base, next, file);

        Assert.Equal(repo.R.ReadDiff(repo.Base, next), File.ReadAllText(file));
        Assert.Contains("omega", File.ReadAllText(file));
    }

    [Fact]
    public void WriteDiff_throws_when_a_commit_is_not_there()
    {
        var repo = Make();
        var file = Path.Combine(Fixture.NewFolder("diffs"), "x.diff");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        Fails(() => repo.R.WriteDiff("no-such-commit", repo.Base, file));
        Fails(() => repo.R.WriteDiff(repo.Base, "no-such-commit", file));
    }

    [Fact]
    public void WriteDiff_throws_when_the_file_cannot_be_written()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "omega\n"));
        var blocker = Fixture.NewFolder("blocker");
        Directory.CreateDirectory(Path.GetDirectoryName(blocker)!);
        File.WriteAllText(blocker, "a file where a folder would have to be");

        Fails(() => repo.R.WriteDiff(repo.Base, next, Path.Combine(blocker, "x.diff")));
    }

    // ---- PathsChanged

    [Fact]
    public void PathsChanged_lists_what_was_changed_added_and_removed_in_ordinal_order()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("dir/c.txt", "delta\n"), ("added.txt", "fresh\n"), ("b.txt", null));
        var after = NewCommit(repo, next, ("a.txt", "omega\n"));

        Assert.Equal(["added.txt", "b.txt", "dir/c.txt"], repo.R.PathsChanged(repo.Base, next));
        Assert.Equal(["a.txt", "added.txt", "b.txt", "dir/c.txt"], repo.R.PathsChanged(repo.Base, after));
        Assert.Empty(repo.R.PathsChanged(next, next));
    }

    [Fact]
    public void PathsChanged_gives_both_paths_of_a_rename()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", null), ("dir/renamed.txt", Files["a.txt"]));

        Assert.Equal(["a.txt", "dir/renamed.txt"], repo.R.PathsChanged(repo.Base, next));
    }

    [Fact]
    public void PathsChanged_counts_only_how_the_two_commits_differ()
    {
        var repo = Make();
        var changed = NewCommit(repo, repo.Base, ("a.txt", "omega\n"));
        var back = NewCommit(repo, changed, ("a.txt", Files["a.txt"]), ("b.txt", "other\n"));

        Assert.Equal(["b.txt"], repo.R.PathsChanged(repo.Base, back));
    }

    [Fact]
    public void PathsChanged_throws_when_a_commit_is_not_there()
    {
        var repo = Make();

        Fails(() => repo.R.PathsChanged("no-such-commit", repo.Base));
        Fails(() => repo.R.PathsChanged(repo.Base, "no-such-commit"));
    }

    // ---- UserName

    [Fact]
    public void UserName_is_the_name_configured_and_never_null()
    {
        var repo = Make();
        Assert.NotNull(repo.R.UserName());

        Fixture.ConfigureUserName(repo.Folder, "Pat Person");

        Assert.Equal("Pat Person", Fixture.SourceControl.Open(repo.Folder, Author).UserName());
    }

    // ---- Uncommitted changes, what is under way

    [Fact]
    public void HasUncommittedChanges_is_false_for_a_clean_checkout()
    {
        var repo = Make();

        Assert.False(repo.R.HasUncommittedChanges());
    }

    [Theory]
    [InlineData("changed")]
    [InlineData("deleted")]
    [InlineData("new")]
    [InlineData("new in a folder")]
    public void HasUncommittedChanges_is_true_for_a_file_changed_deleted_or_new(string what)
    {
        var repo = Make();

        switch (what)
        {
            case "changed":
                Write(repo.Folder, "a.txt", "different\n");
                break;
            case "deleted":
                File.Delete(Path.Combine(repo.Folder, "b.txt"));
                break;
            case "new":
                Write(repo.Folder, "new.txt", "new\n");
                break;
            default:
                Write(repo.Folder, "fresh/new.txt", "new\n");
                break;
        }

        Assert.True(repo.R.HasUncommittedChanges());
    }

    [Fact]
    public void HasUncommittedChanges_does_not_count_ignored_files()
    {
        var repo = Make();

        Write(repo.Folder, "debug.log", "noise\n");
        Write(repo.Folder, "build/out.bin", "noise\n");

        Assert.False(repo.R.HasUncommittedChanges());
    }

    [Fact]
    public void HasUncommittedChanges_is_false_again_when_a_changed_file_is_put_back()
    {
        var repo = Make();
        Write(repo.Folder, "a.txt", "different\n");
        Write(repo.Folder, "a.txt", Files["a.txt"]);

        Assert.False(repo.R.HasUncommittedChanges());
    }

    [Fact]
    public void UncommittedPaths_is_empty_for_a_clean_checkout()
    {
        var repo = Make();

        Assert.Empty(repo.R.UncommittedPaths());
    }

    [Fact]
    public void UncommittedPaths_lists_a_changed_file()
    {
        var repo = Make();
        Write(repo.Folder, "a.txt", "different\n");

        Assert.Equal(["a.txt"], repo.R.UncommittedPaths());
    }

    [Fact]
    public void UncommittedPaths_lists_a_deleted_file()
    {
        var repo = Make();
        File.Delete(Path.Combine(repo.Folder, "dir/c.txt"));

        Assert.Equal(["dir/c.txt"], repo.R.UncommittedPaths());
    }

    [Fact]
    public void UncommittedPaths_lists_the_file_in_a_new_folder_and_not_the_folder()
    {
        var repo = Make();
        Write(repo.Folder, "fresh/deeper/new.txt", "new\n");
        Write(repo.Folder, "fresh/other.txt", "other\n");

        Assert.Equal(["fresh/deeper/new.txt", "fresh/other.txt"], repo.R.UncommittedPaths());
    }

    [Fact]
    public void UncommittedPaths_lists_a_rename_as_its_two_paths()
    {
        var repo = Make();
        File.Move(Path.Combine(repo.Folder, "b.txt"), Path.Combine(repo.Folder, "renamed.txt"));

        Assert.Equal(["b.txt", "renamed.txt"], repo.R.UncommittedPaths());
    }

    [Fact]
    public void UncommittedPaths_leaves_out_ignored_files()
    {
        var repo = Make();
        Write(repo.Folder, "debug.log", "noise\n");
        Write(repo.Folder, "build/out.bin", "noise\n");

        Assert.Empty(repo.R.UncommittedPaths());
    }

    [Fact]
    public void UncommittedPaths_is_sorted_ordinally()
    {
        var repo = Make();
        Write(repo.Folder, "b.txt", "different\n");
        Write(repo.Folder, "Zed.txt", "new\n");
        Write(repo.Folder, "a.txt", "different\n");
        Write(repo.Folder, "dir/c.txt", "different\n");
        Write(repo.Folder, "_under.txt", "new\n");

        var paths = repo.R.UncommittedPaths();

        Assert.Equal(Sorted(paths), paths);
        Assert.Equal(["Zed.txt", "_under.txt", "a.txt", "b.txt", "dir/c.txt"], paths);
    }

    [Fact]
    public void UncommittedPaths_agrees_with_HasUncommittedChanges()
    {
        var repo = Make();
        Assert.Equal(repo.R.HasUncommittedChanges(), repo.R.UncommittedPaths().Count > 0);

        Write(repo.Folder, "fresh/new.txt", "new\n");
        Assert.True(repo.R.HasUncommittedChanges());
        Assert.NotEmpty(repo.R.UncommittedPaths());

        File.Delete(Path.Combine(repo.Folder, "fresh/new.txt"));
        Assert.Equal(repo.R.HasUncommittedChanges(), repo.R.UncommittedPaths().Count > 0);
    }

    [Fact]
    public void UncommittedPaths_is_empty_again_after_a_commit()
    {
        var repo = Make();
        CommitInMain(repo, ("a.txt", "committed\n"), ("fresh/new.txt", "new\n"));

        Assert.Empty(repo.R.UncommittedPaths());
        Assert.False(repo.R.HasUncommittedChanges());
    }

    [Fact]
    public void UnderWay_is_null_in_a_checkout_that_is_in_the_middle_of_nothing()
    {
        var repo = Make();

        Assert.Null(repo.R.UnderWay());
    }

    [Fact]
    public void UnderWay_says_in_words_what_the_checkout_is_in_the_middle_of()
    {
        var repo = Make();

        Fixture.LeaveUnderWay(repo.Folder);

        Assert.False(string.IsNullOrWhiteSpace(repo.R.UnderWay()));
        Assert.False(string.IsNullOrWhiteSpace(Fixture.SourceControl.Open(repo.Folder, Author).UnderWay()));
    }

    // ---- Merge and Conflicts

    [Fact]
    public void Merge_moves_a_branch_that_is_behind_forward_and_updates_the_checkout()
    {
        var repo = Make();
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"), ("new.txt", "new\n"), ("b.txt", null));

        var result = repo.R.Merge(theirs, Said("Merge it"));

        Assert.Null(result);
        Assert.Equal(theirs, repo.R.Head());
        Assert.Equal(theirs, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal(Fixture.FirstBranch, repo.R.CheckedOutBranch());
        Assert.Equal("theirs\n", Read(repo.Folder, "a.txt"));
        Assert.Equal("new\n", Read(repo.Folder, "new.txt"));
        Assert.False(File.Exists(Path.Combine(repo.Folder, "b.txt")));
        Assert.Equal("gamma\n", Read(repo.Folder, "dir/c.txt"));
        Assert.False(repo.R.HasUncommittedChanges());
        Assert.Null(repo.R.UnderWay());
    }

    [Fact]
    public void Merge_is_null_and_changes_nothing_when_the_commit_is_what_is_checked_out()
    {
        var repo = Make();

        Assert.Null(repo.R.Merge(repo.Base, Said("Merge it")));

        Assert.Equal(repo.Base, repo.R.Head());
        Assert.False(repo.R.HasUncommittedChanges());
    }

    [Fact]
    public void Merge_is_null_and_changes_nothing_when_the_commit_is_already_in_what_is_checked_out()
    {
        var repo = Make();
        var ours = CommitInMain(repo, ("a.txt", "ours\n"));
        var behind = repo.R.Describe(ours).Parents[0];

        Assert.Null(repo.R.Merge(behind, Said("Merge it")));

        Assert.Equal(ours, repo.R.Head());
        Assert.Equal(ours, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal("ours\n", Read(repo.Folder, "a.txt"));
        Assert.False(repo.R.HasUncommittedChanges());
    }

    [Fact]
    public void Merge_makes_a_merge_commit_by_the_author_with_the_message_when_each_side_changed_other_files()
    {
        var repo = Make();
        var ours = CommitInMain(repo, ("a.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("b.txt", "theirs\n"), ("dir/new.txt", "new\n"));

        var result = repo.R.Merge(theirs, Said("Merge the feature", "With a body."));

        Assert.Null(result);
        var head = repo.R.Head();
        Assert.NotEqual(ours, head);
        Assert.NotEqual(theirs, head);
        var info = repo.R.Describe(head);
        Assert.Equal([ours, theirs], info.Parents);
        Assert.Equal(Author, info.Author);
        Assert.Equal("salon: [merge] Merge the feature", info.Subject);
        Assert.Equal(head, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal("ours\n", Read(repo.Folder, "a.txt"));
        Assert.Equal("theirs\n", Read(repo.Folder, "b.txt"));
        Assert.Equal("new\n", Read(repo.Folder, "dir/new.txt"));
        Assert.Equal("ours\n", repo.R.ReadFileAt(head, "a.txt"));
        Assert.Equal("theirs\n", repo.R.ReadFileAt(head, "b.txt"));
        Assert.True(repo.R.IsAncestor(ours, head));
        Assert.True(repo.R.IsAncestor(theirs, head));
        Assert.False(repo.R.HasUncommittedChanges());
    }

    [Fact]
    public void Merge_takes_a_change_made_on_both_sides_to_the_same_content_without_conflict()
    {
        var repo = Make();
        CommitInMain(repo, ("a.txt", "same\n"));
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "same\n"), ("b.txt", "other\n"));

        Assert.Null(repo.R.Merge(theirs, Said("Merge it")));

        Assert.Equal("same\n", Read(repo.Folder, "a.txt"));
        Assert.Equal("other\n", Read(repo.Folder, "b.txt"));
    }

    [Fact]
    public void Merge_returns_a_reason_and_leaves_the_branch_and_the_checkout_as_they_were_on_a_conflict()
    {
        var repo = Make();
        var ours = CommitInMain(repo, ("a.txt", "ours\n"), ("dir/c.txt", "ours too\n"));
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"), ("b.txt", "theirs too\n"), ("dir/c.txt", "theirs too\n"));

        var result = repo.R.Merge(theirs, Said("Merge it"));

        Assert.False(string.IsNullOrWhiteSpace(result));
        Assert.Equal(ours, repo.R.Head());
        Assert.Equal(ours, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal(Fixture.FirstBranch, repo.R.CheckedOutBranch());
        Assert.Equal("ours\n", Read(repo.Folder, "a.txt"));
        Assert.Equal("beta\n", Read(repo.Folder, "b.txt"));
        Assert.Equal("ours too\n", Read(repo.Folder, "dir/c.txt"));
        Assert.False(repo.R.HasUncommittedChanges());
        Assert.Null(repo.R.UnderWay());
    }

    [Fact]
    public void Merge_returns_a_reason_when_a_file_deleted_on_one_side_was_changed_on_the_other()
    {
        var repo = Make();
        var ours = CommitInMain(repo, ("b.txt", null));
        var theirs = NewCommit(repo, repo.Base, ("b.txt", "changed\n"));

        var result = repo.R.Merge(theirs, Said("Merge it"));

        Assert.False(string.IsNullOrWhiteSpace(result));
        Assert.Equal(ours, repo.R.Head());
        Assert.False(File.Exists(Path.Combine(repo.Folder, "b.txt")));
    }

    [Fact]
    public void Merge_returns_a_reason_and_does_not_throw_for_a_commit_that_is_not_there()
    {
        var repo = Make();

        var result = repo.R.Merge("no-such-commit", Said("Merge it"));

        Assert.False(string.IsNullOrWhiteSpace(result));
        Assert.Equal(repo.Base, repo.R.Head());
    }

    [Fact]
    public void Merge_is_refused_and_leaves_everything_alone_while_the_checkout_is_in_the_middle_of_something()
    {
        var repo = Make();
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"));
        Fixture.LeaveUnderWay(repo.Folder);
        var under = repo.R.UnderWay();

        var result = repo.R.Merge(theirs, Said("Merge it"));

        Assert.False(string.IsNullOrWhiteSpace(result));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal("alpha\n", Read(repo.Folder, "a.txt"));
        Assert.Equal(under, repo.R.UnderWay());
    }

    [Fact]
    public void Merge_is_refused_rather_than_overwrite_a_local_change_in_a_file_it_would_change()
    {
        var repo = Make();
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"));
        Write(repo.Folder, "a.txt", "local\n");

        var result = repo.R.Merge(theirs, Said("Merge it"));

        Assert.False(string.IsNullOrWhiteSpace(result));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal("local\n", Read(repo.Folder, "a.txt"));
    }

    [Fact]
    public void Merge_forward_keeps_a_local_change_in_a_file_it_does_not_touch()
    {
        var repo = Make();
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"));
        Write(repo.Folder, "b.txt", "local\n");
        Write(repo.Folder, "untracked.txt", "local\n");

        Assert.Null(repo.R.Merge(theirs, Said("Merge it")));

        Assert.Equal(theirs, repo.R.Head());
        Assert.Equal("theirs\n", Read(repo.Folder, "a.txt"));
        Assert.Equal("local\n", Read(repo.Folder, "b.txt"));
        Assert.Equal("local\n", Read(repo.Folder, "untracked.txt"));
        Assert.True(repo.R.HasUncommittedChanges());
    }

    [Fact]
    public void MergeCommits_makes_a_commit_of_both_with_the_two_as_parents_and_moves_nothing()
    {
        var repo = Make();
        var ours = NewCommit(repo, repo.Base, ("a.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("only.txt", "theirs\n"));
        var branch = repo.R.CheckedOutBranch()!;

        var merged = repo.R.MergeCommits(ours, theirs, Said("Merge the two"));

        Assert.NotNull(merged);
        var made = repo.R.Describe(merged);
        Assert.Equal([ours, theirs], made.Parents);
        Assert.Equal("salon: [merge] Merge the two", made.Subject);
        Assert.Equal(Author, made.Author);
        Assert.Equal("ours\n", repo.R.ReadFileAt(merged, "a.txt"));
        Assert.Equal("theirs\n", repo.R.ReadFileAt(merged, "only.txt"));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(repo.Base, repo.R.ResolveBranch(branch));
        Assert.False(repo.R.HasUncommittedChanges());
        Assert.Null(repo.R.UnderWay());
    }

    [Fact]
    public void MergeCommits_makes_nothing_when_the_two_would_conflict()
    {
        var repo = Make();
        var ours = NewCommit(repo, repo.Base, ("a.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"));

        Assert.Null(repo.R.MergeCommits(ours, theirs, Said("Merge the two")));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.False(repo.R.HasUncommittedChanges());
    }

    [Fact]
    public void MergeCommits_gives_the_one_ahead_when_one_is_behind_the_other()
    {
        var repo = Make();
        var ours = NewCommit(repo, repo.Base, ("a.txt", "ours\n"));
        var ahead = NewCommit(repo, ours, ("a.txt", "ahead\n"));

        Assert.Equal(ahead, repo.R.MergeCommits(ours, ahead, Said("Merge")));
        Assert.Equal(ahead, repo.R.MergeCommits(ahead, ours, Said("Merge")));
        Assert.Equal(ours, repo.R.MergeCommits(ours, ours, Said("Merge")));
    }

    [Fact]
    public void MergeCommits_throws_for_a_commit_that_is_not_there()
    {
        var repo = Make();

        Fails(() => repo.R.MergeCommits(repo.Base, "0000000000000000000000000000000000000000", Said("Merge")));
    }

    [Fact]
    public void MergeMarked_makes_a_commit_of_both_with_the_two_sides_between_marks_and_moves_nothing()
    {
        var repo = Make();
        var ours = NewCommit(repo, repo.Base, ("a.txt", "ours\n"), ("mine.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"), ("only.txt", "theirs\n"));
        var branch = repo.R.CheckedOutBranch()!;

        var marked = repo.R.MergeMarked(ours, theirs, Said("Begin the merge"));

        Assert.NotNull(marked);
        var made = repo.R.Describe(marked);
        Assert.Equal([ours, theirs], made.Parents);
        Assert.Equal("salon: [merge] Begin the merge", made.Subject);
        var lines = repo.R.ReadFileAt(marked, "a.txt")!.Split('\n');
        Assert.Equal(5, lines.Length - 1);
        Assert.StartsWith("<<<<<<< ", lines[0]);
        Assert.Equal(["ours", "=======", "theirs"], lines[1..4]);
        Assert.StartsWith(">>>>>>> ", lines[4]);
        Assert.Equal("ours\n", repo.R.ReadFileAt(marked, "mine.txt"));
        Assert.Equal("theirs\n", repo.R.ReadFileAt(marked, "only.txt"));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(repo.Base, repo.R.ResolveBranch(branch));
        Assert.False(repo.R.HasUncommittedChanges());
        Assert.Null(repo.R.UnderWay());
        Assert.Empty(repo.R.Conflicts(marked, theirs)!);
        Assert.Empty(repo.R.Conflicts(marked, ours)!);
    }

    [Fact]
    public void MergeMarked_makes_nothing_when_the_two_would_merge_cleanly_or_one_is_behind_the_other()
    {
        var repo = Make();
        var ours = NewCommit(repo, repo.Base, ("a.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("b.txt", "theirs\n"));
        var ahead = NewCommit(repo, ours, ("a.txt", "ahead\n"));

        Assert.Null(repo.R.MergeMarked(ours, theirs, Said("Merge")));
        Assert.Null(repo.R.MergeMarked(ours, ahead, Said("Merge")));
        Assert.Null(repo.R.MergeMarked(ahead, ours, Said("Merge")));
        Assert.Null(repo.R.MergeMarked(ours, ours, Said("Merge")));
    }

    [Fact]
    public void MergeMarked_throws_for_a_commit_that_is_not_there()
    {
        var repo = Make();

        Fails(() => repo.R.MergeMarked(repo.Base, "0000000000000000000000000000000000000000", Said("Merge")));
    }

    [Fact]
    public void Conflicts_names_the_paths_changed_on_both_sides_to_different_content()
    {
        var repo = Make();
        var ours = NewCommit(repo, repo.Base, ("a.txt", "ours\n"), ("b.txt", "ours\n"), ("dir/c.txt", "same\n"));
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"), ("b.txt", "theirs\n"), ("dir/c.txt", "same\n"), ("only.txt", "theirs\n"));

        var conflicts = repo.R.Conflicts(ours, theirs);

        Assert.NotNull(conflicts);
        Assert.Equal(["a.txt", "b.txt"], Sorted(conflicts));
        Assert.Equal(["a.txt", "b.txt"], Sorted(repo.R.Conflicts(theirs, ours)!));
    }

    [Fact]
    public void Conflicts_is_empty_when_the_two_would_merge_cleanly_or_one_is_behind_the_other()
    {
        var repo = Make();
        var ours = NewCommit(repo, repo.Base, ("a.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("b.txt", "theirs\n"));
        var ahead = NewCommit(repo, ours, ("a.txt", "ahead\n"));

        Assert.Empty(repo.R.Conflicts(ours, theirs)!);
        Assert.Empty(repo.R.Conflicts(ours, ours)!);
        Assert.Empty(repo.R.Conflicts(ours, ahead)!);
        Assert.Empty(repo.R.Conflicts(ahead, ours)!);
        Assert.Empty(repo.R.Conflicts(repo.Base, ahead)!);
    }

    [Fact]
    public void Conflicts_names_a_file_deleted_on_one_side_and_changed_on_the_other_but_not_one_deleted_on_both()
    {
        var repo = Make();
        var ours = NewCommit(repo, repo.Base, ("a.txt", null), ("b.txt", null));
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "changed\n"), ("b.txt", null));

        Assert.Equal(["a.txt"], Sorted(repo.R.Conflicts(ours, theirs)!));
    }

    [Fact]
    public void Conflicts_changes_nothing_and_throws_when_a_commit_is_not_there()
    {
        var repo = Make();
        var ours = CommitInMain(repo, ("a.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"));

        Assert.Single(repo.R.Conflicts(ours, theirs)!);

        Assert.Equal(ours, repo.R.Head());
        Assert.Equal(ours, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal("ours\n", Read(repo.Folder, "a.txt"));
        Assert.False(repo.R.HasUncommittedChanges());
        Fails(() => repo.R.Conflicts("no-such-commit", ours));
        Fails(() => repo.R.Conflicts(ours, "no-such-commit"));
    }

    // "null when this repository cannot say": both implementations of this suite can say, so it is asserted above
    // (Assert.NotNull) that they do. An implementation that cannot is outside what this suite holds.

    // ---- SharedFolder

    [Fact]
    public void SharedFolder_exists_and_is_a_full_path()
    {
        var repo = Make();

        var shared = repo.R.SharedFolder;

        Assert.True(Path.IsPathRooted(shared));
        Assert.True(Directory.Exists(shared));
    }

    [Fact]
    public void SharedFolder_is_the_same_from_the_main_checkout_and_from_every_working_copy_and_is_a_shared_place()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        var fromCopy = Fixture.SourceControl.Open(copy.Folder, Author);

        AssertSamePath(repo.R.SharedFolder, fromCopy.SharedFolder);

        Write(repo.R.SharedFolder, "state/marker.txt", "kept\n");
        Assert.Equal("kept\n", Read(fromCopy.SharedFolder, "state/marker.txt"));
    }

    [Fact]
    public void SharedFolder_keeps_what_is_in_it_when_a_merge_changes_the_checkout_and_a_working_copy_goes()
    {
        var repo = Make();
        Write(repo.R.SharedFolder, "marker.txt", "kept\n");
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"));

        Assert.Null(repo.R.Merge(theirs, Said("Merge it")));
        repo.R.RemoveWorkingCopy(copy.Folder);

        Assert.Equal("kept\n", Read(repo.R.SharedFolder, "marker.txt"));
        Assert.Equal("kept\n", Read(Fixture.SourceControl.Open(repo.Folder, Author).SharedFolder, "marker.txt"));
    }

    [Fact]
    public void SharedFolder_is_not_a_file_of_any_commit_or_of_the_checkout()
    {
        var repo = Make();
        Write(repo.R.SharedFolder, "marker.txt", "kept\n");

        Assert.False(repo.R.HasUncommittedChanges());
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Assert.Empty(repo.R.ChangedPaths(copy));
    }

    // ---- Working copies

    [Fact]
    public void AddWorkingCopy_writes_the_files_of_the_commit_into_the_folder_and_makes_the_folders_above_it()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "next\n"));
        var folder = Path.Combine(Fixture.NewFolder("above"), "deeper", "wc");

        var copy = repo.R.AddWorkingCopy(folder, next);

        AssertSamePath(folder, copy.Folder);
        Assert.False(string.IsNullOrEmpty(copy.Token));
        Assert.Equal("next\n", Read(copy.Folder, "a.txt"));
        Assert.Equal("beta\n", Read(copy.Folder, "b.txt"));
        Assert.Equal("gamma\n", Read(copy.Folder, "dir/c.txt"));
        Assert.Empty(repo.R.ChangedPaths(copy));
    }

    [Fact]
    public void AddWorkingCopy_accepts_a_folder_that_is_there_and_empty()
    {
        var repo = Make();
        var folder = Fixture.NewFolder("wc");
        Directory.CreateDirectory(folder);

        var copy = repo.R.AddWorkingCopy(folder, repo.Base);

        Assert.Equal("alpha\n", Read(copy.Folder, "a.txt"));
    }

    [Fact]
    public void AddWorkingCopy_throws_when_the_folder_is_taken_and_leaves_what_is_there()
    {
        var repo = Make();
        var full = Fixture.NewFolder("full");
        Write(full, "mine.txt", "mine\n");
        var file = Fixture.NewFolder("file");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "a file");
        var held = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);

        Fails(() => repo.R.AddWorkingCopy(full, repo.Base));
        Fails(() => repo.R.AddWorkingCopy(file, repo.Base));
        Fails(() => repo.R.AddWorkingCopy(held.Folder, repo.Base));

        Assert.Equal("mine\n", Read(full, "mine.txt"));
        Assert.False(File.Exists(Path.Combine(full, "a.txt")));
        Assert.Equal("a file", File.ReadAllText(file));
        Assert.Equal("alpha\n", Read(held.Folder, "a.txt"));
    }

    [Fact]
    public void AddWorkingCopy_throws_when_the_commit_is_not_there()
    {
        var repo = Make();

        Fails(() => repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), "no-such-commit"));
    }

    [Fact]
    public void A_working_copy_is_on_no_branch_and_a_second_copy_of_a_commit_is_apart_from_the_first()
    {
        var repo = Make();
        var one = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        var two = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);

        Write(one.Folder, "a.txt", "in one\n");

        Assert.Equal(["a.txt"], repo.R.ChangedPaths(one));
        Assert.Empty(repo.R.ChangedPaths(two));
        Assert.Equal("alpha\n", Read(two.Folder, "a.txt"));
        Assert.Equal(Fixture.FirstBranch, repo.R.CheckedOutBranch());
    }

    [Fact]
    public void ChangedPaths_is_empty_for_a_copy_nothing_was_done_to()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);

        Assert.Empty(repo.R.ChangedPaths(copy));
    }

    [Fact]
    public void ChangedPaths_lists_changed_deleted_and_new_files_with_forward_slashes()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "different\n");
        File.Delete(Path.Combine(copy.Folder, "b.txt"));
        Write(copy.Folder, "new.txt", "new\n");
        Write(copy.Folder, "dir/deeper/new.txt", "new\n");

        var changed = repo.R.ChangedPaths(copy);

        Assert.Equal(["a.txt", "b.txt", "dir/deeper/new.txt", "new.txt"], Sorted(changed));
    }

    [Fact]
    public void ChangedPaths_does_not_list_a_file_written_again_with_the_same_content()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", Files["a.txt"]);

        Assert.Empty(repo.R.ChangedPaths(copy));
    }

    [Fact]
    public void ChangedPaths_lists_a_rename_as_its_two_paths()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        File.Move(Path.Combine(copy.Folder, "a.txt"), Path.Combine(copy.Folder, "renamed.txt"));

        Assert.Equal(["a.txt", "renamed.txt"], Sorted(repo.R.ChangedPaths(copy)));
    }

    [Fact]
    public void PutBack_undoes_a_changed_a_new_a_deleted_and_a_renamed_file_and_leaves_the_rest()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "different\n");
        File.Move(Path.Combine(copy.Folder, "b.txt"), Path.Combine(copy.Folder, "renamed.txt"));
        Write(copy.Folder, "new [1].txt", "new\n");
        Write(copy.Folder, "dir/deeper/new.txt", "new\n");
        Write(copy.Folder, "kept.txt", "kept\n");

        repo.R.PutBack(copy, ["a.txt", "b.txt", "renamed.txt", "new [1].txt", "dir/deeper/new.txt"]);

        Assert.Equal(["kept.txt"], repo.R.ChangedPaths(copy));
        Assert.Equal(Files["a.txt"], File.ReadAllText(Path.Combine(copy.Folder, "a.txt")));
        Assert.True(File.Exists(Path.Combine(copy.Folder, "b.txt")));
        Assert.False(File.Exists(Path.Combine(copy.Folder, "renamed.txt")));
        Assert.NotNull(repo.R.CommitAll(copy, Said("kept")));
        Assert.Empty(repo.R.ChangedPaths(copy));
        Assert.False(File.Exists(Path.Combine(copy.Folder, "dir", "deeper", "new.txt")));
    }

    [Fact]
    public void ChangedPaths_leaves_out_ignored_files_and_IgnoredFiles_lists_them()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "debug.log", "noise\n");
        Write(copy.Folder, "dir/inner.log", "noise\n");
        Write(copy.Folder, "build/out.bin", "noise\n");
        Write(copy.Folder, "new.txt", "new\n");

        Assert.Equal(["new.txt"], repo.R.ChangedPaths(copy));
        Assert.Equal(["build/out.bin", "debug.log", "dir/inner.log"], Sorted(repo.R.IgnoredFiles(copy)));
    }

    [Fact]
    public void IgnoredFiles_is_empty_when_no_file_is_ignored()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "new.txt", "new\n");

        Assert.Empty(repo.R.IgnoredFiles(copy));
    }

    [Fact]
    public void CommitAll_commits_changed_deleted_and_new_files_by_the_author_and_returns_the_new_commit()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "different\n");
        File.Delete(Path.Combine(copy.Folder, "b.txt"));
        Write(copy.Folder, "dir/new.txt", "new\n");

        var id = repo.R.CommitAll(copy, Said("Do it", "At length."));

        Assert.NotNull(id);
        var info = repo.R.Describe(id);
        Assert.Equal([repo.Base], info.Parents);
        Assert.Equal(Author, info.Author);
        Assert.Equal("salon: [merge] Do it", info.Subject);
        Assert.Equal("different\n", repo.R.ReadFileAt(id, "a.txt"));
        Assert.False(repo.R.FileExistsAt(id, "b.txt"));
        Assert.Equal("new\n", repo.R.ReadFileAt(id, "dir/new.txt"));
        Assert.Equal("gamma\n", repo.R.ReadFileAt(id, "dir/c.txt"));
        Assert.Empty(repo.R.ChangedPaths(copy));
    }

    [Fact]
    public void CommitAll_leaves_out_ignored_files()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "new.txt", "new\n");
        Write(copy.Folder, "debug.log", "noise\n");
        Write(copy.Folder, "build/out.bin", "noise\n");

        var id = repo.R.CommitAll(copy, Said("Do it"))!;

        Assert.True(repo.R.FileExistsAt(id, "new.txt"));
        Assert.False(repo.R.FileExistsAt(id, "debug.log"));
        Assert.False(repo.R.FileExistsAt(id, "build"));
        Assert.Equal(["build/out.bin", "debug.log"], Sorted(repo.R.IgnoredFiles(copy)));
    }

    [Fact]
    public void CommitAll_is_null_and_makes_nothing_when_nothing_changed()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);

        Assert.Null(repo.R.CommitAll(copy, Said("Nothing")));

        Write(copy.Folder, "debug.log", "only ignored\n");
        Assert.Null(repo.R.CommitAll(copy, Said("Nothing")));
        Assert.Empty(repo.R.ChangedPaths(copy));
    }

    [Fact]
    public void CommitAll_again_builds_on_the_commit_before()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "one\n");
        var one = repo.R.CommitAll(copy, Said("One"))!;
        Write(copy.Folder, "a.txt", "two\n");

        var two = repo.R.CommitAll(copy, Said("Two"))!;

        Assert.Equal([one], repo.R.Describe(two).Parents);
        Assert.Equal("two\n", repo.R.ReadFileAt(two, "a.txt"));
        Assert.Equal("one\n", repo.R.ReadFileAt(one, "a.txt"));
        Assert.Null(repo.R.CommitAll(copy, Said("Nothing more")));
    }

    [Fact]
    public void A_commit_in_a_working_copy_moves_no_branch_and_does_not_touch_the_main_checkout()
    {
        var repo = Make();
        repo.R.CreateBranch("feature", repo.Base);
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "in the copy\n");
        Write(repo.Folder, "b.txt", "local in main\n");

        var id = repo.R.CommitAll(copy, Said("In the copy"))!;

        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal(repo.Base, repo.R.ResolveBranch("feature"));
        Assert.Equal(Fixture.FirstBranch, repo.R.CheckedOutBranch());
        Assert.Equal("alpha\n", Read(repo.Folder, "a.txt"));
        Assert.Equal("local in main\n", Read(repo.Folder, "b.txt"));
        Assert.True(repo.R.HasUncommittedChanges());
        Assert.Equal("in the copy\n", repo.R.ReadFileAt(id, "a.txt"));
        Assert.True(repo.R.IsAncestor(repo.Base, id));
    }

    [Fact]
    public void CommitFile_commits_that_file_alone_and_other_changes_stay_changed()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "one\n");
        Write(copy.Folder, "dir/new.txt", "new\n");
        Write(copy.Folder, "b.txt", "not this\n");

        var id = repo.R.CommitFile(copy, "dir/new.txt", Said("Just the new file", "With a body."));

        var info = repo.R.Describe(id);
        Assert.Equal([repo.Base], info.Parents);
        Assert.Equal(Author, info.Author);
        Assert.Equal("salon: [merge] Just the new file", info.Subject);
        Assert.Equal("new\n", repo.R.ReadFileAt(id, "dir/new.txt"));
        Assert.Equal("alpha\n", repo.R.ReadFileAt(id, "a.txt"));
        Assert.Equal("beta\n", repo.R.ReadFileAt(id, "b.txt"));
        Assert.Equal(["a.txt", "b.txt"], Sorted(repo.R.ChangedPaths(copy)));
        Assert.Equal(Fixture.FirstBranch, repo.R.CheckedOutBranch());
        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));
    }

    [Fact]
    public void CommitFile_commits_a_changed_file_and_a_second_commit_builds_on_the_first()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "one\n");
        var one = repo.R.CommitFile(copy, "a.txt", Said("One"));
        Write(copy.Folder, "b.txt", "two\n");

        var two = repo.R.CommitFile(copy, "b.txt", Said("Two"));

        Assert.Equal([one], repo.R.Describe(two).Parents);
        Assert.Equal("one\n", repo.R.ReadFileAt(two, "a.txt"));
        Assert.Equal("two\n", repo.R.ReadFileAt(two, "b.txt"));
        Assert.Empty(repo.R.ChangedPaths(copy));
    }

    [Fact]
    public void CommitFile_commits_a_file_an_ignore_rule_covers()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "kept.log", "wanted\n");
        Write(copy.Folder, "build/out.bin", "other\n");

        var id = repo.R.CommitFile(copy, "kept.log", Said("Keep the log"));

        Assert.Equal("wanted\n", repo.R.ReadFileAt(id, "kept.log"));
        Assert.False(repo.R.FileExistsAt(id, "build"));
        Assert.Empty(repo.R.ChangedPaths(copy));
    }

    [Fact]
    public void CommitFile_throws_when_the_file_is_not_there_and_makes_nothing()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "one\n");

        Fails(() => repo.R.CommitFile(copy, "missing.txt", Said("Nothing")));

        Assert.Equal(["a.txt"], repo.R.ChangedPaths(copy));
        Assert.NotNull(repo.R.CommitAll(copy, Said("Now all")));
    }

    [Fact]
    public void RemoveWorkingCopy_deletes_the_folder_with_what_is_in_it()
    {
        // A link an agent left in the copy must not be followed when it is deleted. A link needs a privilege some machines
        // do not give, and the git implementation is where that matters, so this test holds the deletion of the folder and
        // what is in it, and the link case is left to the test beside the git implementation.
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "dir/deep/new.txt", "new\n");
        Write(copy.Folder, "debug.log", "ignored\n");

        repo.R.RemoveWorkingCopy(copy.Folder);

        Assert.False(Directory.Exists(copy.Folder));
        Fails(() => Fixture.SourceControl.Open(copy.Folder, Author));
    }

    [Fact]
    public void RemoveWorkingCopy_does_not_throw_for_a_copy_that_is_not_there_or_a_folder_already_gone()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Directory.Delete(copy.Folder, true);

        repo.R.RemoveWorkingCopy(copy.Folder);
        repo.R.RemoveWorkingCopy(copy.Folder);
        repo.R.RemoveWorkingCopy(Fixture.NewFolder("never-made"));
    }

    [Fact]
    public void RemoveWorkingCopy_leaves_the_main_checkout_the_other_copies_and_a_folder_that_is_no_copy()
    {
        var repo = Make();
        var one = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        var two = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        var plain = Fixture.NewFolder("plain");
        Write(plain, "mine.txt", "mine\n");

        repo.R.RemoveWorkingCopy(one.Folder);
        repo.R.RemoveWorkingCopy(plain);

        Assert.True(Directory.Exists(two.Folder));
        Assert.Equal("mine\n", Read(plain, "mine.txt"));
        Assert.Equal("alpha\n", Read(repo.Folder, "a.txt"));
        Assert.Equal(repo.Base, repo.R.Head());
    }

    [Fact]
    public void A_folder_can_be_a_working_copy_again_after_it_was_removed()
    {
        var repo = Make();
        var folder = Fixture.NewFolder("wc");
        var first = repo.R.AddWorkingCopy(folder, repo.Base);
        Write(first.Folder, "a.txt", "changed\n");
        repo.R.RemoveWorkingCopy(folder);

        var second = repo.R.AddWorkingCopy(folder, repo.Base);

        Assert.Equal("alpha\n", Read(second.Folder, "a.txt"));
        Assert.Empty(repo.R.ChangedPaths(second));
    }

    [Fact]
    public void RemoveWorkingCopiesUnder_removes_each_copy_directly_in_the_folder_and_the_folder()
    {
        var repo = Make();
        var under = Fixture.NewFolder("under");
        var one = repo.R.AddWorkingCopy(Path.Combine(under, "one"), repo.Base);
        var two = repo.R.AddWorkingCopy(Path.Combine(under, "two"), repo.Base);
        Write(under, "loose.txt", "loose\n");
        var elsewhere = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);

        repo.R.RemoveWorkingCopiesUnder(under);

        Assert.False(Directory.Exists(one.Folder));
        Assert.False(Directory.Exists(two.Folder));
        Assert.False(Directory.Exists(under));
        Assert.True(Directory.Exists(elsewhere.Folder));
        Assert.Equal("alpha\n", Read(repo.Folder, "a.txt"));
        Assert.Empty(repo.R.ChangedPaths(elsewhere));
        Fails(() => Fixture.SourceControl.Open(one.Folder, Author));
    }

    [Fact]
    public void RemoveWorkingCopiesUnder_does_nothing_for_a_folder_that_is_not_there()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);

        repo.R.RemoveWorkingCopiesUnder(Fixture.NewFolder("never-made"));

        Assert.True(Directory.Exists(copy.Folder));
        Assert.Empty(repo.R.ChangedPaths(copy));
    }

    [Fact]
    public void A_folder_under_one_that_was_removed_can_be_a_working_copy_again()
    {
        var repo = Make();
        var under = Fixture.NewFolder("under");
        repo.R.AddWorkingCopy(Path.Combine(under, "one"), repo.Base);
        Directory.Delete(Path.Combine(under, "one"), true);

        repo.R.RemoveWorkingCopiesUnder(under);
        var again = repo.R.AddWorkingCopy(Path.Combine(under, "one"), repo.Base);

        Assert.Equal("alpha\n", Read(again.Folder, "a.txt"));
    }
}
