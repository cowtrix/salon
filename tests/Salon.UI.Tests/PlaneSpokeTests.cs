using Bunit;
using Salon.Core;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneSpokeTests : PlaneContext
{
    private async Task<IRenderedComponent<SkinPlane>> Drawn(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        await Settle(cut, 1, World.Repositories[0].Key);
        return cut;
    }

    private string TaskWithParts() =>
        World.World.Nodes.First(n => n.Kind == NodeKind.Task && World.World.Children(n.Id).Any(PlaneLayout.IsFlow)).Id;

    [Theory]
    [InlineData("three-repositories")]
    [InlineData("sixty-finished")]
    [InlineData("concept")]
    [InlineData("plans")]
    public async Task At_the_top_no_line_joins_a_repositorys_centre_to_what_stands_around_it(string scene)
    {
        var cut = await Drawn(scene);

        Assert.NotEmpty(Marks(cut));
        Assert.Empty(cut.FindAll("path.spoke"));
    }

    [Fact]
    public async Task A_line_is_neither_named_nor_focusable_nor_a_link_and_is_given_to_the_stylesheet_as_well()
    {
        var cut = await Drawn("three-repositories");
        Enter(cut, TaskWithParts());

        var spokes = cut.FindAll("path.spoke");

        Assert.NotEmpty(spokes);
        Assert.All(spokes, s =>
        {
            Assert.Equal("true", s.GetAttribute("aria-hidden"));
            Assert.All(new[] { "role", "aria-label", "tabindex", "title" }, a => Assert.False(s.HasAttribute(a), $"a line has {a}"));
            Assert.DoesNotContain("link", s.ClassList);
            // The stylesheet moves a line by a transition of `d`, which only a style declaration can take.
            Assert.Equal($"d: path('{s.GetAttribute("d")}')", s.GetAttribute("style"));
        });
        Assert.Empty(cut.FindAll("path.spoke title"));
    }

    [Fact]
    public async Task Pressing_on_a_line_changes_no_selection()
    {
        var cut = await Drawn("three-repositories");
        Enter(cut, TaskWithParts());
        var selected = Session.Selected;

        Assert.Throws<Bunit.MissingEventHandlerException>(() => cut.Find("path.spoke").Click());

        Assert.Equal(selected, Session.Selected);
    }
}
