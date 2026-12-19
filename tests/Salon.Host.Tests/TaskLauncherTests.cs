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

    public LaunchRepo(bool held = false, Salon.Providers.Fake.FakeScript? fake = null)
    {
        Directory.CreateDirectory(_outside);
        var script = Path.Combine(_outside, "fake-script.json");
        File.WriteAllText(script, (fake ?? Script(Passing)).ToJson());
        var stub = Path.Combine(Commands.BuildOutput("tests", "StubSalon"), "stub-salon.dll");
        Repo = new TestRepo(DefaultConfig with
        {
            Provider = "fake",
            ProviderOptions = new Dictionary<string, string> { ["script"] = script },
            Checks = new Dictionary<string, string>
            {
                ["build"] = "git --version",
                ["test"] = held ? $"dotnet \"{stub}\" wait-for \"{Gate}\"" : PassingTest,
            },
        });
    }

    public TestRepo Repo { get; }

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

// Each test here starts the stand-in, or opens a socket.
[Trait("Tier", "process")]
public class TaskLauncherTests
{
    private const string AwkwardDescription = "Say \"hi\" & echo %PATH% ^ | $(whoami) `id` ; rm -rf / 'quoted' <tag>\nsecond line";

    [Fact]
    public async Task A_task_is_started_with_its_description_unchanged_and_goes_on_to_its_gate()
    {
        using var launch = new SimulatedLaunch();

        var outcome = await launch.Launcher.StartAsync(AwkwardDescription, "direct", 123_456);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal("stand-in", outcome.TaskId);
        var asked = Assert.Single(launch.StandIn.Launches);
        var given = asked.After("--description-file");
        Assert.Equal(
            [TaskLauncher.Detached, "task", "direct", "--provider", "fake", "--description-file", given, "--budget", "123456", "--script", launch.Script],
            asked.Arguments);
        Assert.Equal(AwkwardDescription, asked.Files[given]);
        Assert.Equal(Path.GetFullPath(launch.Repo.Root), Path.GetFullPath(asked.WorkingFolder));
        var folder = Path.GetDirectoryName(given)!;
        Assert.StartsWith(TaskLauncher.DescriptionFolderPrefix, Path.GetFileName(folder));
        Assert.False(Directory.Exists(folder), $"the start's own description folder {folder} was left behind");

        var (_, output) = await launch.RunLastAsync();

        var taskId = SimulatedLaunch.Driven(output);
        var started = Assert.IsType<TaskStarted>(launch.Repo.Events(taskId)[0]);
        Assert.Equal(AwkwardDescription, started.Description);
        Assert.Equal(123_456, started.Budget);
        Assert.Contains(launch.Repo.Events(taskId), e => e is GateOpened);
    }

    [Fact]
    public async Task A_description_folder_left_long_ago_is_cleared_by_the_next_start_and_a_fresh_one_is_not()
    {
        using var launch = new SimulatedLaunch();
        var old = Directory.CreateTempSubdirectory(TaskLauncher.DescriptionFolderPrefix).FullName;
        var fresh = Directory.CreateTempSubdirectory(TaskLauncher.DescriptionFolderPrefix).FullName;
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
    public async Task The_start_returns_once_salon_says_the_task_is_being_driven_while_salon_goes_on()
    {
        using var launch = new SimulatedLaunch();
        launch.StandIn.Hold();

        var outcome = await launch.Launcher.StartAsync("Hold on", "direct", null);

        Assert.Equal(new UI.CommandOutcome(true, "Task stand-in is being driven.", "stand-in"), outcome);
        Assert.True(HeldTask.IsRunning(Assert.Single(launch.StandIn.Launches).ProcessId));
    }

    [Theory]
    [InlineData("   \n ")]
    public async Task A_blank_description_is_refused_and_starts_nothing(string description)
    {
        using var launch = new SimulatedLaunch();

        var outcome = await launch.Launcher.StartAsync(description, "direct", null);

        Assert.Equal(new UI.CommandOutcome(false, "Say what the task is to do."), outcome);
        Assert.Empty(launch.StandIn.Launches);
    }

    [Theory]
    [InlineData("no-such")]
    [InlineData("../../../elsewhere.json")]
    [InlineData("docs/salon/workflows/mine.json")]
    [InlineData("--detached")]
    // The name of an assembled workflow, with no workflow given.
    [InlineData("assembled")]
    public async Task A_workflow_that_is_not_on_the_list_is_refused_and_starts_nothing(string workflow)
    {
        using var launch = new SimulatedLaunch();
        launch.Repo.Write("docs/salon/workflows/mine.json", SalonJson.Serialize(Templates.Load("direct")));
        launch.Repo.Write("elsewhere.json", SalonJson.Serialize(Templates.Load("direct")));

        var outcome = await launch.Launcher.StartAsync("Do it", workflow, null);

        Assert.False(outcome.Done);
        Assert.Equal($"'{workflow}' is not a workflow of this repository.", outcome.Message);
        Assert.Empty(launch.StandIn.Launches);
    }

    [Fact]
    public async Task A_workflow_assembled_for_the_task_is_the_one_the_task_runs_and_its_file_is_not_left_behind()
    {
        using var launch = new SimulatedLaunch();
        var config = SimulatedTestRepo.DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**", "tests/**"] } } };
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
        var asked = Assert.Single(launch.StandIn.Launches);
        var given = asked.Arguments[2];
        Assert.EndsWith("workflow.json", given);
        Assert.Equal(SalonJson.Serialize(assembled), asked.Files[given]);
        Assert.StartsWith(TaskLauncher.DescriptionFolderPrefix, Path.GetFileName(Path.GetDirectoryName(given)!));
        Assert.False(Directory.Exists(Path.GetDirectoryName(given)!));

        var (_, output) = await launch.RunLastAsync();

        var taskId = SimulatedLaunch.Driven(output);
        var started = Assert.IsType<TaskStarted>(launch.Repo.Events(taskId)[0]);
        Assert.Equal(("assembled", Desk.Dispatcher), (started.WorkflowId, started.DispatchedBy));
        Assert.Equal(SalonJson.Serialize(assembled), SalonJson.Serialize(new TaskArchive(launch.Repo.Root, launch.Repo.Source).Workflow(taskId)));
        Assert.Contains(launch.Repo.Events(taskId), e => e is GateOpened);
    }

    [Fact]
    public async Task A_workflow_file_of_the_repository_is_offered_and_can_be_started()
    {
        using var launch = new SimulatedLaunch();
        launch.Repo.Write("docs/salon/workflows/mine.json", SalonJson.Serialize(Templates.Load("direct") with { Id = "mine" }));
        launch.Repo.Write("docs/salon/workflows/notes.txt", "not a workflow");

        var taskId = await launch.TaskAsync(workflow: "mine.json");

        Assert.Equal(["direct", "light", "reviewed", "docs", "plan", "specialist", "mine.json"], launch.Launcher.Workflows);
        Assert.Equal("mine", Assert.IsType<TaskStarted>(launch.Repo.Events(taskId)[0]).WorkflowId);
    }

    [Fact]
    public async Task A_task_that_cannot_start_gives_its_reason()
    {
        using var launch = new SimulatedLaunch(provider: "nope");
        launch.StandIn.Says("", exitCode: 4, complains: "Unknown provider 'nope'.\n");

        var outcome = await launch.Launcher.StartAsync("Do it", "direct", null);

        Assert.False(outcome.Done);
        Assert.Equal("Unknown provider 'nope'.", outcome.Message);
        Assert.Null(outcome.TaskId);

        // And that is what salon says of what it was asked to start.
        var (exitCode, output) = await launch.RunLastAsync();
        Assert.NotEqual(0, exitCode);
        Assert.Contains("Unknown provider 'nope'.", output);
        StandIn.NeverDriving(output);
    }

    // Only a started program's pipe shows which encoding its bytes are read in.
    [Fact]
    public async Task What_salon_says_beyond_ASCII_reaches_the_one_who_asked_unchanged()
    {
        using var launch = new SimulatedLaunch();
        launch.StandIn.Says("", exitCode: 4, complains: "Merged · into é → …\n");

        var outcome = await launch.Launcher.StartAsync("Do it", "direct", null);

        Assert.Equal("Merged · into é → …", outcome.Message);
    }

    [Fact]
    public async Task A_salon_that_cannot_be_started_is_reported()
    {
        using var launch = new SimulatedLaunch();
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
        using var launch = new SimulatedLaunch();
        var taskId = await launch.TaskAsync();
        var word = approve ? "approve" : "decline";

        var outcome = await launch.Launcher.DecideAsync(taskId, approve, reason);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal(
            reason.Length > 0 ? [TaskLauncher.Detached, "decide", taskId, word, "--reason", reason] : [TaskLauncher.Detached, "decide", taskId, word],
            launch.StandIn.Launches[^1].Arguments);

        var (_, output) = await launch.RunLastAsync();

        var decided = Assert.Single(launch.Repo.Events(taskId).OfType<GateDecided>());
        Assert.True((approve, reason) == (decided.Approved, decided.Reason), output);
        var said = launch.DriverOutput(taskId);
        Assert.Contains($": decide {taskId} {word}", said);
        Assert.Equal(2, said.Split('\n').Count(line => line.StartsWith("--- ", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task A_decision_on_a_task_that_is_being_driven_gives_the_locks_message_and_changes_nothing()
    {
        using var launch = new SimulatedLaunch();
        var taskId = await launch.TaskAsync();
        var before = launch.Repo.Events(taskId).Count;
        Assert.True((await launch.Launcher.DecideAsync(taskId, approve: true, "")).Done);

        using (TaskLock.Take(launch.Folder(taskId), taskId))
        {
            var (exitCode, output) = await launch.RunLastAsync();

            Assert.Equal(4, exitCode);
            Assert.Matches($@"Task '{taskId}' is being driven by process \d+ since ", output);
            StandIn.NeverDriving(output);
        }

        Assert.Equal(before, launch.Repo.Events(taskId).Count);
    }

    [Theory]
    [InlineData("../elsewhere")]
    [InlineData("--detached")]
    public async Task A_decision_on_a_name_that_is_not_a_task_id_is_refused_and_starts_nothing(string taskId)
    {
        using var launch = new SimulatedLaunch();

        var outcome = await launch.Launcher.DecideAsync(taskId, approve: true, "");

        Assert.Equal(new UI.CommandOutcome(false, $"'{taskId}' is not a task id."), outcome);
        Assert.Empty(launch.StandIn.Launches);
    }

    [Fact]
    public async Task A_decision_on_a_task_that_is_not_one_gives_its_reason()
    {
        using var launch = new SimulatedLaunch();
        launch.StandIn.Says("", exitCode: 4, complains: "Task 'no-such-task' was not found.\n");

        var outcome = await launch.Launcher.DecideAsync("no-such-task", approve: true, "");

        Assert.Equal(new UI.CommandOutcome(false, "Task 'no-such-task' was not found."), outcome);
        var (exitCode, output) = await launch.RunLastAsync();
        Assert.Equal(4, exitCode);
        Assert.Contains("Task 'no-such-task' was not found.", output);
        StandIn.NeverDriving(output);
    }

    [Fact]
    public async Task The_served_page_offers_a_new_task_and_the_buttons()
    {
        using var launch = new SimulatedLaunch();
        var taskId = await launch.TaskAsync();
        var key = new RepositoryList(launch.Home.Path, launch.Repo.Source).Add(launch.Repo.Root).Key;
        await using var server = await InProcessSalon.Server.StartAsync(launch.Repo.Root, launch.Home.Path, launch.Repo.Source);
        using var http = new HttpClient();

        var html = await http.GetStringAsync($"{server.Address}/list");

        Assert.Contains("class=\"primary new-task\">New task</button>", html);
        Assert.DoesNotContain("Decide in a terminal", html);

        var at = $"{server.Address}/list?at={Uri.EscapeDataString($"{key}/{taskId}")}";
        var selected = "";
        // The server's feed may still be opening the repository when it first answers.
        Until.True(() => (selected = http.GetStringAsync(at).Result).Contains(">Approve</button>"), "the task to show");

        Assert.DoesNotContain("Decide in a terminal", selected);
    }
}
