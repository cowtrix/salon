using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>
/// A list that can hold the next reading of it open. What that reading gives is the list as it stood when it began,
/// so what is added meanwhile is found only by a later one.
/// </summary>
internal sealed class HeldList : IRepositorySource, IDisposable
{
    private readonly ManualResetEventSlim _reading = new();
    private readonly ManualResetEventSlim _release = new();
    private readonly List<ListedRepository> _items = [];
    private int _hold;

    public void Add(string key, string path)
    {
        lock (_items)
        {
            _items.Add(new ListedRepository(key, path));
        }
    }

    public IReadOnlyList<ListedRepository> Read()
    {
        IReadOnlyList<ListedRepository> read;
        lock (_items)
        {
            read = [.. _items];
        }

        if (Interlocked.Exchange(ref _hold, 0) == 1)
        {
            _reading.Set();
            _release.Wait(TimeSpan.FromMinutes(2));
        }

        return read;
    }

    /// <summary>Starts a refresh of the feed and returns once it is held in its reading of this list.</summary>
    public Task Hold(FolderTaskFeed feed)
    {
        Interlocked.Exchange(ref _hold, 1);
        var refresh = Task.Run(feed.Refresh);
        Assert.True(_reading.Wait(TimeSpan.FromSeconds(30)));
        return refresh;
    }

    public void Release() => _release.Set();

    public void Dispose() => Release();
}

/// <summary>Each command given to it adds a repository to the list.</summary>
internal sealed class AddingCommands(HeldList list, string added) : ITaskCommands
{
    private int _count;

    public IReadOnlyList<string> Workflows(string repository) => [];

    public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => Add();

    public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => Add();

    public Task<CommandOutcome> InterveneAsync(string repository, string taskId, Intervention what, string note = "", long tokens = 0, long? gate = null) => Add();

    public Task<CommandOutcome> RetryAfterAsync(string repository, string taskId, string after, string note = "") => Add();

    public Task<CommandOutcome> AnswerQuestionAsync(string repository, string taskId, long question, string text, string? option = null, bool withdraw = false) => Add();

    public Task<CommandOutcome> AddRepositoryAsync(string path)
    {
        list.Add("added", added);
        return Task.FromResult(new CommandOutcome(true, ""));
    }

    public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Add();

    public Task<CommandOutcome> SendAsync(string nodeId, string text) => Add();

    public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => Add();

    public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive) => Add();

    private Task<CommandOutcome> Add()
    {
        list.Add($"more-{Interlocked.Increment(ref _count)}", Path.Combine(added, "nowhere"));
        return Task.FromResult(new CommandOutcome(true, ""));
    }
}

/// <summary>Commands that each wait, before returning a task, to be let go by whoever called them.</summary>
internal sealed class WaitingCommands : ITaskCommands
{
    public ManualResetEventSlim LetGo { get; } = new();

    public IReadOnlyList<string> Workflows(string repository) => [];

    public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => Wait();

    public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => Wait();

    public Task<CommandOutcome> InterveneAsync(string repository, string taskId, Intervention what, string note = "", long tokens = 0, long? gate = null) => Wait();

    public Task<CommandOutcome> RetryAfterAsync(string repository, string taskId, string after, string note = "") => Wait();

    public Task<CommandOutcome> AnswerQuestionAsync(string repository, string taskId, long question, string text, string? option = null, bool withdraw = false) => Wait();

    public Task<CommandOutcome> AddRepositoryAsync(string path) => Wait();

    public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Wait();

    public Task<CommandOutcome> SendAsync(string nodeId, string text) => Wait();

    public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => Wait();

    public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive) => Wait();

    private Task<CommandOutcome> Wait() => Task.FromResult(new CommandOutcome(LetGo.Wait(TimeSpan.FromSeconds(20)), ""));
}

/// <summary>Each of the commands a page is given.</summary>
internal static class EveryCommand
{
    public static Func<Task<CommandOutcome>>[] Of(ITaskCommands commands) =>
    [
        () => commands.StartAsync("one", "Do it", "direct", null),
        () => commands.DecideAsync("one", "a-run", true, ""),
        () => commands.InterveneAsync("one", "a-run", Intervention.Retry),
        () => commands.RetryAfterAsync("one", "a-run", "TST-TK-1"),
        () => commands.AnswerQuestionAsync("one", "a-run", 1, "Yes"),
        () => commands.AddRepositoryAsync("somewhere"),
        () => commands.RemoveRepositoryAsync("one"),
        () => commands.ArchiveAsync("one", "a-run", false),
        () => commands.SendAsync("one/@desk", "Hello"),
        () => commands.AnswerAsync("one/@desk", "c1", "a", null),
    ];
}

public class HeldRefreshTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    internal static Task<TaskResult> RunIn(SimulatedTestRepo repo, string taskId) =>
        repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = taskId });

    [Fact]
    public async Task A_tasks_change_and_records_are_given_while_a_refresh_is_held_open()
    {
        using var repo = new SimulatedTestRepo();
        await RunIn(repo, "a-run");
        await repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing))).DecideAsync("a-run", approve: true, "fine");
        using var list = new HeldList();
        list.Add("one", repo.Root);
        var feed = repo.Source.FeedOf(list);
        Until.True(() => { feed.Refresh(); return feed.Find("one", "a-run") is not null; }, "the task to be read");

        var held = list.Hold(feed);
        var next = Task.Run(feed.Refresh);
        try
        {
            var change = await Task.Run(() => feed.ChangeAsync("one", "a-run")).WaitAsync(Patience);
            var record = await Task.Run(() => feed.RecordAsync("one", "a-run", ITaskFeed.Outcome)).WaitAsync(Patience);

            Assert.NotNull(change);
            Assert.Contains("fine", record);

            // The held reading has the feed's lock: no other gets through.
            await Task.Delay(300);
            Assert.False(next.IsCompleted);
        }
        finally
        {
            list.Release();
        }

        await Task.WhenAll(held, next).WaitAsync(Patience);
    }

    [Fact]
    public async Task A_merged_task_is_opened_whole_while_a_refresh_is_held_open()
    {
        using var repo = new SimulatedTestRepo();
        await RunIn(repo, "a-run");
        await repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing))).DecideAsync("a-run", approve: true, "fine");
        using var list = new HeldList();
        list.Add("one", repo.Root);
        var feed = repo.Source.FeedOf(list);
        Until.True(() => { feed.Refresh(); return feed.Find("one", "a-run") is { Stripped: true }; }, "the merged task to be read");

        var held = list.Hold(feed);
        var next = Task.Run(feed.Refresh);
        try
        {
            var whole = await Task.Run(() => feed.WholeAsync("one", "a-run")).WaitAsync(Patience);

            Assert.NotNull(whole);
            Assert.False(whole.Stripped);
            Assert.False(next.IsCompleted);
        }
        finally
        {
            list.Release();
        }

        await Task.WhenAll(held, next).WaitAsync(Patience);
    }

    [Fact]
    public async Task Each_command_runs_off_the_callers_thread()
    {
        using var repo = new SimulatedTestRepo();
        await RunIn(repo, "a-run");
        var feed = repo.Source.FeedOf(FixedRepositories.Of(repo.Root, repo.Source));
        Until.True(() => { feed.Refresh(); return feed.Tasks.Count == 1; }, "the task to be read");
        var inner = new WaitingCommands();
        var commands = new FreshCommands(inner, feed, new WorkflowFeed(feed, inner), moves: null, desk: null);
        var key = feed.Only();

        Func<Task<CommandOutcome>>[] every = [.. EveryCommand.Of(commands).Where((_, i) => i != 7), () => commands.ArchiveAsync(key, "a-run", false)];
        foreach (var command in every)
        {
            inner.LetGo.Reset();
            var answer = command();
            inner.LetGo.Set();

            Assert.True((await answer.WaitAsync(Patience)).Done);
        }
    }
}

[Trait("Tier", "process")]
public class HeldRefreshHostTests
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Each_command_is_answered_while_a_refresh_is_held_open_and_what_it_changed_reaches_the_feed_afterwards()
    {
        using var repo = new SimulatedTestRepo();
        using var added = new SimulatedTestRepo(beside: repo);
        await HeldRefreshTests.RunIn(repo, "a-run");
        await HeldRefreshTests.RunIn(added, "b-run");
        using var list = new HeldList();
        list.Add("one", repo.Root);
        await using var app = HostApp.Build(Served.With(list, repo.Source, new AddingCommands(list, added.Root)), port: 0);
        var feed = app.Services.GetRequiredService<FolderTaskFeed>();
        var commands = app.Services.GetRequiredService<ITaskCommands>();
        Until.True(() => { feed.Refresh(); return feed.Find("one", "a-run") is not null; }, "the task to be read");
        var told = 0;
        feed.Changed += () => Interlocked.Increment(ref told);

        var held = list.Hold(feed);
        try
        {
            // The last two ask for no reading.
            foreach (var command in EveryCommand.Of(commands))
            {
                Assert.True((await Task.Run(command).WaitAsync(Patience)).Done);
            }

            Assert.Single(feed.Repositories);
        }
        finally
        {
            list.Release();
        }

        await held.WaitAsync(Patience);

        // The app is not started, so only what the commands asked for reads the list again.
        Until.True(() => feed.Find("added", "b-run") is not null, "the added repository to be found");
        Assert.Equal(1 + EveryCommand.Of(commands).Length, feed.Repositories.Count);
        Assert.True(Volatile.Read(ref told) > 0);
    }

    [Fact]
    public async Task A_move_on_a_plan_is_answered_while_a_refresh_is_held_open_and_reaches_the_feed_afterwards()
    {
        var plan = new Address("TST", "PL", 1);
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-1-a-plan.md", "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        using var list = new HeldList();
        list.Add("one", repo.Root);
        await using var app = HostApp.Build(Served.With(list, repo.Source, new MachineCommands(list, null, repo.Source, TestEngine.Of<OwnerRoomFactory>(repo.Source), TestEngine.Of<DeskRoomFactory>(repo.Source), TestEngine.Of<SpecialistRoomFactory>(repo.Source), TestEngine.Of<SpendingLimitFactory>(repo.Source), "no-such-salon", [], archive: null, dataFolder: null, pauses: null, TimeProvider.System)), port: 0);
        var feed = app.Services.GetRequiredService<FolderTaskFeed>();
        var moves = app.Services.GetRequiredService<IPlanMoves>();
        long? Budget() => feed.Plans.SingleOrDefault()?.Plan.Spent?.Budget;
        Until.True(() => { feed.Refresh(); return Budget() == 100_000; }, "the plan to be read");

        var held = list.Hold(feed);
        try
        {
            var outcome = await moves.AddPlanBudgetAsync("one", plan, 5).WaitAsync(Patience);

            Assert.True(outcome.Done, outcome.Message);
            Assert.Equal(100_000, Budget());
        }
        finally
        {
            list.Release();
        }

        await held.WaitAsync(Patience);
        Until.True(() => Budget() == 100_005, "the added budget to show");
    }
}
