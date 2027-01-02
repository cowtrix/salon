using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class QueuedStepDetailTests : BunitContext
{
    private static readonly DateTimeOffset Since = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);

    private readonly Clock _clock = new() { Now = Since.AddSeconds(40) };

    public QueuedStepDetailTests()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        Services.AddSingleton<IPageClock>(_clock);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private sealed class Clock : IPageClock
    {
        public DateTimeOffset Now { get; set; }

        public IDisposable Every(TimeSpan period, Action tick) => throw new NotSupportedException("A step's detail asks for no tick.");
    }

    private static StepView Agent(ToolCallView call) => new()
    {
        Step = new Step { Id = "implement", Kind = StepKind.Author, Model = "strong", WriteScope = ["src/**"] },
        Status = StepStatus.Running,
        Attempts =
        [
            new AttemptView
            {
                Number = 1,
                StartedAt = Since,
                Transcript = [new TranscriptItem(Since, TranscriptItem.SalonTool, "test") { Call = call }],
                HasQueuedCall = call.State == ToolCallView.Queued,
            },
        ],
    };

    private static StepView Check(QueuedCheck? queued) => new()
    {
        Step = new Step { Id = "check", Kind = StepKind.Check, Checks = ["build", "test"] },
        Status = StepStatus.Running,
        Attempts = [new AttemptView { Number = 1, StartedAt = Since, QueuedCheck = queued }],
    };

    private static ToolCallView Queued() => new()
    {
        Tool = "test",
        State = ToolCallView.Queued,
        Wait = new QueueWait(2, 4, Since),
    };

    private IRenderedComponent<StepDetail> Render(StepView step) => Render<StepDetail>(p => p.Add(x => x.Step, step));

    [Fact]
    public void A_queued_call_says_place_total_and_how_long()
    {
        var cut = Render(Agent(Queued()));

        Assert.Equal("⏳ Waiting for resources, 2nd in line of 4, 40 s", cut.Find(".call-state").TextContent.Trim());
        var line = cut.Find("li.salon-tool");
        Assert.Contains("queued", line.ClassList);
        Assert.Contains("waiting", line.ClassList);
        Assert.DoesNotContain("failed", line.ClassList);
        Assert.DoesNotContain("running", line.ClassList);
        Assert.DoesNotContain("Failed", cut.Markup);

        // The time waited is as of the render.
        _clock.Now = Since.AddSeconds(95);
        cut.Render();
        Assert.Contains("1m 35s", cut.Find(".call-state").TextContent);
    }

    [Fact]
    public void A_call_answered_that_it_still_waits_says_so_and_is_marked_waiting_and_not_failed()
    {
        var cut = Render(Agent(new ToolCallView { Tool = "test", State = ToolCallFinished.Waiting, Output = "test has not started." }));

        Assert.Equal("Still waiting", cut.Find(".call-state").TextContent.Trim());
        var line = cut.Find("li.salon-tool");
        Assert.Contains("waiting", line.ClassList);
        Assert.DoesNotContain("failed", line.ClassList);
    }

    [Fact]
    public void A_granted_call_reads_running_again()
    {
        var cut = Render(Agent(Queued() with { State = ToolCallView.Running, Wait = null }));

        var line = cut.Find("li.salon-tool");
        Assert.Equal("Running", cut.Find(".call-state").TextContent.Trim());
        Assert.Contains("running", line.ClassList);
        Assert.DoesNotContain("waiting", line.ClassList);
        Assert.DoesNotContain("Waiting", cut.Markup);
    }

    [Fact]
    public void A_queued_check_is_a_line_for_the_named_check_and_not_a_failure()
    {
        var cut = Render(Check(new QueuedCheck("build", 3, 3, Since)));

        var line = cut.Find(".check.queued");
        Assert.Contains("build", line.TextContent);
        Assert.Contains("Waiting for resources, 3rd in line of 3, 40 s", line.TextContent);
        Assert.Contains("waiting", line.ClassList);
        Assert.DoesNotContain("failed", line.ClassList);
        Assert.Contains("⏳", line.TextContent);
        Assert.Empty(cut.FindAll(".check.failed"));
    }

    [Fact]
    public void A_check_granted_has_no_waiting_line()
    {
        var cut = Render(Check(null));

        Assert.Empty(cut.FindAll(".check.queued"));
        Assert.DoesNotContain("Waiting for resources", cut.Markup);
    }

    [Fact]
    public void A_call_that_never_queued_says_nothing_of_waiting()
    {
        var call = new ToolCallView { Tool = "test", State = ToolCallFinished.Completed, ExitCode = 0, DurationMs = 3000 };
        var cut = Render(Agent(call));

        Assert.Equal("Exit 0 · 3s", cut.Find(".call-state").TextContent.Trim());
        Assert.DoesNotContain("Waiting", cut.Markup);
        Assert.DoesNotContain("⏳", cut.Markup);
    }

    [Theory]
    [InlineData(true, true, "Waiting", "Waiting: resources", "quiet")]
    [InlineData(false, true, "Waiting", "Waiting: resources", "quiet")]
    [InlineData(true, false, "Running", "Running", "running")]
    [InlineData(false, false, "Running", "Running", "running")]
    public void A_step_reads_waiting_only_where_it_does_nothing_but_wait_in_the_queue(bool agent, bool queued, string panel, string graph, string colour)
    {
        var step = agent
            ? Agent(queued ? Queued() : Queued() with { State = ToolCallView.Running, Wait = null })
            : Check(queued ? new QueuedCheck("build", 3, 3, Since) : null);

        var badge = Render(step).Find("header .badge");
        var driven = Samples.Running() with { Steps = [step], DrivenBy = 1 };
        var node = Render<TaskGraph>(p => p.Add(x => x.Task, driven)).Find(".graph .node");

        // The panel's own line gives the cause; the graph has no such line.
        Assert.Equal(panel, badge.TextContent);
        Assert.Contains(colour, badge.ClassList);
        Assert.Equal(graph, node.QuerySelector(".status")!.TextContent);
        Assert.StartsWith($"{step.Step.Id}, {graph}", node.GetAttribute("aria-label"), StringComparison.Ordinal);
        Assert.Contains(colour, node.ClassList);
    }

    [Fact]
    public void The_badge_gives_the_cause_where_the_attempt_shown_has_no_line_for_it()
    {
        var queued = Check(new QueuedCheck("build", 3, 3, Since));
        var step = queued with
        {
            Attempts = [new AttemptView { Number = 1, StartedAt = Since, FinishedAt = Since, Succeeded = false }, queued.Attempts[0] with { Number = 2 }],
        };

        var cut = Render<StepDetail>(p => p.Add(x => x.Step, step).Add(x => x.Attempt, 1));

        Assert.Equal("Waiting: resources", cut.Find("header .badge").TextContent);
        Assert.Contains("Waiting: resources", cut.FindAll("[role=tab]")[1].TextContent);
    }

    [Fact]
    public void A_stalled_step_keeps_its_word_though_it_was_in_the_queue()
    {
        var cut = Render<StepDetail>(p => p.Add(x => x.Step, Check(new QueuedCheck("build", 3, 3, Since))).Add(x => x.Stalled, true));

        Assert.Equal("Stalled", cut.Find("header .badge").TextContent);
    }

    [Fact]
    public void The_spoken_name_of_a_waiting_check_says_so()
    {
        var node = new WorldNode { Id = "x", Kind = NodeKind.Check, Label = "test", State = NodeState.Running, WaitingFor = WorldNode.WaitingForResources };

        Assert.Equal("Check test, running, waiting: resources", WorldSession.SpokenName(node));
        Assert.Equal("Check test, running", WorldSession.SpokenName(node with { WaitingFor = null }));
    }
}
