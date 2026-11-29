using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>The operations the simulation offers beyond its contract, for putting a repository in an awkward state or asking what it holds.</summary>
public class SimulatedScenarioTests
{
    private static string Change(SimulatedTestRepo repo, string path, string text, string message)
    {
        repo.Write(path, text);
        repo.Commit(message);
        return repo.Head();
    }

    /// <summary>A branch "other" and main that both changed the readme, main checked out.</summary>
    private static (string Main, string Other) Diverged(SimulatedTestRepo repo)
    {
        repo.CreateBranch("other");
        repo.CheckOutBranch("other");
        var other = Change(repo, "README.md", "the other way\n", "other readme");
        repo.CheckOutBranch("main");
        var main = Change(repo, "README.md", "on main\n", "main readme");
        return (main, other);
    }

    [Fact]
    public void Detaching_the_head_leaves_no_branch_checked_out_and_the_head_at_the_commit()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.Head();
        var second = Change(repo, "src/two.txt", "two\n", "second");

        repo.DetachHead(first);

        Assert.Null(repo.CheckedOutBranch());
        Assert.Equal(first, repo.Head());
        Assert.False(File.Exists(Path.Combine(repo.Root, "src", "two.txt")));
        Assert.Equal(second, repo.Rev("main"));
    }

    [Fact]
    public void Detaching_at_no_commit_stays_where_the_head_is_and_a_commit_made_there_moves_no_branch()
    {
        using var repo = new SimulatedTestRepo();
        var main = repo.Head();

        repo.DetachHead();
        var made = Change(repo, "src/two.txt", "two\n", "on no branch");

        Assert.Null(repo.CheckedOutBranch());
        Assert.Equal(made, repo.Head());
        Assert.Equal(main, repo.Rev("main"));
    }

    [Fact]
    public void Detaching_at_a_commit_that_is_not_there_is_refused_and_changes_nothing()
    {
        using var repo = new SimulatedTestRepo();
        var before = repo.TakeSnapshot();

        Assert.Throws<SourceControlException>(() => repo.DetachHead("0123456789abcdef0123456789abcdef01234567"));

        Assert.Equal(before, repo.TakeSnapshot());
        Assert.Equal("main", repo.CheckedOutBranch());
    }

    [Fact]
    public void Checking_a_branch_out_again_puts_the_branch_and_its_files_back()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.Head();
        var second = Change(repo, "src/two.txt", "two\n", "second");
        repo.DetachHead(first);

        repo.CheckOutBranch("main");

        Assert.Equal("main", repo.CheckedOutBranch());
        Assert.Equal(second, repo.Head());
        Assert.True(File.Exists(Path.Combine(repo.Root, "src", "two.txt")));
    }

    [Fact]
    public void Checking_out_a_branch_that_is_not_there_is_refused_and_a_change_that_would_be_lost_holds_it()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.Head();
        Change(repo, "src/two.txt", "two\n", "second");
        repo.DetachHead(first);
        repo.Write("src/two.txt", "mine\n");
        var before = repo.TakeSnapshot();

        Assert.Throws<SourceControlException>(() => repo.CheckOutBranch("nothing"));
        Assert.Throws<SourceControlException>(() => repo.CheckOutBranch("main"));

        Assert.Equal(before, repo.TakeSnapshot());
        Assert.Null(repo.CheckedOutBranch());
    }

    [Fact]
    public void Starting_a_branch_makes_it_at_the_head_and_checks_it_out()
    {
        using var repo = new SimulatedTestRepo();
        var head = repo.Head();

        repo.StartBranch("elsewhere");

        Assert.Equal("elsewhere", repo.CheckedOutBranch());
        Assert.Equal(head, repo.Rev("elsewhere"));
        Assert.Throws<SourceControlException>(() => repo.StartBranch("elsewhere"));
    }

    [Fact]
    public void Moving_a_branch_sets_it_without_an_expected_commit_and_the_checked_out_head_follows()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.Head();
        var second = Change(repo, "src/two.txt", "two\n", "second");
        repo.CreateBranchAt("side", first);

        repo.MoveBranch("side", second);
        repo.MoveBranch("main", first);

        Assert.Equal(second, repo.Rev("side"));
        Assert.Equal(first, repo.Head());
        Assert.Equal("main", repo.CheckedOutBranch());
    }

    [Fact]
    public void Moving_a_branch_that_is_not_there_or_to_a_commit_that_is_not_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var head = repo.Head();
        var before = repo.TakeSnapshot();

        Assert.Throws<SourceControlException>(() => repo.MoveBranch("nothing", head));
        Assert.Throws<SourceControlException>(() => repo.MoveBranch("main", "0123456789abcdef0123456789abcdef01234567"));

        Assert.Equal(before, repo.TakeSnapshot());
    }

    [Fact]
    public void Restoring_a_path_makes_it_equal_to_the_heads_and_leaves_other_changes()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("README.md", "scribbled\n");
        repo.Write("src/existing.txt", "scribbled too\n");

        repo.RestoreFromHead("README.md");

        Assert.Equal("readme\n", File.ReadAllText(Path.Combine(repo.Root, "README.md")));
        Assert.Equal(["src/existing.txt"], repo.ChangedPaths());

        repo.RestoreFromHead(".");

        Assert.Empty(repo.ChangedPaths());
        Assert.False(repo.HasChanges());
    }

    [Fact]
    public void Restoring_a_path_the_head_does_not_hold_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("src/new.txt", "new\n");
        var before = repo.TakeSnapshot();

        Assert.Throws<SourceControlException>(() => repo.RestoreFromHead("src/new.txt"));

        Assert.Equal(before, repo.TakeSnapshot());
    }

    [Fact]
    public void A_snapshot_taken_twice_with_nothing_between_is_equal_and_differs_after_each_kind_of_change()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.TakeSnapshot();
        Assert.Equal(first, repo.TakeSnapshot());

        repo.Write("README.md", "changed\n");
        var edited = repo.TakeSnapshot();
        Assert.NotEqual(first, edited);

        Change(repo, "README.md", "changed again\n", "a commit");
        var committed = repo.TakeSnapshot();
        Assert.NotEqual(edited, committed);

        repo.CreateBranch("side");
        var branched = repo.TakeSnapshot();
        Assert.NotEqual(committed, branched);

        repo.TagAt("mark", repo.Head());
        var tagged = repo.TakeSnapshot();
        Assert.NotEqual(branched, tagged);

        repo.DetachHead();
        Assert.NotEqual(tagged, repo.TakeSnapshot());
    }

    [Fact]
    public void A_snapshot_does_not_change_the_repository_and_sees_a_file_outside_what_is_tracked()
    {
        using var repo = new SimulatedTestRepo();
        var head = repo.Head();
        var first = repo.TakeSnapshot();

        repo.Write("docs/salon/tasks/x/events.jsonl", "{}\n");

        Assert.NotEqual(first, repo.TakeSnapshot());
        Assert.Equal(head, repo.Head());
    }

    [Fact]
    public void A_conflicted_merge_left_under_way_shows_its_paths_and_holds_the_contracts_merge()
    {
        using var repo = new SimulatedTestRepo();
        var (main, other) = Diverged(repo);
        Assert.Null(repo.UnderWay());
        Assert.Empty(repo.UnmergedPaths());

        var unmerged = repo.LeaveConflictedMerge("other");

        Assert.Equal(["README.md"], unmerged);
        Assert.Equal(["README.md"], repo.UnmergedPaths());
        Assert.Equal("a merge", repo.UnderWay());
        Assert.Equal(main, repo.Head());
        Assert.Equal("main", repo.CheckedOutBranch());
        Assert.Contains("<<<<<<<", File.ReadAllText(Path.Combine(repo.Root, "README.md")));
        Assert.True(repo.HasChanges());

        var held = Record.Exception(() => repo.MergeByHand("other"));
        Assert.Contains("middle of something", held!.Message);
        Assert.Equal(main, repo.Head());
        Assert.NotEqual(other, repo.Head());
    }

    [Fact]
    public void A_conflicted_merge_can_be_named_for_another_operation_and_is_refused_when_clean_or_when_one_is_under_way()
    {
        using var repo = new SimulatedTestRepo();
        repo.CreateBranchAt("clean", repo.Head());
        Diverged(repo);
        var before = repo.TakeSnapshot();

        Assert.Throws<SourceControlException>(() => repo.LeaveConflictedMerge("clean"));
        Assert.Throws<SourceControlException>(() => repo.LeaveConflictedMerge("nothing"));
        Assert.Equal(before, repo.TakeSnapshot());

        repo.LeaveConflictedMerge("other", "a cherry-pick");
        Assert.Equal("a cherry-pick", repo.UnderWay());
        var under = repo.TakeSnapshot();

        Assert.Throws<SourceControlException>(() => repo.LeaveConflictedMerge("other"));
        Assert.Equal(under, repo.TakeSnapshot());
    }

    [Fact]
    public void Marking_something_under_way_leaves_no_unmerged_paths()
    {
        using var repo = new SimulatedTestRepo();

        repo.MarkUnderWay("a rebase");

        Assert.Equal("a rebase", repo.UnderWay());
        Assert.Empty(repo.UnmergedPaths());
    }

    [Fact]
    public void A_refused_merge_leaves_a_snapshot_equal()
    {
        using var repo = new SimulatedTestRepo();
        Diverged(repo);
        var before = repo.TakeSnapshot();

        var refused = Record.Exception(() => repo.MergeByHand("other"));

        Assert.Contains("conflicts in README.md", refused!.Message);
        Assert.Equal(before, repo.TakeSnapshot());
    }

    [Fact]
    public void A_tag_has_an_id_and_one_that_is_not_there_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var head = repo.Head();
        var name = repo.TagAt("v1", head);

        Assert.Equal(head, repo.TagId(name));
        Assert.Throws<SourceControlException>(() => repo.TagId("nothing"));
    }

    [Fact]
    public void A_file_in_a_commit_has_an_id_that_is_equal_for_equal_text_and_a_missing_file_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.Head();
        Change(repo, "README.md", "other\n", "readme");
        var second = repo.Head();

        Assert.Equal(repo.FileId(first, "src/existing.txt"), repo.FileId(second, "src/existing.txt"));
        Assert.NotEqual(repo.FileId(first, "README.md"), repo.FileId(second, "README.md"));
        Assert.Equal(repo.FileId("main", "README.md"), repo.FileId(second, "README.md"));
        Assert.Throws<SourceControlException>(() => repo.FileId(first, "nothing.txt"));
        Assert.Throws<InvalidOperationException>(() => repo.FileId("nothing", "README.md"));
    }

    [Fact]
    public void The_files_a_commit_changed_are_listed_against_its_first_parent()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.Head();
        repo.Write("src/new.txt", "new\n");
        repo.Write("README.md", "changed\n");
        File.Delete(Path.Combine(repo.Root, "src", "existing.txt"));
        repo.Commit("second");
        var second = repo.Head();

        Assert.Equal(["README.md", "src/existing.txt", "src/new.txt"], repo.ChangedIn(second));
        Assert.Contains("src/existing.txt", repo.ChangedIn(first));
        Assert.Throws<InvalidOperationException>(() => repo.ChangedIn("nothing"));
    }

    [Fact]
    public void Commits_are_counted_behind_a_commit_and_beyond_another()
    {
        using var repo = new SimulatedTestRepo();
        repo.CreateBranch("side");
        Change(repo, "src/a.txt", "a\n", "a");
        Change(repo, "src/b.txt", "b\n", "b");

        Assert.Equal(3, repo.CommitCount("main"));
        Assert.Equal(1, repo.CommitCount("side"));
        Assert.Equal(2, repo.CommitCount("main", notIn: "side"));
        Assert.Equal(0, repo.CommitCount("side", notIn: "main"));
        Assert.Throws<InvalidOperationException>(() => repo.CommitCount("nothing"));
    }

    [Fact]
    public void The_subjects_between_two_commits_are_those_the_first_lacks_newest_first()
    {
        using var repo = new SimulatedTestRepo();
        repo.CreateBranch("side");
        Change(repo, "src/a.txt", "a\n", "a");
        Change(repo, "src/b.txt", "b\n", "b");

        Assert.Equal(["b", "a"], repo.SubjectsBetween("side", "main"));
        Assert.Empty(repo.SubjectsBetween("main", "side"));
        Assert.Empty(repo.SubjectsBetween("main", "main"));
        Assert.Throws<InvalidOperationException>(() => repo.SubjectsBetween("nothing", "main"));
    }

    [Fact]
    public void A_branchs_files_are_listed_in_order()
    {
        using var repo = new SimulatedTestRepo();
        Change(repo, "src/a.txt", "a\n", "a");

        var files = repo.FilesOf("main");

        Assert.Equal(["README.md", "docs/salon/salon.json", "src/a.txt", "src/existing.txt"], files);
        Assert.DoesNotContain("src/a.txt", repo.FilesOf(repo.Before("main")));
        Assert.Throws<InvalidOperationException>(() => repo.FilesOf("nothing"));
    }

    [Fact]
    public void A_commit_made_by_hand_has_the_given_files_and_parent_and_moves_no_branch()
    {
        using var repo = new SimulatedTestRepo();
        var head = repo.Head();
        var before = repo.TakeSnapshot();

        var made = repo.MakeCommit("main", new Dictionary<string, string?> { ["src/new.txt"] = "new\n", ["README.md"] = null }, "by hand");

        Assert.Equal([head], repo.Parents(made));
        Assert.Equal("by hand", repo.SubjectOf(made));
        Assert.Equal(["src/existing.txt", "src/new.txt"], repo.FilesOf(made).Where(f => !f.StartsWith("docs", StringComparison.Ordinal)));
        Assert.Equal(["README.md", "src/new.txt"], repo.ChangedIn(made));
        Assert.Equal("test <test@localhost>", repo.AuthorOf(made));
        Assert.Equal(before.Text, repo.TakeSnapshot().Text);
        Assert.Equal(head, repo.Head());

        var same = repo.MakeCommit("main", new Dictionary<string, string?>(), "same files");
        Assert.NotEqual(made, same);
        Assert.Empty(repo.ChangedIn(same));
        Assert.Throws<InvalidOperationException>(() => repo.MakeCommit("nothing", new Dictionary<string, string?>(), "x"));
    }

    [Fact]
    public void A_commit_made_by_hand_can_be_given_to_a_branch_and_merged()
    {
        using var repo = new SimulatedTestRepo();
        var made = repo.MakeCommit("main", new Dictionary<string, string?> { ["src/new.txt"] = "new\n" }, "by hand");
        repo.CreateBranchAt("built", made);

        repo.MergeByHand("built");

        Assert.Equal(made, repo.Head());
        Assert.True(File.Exists(Path.Combine(repo.Root, "src", "new.txt")));
        Assert.Throws<SourceControlException>(() => repo.MergeByHand("nothing"));
    }

    [Fact]
    public void A_merge_by_hand_that_cannot_be_made_throws_with_the_reason()
    {
        using var repo = new SimulatedTestRepo();
        var head = repo.Head();
        repo.CreateBranchAt("side", head);
        repo.CheckOutBranch("side");
        Change(repo, "src/a.txt", "a\n", "a");
        repo.CheckOutBranch("main");
        repo.Write("src/a.txt", "mine\n");

        var refused = Record.Exception(() => repo.MergeByHand("side"));

        Assert.Contains("would be overwritten", refused!.Message);
        Assert.Equal(head, repo.Head());
    }

    [Fact]
    public void A_merge_by_hand_on_no_branch_moves_the_head_only()
    {
        using var repo = new SimulatedTestRepo();
        var main = repo.Head();
        var made = repo.MakeCommit("main", new Dictionary<string, string?> { ["src/new.txt"] = "new\n" }, "by hand");
        repo.CreateBranchAt("built", made);
        repo.DetachHead();

        repo.MergeByHand("built");

        Assert.Null(repo.CheckedOutBranch());
        Assert.Equal(made, repo.Head());
        Assert.Equal(main, repo.Rev("main"));
    }

    [Fact]
    public void Committing_one_path_leaves_other_changes_and_nothing_changed_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("src/a.txt", "a\n");
        repo.Write("README.md", "changed\n");

        var made = repo.CommitPath("src/a.txt", "only a");

        Assert.Equal(["src/a.txt"], repo.ChangedIn(made));
        Assert.Equal(["README.md"], repo.ChangedPaths());
        Assert.Throws<SourceControlException>(() => repo.CommitPath("src/a.txt", "again"));
    }

    [Fact]
    public void Names_are_turned_into_commits_and_parents_and_ancestors_are_answered()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.Head();
        var second = Change(repo, "src/a.txt", "a\n", "a");
        repo.TagAt("mark", first);

        Assert.Equal(second, repo.Resolve("HEAD"));
        Assert.Equal(first, repo.Resolve("mark"));
        Assert.Equal(first, repo.Before("main"));
        Assert.True(repo.IsAncestor("mark", "main"));
        Assert.False(repo.IsAncestor("main", "mark"));
        Assert.Throws<InvalidOperationException>(() => repo.Resolve("nothing"));
    }

    [Fact]
    public void The_difference_between_commits_is_given_as_text_and_written_to_a_file()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.Head();
        Change(repo, "src/a.txt", "a\n", "a");
        var file = Path.Combine(repo.Root, "diff.out");

        var diff = repo.Diff(first, "main");
        repo.WriteDiff(first, "main", file);

        Assert.Contains("+a", diff);
        Assert.Equal(diff, File.ReadAllText(file));
    }

    [Fact]
    public void The_user_name_is_set_and_may_be_empty()
    {
        using var repo = new SimulatedTestRepo();

        repo.ConfigureUserName("someone");
        Assert.Equal("someone", repo.UserName());

        repo.ConfigureUserName("");
        Assert.Equal("", repo.UserName());
    }
}
