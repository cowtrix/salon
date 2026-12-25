using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

public class ArchivingFallsToTheRepositoryTests : PlaneContext
{
    [Fact]
    public async Task Archiving_the_selected_task_of_another_repository_in_the_column_selects_that_repository()
    {
        Open("three-repositories");
        WithCommands();
        var cut = RenderList();
        var task = World.Tasks.First(t => t.Repository != World.Repositories[0].Key && ITaskCommands.MayArchive(t));
        var id = WorldView.TaskNodeId(task.Repository, task.TaskId);
        await cut.InvokeAsync(() => Session.Select(id));
        cut.WaitForAssertion(() => Assert.Contains(cut.Find("aside.column").QuerySelectorAll(".toolbar button"), b => b.TextContent == "Archive"));

        cut.FindAll("aside.column .toolbar button").Single(b => b.TextContent == "Archive").Click();

        cut.WaitForAssertion(() => Assert.Null(World.World.Find(id)));
        Assert.Equal(task.Repository, Session.Selected);
        Assert.Equal(task.Repository, Session.Focus);
    }
}

public class MayArchiveTests
{
    private static TaskView Task(TaskOutcome outcome, bool finished = false, int? drivenBy = null) =>
        new() { TaskId = "t", Repository = "r", Outcome = outcome, Finished = finished, DrivenBy = drivenBy };

    [Fact]
    public void A_task_being_driven_that_is_running_may_not_be_archived()
    {
        Assert.False(ITaskCommands.MayArchive(Task(TaskOutcome.Running, drivenBy: 4242)));
    }

    [Fact]
    public void A_paused_task_is_declined_before_it_is_archived()
    {
        Assert.False(ITaskCommands.MayArchive(Task(TaskOutcome.Paused)));
        Assert.Contains("Decline it first", ITaskCommands.ArchiveRefusal(Task(TaskOutcome.Paused)), StringComparison.Ordinal);
    }

    [Fact]
    public void A_running_task_nothing_drives_may_be_archived()
    {
        Assert.True(ITaskCommands.MayArchive(Task(TaskOutcome.Running)));
    }

    [Theory]
    [InlineData(TaskOutcome.AwaitingGate)]
    [InlineData(TaskOutcome.Approved)]
    public void A_task_that_waits_or_has_ended_may_be_archived_even_with_a_process_on_it(TaskOutcome outcome)
    {
        Assert.True(ITaskCommands.MayArchive(Task(outcome, drivenBy: 7)));
        Assert.True(ITaskCommands.MayArchive(Task(outcome)));
    }

    [Fact]
    public void A_finished_task_may_be_archived()
    {
        Assert.True(ITaskCommands.MayArchive(Task(TaskOutcome.Running, finished: true, drivenBy: 7)));
    }

    [Fact]
    public async Task A_host_that_does_not_say_otherwise_keeps_no_archive()
    {
        ITaskCommands commands = new NoArchive();
        var outcome = await commands.ArchiveAsync("r", "t", true);

        Assert.False(outcome.Done);
    }

    private sealed class NoArchive : ITaskCommands
    {
        public IReadOnlyList<string> Workflows(string repository) => [];

        public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => throw new NotSupportedException();

        public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => throw new NotSupportedException();

        public Task<CommandOutcome> AddRepositoryAsync(string path) => throw new NotSupportedException();

        public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => throw new NotSupportedException();

        public Task<CommandOutcome> SendAsync(string nodeId, string text) => throw new NotSupportedException();

        public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => throw new NotSupportedException();
    }
}

public class ArchiveControlTests : BunitContext
{
    private readonly ArchiveFeed _feed = new();
    private readonly RecordingCommands _commands = new();

    public ArchiveControlTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(_feed);
    }

    private static TaskView Finished(string id = "done") => new() { TaskId = id, Repository = "r", Outcome = TaskOutcome.Approved, Finished = true };

    private static TaskView Driven(string id = "busy") => new() { TaskId = id, Repository = "r", Outcome = TaskOutcome.Running, DrivenBy = 99 };

    private IRenderedComponent<Toolbar> Control(TaskView task, bool commands = true)
    {
        if (commands)
        {
            Services.AddSingleton<ITaskCommands>(_commands);
        }

        return Render<Toolbar>(p => p.Add(x => x.Task, task));
    }

    [Fact]
    public void A_task_that_may_be_archived_offers_Archive_which_archives_it()
    {
        var task = Finished();
        _feed.Tasks = [task];
        var cut = Control(task);

        cut.Button("Archive").Click();

        Assert.Equal("Archive", cut.Find("button").TextContent);
        Assert.Equal([("r", "done", true)], _commands.Archives);
        Assert.Empty(cut.FindAll(".banner"));
    }

    [Fact]
    public void A_running_task_with_a_process_on_it_offers_nothing()
    {
        var task = Driven();
        _feed.Tasks = [task];

        var cut = Control(task);

        Assert.Empty(cut.FindAll("button"));
        Assert.Empty(cut.Markup.Trim());
    }

    [Fact]
    public void With_no_commands_on_the_host_nothing_is_offered_for_a_task_that_is_not_archived()
    {
        var task = Finished();
        _feed.Tasks = [task];

        var cut = Control(task, commands: false);

        Assert.Empty(cut.FindAll("button"));
    }

    [Fact]
    public void An_archived_task_says_so_and_offers_to_bring_it_back()
    {
        var task = Finished();
        _feed.Archived = [task];
        var cut = Control(task);

        Assert.Equal("Archived", cut.Find("span.archived").TextContent);
        // The person types the command the tip names.
        Assert.Contains("/find", cut.Find("span.archived").GetAttribute("data-tip"));

        cut.Find("button").Click();

        Assert.Equal("Unarchive", cut.Find("button").TextContent);
        Assert.Equal([("r", "done", false)], _commands.Archives);
    }

    [Fact]
    public void An_archived_task_is_told_by_its_repository_as_well_as_its_id()
    {
        var other = Finished() with { Repository = "elsewhere" };
        _feed.Archived = [other];
        _feed.Tasks = [Finished()];

        var cut = Control(Finished());

        Assert.Equal("Archive", cut.Find("button").TextContent);
    }

    [Fact]
    public void An_archived_task_on_a_host_with_no_commands_says_so_and_offers_no_button()
    {
        var task = Finished();
        _feed.Archived = [task];

        var cut = Control(task, commands: false);

        Assert.Equal("Archived", cut.Find("span").TextContent);
        Assert.Empty(cut.FindAll("button"));
    }

    [Fact]
    public void A_refusal_is_shown_and_success_shows_nothing()
    {
        var task = Finished();
        _feed.Tasks = [task];
        _commands.Reply = new CommandOutcome(false, "This server keeps no archive.");
        var cut = Control(task);

        cut.Find("button").Click();

        Assert.Equal("This server keeps no archive.", cut.Find(".banner.failed[role=alert]").TextContent);

        _commands.Reply = new CommandOutcome(true, "");
        cut.Find("button").Click();

        Assert.Empty(cut.FindAll(".banner"));
    }

    [Fact]
    public void A_question_open_on_one_waiting_task_is_gone_when_another_is_shown_and_nothing_was_sent()
    {
        var first = Samples.AtGate("20261125-0900-reviewed");
        var second = Samples.AtGate("20261125-1000-reviewed");
        _feed.Tasks = [first, second];
        var cut = Control(first);
        cut.Button("Archive").Click();
        Assert.Single(cut.FindAll("[role=alertdialog]"));

        cut.Render(p => p.Add(x => x.Task, second));

        Assert.Empty(cut.FindAll("[role=alertdialog]"));
        Assert.Contains("Archive", cut.Labels());
        Assert.Empty(_commands.Archives);
    }

    [Fact]
    public void A_question_open_on_a_task_that_stops_waiting_disappears()
    {
        var waiting = Samples.AtGate();
        _feed.Tasks = [waiting];
        var cut = Control(waiting);
        cut.Button("Archive").Click();
        Assert.Single(cut.FindAll("[role=alertdialog]"));

        var ended = Samples.Approved(waiting.TaskId);
        Assert.False(Format.Waiting(ended));
        _feed.Tasks = [ended];
        cut.Render(p => p.Add(x => x.Task, ended));

        Assert.Empty(cut.FindAll("[role=alertdialog]"));
        Assert.Empty(_commands.Archives);
    }

    [Fact]
    public void It_renders_again_when_the_feed_changes()
    {
        var task = Finished();
        _feed.Tasks = [task];
        var cut = Control(task);
        Assert.Equal("Archive", cut.Find("button").TextContent);

        _feed.Tasks = [];
        _feed.Archived = [task];
        _feed.Publish();

        cut.WaitForAssertion(() => Assert.Equal("Unarchive", cut.Find("button").TextContent));
    }
}

public class TaskPageArchiveTests : BunitContext
{
    private readonly ArchiveFeed _feed = new() { Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath)] };
    private readonly RecordingCommands _commands = new();

    public TaskPageArchiveTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton<ITaskCommands>(_commands);
        Services.AddSingleton<IWorldFeed>(new TaskWorldFeed(_feed));
        Services.AddSingleton<WorldSession>();
    }

    private IRenderedComponent<TaskPage> Page(TaskView task) =>
        Render<TaskPage>(p => p.Add(x => x.Repository, FakeFeed.Demo).Add(x => x.TaskId, task.TaskId));

    [Fact]
    public void An_archived_task_has_its_own_page_that_says_it_is_archived_and_offers_to_bring_it_back()
    {
        var task = Samples.Approved();
        _feed.Archived = [task];

        var page = Page(task);

        Assert.Equal("Archived", page.Find("span.archived").TextContent);
        page.Button("Unarchive").Click();
        Assert.Equal([(FakeFeed.Demo, task.TaskId, false)], _commands.Archives);
        Assert.NotEmpty(page.FindAll("h1, h2"));
    }

    [Fact]
    public void A_finished_task_that_is_not_archived_has_a_page_that_offers_Archive()
    {
        var task = Samples.Approved();
        _feed.Tasks = [task];

        var page = Page(task);

        Assert.Empty(page.FindAll("span.archived"));
        page.Button("Archive").Click();
        Assert.Equal([(FakeFeed.Demo, task.TaskId, true)], _commands.Archives);
    }

    [Fact]
    public void A_task_being_driven_has_a_page_that_offers_no_Archive()
    {
        var task = Samples.Running() with { DrivenBy = 4242 };
        _feed.Tasks = [task];

        var page = Page(task);

        Assert.DoesNotContain(page.FindAll("button"), b => b.TextContent == "Archive");
    }
}

public class ColumnArchiveTests : PlaneContext
{
    private static AngleSharp.Dom.IElement Column(IRenderedComponent<TasksPage> cut) => cut.Find("aside.column");

    private IRenderedComponent<TasksPage> List(string scene)
    {
        Open(scene);
        WithCommands();
        return RenderList();
    }

    [Fact]
    public async Task A_finished_task_in_the_column_offers_Archive_and_archiving_it_takes_it_out_of_every_view()
    {
        var cut = List("sixty-finished");
        var task = World.Tasks.First(t => t.Finished);
        var node = WorldView.TaskNodeId(task.Repository, task.TaskId);
        await cut.InvokeAsync(() => Session.Select(node));
        cut.WaitForAssertion(() => Assert.Contains(Column(cut).QuerySelectorAll(".toolbar button"), b => b.TextContent == "Archive"));

        Column(cut).QuerySelectorAll(".toolbar button").Single(b => b.TextContent == "Archive").Click();

        cut.WaitForAssertion(() => Assert.Null(World.World.Find(node)));
        Assert.DoesNotContain(World.Tasks, t => t.TaskId == task.TaskId);
        Assert.Contains(World.Archived, t => t.TaskId == task.TaskId);
        Assert.Equal(task.Repository, Session.Selected);
        Assert.Equal(task.Repository, Session.Focus);
    }

    [Fact]
    public async Task A_task_that_is_being_driven_has_no_Archive_in_the_column()
    {
        var cut = List("quiet-task");
        var task = World.Tasks.First(t => !ITaskCommands.MayArchive(t));
        await cut.InvokeAsync(() => Session.Select(WorldView.TaskNodeId(task.Repository, task.TaskId)));

        cut.WaitForAssertion(() => Assert.NotNull(Column(cut).QuerySelector("a.full-width")));
        Assert.DoesNotContain(Column(cut).QuerySelectorAll("button"), b => b.TextContent == "Archive");
    }
}
