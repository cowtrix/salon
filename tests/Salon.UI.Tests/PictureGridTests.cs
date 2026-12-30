using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using ErrorEventArgs = Microsoft.AspNetCore.Components.Web.ErrorEventArgs;

namespace Salon.UI.Tests;

/// <summary>The pictures of a <c>look</c> call, drawn in a step's transcript from its log.</summary>
public class PictureGridTests : BunitContext
{
    private const string Focus = "Blazor._internal.domWrapper.focus";
    private const string Commit = "bbbbbbbb11111111";

    private static readonly LookPicture[] Looked =
    [
        new("1-1.png", "/", "home", 1440, 900, false),
        new("1-2.png", "/settings", "", 390, 844, true),
        new("1-3.png", "/long", "home", 3840, 2160, false) { NotKept = "It is more than 5 MB." },
    ];

    public PictureGridTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
    }

    /// <summary>One attempt with one call. <paramref name="started"/> is the number the call's start has in the log.</summary>
    private static List<TaskEvent> Events(IReadOnlyList<LookPicture>? pictures, int attempt = 1, int started = 3)
    {
        var call = new ToolCallFinished { StepId = "implement", Attempt = attempt, Call = started, ExitCode = 0, End = ToolCallFinished.Completed };
        return
        [
            new TaskStarted { TaskId = "t", WorkflowId = "reviewed", BaseCommit = "aaaaaaaa00000000", TaskBranch = "salon/t" },
            new StepStarted { StepId = "implement", Attempt = attempt, BaseCommit = "aaaaaaaa00000000", Model = "model-strong" },
            new ToolCallStarted { StepId = "implement", Attempt = attempt, Tool = "look" },
            pictures is null ? call : call with { Pictures = pictures },
            new StepFinished { StepId = "implement", Attempt = attempt, Succeeded = true, Commit = Commit },
        ];
    }

    private static TaskView Built(IEnumerable<TaskEvent> events) => Samples.Build("t", [.. events]);

    private IRenderedComponent<StepDetail> Show(TaskView task) => Render<StepDetail>(p => p
        .Add(x => x.Repository, "r").Add(x => x.TaskId, "t").Add(x => x.Step, task.Steps[0]).Add(x => x.Whole, task));

    private static string Caption(IRenderedComponent<StepDetail> cut) => cut.Find("dialog .picture-caption").TextContent;

    private static void Press(IRenderedComponent<StepDetail> cut, string button) =>
        cut.FindAll("dialog button").Single(b => b.TextContent == button).Click();

    [Fact]
    public void Thumbnails_show_while_the_call_is_closed_and_one_that_was_not_kept_is_not_asked_for()
    {
        var cut = Show(Built(Events(Looked)));

        Assert.Empty(cut.FindAll(".transcript details[open], dialog"));
        Assert.Equal(["looks/r/t/1-1.png", "looks/r/t/1-2.png"], cut.FindAll(".pictures img").Select(i => i.GetAttribute("src")));
        Assert.Contains("It is more than 5 MB.", cut.FindAll(".pictures button")[2].TextContent);
        Assert.Contains("/settings · 390 × 844 · dark", cut.FindAll(".pictures button")[1].GetAttribute("aria-label"));
    }

    [Fact]
    public void A_log_from_before_pictures_were_recorded_draws_the_call_alone()
    {
        var cut = Show(Built(Events(null)));

        Assert.Contains("look", cut.Find(".transcript").TextContent, StringComparison.Ordinal);
        Assert.Empty(cut.FindAll(".pictures, dialog, img"));
    }

    [Fact]
    public void A_thumbnail_opens_a_dialog_which_takes_focus_steps_through_the_pictures_and_gives_focus_back()
    {
        var cut = Show(Built(Events(Looked)));
        // Read before anything is redrawn: bUnit marks an element with its reference only as it is made.
        var opener = cut.FindAll(".pictures button")[0].GetAttribute("blazor:elementReference");

        cut.FindAll(".pictures button")[0].Click();

        Assert.Equal("true", cut.Find("dialog").GetAttribute("aria-modal"));
        JSInterop.Invocations[Focus][^1].Arguments[0].ShouldBeElementReferenceTo(cut.Find("dialog button[autofocus]"));
        Assert.Equal("/ · home · 1440 × 900 · light · attempt 1 · commit bbbbbbbb", Caption(cut));

        Press(cut, "Next");
        Assert.Equal("/settings · 390 × 844 · dark · attempt 1 · commit bbbbbbbb", Caption(cut));
        Assert.Equal("looks/r/t/1-2.png", cut.Find("dialog img").GetAttribute("src"));

        Press(cut, "Previous");
        Press(cut, "Previous");
        Assert.StartsWith("/long", Caption(cut), StringComparison.Ordinal);
        Assert.Contains("It is more than 5 MB.", cut.Find("dialog .picture-view").TextContent);
        Assert.Empty(cut.FindAll("dialog img"));

        Press(cut, "Close");

        Assert.Empty(cut.FindAll("dialog"));
        Assert.Equal(opener, Assert.IsType<ElementReference>(JSInterop.Invocations[Focus][^1].Arguments[0]).Id);
    }

    [Fact]
    public void The_browser_closing_the_dialog_is_heard_so_that_it_opens_again()
    {
        var cut = Show(Built(Events(Looked)));
        cut.FindAll(".pictures button")[1].Click();

        cut.Find("dialog").TriggerEvent("onclose", EventArgs.Empty);

        Assert.Empty(cut.FindAll("dialog"));

        cut.FindAll(".pictures button")[1].Click();

        Assert.StartsWith("/settings", Caption(cut), StringComparison.Ordinal);
    }

    [Fact]
    public void A_picture_that_does_not_load_says_so_in_both_places_and_the_others_stay()
    {
        var cut = Show(Built(Events(Looked)));

        cut.FindAll(".pictures img")[0].TriggerEvent("onerror", new ErrorEventArgs());

        Assert.Equal("This picture is no longer kept.", cut.FindAll(".pictures button")[0].TextContent.Trim());
        Assert.Equal("looks/r/t/1-2.png", Assert.Single(cut.FindAll(".pictures img")).GetAttribute("src"));

        cut.FindAll(".pictures button")[0].Click();
        Assert.Equal("This picture is no longer kept.", cut.Find("dialog .picture-view").TextContent.Trim());

        Press(cut, "Next");
        Assert.Equal("looks/r/t/1-2.png", cut.Find("dialog img").GetAttribute("src"));
    }

    [Theory]
    [InlineData(true, false, "Removed once the task was accepted.")]
    [InlineData(true, true, "This picture is no longer kept.")]
    [InlineData(false, false, "This picture is no longer kept.")]
    public void Why_a_picture_is_gone_is_said_only_where_the_tasks_state_makes_it_certain(bool merged, bool ofPlan, string why)
    {
        var events = Events(Looked);
        if (merged)
        {
            events.Add(new Merged { Into = "main", Commit = "cccccccc22222222" });
        }

        var task = Built(events);
        var cut = Show(ofPlan ? task with { Plan = "TST-PL-1" } : task);

        cut.FindAll(".pictures img")[0].TriggerEvent("onerror", new ErrorEventArgs());

        Assert.Equal(why, cut.FindAll(".pictures button")[0].TextContent.Trim());
    }

    [Fact]
    public void The_dialog_stays_on_its_picture_while_the_transcript_grows_and_a_new_attempt_starts()
    {
        var events = Events(Looked);
        var cut = Show(Built(events));
        cut.FindAll(".pictures button")[1].Click();
        events.Add(new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = "One more thing." });
        // Past the first of its events, which starts the task.
        events.AddRange(Events([new("2-1.png", "/later", "home", 1440, 900, false)], attempt: 2, started: events.Count + 2).Skip(1));
        var grown = Built(events);

        cut.Render(p => p.Add(x => x.Step, grown.Steps[0]).Add(x => x.Whole, grown));

        Assert.StartsWith("/settings", Caption(cut), StringComparison.Ordinal);
        Assert.Contains("attempt 1", Caption(cut), StringComparison.Ordinal);

        Press(cut, "Close");

        Assert.Equal("looks/r/t/2-1.png", Assert.Single(cut.FindAll(".pictures img")).GetAttribute("src"));
    }
}
