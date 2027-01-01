using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.SourceControl.Simulated;
using Salon.UI;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

/// <summary>A list a test changes, or makes unreadable, while a feed follows it.</summary>
internal sealed class ChangingList : IRepositorySource
{
    public List<ListedRepository> Items { get; } = [];

    public string? Unreadable { get; set; }

    public IReadOnlyList<ListedRepository> Read() => Unreadable is { } why ? throw new RepositoryListException(why) : [.. Items];
}

/// <summary>Apart from <see cref="ChangingList"/>, so that a first-tier test may use the list.</summary>
internal static class ChangingListRepositories
{
    public static ListedRepository Add(this ChangingList list, TestRepo repo, string? key = null)
    {
        var listed = new ListedRepository(key ?? repo.Key(), repo.Root);
        list.Items.Add(listed);
        return listed;
    }
}

internal sealed class HandClock : TimeProvider
{
    private long _ticks;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => Interlocked.Read(ref _ticks);

    public void Advance(TimeSpan by) => Interlocked.Add(ref _ticks, by.Ticks);
}

public sealed class MachineFeedTests : IDisposable
{
    private readonly List<SimulatedTestRepo> _repos = [];

    /// <summary>A repository in the simulation the feed of this test reads.</summary>
    private SimulatedTestRepo Repo()
    {
        var repo = new SimulatedTestRepo(beside: _repos.FirstOrDefault());
        _repos.Add(repo);
        return repo;
    }

    private Salon.SourceControl.ISourceControl Source => _repos[0].Source;

    private static RepositoryView Listed(string key, string root, bool missing = false) =>
        new(key, root, missing) { Checkout = GateSources.CheckoutOf(root), Prefix = missing ? null : "TST" };

    public void Dispose()
    {
        foreach (var repo in Enumerable.Reverse(_repos))
        {
            repo.Dispose();
        }
    }

    private static Task<TaskResult> RunIn(SimulatedTestRepo repo, string taskId, string description = "", params string[] extraFiles)
    {
        var attempt = new FakeAttempt { Files = { ["src/ok.txt"] = "pass" } };
        foreach (var file in extraFiles)
        {
            attempt.Files[file] = "written\n";
        }

        return repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(attempt))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = taskId, Description = description });
    }

    private FolderTaskFeed Feed(IRepositorySource list, TimeProvider? clock = null, Func<string, TaskArchive?>? open = null) =>
        new(list, NullLogger<FolderTaskFeed>.Instance, Source, TestEngine.Of<OutsideMet>(Source), TestEngine.Of<PlanActivityReading>(Source),
            clock ?? new NothingHeld(), dataFolder: null, TestEngine.Of<SpendingLimitFactory>(Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(Source), TestEngine.Of<TaskRecordsFactory>(Source), open ?? Source.ArchiveAt, isRepository: Directory.Exists);

    private static void LookFor(FolderTaskFeed feed, int tasks) =>
        Until.True(() => { feed.Refresh(); return feed.Tasks.Count >= tasks; }, "the feed to find the tasks");

    [Fact]
    public async Task Tasks_of_every_listed_repository_are_shown_each_under_its_key_in_the_order_of_the_list()
    {
        using var one = Repo();
        using var two = Repo();
        using var none = Repo();
        await RunIn(one, "a-run");
        await RunIn(two, "b-run");
        var list = new ChangingList();
        list.Add(two, "second");
        list.Add(none, "empty");
        list.Add(one, "first");
        var feed = Feed(list);

        Assert.True(feed.Refresh());
        // A reading that gave up on no look has opened all three.
        Until.True(() => { feed.Refresh(); return feed.LastTimes.Wait < FolderTaskFeed.SeekPatience / 2; }, "every repository to be opened");

        Assert.Equal([Listed("second", two.Root), Listed("empty", none.Root), Listed("first", one.Root)], feed.Repositories);
        Assert.Equal([("second", "b-run"), ("first", "a-run")], feed.Tasks.Select(r => (r.Repository, r.TaskId)));
        Assert.NotNull(feed.Find("first", "a-run"));
        Assert.Null(feed.Find("second", "a-run"));
        Assert.Null(feed.Find("First", "a-run"));
        Assert.False(feed.Refresh());
    }

    [Fact]
    public async Task Two_repositories_with_a_task_of_one_id_each_give_their_own_task_change_and_records()
    {
        using var one = Repo();
        using var two = Repo();
        await RunIn(one, "same", "Task in one", "src/only-in-one.txt");
        await RunIn(two, "same", "Task in two", "src/only-in-two.txt");
        await one.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing))).DecideAsync("same", approve: true, "fine in one");
        var list = new ChangingList();
        list.Add(one, "one");
        list.Add(two, "two");
        var feed = Feed(list);
        LookFor(feed, 2);

        Assert.Equal("Task in one",feed.Find("one", "same")!.Description);
        Assert.Equal("Task in two", feed.Find("two", "same")!.Description);
        Assert.Equal(TaskOutcome.Approved, feed.Find("one", "same")!.Outcome);
        Assert.Equal(TaskOutcome.AwaitingGate, feed.Find("two", "same")!.Outcome);
        var (inOne, inTwo) = (await feed.ChangeAsync("one", "same"), await feed.ChangeAsync("two", "same"));
        Assert.Contains("only-in-one.txt", inOne);
        Assert.DoesNotContain("only-in-two.txt", inOne);
        Assert.Contains("only-in-two.txt", inTwo);
        Assert.DoesNotContain("only-in-one.txt", inTwo);
        Assert.Contains("fine in one", await feed.RecordAsync("one", "same", ITaskFeed.Outcome));
        Assert.Null(await feed.RecordAsync("two", "same", ITaskFeed.Outcome));
        Assert.Null(await feed.ChangeAsync("three", "same"));
    }

    [Fact]
    public async Task A_repository_added_to_the_list_appears_and_one_removed_goes_and_listeners_are_told()
    {
        using var one = Repo();
        using var two = Repo();
        await RunIn(one, "a-run");
        await RunIn(two, "b-run");
        var list = new ChangingList();
        list.Add(one, "one");
        var feed = Feed(list);
        LookFor(feed, 1);
        var told = 0;
        feed.Changed += () => told++;

        var added = list.Add(two, "two");
        // A look that outlasts a reading's patience brings the tasks as a second change.
        var changes = 0;
        Until.True(() => { changes += feed.Refresh() ? 1 : 0; return feed.Find("two", "b-run") is not null; }, "the added repository to be read");

        Assert.Equal(["one", "two"], feed.Repositories.Select(r => r.Key));
        Assert.True(changes > 0);
        Assert.Equal(changes, told);

        list.Items.Remove(added);
        Assert.True(feed.Refresh());

        Assert.Equal(["one"], feed.Repositories.Select(r => r.Key));
        Assert.Null(feed.Find("two", "b-run"));
        Assert.Equal(["a-run"], feed.Tasks.Select(r => r.TaskId));
        Assert.Equal(changes + 1, told);
    }

    [Fact]
    public async Task A_key_moved_to_another_folder_shows_that_folders_tasks()
    {
        using var one = Repo();
        using var two = Repo();
        await RunIn(one, "a-run");
        await RunIn(two, "b-run");
        var list = new ChangingList();
        list.Add(one, "key");
        var feed = Feed(list);
        LookFor(feed, 1);

        list.Items.Clear();
        list.Add(two, "key");
        Until.True(() => { feed.Refresh(); return feed.Find("key", "b-run") is not null; }, "the other folder's task");

        Assert.Equal(two.Root, feed.Repositories.Single().Path);
        Assert.Equal(["b-run"], feed.Tasks.Select(r => r.TaskId));
    }

    [Fact]
    public async Task The_running_feed_picks_up_a_change_to_the_list_by_itself()
    {
        using var one = Repo();
        await RunIn(one, "a-run");
        var list = new ChangingList();
        var feed = Feed(list);
        await feed.StartAsync(CancellationToken.None);
        try
        {
            list.Add(one, "one");

            Until.True(() => feed.Find("one", "a-run") is not null, "the feed to follow the list");
        }
        finally
        {
            await feed.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task A_missing_repository_is_marked_and_looked_for_again_only_after_ten_seconds_while_others_go_on()
    {
        using var here = Repo();
        using var away = Repo();
        await RunIn(here, "a-run");
        await RunIn(away, "c-run");
        var list = new ChangingList();
        list.Add(here, "here");
        list.Add(away, "gone");
        var clock = new HandClock();
        var looks = 0;
        var back = false;
        var feed = Feed(list, clock, path =>
        {
            if (path == here.Root)
            {
                return Source.ArchiveAt(path);
            }

            looks++;
            return back ? Source.ArchiveAt(path) : null;
        });

        Until.True(
            () => { feed.Refresh(); return feed.Tasks.Count == 1 && feed.Repositories[1].Missing; },
            "the one to be read and the other found missing");

        Assert.Equal([Listed("here", here.Root), Listed("gone", away.Root, missing: true)], feed.Repositories);
        Assert.Equal(["a-run"], feed.Tasks.Select(r => r.TaskId));
        Assert.Equal(1, looks);

        await RunIn(here, "b-run");
        clock.Advance(FolderTaskFeed.MissingInterval - TimeSpan.FromSeconds(1));
        Assert.True(feed.Refresh());
        feed.Refresh();

        Assert.Equal(["a-run", "b-run"], feed.Tasks.Select(r => r.TaskId).Order(StringComparer.Ordinal));
        Assert.Equal(1, looks);

        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.False(feed.Refresh());
        Until.True(() => Volatile.Read(ref looks) == 2, "the second look");

        back = true;
        clock.Advance(FolderTaskFeed.MissingInterval);
        var changed = false;
        Until.True(() => { changed |= feed.Refresh(); return feed.Find("gone", "c-run") is not null; }, "the one that came back to be read");

        Assert.True(changed);
        Assert.Equal(3, looks);
        Assert.False(feed.Repositories[1].Missing);
        Assert.NotNull(feed.Find("gone", "c-run"));
        feed.Refresh();
        Assert.Equal(3, looks);
    }

    [Fact]
    public void A_folder_that_is_not_a_repository_of_its_own_is_missing()
    {
        using var repo = Repo();
        // The simulation leaves no `.git`, so one is made for a look that climbs from the folder to find.
        Directory.CreateDirectory(Path.Combine(repo.Root, ".git"));
        var inner = Directory.CreateDirectory(Path.Combine(repo.Root, "src")).FullName;
        var list = new ChangingList();
        list.Items.Add(new ListedRepository("inner", inner));
        // Not told what a repository is, so the feed's own look is what is asked.
        var feed = new FolderTaskFeed(list, NullLogger<FolderTaskFeed>.Instance, Source, TestEngine.Of<OutsideMet>(Source), TestEngine.Of<PlanActivityReading>(Source),
            TimeProvider.System, dataFolder: null, TestEngine.Of<SpendingLimitFactory>(Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(Source), TestEngine.Of<TaskRecordsFactory>(Source));

        // One refresh waits only SeekPatience for the look, which a loaded machine can outlast.
        Until.True(() => { feed.Refresh(); return feed.Repositories.Single().Missing; }, "the folder to be found missing");
    }

    [Fact]
    public async Task A_repository_whose_folder_goes_is_marked_missing_and_its_tasks_go_while_others_stay()
    {
        using var stays = Repo();
        var goes = Repo();
        await RunIn(stays, "a-run");
        await RunIn(goes, "b-run");
        var list = new ChangingList();
        list.Add(stays, "stays");
        list.Add(goes, "goes");
        var feed = Feed(list);
        LookFor(feed, 2);
        Assert.Equal(2, feed.Tasks.Count);

        goes.Dispose();
        Assert.True(feed.Refresh());

        Assert.Equal([false, true], feed.Repositories.Select(r => r.Missing));
        Assert.Equal(["a-run"], feed.Tasks.Select(r => r.TaskId));
    }

    [Fact]
    public async Task A_reading_asked_for_while_a_repository_is_already_being_looked_for_waits_for_it()
    {
        using var repo = Repo();
        await RunIn(repo, "a-run");
        var list = new ChangingList();
        using var started = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var feed = Feed(list, open: path =>
        {
            started.Set();
            release.Wait();
            return Source.ArchiveAt(path);
        });
        await feed.StartAsync(CancellationToken.None);
        try
        {
            list.Add(repo, "slow");
            Assert.True(started.Wait(TimeSpan.FromSeconds(30)));

            var asked = Task.Run(feed.Refresh);
            await Task.Delay(300);
            Assert.False(asked.IsCompleted);
            release.Set();
            await asked.WaitAsync(TimeSpan.FromSeconds(30));

            Assert.NotNull(feed.Find("slow", "a-run"));
        }
        finally
        {
            release.Set();
            await feed.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Looking_for_a_repository_that_does_not_answer_holds_up_no_other()
    {
        using var here = Repo();
        await RunIn(here, "a-run");
        var list = new ChangingList();
        list.Add(here, "here");
        list.Items.Add(new ListedRepository("slow", Path.Combine(here.Root, "slow")));
        using var release = new ManualResetEventSlim();
        var feed = Feed(list, open: path =>
        {
            if (path == here.Root)
            {
                return Source.ArchiveAt(path);
            }

            release.Wait();
            return null;
        });
        await feed.StartAsync(CancellationToken.None);
        try
        {
            Until.True(() => feed.Find("here", "a-run") is not null, "the repository that answers to show");
            await RunIn(here, "b-run");
            Until.True(() => feed.Find("here", "b-run") is not null, "a new task to show while another repository is looked for");

            Assert.False(feed.Repositories.Single(r => r.Key == "slow").Missing);
            release.Set();
            Until.True(() => feed.Repositories.Single(r => r.Key == "slow").Missing, "the slow repository to be found missing");
        }
        finally
        {
            release.Set();
            await feed.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task A_list_that_becomes_unreadable_leaves_the_last_one_showing_with_the_problem_until_it_is_mended()
    {
        using var one = Repo();
        await RunIn(one, "a-run");
        var list = new ChangingList();
        list.Add(one, "one");
        var feed = Feed(list);
        LookFor(feed, 1);
        Assert.Null(feed.Problem);

        list.Unreadable = "The list is not valid.";
        Assert.True(feed.Refresh());

        Assert.Equal("The list is not valid.", feed.Problem);
        Assert.Equal(["one"], feed.Repositories.Select(r => r.Key));
        await RunIn(one, "b-run");
        feed.Refresh();
        Assert.NotNull(feed.Find("one", "b-run"));
        Assert.Equal("The list is not valid.", feed.Problem);

        list.Unreadable = null;
        Assert.True(feed.Refresh());

        Assert.Null(feed.Problem);
        Assert.Equal(2, feed.Tasks.Count);
    }
}

// On git: a git folder kept elsewhere is git's own link to it.
[Trait("Tier", "process")]
public class MachineFeedGitTests
{
    private static FolderTaskFeed Feed(IRepositorySource list) =>
        new(list, NullLogger<FolderTaskFeed>.Instance, RealGit.Source, TestEngine.Of<OutsideMet>(RealGit.Source), TestEngine.Of<PlanActivityReading>(RealGit.Source),
            TimeProvider.System, dataFolder: null, TestEngine.Of<SpendingLimitFactory>(RealGit.Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(RealGit.Source), TestEngine.Of<TaskRecordsFactory>(RealGit.Source));

    [Fact]
    public async Task A_repository_whose_git_folder_is_kept_elsewhere_is_followed_like_any_other()
    {
        using var repo = new TestRepo();
        await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "a-run" });
        var apart = repo.Root + "-git";
        Directory.Move(Path.Combine(repo.Root, ".git"), apart);
        File.WriteAllText(Path.Combine(repo.Root, ".git"), $"gitdir: {apart.Replace('\\', '/')}\n");
        try
        {
            var list = new ChangingList();
            list.Add(repo, "apart");
            var feed = Feed(list);

            ArchiveHostContext.LookFor(feed, 1);
            feed.Refresh();

            Assert.False(feed.Repositories.Single().Missing);
            Assert.NotNull(feed.Find("apart", "a-run"));
        }
        finally
        {
            File.Delete(Path.Combine(repo.Root, ".git"));
            Directory.Move(apart, Path.Combine(repo.Root, ".git"));
        }
    }

}

// A command that carries something out starts the stand-in.
[Trait("Tier", "process")]
public class MachineCommandsTests
{
    /// <summary>Commands for what starts nothing: the list of repositories.</summary>
    private static MachineCommands For(SimulatedTestRepo repo, IRepositorySource source, RepositoryList? list = null) => new(source, list, repo.Source, TestEngine.Of<OwnerRoomFactory>(repo.Source), TestEngine.Of<DeskRoomFactory>(repo.Source), TestEngine.Of<SpecialistRoomFactory>(repo.Source), TestEngine.Of<SpendingLimitFactory>(repo.Source), "no-such-salon", [], archive: null, dataFolder: null, pauses: null, TimeProvider.System);

    private static MachineCommands For(SimulatedLaunch launch, params ListedRepository[] listed) =>
        new(new FixedRepositories(listed), null, launch.Repo.Source, TestEngine.Of<OwnerRoomFactory>(launch.Repo.Source), TestEngine.Of<DeskRoomFactory>(launch.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(launch.Repo.Source), TestEngine.Of<SpendingLimitFactory>(launch.Repo.Source), launch.StandIn.FileName, launch.StandIn.Leading, null, launch.Home.Path, new PauseFile(launch.Home.Path), TimeProvider.System);

    private static async Task TaskToTheGate(SimulatedLaunch launch, string taskId)
    {
        var (_, output) = await InProcessSalon.RunAsync(launch.Repo.Root, launch.Home.Path, launch.Repo.Source,
            "task", "direct", "--provider", "fake", "--script", launch.Script, "--task-id", taskId, "--wait");
        Assert.True(Directory.Exists(launch.Folder(taskId)), output);
        Assert.Equal(TaskOutcome.AwaitingGate, OutcomeOf(launch, taskId));
    }

    private static TaskOutcome OutcomeOf(SimulatedLaunch launch, string taskId) => TaskView.Build(taskId, Templates.Load("direct"), launch.Repo.Events(taskId)).Outcome;

    /// <summary>Does the latest start of a task, which `by` recorded, under the id the stand-in said was driven.</summary>
    private static async Task StartAsAsked(SimulatedLaunch by, SimulatedLaunch of, string taskId)
    {
        var asked = by.StandIn.Launches[^1];
        var (_, output) = await by.StandIn.RunAsync(asked with { Arguments = [.. asked.Arguments, "--task-id", taskId] }, by.Home.Path, of.Repo.Source);
        Assert.Equal(taskId, SimulatedLaunch.Driven(output));
    }

    [Fact]
    public async Task A_task_is_started_in_the_repository_named_with_that_repositorys_workflows_and_settings()
    {
        using var one = new SimulatedLaunch();
        using var two = new SimulatedLaunch(beside: one);
        two.Repo.Write("docs/salon/workflows/mine.json", SalonJson.Serialize(Templates.Load("direct")));
        var commands = For(one, new ListedRepository("one", one.Repo.Root), new ListedRepository("two", two.Repo.Root));
        one.StandIn.Says("driving t\n");

        Assert.DoesNotContain("mine.json", commands.Workflows("one"));
        Assert.Contains("mine.json", commands.Workflows("two"));
        Assert.Empty(commands.Workflows("three"));

        var started = await commands.StartAsync("two", "Do it in two", "mine.json", null);

        Assert.True(started.Done, started.Message);
        await StartAsAsked(one, two, started.TaskId!);
        Assert.Equal("Do it in two", two.Repo.Events(started.TaskId!).OfType<TaskStarted>().Single().Description);
        Assert.False(Directory.Exists(one.Folder(started.TaskId!)));

        var refused = await commands.StartAsync("one", "Do it", "mine.json", null);
        Assert.False(refused.Done);
        Assert.Contains("is not a workflow of this repository", refused.Message);
    }

    [Fact]
    public async Task A_decision_reaches_the_task_of_the_repository_named_when_another_has_a_task_of_the_same_id()
    {
        using var one = new SimulatedLaunch();
        using var two = new SimulatedLaunch(beside: one);
        await TaskToTheGate(one, "same");
        await TaskToTheGate(two, "same");
        var commands = For(one, new ListedRepository("one", one.Repo.Root), new ListedRepository("two", two.Repo.Root));
        one.StandIn.Says("driving same\n");

        var decided = await commands.DecideAsync("two", "same", approve: false, "not in two");

        Assert.True(decided.Done, decided.Message);
        await one.RunLastAsync();
        Assert.Equal(TaskOutcome.Rejected, OutcomeOf(two, "same"));
        Assert.Equal(TaskOutcome.AwaitingGate, OutcomeOf(one, "same"));
    }

    [Fact]
    public async Task A_move_reaches_the_task_of_the_repository_named_when_another_has_a_task_of_the_same_id()
    {
        using var one = new SimulatedLaunch();
        using var two = new SimulatedLaunch(beside: one);
        await TaskToTheGate(one, "same");
        await TaskToTheGate(two, "same");
        var log = Path.Combine(two.Folder("same"), "events.jsonl");
        File.WriteAllLines(log, File.ReadAllLines(log)[..^2]);
        var before = one.Repo.Events("same").Count;
        var commands = For(one, new ListedRepository("one", one.Repo.Root), new ListedRepository("two", two.Repo.Root));
        one.StandIn.Says("driving same\n");

        var moved = await commands.InterveneAsync("two", "same", Salon.UI.Intervention.Resume);

        Assert.True(moved.Done, moved.Message);
        await one.RunLastAsync();
        Assert.Contains(two.Repo.Events("same"), e => e is GateOpened);
        Assert.Equal(before, one.Repo.Events("same").Count);
    }

    [Fact]
    public async Task A_send_back_reaches_the_task_of_the_repository_named_with_its_note()
    {
        using var one = new SimulatedLaunch();
        var direct = Templates.Load("direct");
        one.Repo.Write("docs/salon/workflows/late.json", SalonJson.Serialize(direct with { Id = "late", Steps = [.. direct.Steps.Take(3), new Step { Id = "mid", Kind = StepKind.HumanGate }, new Step { Id = "late", Kind = StepKind.Check, Checks = ["build"] }, direct.Steps[3]] }));
        var commands = For(one, new ListedRepository("one", one.Repo.Root));
        one.StandIn.Says("driving t\n");
        var started = await commands.StartAsync("one", "Do it", "late.json", null);
        Assert.True(started.Done, started.Message);
        await StartAsAsked(one, one, started.TaskId!);

        var moved = await commands.InterveneAsync("one", started.TaskId!, Salon.UI.Intervention.SendBack, "make it smaller");

        Assert.True(moved.Done, moved.Message);
        await one.RunLastAsync();
        Assert.Equal("make it smaller", Assert.Single(one.Repo.Events(started.TaskId!).OfType<GateSentBack>()).Note);
    }

    [Fact]
    public async Task A_repository_that_is_not_listed_gets_no_command()
    {
        using var one = new SimulatedLaunch();
        var commands = For(one, new ListedRepository("one", one.Repo.Root));

        var started = await commands.StartAsync("One", "Do it", "direct", null);
        var decided = await commands.DecideAsync(one.Repo.Root, "same", approve: true, "");
        var moved = await commands.InterveneAsync("One", "same", Salon.UI.Intervention.GiveUp, "x");

        Assert.Equal((false, "No repository 'One' is listed."), (moved.Done, moved.Message));
        Assert.Equal((false, "No repository 'One' is listed."), (started.Done, started.Message));
        Assert.False(decided.Done);
        Assert.Empty(one.StandIn.Launches);
    }

    [Fact]
    public async Task Repositories_are_added_by_whole_path_and_removed_by_key()
    {
        using var home = new DataFolder();
        using var repo = new SimulatedTestRepo();
        var list = new RepositoryList(home.Path, repo.Source);
        var commands = For(repo, list, list);

        var added = await commands.AddRepositoryAsync($"  {Path.Combine(repo.Root, "src")} ");

        Assert.True(added.Done, added.Message);
        Assert.Equal([new ListedRepository(repo.Key(), repo.Root)], list.Read());

        var byPath = await commands.RemoveRepositoryAsync(repo.Root);
        Assert.False(byPath.Done);
        Assert.Single(list.Read());

        var removed = await commands.RemoveRepositoryAsync(repo.Key());
        Assert.True(removed.Done, removed.Message);
        Assert.Empty(list.Read());
        var again = await commands.RemoveRepositoryAsync(repo.Key());
        Assert.Equal((false, $"No repository '{repo.Key()}' is listed."), (again.Done, again.Message));
    }

    [Fact]
    public async Task A_folder_that_is_no_repository_and_a_list_that_cannot_be_read_are_refused_with_the_reason()
    {
        using var home = new DataFolder();
        using var repo = new SimulatedTestRepo();
        Directory.CreateDirectory(home.Path);
        var list = new RepositoryList(home.Path, repo.Source);
        var commands = For(repo, list, list);

        var outside = await commands.AddRepositoryAsync(home.Path);
        Assert.False(outside.Done);
        Assert.Contains("is not inside a git repository", outside.Message);

        File.WriteAllText(list.FilePath, "not json");
        var unreadable = await commands.RemoveRepositoryAsync("anything");
        Assert.False(unreadable.Done);
        Assert.Contains(list.FilePath, unreadable.Message);
    }

    [Fact]
    public async Task A_server_given_its_repositories_cannot_have_them_changed()
    {
        using var repo = new SimulatedTestRepo();
        var commands = For(repo, FixedRepositories.Of(repo.Root, repo.Source));

        var added = await commands.AddRepositoryAsync(repo.Root);
        var removed = await commands.RemoveRepositoryAsync(repo.Key());

        Assert.False(added.Done);
        Assert.False(removed.Done);
        Assert.Contains("cannot be changed", removed.Message);
    }
}

/// <summary>Commands refused before anything would be run.</summary>
public class MachineCommandsRefusalTests
{
    private static MachineCommands For(IRepositorySource source, RepositoryList? list = null)
    {
        var sourceControl = new SimulatedSourceControl();
        return new(source, list, sourceControl, TestEngine.Of<OwnerRoomFactory>(sourceControl), TestEngine.Of<DeskRoomFactory>(sourceControl), TestEngine.Of<SpecialistRoomFactory>(sourceControl), TestEngine.Of<SpendingLimitFactory>(sourceControl), "dotnet", [], archive: null, dataFolder: null, pauses: null, TimeProvider.System);
    }

    [Fact]
    public async Task A_message_and_an_answer_are_refused_when_there_is_no_data_folder_for_a_desk_to_keep_its_conversation_in()
    {
        var commands = For(new FixedRepositories(new ListedRepository("one", Path.GetTempPath())));

        var sent = await commands.SendAsync("one/@desk", "Hello");
        Assert.Equal((false, "That cannot be talked to."), (sent.Done, sent.Message));

        var byOption = await commands.AnswerAsync("one/@desk", "c1", "a", null);
        var byText = await commands.AnswerAsync("one/@desk", "c1", null, "Hello");

        Assert.Equal([(false, "That cannot be answered here."), (false, "That cannot be answered here.")], [(byOption.Done, byOption.Message), (byText.Done, byText.Message)]);
    }

    [Fact]
    public async Task A_list_that_cannot_be_read_is_the_answer_to_a_command()
    {
        var commands = For(new ChangingList { Unreadable = "The list is not valid." });

        var outcome = await commands.StartAsync("one", "Do it", "direct", null);

        Assert.Equal((false, "The list is not valid."), (outcome.Done, outcome.Message));
        Assert.Empty(commands.Workflows("one"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("src")]
    public async Task A_path_that_is_not_whole_is_refused(string path)
    {
        using var home = new DataFolder();
        var list = new RepositoryList(home.Path, new SimulatedSourceControl());
        var commands = For(list, list);

        var added = await commands.AddRepositoryAsync(path);

        Assert.Equal((false, "Give the whole path of a folder in the repository."), (added.Done, added.Message));
        Assert.Empty(list.Read());
    }
}
