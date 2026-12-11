using System.Globalization;
using System.Text.RegularExpressions;
using Bunit;
using Salon.Core;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneSpokeTests : PlaneContext
{
    private static readonly Regex Spoke = new(@"^M(?<x1>-?[\d.]+) (?<y1>-?[\d.]+) L(?<x2>-?[\d.]+) (?<y2>-?[\d.]+)$");

    private static double Number(Match m, string group) => double.Parse(m.Groups[group].Value, CultureInfo.InvariantCulture);

    private static Dictionary<string, AngleSharp.Dom.IElement> Spokes(IRenderedComponent<SkinPlane> cut) =>
        cut.FindAll("path.spoke:not(.out):not(.back)").Where(s => s.GetAttribute("data-of") is not null).ToDictionary(s => s.GetAttribute("data-of")!);

    /// <summary>A step or merge of a task has no line of its own: the flow arrows go out of the task and back into it.</summary>
    private bool IsFlowPart(WorldNode node) =>
        node.Kind is NodeKind.Agent or NodeKind.Check or NodeKind.Gate or NodeKind.Merge && node.Parent is { } p && World.World.Find(p)!.Kind == NodeKind.Task;

    private async Task<IRenderedComponent<SkinPlane>> Drawn(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        await Settle(cut, 1, World.Repositories[0].Key);
        return cut;
    }

    [Theory]
    [InlineData("three-repositories")]
    [InlineData("sixty-finished")]
    [InlineData("concept")]
    [InlineData("plans")]
    public async Task Every_mark_of_the_top_but_the_centre_has_a_line_from_the_edge_of_what_it_sits_inside_to_its_own_edge(string scene)
    {
        var cut = await Drawn(scene);
        var layout = cut.Instance.Layout;
        var spokes = Spokes(cut);
        var marks = Marks(cut);

        Assert.NotEmpty(marks);
        foreach (var (id, _) in marks)
        {
            var node = World.World.Find(id)!;
            if (node.Kind == NodeKind.Repository)
            {
                Assert.DoesNotContain(id, spokes.Keys);
                continue;
            }

            if (node.Kind == NodeKind.Desk)
            {
                Assert.DoesNotContain(id, spokes.Keys);
                continue;
            }

            if (IsFlowPart(node))
            {
                Assert.DoesNotContain(id, spokes.Keys);
                continue;
            }

            var line = Spoke.Match(spokes[id].GetAttribute("d")!);
            Assert.True(line.Success, $"{id}: {spokes[id].GetAttribute("d")}");
            var (parent, child) = (layout.Find(node.Parent!)!, layout.Find(id)!);
            Assert.Equal(parent.R, Math.Sqrt(Math.Pow(Number(line, "x1") - parent.X, 2) + Math.Pow(Number(line, "y1") - parent.Y, 2)), 0.1);
            Assert.Equal(child.R, Math.Sqrt(Math.Pow(Number(line, "x2") - child.X, 2) + Math.Pow(Number(line, "y2") - child.Y, 2)), 0.1);
        }

        var earlier = cut.Instance.Layout.Regions.Count(r => r.Earlier is not null);
        Assert.Equal(marks.Count(m => World.World.Find(m.Key)!.Kind is not (NodeKind.Repository or NodeKind.Desk) && !IsFlowPart(World.World.Find(m.Key)!)), spokes.Count);
        Assert.DoesNotContain(cut.FindAll("path.spoke"), x => x.GetAttribute("data-of") is { } of && World.World.Find(of)!.Kind == NodeKind.Desk);
        Assert.Equal(spokes.Count + earlier, cut.FindAll("path.spoke:not(.out):not(.back)").Count);
    }

    [Fact]
    public async Task A_line_is_neither_named_nor_focusable_nor_a_link_and_is_given_to_the_stylesheet_as_well()
    {
        var cut = await Drawn("three-repositories");

        void AssertPlain()
        {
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

        AssertPlain();
        Enter(cut, World.World.Nodes.First(n => n.Kind == NodeKind.Task && World.World.Children(n.Id).Any(PlaneLayout.IsFlow)).Id);
        Assert.NotEmpty(cut.FindAll("path.spoke.out"));
        AssertPlain();
    }

    [Fact]
    public async Task The_line_to_the_earlier_mark_is_hidden_from_the_spoken_page_too()
    {
        var cut = await Drawn("sixty-finished");

        var earlier = cut.FindAll("path.spoke").Where(x => x.GetAttribute("data-of") is null).ToList();

        var line = Assert.Single(earlier);
        Assert.Equal("true", line.GetAttribute("aria-hidden"));
        Assert.All(new[] { "role", "aria-label", "tabindex", "title" }, a => Assert.False(line.HasAttribute(a)));
        Assert.Equal($"d: path('{line.GetAttribute("d")}')", line.GetAttribute("style"));
    }

    [Fact]
    public async Task Pressing_on_a_line_changes_no_selection()
    {
        var cut = await Drawn("three-repositories");

        var task = World.World.Nodes.First(n => n.Kind == NodeKind.Task);
        await cut.InvokeAsync(() => Session.Select(task.Id));

        Assert.Throws<Bunit.MissingEventHandlerException>(() => cut.Find("path.spoke").Click());

        Assert.Equal(task.Id, Session.Selected);
    }

    [Fact]
    public async Task The_mark_for_the_tasks_behind_earlier_has_a_line_from_the_centre()
    {
        var cut = await Drawn("sixty-finished");
        var region = cut.Instance.Layout.Regions.Single();
        var centre = cut.Instance.Layout.Find("demo")!;

        var small = cut.FindAll("path.spoke.small").Where(s => s.GetAttribute("data-of") is null).ToList();

        var line = Spoke.Match(Assert.Single(small).GetAttribute("d")!);
        Assert.Equal(centre.R, Math.Sqrt(Math.Pow(Number(line, "x1") - centre.X, 2) + Math.Pow(Number(line, "y1") - centre.Y, 2)), 0.1);
        Assert.Equal(region.Earlier!.R, Math.Sqrt(Math.Pow(Number(line, "x2") - region.Earlier.X, 2) + Math.Pow(Number(line, "y2") - region.Earlier.Y, 2)), 0.1);
    }
}
