using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

/// <summary>
/// The badges above the panel of a queued step, on the task page and in the right-hand column. Each leaves the cause to
/// the panel's line only while that line is drawn.
/// </summary>
public class QueuedCauseOnceTests : BunitContext
{
    private const string Alone = "Waiting";

    private const string Caused = "Waiting: resources";

    private const string PageHead = ".task-head .badge";

    // Every badge of the head, so that the cause is not said in a second one beside the first either.
    private const string ColumnHead = "aside.column .column-head .badge";

    private static readonly DateTimeOffset Since = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeFeed _feed = new();

    public QueuedCauseOnceTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static ToolCallView Queued() => new()
    {
        Tool = "test",
        State = ToolCallView.Queued,
        Wait = new QueueWait(2, 4, Since),
    };

    /// <summary>A task whose step waits in the queue in its second attempt, beside a step that does not.</summary>
    private static TaskView Task(bool agent, int saidSince = 0)
    {
        var earlier = new AttemptView { Number = 1, StartedAt = Since, FinishedAt = Since, Succeeded = false };
        var latest = new AttemptView { Number = 2, StartedAt = Since };
        latest = agent
            ? latest with
            {
                Transcript =
                [
                    new TranscriptItem(Since, TranscriptItem.SalonTool, "test") { Call = Queued() },
                    .. Enumerable.Range(0, saidSince).Select(i => new TranscriptItem(Since, "text", $"said {i}")),
                ],
                HasQueuedCall = true,
            }
            : latest with { QueuedCheck = new QueuedCheck("build", 3, 3, Since) };
        var step = new StepView
        {
            Step = agent
                ? new Step { Id = "implement", Kind = StepKind.Author, Model = "strong", WriteScope = ["src/**"] }
                : new Step { Id = "check", Kind = StepKind.Check, Checks = ["build", "test"] },
            Status = StepStatus.Running,
            Attempts = [earlier, latest],
        };
        var other = new StepView { Step = new Step { Id = "review", Kind = StepKind.Verify, Model = "verifier" }, Status = StepStatus.Waiting };
        return Samples.Running() with { Steps = [step, other], CurrentStep = step.Step.Id, DrivenBy = 1 };
    }

    private IRenderedComponent<TaskDetail> TaskPage(TaskView task)
    {
        var world = WorldView.Of([new WorldRepository(task.Repository)], [task]);
        return Render<TaskDetail>(p => p.Add(x => x.Task, task).Add(x => x.Node, world.Find(WorldView.TaskNodeId(task.Repository, task.TaskId))));
    }

    private IRenderedComponent<TasksPage> Column(TaskView task, Func<WorldNode, bool> selected)
    {
        _feed.With(task);
        var page = Render<TasksPage>();
        var session = Services.GetRequiredService<WorldSession>();
        page.InvokeAsync(() => session.Select(session.World.Nodes.Single(selected).Id)).GetAwaiter().GetResult();
        return page;
    }

    private static void Reads<T>(IRenderedComponent<T> cut, string selector, string head, string? panel) where T : IComponent =>
        cut.WaitForAssertion(() =>
        {
            Assert.Equal([head], cut.FindAll(selector).Select(b => b.TextContent));
            Assert.Equal(panel is null ? [] : [panel], cut.FindAll("section.step-detail > header .badge").Select(b => b.TextContent));
        });

    private static void OpenTab<T>(IRenderedComponent<T> cut, string label) where T : IComponent =>
        cut.FindAll("[role=tablist][aria-label='Views of the task'] [role=tab]").Single(t => t.TextContent == label).Click();

    private static void OpenAttempt<T>(IRenderedComponent<T> cut, int number) where T : IComponent =>
        cut.FindAll("[role=tablist][aria-label=Attempts] [role=tab]")[number - 1].Click();

    private static void ChooseStep(IRenderedComponent<TaskDetail> cut, string step)
    {
        OpenTab(cut, "Workflow");
        cut.FindAll(".graph .node").Single(n => n.GetAttribute("aria-label")!.StartsWith($"{step},", StringComparison.Ordinal)).Click();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_task_page_says_the_cause_once_and_keeps_it_where_the_line_is_not_shown(bool agent)
    {
        var task = Task(agent);
        var queued = task.Steps[0].Step.Id;
        var cut = TaskPage(task);
        Reads(cut, PageHead, Alone, Alone);

        OpenAttempt(cut, 1);
        Reads(cut, PageHead, Caused, Caused);
        OpenAttempt(cut, 2);
        Reads(cut, PageHead, Alone, Alone);

        ChooseStep(cut, "review");
        Reads(cut, PageHead, Caused, "Not started");
        ChooseStep(cut, queued);
        Reads(cut, PageHead, Alone, Alone);

        OpenTab(cut, "Brief");
        Reads(cut, PageHead, Caused, null);
        OpenTab(cut, "Step");
        Reads(cut, PageHead, Alone, Alone);
    }

    [Fact]
    public void A_search_that_leaves_out_the_queued_call_puts_the_cause_back_in_the_badges()
    {
        var cut = TaskPage(Task(agent: true));

        cut.Find(".transcript-search").Input("nothing holds this");
        Reads(cut, PageHead, Caused, Caused);

        cut.Find(".transcript-search").Input("");
        Reads(cut, PageHead, Alone, Alone);
    }

    [Fact]
    public void A_queued_call_older_than_the_entries_shown_leaves_the_cause_in_the_badges() =>
        Reads(TaskPage(Task(agent: true, saidSince: StepDetail.TranscriptWindow)), PageHead, Caused, Caused);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_column_of_a_task_says_the_cause_once(bool agent)
    {
        var cut = Column(Task(agent), n => n.Kind == NodeKind.Task);
        Reads(cut, ColumnHead, Alone, Alone);

        OpenAttempt(cut, 1);
        Reads(cut, ColumnHead, Caused, Caused);
        OpenAttempt(cut, 2);
        Reads(cut, ColumnHead, Alone, Alone);

        OpenTab(cut, "Brief");
        Reads(cut, ColumnHead, Caused, null);
        OpenTab(cut, "Step");
        Reads(cut, ColumnHead, Alone, Alone);
    }

    // A step's own node heads the panel itself, so the panel draws no badge.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_column_of_a_queued_step_says_the_cause_once(bool agent)
    {
        var cut = Column(Task(agent), n => n.Kind is NodeKind.Agent or NodeKind.Check && n.StepId != "review");
        Reads(cut, ColumnHead, Alone, null);

        OpenAttempt(cut, 1);
        Reads(cut, ColumnHead, Caused, null);
        OpenAttempt(cut, 2);
        Reads(cut, ColumnHead, Alone, null);

        OpenTab(cut, "Brief");
        Reads(cut, ColumnHead, Caused, null);
        OpenTab(cut, "Step");
        Reads(cut, ColumnHead, Alone, null);
    }

    [Fact]
    public void The_column_of_a_queued_attempt_says_the_cause_once()
    {
        var cut = Column(Task(agent: true), n => n.Kind == NodeKind.Attempt && n.Attempt == 2);
        Reads(cut, ColumnHead, Alone, Alone);

        OpenAttempt(cut, 1);
        Reads(cut, ColumnHead, Caused, Caused);
        OpenAttempt(cut, 2);
        Reads(cut, ColumnHead, Alone, Alone);
    }
}
