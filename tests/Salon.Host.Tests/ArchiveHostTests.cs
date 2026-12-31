using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>Commands that write down what reached them.</summary>
internal sealed class InnerCommands : ITaskCommands
{
    public List<(string Repository, string TaskId, bool Archive)> Archives { get; } = [];

    public IReadOnlyList<string> Workflows(string repository) => [];

    public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => throw new NotSupportedException();

    public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => throw new NotSupportedException();

    public Task<CommandOutcome> AddRepositoryAsync(string path) => throw new NotSupportedException();

    public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => throw new NotSupportedException();

    public Task<CommandOutcome> SendAsync(string nodeId, string text) => throw new NotSupportedException();

    public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => throw new NotSupportedException();

    public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive)
    {
        Archives.Add((repository, taskId, archive));
        return Task.FromResult(new CommandOutcome(true, ""));
    }
}

public abstract class ArchiveHostContext : IDisposable
{
    private readonly List<SimulatedTestRepo> _repos = [];

    protected ArchiveHostContext() => Home = Path.Combine(Path.GetTempPath(), "salon-tests", "home-" + Guid.NewGuid().ToString("N")[..12]);

    protected string Home { get; }

    internal ArchivedTasks Archive => new(Home);

    internal ChangingList List { get; } = new();

    /// <summary>The source control that knows this test's repositories. There is none until a repository is made.</summary>
    internal ISourceControl Source => _repos[0].Source;

    internal SimulatedTestRepo Repo(string key = "one")
    {
        var repo = new SimulatedTestRepo(beside: _repos.FirstOrDefault());
        _repos.Add(repo);
        List.Add(repo, key);
        return repo;
    }

    internal static async Task Run(SimulatedTestRepo repo, string taskId, string description = "")
    {
        var workflow = Templates.Load("direct");
        await repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)))
            .StartAsync(workflow, new TaskOptions { TaskId = taskId, Description = description });
    }

    internal string PathOf(string key) => List.Items.Single(i => i.Key == key).Path;

    /// <summary>The feed looks for a repository with a few seconds' patience, which a loaded machine can outlast, so one look may show none of its tasks.</summary>
    internal static void LookFor(FolderTaskFeed feed, int tasks) =>
        Until.True(() => { feed.Refresh(); return feed.Tasks.Count + feed.Archived.Count >= tasks; }, "the feed to find the tasks");

    public virtual void Dispose()
    {
        foreach (var repo in Enumerable.Reverse(_repos))
        {
            repo.Dispose();
        }

        if (Directory.Exists(Home))
        {
            Directory.Delete(Home, true);
        }

        GC.SuppressFinalize(this);
    }
}

public sealed class FolderTaskFeedArchiveTests : IDisposable
{
    private readonly List<SimulatedTestRepo> _repos = [];

    private string Home { get; } = Path.Combine(Path.GetTempPath(), "salon-tests", "home-" + Guid.NewGuid().ToString("N")[..12]);

    private ArchivedTasks Archive => new(Home);

    private ChangingList List { get; } = new();

    private SimulatedTestRepo Repo(string key = "one")
    {
        var repo = new SimulatedTestRepo(beside: _repos.FirstOrDefault());
        _repos.Add(repo);
        List.Add(repo, key);
        return repo;
    }

    private static async Task Run(SimulatedTestRepo repo, string taskId, string description = "") =>
        await repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = taskId, Description = description });

    private FolderTaskFeed Feed(bool archive = true) => _repos[0].Source.FeedOf(List, archive ? Archive : null);

    private string PathOf(string key) => List.Items.Single(i => i.Key == key).Path;

    private static void LookFor(FolderTaskFeed feed, int tasks) =>
        Until.True(() => { feed.Refresh(); return feed.Tasks.Count + feed.Archived.Count >= tasks; }, "the feed to find the tasks");

    public void Dispose()
    {
        foreach (var repo in Enumerable.Reverse(_repos))
        {
            repo.Dispose();
        }

        if (Directory.Exists(Home))
        {
            Directory.Delete(Home, true);
        }
    }

    [Fact]
    public async Task An_archived_task_is_not_among_the_tasks_but_is_among_the_archived_and_is_still_found()
    {
        var repo = Repo();
        await Run(repo, "a-run", "keep");
        await Run(repo, "b-run", "put away");
        Archive.Set(PathOf("one"), "b-run", true);
        var feed = Feed();

        Assert.True(feed.Refresh());
        LookFor(feed, 2);

        Assert.Equal(["a-run"], feed.Tasks.Select(t => t.TaskId));
        Assert.Equal(["b-run"], feed.Archived.Select(t => t.TaskId));
        Assert.Equal("put away", feed.Archived[0].Description);
        Assert.Equal("one", feed.Archived[0].Repository);
        Assert.Equal("put away", feed.Find("one", "b-run")!.Description);
        Assert.NotNull(feed.Find("one", "a-run"));
        Assert.Null(feed.Find("one", "nothing"));
    }

    [Fact]
    public async Task The_world_holds_no_node_of_an_archived_task_and_the_task_count_goes_down()
    {
        var repo = Repo();
        await Run(repo, "a-run");
        await Run(repo, "b-run");
        var feed = Feed();
        LookFor(feed, 2);
        var world = new TaskWorldFeed(feed);
        Assert.Equal(2, world.World.Nodes.Count(n => n.Kind == NodeKind.Task));

        Archive.Set(PathOf("one"), "b-run", true);
        feed.Refresh();

        Assert.Equal(["a-run"], world.World.Nodes.Where(n => n.Kind == NodeKind.Task).Select(n => n.TaskId));
        Assert.DoesNotContain(world.World.Nodes, n => n.TaskId == "b-run");
    }

    [Fact]
    public async Task Bringing_a_task_back_returns_it_to_the_tasks_and_listeners_are_told_of_each_change_once()
    {
        var repo = Repo();
        await Run(repo, "a-run");
        var feed = Feed();
        LookFor(feed, 1);
        var told = 0;
        feed.Changed += () => told++;

        Archive.Set(PathOf("one"), "a-run", true);
        Assert.True(feed.Refresh());
        Assert.False(feed.Refresh());
        Assert.Equal(1, told);
        Assert.Empty(feed.Tasks);

        Archive.Set(PathOf("one"), "a-run", false);
        Assert.True(feed.Refresh());

        Assert.Equal(2, told);
        Assert.Equal(["a-run"], feed.Tasks.Select(t => t.TaskId));
        Assert.Empty(feed.Archived);
    }

    [Fact]
    public async Task A_feed_with_no_archive_archives_nothing()
    {
        var repo = Repo();
        await Run(repo, "a-run");
        Archive.Set(PathOf("one"), "a-run", true);
        var feed = Feed(archive: false);

        LookFor(feed, 1);

        Assert.Equal(["a-run"], feed.Tasks.Select(t => t.TaskId));
        Assert.Empty(feed.Archived);
    }

    [Fact]
    public async Task A_task_is_archived_in_its_own_repository_only_and_by_its_own_id()
    {
        var one = Repo("one");
        var two = Repo("two");
        await Run(one, "same");
        await Run(two, "same");
        await Run(two, "other");
        Archive.Set(PathOf("one"), "same", true);
        Archive.Set(PathOf("two"), "missing", true);
        var feed = Feed();

        LookFor(feed, 3);

        Assert.Equal([("one", "same")], feed.Archived.Select(t => (t.Repository, t.TaskId)));
        Assert.Equal(["other", "same"], feed.Tasks.Where(t => t.Repository == "two").Select(t => t.TaskId).Order());
        Assert.NotNull(feed.Find("two", "same"));
    }

    [Fact]
    public async Task The_case_of_the_repository_path_in_the_list_of_archived_tasks_counts_for_nothing_on_windows()
    {
        var repo = Repo();
        await Run(repo, "a-run");
        Archive.Set(PathOf("one").ToUpperInvariant(), "a-run", true);
        var feed = Feed();

        LookFor(feed, 1);

        Assert.Equal(OperatingSystem.IsWindows() ? 1 : 0, feed.Archived.Count);
    }

    [Fact]
    public async Task A_list_of_archived_tasks_that_cannot_be_read_leaves_the_last_reading_standing()
    {
        var repo = Repo();
        await Run(repo, "a-run");
        await Run(repo, "b-run");
        Archive.Set(PathOf("one"), "b-run", true);
        var feed = Feed();
        LookFor(feed, 2);

        File.WriteAllText(Archive.FilePath, "{ not json");
        feed.Refresh();

        Assert.Equal(["a-run"], feed.Tasks.Select(t => t.TaskId));
        Assert.Equal(["b-run"], feed.Archived.Select(t => t.TaskId));

        File.Delete(Archive.FilePath);
        Assert.True(feed.Refresh());
        Assert.Equal(["a-run", "b-run"], feed.Tasks.Select(t => t.TaskId).Order());
        Assert.Empty(feed.Archived);
    }

    [Fact]
    public async Task A_list_of_archived_tasks_that_cannot_be_read_at_the_first_look_archives_nothing_and_does_not_stop_the_feed()
    {
        var repo = Repo();
        await Run(repo, "a-run");
        Directory.CreateDirectory(Home);
        File.WriteAllText(Archive.FilePath, "garbage");
        var feed = Feed();

        LookFor(feed, 1);

        Assert.Equal(["a-run"], feed.Tasks.Select(t => t.TaskId));
        Assert.Empty(feed.Archived);
        Assert.Null(feed.Problem);
    }

    [Fact]
    public async Task The_feed_writes_nothing_while_it_reads_the_list()
    {
        var repo = Repo();
        await Run(repo, "a-run");
        var feed = Feed();

        LookFor(feed, 1);
        feed.Refresh();

        Assert.False(Directory.Exists(Home));
    }
}

// Builds the server, which TestTierTests counts as starting one.
[Trait("Tier", "process")]
public sealed class FreshArchiveCommandTests : ArchiveHostContext
{
    private readonly InnerCommands _inner = new();
    private readonly List<Microsoft.AspNetCore.Builder.WebApplication> _apps = [];

    private MachineCommands Real() => new(List, null, Source, TestEngine.Of<OwnerRoomFactory>(Source), TestEngine.Of<DeskRoomFactory>(Source), TestEngine.Of<SpecialistRoomFactory>(Source), TestEngine.Of<SpendingLimitFactory>(Source), "no-such-salon", [], Archive, dataFolder: null, pauses: null, TimeProvider.System);

    /// <summary>The host as the server builds it: its feed, and the commands a page is given, over this folder's archive.</summary>
    private (FolderTaskFeed Feed, ITaskCommands Commands) Host(ITaskCommands inner)
    {
        var app = HostApp.Build(Served.With(List, Source, inner, archive: Archive), port: 0);
        _apps.Add(app);
        return (app.Services.GetRequiredService<FolderTaskFeed>(), app.Services.GetRequiredService<ITaskCommands>());
    }

    /// <param name="inner">Made once the repository is, since it needs its source control.</param>
    private async Task<(FolderTaskFeed Feed, ITaskCommands Commands)> Fresh(Func<ITaskCommands>? inner = null, params string[] tasks)
    {
        var repo = Repo();
        foreach (var task in tasks)
        {
            await Run(repo, task);
        }

        var host = Host(inner?.Invoke() ?? _inner);
        LookFor(host.Feed, tasks.Length);
        return host;
    }

    public override void Dispose()
    {
        foreach (var app in _apps)
        {
            app.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }

        base.Dispose();
    }

    [Fact]
    public async Task A_task_that_is_not_running_is_archived_and_the_feed_comes_to_have_it_apart()
    {
        var (feed, commands) = await Fresh(Real, "a-run", "b-run");

        var outcome = await commands.ArchiveAsync("one", "a-run", true);

        Assert.True(outcome.Done, outcome.Message);
        HeldTask.WaitFor(() => feed.Archived.Count == 1, "the feed to have the task apart");
        Assert.Equal(["b-run"], feed.Tasks.Select(t => t.TaskId));
        Assert.Equal(["a-run"], feed.Archived.Select(t => t.TaskId));
    }

    [Fact]
    public async Task A_task_brought_back_comes_to_be_in_the_tasks()
    {
        var (feed, commands) = await Fresh(Real, "a-run");
        await commands.ArchiveAsync("one", "a-run", true);
        HeldTask.WaitFor(() => feed.Tasks.Count == 0, "the feed to have the task apart");

        var outcome = await commands.ArchiveAsync("one", "a-run", false);

        Assert.True(outcome.Done, outcome.Message);
        HeldTask.WaitFor(() => feed.Tasks.Count == 1, "the feed to have the task back");
        Assert.Equal(["a-run"], feed.Tasks.Select(t => t.TaskId));
        Assert.Empty(feed.Archived);
    }

    [Fact]
    public async Task A_task_the_feed_does_not_know_is_refused_by_name_and_the_inner_commands_are_not_asked()
    {
        var (_, commands) = await Fresh(null, "a-run");

        var outcome = await commands.ArchiveAsync("one", "no-such", true);
        var elsewhere = await commands.ArchiveAsync("nowhere", "a-run", true);

        Assert.False(outcome.Done);
        Assert.Contains("no-such", outcome.Message);
        Assert.False(elsewhere.Done);
        Assert.Contains("nowhere", elsewhere.Message);
        Assert.Empty(_inner.Archives);
    }

    [Fact]
    public async Task A_task_that_is_running_with_a_process_driving_it_is_refused_and_one_nothing_drives_is_not()
    {
        // A task under way, driven by whoever holds its lock: here the test itself.
        var folder = Directory.CreateDirectory(Path.Combine(Repo().TasksDirectory, "under-way")).FullName;
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("direct")));
        File.WriteAllLines(Path.Combine(folder, "events.jsonl"),
            [SalonJson.SerializeEvent(new TaskStarted { TaskId = "under-way", WorkflowId = "direct", BaseCommit = "c0", TaskBranch = "salon/under-way", Seq = 1, At = DateTimeOffset.UnixEpoch })]);
        var driving = TaskLock.Take(folder, "under-way");
        var (feed, commands) = Host(_inner);
        LookFor(feed, 1);
        Assert.NotNull(feed.Find("one", "under-way")!.DrivenBy);

        var refused = await commands.ArchiveAsync("one", "under-way", true);

        Assert.False(refused.Done);
        Assert.Contains("running", refused.Message);
        Assert.Empty(_inner.Archives);
        Assert.False(File.Exists(Archive.FilePath));

        driving.Dispose();
        HeldTask.WaitFor(() => { feed.Refresh(); return feed.Find("one", "under-way")!.DrivenBy is null; }, "the feed to notice the driver has gone");

        var allowed = await commands.ArchiveAsync("one", "under-way", true);

        Assert.True(allowed.Done);
        Assert.Equal([("one", "under-way", true)], _inner.Archives);
    }

    [Fact]
    public async Task Bringing_a_task_back_is_never_refused_for_what_it_was_doing()
    {
        var (feed, commands) = await Fresh(null, "a-run");

        var outcome = await commands.ArchiveAsync("one", "a-run", false);

        Assert.True(outcome.Done);
        Assert.Equal([("one", "a-run", false)], _inner.Archives);
        Assert.NotNull(feed.Find("one", "a-run"));
    }
}

public sealed class MachineArchiveCommandTests : ArchiveHostContext
{
    private MachineCommands Machine(bool archive = true) => new(List, null, Source, TestEngine.Of<OwnerRoomFactory>(Source), TestEngine.Of<DeskRoomFactory>(Source), TestEngine.Of<SpecialistRoomFactory>(Source), TestEngine.Of<SpendingLimitFactory>(Source), "no-such-salon", [], archive ? Archive : null, dataFolder: null, pauses: null, TimeProvider.System);

    private static string[] Everything(string folder) => [.. Directory.GetFileSystemEntries(folder, "*", SearchOption.AllDirectories).Order()];

    [Fact]
    public async Task Archiving_by_a_key_records_the_task_under_the_folder_that_key_names_and_changes_nothing_in_the_repository()
    {
        var repo = Repo();
        await Run(repo, "a-run");
        var before = Everything(repo.Root);

        var outcome = await Machine().ArchiveAsync("one", "a-run", true);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal([new ArchivedTask(repo.Root, "a-run")], Archive.Read());
        Assert.Equal(before, Everything(repo.Root));
        Assert.Equal(["archived.json", "archived.lock"], Directory.GetFiles(Home).Select(Path.GetFileName).Order());
    }

    [Fact]
    public async Task Bringing_back_removes_the_entry_and_doing_either_twice_is_done_each_time()
    {
        var repo = Repo();
        await Run(repo, "a-run");
        var commands = Machine();

        Assert.True((await commands.ArchiveAsync("one", "a-run", true)).Done);
        Assert.True((await commands.ArchiveAsync("one", "a-run", true)).Done);
        Assert.Single(Archive.Read());

        Assert.True((await commands.ArchiveAsync("one", "a-run", false)).Done);
        Assert.True((await commands.ArchiveAsync("one", "a-run", false)).Done);
        Assert.Empty(Archive.Read());
    }

    [Fact]
    public async Task A_key_that_is_not_listed_is_refused_by_name_and_nothing_is_written()
    {
        await Run(Repo(), "a-run");

        var outcome = await Machine().ArchiveAsync("nowhere", "a-run", true);

        Assert.False(outcome.Done);
        Assert.Contains("nowhere", outcome.Message);
        Assert.False(Directory.Exists(Home));
    }

    [Fact]
    public async Task A_data_folder_path_held_by_a_file_is_a_refused_outcome_not_an_exception()
    {
        await Run(Repo(), "a-run");
        Directory.CreateDirectory(Path.GetDirectoryName(Home)!);
        File.WriteAllText(Home, "in the way");
        try
        {
            var outcome = await Machine().ArchiveAsync("one", "a-run", true);

            Assert.False(outcome.Done);
            Assert.NotEmpty(outcome.Message);
        }
        finally
        {
            File.Delete(Home);
        }
    }

    [Fact]
    public async Task A_read_only_list_is_a_refused_outcome_not_an_exception()
    {
        var repo = Repo();
        await Run(repo, "a-run");
        await Run(repo, "b-run");
        Assert.True((await Machine().ArchiveAsync("one", "a-run", true)).Done);
        File.SetAttributes(Archive.FilePath, FileAttributes.ReadOnly);
        try
        {
            var outcome = await Machine().ArchiveAsync("one", "b-run", true);

            Assert.False(outcome.Done);
            Assert.Contains(Archive.FilePath, outcome.Message);
        }
        finally
        {
            File.SetAttributes(Archive.FilePath, FileAttributes.Normal);
        }
    }

    [Fact]
    public async Task Without_an_archive_it_says_there_is_none()
    {
        await Run(Repo(), "a-run");

        var outcome = await Machine(archive: false).ArchiveAsync("one", "a-run", true);

        Assert.False(outcome.Done);
        Assert.Contains("no archive", outcome.Message);
    }

    [Fact]
    public async Task A_list_of_repositories_that_cannot_be_read_is_told_not_thrown()
    {
        await Run(Repo(), "a-run");
        List.Unreadable = "the list is broken";

        var outcome = await Machine().ArchiveAsync("one", "a-run", true);

        Assert.False(outcome.Done);
        Assert.Contains("the list is broken", outcome.Message);
    }

    [Fact]
    public async Task A_list_of_archived_tasks_that_cannot_be_understood_is_told_not_thrown_and_left_as_it_is()
    {
        await Run(Repo(), "a-run");
        Directory.CreateDirectory(Home);
        File.WriteAllText(Archive.FilePath, "{ nope");

        var outcome = await Machine().ArchiveAsync("one", "a-run", true);

        Assert.False(outcome.Done);
        Assert.Contains("archived", outcome.Message);
        Assert.Equal("{ nope", File.ReadAllText(Archive.FilePath));
    }
}
