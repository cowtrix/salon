namespace Salon.Core.Tests;

public class PointerConflictTests
{
    [Fact]
    public void A_conflict_with_an_opted_in_and_another_submodule_tells_how_to_merge_each()
    {
        var told = PointerConflict.Told(
            [
                new("Modules/X", "aaa", "bbb") { Library = "lib", Lacks = ["bbb"] },
                new("Modules/Y", "ccc", "ddd"),
            ],
            "work", "main");

        Assert.Contains("The library of `Modules/X` lacks commit bbb", told);
        Assert.Contains("fetch into the library's folder, `lib`, first", told);
        Assert.Contains("For `Modules/Y`: merge the two commits in the library's repository, push", told);
    }

    [Fact]
    public void Merge_bases_that_record_different_pointers_are_told_as_why_nothing_was_merged()
    {
        var told = PointerConflict.Told([new("Modules/X", "aaa", "bbb") { Library = "lib", Lacks = [] }], "work", "main");

        Assert.Contains("The merge bases record different commits of `Modules/X`", told);
        Assert.Contains("Merge the two commits of `Modules/X` in its library", told);
        Assert.DoesNotContain("fetch into", told);
    }
}
