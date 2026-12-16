using Bunit;
using Salon.Core;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

/// <summary>The repository's commits in the column of its Desk.</summary>
public class CommitHistoryTests : PlaneContext
{
    private IRenderedComponent<TasksPage> Desk()
    {
        Open("plans");
        var cut = RenderList();
        cut.InvokeAsync(() => Session.Select("demo/@desk")).GetAwaiter().GetResult();
        cut.WaitForElement("aside.column .commit-history button.fold-head").Click();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("aside.column .commit-history li")));
        return cut;
    }

    private static AngleSharp.Dom.IElement Commit(IRenderedComponent<TasksPage> cut, string subject) =>
        cut.FindAll("aside.column .commit-history li").Single(li => li.QuerySelector(".commit-subject")!.TextContent.Contains(subject, StringComparison.Ordinal));

    [Theory]
    [InlineData(NodeKind.Task)]
    [InlineData(NodeKind.Plan)]
    [InlineData(NodeKind.PlanStep)]
    public async Task An_address_a_commit_names_is_a_way_to_select_what_it_names(NodeKind kind)
    {
        var cut = Desk();
        var named = World.World.Nodes.Last(n => n.Kind == kind && n.Address is not null);
        await cut.InvokeAsync(() => World.Commit("demo", "named here", "Robin Vale", named.Address));
        cut.WaitForAssertion(() => Commit(cut, "named here"));

        Commit(cut, "named here").QuerySelector("button")!.Click();

        Assert.Equal(named.Id, Session.Selected);
    }

    [Fact]
    public void A_commit_that_names_nothing_has_no_link_and_an_address_of_nothing_on_the_page_is_text()
    {
        var cut = Desk();

        Assert.Empty(Commit(cut, "Read me says").QuerySelectorAll("a, button"));
        var gone = Commit(cut, "no longer listed");
        Assert.Empty(gone.QuerySelectorAll("a, button"));
        Assert.Contains("DEM-TK-999", gone.QuerySelector(".commit-about")!.TextContent);
    }

    [Fact]
    public async Task A_new_commit_is_shown_first_without_the_desk_being_selected_again()
    {
        var cut = Desk();

        await cut.InvokeAsync(() => World.Commit("demo", "<img src=x onerror=y>", "<b>Robin</b>", null));

        cut.WaitForAssertion(() => Assert.Equal("<img src=x onerror=y>", cut.FindAll("aside.column .commit-subject")[0].TextContent));
        Assert.Empty(cut.FindAll("aside.column .commit-history img, aside.column .commit-history b"));
    }
}
