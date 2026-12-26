using System.Diagnostics;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>One listing of the tasks folder serves a look, and nothing it keeps hides what changed.</summary>
public sealed class ListingCountsTests : IDisposable
{
    private const int Ended = 5;

    private readonly SimulatedTestRepo _repo = LargeWorld.OnSimulated();
    private readonly string _tasks;

    public ListingCountsTests()
    {
        LargeWorld.AddEnded(
            _repo.Root, (path, text) => _repo.Write(path, text), message => _repo.Commit(message), () => _repo.Head(),
            SimulatedTestRepo.DefaultConfig.Models, Ended, plans: 0);
        _tasks = Driver.TasksDirectory(_repo.Root);
    }

    public void Dispose() => _repo.Dispose();

    [Fact]
    public async Task A_quiet_round_lists_the_tasks_folder_once()
    {
        using var data = new DataFolder();
        var listed = new RepositoryList(data.Path, _repo.Source).Add(_repo.Root);
        var runner = new PlanRunner(
            new FixedRepositories(listed),
            new Refusing(),
            TestEngine.Of<PlanSchedulerFactory>(_repo.Source),
            TestEngine.Of<RetryWaitsFactory>(_repo.Source),
            TestEngine.Of<LimitResetsFactory>(_repo.Source),
            TestEngine.Of<StalledTasksFactory>(_repo.Source),
            TestEngine.Of<SpendingLimitFactory>(_repo.Source),
            TestEngine.Of<PauseChecksFactory>(_repo.Source),
            TimeProvider.System,
            resources: null,
            data.Path,
            owners: of => TestEngine.OwnerNews(data.Path, of.Key, of.Path, _repo.Source))
        { Gone = _ => false };
        // The first rounds do what the world asks for.
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        Settle();
        var before = TaskListing.Listings(_tasks);

        await runner.RunOnceAsync();

        Assert.Equal(1, TaskListing.Listings(_tasks) - before);
    }

    [Fact]
    public void A_quiet_refresh_of_the_feed_lists_the_tasks_folder_once()
    {
        var feed = SimulatedFeeds.Feed(_repo, _repo.Source);
        feed.Open();
        feed.Refresh();
        Settle();
        var before = TaskListing.Listings(_tasks);

        feed.Refresh();

        Assert.Equal(1, TaskListing.Listings(_tasks) - before);
    }

    [Fact]
    public void A_task_made_during_a_look_is_listed_by_the_next_call()
    {
        var archive = _repo.Archive();
        Write("half-made", "workflow.json");
        Settle();
        using var look = TaskListing.Open();
        Assert.DoesNotContain("half-made", archive.TaskIds());

        // A file made inside a folder leaves the tasks folder's time as it was.
        Write("half-made", "events.jsonl");
        Assert.Contains("half-made", archive.TaskIds());

        Write("made-later", "workflow.json");
        Write("made-later", "events.jsonl");
        Assert.Contains("made-later", archive.TaskIds());
    }

    [Fact]
    public void A_task_made_within_one_tick_of_the_listing_is_listed_by_the_next_call()
    {
        var archive = _repo.Archive();
        var tick = DateTime.UtcNow;
        Directory.SetLastWriteTimeUtc(_tasks, tick);
        using var look = TaskListing.Open();
        archive.TaskIds();

        Write("same-tick", "workflow.json");
        Write("same-tick", "events.jsonl");
        Directory.SetLastWriteTimeUtc(_tasks, tick);

        Assert.Contains("same-tick", archive.TaskIds());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_act_is_judged_from_a_listing_no_older_than_its_lock(bool planLog)
    {
        var archive = _repo.Archive();
        Settle();
        using var look = TaskListing.Open();
        archive.TaskIds();
        Remove(LargeWorld.TaskId(1));
        // Shared for the length of the look, so the removal is not yet seen outside a lock.
        Assert.Contains(LargeWorld.TaskId(1), archive.TaskIds());

        IReadOnlyList<string> judged = [];
        if (planLog)
        {
            new PlanLog(_repo.Root, LargeWorld.Plan).Append(TimeProvider.System, _ =>
            {
                judged = archive.TaskIds();
                return null;
            });
        }
        else
        {
            judged = TestEngine.Of<RunningTasksFactory>(_repo.Source).For(_repo.Root).Locked(archive.TaskIds);
        }

        Assert.NotEmpty(judged);
        Assert.DoesNotContain(LargeWorld.TaskId(1), judged);
    }

    [Fact]
    public async Task Work_begun_during_a_look_does_not_answer_from_it()
    {
        var archive = _repo.Archive();
        Settle();
        var look = TaskListing.Open();
        archive.TaskIds();
        Remove(LargeWorld.TaskId(1));
        Assert.DoesNotContain(LargeWorld.TaskId(1), await TaskListing.Apart(() => Task.Run(archive.TaskIds)));

        // Work that was not begun apart still holds the look: a closed one answers nothing.
        var closed = new TaskCompletionSource();
        var late = Task.Run(async () =>
        {
            await closed.Task;
            archive.TaskIds();
            Remove(LargeWorld.TaskId(2));
            return archive.TaskIds();
        });
        look.Dispose();
        closed.SetResult();

        Assert.DoesNotContain(LargeWorld.TaskId(2), await late);
    }

    // A junction is a link on disk, which the simulated repository cannot stand in for, and Windows makes one only
    // through a process.
    [Theory]
    [Trait("Tier", "process")]
    [InlineData(false)]
    [InlineData(true)]
    public void A_task_folder_or_its_log_turned_into_a_link_is_not_listed_by_the_next_look(bool theLog)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var archive = _repo.Archive();
        var folder = Path.Combine(_tasks, LargeWorld.TaskId(1));
        var outside = Path.Combine(_repo.Root, "outside");
        Settle();
        using (TaskListing.Open())
        {
            Assert.Contains(LargeWorld.TaskId(1), archive.TaskIds());
        }

        if (theLog)
        {
            var log = Path.Combine(folder, "events.jsonl");
            File.Move(log, outside);
            try
            {
                File.CreateSymbolicLink(log, outside);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Without the right to link a file, a junction to a folder stands where the log was.
                Directory.CreateDirectory(outside + "-folder");
                Junction(log, outside + "-folder");
            }
        }
        else
        {
            Directory.Move(folder, outside);
            Junction(folder, outside);
        }

        using (TaskListing.Open())
        {
            Assert.DoesNotContain(LargeWorld.TaskId(1), archive.TaskIds());
        }

        static void Junction(string link, string target)
        {
            using var made = Process.Start(new ProcessStartInfo("cmd", ["/c", "mklink", "/J", link, target]) { CreateNoWindow = true, RedirectStandardOutput = true })!;
            made.WaitForExit();
            Assert.Equal(0, made.ExitCode);
        }
    }

    [Fact]
    public void A_task_json_is_read_once_while_it_stands_and_again_when_changed_from_outside()
    {
        var archive = _repo.Archive();
        Settle();
        var before = TaskArchive.InfoReads(_tasks);
        Assert.Null(archive.TaskIdOf(new Address("TST", "TK", 999)));
        Assert.Null(archive.TaskIdOf(new Address("TST", "TK", 999)));
        Assert.Equal(Ended, TaskArchive.InfoReads(_tasks) - before);

        // The same length, so only the file's time tells that it changed.
        var file = Path.Combine(_tasks, "ended-0001", "task.json");
        File.WriteAllText(file, File.ReadAllText(file).Replace("TST-TK-101", "TST-TK-999"));
        File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddMinutes(-5));

        Assert.Equal("ended-0001", archive.TaskIdOf(new Address("TST", "TK", 999)));
    }

    /// <summary>Puts every time far enough back that what is read now may be kept.</summary>
    private void Settle()
    {
        var earlier = DateTime.UtcNow.AddMinutes(-10);
        foreach (var file in Directory.EnumerateFiles(_tasks, "task.json", SearchOption.AllDirectories))
        {
            File.SetLastWriteTimeUtc(file, earlier);
        }

        Directory.SetLastWriteTimeUtc(_tasks, earlier);
    }

    private void Write(string task, string file) => _repo.Write($"docs/salon/tasks/{task}/{file}", "{}\n");

    private void Remove(string task) => File.Delete(Path.Combine(_tasks, task, "events.jsonl"));

    private sealed class Refusing : IPlanCommands
    {
        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) =>
            Task.FromResult(new CommandOutcome(false, "No task is started here."));
    }
}
