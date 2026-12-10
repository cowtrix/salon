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
    public void A_queued_call_is_marked_waiting_and_never_failed_or_running()
    {
        var cut = Render(Agent(Queued()));

        var line = cut.Find("li.salon-tool");
        Assert.Contains("queued", line.ClassList);
        Assert.Contains("waiting", line.ClassList);
        Assert.DoesNotContain("failed", line.ClassList);
        Assert.DoesNotContain("running", line.ClassList);
        Assert.DoesNotContain("Running", cut.Find(".call-state").TextContent);
        Assert.DoesNotContain("Failed", cut.Markup);
    }

    [Fact]
    public void The_elapsed_time_is_as_of_the_render()
    {
        var cut = Render(Agent(Queued()));
        _clock.Now = Since.AddSeconds(95);

        cut.Render();

        Assert.Contains("1m 35s", cut.Find(".call-state").TextContent);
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

    [Fact]
    public void The_spoken_name_of_a_waiting_check_says_so()
    {
        var node = new WorldNode { Id = "x", Kind = NodeKind.Check, Label = "test", State = NodeState.Running, WaitingFor = WorldNode.WaitingForResources };

        Assert.Equal("Check test, running, waiting for resources", WorldSession.SpokenName(node));
        Assert.Equal("Check test, running", WorldSession.SpokenName(node with { WaitingFor = null }));
    }
}
