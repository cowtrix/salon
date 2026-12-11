using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.Engine.Tests;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

/// <summary>A task driven by a real process and held in its test check until it is let go.</summary>
internal sealed class HeldTask : IDisposable
{
    public const string Id = "held";

    private readonly string _gate = Path.Combine(Path.GetTempPath(), "salon-tests", "gate-" + Guid.NewGuid().ToString("N")[..12]);

    public HeldTask()
    {
        var stub = Path.Combine(Commands.BuildOutput("tests", "StubSalon"), "stub-salon.dll");
        Repo = new TestRepo(DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = "git --version", ["test"] = $"dotnet \"{stub}\" wait-for \"{_gate}\"" },
        });
        Script = Path.Combine(Repo.Root, ".git", "fake-script.json");
        File.WriteAllText(Script, Script(Passing).ToJson());
        Driver = Start("task", "direct", "--provider", "fake", "--script", Script, "--task-id", Id, "--wait");
        WaitFor(() => File.Exists(_gate + ".waiting"), "the task to reach its test check");
    }

    public TestRepo Repo { get; }

    public string Script { get; }

    public Process Driver { get; }

    public string Folder => Path.Combine(Repo.TasksDirectory, Id);

    public int WaiterId => int.Parse(File.ReadAllText(_gate + ".waiting"));

    public static string Cli => Path.Combine(AppContext.BaseDirectory, "salon.dll");

    public Process Start(params string[] arguments)
    {
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Repo.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        info.ArgumentList.Add(Cli);
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        return Process.Start(info)!;
    }

    public (int ExitCode, string Output) Salon(params string[] arguments) => Commands.Run("dotnet", Repo.Root, [], [Cli, .. arguments]);

    public void LetGo() => File.WriteAllText(_gate, "");

    public static void WaitFor(Func<bool> condition, string what)
    {
        var watch = Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.Elapsed > TimeSpan.FromSeconds(60))
            {
                throw new TimeoutException($"Waited a minute for {what}.");
            }

            Thread.Sleep(50);
        }
    }

    public static bool IsRunning(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        LetGo();
        if (!Driver.HasExited)
        {
            Driver.Kill(entireProcessTree: true);
        }

        Driver.WaitForExit();
        Driver.Dispose();
        File.Delete(_gate);
        File.Delete(_gate + ".waiting");
        Repo.Dispose();
    }
}

public class TaskLockNameTests
{
    [Fact]
    public void A_task_is_held_by_files_named_for_a_task()
    {
        // Another build of salon takes and reads these files in the same task folder.
        Assert.Equal("task.lock", TaskLock.LockFile);
        Assert.Equal("task.owner", TaskLock.OwnerFile);
    }
}

// On git: the lock is held between processes, and a started `salon` is given git and no simulation.
[Trait("Tier", "process")]
public class TaskLockTests
{
    [Fact]
    public async Task The_monitor_shows_whether_a_task_in_progress_has_a_driver()
    {
        using var held = new HeldTask();
        await using var app = HostApp.Build(held.Repo.Root, port: 0);
        await app.StartAsync();
        var feed = app.Services.GetRequiredService<FolderTaskFeed>();
        HeldTask.WaitFor(() => { feed.Refresh(); return feed.Tasks.Count == 1; }, "the task to be read");
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        var driven = await http.GetStringAsync($"r/{held.Repo.Key()}/tasks/{HeldTask.Id}");
        held.Driver.Kill();
        held.Driver.WaitForExit();
        string? abandoned = null;
        HeldTask.WaitFor(() => (abandoned = http.GetStringAsync($"r/{held.Repo.Key()}/tasks/{HeldTask.Id}").Result).Contains("No driving process"), "the page to notice the driver has gone");

        Assert.Contains($"<dt>Process</dt><dd><code>{held.Driver.Id}</code></dd>", driven);
        Assert.DoesNotContain("No driving process", driven);
        Assert.DoesNotContain("<dt>Process</dt>", abandoned);
        Assert.Contains($"<dt>Worktree</dt><dd><code>{new TaskArchive(held.Repo.Root).Worktree(HeldTask.Id)}</code></dd>", driven);
        Assert.DoesNotContain("<dt>Worktree</dt>", abandoned);
    }

    [Theory]
    [InlineData("resume", HeldTask.Id)]
    [InlineData("decide", HeldTask.Id, "approve")]
    [InlineData("decide", HeldTask.Id, "reject", "--reason", "no")]
    [InlineData("decide", HeldTask.Id, "revise", "--reason", "no")]
    [InlineData("retry", HeldTask.Id)]
    [InlineData("retry", HeldTask.Id, "--note", "again")]
    [InlineData("budget", HeldTask.Id, "1000")]
    public void A_second_driver_is_refused_with_the_holder_named_and_changes_nothing(params string[] command)
    {
        using var held = new HeldTask();
        var before = held.Repo.Events(HeldTask.Id).Count;

        var (exitCode, output) = held.Salon(command);

        Assert.Equal(4, exitCode);
        Assert.Contains($"Task 'held' is being driven by process {held.Driver.Id} since ", output);
        Assert.Equal(before, held.Repo.Events(HeldTask.Id).Count);
        Assert.True(HeldTask.IsRunning(held.Driver.Id));

        held.LetGo();
        held.Driver.WaitForExit();
        Assert.Equal(0, held.Driver.ExitCode);
        Assert.Contains("task held: AwaitingGate", held.Driver.StandardOutput.ReadToEnd());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_lock_is_taken_before_the_log_is_read(bool decide)
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "r" });
        var folder = Path.Combine(repo.TasksDirectory, "r");

        // A log that cannot be read is what a driver would complain of, had it read before being refused.
        using (TaskLock.Take(folder, "r"))
        {
            File.WriteAllText(Path.Combine(folder, "events.jsonl"), "");

            var refused = await Assert.ThrowsAsync<SalonSetupException>(() => decide ? driver.DecideAsync("r", approve: true) : driver.ResumeAsync("r"));

            Assert.Equal(SetupError.TaskBusy, refused.Error);
            Assert.Contains($"process {Environment.ProcessId}", refused.Message);
        }
    }

    [Fact]
    public void A_second_start_of_the_same_task_is_refused_and_changes_nothing()
    {
        using var held = new HeldTask();
        var before = held.Repo.Events(HeldTask.Id).Count;

        var (exitCode, output) = held.Salon("task", "direct", "--provider", "fake", "--script", held.Script, "--task-id", HeldTask.Id);

        Assert.Equal(4, exitCode);
        Assert.Contains("Task 'held' already exists", output);
        Assert.Equal(before, held.Repo.Events(HeldTask.Id).Count);
        Assert.Equal([held.Repo.Branch(HeldTask.Id)], held.Repo.SalonBranches());
    }

    [Fact]
    public void The_holder_is_written_down_while_it_drives_and_not_after()
    {
        using var held = new HeldTask();

        Assert.Equal(held.Driver.Id, TaskLock.Driver(held.Folder)?.ProcessId);

        held.LetGo();
        held.Driver.WaitForExit();

        Assert.Null(TaskLock.Driver(held.Folder));
        Assert.False(File.Exists(Path.Combine(held.Folder, TaskLock.OwnerFile)));
        Assert.Equal(0, held.Salon("decide", HeldTask.Id, "approve", "--wait").ExitCode);
    }

    [Fact]
    public void A_task_that_fails_to_start_leaves_no_folder_and_no_lock()
    {
        using var repo = new TestRepo();
        var script = Path.Combine(repo.Root, ".git", "fake-script.json");
        File.WriteAllText(script, Script(Passing).ToJson());
        repo.Git("branch", "tst/tk-1");

        var (exitCode, output) = Commands.Run("dotnet", repo.Root, [], HeldTask.Cli, "task", "direct", "--provider", "fake", "--script", script, "--task-id", "taken");

        Assert.Equal(4, exitCode);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "taken")), output);
    }

    [Fact]
    public void A_folder_that_holds_someones_notes_is_not_taken_for_a_task_and_gets_no_lock()
    {
        using var repo = new TestRepo();
        var script = Path.Combine(repo.Root, ".git", "fake-script.json");
        File.WriteAllText(script, Script(Passing).ToJson());
        repo.Write("docs/salon/tasks/notes/summary.md", "written by hand\n");

        var (exitCode, output) = Commands.Run("dotnet", repo.Root, [], HeldTask.Cli, "task", "direct", "--provider", "fake", "--script", script, "--task-id", "notes");

        Assert.Equal(4, exitCode);
        Assert.Contains("Task 'notes' already exists", output);
        Assert.Equal(["summary.md"], Directory.GetFileSystemEntries(Path.Combine(repo.TasksDirectory, "notes")).Select(Path.GetFileName));
    }

    [Fact]
    public void A_killed_driver_takes_its_check_with_it_and_does_not_block_the_next()
    {
        using var held = new HeldTask();
        var waiter = held.WaiterId;

        held.Driver.Kill();
        held.Driver.WaitForExit();

        if (OperatingSystem.IsWindows())
        {
            HeldTask.WaitFor(() => !HeldTask.IsRunning(waiter), "the killed driver's check to end");
        }

        Assert.True(File.Exists(Path.Combine(held.Folder, TaskLock.OwnerFile)));
        Assert.Null(TaskLock.Driver(held.Folder));

        held.LetGo();
        var (exitCode, output) = held.Salon("resume", HeldTask.Id, "--wait");

        Assert.True(exitCode == 0, output);
        Assert.Contains("task held: AwaitingGate", output);
    }
}
