using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Components;
using Salon.UI.Pages;
using Salon.UI.World.Widgets;

namespace Salon.UI.Tests;

public class RecommendationViewTests : BunitContext
{
    private readonly MockWorld _world = Scenes.Load("recommendations")!;

    public RecommendationViewTests()
    {
        Services.AddSingleton<ITaskFeed>(_world);
        Services.AddSingleton<ITaskCommands>(_world);
        Services.AddSingleton<IWorldFeed>(_world);
        Services.AddSingleton<IPlanMoves>(_world);
        Services.AddSingleton<WorldSession>();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    // The scene's later task is the one recommended as it stands; the earlier one was worked on after.
    private TaskView Waits => _world.Tasks.MaxBy(t => t.StartedAt)!;

    private TaskView Changed => _world.Tasks.MinBy(t => t.StartedAt)!;

    private static string[] Drawn<T>(IRenderedComponent<T> cut) where T : Microsoft.AspNetCore.Components.IComponent =>
        [.. cut.FindAll(".recommendation").Select(line => line.TextContent.Trim())];

    private static AngleSharp.Dom.IElement? Approve<T>(IRenderedComponent<T> cut) where T : Microsoft.AspNetCore.Components.IComponent =>
        cut.FindAll("button").SingleOrDefault(b => b.TextContent.Trim() == "Approve");

    [Fact]
    public void A_task_that_waits_shows_the_tick_beside_Approve_and_loses_it_once_approved()
    {
        var waits = Waits;
        var cut = Render<Toolbar>(p => p.Add(x => x.Task, waits));

        Assert.Equal(["Recommended by the Desk: The change is small and the review found nothing to fix."], Drawn(cut));
        Assert.Single(cut.FindAll(".recommendation [role=img][aria-label='Recommends approving']"));
        Assert.False(Approve(cut)!.HasAttribute("disabled"));

        Approve(cut)!.Click();

        cut.WaitForAssertion(() => Assert.Empty(Drawn(cut)));
        Assert.NotEqual(TaskOutcome.AwaitingGate, _world.Tasks.Single(t => t.TaskId == waits.TaskId).Outcome);
    }

    [Fact]
    public void A_recommendation_given_before_the_work_changed_is_a_muted_line_with_no_tick()
    {
        var cut = Render<Toolbar>(p => p.Add(x => x.Task, Changed));

        Assert.Equal(["Recommended by the Desk before the work changed"], Drawn(cut));
        Assert.Single(cut.FindAll(".recommendation.stale.muted"));
        Assert.Empty(cut.FindAll(".recommendation [role=img]"));
        Assert.False(Approve(cut)!.HasAttribute("disabled"));
    }

    [Fact]
    public void A_toolbar_that_offers_only_another_act_shows_none()
    {
        Assert.Empty(Drawn(Render<Toolbar>(p => p.Add(x => x.Task, Waits).Add(x => x.Only, ActKind.SendBack))));
        Assert.Single(Drawn(Render<Toolbar>(p => p.Add(x => x.Task, Waits).Add(x => x.Only, ActKind.Approve))));
    }

    [Fact]
    public void A_landing_shows_each_giver_beside_Approve_which_still_approves_it()
    {
        var state = new PlanMoveState(Services.GetRequiredService<SentMoves>(), WorldView.PlanNodeId("demo", _world.Plans[0].Plan.Address));
        var cut = Render<Toolbar>(p => p.Add(x => x.Plan, _world.Plans[0]).Add(x => x.Moves, _world).Add(x => x.MoveState, state));

        Assert.Equal(
            [
                "Recommended by the Desk: The record lands as the plan says, and the checks passed.",
                "Recommended by the plan's Specialist: A resumed export reads the record this gate lands.",
            ],
            Drawn(cut));
        Assert.False(Approve(cut)!.HasAttribute("disabled"));

        Approve(cut)!.Click();

        cut.WaitForAssertion(() => Assert.Empty(Drawn(cut)));
        Assert.True(_world.Plans[0].Plan.Landing!.Approved);
    }

    [Fact]
    public void A_plan_to_approve_shows_it_beside_either_Approve_until_the_plan_is_approved()
    {
        const string Line = "Recommended by the Desk: The plan is small and says what it keeps.";
        var plan = _world.Plans[1];
        var state = new PlanMoveState(Services.GetRequiredService<SentMoves>(), WorldView.PlanNodeId("demo", plan.Plan.Address));
        var cut = Render<Toolbar>(p => p.Add(x => x.Plan, plan).Add(x => x.Moves, _world).Add(x => x.MoveState, state));
        Assert.Equal([Line], Drawn(cut));

        // The form for another budget has an Approve of its own.
        cut.FindAll("button").Single(b => b.TextContent.Trim() == "Other budget").Click();
        Assert.Equal([Line], Drawn(cut));
        cut.FindAll("button").Single(b => b.TextContent.Trim() == "Cancel").Click();

        Approve(cut)!.Click();

        cut.WaitForAssertion(() => Assert.Empty(Drawn(cut)));
        Assert.False(_world.Plans[1].Plan.Unapproved);
    }

    [Fact]
    public void A_task_page_already_open_shows_a_recommendation_made_since()
    {
        var task = Changed;
        var cut = Render<TaskPage>(p => p.Add(x => x.Repository, task.Repository).Add(x => x.TaskId, task.TaskId));
        Assert.Single(Drawn(cut));

        // The task itself is as it was: only an agent's log has grown.
        cut.InvokeAsync(() => _world.Recommends("demo", "Vera", "DEM-TK-2", ShownRecommendations.Of(task)!, "Looked at again."));

        cut.WaitForAssertion(() => Assert.Contains("Recommended by Vera: Looked at again.", Drawn(cut)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_open_proposal_shows_it_whether_or_not_the_viewer_can_answer(bool canAnswer)
    {
        var item = _world.Conversation(WorldView.DeskNodeId("demo"))!.Items.Single(i => i.Widget is ProposalWidget);

        var cut = Render<ProposalView>(p => p
            .Add(x => x.Item, item)
            .Add(x => x.CanAnswer, canAnswer)
            .Add(x => x.Answer, (_, _) => Task.FromResult<string?>(null)));

        Assert.Equal(["Recommended by Exports: The page is where a resumed export is looked for."], Drawn(cut));
        Assert.Equal(canAnswer, Approve(cut) is not null);
    }
}
