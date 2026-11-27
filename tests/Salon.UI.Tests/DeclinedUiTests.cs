using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

internal sealed class OrderedCommands : ITaskCommands
{
    public List<string> Calls { get; } = [];

    public CommandOutcome Decline { get; set; } = new(true, "");

    public IReadOnlyList<string> Workflows(string repository) => [];

    public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => throw new NotSupportedException();

    public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason) => throw new NotSupportedException();

    public Task<CommandOutcome> AddRepositoryAsync(string path) => throw new NotSupportedException();

    public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => throw new NotSupportedException();

    public Task<CommandOutcome> SendAsync(string nodeId, string text) => throw new NotSupportedException();

    public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => throw new NotSupportedException();

    public Task<CommandOutcome> InterveneAsync(string repository, string taskId, Intervention what, string note = "", long tokens = 0)
    {
        Calls.Add(what.ToString());
        return Task.FromResult(Decline);
    }

    public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive)
    {
        Calls.Add(archive ? "Archive" : "Unarchive");
        return Task.FromResult(new CommandOutcome(true, ""));
    }
}

public class DeclinedDetailTests : BunitContext
{
    public DeclinedDetailTests()
    {
        var feed = new FakeFeed();
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<TaskDetail> Detail(TaskView task) =>
        Render<TaskDetail>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));

    private static TaskView ApprovedThenDeclined(params TaskEvent[] more) =>
        MergeSamples.Approved([new MergeHeld { Into = "main", Reason = "It conflicts with main in src/a.cs." }, new GivenUp { By = "Sean", Reason = "not wanted" }, .. more]);

    [Fact]
    public void A_task_declined_after_its_merge_was_held_says_it_was_approved_and_is_not_merged()
    {
        var task = ApprovedThenDeclined();

        var cut = Detail(task);

        var banner = cut.Find(".banner.failed");
        Assert.Contains("Declined by Sean.", banner.TextContent);
        Assert.Contains("not wanted", banner.TextContent);
        Assert.Contains("It had been approved and was not merged.", banner.TextContent);
        Assert.Contains("It conflicts with main in src/a.cs.", banner.TextContent);
        Assert.Empty(cut.FindAll(".banner.awaiting"));
        Assert.Empty(banner.QuerySelectorAll("button"));
        Assert.Equal("Declined", Format.Label(task));
        Assert.Equal("failed", Format.Css(task));
        Assert.False(Format.Waiting(task));
    }

    [Fact]
    public void A_tagged_branch_shows_its_tag_as_a_fact_and_an_untagged_one_shows_none()
    {
        var tagged = Detail(ApprovedThenDeclined(new BranchTagged { Tag = "salon/declined/sal/tk-5", Commit = "eeeeeeee44444444" }));
        var plain = Detail(MergeSamples.Held());

        var tag = tagged.FindAll("details.about dl.facts div").Single(d => d.QuerySelector("dt")!.TextContent == "Tag");
        Assert.Equal("salon/declined/sal/tk-5", tag.QuerySelector("dd code")!.TextContent);
        Assert.DoesNotContain("Tag", plain.FindAll("details.about dl.facts dt").Select(d => d.TextContent));
    }

    [Fact]
    public void A_task_declined_at_its_gate_reads_declined_with_the_step_it_stopped_at()
    {
        var task = Samples.Build("20261125-0900-reviewed",
        [
            .. Samples.ToTheGate("20261125-0900-reviewed"),
            new Escalated { StepId = "approve", Reason = "Declined at the gate, by Sean." },
            new GivenUp { By = "Sean" },
            new TaskFinished { Outcome = TaskOutcome.Escalated },
        ]);

        var cut = Detail(task);

        var banner = cut.Find(".banner.failed");
        Assert.Contains("Declined by Sean.", banner.TextContent);
        Assert.Contains("It had stopped at step approve.", banner.TextContent);
        Assert.Equal("Declined", Format.Label(task));
    }
}

public class DeclineAndArchiveTests : BunitContext
{
    private readonly ArchiveFeed _feed = new();
    private readonly OrderedCommands _commands = new();

    public DeclineAndArchiveTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton<ITaskCommands>(_commands);
    }

    private IRenderedComponent<ArchiveControl> Control(TaskView task)
    {
        var mine = task with { Repository = "r" };
        _feed.Tasks = [mine];
        return Render<ArchiveControl>(p => p.Add(x => x.Task, mine));
    }

    public static TheoryData<string> Waiting() => ["at a gate", "escalated", "a held merge"];

    private static TaskView Waits(string how) => how switch
    {
        "at a gate" => Samples.AtGate(),
        "escalated" => Samples.Escalated(),
        _ => MergeSamples.Held(),
    };

    private static string Buttons(IRenderedComponent<ArchiveControl> cut) => string.Join("|", cut.FindAll("button").Select(b => b.TextContent));

    [Theory]
    [MemberData(nameof(Waiting))]
    public void Pressing_Archive_on_a_task_that_waits_on_the_person_asks_first_and_archives_nothing(string how)
    {
        var task = Waits(how);
        Assert.True(Format.Waiting(task));
        var cut = Control(task);

        cut.Find("button").Click();

        Assert.Empty(_commands.Calls);
        Assert.Contains("This task waits on you. It will be declined, then archived.", cut.Markup);
        Assert.Equal("Decline and archive|Cancel", Buttons(cut));
    }

    [Fact]
    public void Decline_and_archive_declines_then_archives_in_that_order()
    {
        var cut = Control(Samples.AtGate());
        cut.Find("button").Click();

        cut.FindAll("button").Single(b => b.TextContent == "Decline and archive").Click();

        Assert.Equal(["GiveUp", "Archive"], _commands.Calls);
    }

    [Fact]
    public void A_refused_decline_shows_the_message_and_archives_nothing()
    {
        _commands.Decline = new CommandOutcome(false, "Task is not running and does not wait on anyone.");
        var cut = Control(Samples.Escalated());
        cut.Find("button").Click();

        cut.FindAll("button").Single(b => b.TextContent == "Decline and archive").Click();

        Assert.Equal(["GiveUp"], _commands.Calls);
        Assert.Contains("Task is not running and does not wait on anyone.", cut.Markup);
    }

    [Fact]
    public void Cancel_goes_back_to_the_Archive_button_and_sends_nothing()
    {
        var cut = Control(MergeSamples.Held());
        cut.Find("button").Click();

        cut.FindAll("button").Single(b => b.TextContent == "Cancel").Click();

        Assert.Empty(_commands.Calls);
        Assert.Equal("Archive", Buttons(cut));
    }

    [Theory]
    [InlineData("approved")]
    [InlineData("rejected")]
    [InlineData("declined after a held merge")]
    public void A_task_that_does_not_wait_is_archived_at_once(string how)
    {
        var task = how switch
        {
            "approved" => Samples.Approved(),
            "rejected" => Samples.Rejected(),
            _ => MergeSamples.Approved(new MergeHeld { Into = "main", Reason = "x" }, new GivenUp { By = "Sean" }),
        };
        Assert.False(Format.Waiting(task));
        var cut = Control(task);

        cut.Find("button").Click();

        Assert.Equal(["Archive"], _commands.Calls);
        Assert.DoesNotContain("waits on you", cut.Markup);
    }
}

public class DeclineControlsTests : BunitContext
{
    private readonly OrderedCommands _commands = new();

    public DeclineControlsTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<InterveneCommands> Controls(TaskView task, bool commands)
    {
        if (commands)
        {
            Services.AddSingleton<ITaskCommands>(_commands);
        }

        return Render<InterveneCommands>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));
    }

    [Fact]
    public void A_held_merge_offers_Merge_and_Decline_and_Decline_sends_the_give_up_move_and_says_declined()
    {
        var cut = Controls(MergeSamples.Held(), commands: true);

        Assert.Equal(["Merge", "Decline"], cut.FindAll("button").Select(b => b.TextContent));
        cut.FindAll("button").Single(b => b.TextContent == "Decline").Click();

        Assert.Equal(["GiveUp"], _commands.Calls);
        Assert.Contains("Declined.", cut.Markup);
    }

    [Fact]
    public void A_held_merge_with_no_commands_says_to_type_merge_or_abandon()
    {
        var task = MergeSamples.Held();

        var cut = Controls(task, commands: false);

        Assert.Equal([$"salon merge {task.TaskId}", $"salon abandon {task.TaskId}"], cut.FindAll("code").Select(c => c.TextContent));
    }
}
