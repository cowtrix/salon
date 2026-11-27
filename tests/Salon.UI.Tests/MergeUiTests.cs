using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.Layout;

namespace Salon.UI.Tests;

internal static class MergeSamples
{
    public static TaskView Approved(params TaskEvent[] merge) =>
        Samples.Build("20261125-0800-reviewed",
        [
            .. Samples.ToTheGate("20261125-0800-reviewed"),
            new GateDecided { StepId = "approve", Approved = true, By = "Sean" },
            new TaskFinished { Outcome = TaskOutcome.Approved },
            new OutcomeRecorded { Commit = "eeeeeeee44444444" },
            .. merge,
        ]);

    public static TaskView Merged() => Approved(new Merged { Into = "main", Commit = "ffffffff55555555" });

    public static TaskView Held() => Approved(new MergeHeld { Into = "main", Reason = "It conflicts with main in src/a.cs." });
}

public class MergeFormatTests
{
    [Fact]
    public void An_approved_task_is_labelled_by_what_became_of_its_branch()
    {
        Assert.Equal("Merged", Format.Label(MergeSamples.Merged()));
        Assert.Equal("Not merged", Format.Label(MergeSamples.Held()));
        Assert.Equal("Approved", Format.Label(MergeSamples.Approved()));
    }

    [Fact]
    public void A_held_merge_is_styled_as_awaiting_and_the_rest_as_passed()
    {
        Assert.Equal("awaiting", Format.Css(MergeSamples.Held()));
        Assert.Equal("passed", Format.Css(MergeSamples.Merged()));
        Assert.Equal("passed", Format.Css(MergeSamples.Approved()));
    }

    [Fact]
    public void A_held_merge_waits_on_the_person_and_a_merged_or_untried_one_does_not()
    {
        Assert.True(Format.Waiting(MergeSamples.Held()));
        Assert.False(Format.Waiting(MergeSamples.Merged()));
        Assert.False(Format.Waiting(MergeSamples.Approved()));
    }

    [Fact]
    public void A_held_merge_later_merged_no_longer_waits()
    {
        var view = MergeSamples.Approved(
            new MergeHeld { Into = "main", Reason = "x" },
            new Merged { Into = "main", Commit = "ffffffff55555555" });

        Assert.False(Format.Waiting(view));
        Assert.Equal("Merged", Format.Label(view));
    }
}

public class MergeDetailTests : BunitContext
{
    private readonly FakeCommands _commands = new();

    private void Setup(bool withCommands)
    {
        var feed = new FakeFeed();
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        if (withCommands)
        {
            Services.AddSingleton<ITaskCommands>(_commands);
        }

        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<TaskDetail> Detail(TaskView task, bool withCommands = true)
    {
        Setup(withCommands);
        return Render<TaskDetail>(p => p.Add(x => x.Task, task).Add(x => x.Folder, FakeFeed.DemoPath));
    }

    private static string[] Facts(IRenderedComponent<TaskDetail> cut) =>
        [.. cut.FindAll("details.about dl.facts dt").Select(d => d.TextContent)];

    [Fact]
    public void A_held_merge_shows_the_banner_with_the_reason_and_buttons_to_merge_or_decline()
    {
        var cut = Detail(MergeSamples.Held());

        var banner = cut.Find(".banner.awaiting");
        Assert.Contains("Approved, not merged.", banner.TextContent);
        Assert.Contains("It conflicts with main in src/a.cs.", banner.TextContent);
        Assert.Equal(["Merge", "Decline"], banner.QuerySelectorAll("button").Select(b => b.TextContent));
    }

    [Fact]
    public void The_merge_button_sends_the_merge_move_and_stays_in_place()
    {
        var task = MergeSamples.Held();
        var cut = Detail(task);

        cut.FindAll("button").Single(b => b.TextContent == "Merge").Click();

        Assert.Equal([(task.Repository, task.TaskId, Intervention.Merge, "", 0L)], _commands.Intervened);
        Assert.DoesNotContain("Merging.", cut.Markup);
        Assert.Contains(cut.FindAll("button"), b => b.TextContent == "Merge");
    }

    [Fact]
    public void With_no_commands_service_the_banner_says_what_to_type()
    {
        var task = MergeSamples.Held();

        var cut = Detail(task, withCommands: false);

        Assert.DoesNotContain(cut.FindAll("button"), b => b.TextContent == "Merge");
        Assert.Contains($"In a terminal in {FakeFeed.DemoPath}:", cut.Markup);
        Assert.Equal([$"salon merge {task.TaskId}", $"salon abandon {task.TaskId}"], cut.FindAll(".banner.awaiting code").Select(c => c.TextContent));
    }

    [Fact]
    public void A_merged_task_shows_where_it_went_and_no_banner()
    {
        var cut = Detail(MergeSamples.Merged());

        Assert.Empty(cut.FindAll(".banner.awaiting"));
        Assert.DoesNotContain("not merged", cut.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(["Id", "Repository", "Workflow", "Branch", "Merged", "Commits", "Started", "Events", "Tokens"], Facts(cut).Where(f => f != "Address"));
        var merged = cut.FindAll("details.about dl.facts div").Single(d => d.QuerySelector("dt")!.TextContent == "Merged").QuerySelector("dd")!;
        Assert.Equal("main", merged.QuerySelector("code")!.TextContent);
        Assert.Contains(Format.Commit("ffffffff55555555"), merged.TextContent);
    }

    [Fact]
    public void An_approved_task_no_merge_was_tried_for_shows_neither_the_banner_nor_the_fact()
    {
        var cut = Detail(MergeSamples.Approved());

        Assert.Empty(cut.FindAll(".banner.awaiting"));
        Assert.DoesNotContain("Merged", Facts(cut));
    }

    [Fact]
    public void A_task_held_without_a_branch_still_shows_the_reason()
    {
        var cut = Detail(MergeSamples.Approved(new MergeHeld { Reason = "The repository is on no branch." }));

        Assert.Contains("The repository is on no branch.", cut.Find(".banner.awaiting").TextContent);
    }

    [Fact]
    public void A_running_task_shows_its_branch_and_explains_nothing()
    {
        var cut = Detail(Samples.Running() with { DrivenBy = 4242 });

        Assert.Contains("<dt>Branch</dt>", cut.Markup);
        Assert.DoesNotContain("Its work is on its own branch", cut.Markup);
    }
}

public class MergeWaitingCountsTests : BunitContext
{
    private readonly FakeFeed _feed = new();

    public MergeWaitingCountsTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddWorld(_feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void The_sidebar_counts_a_held_merge_as_waiting_and_not_a_merged_one()
    {
        _feed.With(MergeSamples.Held(), MergeSamples.Merged() with { TaskId = "20261125-0801-reviewed" }, Samples.Approved("20261125-0802-reviewed"));

        var side = Render<Sidebar>();

        Assert.Equal(["1"], side.FindAll(".count.waiting-on-you").Select(c => c.TextContent).Distinct());
    }

    [Fact]
    public void With_only_merged_tasks_the_sidebar_has_no_count()
    {
        _feed.With(MergeSamples.Merged());

        Assert.Empty(Render<Sidebar>().FindAll(".count"));
    }
}
