using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>What the simulation must do beyond its contract, so that the tests that use it do not pass for nothing.</summary>
public class SimulatedScenarioTests
{
    private static string Change(SimulatedTestRepo repo, string path, string text, string message)
    {
        repo.Write(path, text);
        repo.Commit(message);
        return repo.Head();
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
        var detached = repo.TakeSnapshot();
        Assert.NotEqual(tagged, detached);

        repo.Write("docs/salon/tasks/x/events.jsonl", "{}\n");
        Assert.NotEqual(detached, repo.TakeSnapshot());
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
}
