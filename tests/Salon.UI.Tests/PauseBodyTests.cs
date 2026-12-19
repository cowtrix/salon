using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class PauseBodyTests : BunitContext
{
    private readonly FakeFeed _feed = new();

    public PauseBodyTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<TaskDetail> Held(TaskView task)
    {
        var world = WorldView.Of([new WorldRepository(task.Repository) { Paused = [PauseNode.Repository] }], [task]);
        return Render<TaskDetail>(p => p.Add(x => x.Task, task).Add(x => x.Node, world.Find(WorldView.TaskNodeId(task.Repository, task.TaskId))));
    }

    [Fact]
    public void The_body_of_a_held_task_that_nothing_drives_does_not_call_it_stalled()
    {
        const string Id = "20261219-0900-reviewed";
        var task = Samples.Build(Id, [.. Samples.ToTheGate(Id)[..3]]) with { DrivenBy = null };
        Assert.True(task.Stalled);

        var body = Held(task);

        Assert.Contains("Paused", body.Markup);
        Assert.DoesNotContain("Stalled", body.Markup);
    }

    [Fact]
    public async Task The_column_of_a_pausing_task_with_a_question_still_says_it_waits_on_you()
    {
        const string Id = "20261219-0900-reviewed";
        TaskEvent[] asking =
        [
            .. Samples.ToTheGate(Id)[..2],
            new QuestionAsked { StepId = "implement", Attempt = 1, Question = "Who reads it?", Blocks = "Step b" },
        ];
        var task = Samples.Build(Id, asking) with { DrivenBy = 1 };
        _feed.With(task);
        _feed.Repositories = [new(task.Repository, FakeFeed.DemoPath) { Paused = [PauseNode.Repository] }];
        var page = Render<Salon.UI.Pages.TasksPage>();
        var session = Services.GetRequiredService<WorldSession>();

        await page.InvokeAsync(() => session.Select(WorldView.TaskNodeId(task.Repository, task.TaskId)));

        page.WaitForAssertion(() =>
        {
            var header = page.Find("aside.column .column-head").TextContent;
            Assert.Contains("pausing", header, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("waiting on you", header, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void A_repository_counts_a_held_task_over_budget_as_neither_waiting_nor_running()
    {
        var task = Samples.OverBudget();
        _feed.With(task);
        _feed.Repositories = [new(task.Repository, FakeFeed.DemoPath) { Paused = [PauseNode.Repository] }];

        var detail = Render<Salon.UI.World.RepositoryDetail>(p => p.Add(x => x.Repository, task.Repository));

        var counts = detail.FindAll(".by-state div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent);
        Assert.Equal(("0", "0"), (counts["Waiting on you"], counts["Running"]));
    }

    [Fact]
    public void The_body_of_a_held_task_over_budget_does_not_say_so()
    {
        var body = Held(Samples.OverBudget());

        Assert.Contains("Paused", body.Markup);
        Assert.DoesNotContain("Over budget", body.Markup);
        Assert.Empty(body.FindAll(".banner.escalated"));
    }
}
