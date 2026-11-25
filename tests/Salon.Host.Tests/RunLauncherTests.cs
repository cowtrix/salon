using System.Diagnostics;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

/// <summary>A repository whose salon.json names the fake provider, so that a run can be started with no provider given.</summary>
internal sealed class LaunchRepo : IDisposable
{
    private readonly string _outside = Path.Combine(Path.GetTempPath(), "salon-tests", "launch-" + Guid.NewGuid().ToString("N")[..12]);

    public LaunchRepo(bool held = false, string provider = "fake")
    {
        Directory.CreateDirectory(_outside);
        var script = Path.Combine(_outside, "fake-script.json");
        File.WriteAllText(script, Script(Passing).ToJson());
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
        Launcher = new RunLauncher(Repo.Root, "dotnet", [HeldRun.Cli]);
    }

    public TestRepo Repo { get; }

    public RunLauncher Launcher { get; }

    private string Gate => Path.Combine(_outside, "gate");

    public bool Waiting => File.Exists(Gate + ".waiting");

    public void LetGo() => File.WriteAllText(Gate, "");

    public string Folder(string runId) => Path.Combine(Repo.RunsDirectory, runId);

    /// <summary>Waits until no process drives the run, which is when it has stopped at its gate or ended.</summary>
    public void WaitUntilAtRest(string runId) =>
        HeldRun.WaitFor(() => RunLock.Driver(Folder(runId)) is null && !File.Exists(Path.Combine(Folder(runId), RunLock.OwnerFile)), $"run {runId} to come to rest");

    /// <summary>The log of a run that may be written to at this moment.</summary>
    public IReadOnlyList<RunEvent> LiveEvents(string runId)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return Repo.Events(runId);
            }
            catch (IOException) when (attempt < 100)
            {
                Thread.Sleep(20);
            }
        }
    }

    /// <summary>What the driving processes wrote, read while one of them may still have the file open.</summary>
    public string DriverOutput(string runId)
    {
        using var stream = new FileStream(Path.Combine(Folder(runId), "driver.out"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    public void Dispose()
    {
        LetGo();
        foreach (var run in Directory.Exists(Repo.RunsDirectory) ? Directory.GetDirectories(Repo.RunsDirectory) : [])
        {
            WaitUntilAtRest(Path.GetFileName(run));
        }

        Repo.Dispose();
        Directory.Delete(_outside, recursive: true);
    }
}

public class RunLauncherTests
{
    private const string AwkwardTask = "Say \"hi\" & echo %PATH% ^ | $(whoami) `id` ; rm -rf / 'quoted' <tag>\nsecond line";

    [Fact]
    public async Task A_run_is_started_with_its_task_unchanged_and_goes_on_to_its_gate_by_itself()
    {
        using var launch = new LaunchRepo();
        var before = Directory.GetDirectories(Path.GetTempPath(), "salon-start-*");

        var outcome = await launch.Launcher.StartAsync(AwkwardTask, "direct", 123_456);

        Assert.True(outcome.Done, outcome.Message);
        var runId = Assert.Single(Directory.GetDirectories(launch.Repo.RunsDirectory).Select(Path.GetFileName));
        Assert.Equal(runId, outcome.RunId);
        launch.WaitUntilAtRest(runId!);
        var started = Assert.IsType<RunStarted>(launch.Repo.Events(runId!)[0]);
        Assert.Equal(AwkwardTask, started.Task);
        Assert.Equal(123_456, started.Budget);
        Assert.Contains(launch.Repo.Events(runId!), e => e is GateOpened);
        HeldRun.WaitFor(() => launch.DriverOutput(runId!).Contains($"run {runId}: AwaitingGate"), "the driver to say how the run stands");
        Assert.Matches(@"^--- \d{4}-\d\d-\d\d \d\d:\d\d:\d\d salon dev: run direct --provider fake --task-file ", launch.DriverOutput(runId!));
        Assert.Empty(Directory.GetDirectories(Path.GetTempPath(), "salon-start-*").Except(before));
    }

    [Fact]
    public async Task A_task_folder_left_long_ago_is_cleared_by_the_next_start_and_a_fresh_one_is_not()
    {
        using var launch = new LaunchRepo();
        var old = Directory.CreateTempSubdirectory("salon-start-").FullName;
        var fresh = Directory.CreateTempSubdirectory("salon-start-").FullName;
        File.WriteAllText(Path.Combine(old, "task.txt"), "left behind");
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
    public async Task The_run_is_already_under_way_when_the_start_returns()
    {
        using var launch = new LaunchRepo(held: true);

        var outcome = await launch.Launcher.StartAsync("Hold on", "direct", null);

        Assert.True(outcome.Done, outcome.Message);
        Assert.NotNull(RunLock.Driver(launch.Folder(outcome.RunId!)));
        Assert.IsType<RunStarted>(launch.LiveEvents(outcome.RunId!)[0]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   \n ")]
    public async Task A_blank_task_is_refused_and_starts_nothing(string task)
    {
        using var launch = new LaunchRepo();

        var outcome = await launch.Launcher.StartAsync(task, "direct", null);

        Assert.Equal(new UI.CommandOutcome(false, "Say what the run is to do."), outcome);
        Assert.False(Directory.Exists(launch.Repo.RunsDirectory));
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
        Assert.False(Directory.Exists(launch.Repo.RunsDirectory));
    }

    [Fact]
    public async Task A_workflow_file_of_the_repository_is_offered_and_can_be_started()
    {
        using var launch = new LaunchRepo();
        launch.Repo.Write("docs/salon/workflows/mine.json", SalonJson.Serialize(Templates.Load("direct") with { Id = "mine" }));
        launch.Repo.Write("docs/salon/workflows/notes.txt", "not a workflow");

        var outcome = await launch.Launcher.StartAsync("Do it", "mine.json", null);

        Assert.Equal(["direct", "light", "reviewed", "mine.json"], launch.Launcher.Workflows);
        Assert.True(outcome.Done, outcome.Message);
        launch.WaitUntilAtRest(outcome.RunId!);
        Assert.Equal("mine", Assert.IsType<RunStarted>(launch.Repo.Events(outcome.RunId!)[0]).WorkflowId);
    }

    [Fact]
    public async Task A_run_that_cannot_start_gives_its_reason()
    {
        using var launch = new LaunchRepo(provider: "nope");

        var outcome = await launch.Launcher.StartAsync("Do it", "direct", null);

        Assert.False(outcome.Done);
        Assert.Equal("Unknown provider 'nope'.", outcome.Message);
        Assert.Null(outcome.RunId);
    }

    [Fact]
    public async Task A_salon_that_cannot_be_started_is_reported()
    {
        using var launch = new LaunchRepo();
        var launcher = new RunLauncher(launch.Repo.Root, Path.Combine(launch.Repo.Root, "no-such-salon"), []);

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
        launch.WaitUntilAtRest(started.RunId!);

        var outcome = await launch.Launcher.DecideAsync(started.RunId!, approve, reason);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal(started.RunId, outcome.RunId);
        launch.WaitUntilAtRest(started.RunId!);
        var decided = Assert.Single(launch.Repo.Events(started.RunId!).OfType<GateDecided>());
        Assert.Equal((approve, reason), (decided.Approved, decided.Reason));
        var said = launch.DriverOutput(started.RunId!);
        Assert.Contains($"salon dev: decide {started.RunId} {(approve ? "approve" : "reject")}", said);
        Assert.Equal(2, said.Split('\n').Count(line => line.StartsWith("--- ", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task A_decision_on_a_run_that_is_being_driven_gives_the_locks_message_and_changes_nothing()
    {
        using var launch = new LaunchRepo(held: true);
        var started = await launch.Launcher.StartAsync("Hold on", "direct", null);
        HeldRun.WaitFor(() => launch.Waiting, "the run to reach its test check");
        var before = launch.LiveEvents(started.RunId!).Count;

        var outcome = await launch.Launcher.DecideAsync(started.RunId!, approve: true, "");

        Assert.False(outcome.Done);
        Assert.Matches($@"^Run '{started.RunId}' is being driven by process \d+ since ", outcome.Message);
        Assert.Equal(before, launch.LiveEvents(started.RunId!).Count);
    }

    [Theory]
    [InlineData("no-such-run", "Run 'no-such-run' was not found.")]
    [InlineData("../elsewhere", "'../elsewhere' is not a run id.")]
    [InlineData("--detached", "'--detached' is not a run id.")]
    public async Task A_decision_on_a_run_that_is_not_one_gives_its_reason(string runId, string message)
    {
        using var launch = new LaunchRepo();

        var outcome = await launch.Launcher.DecideAsync(runId, approve: true, "");

        Assert.Equal(new UI.CommandOutcome(false, message), outcome);
    }

    [Fact]
    public async Task The_served_page_offers_the_form_and_the_buttons()
    {
        using var launch = new LaunchRepo();
        var started = await launch.Launcher.StartAsync("Do it", "direct", null);
        launch.WaitUntilAtRest(started.RunId!);
        var info = new ProcessStartInfo("dotnet") { WorkingDirectory = launch.Repo.Root, RedirectStandardOutput = true, UseShellExecute = false };
        foreach (var argument in new[] { HeldRun.Cli, "serve", "--port", "0" })
        {
            info.ArgumentList.Add(argument);
        }

        using var server = Process.Start(info)!;
        try
        {
            await server.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(60));
            var listening = await server.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(60));
            using var http = new HttpClient();

            var html = await http.GetStringAsync(listening!["listening on ".Length..]);

            Assert.Contains("id=\"start-task\"", html);
            Assert.Contains("<option value=\"reviewed\"", html);
            Assert.Contains(">Approve</button>", html);
            Assert.DoesNotContain("Decide in a terminal", html);
        }
        finally
        {
            server.Kill(entireProcessTree: true);
            await server.WaitForExitAsync();
        }
    }

    [Fact]
    public async Task A_run_outlives_the_process_that_started_it()
    {
        using var launch = new LaunchRepo(held: true);
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = launch.Repo.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in new[] { HeldRun.Cli, "start", "direct", "--task", "Hold on" })
        {
            info.ArgumentList.Add(argument);
        }

        using var starter = Process.Start(info)!;
        var output = await starter.StandardOutput.ReadToEndAsync().WaitAsync(TimeSpan.FromSeconds(60));
        await starter.WaitForExitAsync();

        Assert.True(starter.ExitCode == 0, output + await starter.StandardError.ReadToEndAsync());
        var runId = Assert.Single(Directory.GetDirectories(launch.Repo.RunsDirectory).Select(Path.GetFileName))!;
        Assert.Equal($"run {runId}: started", output.Trim());
        HeldRun.WaitFor(() => launch.Waiting, "the run to reach its test check");
        var driver = RunLock.Driver(launch.Folder(runId));
        Assert.NotNull(driver);
        Assert.NotEqual(starter.Id, driver.ProcessId);

        launch.LetGo();
        launch.WaitUntilAtRest(runId);

        Assert.Contains(launch.Repo.Events(runId), e => e is GateOpened);
    }
}
