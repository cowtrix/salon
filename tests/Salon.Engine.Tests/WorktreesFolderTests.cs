namespace Salon.Engine.Tests;

public class WorktreesFolderTests
{
    private static readonly string Temporary = Path.Combine(Path.GetTempPath(), "some-temp");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Worktrees_are_made_in_the_temporary_folder_where_no_folder_is_named(string? set)
    {
        Assert.Equal(Path.Combine(Temporary, "salon", "worktrees"), Driver.WorktreesFolder(set, Temporary));
    }

    [Fact]
    public void Worktrees_are_made_in_the_folder_named_and_nowhere_in_the_temporary_one()
    {
        var named = Path.Combine(Path.GetPathRoot(Path.GetTempPath())!, "elsewhere", "worktrees");

        Assert.Equal(named, Driver.WorktreesFolder(named, Temporary));
    }
}
