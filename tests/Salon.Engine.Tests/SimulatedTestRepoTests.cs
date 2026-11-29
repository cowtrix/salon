using Salon.Core;

namespace Salon.Engine.Tests;

/// <summary>The helper itself, with no Driver: nothing here starts a process.</summary>
public class SimulatedTestRepoTests
{
    [Fact]
    public void The_repository_is_made_with_the_first_commit_on_main()
    {
        using var repo = new SimulatedTestRepo();

        Assert.True(Directory.Exists(repo.Root));
        Assert.Equal("readme\n", File.ReadAllText(Path.Combine(repo.Root, "README.md")));
        Assert.True(repo.BranchHas("main", "src/existing.txt"));
        Assert.True(repo.BranchHas("main", SalonConfig.RelativePath));
        Assert.Equal("existing", repo.Show("main", "src/existing.txt"));
        Assert.Empty(repo.SalonBranches());
        Assert.Empty(repo.Tags());
        Assert.Empty(repo.Status());
        Assert.Equal(0, repo.WorkingCopyCount());
        Assert.False(string.IsNullOrEmpty(repo.Head()));
    }

    [Fact]
    public void The_default_build_check_needs_no_git()
    {
        Assert.Equal("echo ok", SimulatedTestRepo.DefaultConfig.Checks["build"]);
        Assert.Contains("ok.txt", SimulatedTestRepo.DefaultConfig.Checks["test"]);
    }

    [Fact]
    public void Write_Status_and_Commit_agree()
    {
        using var repo = new SimulatedTestRepo();
        var head = repo.Head();

        repo.Write("src/new.txt", "new");
        repo.Write("README.md", "changed\n");
        File.Delete(Path.Combine(repo.Root, "src", "existing.txt"));

        Assert.Equal([" M README.md", " D src/existing.txt", "?? src/new.txt"], repo.Status());
        Assert.Equal(repo.Status(), repo.StatusBesidesCatalogue());

        repo.Commit("change");

        Assert.Empty(repo.Status());
        Assert.NotEqual(head, repo.Head());
        Assert.True(repo.BranchHas("main", "src/new.txt"));
        Assert.False(repo.BranchHas("main", "src/existing.txt"));
        Assert.Equal("changed", repo.Show("main", "README.md"));
    }

    [Fact]
    public void Commit_of_nothing_throws()
    {
        using var repo = new SimulatedTestRepo();

        Assert.Throws<Salon.SourceControl.SourceControlException>(() => repo.Commit("nothing"));
    }

    [Fact]
    public void StatusBesidesCatalogue_leaves_out_the_catalogue_only()
    {
        using var repo = new SimulatedTestRepo();

        repo.Write("docs/salon/catalogue.json", "{}");
        repo.Write("other.txt", "x");

        Assert.Equal(["?? docs/salon/catalogue.json", "?? other.txt"], repo.Status());
        Assert.Equal(["?? other.txt"], repo.StatusBesidesCatalogue());
    }

    [Fact]
    public void BranchHas_and_Show_answer_for_a_branch_made_apart()
    {
        using var repo = new SimulatedTestRepo();
        var source = repo.Source.Open(repo.Root, new Salon.SourceControl.Signature("t", "t@localhost"));
        source.CreateBranch("side", source.Head());

        Assert.False(repo.BranchHas("missing", "README.md"));
        Assert.False(repo.BranchHas("side", "nope.txt"));
        Assert.True(repo.BranchHas("side", "README.md"));
        Assert.Equal(["side"], repo.SalonBranches());
        Assert.Equal(repo.Tree("main"), repo.Tree("side"));
        Assert.Throws<InvalidOperationException>(() => repo.Show("side", "nope.txt"));
    }

    [Fact]
    public void Tree_differs_when_the_content_does()
    {
        using var repo = new SimulatedTestRepo();
        var before = repo.Tree("main");

        repo.Write("a.txt", "a");
        repo.Commit("a");

        Assert.NotEqual(before, repo.Tree("main"));
    }

    [Fact]
    public void Tags_lists_the_tags_made()
    {
        using var repo = new SimulatedTestRepo();
        var source = repo.Source.Open(repo.Root, new Salon.SourceControl.Signature("t", "t@localhost"));

        source.Tag("salon/rejected/x", source.Head());

        Assert.Equal(["salon/rejected/x"], repo.Tags());
    }

    [Fact]
    public void WorkingCopyCount_counts_copies_apart_from_the_main_checkout()
    {
        using var repo = new SimulatedTestRepo();
        var source = repo.Source.Open(repo.Root, new Salon.SourceControl.Signature("t", "t@localhost"));
        var folder = Path.Combine(repo.Root, ".copies", "one");

        var copy = source.AddWorkingCopy(folder, source.Head());
        Assert.Equal(1, repo.WorkingCopyCount());

        source.RemoveWorkingCopy(copy.Folder);
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Fact]
    public void Dispose_removes_the_folder()
    {
        var repo = new SimulatedTestRepo();
        var root = repo.Root;
        Assert.True(Directory.Exists(root));

        repo.Dispose();

        Assert.False(Directory.Exists(root));
    }
}
