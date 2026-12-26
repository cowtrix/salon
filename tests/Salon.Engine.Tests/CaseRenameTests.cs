using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>
/// A rename of nothing but the case of a name, as salon commits it. Git on a file system that takes the two cases
/// for one does not see it, so only real git on the machine's own file system can show what a commit holds.
/// </summary>
[Trait("Tier", "process")]
public sealed class CaseRenameTests : IDisposable
{
    private static readonly Signature Author = new("salon", "salon@localhost");

    private readonly TestRepo _repo = new();
    private readonly List<string> _folders = [];
    private readonly IRepository _source;

    public CaseRenameTests() => _source = new GitSourceControl().Open(_repo.Root, Author);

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

    private WorkingCopy Copy() => _source.AddWorkingCopy(Scratch("copy"), _source.Head());

    // Through a third name, as a folder cannot be moved to its own name in other case.
    private static void Rename(WorkingCopy copy, string from, string to)
    {
        var aside = Path.Combine(copy.Folder, "aside");
        Directory.Move(Path.Combine(copy.Folder, from), aside);
        Directory.Move(aside, Path.Combine(copy.Folder, to));
    }

    private static void RenameFile(WorkingCopy copy, string from, string to)
    {
        var aside = Path.Combine(copy.Folder, "aside");
        File.Move(Path.Combine(copy.Folder, from), aside);
        File.Move(aside, Path.Combine(copy.Folder, to));
    }

    private string Commit(WorkingCopy copy) => Assert.IsType<string>(_source.CommitAll(copy, TestMessages.Said("renamed")));

    private IReadOnlyList<string> Names(string commit) => _source.ListFilesUnder(commit, "");

    [Theory]
    [InlineData("existing\n")]
    [InlineData("changed\n")]
    public void A_file_renamed_only_by_case_is_committed_under_the_new_name(string content)
    {
        var copy = Copy();
        RenameFile(copy, "src/existing.txt", "src/Existing.txt");
        File.WriteAllText(Path.Combine(copy.Folder, "src", "Existing.txt"), content);

        var commit = Commit(copy);

        Assert.Equal(["README.md", "docs/salon/salon.json", "src/Existing.txt"], Names(commit));
        Assert.Equal(content, _source.ReadFileAt(commit, "src/Existing.txt"));
    }

    [Fact]
    public void A_folder_renamed_only_by_case_is_committed_under_the_new_name()
    {
        _repo.Write("src/deep/more.txt", "more\n");
        _repo.Commit("more");
        var copy = Copy();
        Rename(copy, "src", "Src");

        var commit = Commit(copy);

        Assert.Equal(["README.md", "Src/deep/more.txt", "Src/existing.txt", "docs/salon/salon.json"], Names(commit));
    }

    [Fact]
    public void A_rename_by_case_is_committed_beside_other_changes()
    {
        _repo.Write("gone.txt", "gone\n");
        _repo.Commit("gone");
        var copy = Copy();
        RenameFile(copy, "README.md", "Readme.md");
        File.Delete(Path.Combine(copy.Folder, "gone.txt"));
        File.WriteAllText(Path.Combine(copy.Folder, "src", "existing.txt"), "changed\n");
        File.WriteAllText(Path.Combine(copy.Folder, "src", "new.txt"), "new\n");

        var commit = Commit(copy);

        Assert.Equal(["Readme.md", "docs/salon/salon.json", "src/existing.txt", "src/new.txt"], Names(commit));
        Assert.Equal("changed\n", _source.ReadFileAt(commit, "src/existing.txt"));
    }

    // A file git tracks in spite of its ignore rules, and runs, would be lost or lose its mode were it added afresh.
    [Fact]
    public void A_renamed_file_stays_committed_and_executable_though_an_ignore_rule_covers_it()
    {
        _repo.Write(".gitignore", "*.sh\n");
        _repo.Write("run.sh", "run\n");
        _repo.Git("add", "--force", "run.sh");
        _repo.Git("update-index", "--chmod=+x", "run.sh");
        _repo.Commit("run");
        var copy = Copy();
        RenameFile(copy, "run.sh", "Run.sh");

        var commit = Commit(copy);

        Assert.Contains("Run.sh", Names(commit));
        Assert.DoesNotContain("run.sh", Names(commit));
        Assert.StartsWith("100755 ", _repo.Git("ls-tree", commit, "--", "Run.sh"));
    }

    // Put into the index, as a repository made where case is told apart holds them; here only one may be on disk.
    [Theory]
    [InlineData("two.txt", "Two.txt")]
    [InlineData("two/a.txt", "Two/b.txt")]
    public void Names_the_repository_holds_in_two_cases_are_both_kept(string one, string other)
    {
        var blob = _repo.Git("rev-parse", "HEAD:README.md").Trim();
        foreach (var path in new[] { one, other })
        {
            _repo.Git("-c", "core.ignorecase=false", "update-index", "--add", "--cacheinfo", $"100644,{blob},{path}");
        }

        _repo.Git("commit", "--quiet", "--message", "two cases");
        var copy = Copy();
        File.WriteAllText(Path.Combine(copy.Folder, "new.txt"), "new\n");

        var commit = Commit(copy);

        Assert.Contains(one, Names(commit));
        Assert.Contains(other, Names(commit));
    }
}
