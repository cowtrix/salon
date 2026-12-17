using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class TranscriptUiTests : BunitContext
{
    public TranscriptUiTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
    }

    private static readonly TaskEvent[] Start =
    [
        new TaskStarted { TaskId = "r", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/r", Seq = 1 },
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "m", Seq = 2 },
    ];

    private static AgentOutput Said(long seq, string text, int attempt = 1) =>
        new() { StepId = "implement", Attempt = attempt, Kind = "text", Text = text, Seq = seq };

    private static AgentOutput Used(long seq, string text, int attempt = 1) =>
        new() { StepId = "implement", Attempt = attempt, Kind = "toolCall", Text = text, Seq = seq };

    private static readonly TaskEvent[] Interleaved =
    [
        .. Start,
        Said(3, "I will read it."),
        Used(4, "Read {\"file_path\":\"src/a.cs\"}"),
        new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "build", Seq = 5 },
        new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 5, ExitCode = 1, Output = "no such name", DurationMs = 2_000, Seq = 6 },
        Said(7, "The build fails."),
    ];

    private static StepView Implement(params TaskEvent[] events) =>
        TaskView.Build("r", Samples.Reviewed, events).FindStep("implement")!;

    private IRenderedComponent<StepDetail> Show(StepView step) => Render<StepDetail>(p => p.Add(x => x.Step, step));

    [Fact]
    public void What_was_said_is_read_in_time_order_among_calls_folded_to_their_line()
    {
        var cut = Show(Implement(Interleaved));

        var entries = cut.FindAll(".transcript > li");
        Assert.Equal(["said", "tool", "tool salon-tool completed bad", "said"], entries.Select(e => e.ClassName!.Trim()));
        Assert.Equal(["I will read it.", "The build fails."], cut.FindAll(".transcript .said .text").Select(t => t.TextContent.Trim()));
        // Nothing has to be opened for what was said, and no call is open.
        Assert.All(cut.FindAll(".transcript .said"), said => Assert.Null(said.Closest("details")));
        Assert.Empty(cut.FindAll("details[open] .call-body, .transcript details[open]"));
        Assert.Equal("Read", entries[1].QuerySelector("summary code")!.TextContent);
        Assert.Equal("src/a.cs", entries[1].QuerySelector("summary .first-words")!.TextContent);
    }

    [Theory]
    [InlineData("Bash", "{\n  \"command\": \"echo  distinct-needle\",\n  \"description\": \"d\"\n}")]
    [InlineData("Bash", "plain  distinct-needle\n    indented line")]
    public void An_open_call_shows_its_input_once_and_a_closed_one_only_its_target(string tool, string input)
    {
        var cut = Show(Implement([.. Start, Used(3, $"{tool} {input}"), Used(4, "Read {\"file_path\":\"src/other.cs\"}")]));
        var first = () => cut.FindAll(".transcript > li")[0];
        Assert.StartsWith("Expand Bash call, ", first().QuerySelector("summary")!.GetAttribute("aria-label"));
        Assert.Equal("false", first().QuerySelector("summary")!.GetAttribute("aria-expanded"));
        Assert.Contains("distinct-needle", first().QuerySelector("summary .first-words")!.TextContent);
        Assert.False(first().QuerySelector("details")!.HasAttribute("open"));

        first().QuerySelector("summary")!.Click();

        var summary = first().QuerySelector("summary")!;
        Assert.Equal("true", summary.GetAttribute("aria-expanded"));
        Assert.StartsWith("Collapse Bash call, ", summary.GetAttribute("aria-label"));
        Assert.Equal("Bash", summary.QuerySelector("code")!.TextContent);
        Assert.NotEmpty(summary.QuerySelector(".when")!.TextContent);
        // The target stays in the markup, hidden, so that a toggle changes only an attribute and the transcript keeps its place.
        Assert.True(summary.QuerySelector(".first-words")!.HasAttribute("hidden"));
        Assert.Equal(input, first().QuerySelector("pre.text")!.TextContent);
        Assert.True(first().QuerySelector("details")!.HasAttribute("open"));
        var shown = first().QuerySelectorAll("*").Where(e => !e.HasAttribute("hidden") && e.ChildNodes.Any(n => n.NodeType == AngleSharp.Dom.NodeType.Text && n.TextContent.Contains("distinct-needle", StringComparison.Ordinal)));
        Assert.Single(shown);
        // The neighbour is still closed with its target.
        Assert.Equal("src/other.cs", cut.FindAll(".transcript > li")[1].QuerySelector("summary .first-words")!.TextContent);

        first().QuerySelector("summary")!.Click();
        Assert.Empty(cut.FindAll(".transcript details[open]"));
        Assert.False(first().QuerySelector("summary .first-words")!.HasAttribute("hidden"));
        first().QuerySelector("summary")!.Click();
        Assert.Equal(input, first().QuerySelector("pre.text")!.TextContent);
    }

    [Fact]
    public void A_failed_call_says_so_on_its_line_and_opens_alone_to_its_output()
    {
        var cut = Show(Implement(Interleaved));

        var line = cut.Find(".salon-tool.bad summary");
        Assert.Equal("Exit 1 · 2s", line.QuerySelector(".call-state")!.TextContent);
        line.Click();

        var open = Assert.Single(cut.FindAll(".transcript details[open]"));
        Assert.Equal("no such name", open.QuerySelector("pre")!.TextContent);
    }

    [Fact]
    public void An_open_call_stays_open_and_the_others_closed_while_the_step_goes_on()
    {
        var cut = Show(Implement(Interleaved));
        cut.Find(".salon-tool summary").Click();

        cut.Render(p => p.Add(x => x.Step, Implement([.. Interleaved, Used(8, "Edit {\"file_path\":\"src/b.cs\"}"), Said(9, "Mended.")])));

        Assert.Equal("Mended.", cut.FindAll(".transcript .said .text")[^1].TextContent.Trim());
        var open = Assert.Single(cut.FindAll(".transcript details[open]"));
        Assert.Contains("build", open.QuerySelector("summary")!.TextContent);
    }

    [Fact]
    public void Another_attempt_shows_its_own_transcript_with_its_calls_closed()
    {
        var cut = Show(Implement(
        [
            .. Interleaved,
            new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "c0", Model = "m", Seq = 8 },
            Said(9, "Starting again.", attempt: 2),
            Used(10, "Read {\"file_path\":\"src/c.cs\"}", attempt: 2),
        ]));
        cut.Find(".transcript summary").Click();

        cut.FindAll(".tabs.small button")[0].Click();

        Assert.Equal(["I will read it.", "The build fails."], cut.FindAll(".transcript .said .text").Select(t => t.TextContent.Trim()));
        Assert.Empty(cut.FindAll(".transcript details[open]"));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void A_report_stands_before_the_transcript_only_where_it_asks_something(bool passed, bool before)
    {
        var cut = Show(Implement([.. Interleaved, new StepFinished { StepId = "implement", Attempt = 1, Succeeded = passed, Result = "ended", Seq = 8 }]));

        var markup = cut.Markup;
        Assert.Equal(before, markup.IndexOf("agent-report", StringComparison.Ordinal) < markup.IndexOf("transcript-frame", StringComparison.Ordinal));
    }
}
