using Bunit;
using Salon.Core;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class PlanOutlineTests : PlaneContext
{
    private static readonly Address PlanAddress = new("TST", "PL", 1);

    private static PlanStepView Step(string letter, PlanStepState state, params string[] tasks) =>
        new() { Letter = letter, Text = $"Text of {letter}.", State = state, TaskIds = tasks };

    private static WorldView WorldWith(PlanView plan, params TaskView[] tasks) =>
        WorldView.Of([new(FakeFeed.Demo)], tasks, [new RepositoryPlan(FakeFeed.Demo, plan)]);

    private bool _opened;

    private IRenderedComponent<Outline> Listed(WorldView world, bool openAll = true)
    {
        if (!_opened)
        {
            Open("quiet-task", show: false);
            _opened = true;
        }

        Session.Show(world);
        if (openAll)
        {
            foreach (var node in world.Nodes.Where(n => n.Kind != NodeKind.Repository))
            {
                Session.Open(node.Id);
            }

            var desk = WorldView.DeskNodeId(FakeFeed.Demo);
            if (world.Nodes.Any(n => Session.GroupOf(n) == PlanGroup.History) && !Session.HistoryShown(desk))
            {
                Session.ToggleHistory(desk);
            }
        }

        return Render<Outline>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
    }

    private static string RowId(WorldNode node) => $"row:{node.Id}";

    [Fact]
    public void A_plan_is_drawn_with_its_steps_and_their_states_as_text_and_a_task_beneath_its_step()
    {
        var task = Samples.Running() with { Repository = FakeFeed.Demo, DrivenBy = 4242 };
        var plan = new PlanView
        {
            Address = PlanAddress,
            Title = "The title",
            Runs = true,
            Steps =
            [
                Step("a", PlanStepState.Done),
                Step("b", PlanStepState.Running, task.TaskId),
                Step("c", PlanStepState.Ready),
                Step("d", PlanStepState.Waiting),
                Step("e", PlanStepState.AtGate) with { Gate = true },
                Step("f", PlanStepState.Dropped) with { Dropped = true },
            ],
        };
        var world = WorldWith(plan, task);
        var cut = Listed(world);

        var planNode = Assert.Single(world.Nodes, n => n.Kind == NodeKind.Plan);
        var planRow = cut.Find($"[id='{RowId(planNode)}']");
        Assert.Contains("TST-PL-1 The title", planRow.TextContent);
        Assert.Contains("running", planRow.TextContent, StringComparison.OrdinalIgnoreCase);

        var branch = planRow.ParentElement!;
        var steps = branch.QuerySelectorAll(":scope > .inside > .branch > .row").ToList();
        Assert.Equal(6, steps.Count);
        string[] states = ["done", "running", "ready", "waiting", "at a gate", "dropped"];
        for (var i = 0; i < steps.Count; i++)
        {
            Assert.Contains($"Text of {"abcdef"[i]}.", steps[i].TextContent);
            Assert.Equal("abcdef"[i].ToString(), steps[i].QuerySelector(".letter")!.TextContent);
            Assert.Contains(states[i], steps[i].TextContent, StringComparison.OrdinalIgnoreCase);
        }

        var stepB = steps[1].ParentElement!;
        var taskRow = Assert.Single(stepB.QuerySelectorAll(":scope > .inside > .branch > .row.is-task"));
        Assert.Equal(RowId(world.Find(WorldView.TaskNodeId(task.Repository, task.TaskId))!), taskRow.GetAttribute("id"));
        Assert.Empty(steps[0].ParentElement!.QuerySelectorAll(".is-task"));

        // Nesting: the plan sits in the Desk, and the list gives a plan and its steps no button or link.
        Assert.Equal(RowId(world.Find(WorldView.DeskNodeId(FakeFeed.Demo))!), planRow.ParentElement!.ParentElement!.ParentElement!.QuerySelector(":scope > .row")!.GetAttribute("id"));
        Assert.Empty(planRow.QuerySelectorAll("a, .open"));
        Assert.All(steps, s => Assert.Empty(s.QuerySelectorAll("a, .open")));
        Assert.Empty(planRow.QuerySelectorAll("button:not(.twist)"));
    }

    [Fact]
    public void A_step_is_listed_and_spoken_by_its_letter_and_title()
    {
        var world = WorldWith(new PlanView
        {
            Address = PlanAddress,
            Title = "T",
            Runs = true,
            Steps = [Step("a", PlanStepState.Ready) with { Text = "**Retry after a merge.** The task runs again." }],
        });
        var node = world.Nodes.Single(n => n.Kind == NodeKind.PlanStep);
        var row = Listed(world).Find($"[id='{RowId(node)}']");

        Assert.Equal("a Retry after a merge The task runs again.", row.QuerySelector(".what")!.TextContent);
        Assert.Equal("a", row.QuerySelector(".letter")!.TextContent);
        Assert.Contains("a Retry after a merge", row.GetAttribute("aria-label"));
        Assert.DoesNotContain("**", row.OuterHtml);
    }

    [Fact]
    public void A_finished_or_declined_plan_reads_as_ended()
    {
        foreach (var (plan, word) in new[]
        {
            (new PlanView { Address = PlanAddress, Title = "T", Finished = true, Steps = [Step("a", PlanStepState.Done)] }, "finished"),
            (new PlanView { Address = PlanAddress, Title = "T", Declined = true, Steps = [Step("a", PlanStepState.Waiting)] }, "declined"),
        })
        {
            var world = WorldWith(plan);
            var cut = Listed(world);
            var row = cut.Find($"[id='{RowId(world.Nodes.Single(n => n.Kind == NodeKind.Plan))}']");
            Assert.Contains("ended", row.ClassList);
            Assert.Contains(word, cut.Find(".row.is-fold").TextContent, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void A_landed_plan_reads_as_ended_only_once_its_mend_has_ended()
    {
        var plan = new PlanView { Address = PlanAddress, Title = "T", Landed = true, Finished = true };

        IEnumerable<string?> RowClasses(TaskView mend)
        {
            var world = WorldWith(plan, mend with { Repository = FakeFeed.Demo, Plan = "TST-PL-1" });
            return Listed(world).Find($"[id='{RowId(world.Nodes.Single(n => n.Kind == NodeKind.Plan))}']").ClassList;
        }

        Assert.DoesNotContain("ended", RowClasses(Samples.Running() with { DrivenBy = 4242 }));
        Assert.Contains("ended", RowClasses(MergeSamples.Merged()));
    }

    [Fact]
    public void An_ended_plan_that_stays_on_the_plane_does_not_read_as_ended()
    {
        var plan = new PlanView { Address = PlanAddress, Title = "T", Finished = true, Steps = [Step("a", PlanStepState.Done, "unread")] };
        // A log that cannot be read at all: a problem and no events.
        var unread = new TaskView { TaskId = "unread", Repository = FakeFeed.Demo, Plan = "TST-PL-1", Problem = "line 1 cannot be read" };
        var world = WorldWith(plan, unread);

        var row = Listed(world).Find($"[id='{RowId(world.Nodes.Single(n => n.Kind == NodeKind.Plan))}']");

        Assert.DoesNotContain("ended", row.ClassList);
    }
}
