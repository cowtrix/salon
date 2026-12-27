using Bunit;
using Salon.Core;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneWaitingTests : PlaneContext
{
    private static readonly TaskView Waiting = Samples.Escalated("waits");
    private static readonly TaskView Ended = Samples.EscalatedAndEnded("ended");
    private static readonly TaskView Stopped = Samples.OverBudget("stopped");
    private static readonly TaskView StoppedAndEnded = Samples.OverBudgetAndEnded("stopped-ended");

    private static WorldView WorldOf(params TaskView[] tasks) => WorldView.Of([new(FakeFeed.Demo)], tasks);

    private async Task<(IRenderedComponent<SkinPlane> Cut, WorldView World)> Drawn(params TaskView[] tasks)
    {
        Open("quiet-task", show: false);
        var world = WorldOf(tasks);
        Session.Show(world);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        await Settle(cut, 1, FakeFeed.Demo);
        return (cut, world);
    }

    private static AngleSharp.Dom.IElement Mark(IRenderedComponent<SkinPlane> cut, WorldView world, TaskView task) =>
        cut.Find($".mark[id='{PlaneMark.ElementId(world.Find(WorldView.TaskNodeId(task.Repository, task.TaskId))!.Id)}']");

    [Fact]
    public async Task A_task_that_waits_after_escalating_or_stopping_for_budget_has_the_waits_sign_and_one_that_was_given_up_has_left_the_plane()
    {
        var (cut, world) = await Drawn(Waiting, Ended, Stopped, StoppedAndEnded);

        Assert.NotNull(Mark(cut, world, Waiting).QuerySelector(":scope > g.sign.waits"));
        Assert.NotNull(Mark(cut, world, Stopped).QuerySelector(":scope > g.sign.waits"));
        Assert.All([Ended, StoppedAndEnded], task =>
            Assert.Empty(cut.FindAll($".mark[id='{PlaneMark.ElementId(WorldView.TaskNodeId(task.Repository, task.TaskId))}']")));
    }
}
