namespace Salon.Core.Tests;

public class CopyFilesTests
{
    private static IReadOnlyList<string> Offered(Step step) =>
        Rights.ToolsOf(new SalonConfig(), step, checks: false, naming: false);

    [Fact]
    public void An_author_with_a_write_scope_is_offered_copy_and_move_and_no_other_step_is()
    {
        var author = new Step { Id = "write", Kind = StepKind.Author, WriteScope = ["src/**"] };
        var unscoped = new Step { Id = "write", Kind = StepKind.Author };
        var verifier = new Step { Id = "review", Kind = StepKind.Verify, WriteScope = ["src/**"] };

        // Agents call the tools by these names.
        Assert.Equal(["copy", "move"], [CopyFiles.Copy, CopyFiles.Move]);
        foreach (var tool in new[] { CopyFiles.Copy, CopyFiles.Move })
        {
            Assert.Contains(tool, Offered(author));
            Assert.DoesNotContain(tool, Offered(unscoped));
            Assert.DoesNotContain(tool, Offered(verifier));
        }
    }

    [Fact]
    public void Ordinary_relative_paths_are_accepted() => Assert.Null(CopyFiles.Refusal(["a/../b.png", ".\\art\\a.png", "art", "src/art"]));

    [Theory]
    [InlineData("", "empty")]
    [InlineData("/etc/x", "absolute")]
    [InlineData("C:\\x\\y.cs", "absolute")]
    [InlineData("../x.cs", "outside")]
    [InlineData(".", "names the worktree itself")]
    [InlineData("src/..", "names the worktree itself")]
    [InlineData("src/a.cs:stream", "a name no file may have")]
    [InlineData("src/a.cs.", "a name no file may have")]
    [InlineData("src /a.cs", "a name no file may have")]
    public void A_path_no_file_of_the_worktree_can_have_is_refused_as_a_source_and_as_a_target(string path, string why)
    {
        Assert.Contains(why, CopyFiles.Refusal([path, "src/to.cs"]));
        Assert.Contains(why, CopyFiles.Refusal(["src/from.cs", path]));
    }

    [Fact]
    public void Paths_that_do_not_pair_up_are_refused()
    {
        Assert.NotNull(CopyFiles.Refusal([]));
        Assert.NotNull(CopyFiles.Refusal(["a"]));
        Assert.NotNull(CopyFiles.Refusal(["a", "b", "c"]));
    }

    [Fact]
    public void More_than_fifty_pairs_in_one_call_are_refused()
    {
        string[] Pairs(int count) => [.. Enumerable.Range(1, count).SelectMany(i => new[] { $"src/f{i}.cs", $"src/g{i}.cs" })];

        Assert.Null(CopyFiles.Refusal(Pairs(CopyFiles.MostPairs)));
        Assert.Contains("at most 50 pairs", CopyFiles.Refusal(Pairs(CopyFiles.MostPairs + 1)));
    }
}
