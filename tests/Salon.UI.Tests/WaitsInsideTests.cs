using Bunit;
using Salon.Core;
using Salon.UI.Layout;
using Salon.UI.Pages;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class WaitsInsideTests : PlaneContext
{
    private static readonly Address Plan = new("DEM", Addresses.Plan, 1);
    private static readonly string PlanId = WorldView.PlanNodeId("demo", Plan);
    private static readonly string Held = WorldView.PlanStepNodeId("demo", Plan, "b");
    private static readonly string UnderWay = WorldView.PlanStepNodeId("demo", Plan, "c");

    private async Task<IRenderedComponent<TasksPage>> List(string selected)
    {
        Open("waiting-inside");
        WithCommands();
        var cut = RenderList();
        await cut.InvokeAsync(() =>
        {
            Session.Open(WorldView.DeskNodeId("demo"), true);
            Session.Open(PlanId, true);
            Session.Select(selected);
        });
        cut.Render();
        return cut;
    }

    // A badge writes its words with a capital; they are compared without.
    private static List<string> Badges(AngleSharp.Dom.IElement row) => [.. row.QuerySelectorAll(":scope > .badge").Select(b => b.TextContent.Trim().ToLowerInvariant())];

    [Fact]
    public async Task The_rows_of_the_plan_and_of_the_step_say_waiting_inside_beside_their_state()
    {
        var cut = await List(PlanId);

        AngleSharp.Dom.IElement Row(string id) => cut.Find($"[id='row:{id}']");

        // The plan has another step under way; the held step's only task is the owner's to move.
        Assert.All([(PlanId, "running"), (Held, "waiting: the owner")], row =>
        {
            var (id, state) = row;
            Assert.Equal([state, "waiting inside"], Badges(Row(id)));
            Assert.Contains($"{state}, waiting inside", Row(id).GetAttribute("aria-label"));
        });
        Assert.Equal(["running"], Badges(Row(UnderWay)));
        Assert.DoesNotContain("waiting inside", Row(UnderWay).GetAttribute("aria-label"));

        var listed = cut.FindAll("aside.column .plan-steps .step-row");
        Assert.Equal([false, true, false, false], listed.Select(b => b.TextContent.Contains("waiting inside", StringComparison.Ordinal)));
        Assert.Contains("waiting inside", Badges(cut.Find("aside.column .column-head")));
    }

    [Fact]
    public async Task The_part_that_the_stopped_task_covers_says_waiting_inside_and_the_other_does_not()
    {
        var cut = await List(Held);

        var parts = cut.FindAll("aside.column ul.step-parts > li");

        Assert.Equal(2, parts.Count);
        Assert.Equal(["done"], Badges(parts[0]));
        Assert.Equal(["waiting: the owner", "waiting inside"], Badges(parts[1]));
    }

    [Fact]
    public async Task The_sidebar_and_the_desks_list_count_the_stopped_task_once()
    {
        var cut = await List(WorldView.DeskNodeId("demo"));
        var task = Assert.Single(World.World.Nodes, n => n is { Kind: NodeKind.Task, WaitsOnHuman: true });

        var side = Render<Sidebar>();

        Assert.Equal(["1"], side.FindAll(".count.waiting-on-you").Select(c => c.TextContent).Distinct());
        Assert.Equal([$"{task.Icon} {task.Label}"], cut.FindAll("aside.column ul.waiting-list > li > button").Select(b => b.TextContent));
    }

    [Fact]
    public void A_marked_plan_and_step_carry_one_waiting_sign_though_they_also_wait_on_the_person()
    {
        Open("waiting-inside");
        var step = World.World.Find(Held)!;

        int Signs(WorldNode node) => PlaneShape.Signs(node, 30, step: false).Count(s => s.Kind == SignKind.Waits);

        Assert.Equal(1, Signs(World.World.Find(PlanId)!));
        Assert.Equal(1, Signs(step));
        Assert.Equal(1, Signs(step with { WaitsOnHuman = true }));
        Assert.Equal(0, Signs(step with { WaitsOnHuman = true, State = NodeState.AwaitingHuman }));
        Assert.Equal(0, Signs(World.World.Find(UnderWay)!));
    }
}
