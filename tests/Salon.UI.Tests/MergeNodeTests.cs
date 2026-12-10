using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class MergeNodeTests : PlaneContext
{
    private WorldNode MergeOf(string name) =>
        Assert.Single(World.World.Nodes, n => n.Kind == NodeKind.Merge && World.World.Find(n.Parent!)!.Label == name);

    [Fact]
    public async Task The_plane_draws_the_merge_mark_with_its_spoken_name_in_its_tasks_scene()
    {
        Open("merge-held");
        var held = World.World.Nodes.Single(n => n.Kind == NodeKind.Merge && n.State == NodeState.AwaitingHuman);
        await Task.CompletedTask;
        var top = RenderPlane();
        Assert.Empty(top.FindAll($"[id='{PlaneMark.ElementId(held.Id)}']"));
        Session.Select(held.Parent!);
        var cut = RenderPlane();

        var mark = cut.Find($"[id='{PlaneMark.ElementId(held.Id)}']");
        Assert.Equal("Merge into main, waiting on you, has a problem", mark.GetAttribute("aria-label"));
        Assert.Contains("merge", mark.ClassList);
        Assert.NotNull(mark.QuerySelector("path.glyph"));
    }

    [Fact]
    public async Task The_outline_lists_the_merge_as_the_last_row_of_its_task_with_the_reason()
    {
        Open("merge-held");
        var held = World.World.Nodes.Single(n => n.Kind == NodeKind.Merge && n.State == NodeState.AwaitingHuman);
        var cut = RenderList();
        await cut.InvokeAsync(() => Session.Open(held.Parent!));

        var row = cut.Find($"[id='row:{held.Id}']");
        Assert.Equal("Merge into main, waiting on you, has a problem", row.GetAttribute("aria-label"));
        Assert.Contains("Not merged", row.TextContent);
        Assert.Equal(held.Id, Session.Children(held.Parent).Last(n => n.Kind != NodeKind.Board).Id);
    }

    [Fact]
    public void A_merge_is_read_as_the_merge_into_its_branch_in_each_state()
    {
        WorldNode Node(NodeState state, bool waits = false) => new() { Id = "m", Kind = NodeKind.Merge, Label = "merge", Role = "into main", State = state, WaitsOnHuman = waits };

        Assert.Equal("Merge into main, passed", WorldSession.SpokenName(Node(NodeState.Passed)));
        Assert.Equal("Merge into main, not started", WorldSession.SpokenName(Node(NodeState.Waiting)));
        Assert.Equal("Merge into main, failed", WorldSession.SpokenName(Node(NodeState.Failed)));
        Assert.Equal("Merge into main, waiting on you", WorldSession.SpokenName(Node(NodeState.AwaitingHuman, waits: true)));
    }

    [Fact]
    public void A_held_merge_adds_nothing_to_the_sidebars_count_beyond_its_task()
    {
        Open("merge-held");
        var side = Render<Salon.UI.Layout.Sidebar>();

        Assert.Equal("1", side.Find(".side-nav > a.side-link .count").TextContent);
    }
}
