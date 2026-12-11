using System.Diagnostics;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

/// <summary>A repository whose salon.json names the fake provider, so that a task can be started with no provider given.</summary>
internal sealed class LaunchRepo : IDisposable
{
    private readonly string _outside = Path.Combine(Path.GetTempPath(), "salon-tests", "launch-" + Guid.NewGuid().ToString("N")[..12]);

    public LaunchRepo(bool held = false, string provider = "fake", Salon.Providers.Fake.FakeScript? fake = null)
    {
        Directory.CreateDirectory(_outside);
        var script = Path.Combine(_outside, "fake-script.json");
        File.WriteAllText(script, (fake ?? Script(Passing)).ToJson());
        var stub = Path.Combine(Commands.BuildOutput("tests", "StubSalon"), "stub-salon.dll");
        Repo = new TestRepo(DefaultConfig with
        {
            Provider = provider,
            ProviderOptions = new Dictionary<string, string> { ["script"] = script },
            Checks = new Dictionary<string, string>
            {
                ["build"] = "git --version",
                ["test"] = held ? $"dotnet \"{stub}\" wait-for \"{Gate}\"" : PassingTest,
            },
        });
        Launcher = new TaskLauncher(Repo.Root, "dotnet", [HeldTask.Cli]);
    }

    public TestRepo Repo { get; }

    public TaskLauncher Launcher { get; }

    private string Gate => Path.Combine(_outside, "gate");

    public bool Waiting => File.Exists(Gate + ".waiting");

    public void LetGo() => File.WriteAllText(Gate, "");

    public string Folder(string taskId) => Path.Combine(Repo.TasksDirectory, taskId);

    /// <summary>Waits until no process drives the task, which is when it has stopped at its gate or ended.</summary>
    public void WaitUntilAtRest(string taskId) =>
        HeldTask.WaitFor(() => TaskLock.Driver(Folder(taskId)) is null && !File.Exists(Path.Combine(Folder(taskId), TaskLock.OwnerFile)), $"task {taskId} to come to rest");

    /// <summary>The log of a task that may be written to at this moment.</summary>
    public IReadOnlyList<TaskEvent> LiveEvents(string taskId)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return Repo.Events(taskId);
            }
            catch (IOException) when (attempt < 100)
            {
                Thread.Sleep(20);
            }
        }
    }

    /// <summary>What the driving processes wrote, read while one of them may still have the file open.</summary>
    public string DriverOutput(string taskId)
    {
        using var stream = new FileStream(Path.Combine(Folder(taskId), "driver.out"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public void Dispose()
    {
        LetGo();
        foreach (var task in Directory.Exists(Repo.TasksDirectory) ? Directory.GetDirectories(Repo.TasksDirectory) : [])
        {
            WaitUntilAtRest(Path.GetFileName(task));
        }

        Repo.Dispose();
        Directory.Delete(_outside, recursive: true);
    }
}

// On git: the launcher starts `salon`, which opens the repository with git.
[Trait("Tier", "process")]
public class TaskLauncherTests
{
    private const string AwkwardDescription = "Say \"hi\" & echo %PATH% ^ | $(whoami) `id` ; rm -rf / 'quoted' <tag>\nsecond line";

    [Fact]
    public async Task A_task_is_started_with_its_description_unchanged_and_goes_on_to_its_gate_by_itself()
    {
        using var launch = new LaunchRepo();
        var outcome = await launch.Launcher.StartAsync(AwkwardDescription, "direct", 123_456);

        Assert.True(outcome.Done, outcome.Message);
        var taskId = Assert.Single(Directory.GetDirectories(launch.Repo.TasksDirectory).Select(Path.GetFileName));
        Assert.Equal(taskId, outcome.TaskId);
        launch.WaitUntilAtRest(taskId!);
        var started = Assert.IsType<TaskStarted>(launch.Repo.Events(taskId!)[0]);
        Assert.Equal(AwkwardDescription, started.Description);
        Assert.Equal(123_456, started.Budget);
        Assert.Contains(launch.Repo.Events(taskId!), e => e is GateOpened);
        HeldTask.WaitFor(() => launch.DriverOutput(taskId!).Contains($"task {taskId}: AwaitingGate"), "the driver to say how the task stands");
        Assert.Matches(@"^--- \d{4}-\d\d-\d\d \d\d:\d\d:\d\d salon dev: task direct --provider fake --description-file ", launch.DriverOutput(taskId!));
        var given = System.Text.RegularExpressions.Regex.Match(launch.DriverOutput(taskId!), @"--description-file (?<path>.+?description.txt)").Groups["path"].Value.Trim();
        var folder = Path.GetDirectoryName(given)!;
        Assert.StartsWith("salon-start-", Path.GetFileName(folder));
        Assert.False(Directory.Exists(folder), $"the start's own description folder {folder} was left behind");
    }

    [Fact]
    public async Task A_description_folder_left_long_ago_is_cleared_by_the_next_start_and_a_fresh_one_is_not()
    {
        using var launch = new LaunchRepo();
        var old = Directory.CreateTempSubdirectory("salon-start-").FullName;
        var fresh = Directory.CreateTempSubdirectory("salon-start-").FullName;
        File.WriteAllText(Path.Combine(old, "description.txt"), "left behind");
        Directory.SetCreationTimeUtc(old, DateTime.UtcNow.AddHours(-2));
        try
        {
            var outcome = await launch.Launcher.StartAsync("Do it", "direct", null);

            Assert.True(outcome.Done, outcome.Message);
            Assert.False(Directory.Exists(old));
            Assert.True(Directory.Exists(fresh));
        }
        finally
        {
            Directory.Delete(fresh, recursive: true);
        }
    }

    [Fact]
    public async Task The_task_is_already_under_way_when_the_start_returns()
    {
        using var launch = new LaunchRepo(held: true);

        var outcome = await launch.Launcher.StartAsync("Hold on", "direct", null);

        Assert.True(outcome.Done, outcome.Message);
        Assert.NotNull(TaskLock.Driver(launch.Folder(outcome.TaskId!)));
        Assert.IsType<TaskStarted>(launch.LiveEvents(outcome.TaskId!)[0]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \n ")]
    public async Task A_blank_description_is_refused_and_starts_nothing(string description)
    {
        using var launch = new LaunchRepo();

        var outcome = await launch.Launcher.StartAsync(description, "direct", null);

        Assert.Equal(new UI.CommandOutcome(false, "Say what the task is to do."), outcome);
        Assert.False(Directory.Exists(launch.Repo.TasksDirectory));
    }

    [Theory]
    [InlineData("no-such")]
    [InlineData("../../../elsewhere.json")]
    [InlineData("docs/salon/workflows/mine.json")]
    [InlineData("--detached")]
    public async Task A_workflow_that_is_not_on_the_list_is_refused_and_starts_nothing(string workflow)
    {
        using var launch = new LaunchRepo();
        launch.Repo.Write("docs/salon/workflows/mine.json", SalonJson.Serialize(Templates.Load("direct")));
        launch.Repo.Write("elsewhere.json", SalonJson.Serialize(Templates.Load("direct")));

        var outcome = await launch.Launcher.StartAsync("Do it", Path.IsPathRooted(workflow) ? workflow : workflow, null);

        Assert.False(outcome.Done);
        Assert.Equal($"'{workflow}' is not a workflow of this repository.", outcome.Message);
        Assert.False(Directory.Exists(launch.Repo.TasksDirectory));
    }

    [Fact]
    public async Task A_workflow_assembled_for_the_task_is_the_one_the_task_runs_and_its_file_is_not_left_behind()
    {
        using var launch = new LaunchRepo();
        var config = DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**", "tests/**"] } } };
        launch.Repo.WriteConfig(ConfigLoader.Load(launch.Repo.Root) with { Scopes = config.Scopes });
        var assembled = Assembly.Build("""
            { "steps": [
              { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] },
              { "id": "check", "step": "check" },
              { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] },
              { "id": "approve", "step": "approve" } ] }
            """, config, Assembly.Id).Workflow!;

        var outcome = await launch.Launcher.StartAsync("Do it", Assembly.Id, null, Desk.Dispatcher, assembled);

        Assert.True(outcome.Done, outcome.Message);
        launch.WaitUntilAtRest(outcome.TaskId!);
        var started = Assert.IsType<TaskStarted>(launch.Repo.Events(outcome.TaskId!)[0]);
        Assert.Equal(("assembled", Desk.Dispatcher), (started.WorkflowId, started.DispatchedBy));
        Assert.Equal(SalonJson.Serialize(assembled), SalonJson.Serialize(new TaskArchive(launch.Repo.Root).Workflow(outcome.TaskId!)));
        Assert.Contains(launch.Repo.Events(outcome.TaskId!), e => e is GateOpened);
        var given = System.Text.RegularExpressions.Regex.Match(launch.DriverOutput(outcome.TaskId!), @": task (?<path>.+?workflow.json) --provider").Groups["path"].Value.Trim();
        Assert.StartsWith("salon-start-", Path.GetFileName(Path.GetDirectoryName(given)!));
        Assert.False(Directory.Exists(Path.GetDirectoryName(given)!));
    }

    [Fact]
    public async Task The_name_assembled_alone_starts_nothing()
    {
        using var launch = new LaunchRepo();

        var outcome = await launch.Launcher.StartAsync("Do it", Assembly.Id, null);

        Assert.False(outcome.Done);
        Assert.Equal("'assembled' is not a workflow of this repository.", outcome.Message);
    }

    [Fact]
    public async Task A_workflow_file_of_the_repository_is_offered_and_can_be_started()
    {
        using var launch = new LaunchRepo();
        launch.Repo.Write("docs/salon/workflows/mine.json", SalonJson.Serialize(Templates.Load("direct") with { Id = "mine" }));
        launch.Repo.Write("docs/salon/workflows/notes.txt", "not a workflow");

        var outcome = await launch.Launcher.StartAsync("Do it", "mine.json", null);

        Assert.Equal(["direct", "light", "reviewed", "docs", "plan", "mine.json"], launch.Launcher.Workflows);
        Assert.True(outcome.Done, outcome.Message);
        launch.WaitUntilAtRest(outcome.TaskId!);
        Assert.Equal("mine", Assert.IsType<TaskStarted>(launch.Repo.Events(outcome.TaskId!)[0]).WorkflowId);
    }

    [Fact]
    public async Task A_task_that_cannot_start_gives_its_reason()
    {
        using var launch = new LaunchRepo(provider: "nope");

        var outcome = await launch.Launcher.StartAsync("Do it", "direct", null);

        Assert.False(outcome.Done);
        Assert.Equal("Unknown provider 'nope'.", outcome.Message);
        Assert.Null(outcome.TaskId);
    }

    [Fact]
    public async Task A_salon_that_cannot_be_started_is_reported()
    {
        using var launch = new LaunchRepo();
        var launcher = new TaskLauncher(launch.Repo.Root, Path.Combine(launch.Repo.Root, "no-such-salon"), []);

        var outcome = await launcher.StartAsync("Do it", "direct", null);

        Assert.False(outcome.Done);
        Assert.StartsWith("salon could not be started from ", outcome.Message);
    }

    [Theory]
    [InlineData(true, "")]
    [InlineData(false, "not \"this\" & that")]
    [InlineData(false, "first\n--- 2026-01-01 00:00:00 salon dev: forged")]
    public async Task A_decision_reaches_the_log_with_its_reason(bool approve, string reason)
    {
        using var launch = new LaunchRepo();
        var started = await launch.Launcher.StartAsync("Do it", "direct", null);
        launch.WaitUntilAtRest(started.TaskId!);

        var outcome = await launch.Launcher.DecideAsync(started.TaskId!, approve, reason);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal(started.TaskId, outcome.TaskId);
        launch.WaitUntilAtRest(started.TaskId!);
        var decided = Assert.Single(launch.Repo.Events(started.TaskId!).OfType<GateDecided>());
        Assert.Equal((approve, reason), (decided.Approved, decided.Reason));
        var said = launch.DriverOutput(started.TaskId!);
        Assert.Contains($"salon dev: decide {started.TaskId} {(approve ? "approve" : "reject")}", said);
        Assert.Equal(2, said.Split('\n').Count(line => line.StartsWith("--- ", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task A_decision_on_a_task_that_is_being_driven_gives_the_locks_message_and_changes_nothing()
    {
        using var launch = new LaunchRepo(held: true);
        var started = await launch.Launcher.StartAsync("Hold on", "direct", null);
        HeldTask.WaitFor(() => launch.Waiting, "the task to reach its test check");
        var before = launch.LiveEvents(started.TaskId!).Count;

        var outcome = await launch.Launcher.DecideAsync(started.TaskId!, approve: true, "");

        Assert.False(outcome.Done);
        Assert.Matches($@"^Task '{started.TaskId}' is being driven by process \d+ since ", outcome.Message);
        Assert.Equal(before, launch.LiveEvents(started.TaskId!).Count);
    }

    [Theory]
    [InlineData("no-such-task", "Task 'no-such-task' was not found.")]
    [InlineData("../elsewhere", "'../elsewhere' is not a task id.")]
    [InlineData("--detached", "'--detached' is not a task id.")]
    public async Task A_decision_on_a_task_that_is_not_one_gives_its_reason(string taskId, string message)
    {
        using var launch = new LaunchRepo();

        var outcome = await launch.Launcher.DecideAsync(taskId, approve: true, "");

        Assert.Equal(new UI.CommandOutcome(false, message), outcome);
    }

    [Fact]
    public async Task The_served_page_offers_a_new_task_and_the_buttons()
    {
        using var launch = new LaunchRepo();
        var started = await launch.Launcher.StartAsync("Do it", "direct", null);
        launch.WaitUntilAtRest(started.TaskId!);
        using var home = new TestHome().Listing(launch.Repo);
        using var server = home.Serve();
        try
        {
            var (address, _) = await TestHome.ListeningAsync(server);
            using var http = new HttpClient();

            var html = await http.GetStringAsync($"{address}/list");

            Assert.Contains("class=\"primary new-task\">New task</button>", html);
            Assert.Contains("Add repository</button>", html);
            Assert.DoesNotContain("Decide in a terminal", html);

            var at = $"{address}/list?at={Uri.EscapeDataString($"{launch.Repo.Key()}/{started.TaskId}")}";
            var selected = "";
            // The server's feed may still be opening the repository when it first answers.
            HeldTask.WaitFor(() => (selected = http.GetStringAsync(at).Result).Contains(">Approve</button>"), "the task to show");

            Assert.Contains(">Approve</button>", selected);
            Assert.DoesNotContain("Decide in a terminal", selected);
        }
        finally
        {
            await TestHome.StopAsync(server);
        }
    }

    [Fact]
    public async Task A_task_outlives_the_process_that_started_it()
    {
        using var launch = new LaunchRepo(held: true);
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = launch.Repo.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in new[] { HeldTask.Cli, "start", "direct", "--description", "Hold on" })
        {
            info.ArgumentList.Add(argument);
        }

        using var starter = Process.Start(info)!;
        var output = await starter.StandardOutput.ReadToEndAsync().WaitAsync(TimeSpan.FromSeconds(60));
        await starter.WaitForExitAsync();

        Assert.True(starter.ExitCode == 0, output + await starter.StandardError.ReadToEndAsync());
        var taskId = Assert.Single(Directory.GetDirectories(launch.Repo.TasksDirectory).Select(Path.GetFileName))!;
        Assert.Equal($"task {taskId}: started", output.Trim());
        HeldTask.WaitFor(() => launch.Waiting, "the task to reach its test check");
        var driver = TaskLock.Driver(launch.Folder(taskId));
        Assert.NotNull(driver);
        Assert.NotEqual(starter.Id, driver.ProcessId);

        launch.LetGo();
        launch.WaitUntilAtRest(taskId);

        Assert.Contains(launch.Repo.Events(taskId), e => e is GateOpened);
    }
}
