using System.Text.RegularExpressions;
using Salon.Core;

namespace Salon.Core.Tests;

public class DeskWritesTests
{
    private static IReadOnlyDictionary<string, IReadOnlyList<string>> Map(params (string Name, string[] Where)[] entries) =>
        entries.ToDictionary(e => e.Name, e => (IReadOnlyList<string>)e.Where);

    private static string Flat(string text) => Regex.Replace(text, @"\s+", " ");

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

    [Fact]
    public void The_standing_tells_the_desk_not_to_propose_a_task_no_workflow_reaches()
    {
        var standing = Flat(Desk.Standing("a", "f", ["direct"]));

        Assert.Contains("A task's agents can change files only where its workflow writes", standing);
        Assert.Contains("If no workflow writes there, do not propose it: tell the person that no workflow reaches those files, and which files they are.", standing);
    }

    [Fact]
    public void The_standing_tells_the_desk_a_stopped_or_unchanged_task_was_wrongly_shaped_and_not_to_repeat_it()
    {
        var standing = Flat(Desk.Standing("a", "f", ["direct"]));

        Assert.Contains("a task stopped because a step cannot be done as asked, or changed nothing, the task was wrongly shaped, not badly done", standing);
        Assert.Contains("Find out why with `task_status`", standing);
        Assert.Contains("propose it again differently or say that nothing fits. Do not propose the same thing again.", standing);
    }
}
