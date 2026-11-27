using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Components;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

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
    public void A_running_task_nothing_drives_may_be_archived()
    {
        Assert.True(ITaskCommands.MayArchive(Task(TaskOutcome.Running)));
    }

    [Theory]
    [InlineData(TaskOutcome.AwaitingGate)]
    [InlineData(TaskOutcome.Escalated)]
    [InlineData(TaskOutcome.Approved)]
    [InlineData(TaskOutcome.Rejected)]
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
        Assert.Contains("no archive", outcome.Message);
    }

    private sealed class NoArchive : ITaskCommands
    {
        public IReadOnlyList<string> Workflows(string repository) => [];

        public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => throw new NotSupportedException();

        public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason) => throw new NotSupportedException();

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

    private IRenderedComponent<ArchiveControl> Control(TaskView task, bool commands = true, bool banner = false)
    {
        if (commands)
        {
            Services.AddSingleton<ITaskCommands>(_commands);
        }

        return Render<ArchiveControl>(p => p.Add(x => x.Task, task).Add(x => x.Banner, banner));
    }

    [Fact]
    public void A_task_that_may_be_archived_offers_Archive_which_archives_it()
    {
        var task = Finished();
        _feed.Tasks = [task];
        var cut = Control(task);

        cut.Find("p.archive-control button").Click();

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

        Assert.Equal("Archived", cut.Find(".archive-control span").TextContent);
        Assert.Contains("/find", cut.Find(".archive-control span").GetAttribute("data-tip"));
        Assert.DoesNotContain("left out of every", cut.Find(".archive-control").TextContent, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("banner", cut.Find("div").ClassList);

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
    public void On_its_own_page_an_archived_task_says_so_across_the_page()
    {
        var task = Finished();
        _feed.Archived = [task];

        var cut = Control(task, banner: true);

        Assert.Contains("archived", cut.Find("div.banner.archived").ClassList);
        Assert.Equal("Archived", cut.Find("div.banner span").TextContent);
        Assert.Equal("Unarchive", cut.Find("button").TextContent);
    }

    [Fact]
    public void An_archived_task_on_a_host_with_no_commands_says_so_and_offers_no_button()
    {
        var task = Finished();
        _feed.Archived = [task];

        var cut = Control(task, commands: false, banner: true);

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
        cut.Find("button").Click();
        Assert.Contains("waits on you", cut.Markup);

        cut.Render(p => p.Add(x => x.Task, second));

        Assert.DoesNotContain("waits on you", cut.Markup);
        Assert.Equal("Archive", cut.Find("button").TextContent);
        Assert.Empty(_commands.Archives);
    }

    [Fact]
    public void A_question_open_on_a_task_that_stops_waiting_disappears()
    {
        var waiting = Samples.AtGate();
        _feed.Tasks = [waiting];
        var cut = Control(waiting);
        cut.Find("button").Click();
        Assert.Contains("waits on you", cut.Markup);

        var ended = Samples.Approved(waiting.TaskId);
        Assert.False(Format.Waiting(ended));
        cut.Render(p => p.Add(x => x.Task, ended));

        Assert.DoesNotContain("waits on you", cut.Markup);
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

        Assert.Equal("Archived", page.Find("div.banner.archived span").TextContent);
        page.Find("div.banner.archived button").Click();
        Assert.Equal([(FakeFeed.Demo, task.TaskId, false)], _commands.Archives);
        Assert.NotEmpty(page.FindAll("h1, h2"));
    }

    [Fact]
    public void A_finished_task_that_is_not_archived_has_a_page_that_offers_Archive()
    {
        var task = Samples.Approved();
        _feed.Tasks = [task];

        var page = Page(task);

        Assert.Empty(page.FindAll(".banner.archived"));
        page.Find("p.archive-control button").Click();
        Assert.Equal([(FakeFeed.Demo, task.TaskId, true)], _commands.Archives);
    }

    [Fact]
    public void A_task_being_driven_has_a_page_that_offers_no_Archive()
    {
        var task = Samples.Running() with { DrivenBy = 4242 };
        _feed.Tasks = [task];

        var page = Page(task);

        Assert.Empty(page.FindAll(".archive-control"));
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
        cut.WaitForAssertion(() => Assert.NotNull(Column(cut).QuerySelector(".archive-control button")));

        Column(cut).QuerySelector(".archive-control button")!.Click();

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
        Assert.Empty(Column(cut).QuerySelectorAll(".archive-control"));
    }
}

public class MockArchiveTests
{
    private static MockWorld Load(string scene = "sixty-finished") => Scenes.Load(scene)!;

    [Fact]
    public async Task Archiving_a_finished_task_takes_it_out_of_the_tasks_and_the_world_and_puts_it_among_the_archived()
    {
        var world = Load();
        var task = world.Tasks[3];
        var node = WorldView.TaskNodeId(task.Repository, task.TaskId);
        var count = world.Tasks.Count;
        Assert.NotNull(world.World.Find(node));

        var outcome = await world.ArchiveAsync(task.Repository, task.TaskId, true);

        Assert.True(outcome.Done);
        Assert.Equal(count - 1, world.Tasks.Count);
        Assert.DoesNotContain(world.Tasks, t => t.TaskId == task.TaskId);
        Assert.Equal([task.TaskId], world.Archived.Select(t => t.TaskId));
        Assert.Null(world.World.Find(node));
        Assert.DoesNotContain(world.World.Nodes, n => n.TaskId == task.TaskId);
        Assert.Equal(task.TaskId, world.Find(task.Repository, task.TaskId)!.TaskId);
    }

    [Fact]
    public async Task Bringing_it_back_puts_it_where_it_was()
    {
        var world = Load();
        var task = world.Tasks[3];
        var before = world.Tasks.Select(t => t.TaskId).ToList();
        await world.ArchiveAsync(task.Repository, task.TaskId, true);

        var outcome = await world.ArchiveAsync(task.Repository, task.TaskId, false);

        Assert.True(outcome.Done);
        Assert.Equal(before, world.Tasks.Select(t => t.TaskId));
        Assert.Empty(world.Archived);
        Assert.NotNull(world.World.Find(WorldView.TaskNodeId(task.Repository, task.TaskId)));
    }

    [Fact]
    public async Task Archiving_or_bringing_back_twice_is_not_an_error_and_counts_once()
    {
        var world = Load();
        var task = world.Tasks.First(t => t.Finished);

        Assert.True((await world.ArchiveAsync(task.Repository, task.TaskId, true)).Done);
        Assert.True((await world.ArchiveAsync(task.Repository, task.TaskId, true)).Done);
        Assert.Single(world.Archived);

        Assert.True((await world.ArchiveAsync(task.Repository, task.TaskId, false)).Done);
        Assert.True((await world.ArchiveAsync(task.Repository, task.TaskId, false)).Done);
        Assert.Empty(world.Archived);
    }

    [Fact]
    public async Task A_task_that_is_running_with_something_driving_it_is_refused_and_stays()
    {
        var world = Load("quiet-task");
        var task = world.Tasks.First(t => !ITaskCommands.MayArchive(t));

        var outcome = await world.ArchiveAsync(task.Repository, task.TaskId, true);

        Assert.False(outcome.Done);
        Assert.Contains("running", outcome.Message);
        Assert.Contains(world.Tasks, t => t.TaskId == task.TaskId);
        Assert.Empty(world.Archived);
    }

    [Fact]
    public async Task A_task_that_is_not_there_is_refused_by_name()
    {
        var world = Load();

        var outcome = await world.ArchiveAsync("demo", "no-such-task", true);

        Assert.False(outcome.Done);
        Assert.Contains("no-such-task", outcome.Message);
        Assert.Empty(world.Archived);
    }

    [Fact]
    public async Task Bringing_back_a_task_that_is_not_archived_is_done_and_changes_nothing()
    {
        var world = Load();
        var tasks = world.Tasks.Select(t => t.TaskId).ToList();

        var outcome = await world.ArchiveAsync("demo", world.Tasks[3].TaskId, false);

        Assert.True(outcome.Done);
        Assert.Equal(tasks, world.Tasks.Select(t => t.TaskId));
    }

    [Fact]
    public async Task The_feed_is_told_of_a_change_only_when_a_command_was_done()
    {
        var world = Load("quiet-task");
        var told = 0;
        world.Changed += () => told++;
        var task = world.Tasks.First(t => !ITaskCommands.MayArchive(t));

        await world.ArchiveAsync(task.Repository, task.TaskId, true);
        Assert.Equal(0, told);

        var finished = Load();
        finished.Changed += () => told++;
        var done = finished.Tasks.First(t => t.Finished);
        await finished.ArchiveAsync(done.Repository, done.TaskId, true);
        Assert.Equal(1, told);
    }

    [Fact]
    public async Task An_archived_task_is_counted_by_no_repository_in_the_world()
    {
        var world = Load("three-repositories");
        var task = world.Tasks.First(t => t.Finished);
        var before = world.World.Nodes.Count(n => n.Kind == NodeKind.Task);

        await world.ArchiveAsync(task.Repository, task.TaskId, true);

        Assert.Equal(before - 1, world.World.Nodes.Count(n => n.Kind == NodeKind.Task));
        Assert.Equal(before - 1, world.Tasks.Count);
    }
}
