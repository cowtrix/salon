using Salon.Core;

namespace Salon.Core.Tests;

public class DeskWritesTests
{
    private static IReadOnlyDictionary<string, IReadOnlyList<string>> Map(params (string Name, string[] Where)[] entries) =>
        entries.ToDictionary(e => e.Name, e => (IReadOnlyList<string>)e.Where);

    [Fact]
    public void A_workflow_that_writes_is_named_with_each_place_it_writes()
    {
        var standing = Desk.Standing("a", "f", ["direct"], Map(("direct", ["src/**", "tests/**"])));

        Assert.Contains("`direct` (writes `src/**`, `tests/**`)", standing);
    }

    [Fact]
    public void A_workflow_with_an_empty_list_is_said_to_write_nothing()
    {
        var standing = Desk.Standing("a", "f", ["audit"], Map(("audit", [])));

        Assert.Contains("`audit` (writes nothing)", standing);
    }

    [Fact]
    public void A_workflow_the_map_lacks_stays_bare_beside_one_that_is_in_it()
    {
        var standing = Desk.Standing("a", "f", ["direct", "mystery"], Map(("direct", ["src/**"])));

        Assert.Contains("`direct` (writes `src/**`), `mystery`.", standing);
        Assert.DoesNotContain("`mystery` (", standing);
    }

    [Fact]
    public void No_map_or_an_empty_map_leaves_every_name_bare()
    {
        Assert.Contains("`direct`, `reviewed`.", Desk.Standing("a", "f", ["direct", "reviewed"]));
        Assert.Contains("`direct`, `reviewed`.", Desk.Standing("a", "f", ["direct", "reviewed"], Map()));
        Assert.DoesNotContain("(writes", Desk.Standing("a", "f", ["direct", "reviewed"], null));
    }
}
