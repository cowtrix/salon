namespace Salon.Core.Tests;

public class DeleteFilesTests
{
    private static IReadOnlyList<string> Offered(Step step) =>
        Rights.ToolsOf(new SalonConfig(), step, checks: false, naming: false);

    [Fact]
    public void An_author_with_a_write_scope_is_offered_delete_and_no_other_step_is()
    {
        var author = new Step { Id = "write", Kind = StepKind.Author, WriteScope = ["src/**"] };
        var unscoped = new Step { Id = "write", Kind = StepKind.Author };
        var verifier = new Step { Id = "review", Kind = StepKind.Verify, WriteScope = ["src/**"] };

        Assert.Equal("delete", DeleteFiles.Tool);
        Assert.Contains(DeleteFiles.Tool, Offered(author));
        Assert.DoesNotContain(DeleteFiles.Tool, Offered(unscoped));
        Assert.DoesNotContain(DeleteFiles.Tool, Offered(verifier));
        Assert.Contains("`delete`", Rights.All.Single(r => r.Name == Rights.Write).Lets);
    }

    [Theory]
    [InlineData("src/a.cs")]
    [InlineData("a/../b.cs")]
    [InlineData("./a.cs")]
    [InlineData("a\\b.cs")]
    [InlineData("a/b/../../c.cs")]
    public void An_ordinary_relative_path_is_accepted(string path) => Assert.Null(DeleteFiles.Refusal([path]));

    [Theory]
    [InlineData("", "empty")]
    [InlineData("  ", "empty")]
    [InlineData("/etc/x", "absolute")]
    [InlineData("\\x", "absolute")]
    [InlineData("C:\\x\\y.cs", "absolute")]
    [InlineData("C:/x/y.cs", "absolute")]
    [InlineData("../x.cs", "outside")]
    [InlineData("..\\x.cs", "outside")]
    [InlineData("a/../../b", "outside")]
    public void A_path_that_is_empty_absolute_or_outside_the_worktree_is_refused_and_named(string path, string why)
    {
        var refusal = DeleteFiles.Refusal(["fine.cs", path]);

        Assert.NotNull(refusal);
        Assert.Contains(why, refusal);
        if (path.Trim().Length > 0)
        {
            Assert.Contains($"'{path}'", refusal);
        }
    }

    [Fact]
    public void No_paths_are_refused()
    {
        Assert.NotNull(DeleteFiles.Refusal([]));
    }

    [Fact]
    public void More_than_fifty_paths_in_one_call_are_refused()
    {
        string[] Paths(int count) => [.. Enumerable.Range(1, count).Select(i => $"src/f{i}.cs")];

        Assert.Null(DeleteFiles.Refusal(Paths(DeleteFiles.MostPaths)));
        Assert.Contains("50", DeleteFiles.Refusal(Paths(DeleteFiles.MostPaths + 1)));
    }
}
