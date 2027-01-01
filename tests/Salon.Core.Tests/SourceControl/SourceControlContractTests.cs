using Salon.SourceControl;

namespace Salon.Core.Tests.SourceControl;

/// <summary>
/// Holds an implementation of <see cref="ISourceControl"/> to what each comment of the contract promises.
/// Written against the contract alone: no assumption about how a commit id looks beyond text that is the same each time.
/// The suite is the classes below, which share this one. Each is a class of its own so that xUnit runs them side by side.
/// Each has a concrete class per implementation, which gives it through <see cref="CreateFixture"/>: one on git and one on
/// the simulation.
///
/// Where a promise is the contract's but this suite cannot test it for every implementation, the test says so:
/// a link in a file tree (<see cref="ContentContractTests.ReadFileAt_gives_the_text_as_committed_and_null_for_a_folder_a_missing_path_or_commit"/>,
/// <see cref="WorkingCopyContractTests.RemoveWorkingCopy_deletes_the_folder_with_what_is_in_it_and_it_can_be_a_copy_again"/>), a branch that is not
/// checked out of the main checkout, a configured name that is missing, and what <see cref="IRepository.Conflicts"/> says when it "cannot say".
/// </summary>
public abstract class SourceControlContractBase : IDisposable
{
    protected static readonly Signature Author = new("Ada Author", "ada@example.test");

    protected static readonly IReadOnlyDictionary<string, string> Files = new Dictionary<string, string>
    {
        ["a.txt"] = "alpha\n",
        ["b.txt"] = "beta\n",
        ["dir/c.txt"] = "gamma\n",
        [".gitignore"] = "*.log\nbuild/\n",
    };

    private ISourceControlFixture? _fixture;

    /// <summary>The implementation to hold to the contract, with a way to make repositories for it.</summary>
    protected abstract ISourceControlFixture CreateFixture();

    protected ISourceControlFixture Fixture => _fixture ??= CreateFixture();

    public void Dispose()
    {
        _fixture?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>A repository made with <see cref="Files"/> (or others), opened at its top folder.</summary>
    protected sealed record Repo(string Folder, IRepository R, string Base);

    protected Repo Make(IReadOnlyDictionary<string, string>? files = null)
    {
        var folder = Fixture.MakeRepository(files ?? Files, Author);
        var repository = Fixture.SourceControl.Open(folder, Author);
        return new Repo(folder, repository, repository.Head());
    }

    protected static void Fails(Action action) => Assert.Throws<SourceControlException>(action);

    /// <summary>A message of salon's with that line, which is written as <c>salon: [merge] line</c>.</summary>
    protected static CommitMessage Said(string line, string? body = null) => new(CommitKind.Merge, line) { Body = body };

    protected static void Write(string folder, string path, string content)
    {
        var file = Path.Combine(folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }

    protected static string Read(string folder, string path) => File.ReadAllText(Path.Combine(folder, path));

    protected static void Apply(string folder, IEnumerable<(string Path, string? Content)> edits)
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

    protected static List<string> Sorted(IEnumerable<string> paths) => [.. paths.Order(StringComparer.Ordinal)];

    protected static void AssertSamePath(string expected, string actual) =>
        Assert.Equal(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(expected)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(actual)),
            OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    /// <summary>A new commit on top of <paramref name="parent"/>, made in a working copy of its own that is then removed. No branch moves.</summary>
    protected string NewCommit(Repo repo, string parent, params (string Path, string? Content)[] edits)
    {
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("made"), parent);
        Apply(copy.Folder, edits);
        var id = repo.R.CommitAll(copy, Said("Edit files"));
        repo.R.RemoveWorkingCopy(copy.Folder);
        return Assert.IsType<string>(id);
    }

    /// <summary>A new commit on the checked-out branch, with the main checkout's files made to match it, so that it is clean.</summary>
    protected string CommitInMain(Repo repo, params (string Path, string? Content)[] edits)
    {
        var before = repo.R.Head();
        var id = NewCommit(repo, before, edits);
        repo.R.AdvanceBranch(repo.R.CheckedOutBranch()!, id, before);
        Apply(repo.Folder, edits);
        Fixture.SettleCheckout(repo.Folder);
        return id;
    }
}

/// <summary>Opening a repository, its head, its branches and its tags.</summary>
public abstract class RepositoryContractTests : SourceControlContractBase
{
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
    public void Open_throws_for_a_folder_that_does_not_exist_or_is_in_no_repository()
    {
        Make();
        var plain = Fixture.NewFolder("plain");
        Directory.CreateDirectory(plain);

        Fails(() => Fixture.SourceControl.Open(Fixture.NewFolder("missing"), Author));
        Fails(() => Fixture.SourceControl.Open(plain, Author));
    }

    [Fact]
    public void BelongsToRepository_is_true_in_every_checkout_from_the_top_or_below_and_false_outside_them()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        var plain = Fixture.NewFolder("plain");
        Directory.CreateDirectory(plain);

        Assert.True(Fixture.SourceControl.BelongsToRepository(repo.Folder));
        Assert.True(Fixture.SourceControl.BelongsToRepository(Path.Combine(repo.Folder, "dir")));
        Assert.True(Fixture.SourceControl.BelongsToRepository(copy.Folder));
        Assert.True(Fixture.SourceControl.BelongsToRepository(Path.Combine(copy.Folder, "dir")));
        Assert.False(Fixture.SourceControl.BelongsToRepository(plain));
        Assert.False(Fixture.SourceControl.BelongsToRepository(Path.Combine(repo.Folder, "missing")));
    }

    [Fact]
    public void A_folder_of_a_repository_that_cannot_be_opened_still_belongs_to_it()
    {
        var repo = Make();

        Fixture.Break(repo.Folder);

        Fails(() => Fixture.SourceControl.Open(repo.Folder, Author));
        Assert.True(Fixture.SourceControl.BelongsToRepository(repo.Folder));
    }

    [Fact]
    public void Without_the_RepositoryVariables_a_command_answers_for_the_folder_it_is_started_in()
    {
        var repo = Make();
        var other = Make(new Dictionary<string, string> { ["other.txt"] = "other\n" });
        var own = Fixture.AnswerIn(repo.Folder, new Dictionary<string, string>());
        var pointing = Fixture.PointingAt(other.Folder);
        var names = Fixture.SourceControl.RepositoryVariables;

        // Each variable does mislead by itself, so taking them out is what the last answer rests on.
        foreach (var (name, value) in pointing)
        {
            Assert.NotEqual(own, Fixture.AnswerIn(repo.Folder, new Dictionary<string, string> { [name] = value }));
        }

        var left = pointing.Where(variable => !names.Contains(variable.Key)).ToDictionary();
        Assert.Equal(own, Fixture.AnswerIn(repo.Folder, left));
        // Where nothing can mislead a command, there is nothing to name.
        Assert.Equal(pointing.Count == 0, names.Count == 0);
    }

    [Fact]
    public void RootFolder_is_the_top_of_the_checkout_opened_and_MainRootFolder_of_the_main_one_from_the_top_or_below()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);

        var below = Fixture.SourceControl.Open(Path.Combine(repo.Folder, "dir"), Author);
        var fromCopy = Fixture.SourceControl.Open(copy.Folder, Author);
        var fromBelow = Fixture.SourceControl.Open(Path.Combine(copy.Folder, "dir"), Author);

        AssertSamePath(repo.Folder, repo.R.RootFolder);
        AssertSamePath(repo.Folder, repo.R.MainRootFolder);
        AssertSamePath(repo.Folder, below.RootFolder);
        AssertSamePath(repo.Folder, below.MainRootFolder);
        Assert.True(Path.IsPathRooted(repo.R.RootFolder));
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
    public void BranchTips_lists_every_branch_with_the_commit_it_is_at()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "next\n"));
        repo.R.CreateBranch("feature", next);

        var tips = repo.R.BranchTips();

        Assert.Equal(2, tips.Count);
        Assert.Equal(repo.Base, tips[Fixture.FirstBranch]);
        Assert.Equal(next, tips["feature"]);
    }

    [Fact]
    public void BranchTips_lists_a_branch_with_a_slash_in_its_name_whole()
    {
        var repo = Make();
        repo.R.CreateBranch("sal/pl-1", repo.Base);

        Assert.Equal(repo.Base, repo.R.BranchTips()["sal/pl-1"]);
    }

    [Fact]
    public void A_repository_says_whether_a_commit_is_there()
    {
        var repo = Make();
        const string missing = "0123456789abcdef0123456789abcdef01234567";

        Assert.True(repo.R.HasCommit(repo.Base));
        Assert.False(repo.R.HasCommit(missing));
        Assert.False(repo.R.HasCommit(Fixture.FirstBranch));
        Assert.False(repo.R.IsAncestor(missing, repo.Base));
        Assert.Null(repo.R.ReadFileAt(missing, "a.txt"));
    }

    [Fact]
    public void A_repository_says_of_many_commits_at_once_which_are_there_and_what_lies_behind_them()
    {
        var repo = Make();
        const string missing = "0123456789abcdef0123456789abcdef01234567";
        var left = NewCommit(repo, repo.Base, ("left.txt", "left\n"));
        var right = NewCommit(repo, repo.Base, ("right.txt", "right\n"));
        var both = repo.R.CommitAs(left, [left, right], Said("Both"));
        var apart = NewCommit(repo, repo.Base, ("apart.txt", "apart\n"));

        Assert.Equal(Sorted([both, left, right, repo.Base]), Sorted(repo.R.Behind([both, missing])));
        Assert.Equal(Sorted([left, right, apart, repo.Base]), Sorted(repo.R.Behind([left, right, apart])));
        Assert.Empty(repo.R.Behind([]));
        Assert.Empty(repo.R.Behind([missing]));

        Assert.Equal(Sorted([both, apart]), Sorted(repo.R.Present([both, missing, apart, Fixture.FirstBranch])));
        Assert.Empty(repo.R.Present([]));
        Assert.Empty(repo.R.Present([missing]));
    }

    [Fact]
    public void A_commit_that_is_not_there_is_still_not_found_after_other_full_ids_were_given_out()
    {
        var repo = Make();
        const string missing = "0123456789abcdef0123456789abcdef01234567";
        _ = repo.R.BranchTips();
        _ = repo.R.ResolveBranch(Fixture.FirstBranch);

        Assert.Null(repo.R.ResolveCommit(missing));
        Assert.False(repo.R.FileExistsAt(missing, "a.txt"));
        Assert.Null(repo.R.ReadFileAt(missing, "a.txt"));
        Assert.Equal("alpha\n", repo.R.ReadFileAt(repo.Base, "a.txt"));
    }

    [Fact]
    public void CreateBranch_makes_a_branch_at_the_commit_and_throws_changing_nothing_for_one_that_exists_or_a_missing_commit()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "next\n"));

        repo.R.CreateBranch("feature", next);

        Assert.True(repo.R.BranchExists("feature"));
        Assert.Equal(next, repo.R.ResolveBranch("feature"));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(Fixture.FirstBranch, repo.R.CheckedOutBranch());

        Fails(() => repo.R.CreateBranch("feature", repo.Base));
        Fails(() => repo.R.CreateBranch("feature", next));
        Fails(() => repo.R.CreateBranch(Fixture.FirstBranch, repo.Base));

        Assert.Equal(next, repo.R.ResolveBranch("feature"));
        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));

        Fails(() => repo.R.CreateBranch("other", "no-such-commit"));

        Assert.False(repo.R.BranchExists("other"));
    }

    [Fact]
    public void AdvanceBranch_moves_a_branch_only_from_the_expected_commit_and_throws_for_what_is_not_there()
    {
        var repo = Make();
        var one = NewCommit(repo, repo.Base, ("a.txt", "one\n"));
        var two = NewCommit(repo, one, ("a.txt", "two\n"));
        repo.R.CreateBranch("feature", repo.Base);

        Fails(() => repo.R.AdvanceBranch("no-such-branch", repo.Base, repo.Base));
        Fails(() => repo.R.AdvanceBranch("feature", "no-such-commit", repo.Base));

        Assert.False(repo.R.BranchExists("no-such-branch"));
        Assert.Equal(repo.Base, repo.R.ResolveBranch("feature"));

        repo.R.AdvanceBranch("feature", one, repo.Base);

        Assert.Equal(one, repo.R.ResolveBranch("feature"));
        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));

        Fails(() => repo.R.AdvanceBranch("feature", two, repo.Base));
        Assert.Equal(one, repo.R.ResolveBranch("feature"));

        repo.R.AdvanceBranch("feature", two, one);

        Assert.Equal(two, repo.R.ResolveBranch("feature"));
    }

    [Fact]
    public void DeleteBranch_deletes_a_branch_at_the_expected_commit_only_and_is_false_for_any_other()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "next\n"));
        repo.R.CreateBranch("feature", next);

        Assert.False(repo.R.DeleteBranch("no-such-branch", repo.Base));
        Assert.True(repo.R.BranchExists(Fixture.FirstBranch));

        Assert.False(repo.R.DeleteBranch("feature", repo.Base));
        Assert.Equal(next, repo.R.ResolveBranch("feature"));

        Assert.True(repo.R.DeleteBranch("feature", next));
        Assert.False(repo.R.BranchExists("feature"));
        Assert.True(repo.R.BranchExists(Fixture.FirstBranch));
    }

    // DeleteBranch of the checked-out branch: "Not for the checked-out branch". The contract does not say whether it
    // throws or is false, so the suite asserts neither.

    // ---- Tags

    [Fact]
    public void Tag_never_moves_a_tag_numbers_the_name_from_two_keeps_it_for_the_same_commit_and_throws_for_a_missing_one()
    {
        var repo = Make();
        var one = NewCommit(repo, repo.Base, ("a.txt", "one\n"));
        var two = NewCommit(repo, repo.Base, ("a.txt", "two\n"));

        Fails(() => repo.R.Tag("release", "no-such-commit"));
        Assert.Null(repo.R.ResolveCommit("release"));

        Assert.Equal("release", repo.R.Tag("release", repo.Base));
        Assert.Equal(repo.Base, repo.R.ResolveCommit("release"));
        Assert.Equal("release-2", repo.R.Tag("release", one));

        Assert.Equal("release", repo.R.Tag("release", repo.Base));
        Assert.Equal("release-2", repo.R.Tag("release", one));
        Assert.Equal(repo.Base, repo.R.ResolveCommit("release"));
        Assert.Equal(one, repo.R.ResolveCommit("release-2"));
        Assert.Null(repo.R.ResolveCommit("release-3"));

        Assert.Equal("release-3", repo.R.Tag("release", two));

        Assert.Equal(repo.Base, repo.R.ResolveCommit("release"));
        Assert.Equal(one, repo.R.ResolveCommit("release-2"));
        Assert.Equal(two, repo.R.ResolveCommit("release-3"));
    }

    [Fact]
    public void The_tags_beginning_with_a_prefix_are_listed_in_order_those_with_slashes_included_and_no_branch()
    {
        var repo = Make();
        Assert.Empty(repo.R.TagsBeginning("landed/plan"));
        foreach (var tag in new[] { "landed/plan-2", "landed/plan", "landed/plan-x/deeper", "landed/plan-10", "landed/other" })
        {
            repo.R.Tag(tag, repo.Base);
        }

        repo.R.CreateBranch("landed/plan-branch", repo.Base);

        Assert.Equal(["landed/plan", "landed/plan-10", "landed/plan-2", "landed/plan-x/deeper"], repo.R.TagsBeginning("landed/plan"));
    }
}

/// <summary>What a commit says of itself, and making commits with their messages.</summary>
public abstract class CommitContractTests : SourceControlContractBase
{
    // ---- Describe, ResolveCommit, IsAncestor

    [Fact]
    public void Describe_gives_the_parents_the_author_and_the_subject_and_throws_for_a_missing_commit()
    {
        var repo = Make();

        var first = repo.R.Describe(repo.Base);

        Assert.Empty(first.Parents);
        Assert.Equal(Author, first.Author);
        Assert.False(string.IsNullOrWhiteSpace(first.Subject));
        Fails(() => repo.R.Describe("no-such-commit"));

        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "changed\n");
        var next = repo.R.CommitAll(copy, Said("The subject", "The body of the message."))!;

        var info = repo.R.Describe(next);

        Assert.Equal([repo.Base], info.Parents);
        Assert.Equal(Author, info.Author);
        Assert.Equal("salon: [merge] The subject", info.Subject);
    }

    [Fact]
    public void Log_gives_the_first_parents_newest_first_as_Describe_does_and_no_more_than_asked()
    {
        var repo = Make();
        var side = NewCommit(repo, repo.Base, ("side.txt", "side\n"));
        var ours = CommitInMain(repo, ("main.txt", "main\n"));
        Assert.Null(repo.R.Merge(side, Said("Join the two")));
        var merged = repo.R.Head();

        var log = repo.R.Log(merged, 10);

        Assert.Equal([merged, ours, repo.Base], log.Select(entry => entry.Commit));
        foreach (var (commit, info) in log)
        {
            var described = repo.R.Describe(commit);
            Assert.Equal(described.Parents, info.Parents);
            Assert.Equal(described with { Parents = info.Parents }, info);
        }

        Assert.Equal("salon: [merge] Join the two", log[0].Info.Subject);
        Assert.Equal([merged, ours], repo.R.Log(merged, 2).Select(entry => entry.Commit));
        Assert.Empty(repo.R.Log(merged, 0));
        Assert.Empty(repo.R.Log(merged, -1));
        Fails(() => repo.R.Log("no-such-commit", 1));
    }

    [Theory]
    [InlineData(330)]
    [InlineData(-180)]
    public void Describe_gives_the_time_a_commit_was_made_with_its_offset(int offsetMinutes)
    {
        var repo = Make();
        var at = new DateTimeOffset(2024, 3, 5, 6, 7, 8, TimeSpan.FromMinutes(offsetMinutes));

        var made = Fixture.CommitByHand(repo.Folder, repo.Base, "Dated", Author, at);

        var time = repo.R.Describe(made).Time;
        Assert.Equal(at, time);
        Assert.Equal(at.Offset, time.Offset);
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
        Assert.Throws<CommitMessageException>(() => repo.R.CommitAs(side, [ours], refused));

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
    public void CommitStaged_commits_what_is_staged_a_deletion_too_as_the_person_with_no_mark_and_nothing_where_none_is()
    {
        var repo = MakeForPerson();
        Write(repo.Folder, "a.txt", "not staged\n");

        Assert.Null(repo.R.CommitStaged(ByHand("Say how")));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(["a.txt"], repo.R.UncommittedPaths());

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

        File.Delete(Path.Combine(repo.Folder, "dir/c.txt"));
        Fixture.Stage(repo.Folder, "dir/c.txt");
        var dropped = repo.R.CommitStaged(ByHand("Drop a file"))!;

        Assert.False(repo.R.FileExistsAt(dropped, "dir/c.txt"));
        Assert.Equal(["b.txt", "new.txt"], repo.R.UncommittedPaths());
    }

    [Fact]
    public void CommitStaged_concludes_a_merge_with_both_parents_even_one_that_stages_nothing()
    {
        var repo = MakeForPerson();
        var side = NewCommit(repo, repo.Base, ("side.txt", "side\n"));
        var empty = Fixture.CommitByHand(repo.Folder, repo.Base, "Side", Person);
        var ours = CommitInMain(repo, ("a.txt", "ours\n"));
        Fixture.BeginMerge(repo.Folder, side);

        var made = repo.R.CommitStaged(new CommitMessage(CommitKind.Merge, "Take in the side"))!;

        Assert.Equal([ours, side], repo.R.Describe(made).Parents);
        Assert.Equal("side\n", repo.R.ReadFileAt(made, "side.txt"));
        Assert.Null(repo.R.UnderWay());
        Assert.False(repo.R.HasUncommittedChanges());

        Fixture.BeginMerge(repo.Folder, empty);
        var again = repo.R.CommitStaged(new CommitMessage(CommitKind.Merge, "Take in the other"))!;

        Assert.Equal([made, empty], repo.R.Describe(again).Parents);
        Assert.Empty(repo.R.PathsChanged(made, again));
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
    public void ResolveCommit_turns_an_id_its_start_a_branch_or_a_tag_into_the_commit_and_anything_else_into_null()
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
        Assert.Null(repo.R.ResolveCommit("no-such-name-anywhere"));
        Assert.Null(repo.R.ResolveCommit("0123456789abcdef"));
    }

    [Fact]
    public void IsAncestor_is_true_for_the_commit_itself_and_what_lies_behind_it_and_false_for_the_rest_and_missing_ones()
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
        Assert.False(repo.R.IsAncestor("no-such-commit", repo.Base));
        Assert.False(repo.R.IsAncestor(repo.Base, "no-such-commit"));
        Assert.False(repo.R.IsAncestor("no-such-commit", "no-such-commit"));
    }
}

/// <summary>What commits and the checkout hold: files, exports, diffs and what is not yet committed.</summary>
public abstract class ContentContractTests : SourceControlContractBase
{
    // ---- Reading files

    [Fact]
    public void FileExistsAt_is_true_for_a_file_or_folder_of_that_commit_and_false_for_a_missing_path_or_commit()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("b.txt", null), ("new.txt", "new\n"));

        Assert.True(repo.R.FileExistsAt(repo.Base, "a.txt"));
        Assert.True(repo.R.FileExistsAt(repo.Base, "dir/c.txt"));
        Assert.True(repo.R.FileExistsAt(repo.Base, "dir"));
        // A Specialist's source is asked as it was written.
        Assert.True(repo.R.FileExistsAt(repo.Base, "dir/"));
        Assert.True(repo.R.FileExistsAt(repo.Base, "./dir"));
        Assert.True(repo.R.FileExistsAt(repo.Base, "./"));
        Assert.False(repo.R.FileExistsAt(repo.Base, "a.txt/"));
        Assert.Null(repo.R.ReadFileAt(repo.Base, "dir/"));
        Assert.False(repo.R.FileExistsAt(repo.Base, "missing.txt"));
        Assert.False(repo.R.FileExistsAt(repo.Base, "dir/missing.txt"));
        Assert.False(repo.R.FileExistsAt("no-such-commit", "a.txt"));
        Assert.True(repo.R.FileExistsAt(repo.Base, "b.txt"));
        Assert.False(repo.R.FileExistsAt(next, "b.txt"));
        Assert.False(repo.R.FileExistsAt(repo.Base, "new.txt"));
        Assert.True(repo.R.FileExistsAt(next, "new.txt"));
    }

    // A link in a file tree: the contract gives null for it, and a file tree of the simulation holds none (it keeps
    // regular files only), so that promise is held beside the git implementation, which can commit a link, and is not
    // tested here. This test holds the folder and the missing path, which every implementation has.
    [Fact]
    public void ReadFileAt_gives_the_text_as_committed_and_null_for_a_folder_a_missing_path_or_commit()
    {
        var repo = Make();
        Write(repo.Folder, "a.txt", "changed in the folder\n");

        Assert.Equal("alpha\n", repo.R.ReadFileAt(repo.Base, "a.txt"));
        Assert.Equal("gamma\n", repo.R.ReadFileAt(repo.Base, "dir/c.txt"));
        Assert.Null(repo.R.ReadFileAt(repo.Base, "dir"));
        Assert.Null(repo.R.ReadFileAt(repo.Base, "missing.txt"));
        Assert.Null(repo.R.ReadFileAt(repo.Base, "dir/missing.txt"));
        Assert.Null(repo.R.ReadFileAt("no-such-commit", "a.txt"));
    }

    [Fact]
    public void ReadFilesAt_answers_each_file_as_ReadFileAt_does()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "alpha again\n"), ("dir/wide.txt", "héllo €\n"), ("dir/deeper/d.txt", "delta\n"), ("two words/e f.txt", "epsilon\n"));
        const string missing = "0123456789abcdef0123456789abcdef01234567";
        string[] paths =
        [
            "a.txt", "dir/c.txt", "dir/wide.txt", "dir/deeper/d.txt", "two words/e f.txt", "a.txt",
            "dir", "dir/", "dir/deeper", "missing.txt", "dir/missing.txt", "no such folder/a.txt", "a.txt/b",
            "./a.txt", "dir//c.txt", "dir/../a.txt", "/a.txt", "",
        ];
        (string Commit, string Path)[] files =
        [
            .. new[] { next, repo.Base }.SelectMany(commit => paths.Select(path => (commit, path))),
            (missing, "a.txt"), (missing, "dir/c.txt"), ("no-such-commit", "a.txt"), (Fixture.FirstBranch, "dir/c.txt"), ("", "a.txt"),
        ];

        Assert.Equal(files.Select(file => repo.R.ReadFileAt(file.Commit, file.Path)), repo.R.ReadFilesAt(files));
        Assert.Empty(repo.R.ReadFilesAt([]));
    }

    [Fact]
    public void ReadFileWithin_gives_the_size_in_bytes_and_the_content_only_within_the_limit()
    {
        var repo = Make();
        const string text = "héllo € \uFFFD\n";
        var next = NewCommit(repo, repo.Base, ("dir/wide.txt", text));
        var bytes = System.Text.Encoding.UTF8.GetBytes(text);
        Assert.Equal(15, bytes.Length);

        var within = repo.R.ReadFileWithin(next, "dir/wide.txt", 15)!;
        var over = repo.R.ReadFileWithin(next, "dir/wide.txt", 14)!;

        Assert.Equal(15, within.Size);
        Assert.Equal(bytes, within.Content);
        Assert.Equal(15, over.Size);
        Assert.Null(over.Content);
        Assert.Null(repo.R.ReadFileWithin(next, "dir", 100));
        Assert.Null(repo.R.ReadFileWithin(next, "dir/", 100));
        Assert.Null(repo.R.ReadFileWithin(next, "missing.txt", 100));
        Assert.Null(repo.R.ReadFileWithin(next, "dir/missing.txt", 100));
        Assert.Null(repo.R.ReadFileWithin(repo.Base, "dir/wide.txt", 100));
        Assert.Null(repo.R.ReadFileWithin("no-such-commit", "a.txt", 100));
    }

    [Fact]
    public void ListFilesAt_gives_what_is_committed_directly_in_a_folder_and_nothing_for_a_file_or_a_missing_folder_or_commit()
    {
        var repo = Make(new Dictionary<string, string> { ["a.txt"] = "alpha\n", ["dir/z.txt"] = "z\n", ["dir/b.txt"] = "b\n", ["dir/deep/d.txt"] = "d\n", ["dirt/e.txt"] = "e\n" });
        Write(repo.Folder, "dir/uncommitted.txt", "new\n");

        Assert.Equal(["dir/b.txt", "dir/z.txt"], repo.R.ListFilesAt(repo.Base, "dir"));
        Assert.Equal(["dir/deep/d.txt"], repo.R.ListFilesAt(repo.Base, "dir/deep"));
        Assert.Empty(repo.R.ListFilesAt(repo.Base, "a.txt"));
        Assert.Empty(repo.R.ListFilesAt(repo.Base, "missing"));
        Assert.Empty(repo.R.ListFilesAt("no-such-commit", "dir"));

        Assert.Equal(["dir/b.txt", "dir/deep/d.txt", "dir/z.txt"], repo.R.ListFilesUnder(repo.Base, "dir"));
        Assert.Equal(["a.txt", "dir/b.txt", "dir/deep/d.txt", "dir/z.txt", "dirt/e.txt"], repo.R.ListFilesUnder(repo.Base, ""));
        Assert.Empty(repo.R.ListFilesUnder(repo.Base, "a.txt"));
        Assert.Empty(repo.R.ListFilesUnder(repo.Base, ".."));
        Assert.Empty(repo.R.ListFilesUnder(repo.Base, "dir/../.."));
        Assert.Empty(repo.R.ListFilesUnder("no-such-commit", "dir"));
    }

    // ---- Export

    [Fact]
    public void Export_writes_the_commits_files_into_a_folder_it_makes_registers_nothing_and_throws_for_a_missing_commit()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "next\n"), ("deep/er/new.txt", "deep\n"));
        var folder = Path.Combine(Fixture.NewFolder("above"), "out");

        repo.R.Export(next, folder);

        Assert.Equal("next\n", Read(folder, "a.txt"));
        Assert.Equal("beta\n", Read(folder, "b.txt"));
        Assert.Equal("gamma\n", Read(folder, "dir/c.txt"));
        Assert.Equal("deep\n", Read(folder, "deep/er/new.txt"));
        Fails(() => Fixture.SourceControl.Open(folder, Author));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(Fixture.FirstBranch, repo.R.CheckedOutBranch());
        Assert.False(repo.R.HasUncommittedChanges());
        Assert.Null(repo.R.UnderWay());
        var elsewhere = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Assert.Empty(repo.R.ChangedPaths(elsewhere));
        Fails(() => repo.R.Export("no-such-commit", Fixture.NewFolder("none")));
    }

    [Fact]
    public void A_commit_without_submodules_has_none_to_fill()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);

        Assert.Empty(repo.R.FillSubmodules(copy.Folder, repo.Base));
        Assert.Empty(repo.R.ChangedPaths(copy));
    }

    [Fact]
    public void A_commit_without_submodules_has_no_pointer_to_answer_or_move()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);

        Assert.Empty(repo.R.SubmodulesAt(repo.Base, ["a.txt", "dir"]));
        Assert.Throws<SourceControlException>(() => repo.R.MoveSubmodule(copy, "dir", repo.Base));
        Assert.Empty(repo.R.ChangedPaths(copy));
    }

    // ---- Diffs. The text is each implementation's own; the suite holds what any diff has to say.

    [Fact]
    public void ReadDiff_shows_what_changed_is_empty_for_a_commit_and_itself_and_null_for_a_missing_commit()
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
        Assert.Equal("", repo.R.ReadDiff(repo.Base, repo.Base));
        Assert.Null(repo.R.ReadDiff("no-such-commit", repo.Base));
        Assert.Null(repo.R.ReadDiff(repo.Base, "no-such-commit"));
    }

    [Fact]
    public void WriteDiff_writes_what_ReadDiff_gives_over_a_file_and_throws_for_a_missing_commit_or_an_unwritable_one()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("a.txt", "omega\n"));
        var file = Path.Combine(Fixture.NewFolder("diffs"), "x.diff");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, "old content that is longer than the diff will ever be, to see it replaced ".PadRight(4000, '.'));

        repo.R.WriteDiff(repo.Base, next, file);

        Assert.Equal(repo.R.ReadDiff(repo.Base, next), File.ReadAllText(file));
        Assert.Contains("omega", File.ReadAllText(file));
        Fails(() => repo.R.WriteDiff("no-such-commit", repo.Base, file));
        Fails(() => repo.R.WriteDiff(repo.Base, "no-such-commit", file));

        var blocker = Fixture.NewFolder("blocker");
        Directory.CreateDirectory(Path.GetDirectoryName(blocker)!);
        File.WriteAllText(blocker, "a file where a folder would have to be");

        Fails(() => repo.R.WriteDiff(repo.Base, next, Path.Combine(blocker, "x.diff")));
    }

    /// <summary>The copies and renames a difference names, in ordinal order, each as <c>copy from > to</c>.</summary>
    private static List<string> Moves(string diff)
    {
        var lines = diff.Split('\n');
        var moves = new List<string>();
        foreach (var kind in new[] { "copy", "rename" })
        {
            for (var at = 0; at + 1 < lines.Length; at++)
            {
                if (lines[at].StartsWith($"{kind} from ", StringComparison.Ordinal))
                {
                    Assert.StartsWith($"{kind} to ", lines[at + 1]);
                    moves.Add($"{kind} {lines[at][$"{kind} from ".Length..]} > {lines[at + 1][$"{kind} to ".Length..]}");
                }
            }
        }

        return Sorted(moves);
    }

    private static int LinesLike(string diff, string line) => diff.Split('\n').Count(found => found == line);

    [Fact]
    public void A_new_file_with_the_content_one_had_at_the_start_is_a_copy_without_its_lines_unless_it_is_empty()
    {
        const string Kept = "one\ntwo\nthree\n";
        var repo = Make(new Dictionary<string, string> { ["kept.txt"] = Kept, ["edited.txt"] = "old one\nold two\n", ["empty.txt"] = "" });
        var next = NewCommit(
            repo,
            repo.Base,
            ("copies/a b.txt", Kept),
            ("copies/again.txt", Kept),
            ("edited.txt", "new one\nnew two\n"),
            ("of-edited.txt", "old one\nold two\n"),
            ("near.txt", Kept + "four\n"),
            ("another-empty.txt", ""));
        var file = Path.Combine(Fixture.NewFolder("diffs"), "x.diff");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        var diff = repo.R.ReadDiff(repo.Base, next)!;
        repo.R.WriteDiff(repo.Base, next, file);

        Assert.Equal(["copy edited.txt > of-edited.txt", "copy kept.txt > copies/a b.txt", "copy kept.txt > copies/again.txt"], Moves(diff));
        // near.txt is only like kept.txt, so it is the one file shown with these lines.
        Assert.Equal(1, LinesLike(diff, "+three"));
        Assert.Equal(1, LinesLike(diff, "+four"));
        Assert.Equal(0, LinesLike(diff, "+old one"));
        Assert.Contains("another-empty.txt", diff);
        Assert.Equal(diff, File.ReadAllText(file));
    }

    [Fact]
    public void A_removed_file_that_is_new_elsewhere_is_a_rename_also_where_it_was_edited()
    {
        var long1 = string.Concat(Enumerable.Range(1, 12).Select(n => $"line {n} of the reworded file\n"));
        var long2 = string.Concat(Enumerable.Range(1, 12).Select(n => $"row {n} of the original\n"));
        var repo = Make(new Dictionary<string, string>
        {
            ["moved.txt"] = "moved as it is\n",
            ["twice.txt"] = "moved and copied\n",
            ["reworded.txt"] = long1,
            ["original.txt"] = long2,
            ["draft.txt"] = long2 + "not yet final\n",
        });
        var next = NewCommit(
            repo,
            repo.Base,
            ("moved.txt", null),
            ("there/moved.txt", "moved as it is\n"),
            ("twice.txt", null),
            ("there/first.txt", "moved and copied\n"),
            ("there/second.txt", "moved and copied\n"),
            ("reworded.txt", null),
            ("there/reworded.txt", long1.Replace("line 5 of", "line five of")),
            ("draft.txt", null),
            ("final.txt", long2));

        var diff = repo.R.ReadDiff(repo.Base, next)!;

        var moves = Moves(diff);
        var twice = moves.Where(move => move.Contains(" twice.txt > ", StringComparison.Ordinal)).Select(move => move.Split(' ')).ToList();
        Assert.Equal(["copy", "rename"], Sorted(twice.Select(move => move[0])));
        Assert.Equal(["there/first.txt", "there/second.txt"], Sorted(twice.Select(move => move[^1])));
        // final.txt is like the removed draft.txt, and is a copy all the same.
        Assert.Equal(
            ["copy original.txt > final.txt", "rename moved.txt > there/moved.txt", "rename reworded.txt > there/reworded.txt"],
            moves.Where(move => !move.Contains("twice.txt", StringComparison.Ordinal)));
        Assert.DoesNotContain("moved as it is", diff);
        Assert.DoesNotContain("moved and copied", diff);
        Assert.Equal(1, LinesLike(diff, "+line five of the reworded file"));
        Assert.Equal(1, LinesLike(diff, "-not yet final"));
    }

    [Fact]
    public void An_unchanged_move_is_a_rename_though_other_files_have_the_same_content_and_name()
    {
        var repo = Make(new Dictionary<string, string>
        {
            // One file of this content stays, under the name the moved one takes.
            ["art/logo.png"] = "the logo\n",
            ["old/mark.png"] = "the logo\n",
            // Two files of one content move, and both take the first's name.
            ["a/one.txt"] = "one of two\n",
            ["b/two.txt"] = "one of two\n",
        });
        var next = NewCommit(
            repo,
            repo.Base,
            ("old/mark.png", null),
            ("web/logo.png", "the logo\n"),
            ("a/one.txt", null),
            ("b/two.txt", null),
            ("c/one.txt", "one of two\n"),
            ("d/one.txt", "one of two\n"));

        var diff = repo.R.ReadDiff(repo.Base, next)!;

        Assert.Equal(
            ["rename a/one.txt > c/one.txt", "rename b/two.txt > d/one.txt", "rename old/mark.png > web/logo.png"],
            Moves(diff));
        Assert.DoesNotContain("the logo", diff);
        Assert.DoesNotContain("one of two", diff);
    }

    // ---- PathsChanged

    [Fact]
    public void PathsChanged_lists_how_two_commits_differ_in_ordinal_order_a_rename_as_two_and_throws_for_a_missing_one()
    {
        var repo = Make();
        var next = NewCommit(repo, repo.Base, ("dir/c.txt", "delta\n"), ("added.txt", "fresh\n"), ("b.txt", null));
        var after = NewCommit(repo, next, ("a.txt", "omega\n"));
        var renamed = NewCommit(repo, repo.Base, ("a.txt", null), ("dir/renamed.txt", Files["a.txt"]));
        var changed = NewCommit(repo, repo.Base, ("a.txt", "omega\n"));
        var back = NewCommit(repo, changed, ("a.txt", Files["a.txt"]), ("b.txt", "other\n"));

        Assert.Equal(["added.txt", "b.txt", "dir/c.txt"], repo.R.PathsChanged(repo.Base, next));
        Assert.Equal(["a.txt", "added.txt", "b.txt", "dir/c.txt"], repo.R.PathsChanged(repo.Base, after));
        Assert.Empty(repo.R.PathsChanged(next, next));
        Assert.Equal(["a.txt", "dir/renamed.txt"], repo.R.PathsChanged(repo.Base, renamed));
        Assert.Equal(["b.txt"], repo.R.PathsChanged(repo.Base, back));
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
    public void HasUncommittedChanges_is_false_for_a_clean_checkout_ignored_files_and_a_change_put_back()
    {
        var repo = Make();
        Assert.False(repo.R.HasUncommittedChanges());

        Write(repo.Folder, "debug.log", "noise\n");
        Write(repo.Folder, "build/out.bin", "noise\n");
        Assert.False(repo.R.HasUncommittedChanges());

        Write(repo.Folder, "a.txt", "different\n");
        Write(repo.Folder, "a.txt", Files["a.txt"]);
        Assert.False(repo.R.HasUncommittedChanges());
    }

    [Fact]
    public void UncommittedPaths_is_empty_where_nothing_is_uncommitted_and_agrees_with_HasUncommittedChanges()
    {
        var repo = Make();
        Assert.Empty(repo.R.UncommittedPaths());
        Assert.False(repo.R.HasUncommittedChanges());

        Write(repo.Folder, "debug.log", "noise\n");
        Write(repo.Folder, "build/out.bin", "noise\n");
        Assert.Empty(repo.R.UncommittedPaths());

        CommitInMain(repo, ("a.txt", "committed\n"), ("fresh/new.txt", "new\n"));
        Assert.Empty(repo.R.UncommittedPaths());
        Assert.False(repo.R.HasUncommittedChanges());

        Write(repo.Folder, "fresh/another.txt", "new\n");
        Assert.True(repo.R.HasUncommittedChanges());
        Assert.NotEmpty(repo.R.UncommittedPaths());

        File.Delete(Path.Combine(repo.Folder, "fresh/another.txt"));
        Assert.Equal(repo.R.HasUncommittedChanges(), repo.R.UncommittedPaths().Count > 0);
    }

    [Fact]
    public void UncommittedPaths_lists_changed_deleted_new_and_renamed_files_and_not_folders_in_ordinal_order()
    {
        var repo = Make();

        Write(repo.Folder, "a.txt", "different\n");
        Assert.Equal(["a.txt"], repo.R.UncommittedPaths());

        File.Delete(Path.Combine(repo.Folder, "dir/c.txt"));
        Assert.Equal(["a.txt", "dir/c.txt"], repo.R.UncommittedPaths());

        Write(repo.Folder, "fresh/deeper/new.txt", "new\n");
        Write(repo.Folder, "fresh/other.txt", "other\n");
        Assert.Equal(["a.txt", "dir/c.txt", "fresh/deeper/new.txt", "fresh/other.txt"], repo.R.UncommittedPaths());

        File.Move(Path.Combine(repo.Folder, "b.txt"), Path.Combine(repo.Folder, "renamed.txt"));
        Assert.Equal(["a.txt", "b.txt", "dir/c.txt", "fresh/deeper/new.txt", "fresh/other.txt", "renamed.txt"], repo.R.UncommittedPaths());

        Write(repo.Folder, "Zed.txt", "new\n");
        Write(repo.Folder, "_under.txt", "new\n");
        Assert.Equal(
            ["Zed.txt", "_under.txt", "a.txt", "b.txt", "dir/c.txt", "fresh/deeper/new.txt", "fresh/other.txt", "renamed.txt"],
            repo.R.UncommittedPaths());
    }

    [Fact]
    public void UnderWay_is_null_in_a_clean_checkout_and_says_in_words_what_one_is_in_the_middle_of()
    {
        var repo = Make();
        Assert.Null(repo.R.UnderWay());

        Fixture.LeaveUnderWay(repo.Folder);

        Assert.False(string.IsNullOrWhiteSpace(repo.R.UnderWay()));
        Assert.False(string.IsNullOrWhiteSpace(Fixture.SourceControl.Open(repo.Folder, Author).UnderWay()));
    }
}

/// <summary>Merging, fast forwards, conflicts and the folder every checkout shares.</summary>
public abstract class MergeContractTests : SourceControlContractBase
{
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
    public void Merge_is_null_and_changes_nothing_when_the_commit_is_checked_out_or_already_in()
    {
        var repo = Make();

        Assert.Null(repo.R.Merge(repo.Base, Said("Merge it")));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.False(repo.R.HasUncommittedChanges());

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
    public void Merge_returns_a_reason_and_changes_nothing_for_a_missing_commit_a_local_change_in_its_way_or_one_under_way()
    {
        var repo = Make();
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"));

        var missing = repo.R.Merge("no-such-commit", Said("Merge it"));

        Assert.False(string.IsNullOrWhiteSpace(missing));
        Assert.Equal(repo.Base, repo.R.Head());

        Write(repo.Folder, "a.txt", "local\n");
        var overwriting = repo.R.Merge(theirs, Said("Merge it"));

        Assert.False(string.IsNullOrWhiteSpace(overwriting));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal("local\n", Read(repo.Folder, "a.txt"));

        // The local change is put back, so that only what is under way stands against the merge.
        Write(repo.Folder, "a.txt", Files["a.txt"]);
        Fixture.LeaveUnderWay(repo.Folder);
        var under = repo.R.UnderWay();
        var meanwhile = repo.R.Merge(theirs, Said("Merge it"));

        Assert.False(string.IsNullOrWhiteSpace(meanwhile));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal("alpha\n", Read(repo.Folder, "a.txt"));
        Assert.Equal(under, repo.R.UnderWay());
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
    public void MergeCommits_makes_a_commit_with_the_two_as_parents_or_gives_the_one_ahead_and_moves_nothing()
    {
        var repo = Make();
        var ours = NewCommit(repo, repo.Base, ("a.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("only.txt", "theirs\n"));
        var ahead = NewCommit(repo, ours, ("a.txt", "ahead\n"));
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
        Assert.Equal(ahead, repo.R.MergeCommits(ours, ahead, Said("Merge")));
        Assert.Equal(ahead, repo.R.MergeCommits(ahead, ours, Said("Merge")));
        Assert.Equal(ours, repo.R.MergeCommits(ours, ours, Said("Merge")));
    }

    [Fact]
    public void MergeCommits_gives_null_for_a_conflict_and_throws_for_a_missing_commit()
    {
        var repo = Make();
        var ours = NewCommit(repo, repo.Base, ("a.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"));

        Assert.Null(repo.R.MergeCommits(ours, theirs, Said("Merge the two")));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.False(repo.R.HasUncommittedChanges());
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
    public void MergeMarked_gives_null_where_there_is_no_conflict_to_mark_and_throws_for_a_missing_commit()
    {
        var repo = Make();
        var ours = NewCommit(repo, repo.Base, ("a.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("b.txt", "theirs\n"));
        var ahead = NewCommit(repo, ours, ("a.txt", "ahead\n"));

        Assert.Null(repo.R.MergeMarked(ours, theirs, Said("Merge")));
        Assert.Null(repo.R.MergeMarked(ours, ahead, Said("Merge")));
        Assert.Null(repo.R.MergeMarked(ahead, ours, Said("Merge")));
        Assert.Null(repo.R.MergeMarked(ours, ours, Said("Merge")));
        Fails(() => repo.R.MergeMarked(repo.Base, "0000000000000000000000000000000000000000", Said("Merge")));
    }

    [Fact]
    public void CommitAs_makes_a_commit_of_the_files_given_on_the_parents_in_their_order_and_moves_nothing()
    {
        var repo = Make();
        var one = NewCommit(repo, repo.Base, ("a.txt", "one\n"));
        var two = NewCommit(repo, repo.Base, ("b.txt", "two\n"));
        var files = NewCommit(repo, one, ("new.txt", "new\n"), ("dir/c.txt", null));

        var made = repo.R.CommitAs(files, [two, one], Said("Land it", "With a body."));

        var info = repo.R.Describe(made);
        Assert.Equal([two, one], info.Parents);
        Assert.Equal(Author, info.Author);
        Assert.Equal("salon: [merge] Land it", info.Subject);
        Assert.True(repo.R.Carries(made, Said("Land it", "With a body.")));
        Assert.Empty(repo.R.PathsChanged(files, made));
        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal("alpha\n", Read(repo.Folder, "a.txt"));
        Assert.False(repo.R.HasUncommittedChanges());
        Fails(() => repo.R.CommitAs("no-such-commit", [one], Said("Land it")));
        Fails(() => repo.R.CommitAs(files, [one, "no-such-commit"], Said("Land it")));
    }

    [Fact]
    public void FastForward_moves_the_branch_and_the_checkout_to_the_commit_itself_keeping_a_change_it_does_not_touch()
    {
        var repo = Make();
        var one = NewCommit(repo, repo.Base, ("a.txt", "one\n"));
        var two = NewCommit(repo, one, ("new.txt", "new\n"), ("b.txt", null));
        Write(repo.Folder, "dir/c.txt", "local\n");

        Assert.Null(repo.R.FastForward(two));

        Assert.Equal(two, repo.R.Head());
        Assert.Equal(two, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal(Fixture.FirstBranch, repo.R.CheckedOutBranch());
        Assert.Equal("one\n", Read(repo.Folder, "a.txt"));
        Assert.Equal("new\n", Read(repo.Folder, "new.txt"));
        Assert.False(File.Exists(Path.Combine(repo.Folder, "b.txt")));
        Assert.Equal(["dir/c.txt"], repo.R.UncommittedPaths());
        Assert.Equal("local\n", Read(repo.Folder, "dir/c.txt"));

        Assert.Null(repo.R.FastForward(one));

        Assert.Equal(two, repo.R.Head());
    }

    [Fact]
    public void FastForward_returns_a_reason_and_changes_nothing_for_a_move_that_is_no_fast_forward_or_a_missing_commit()
    {
        var repo = Make();
        var ours = CommitInMain(repo, ("a.txt", "ours\n"));
        var theirs = NewCommit(repo, repo.Base, ("b.txt", "theirs\n"));

        Assert.False(string.IsNullOrWhiteSpace(repo.R.FastForward(theirs)));
        Assert.False(string.IsNullOrWhiteSpace(repo.R.FastForward("no-such-commit")));

        Assert.Equal(ours, repo.R.Head());
        Assert.Equal(ours, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal("beta\n", Read(repo.Folder, "b.txt"));
        Assert.False(repo.R.HasUncommittedChanges());
        Assert.Null(repo.R.UnderWay());
    }

    [Theory]
    [InlineData("a.txt")]
    [InlineData("new.txt")]
    public void FastForward_returns_a_reason_and_keeps_an_uncommitted_change_the_move_would_overwrite(string path)
    {
        var repo = Make();
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"), ("new.txt", "new\n"));
        Write(repo.Folder, path, "local\n");

        Assert.False(string.IsNullOrWhiteSpace(repo.R.FastForward(theirs)));

        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal(repo.Base, repo.R.ResolveBranch(Fixture.FirstBranch));
        Assert.Equal("local\n", Read(repo.Folder, path));
        Assert.Equal([path], repo.R.UncommittedPaths());
    }

    [Fact]
    public void FastForward_is_refused_while_something_is_under_way()
    {
        var repo = Make();
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"));
        Fixture.LeaveUnderWay(repo.Folder);
        var under = repo.R.UnderWay();

        Assert.False(string.IsNullOrWhiteSpace(repo.R.FastForward(theirs)));

        Assert.Equal(repo.Base, repo.R.Head());
        Assert.Equal("alpha\n", Read(repo.Folder, "a.txt"));
        Assert.Equal(under, repo.R.UnderWay());
    }

    [Fact]
    public void Conflicts_names_what_both_changed_apart_or_one_deleted_and_the_other_changed_and_is_empty_for_the_rest()
    {
        var repo = Make();
        var ours = NewCommit(repo, repo.Base, ("a.txt", "ours\n"), ("b.txt", "ours\n"), ("dir/c.txt", "same\n"));
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"), ("b.txt", "theirs\n"), ("dir/c.txt", "same\n"), ("only.txt", "theirs\n"));

        var conflicts = repo.R.Conflicts(ours, theirs);

        Assert.NotNull(conflicts);
        Assert.Equal(["a.txt", "b.txt"], Sorted(conflicts));
        Assert.Equal(["a.txt", "b.txt"], Sorted(repo.R.Conflicts(theirs, ours)!));

        var deleting = NewCommit(repo, repo.Base, ("a.txt", null), ("b.txt", null));
        var changing = NewCommit(repo, repo.Base, ("a.txt", "changed\n"), ("b.txt", null));
        Assert.Equal(["a.txt"], Sorted(repo.R.Conflicts(deleting, changing)!));

        var one = NewCommit(repo, repo.Base, ("a.txt", "ours\n"));
        var apart = NewCommit(repo, repo.Base, ("b.txt", "theirs\n"));
        var ahead = NewCommit(repo, one, ("a.txt", "ahead\n"));
        Assert.Empty(repo.R.Conflicts(one, apart)!);
        Assert.Empty(repo.R.Conflicts(one, one)!);
        Assert.Empty(repo.R.Conflicts(one, ahead)!);
        Assert.Empty(repo.R.Conflicts(ahead, one)!);
        Assert.Empty(repo.R.Conflicts(repo.Base, ahead)!);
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
    public void SharedFolder_is_a_full_path_that_exists_and_is_one_place_for_the_main_checkout_and_every_copy()
    {
        var repo = Make();
        Assert.True(Path.IsPathRooted(repo.R.SharedFolder));
        Assert.True(Directory.Exists(repo.R.SharedFolder));
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        var fromCopy = Fixture.SourceControl.Open(copy.Folder, Author);

        AssertSamePath(repo.R.SharedFolder, fromCopy.SharedFolder);

        Write(repo.R.SharedFolder, "state/marker.txt", "kept\n");
        Assert.Equal("kept\n", Read(fromCopy.SharedFolder, "state/marker.txt"));
    }

    [Fact]
    public void SharedFolder_keeps_its_files_through_a_merge_and_a_removed_copy_and_none_of_them_is_of_the_checkout()
    {
        var repo = Make();
        Write(repo.R.SharedFolder, "marker.txt", "kept\n");
        Assert.False(repo.R.HasUncommittedChanges());
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Assert.Empty(repo.R.ChangedPaths(copy));
        var theirs = NewCommit(repo, repo.Base, ("a.txt", "theirs\n"));

        Assert.Null(repo.R.Merge(theirs, Said("Merge it")));
        repo.R.RemoveWorkingCopy(copy.Folder);

        Assert.Equal("kept\n", Read(repo.R.SharedFolder, "marker.txt"));
        Assert.Equal("kept\n", Read(Fixture.SourceControl.Open(repo.Folder, Author).SharedFolder, "marker.txt"));
    }
}

/// <summary>Working copies, and what is changed, put back and committed in them.</summary>
public abstract class WorkingCopyContractTests : SourceControlContractBase
{
    // ---- Working copies

    [Fact]
    public void AddWorkingCopy_writes_the_commits_files_into_a_folder_it_makes_or_finds_empty()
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

        var empty = Fixture.NewFolder("wc");
        Directory.CreateDirectory(empty);
        var second = repo.R.AddWorkingCopy(empty, repo.Base);
        Assert.Equal("alpha\n", Read(second.Folder, "a.txt"));
    }

    [Fact]
    public void AddWorkingCopy_throws_for_a_taken_folder_leaving_what_is_there_and_for_a_missing_commit()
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
    public void ChangedPaths_lists_changed_deleted_new_and_renamed_files_with_forward_slashes_and_none_of_the_same_content()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Assert.Empty(repo.R.ChangedPaths(copy));
        Write(copy.Folder, "a.txt", Files["a.txt"]);
        Assert.Empty(repo.R.ChangedPaths(copy));
        Write(copy.Folder, "a.txt", "different\n");
        File.Delete(Path.Combine(copy.Folder, "b.txt"));
        Write(copy.Folder, "new.txt", "new\n");
        Write(copy.Folder, "dir/deeper/new.txt", "new\n");

        var changed = repo.R.ChangedPaths(copy);

        Assert.Equal(["a.txt", "b.txt", "dir/deeper/new.txt", "new.txt"], Sorted(changed));

        File.Move(Path.Combine(copy.Folder, "dir/c.txt"), Path.Combine(copy.Folder, "renamed.txt"));
        Assert.Equal(["a.txt", "b.txt", "dir/c.txt", "dir/deeper/new.txt", "new.txt", "renamed.txt"], Sorted(repo.R.ChangedPaths(copy)));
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

    // ---- Renames of nothing but case. They are one only where the file system takes two cases of a name for one.

    private bool IgnoresCase()
    {
        var folder = Fixture.NewFolder("case");
        Write(folder, "name", "");
        return File.Exists(Path.Combine(folder, "NAME"));
    }

    /// <summary>The files of a working copy, under the names its folders list, which <see cref="File.Exists"/> would not tell apart.</summary>
    private static List<string> Listed(string folder) => Sorted(Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
        .Select(file => Path.GetRelativePath(folder, file).Replace('\\', '/'))
        .Where(path => path != ".git"));

    // Through a third name, as a folder cannot be moved to its own name in other case.
    private static void Recase(string folder, string from, string to)
    {
        var (source, aside) = (Path.Combine(folder, from), Path.Combine(folder, "aside"));
        if (Directory.Exists(source))
        {
            Directory.Move(source, aside);
            Directory.Move(aside, Path.Combine(folder, to));
        }
        else
        {
            File.Move(source, aside);
            File.Move(aside, Path.Combine(folder, to));
        }
    }

    private Repo MakeForRecasing() => Make(new Dictionary<string, string>(Files) { ["dir/deeper/d.txt"] = "delta\n", ["é.txt"] = "accent\n" });

    [Theory]
    [InlineData("a.txt", "A.txt", false)]
    [InlineData("a.txt", "A.txt", true)]
    [InlineData("é.txt", "É.txt", false)]
    [InlineData("é.txt", "É.txt", true)]
    [InlineData("dir", "Dir", false)]
    [InlineData("dir", "Dir", true)]
    public void ChangedPaths_lists_both_paths_of_a_rename_only_of_case(string from, string to, bool changed)
    {
        if (!IgnoresCase())
        {
            return;
        }

        var repo = MakeForRecasing();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        string[] renamed = from == "dir" ? ["dir/c.txt", "dir/deeper/d.txt"] : [from];

        Recase(copy.Folder, from, to);
        if (changed)
        {
            Write(copy.Folder, to + renamed[0][from.Length..], "changed\n");
        }

        Assert.Equal(Sorted([.. renamed, .. renamed.Select(path => to + path[from.Length..])]), Sorted(repo.R.ChangedPaths(copy)));
    }

    [Theory]
    [InlineData("a.txt", "A.txt", "a.txt A.txt")]
    [InlineData("a.txt", "A.txt", "a.txt")]
    [InlineData("a.txt", "A.txt", "A.txt")]
    [InlineData("é.txt", "É.txt", "é.txt É.txt")]
    [InlineData("é.txt", "É.txt", "é.txt")]
    [InlineData("é.txt", "É.txt", "É.txt")]
    [InlineData("dir", "Dir", "dir/c.txt Dir/c.txt dir/deeper/d.txt Dir/deeper/d.txt")]
    [InlineData("dir", "Dir", "dir/c.txt")]
    [InlineData("dir", "Dir", "Dir/c.txt")]
    public void PutBack_given_either_path_of_a_rename_only_of_case_restores_the_old_name_and_leaves_the_rest(string from, string to, string given)
    {
        if (!IgnoresCase())
        {
            return;
        }

        var repo = MakeForRecasing();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        var before = Listed(copy.Folder);
        var file = from == "dir" ? "dir/c.txt" : from;
        var committed = Read(copy.Folder, file);
        Recase(copy.Folder, from, to);
        Write(copy.Folder, to + file[from.Length..], "changed\n");
        Write(copy.Folder, "kept.txt", "kept\n");

        repo.R.PutBack(copy, given.Split(' '));

        Assert.Equal(Sorted([.. before, "kept.txt"]), Listed(copy.Folder));
        Assert.Equal(committed, Read(copy.Folder, file));
        Assert.Equal(["kept.txt"], repo.R.ChangedPaths(copy));
    }

    // The other file of a renamed folder is not given, so its content is another change.
    [Fact]
    public void PutBack_of_one_file_under_a_folder_renamed_only_by_case_leaves_the_content_of_the_others()
    {
        if (!IgnoresCase())
        {
            return;
        }

        var repo = MakeForRecasing();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        var before = Listed(copy.Folder);
        Recase(copy.Folder, "dir", "Dir");
        Write(copy.Folder, "Dir/deeper/d.txt", "changed\n");

        repo.R.PutBack(copy, ["Dir/c.txt"]);

        Assert.Equal(before, Listed(copy.Folder));
        Assert.Equal("changed\n", Read(copy.Folder, "dir/deeper/d.txt"));
        Assert.Equal(["dir/deeper/d.txt"], repo.R.ChangedPaths(copy));
    }

    // The new name is one an ignore rule covers, so only the rename says that it is the committed file.
    [Fact]
    public void A_committed_file_an_ignore_rule_covers_is_listed_put_back_and_committed_under_its_other_case()
    {
        if (!IgnoresCase())
        {
            return;
        }

        var repo = Make();
        var first = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(first.Folder, "kept.log", "kept\n");
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.R.CommitFile(first, "kept.log", Said("kept")));
        var before = Listed(copy.Folder);
        Recase(copy.Folder, "kept.log", "Kept.log");

        Assert.Equal(["Kept.log", "kept.log"], Sorted(repo.R.ChangedPaths(copy)));
        Assert.Empty(repo.R.IgnoredFiles(copy));
        repo.R.PutBack(copy, ["Kept.log"]);
        Assert.Equal(before, Listed(copy.Folder));

        Recase(copy.Folder, "kept.log", "Kept.log");
        var commit = repo.R.CommitAll(copy, Said("renamed"))!;
        Assert.Contains("Kept.log", repo.R.ListFilesUnder(commit, ""));
        Assert.DoesNotContain("kept.log", repo.R.ListFilesUnder(commit, ""));
    }

    [Theory]
    [InlineData("two.txt", "Two.txt")]
    [InlineData("two/a.txt", "Two/b.txt")]
    public void Names_a_commit_holds_in_two_cases_are_not_taken_for_a_rename(string one, string other)
    {
        var repo = Make();
        var both = repo.R.MergeCommits(NewCommit(repo, repo.Base, (one, "two\n")), NewCommit(repo, repo.Base, (other, "two\n")), Said("both"))!;
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), both);

        Assert.Empty(repo.R.ChangedPaths(copy));
        Write(copy.Folder, "new.txt", "new\n");
        var commit = repo.R.CommitAll(copy, Said("new"))!;

        Assert.Contains(one, repo.R.ListFilesUnder(commit, ""));
        Assert.Contains(other, repo.R.ListFilesUnder(commit, ""));
    }

    [Fact]
    public void IgnoredFiles_lists_what_ChangedPaths_leaves_out_and_is_empty_where_nothing_is_ignored()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "new.txt", "new\n");
        Assert.Empty(repo.R.IgnoredFiles(copy));

        Write(copy.Folder, "debug.log", "noise\n");
        Write(copy.Folder, "dir/inner.log", "noise\n");
        Write(copy.Folder, "build/out.bin", "noise\n");

        Assert.Equal(["new.txt"], repo.R.ChangedPaths(copy));
        Assert.Equal(["build/out.bin", "debug.log", "dir/inner.log"], Sorted(repo.R.IgnoredFiles(copy)));
    }

    [Fact]
    public void WouldIgnore_names_the_paths_a_file_written_there_would_be_ignored_at_and_none_the_commit_holds()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Assert.Empty(repo.R.WouldIgnore(copy, []));
        Assert.Empty(repo.R.WouldIgnore(copy, ["new.txt", "dir/new.txt", "no/such/folder/new.txt"]));

        Assert.Equal(
            ["café.log", "no/such/build/out.bin", "no/such/folder/[id].log"],
            Sorted(repo.R.WouldIgnore(copy, ["new.txt", "no/such/folder/[id].log", "no/such/build/out.bin", "café.log", "a.txt"])));

        // More paths than one command line is given.
        var many = Enumerable.Range(1, 200).Select(i => $"made/{i:000}.log").ToList();
        Assert.Equal(many, Sorted(repo.R.WouldIgnore(copy, many)));

        // A commit holds this one in spite of the rules, so writing it anew is kept.
        Write(copy.Folder, "kept.log", "kept\n");
        repo.R.CommitFile(copy, "kept.log", Said("kept in spite of the rules"));
        File.Delete(Path.Combine(copy.Folder, "kept.log"));
        Assert.Equal(["other.log"], repo.R.WouldIgnore(copy, ["kept.log", "other.log"]));
    }

    [Fact]
    public void CommitAll_commits_changed_deleted_and_new_files_and_no_ignored_one_by_the_author()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "a.txt", "different\n");
        File.Delete(Path.Combine(copy.Folder, "b.txt"));
        Write(copy.Folder, "dir/new.txt", "new\n");
        Write(copy.Folder, "debug.log", "noise\n");
        Write(copy.Folder, "build/out.bin", "noise\n");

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
        Assert.False(repo.R.FileExistsAt(id, "debug.log"));
        Assert.False(repo.R.FileExistsAt(id, "build"));
        Assert.Equal(["build/out.bin", "debug.log"], Sorted(repo.R.IgnoredFiles(copy)));
    }

    [Fact]
    public void CommitAll_is_null_when_nothing_changed_and_builds_on_the_commit_before_when_something_did()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);

        Assert.Null(repo.R.CommitAll(copy, Said("Nothing")));

        Write(copy.Folder, "debug.log", "only ignored\n");
        Assert.Null(repo.R.CommitAll(copy, Said("Nothing")));
        Assert.Empty(repo.R.ChangedPaths(copy));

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
    public void CommitFile_commits_that_file_alone_and_a_second_commit_builds_on_the_first()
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

        var one = repo.R.CommitFile(copy, "a.txt", Said("One"));
        Write(copy.Folder, "b.txt", "two\n");
        var two = repo.R.CommitFile(copy, "b.txt", Said("Two"));

        Assert.Equal([one], repo.R.Describe(two).Parents);
        Assert.Equal("one\n", repo.R.ReadFileAt(two, "a.txt"));
        Assert.Equal("two\n", repo.R.ReadFileAt(two, "b.txt"));
        Assert.Empty(repo.R.ChangedPaths(copy));
    }

    [Fact]
    public void CommitFile_commits_a_file_an_ignore_rule_covers_and_throws_making_nothing_for_a_missing_one()
    {
        var repo = Make();
        var copy = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);
        Write(copy.Folder, "kept.log", "wanted\n");
        Write(copy.Folder, "build/out.bin", "other\n");

        var id = repo.R.CommitFile(copy, "kept.log", Said("Keep the log"));

        Assert.Equal("wanted\n", repo.R.ReadFileAt(id, "kept.log"));
        Assert.False(repo.R.FileExistsAt(id, "build"));
        Assert.Empty(repo.R.ChangedPaths(copy));

        Write(copy.Folder, "a.txt", "one\n");

        Fails(() => repo.R.CommitFile(copy, "missing.txt", Said("Nothing")));

        Assert.Equal(["a.txt"], repo.R.ChangedPaths(copy));
        Assert.NotNull(repo.R.CommitAll(copy, Said("Now all")));
    }

    [Fact]
    public void RemoveWorkingCopy_deletes_the_folder_with_what_is_in_it_and_it_can_be_a_copy_again()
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

        var again = repo.R.AddWorkingCopy(copy.Folder, repo.Base);
        Assert.Equal("alpha\n", Read(again.Folder, "a.txt"));
        Assert.Empty(repo.R.ChangedPaths(again));
    }

    [Fact]
    public void RemoveWorkingCopy_removes_only_the_copy_named_and_does_not_throw_for_one_that_is_not_there()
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

        Directory.Delete(two.Folder, true);
        repo.R.RemoveWorkingCopy(two.Folder);
        repo.R.RemoveWorkingCopy(two.Folder);
        repo.R.RemoveWorkingCopy(Fixture.NewFolder("never-made"));
    }

    [Fact]
    public void RemoveWorkingCopiesUnder_removes_each_copy_and_the_folder_which_can_hold_copies_again()
    {
        var repo = Make();
        var under = Fixture.NewFolder("under");
        var one = repo.R.AddWorkingCopy(Path.Combine(under, "one"), repo.Base);
        var two = repo.R.AddWorkingCopy(Path.Combine(under, "two"), repo.Base);
        Write(under, "loose.txt", "loose\n");
        var elsewhere = repo.R.AddWorkingCopy(Fixture.NewFolder("wc"), repo.Base);

        repo.R.RemoveWorkingCopiesUnder(Fixture.NewFolder("never-made"));
        Assert.True(Directory.Exists(elsewhere.Folder));
        Assert.Empty(repo.R.ChangedPaths(elsewhere));

        repo.R.RemoveWorkingCopiesUnder(under);

        Assert.False(Directory.Exists(one.Folder));
        Assert.False(Directory.Exists(two.Folder));
        Assert.False(Directory.Exists(under));
        Assert.True(Directory.Exists(elsewhere.Folder));
        Assert.Equal("alpha\n", Read(repo.Folder, "a.txt"));
        Assert.Empty(repo.R.ChangedPaths(elsewhere));
        Fails(() => Fixture.SourceControl.Open(one.Folder, Author));

        // A copy whose folder was deleted by hand does not keep its place either.
        repo.R.AddWorkingCopy(Path.Combine(under, "one"), repo.Base);
        Directory.Delete(Path.Combine(under, "one"), true);
        repo.R.RemoveWorkingCopiesUnder(under);
        var again = repo.R.AddWorkingCopy(Path.Combine(under, "one"), repo.Base);

        Assert.Equal("alpha\n", Read(again.Folder, "a.txt"));
    }
}
