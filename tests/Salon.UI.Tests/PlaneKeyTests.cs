using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Salon.Core;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class PlaneKeyTests : PlaneContext
{
    private IRenderedComponent<PlaneKey> Key() => Render<PlaneKey>();

    [Fact]
    public void The_key_is_closed_until_asked_for_and_names_every_state_by_its_sign_and_draws_the_glyph_of_every_kind_of_mark()
    {
        var cut = Key();

        foreach (var state in Enum.GetValues<NodeState>())
        {
            var (name, path) = PlaneIcons.Sign(state);
            var entry = Assert.Single(cut.FindAll($".plane-key li.{name}"));
            Assert.Equal(path, entry.QuerySelector("path.sign-shape")!.GetAttribute("d"));
            Assert.False(string.IsNullOrWhiteSpace(entry.TextContent));
        }

        Assert.Equal(PlaneIcons.Stalled, cut.Find(".plane-key li.stalled path.sign-shape").GetAttribute("d"));
        Assert.Equal(PlaneIcons.Checking, cut.Find(".plane-key li.checking path.sign-shape").GetAttribute("d"));
        Assert.Equal(Enum.GetValues<NodeState>().Length + 2, cut.FindAll(".plane-key h3 + ul")[1].QuerySelectorAll("li").Length);
        Assert.False(cut.Find("details.plane-key").HasAttribute("open"));

        // It draws the glyph of every kind of mark that has one, and none for an attempt, which has no mark, or for the Desk or a Specialist, which have the double ring.
        var drawn = cut.FindAll(".plane-key path.glyph").Select(p => p.GetAttribute("d")!).ToList();

        // The follow-ups have no mark.
        foreach (var kind in Enum.GetValues<NodeKind>().Where(k => k is not (NodeKind.Task or NodeKind.Repository or NodeKind.Plan or NodeKind.PlanStep or NodeKind.Attempt or NodeKind.Desk or NodeKind.Specialist or NodeKind.FollowUps or NodeKind.FollowUp)))
        {
            var glyph = PlaneIcons.Kind(new WorldNode { Id = "", Kind = kind });
            Assert.Contains(glyph, drawn);
        }

        Assert.DoesNotContain(PlaneIcons.Kind(new WorldNode { Id = "", Kind = NodeKind.Attempt }), drawn);
        Assert.Contains(PlaneIcons.Kind(new WorldNode { Id = "", Kind = NodeKind.Agent, Role = "verify" }), drawn);
        Assert.Contains(PlaneIcons.Kind(new WorldNode { Id = "", Kind = NodeKind.Agent, Role = "author" }), drawn);
        Assert.Equal(drawn.Distinct().Count(), drawn.Count);
        Assert.Contains("Task", cut.Find(".plane-key").TextContent);
        Assert.DoesNotContain(PlaneIcons.Kind(new WorldNode { Id = "", Kind = NodeKind.Repository }), drawn);
    }

    [Fact]
    public void The_plane_carries_the_key_with_no_handler_of_its_own_and_with_the_attributes_that_stop_events_at_it()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        var key = Assert.Single(cut.FindAll(".plane > details.plane-key"));
        Session.Move(FocusMove.Next);
        var before = Session.Focus;

        // bUnit does not bubble events, so what is checked is the markup that tells the browser to stop them at the key.
        Assert.True(key.HasAttribute("blazor:onkeydown:stoppropagation"));
        Assert.True(key.HasAttribute("blazor:onclick:stoppropagation"));
        Assert.Throws<MissingEventHandlerException>(() => cut.Find(".plane-key > summary").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" }));
        Assert.Equal(before, Session.Focus);

        cut.Find(".plane").KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });
        Assert.NotEqual(before, Session.Focus);
    }
}
